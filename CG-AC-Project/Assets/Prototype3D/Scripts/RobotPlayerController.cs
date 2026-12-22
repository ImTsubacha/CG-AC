using System;
using System.Collections;
using UnityEngine;

namespace Prototype3D
{
    public enum CommandType
    {
        MoveForward,
        TurnRight,
        TurnLeft,
        Jump,
        LoopStart,
        LoopEnd,
        IfWallAhead,
        MoveUntilWall
    }

    /// <summary>
    /// 3Dロボット型プレイヤーコントローラー。
    /// 通常移動・回転・ジャンプ・壁まで前進に加え、
    /// 氷スライド・スイッチ＆扉・ベルトコンベア・ワープ・バッテリー回収・開閉壁連動に対応。
    /// </summary>
    public class RobotPlayerController : MonoBehaviour
    {
        [Header("移動設定")]
        [SerializeField] private float moveDistance = 1.0f;
        [SerializeField] private float moveDuration = 0.34f;
        [SerializeField] private float slideDuration = 0.17f;
        [SerializeField] private float conveyorDuration = 0.24f;
        [SerializeField] private float rotateDuration = 0.24f;
        [SerializeField] private float jumpDuration = 0.48f;
        [SerializeField] private float jumpArcHeight = 1.05f;
        [SerializeField] private float bumpDistance = 0.16f;
        [SerializeField] private float bumpDuration = 0.18f;
        [SerializeField] private float floorSurfaceY = 0.1f;

