using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Prototype3D
{
    /// <summary>
    /// 画面下部の3D列車型ブロックコーディング盤面。
    /// - マウス左ドラッグ / Wiiリモコン A・B で3Dブロックを掴んで連結・挿入・削除
    /// - 連結済み車両を短くクリック（チョン押し）すると回数（×1〜×5）が切り替わる
    /// - 「うごき」「せいぎょ」タブでパレット切替、左右スクロール対応
    /// - 車両ごとの回数指定＋[くりかえし〜ここまで]＋[まえカベ]＋[カベまで] の複合インタプリタ内蔵
    /// </summary>
    public class TrainBlockBoard : MonoBehaviour
    {
        [Header("カメラ・参照")]
        [SerializeField] private Camera blockCamera;
        [SerializeField] private RobotPlayerController player;
        [SerializeField] private StageTransitionManager stageManager;

        [Header("ブロック Prefab (うごき)")]
        [SerializeField] private GameObject moveBlockPrefab;
        [SerializeField] private GameObject turnRightBlockPrefab;
        [SerializeField] private GameObject turnLeftBlockPrefab;
        [SerializeField] private GameObject jumpBlockPrefab;

        [Header("ブロック Prefab (せいぎょ)")]
        [SerializeField] private GameObject loopStartBlockPrefab;
        [SerializeField] private GameObject loopEndBlockPrefab;
        [SerializeField] private GameObject ifWallBlockPrefab;
        [SerializeField] private GameObject moveUntilWallBlockPrefab;

        [Header("パレットタブグループ")]
        [SerializeField] private GameObject motionPaletteGroup;
        [SerializeField] private GameObject controlPaletteGroup;

        [Header("レール・機関車・ゴースト")]
        [SerializeField] private Transform railOrigin;
        [SerializeField] private Transform engineVisual;
        [SerializeField] private GameObject snapGhost;
        [SerializeField] private Transform connectedContainer;

        [Header("レイアウト・スナップ設定")]
        [SerializeField] private float slotSpacing = 1.42f;
        [SerializeField] private float firstSlotOffsetX = 1.65f;
        [SerializeField] private float snapThresholdZ = 1.45f;
        [SerializeField] private float dragLiftY = 0.75f;
        [SerializeField] private float smoothFollowSpeed = 16f;
        [SerializeField] private int maxBlocks = 24;
        [SerializeField] private float clickDistanceThreshold = 14f;
        [SerializeField] private int visibleSlots = 6;

        private readonly List<TrainBlockItem> connectedBlocks = new List<TrainBlockItem>();
        private TrainBlockItem hoveredBlock;
        private TrainBlockItem pendingConnectedBlock; // 短押し回数切替 vs ドラッグ判定用
        private TrainBlockItem draggingBlock;
        private bool draggingFromPalette;
        private Vector2 grabStartScreenPos;
        private int previewInsertIndex = -1;
        private float railScrollOffsetX = 0f;
        private int currentPaletteTab = 0;

        private Coroutine executionCoroutine;
        private bool isExecuting;
        private bool stepMode;
        private bool stepGateOpen;
        private bool waitingForStep;
        private bool isFastForward;
        private int executedStepsCount;
        private const int MaxExecutionSteps = 120;
        private int blockUiLayerMask;

        public int CommandCount => connectedBlocks.Count;
        public bool IsExecuting => isExecuting;
        public bool IsWaitingForStep => waitingForStep;
        public bool IsFastForward => isFastForward;
        public int CurrentPaletteTab => currentPaletteTab;

        public event Action<int> OnTrainChanged;
        public event Action<int> OnPaletteTabChanged;
        public event Action<TrainBlockItem> OnHoverChanged;
        public event Action<bool, bool> OnDragStateChanged; // (isDragging, isOverDeleteZone)
        public event Action<bool> OnSpeedChanged;
        public event Action<bool, bool> OnExecutionStateChanged; // (isExecuting, isWaitingForStep)

        private void Awake()
        {
            int layer = LayerMask.NameToLayer("BlockUI");
            blockUiLayerMask = layer != -1 ? (1 << layer) : Physics.DefaultRaycastLayers;

            if (snapGhost != null)
            {
                snapGhost.SetActive(false);
            }
        }

        private void Start()
        {
            SetPaletteTab(0);
        }

        private void Update()
        {
            if (WiimoteInputHub.Instance != null && WiimoteInputHub.Instance.ExecuteTriggered)
            {
                if (!isExecuting && connectedBlocks.Count > 0)
                {
                    ExecuteTrain();
                }
            }

            if (isExecuting || (stageManager != null && stageManager.IsTransitioning))
            {
                UpdateConnectedBlockPositions();
                return;
            }

            HandlePointerInteraction();
            UpdateConnectedBlockPositions();
        }

        public void ToggleSpeed()
        {
            isFastForward = !isFastForward;
            if (player != null)
            {
                player.SetSpeedMultiplier(isFastForward ? 2.0f : 1.0f);
            }
            PrototypeSoundFX.Instance?.PlayCountTick();
            OnSpeedChanged?.Invoke(isFastForward);
        }

        public void SetPaletteTab(int tabIndex)
        {
            currentPaletteTab = tabIndex == 1 ? 1 : 0;
            if (motionPaletteGroup != null) motionPaletteGroup.SetActive(currentPaletteTab == 0);
            if (controlPaletteGroup != null) controlPaletteGroup.SetActive(currentPaletteTab == 1);
            PrototypeSoundFX.Instance?.PlayCountTick();

            GameObject activeGroup = currentPaletteTab == 0 ? motionPaletteGroup : controlPaletteGroup;
            if (activeGroup != null)
            {
                foreach (var item in activeGroup.GetComponentsInChildren<TrainBlockItem>())
                {
                    item.PlaySnapBounce();
                }
            }

            OnPaletteTabChanged?.Invoke(currentPaletteTab);
        }

        public void ScrollRail(int direction)
        {
            // direction: -1=左を見る(offset増やす), +1=右を見る(offset減らす)
            float minOffset = -Mathf.Max(0, connectedBlocks.Count - visibleSlots + 1) * slotSpacing;
            railScrollOffsetX = Mathf.Clamp(railScrollOffsetX - direction * slotSpacing * 2f, minOffset, 0f);
        }

        private void HandlePointerInteraction()
        {
            if (blockCamera == null || railOrigin == null) return;

            var input = WiimoteInputHub.Instance;
            Vector2 screenPos = input != null ? input.PointerScreenPosition : (Vector2)Input.mousePosition;
            bool grabDown = input != null ? input.GrabDown : Input.GetMouseButtonDown(0);
            bool grabHeld = input != null ? input.GrabHeld : Input.GetMouseButton(0);
            bool grabUp = input != null ? input.GrabUp : Input.GetMouseButtonUp(0);

            bool insideViewport = blockCamera.pixelRect.Contains(screenPos);

            // ドラッグ中でないときはホバー中のブロックを検知して説明ツールチップを更新
            if (draggingBlock == null)
            {
                UpdateHoverDetection(screenPos, insideViewport);
            }

            if (grabDown && draggingBlock == null && pendingConnectedBlock == null && insideViewport)
            {
                TryBeginGrab(screenPos);
            }

            // 連結済み車両の「短押し（回数切替）」vs「ドラッグ開始」判定
            if (pendingConnectedBlock != null)
            {
                float moved = Vector2.Distance(grabStartScreenPos, screenPos);
                if (grabHeld && moved >= clickDistanceThreshold)
                {
                    // ドラッグへ移行：列車から一旦外す
                    connectedBlocks.Remove(pendingConnectedBlock);
                    draggingBlock = pendingConnectedBlock;
                    pendingConnectedBlock = null;
                    draggingFromPalette = false;
                    draggingBlock.SetGrabbed(true);
                    PrototypeSoundFX.Instance?.PlayGrab();
                    OnHoverChanged?.Invoke(null);
                    OnDragStateChanged?.Invoke(true, false);
                    OnTrainChanged?.Invoke(connectedBlocks.Count);
                }
                else if (grabUp || !grabHeld)
                {
                    // 短押しクリック：回数（×1〜×5）を切り替え！
                    if (pendingConnectedBlock.SupportsRepeatCount)
                    {
                        pendingConnectedBlock.CycleRepeatCount();
                        PrototypeSoundFX.Instance?.PlayCountTick();
                        if (WiimoteInputHub.Instance != null)
                        {
                            WiimoteInputHub.Instance.PulseRumble(0.05f);
                        }
                    }
                    else
                    {
                        pendingConnectedBlock.PlaySnapBounce();
                    }
                    pendingConnectedBlock = null;
                }
            }

            if (draggingBlock != null)
            {
                if (grabHeld)
                {
                    UpdateDragging(screenPos);
                }

                if (grabUp || !grabHeld)
                {
                    EndGrab(screenPos);
                }
            }
        }

        private void UpdateHoverDetection(Vector2 screenPos, bool insideViewport)
        {
            TrainBlockItem found = null;
            if (insideViewport)
            {
                Ray ray = blockCamera.ScreenPointToRay(screenPos);
                if (Physics.Raycast(ray, out RaycastHit hit, 50f, blockUiLayerMask))
                {
                    found = hit.collider.GetComponentInParent<TrainBlockItem>();
                }
            }

            if (found != hoveredBlock)
            {
                hoveredBlock = found;
                OnHoverChanged?.Invoke(hoveredBlock);
            }
        }

        private void TryBeginGrab(Vector2 screenPos)
        {
            Ray ray = blockCamera.ScreenPointToRay(screenPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, 50f, blockUiLayerMask)) return;

            TrainBlockItem item = hit.collider.GetComponentInParent<TrainBlockItem>();
            if (item == null) return;

            grabStartScreenPos = screenPos;

            if (item.IsPaletteSource)
            {
                if (connectedBlocks.Count >= maxBlocks)
                {
                    Debug.Log("[TrainBlockBoard] 連結できる最大ブロック数に達しました。");
                    return;
                }

                draggingBlock = SpawnCommandBlock(item.CommandType);
                draggingFromPalette = true;
                if (draggingBlock != null)
                {
                    draggingBlock.SetGrabbed(true);
                    PrototypeSoundFX.Instance?.PlayGrab();
                    OnHoverChanged?.Invoke(null);
                    OnDragStateChanged?.Invoke(true, false);
                    if (WiimoteInputHub.Instance != null)
                    {
                        WiimoteInputHub.Instance.PulseRumble(0.05f);
                    }
                }
            }
            else
            {
                // 連結済み車両はまず保留にし、動いたらドラッグ／すぐ離したら回数切替にする
                pendingConnectedBlock = item;
            }
        }

        private void UpdateDragging(Vector2 screenPos)
        {
            Vector3 worldPoint = ProjectPointerToBoardPlane(screenPos, railOrigin.position.y + dragLiftY);
            draggingBlock.transform.position = Vector3.Lerp(
                draggingBlock.transform.position,
                worldPoint,
                Time.deltaTime * smoothFollowSpeed);

            Vector3 localToRail = railOrigin.InverseTransformPoint(worldPoint);
            bool nearRail = Mathf.Abs(localToRail.z) <= snapThresholdZ && localToRail.x >= 0.2f;

            if (nearRail)
            {
                previewInsertIndex = CalculateInsertIndex(localToRail.x);
                if (snapGhost != null)
                {
                    snapGhost.SetActive(true);
                    snapGhost.transform.position = GetSlotWorldPosition(previewInsertIndex);
                }
                OnDragStateChanged?.Invoke(true, false);
            }
            else
            {
                previewInsertIndex = -1;
                if (snapGhost != null)
                {
                    snapGhost.SetActive(false);
                }
                OnDragStateChanged?.Invoke(true, true);
            }
        }

        private void EndGrab(Vector2 screenPos)
        {
            if (draggingBlock == null) return;

            float movedPixels = Vector2.Distance(grabStartScreenPos, screenPos);
            bool quickClickOnPalette = draggingFromPalette && movedPixels < clickDistanceThreshold;

            draggingBlock.SetGrabbed(false);
            if (snapGhost != null) snapGhost.SetActive(false);
            OnDragStateChanged?.Invoke(false, false);

            if (quickClickOnPalette)
            {
                InsertBlockAt(draggingBlock, connectedBlocks.Count);
            }
            else if (previewInsertIndex >= 0)
            {
                InsertBlockAt(draggingBlock, previewInsertIndex);
            }
            else
            {
                PrototypeSoundFX.Instance?.PlayDelete();
                Destroy(draggingBlock.gameObject);
                OnTrainChanged?.Invoke(connectedBlocks.Count);
            }

            draggingBlock = null;
            draggingFromPalette = false;
            previewInsertIndex = -1;
            UpdateScrollToShowEnd();
        }

        private void InsertBlockAt(TrainBlockItem block, int index)
        {
            int clamped = Mathf.Clamp(index, 0, connectedBlocks.Count);
            connectedBlocks.Insert(clamped, block);
            block.transform.SetParent(connectedContainer != null ? connectedContainer : railOrigin, true);
            block.transform.position = GetSlotWorldPosition(clamped);
            block.transform.rotation = railOrigin.rotation;
            block.PlaySnapBounce();

            PrototypeSoundFX.Instance?.PlaySnap();
            SpawnSnapSpark(block.transform.position);
            if (WiimoteInputHub.Instance != null)
            {
                WiimoteInputHub.Instance.PulseRumble(0.08f);
            }

            OnTrainChanged?.Invoke(connectedBlocks.Count);
        }

        private int CalculateInsertIndex(float localX)
        {
            float adjustedX = localX - railScrollOffsetX - firstSlotOffsetX;
            int idx = Mathf.RoundToInt(adjustedX / slotSpacing);
            return Mathf.Clamp(idx, 0, connectedBlocks.Count);
        }

        private Vector3 GetSlotWorldPosition(int slotIndex)
        {
            float x = firstSlotOffsetX + slotIndex * slotSpacing + railScrollOffsetX;
            return railOrigin.TransformPoint(new Vector3(x, 0f, 0f));
        }

        private void UpdateConnectedBlockPositions()
        {
            if (railOrigin == null) return;

            if (engineVisual != null)
            {
                Vector3 engineTarget = railOrigin.TransformPoint(new Vector3(railScrollOffsetX, 0f, 0f));
                engineVisual.position = Vector3.Lerp(engineVisual.position, engineTarget, Time.deltaTime * smoothFollowSpeed);
            }

            for (int i = 0; i < connectedBlocks.Count; i++)
            {
                TrainBlockItem block = connectedBlocks[i];
                if (block == null) continue;

                int visualSlot = (previewInsertIndex >= 0 && i >= previewInsertIndex) ? i + 1 : i;
                Vector3 targetPos = GetSlotWorldPosition(visualSlot);
                block.transform.position = Vector3.Lerp(block.transform.position, targetPos, Time.deltaTime * smoothFollowSpeed);
                block.transform.rotation = Quaternion.Slerp(block.transform.rotation, railOrigin.rotation, Time.deltaTime * smoothFollowSpeed);
            }
        }

        private void UpdateScrollToShowEnd()
        {
            if (connectedBlocks.Count >= visibleSlots)
            {
                int overflow = connectedBlocks.Count - visibleSlots + 1;
                railScrollOffsetX = -overflow * slotSpacing;
            }
            else
            {
                railScrollOffsetX = 0f;
            }
        }

        private void FocusScrollOnIndex(int index)
        {
            if (index >= visibleSlots - 1)
            {
                railScrollOffsetX = -(index - visibleSlots + 2) * slotSpacing;
            }
            else
            {
                railScrollOffsetX = 0f;
            }
        }

        private Vector3 ProjectPointerToBoardPlane(Vector2 screenPos, float planeY)
        {
            Ray ray = blockCamera.ScreenPointToRay(screenPos);
            Plane plane = new Plane(Vector3.up, new Vector3(0f, planeY, 0f));
            if (plane.Raycast(ray, out float enter))
            {
                return ray.GetPoint(enter);
            }
            return railOrigin.position;
        }

        public TrainBlockItem AddCommandToEnd(CommandType type, int repeatCount = 1)
        {
            if (isExecuting || connectedBlocks.Count >= maxBlocks) return null;
            var block = SpawnCommandBlock(type);
            if (block != null)
            {
                if (repeatCount > 1 || type == CommandType.LoopStart)
                {
                    block.SetRepeatCount(repeatCount);
                }
                InsertBlockAt(block, connectedBlocks.Count);
                UpdateScrollToShowEnd();
            }
            return block;
        }

        public void ExecuteTrain()
        {
            if (connectedBlocks.Count == 0 || player == null) return;
            if (stageManager != null && stageManager.IsTransitioning) return;

            // ステップ待機中ならそのまま連続実行へ復帰
            if (isExecuting && waitingForStep)
            {
                stepMode = false;
                stepGateOpen = true;
                waitingForStep = false;
                OnExecutionStateChanged?.Invoke(true, false);
                return;
            }

            if (isExecuting) return;

            stepMode = false;
            stepGateOpen = true;
            waitingForStep = false;
            executionCoroutine = StartCoroutine(ExecuteTrainRoutine());
        }

        /// <summary>
        /// 1コマずつ実行するデバッグモード。未実行なら先頭から1コマンドだけ進め、
        /// 待機中に再押下すると次の1コマンドを実行する。
        /// </summary>
        public void ExecuteNextStep()
        {
            if (connectedBlocks.Count == 0 || player == null) return;
            if (stageManager != null && stageManager.IsTransitioning) return;

            if (!isExecuting)
            {
                stepMode = true;
                stepGateOpen = true;
                waitingForStep = false;
                executionCoroutine = StartCoroutine(ExecuteTrainRoutine());
            }
            else if (waitingForStep)
            {
                stepMode = true;
                stepGateOpen = true;
                waitingForStep = false;
                PrototypeSoundFX.Instance?.PlayCountTick();
                OnExecutionStateChanged?.Invoke(true, false);
            }
        }

        private IEnumerator WaitStepGateIfNeeded(TrainBlockItem currentBlock)
        {
            if (!stepMode) yield break;

            if (!stepGateOpen)
            {
                waitingForStep = true;
                if (currentBlock != null) currentBlock.SetHighlighted(true);
                OnExecutionStateChanged?.Invoke(true, true);
                while (!stepGateOpen && stepMode)
                {
                    yield return null;
                }
                waitingForStep = false;
                OnExecutionStateChanged?.Invoke(true, false);
            }

            // 今回の1アクションを消費したので、次のアクション前で再び一時停止させる
            if (stepMode)
            {
                stepGateOpen = false;
            }
        }

        private IEnumerator ExecuteTrainRoutine()
        {
            isExecuting = true;
            executedStepsCount = 0;
            OnHoverChanged?.Invoke(null);
            OnExecutionStateChanged?.Invoke(true, false);

            if (player != null)
            {
                player.SetSpeedMultiplier(isFastForward ? 2.0f : 1.0f);
            }

            if (engineVisual != null)
            {
                yield return StartCoroutine(EngineDeparturePop());
            }

            yield return StartCoroutine(ExecuteRange(0, connectedBlocks.Count));

            foreach (var b in connectedBlocks)
            {
                if (b != null)
                {
                    b.SetHighlighted(false);
                    b.ResetRuntimeCount();
                }
            }

            isExecuting = false;
            stepMode = false;
            waitingForStep = false;
            executionCoroutine = null;
            OnExecutionStateChanged?.Invoke(false, false);
        }

        /// <summary>
        /// ループ（[くりかえし ×N 〜 ここまで]）・条件分岐（[まえカベ]）・単体回数指定（×N）を
        /// すべて再帰的に解釈・実行するインタプリタ。
        /// </summary>
        private IEnumerator ExecuteRange(int startIndex, int endExclusive)
        {
            int i = startIndex;
            while (i < endExclusive)
            {
                if (player == null || player.IsGoalReached || executedStepsCount >= MaxExecutionSteps)
                {
                    yield break;
                }

                TrainBlockItem block = connectedBlocks[i];
                if (block == null) { i++; continue; }

                if (block.CommandType == CommandType.LoopStart)
                {
                    int matchEnd = FindMatchingLoopEnd(i, endExclusive);
                    int times = Mathf.Max(2, block.RepeatCount);
                    FocusScrollOnIndex(i);

                    for (int iter = 0; iter < times; iter++)
                    {
                        if (player.IsGoalReached || executedStepsCount >= MaxExecutionSteps) break;
                        block.SetHighlighted(true);
                        block.ShowRuntimeCount(times - iter);
                        yield return new WaitForSeconds(0.10f);

                        yield return StartCoroutine(ExecuteRange(i + 1, matchEnd));
                    }

                    block.SetHighlighted(false);
                    block.ResetRuntimeCount();
                    i = (matchEnd < endExclusive) ? matchEnd + 1 : endExclusive;
                }
                else if (block.CommandType == CommandType.LoopEnd)
                {
                    // ペアのない余剰 End はスキップ
                    i++;
                }
                else if (block.CommandType == CommandType.IfWallAhead)
                {
                    yield return StartCoroutine(WaitStepGateIfNeeded(block));
                    FocusScrollOnIndex(i);
                    block.SetHighlighted(true);
                    bool wallDetected = player.IsPathBlockedAhead();
                    yield return new WaitForSeconds(0.16f / (isFastForward ? 2f : 1f));
                    block.SetHighlighted(false);

                    int bodyStart = i + 1;
                    int bodyEnd = GetSingleStatementEnd(bodyStart, endExclusive);

                    if (wallDetected)
                    {
                        Debug.Log("[TrainBlockBoard] センサー検知: まえにカベあり → 次の命令を実行！");
                        yield return StartCoroutine(ExecuteRange(bodyStart, bodyEnd));
                    }
                    else
                    {
                        Debug.Log("[TrainBlockBoard] センサー検知: まえにカベなし → 次の命令をスキップ");
                    }

                    i = bodyEnd;
                }
                else
                {
                    int reps = block.SupportsRepeatCount ? Mathf.Max(1, block.RepeatCount) : 1;
                    for (int r = 0; r < reps; r++)
                    {
                        if (player.IsGoalReached || executedStepsCount >= MaxExecutionSteps) break;

                        yield return StartCoroutine(WaitStepGateIfNeeded(block));

                        executedStepsCount++;
                        FocusScrollOnIndex(i);
                        block.SetHighlighted(true);
                        if (reps > 1) block.ShowRuntimeCount(reps - r);

                        yield return player.StartCoroutine(player.ExecuteCommand(block.CommandType));

                        if (player.IsGoalReached) break;
                        yield return new WaitForSeconds(0.12f / (isFastForward ? 2f : 1f));
                    }

                    block.SetHighlighted(false);
                    block.ResetRuntimeCount();
                    i++;
                }
            }
        }

        private int FindMatchingLoopEnd(int loopStartIndex, int limitExclusive)
        {
            int depth = 1;
            for (int j = loopStartIndex + 1; j < limitExclusive; j++)
            {
                if (connectedBlocks[j] == null) continue;
                if (connectedBlocks[j].CommandType == CommandType.LoopStart) depth++;
                else if (connectedBlocks[j].CommandType == CommandType.LoopEnd)
                {
                    depth--;
                    if (depth == 0) return j;
                }
            }
            return limitExclusive; // 閉じ忘れ時は終端まで自動補完
        }

        private int GetSingleStatementEnd(int stmtStart, int limitExclusive)
        {
            if (stmtStart >= limitExclusive) return limitExclusive;
            var next = connectedBlocks[stmtStart];
            if (next != null && next.CommandType == CommandType.LoopStart)
            {
                int matchEnd = FindMatchingLoopEnd(stmtStart, limitExclusive);
                return matchEnd < limitExclusive ? matchEnd + 1 : limitExclusive;
            }
            return stmtStart + 1;
        }

        private IEnumerator EngineDeparturePop()
        {
            Vector3 baseScale = engineVisual.localScale;
            float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = elapsed / duration;
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.16f;
                engineVisual.localScale = baseScale * s;
                elapsed += Time.deltaTime;
                yield return null;
            }
            engineVisual.localScale = baseScale;
        }

        public void StopExecution()
        {
            if (executionCoroutine != null)
            {
                StopCoroutine(executionCoroutine);
                executionCoroutine = null;
            }
            isExecuting = false;
            stepMode = false;
            waitingForStep = false;
            OnExecutionStateChanged?.Invoke(false, false);

            foreach (var b in connectedBlocks)
            {
                if (b != null)
                {
                    b.SetHighlighted(false);
                    b.ResetRuntimeCount();
                }
            }
        }

        public void StopAndClearTrain()
        {
            StopExecution();
            foreach (var b in connectedBlocks)
            {
                if (b != null) Destroy(b.gameObject);
            }
            connectedBlocks.Clear();
            railScrollOffsetX = 0f;
            OnTrainChanged?.Invoke(0);
        }

        private TrainBlockItem SpawnCommandBlock(CommandType type)
        {
            GameObject prefab = type switch
            {
                CommandType.MoveForward => moveBlockPrefab,
                CommandType.TurnRight => turnRightBlockPrefab,
                CommandType.TurnLeft => turnLeftBlockPrefab,
                CommandType.Jump => jumpBlockPrefab,
                CommandType.LoopStart => loopStartBlockPrefab,
                CommandType.LoopEnd => loopEndBlockPrefab,
                CommandType.IfWallAhead => ifWallBlockPrefab,
                CommandType.MoveUntilWall => moveUntilWallBlockPrefab,
                _ => moveBlockPrefab
            };

            if (prefab == null) return null;

            GameObject go = Instantiate(prefab, connectedContainer != null ? connectedContainer : railOrigin);
            go.name = $"Car_{type}_{connectedBlocks.Count}";
            TrainBlockItem item = go.GetComponent<TrainBlockItem>();
            if (item != null)
            {
                item.SetPaletteSource(false);
            }
            return item;
        }

        private void SpawnSnapSpark(Vector3 pos)
        {
            var go = new GameObject("SnapSpark");
            go.layer = LayerMask.NameToLayer("BlockUI");
            go.transform.position = pos + Vector3.up * 0.35f;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.3f;
            main.loop = false;
            main.startLifetime = 0.28f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.0f);
            main.startSize = 0.12f;
            main.startColor = new Color(1f, 0.92f, 0.35f);

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader urpParticles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (urpParticles != null) renderer.material = new Material(urpParticles);

            ps.Play();
            Destroy(go, 0.8f);
        }
    }
}