        [Header("アニメーション用ビジュアルルート")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private RobotTrailVisualizer trailVisualizer;

        private float speedMultiplier = 1.0f;

        public bool IsGoalReached { get; private set; }
        public float SpeedMultiplier => speedMultiplier;

        public void SetSpeedMultiplier(float multiplier)
        {
            speedMultiplier = Mathf.Clamp(multiplier, 0.5f, 4.0f);
        }

        public void SetTrailVisualizer(RobotTrailVisualizer visualizer)
        {
            trailVisualizer = visualizer;
        }

        public void ClearTrail()
        {
            if (trailVisualizer != null) trailVisualizer.ClearTrail();
        }

        public event Action OnGoalReached;
        public event Action OnBlocked;
        public event Action OnHazardHit;
        public event Action OnActionCompleted;
        public event Action<int> OnSwitchActivated;
        public event Action OnBatteryCollected;
        public event Action<string> OnNoticeMessage;

        private Func<bool> canClearGoalCheck;

        private void Awake()
        {
            if (visualRoot == null)
            {
                Transform found = transform.Find("VisualRoot");
                visualRoot = found != null ? found : transform;
            }
        }

        public void SetVisualRoot(Transform root)
        {
            visualRoot = root;
        }

        public void SetGoalCondition(Func<bool> condition)
        {
            canClearGoalCheck = condition;
        }

        public void ResetToStart(Vector3 startPos, Quaternion startRot, bool playDropIn = false)
        {
            StopAllCoroutines();
            Vector3 grounded = new Vector3(startPos.x, floorSurfaceY, startPos.z);
            transform.SetPositionAndRotation(grounded, startRot);
            ResetVisualPose();
            IsGoalReached = false;
            if (trailVisualizer != null) trailVisualizer.ResetTrail(grounded);

            if (playDropIn && gameObject.activeInHierarchy)
            {
                StartCoroutine(DropInAnimation());
            }
        }

        /// <summary>
        /// 目の前1マスが通行不可（壁・障害物・ステージ端/穴）なら true。
        /// </summary>
        public bool IsPathBlockedAhead()
        {
            return IsDirectionBlocked(transform.forward);
        }

        private bool IsDirectionBlocked(Vector3 dir)
        {
            int layerMask = GetNonPlayerLayerMask();
            Vector3 rayOrigin = transform.position + Vector3.up * 0.45f;

            if (Physics.Raycast(rayOrigin, dir, out RaycastHit hit, moveDistance, layerMask, QueryTriggerInteraction.Ignore))
            {
                ObstacleBase obs = hit.collider.GetComponentInParent<ObstacleBase>();
                if ((obs != null && obs.BlocksMovement) || hit.collider.CompareTag("Wall"))
                {
                    return true;
                }
            }

            Vector3 nextPos = transform.position + dir * moveDistance;
            if (!HasFloorAt(nextPos, layerMask))
            {
                return true;
            }

            return false;
        }

        public IEnumerator ExecuteCommand(CommandType command)
        {
            if (IsGoalReached) yield break;

            switch (command)
            {
                case CommandType.MoveForward:
                    yield return StartCoroutine(MoveForward());
                    OnActionCompleted?.Invoke();
                    break;
                case CommandType.TurnRight:
                    yield return StartCoroutine(Rotate(90f));
                    OnActionCompleted?.Invoke();
                    break;
                case CommandType.TurnLeft:
                    yield return StartCoroutine(Rotate(-90f));
                    OnActionCompleted?.Invoke();
                    break;
                case CommandType.Jump:
                    yield return StartCoroutine(JumpForward());
                    OnActionCompleted?.Invoke();
                    break;
                case CommandType.MoveUntilWall:
                    yield return StartCoroutine(MoveUntilWallRoutine());
                    break;
            }
        }

        private IEnumerator MoveForward()
        {
            if (IsDirectionBlocked(transform.forward))
            {
                Debug.Log("[Robot] 前方が塞がっているため前進できません。");
                OnBlocked?.Invoke();
                yield return StartCoroutine(BumpAnimation());
                yield break;
            }

            PrototypeSoundFX.Instance?.PlayStep();
            Vector3 startPos = transform.position;
            Vector3 targetPos = startPos + transform.forward * moveDistance;
            float dur = moveDuration / speedMultiplier;
            float elapsed = 0f;

            while (elapsed < dur)
            {
                float t = Mathf.Clamp01(elapsed / dur);
                float smooth = t * t * (3f - 2f * t);
                transform.position = Vector3.Lerp(startPos, targetPos, smooth);

                if (visualRoot != null && visualRoot != transform)
                {
                    float hop = Mathf.Sin(t * Mathf.PI) * 0.14f;
                    float tilt = Mathf.Sin(t * Mathf.PI) * 12f;
                    visualRoot.localPosition = new Vector3(0f, hop, 0f);
                    visualRoot.localRotation = Quaternion.Euler(tilt, 0f, 0f);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.position = targetPos;
            ResetVisualPose();
            if (trailVisualizer != null) trailVisualizer.AddPoint(targetPos, spawnDot: true);

            yield return StartCoroutine(ResolveCurrentTileAndGimmicks(transform.forward, allowWarp: true, chainDepth: 0));
        }

        private IEnumerator JumpForward()
        {
            int layerMask = GetNonPlayerLayerMask();
            Vector3 rayOrigin = transform.position + Vector3.up * 0.45f;

            // 1マス先の高い壁チェック（CanJumpOver=true のハードルはOK）
            if (Physics.Raycast(rayOrigin, transform.forward, out RaycastHit midHit, moveDistance, layerMask, QueryTriggerInteraction.Ignore))
            {
                ObstacleBase obs = midHit.collider.GetComponentInParent<ObstacleBase>();
                bool isHighWall = (obs != null && obs.BlocksMovement && !obs.CanJumpOver)
                                  || (obs == null && midHit.collider.CompareTag("Wall"));
                if (isHighWall)
                {
                    OnBlocked?.Invoke();
                    yield return StartCoroutine(BumpAnimation());
                    yield break;
                }
            }

            // 2マス先の着地先チェック
            Vector3 landingPos = transform.position + transform.forward * (moveDistance * 2f);
            Vector3 landingCheckCenter = new Vector3(landingPos.x, transform.position.y + 0.55f, landingPos.z);
            Collider[] landingObstacles = Physics.OverlapBox(
                landingCheckCenter,
                new Vector3(0.32f, 0.35f, 0.32f),
                Quaternion.identity,
                layerMask,
                QueryTriggerInteraction.Ignore);

            foreach (Collider col in landingObstacles)
            {
                ObstacleBase obs = col.GetComponentInParent<ObstacleBase>();
                if ((obs != null && obs.BlocksMovement) || col.CompareTag("Wall"))
                {
                    OnBlocked?.Invoke();
                    yield return StartCoroutine(BumpAnimation());
                    yield break;
                }
            }

            if (!HasFloorAt(landingPos, layerMask))
            {
                OnBlocked?.Invoke();
                yield return StartCoroutine(BumpAnimation());
                yield break;
            }

            PrototypeSoundFX.Instance?.PlayJump();
            if (WiimoteInputHub.Instance != null)
            {
                WiimoteInputHub.Instance.PulseRumble(0.08f);
            }

            Vector3 startPos = transform.position;
            float dur = jumpDuration / speedMultiplier;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                float t = Mathf.Clamp01(elapsed / dur);
                Vector3 horiz = Vector3.Lerp(startPos, landingPos, t);
                float arcY = 4f * jumpArcHeight * t * (1f - t);
                transform.position = horiz + Vector3.up * arcY;

                if (visualRoot != null && visualRoot != transform)
                {
                    float pitch = Mathf.Lerp(-16f, 18f, t);
                    visualRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.position = landingPos;
            ResetVisualPose();
            if (trailVisualizer != null) trailVisualizer.AddPoint(landingPos, spawnDot: true);

            // 着地スクワッシュ
            if (visualRoot != null && visualRoot != transform)
            {
                float sqTime = 0.10f;
                float e = 0f;
                while (e < sqTime)
                {
                    float u = e / sqTime;
                    float sy = 1f - Mathf.Sin(u * Mathf.PI) * 0.22f;
                    visualRoot.localScale = new Vector3(1f / Mathf.Sqrt(sy), sy, 1f / Mathf.Sqrt(sy));
                    e += Time.deltaTime;
                    yield return null;
                }
                ResetVisualPose();
            }

            yield return StartCoroutine(ResolveCurrentTileAndGimmicks(transform.forward, allowWarp: true, chainDepth: 0));
        }

        private IEnumerator MoveUntilWallRoutine()
        {
            const int safetyLimit = 12;
            int steps = 0;

            if (IsPathBlockedAhead())
            {
                OnBlocked?.Invoke();
                yield return StartCoroutine(BumpAnimation());
                OnActionCompleted?.Invoke();
                yield break;
            }

            while (steps < safetyLimit && !IsGoalReached && !IsPathBlockedAhead())
            {
                yield return StartCoroutine(MoveForward());
                OnActionCompleted?.Invoke();
                steps++;
            }
        }

        private IEnumerator Rotate(float angle)
        {
            PrototypeSoundFX.Instance?.PlayTurn();
            Quaternion startRot = transform.rotation;
            Quaternion targetRot = startRot * Quaternion.Euler(0f, angle, 0f);
            float dur = rotateDuration / speedMultiplier;
            float elapsed = 0f;

            while (elapsed < dur)
            {
                float t = Mathf.Clamp01(elapsed / dur);
                float smooth = t * t * (3f - 2f * t);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, smooth);

                if (visualRoot != null && visualRoot != transform)
                {
                    float hop = Mathf.Sin(t * Mathf.PI) * 0.08f;
                    visualRoot.localPosition = new Vector3(0f, hop, 0f);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.rotation = targetRot;
            ResetVisualPose();
        }

        /// <summary>
        /// 到着マスの全ギミック（バッテリー・スイッチ・ゴール・ワープ・氷・コンベア・ハザード）を連鎖解決する。
        /// </summary>
        private IEnumerator ResolveCurrentTileAndGimmicks(Vector3 moveDir, bool allowWarp, int chainDepth)
        {
            if (chainDepth > 12) yield break;

            int layerMask = GetNonPlayerLayerMask();

            // 1. バッテリー回収チェック
            Collider[] nearby = Physics.OverlapSphere(transform.position + Vector3.up * 0.45f, 0.38f, layerMask, QueryTriggerInteraction.Collide);
            foreach (var col in nearby)
            {
                var battery = col.GetComponentInParent<CollectibleBattery>();
                if (battery != null && battery.TryCollect())
                {
                    Debug.Log("[Robot] バッテリーを回収しました！");
                    PrototypeSoundFX.Instance?.PlayPickup();
                    SpawnSmallSpark(transform.position + Vector3.up * 0.5f, new Color(1f, 0.9f, 0.2f));
                    if (WiimoteInputHub.Instance != null) WiimoteInputHub.Instance.PulseRumble(0.10f);
                    OnBatteryCollected?.Invoke();
                }
            }

            // 2. 足元の床・特殊タイル・ゴール判定
            Vector3 origin = transform.position + Vector3.up * 0.8f;
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 1.5f, layerMask, QueryTriggerInteraction.Collide);

            SpecialTile specialTile = null;
            bool onGoal = false;

            foreach (RaycastHit h in hits)
            {
                if (h.collider.CompareTag("Goal"))
                {
                    onGoal = true;
                }

                if (specialTile == null)
                {
                    specialTile = h.collider.GetComponentInParent<SpecialTile>();
                }

                ObstacleBase obs = h.collider.GetComponentInParent<ObstacleBase>();
                if (obs != null && obs.ResetsPlayerOnEnter)
                {
                    OnHazardHit?.Invoke();
                    yield break;
                }
            }

            // 3. スイッチ床発動
            if (specialTile != null && specialTile.TileType == SpecialTileType.Switch)
            {
                if (specialTile.TryActivateSwitch())
                {
                    Debug.Log($"[Robot] スイッチON! (LinkID={specialTile.LinkId})");
                    PrototypeSoundFX.Instance?.PlaySwitch();
                    SpawnSmallSpark(transform.position + Vector3.up * 0.3f, new Color(1f, 0.35f, 0.25f));
                    if (WiimoteInputHub.Instance != null) WiimoteInputHub.Instance.PulseRumble(0.14f);
                    OnSwitchActivated?.Invoke(specialTile.LinkId);
                    OnNoticeMessage?.Invoke("スイッチON！ レーザーとびらが ひらいた！");
                    yield return new WaitForSeconds(0.18f / speedMultiplier);
                }
            }

            // 4. ゴール判定（バッテリー未回収ならロック通知）
            if (onGoal)
            {
                bool canClear = canClearGoalCheck == null || canClearGoalCheck.Invoke();
                if (canClear)
                {
                    IsGoalReached = true;
                    Debug.Log("[Robot] ★ ゴール到達！");
                    yield return StartCoroutine(GoalCelebration());
                    OnGoalReached?.Invoke();
                    yield break;
                }
                else
                {
                    Debug.Log("[Robot] バッテリーが残っているためゴールできません！");
                    OnNoticeMessage?.Invoke("バッテリーを ぜんぶ ひろってから ゴールしよう！");
                }
            }

            // 5. ワープポータル発動
            if (allowWarp && specialTile != null && specialTile.TileType == SpecialTileType.Warp)
            {
                SpecialTile dest = FindPairedWarp(specialTile);
                if (dest != null)
                {
                    Debug.Log($"[Robot] ワープ！ (LinkID={specialTile.LinkId})");
                    yield return StartCoroutine(WarpTransitionRoutine(dest.transform.position));
                    yield return StartCoroutine(ResolveCurrentTileAndGimmicks(moveDir, allowWarp: false, chainDepth: chainDepth + 1));
                    yield break;
                }
            }

            // 6. 氷の床スライド（進行方向が塞がるか通常床に着くまで滑る）
            if (specialTile != null && specialTile.TileType == SpecialTileType.Ice)
            {
                if (!IsDirectionBlocked(moveDir))
                {
                    yield return StartCoroutine(SlideStepRoutine(moveDir, slideDuration));
                    yield return StartCoroutine(ResolveCurrentTileAndGimmicks(moveDir, allowWarp: true, chainDepth: chainDepth + 1));
                    yield break;
                }
            }

            // 7. ベルトコンベア搬送（矢印方向へ自動1マス移動）
            if (specialTile != null && specialTile.TileType == SpecialTileType.Conveyor)
            {
                Vector3 convDir = specialTile.ConveyorWorldDirection;
                if (!IsDirectionBlocked(convDir))
                {
                    yield return StartCoroutine(SlideStepRoutine(convDir, conveyorDuration));
                    yield return StartCoroutine(ResolveCurrentTileAndGimmicks(convDir, allowWarp: true, chainDepth: chainDepth + 1));
                    yield break;
                }
            }
        }

        private SpecialTile FindPairedWarp(SpecialTile source)
        {
            SpecialTile[] all = FindObjectsByType<SpecialTile>(FindObjectsSortMode.None);
            foreach (var t in all)
            {
                if (t != source && t.TileType == SpecialTileType.Warp && t.LinkId == source.LinkId)
                {
                    return t;
                }
            }
            return null;
        }

        private IEnumerator SlideStepRoutine(Vector3 dir, float duration)
        {
            Vector3 startPos = transform.position;
            Vector3 targetPos = startPos + dir.normalized * moveDistance;
            float dur = duration / speedMultiplier;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                float t = Mathf.Clamp01(elapsed / dur);
                transform.position = Vector3.Lerp(startPos, targetPos, t);
                elapsed += Time.deltaTime;
                yield return null;
            }
            transform.position = targetPos;
            if (trailVisualizer != null) trailVisualizer.AddPoint(targetPos, spawnDot: false);
        }

        private IEnumerator WarpTransitionRoutine(Vector3 destinationTilePos)
        {
            PrototypeSoundFX.Instance?.PlayWarp();
            SpawnSmallSpark(transform.position + Vector3.up * 0.4f, new Color(0.75f, 0.35f, 1f));
            if (WiimoteInputHub.Instance != null) WiimoteInputHub.Instance.PulseRumble(0.14f);

            float half = 0.16f / speedMultiplier;
            float elapsed = 0f;
            while (elapsed < half)
            {
                float t = elapsed / half;
                if (visualRoot != null && visualRoot != transform)
                {
                    visualRoot.localScale = Vector3.Lerp(Vector3.one, Vector3.zero, t);
                    visualRoot.localRotation = Quaternion.Euler(0f, t * 240f, 0f);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.position = new Vector3(destinationTilePos.x, floorSurfaceY, destinationTilePos.z);
            if (trailVisualizer != null) trailVisualizer.AddPoint(transform.position, spawnDot: true);
            SpawnSmallSpark(transform.position + Vector3.up * 0.4f, new Color(0.35f, 0.9f, 1f));

            elapsed = 0f;
            while (elapsed < half)
            {
                float t = elapsed / half;
                if (visualRoot != null && visualRoot != transform)
                {
                    visualRoot.localScale = Vector3.Lerp(Vector3.zero, Vector3.one, t);
                    visualRoot.localRotation = Quaternion.Euler(0f, (1f - t) * 240f, 0f);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            ResetVisualPose();
        }

        private void SpawnSmallSpark(Vector3 pos, Color color)
        {
            var go = new GameObject("GimmickSpark");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.35f;
            main.loop = false;
            main.startLifetime = 0.35f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            main.startSize = 0.10f;
            main.startColor = color;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader urpParticles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (urpParticles != null) renderer.material = new Material(urpParticles);

            ps.Play();
            Destroy(go, 1.0f);
        }

        private bool HasFloorAt(Vector3 worldPos, int layerMask)
        {
            Vector3 floorCheckOrigin = new Vector3(worldPos.x, floorSurfaceY + 0.8f, worldPos.z);
            Debug.DrawRay(floorCheckOrigin, Vector3.down * 1.5f, Color.cyan, 1.0f);
            return Physics.Raycast(floorCheckOrigin, Vector3.down, out _, 1.5f, layerMask, QueryTriggerInteraction.Collide);
        }

        private IEnumerator BumpAnimation()
        {
            PrototypeSoundFX.Instance?.PlayBump();
            if (WiimoteInputHub.Instance != null)
            {
                WiimoteInputHub.Instance.PulseRumble(0.16f);
            }

            Vector3 startPos = transform.position;
            Vector3 bumpPos = startPos + transform.forward * bumpDistance;
            float half = (bumpDuration * 0.5f) / speedMultiplier;

            float elapsed = 0f;
            while (elapsed < half)
            {
                float t = elapsed / half;
                transform.position = Vector3.Lerp(startPos, bumpPos, t);
                if (visualRoot != null && visualRoot != transform)
                {
                    visualRoot.localRotation = Quaternion.Euler(-14f * t, 0f, 0f);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < half)
            {
                float t = elapsed / half;
                transform.position = Vector3.Lerp(bumpPos, startPos, t);
                if (visualRoot != null && visualRoot != transform)
                {
                    visualRoot.localRotation = Quaternion.Euler(-14f * (1f - t), 0f, 0f);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.position = startPos;
            ResetVisualPose();
        }

        private IEnumerator GoalCelebration()
        {
            if (WiimoteInputHub.Instance != null)
            {
                WiimoteInputHub.Instance.PulseRumble(0.28f);
            }

            Quaternion baseRot = transform.rotation;
            float totalDuration = 0.65f;
            float elapsed = 0f;

            while (elapsed < totalDuration)
            {
                float t = Mathf.Clamp01(elapsed / totalDuration);
                float hop = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * 0.35f;
                if (visualRoot != null && visualRoot != transform)
                {
                    visualRoot.localPosition = new Vector3(0f, hop, 0f);
                    visualRoot.localRotation = Quaternion.Euler(0f, t * 360f, 0f);
                }
                else
                {
                    transform.rotation = baseRot * Quaternion.Euler(0f, t * 360f, 0f);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            transform.rotation = baseRot;
            ResetVisualPose();
        }

        private IEnumerator DropInAnimation()
        {
            if (visualRoot == null || visualRoot == transform) yield break;

            float duration = 0.35f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                float y = Mathf.Lerp(1.8f, 0f, ease);
                float squash = t > 0.8f ? 1f - Mathf.Sin((t - 0.8f) / 0.2f * Mathf.PI) * 0.18f : 1f;
                visualRoot.localPosition = new Vector3(0f, y, 0f);
                visualRoot.localScale = new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash));
                elapsed += Time.deltaTime;
                yield return null;
            }

            ResetVisualPose();
        }

        private void ResetVisualPose()
        {
            if (visualRoot != null && visualRoot != transform)
            {
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.identity;
                visualRoot.localScale = Vector3.one;
            }
        }

        private int GetNonPlayerLayerMask()
        {
            int mask = Physics.DefaultRaycastLayers;
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer != -1) mask &= ~(1 << playerLayer);
            int blockUiLayer = LayerMask.NameToLayer("BlockUI");
            if (blockUiLayer != -1) mask &= ~(1 << blockUiLayer);
            return mask;
        }
    }
}
