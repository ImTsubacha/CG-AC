using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Prototype3D
{
    /// <summary>
    /// 画面上部＆下部の軽量HUD。
    /// 多ステージ切替、ヒント表示、ホバー説明ツールチップ、ゴミ箱ゾーン、
    /// 1コマ実行・2倍速・真上視点・音ON/OFF・クリアバナー・Wiiカーソルを管理する。
    /// </summary>
    public class PrototypeHUD : MonoBehaviour
    {
        [Header("システム参照")]
        [SerializeField] private StageTransitionManager stageManager;
        [SerializeField] private TrainBlockBoard blockBoard;
        [SerializeField] private PrototypeOrbitalCamera orbitalCamera;

        [Header("常設HUD")]
        [SerializeField] private TMP_Text stageTitleText;
        [SerializeField] private TMP_Text stageHintText;
        [SerializeField] private TMP_Text blockCountText;
        [SerializeField] private TMP_Text stageIndexText;
        [SerializeField] private TMP_Text inputStatusText;
        [SerializeField] private TMP_Text noticeText;
        [SerializeField] private GameObject noticeBanner;
        [SerializeField] private RectTransform wiimoteCursorRect;

        [Header("UX拡張 UI（ホバー説明・ゴミ箱・各種トグル）")]
        [SerializeField] private GameObject hoverTooltipPanel;
        [SerializeField] private TMP_Text hoverTooltipText;
        [SerializeField] private GameObject trashZonePanel;
        [SerializeField] private Image trashZoneImage;
        [SerializeField] private TMP_Text trashZoneText;
        [SerializeField] private TMP_Text executeButtonText;
        [SerializeField] private TMP_Text speedButtonText;
        [SerializeField] private Image speedButtonImage;
        [SerializeField] private TMP_Text viewModeButtonText;
        [SerializeField] private TMP_Text muteButtonText;

        [Header("パレットタブ表示")]
        [SerializeField] private Image motionTabImage;
        [SerializeField] private Image controlTabImage;

        [Header("クリアバナー")]
        [SerializeField] private GameObject clearPanel;
        [SerializeField] private TMP_Text clearTitleText;
        [SerializeField] private TMP_Text clearStarsText;
        [SerializeField] private TMP_Text clearDetailText;

        private StageInfo currentStageInfo;
        private StageMetaHint currentStageHint;
        private int currentIndex;
        private int totalStages = 10;
        private int collectedBatteries;
        private int totalBatteries;
        private Coroutine noticeCoroutine;

        private void OnEnable()
        {
            if (stageManager != null)
            {
                stageManager.OnStageLoaded += HandleStageLoaded;
                stageManager.OnStageCleared += HandleStageCleared;
                stageManager.OnBatteryProgressChanged += HandleBatteryProgress;
                stageManager.OnNotice += HandleNotice;
            }
            if (blockBoard != null)
            {
                blockBoard.OnTrainChanged += HandleTrainChanged;
                blockBoard.OnPaletteTabChanged += HandlePaletteTabChanged;
                blockBoard.OnHoverChanged += HandleHoverChanged;
                blockBoard.OnDragStateChanged += HandleDragStateChanged;
                blockBoard.OnSpeedChanged += HandleSpeedChanged;
                blockBoard.OnExecutionStateChanged += HandleExecutionStateChanged;
            }
            if (orbitalCamera != null)
            {
                orbitalCamera.OnViewModeChanged += HandleViewModeChanged;
            }
        }

        private void OnDisable()
        {
            if (stageManager != null)
            {
                stageManager.OnStageLoaded -= HandleStageLoaded;
                stageManager.OnStageCleared -= HandleStageCleared;
                stageManager.OnBatteryProgressChanged -= HandleBatteryProgress;
                stageManager.OnNotice -= HandleNotice;
            }
            if (blockBoard != null)
            {
                blockBoard.OnTrainChanged -= HandleTrainChanged;
                blockBoard.OnPaletteTabChanged -= HandlePaletteTabChanged;
                blockBoard.OnHoverChanged -= HandleHoverChanged;
                blockBoard.OnDragStateChanged -= HandleDragStateChanged;
                blockBoard.OnSpeedChanged -= HandleSpeedChanged;
                blockBoard.OnExecutionStateChanged -= HandleExecutionStateChanged;
            }
            if (orbitalCamera != null)
            {
                orbitalCamera.OnViewModeChanged -= HandleViewModeChanged;
            }
        }

        private void Start()
        {
            if (clearPanel != null) clearPanel.SetActive(false);
            if (noticeBanner != null) noticeBanner.SetActive(false);
            if (hoverTooltipPanel != null) hoverTooltipPanel.SetActive(false);
            if (trashZonePanel != null) trashZonePanel.SetActive(false);

            HandlePaletteTabChanged(blockBoard != null ? blockBoard.CurrentPaletteTab : 0);
            HandleSpeedChanged(blockBoard != null && blockBoard.IsFastForward);
            HandleViewModeChanged(orbitalCamera != null && orbitalCamera.IsTopDownMode);
            RefreshMuteText();
            RefreshTexts();
        }

        private void Update()
        {
            var hub = WiimoteInputHub.Instance;
            if (wiimoteCursorRect != null)
            {
                bool showVirtualCursor = hub != null && hub.UsingIrPointer;
                wiimoteCursorRect.gameObject.SetActive(showVirtualCursor);
                if (showVirtualCursor)
                {
                    wiimoteCursorRect.position = hub.PointerScreenPosition;
                }
            }

            if (inputStatusText != null)
            {
                bool connected = hub != null && hub.IsWiimoteConnected;
                inputStatusText.text = connected
                    ? "Wiiリモコン接続中 | A/B:つかむ・回数切替  十字:視点/ズーム  +:出発"
                    : "左ドラッグ:連結 | 車両クリック:回数×N | 右ドラッグ/ホイール:視点・ズーム | V:真上";
            }
        }

        // UIボタン用コールバック
        public void OnClickExecute() => blockBoard?.ExecuteTrain();
        public void OnClickStep() => blockBoard?.ExecuteNextStep();
        public void OnClickToggleSpeed() => blockBoard?.ToggleSpeed();
        public void OnClickToggleViewMode()
        {
            orbitalCamera?.ToggleTopDownView();
            PrototypeSoundFX.Instance?.PlayCountTick();
        }
        public void OnClickToggleMute()
        {
            PrototypeSoundFX.Instance?.ToggleMute();
            RefreshMuteText();
        }
        public void OnClickResetPlayer()
        {
            if (clearPanel != null) clearPanel.SetActive(false);
            stageManager?.ResetPlayerOnly();
        }
        public void OnClickClearTrain()
        {
            if (clearPanel != null) clearPanel.SetActive(false);
            blockBoard?.StopAndClearTrain();
            stageManager?.ResetPlayerOnly();
        }
        public void OnClickStage(int index)
        {
            if (clearPanel != null) clearPanel.SetActive(false);
            stageManager?.LoadStage(index);
        }
        public void OnClickPrevStage()
        {
            if (clearPanel != null) clearPanel.SetActive(false);
            stageManager?.PreviousStage();
        }
        public void OnClickNextStage()
        {
            if (clearPanel != null) clearPanel.SetActive(false);
            stageManager?.NextStage();
        }
        public void OnClickPaletteTab(int tabIndex) => blockBoard?.SetPaletteTab(tabIndex);
        public void OnClickScrollRail(int dir) => blockBoard?.ScrollRail(dir);

        private void HandleHoverChanged(TrainBlockItem item)
        {
            if (hoverTooltipPanel == null || hoverTooltipText == null) return;
            if (item == null)
            {
                hoverTooltipPanel.SetActive(false);
                return;
            }

            string desc = GetCommandDescription(item.CommandType, !item.IsPaletteSource);
            hoverTooltipText.text = desc;
            hoverTooltipPanel.SetActive(true);
        }

        private static string GetCommandDescription(CommandType type, bool isConnected)
        {
            string clickHint = isConnected ? "（クリックで ×1〜×5）" : "";
            return type switch
            {
                CommandType.MoveForward => $"【すすむ】 まえに 1マス すすむよ {clickHint}",
                CommandType.TurnRight => $"【みぎ】 そのばで みぎに 90ど むくよ {clickHint}",
                CommandType.TurnLeft => $"【ひだり】 そのばで ひだりに 90ど むくよ {clickHint}",
                CommandType.Jump => $"【ジャンプ】 ハードルや 1マスあなを とびこえて 2マスさきへ！ {clickHint}",
                CommandType.LoopStart => "【くりかえし】 『ここまで』の あいだの ブロックを ×N回 くりかえすよ（クリックで回数変更）",
                CommandType.LoopEnd => "【ここまで】 『くりかえし』の おわりを しめす ブロックだよ",
                CommandType.IfWallAhead => "【まえカベ (If)】 まえに カベがあるときだけ、つぎの1こ（または くりかえし）を うごかすよ",
                CommandType.MoveUntilWall => "【カベまで】 まえに カベや ゴールが くるまで ずっと すすむよ",
                _ => ""
            };
        }

        private void HandleDragStateChanged(bool isDragging, bool overDeleteZone)
        {
            if (trashZonePanel == null) return;
            trashZonePanel.SetActive(isDragging);
            if (!isDragging) return;

            if (trashZoneImage != null)
            {
                trashZoneImage.color = overDeleteZone
                    ? new Color(0.92f, 0.20f, 0.20f, 0.96f)
                    : new Color(0.42f, 0.16f, 0.18f, 0.85f);
            }
            if (trashZoneText != null)
            {
                trashZoneText.text = overDeleteZone
                    ? "ゴミばこ：いま はなすと けす！"
                    : "ゴミばこ（せんろの そとで はなすと けす）";
            }
            trashZonePanel.transform.localScale = overDeleteZone ? Vector3.one * 1.07f : Vector3.one;
        }

        private void HandleSpeedChanged(bool fast)
        {
            if (speedButtonText != null) speedButtonText.text = fast ? "2x" : "1x";
            if (speedButtonImage != null)
            {
                speedButtonImage.color = fast
                    ? new Color(0.92f, 0.56f, 0.12f, 1f)
                    : new Color(0.24f, 0.32f, 0.46f, 1f);
            }
        }

        private void HandleExecutionStateChanged(bool running, bool waitingStep)
        {
            if (executeButtonText != null)
            {
                executeButtonText.text = waitingStep ? "つづき！" : (running ? "うごき中" : "出発！");
            }
        }

        private void HandleViewModeChanged(bool topDown)
        {
            if (viewModeButtonText != null)
            {
                viewModeButtonText.text = topDown ? "視点: まうえ" : "視点: ななめ";
            }
        }

        private void RefreshMuteText()
        {
            if (muteButtonText != null)
            {
                bool muted = PrototypeSoundFX.Instance != null && PrototypeSoundFX.Instance.IsMuted;
                muteButtonText.text = muted ? "音: OFF" : "音: ON";
            }
        }

        private void HandlePaletteTabChanged(int activeTab)
        {
            if (motionTabImage != null)
            {
                motionTabImage.color = activeTab == 0
                    ? new Color(0.20f, 0.72f, 0.36f, 1f)
                    : new Color(0.18f, 0.24f, 0.34f, 0.9f);
            }
            if (controlTabImage != null)
            {
                controlTabImage.color = activeTab == 1
                    ? new Color(0.90f, 0.68f, 0.14f, 1f)
                    : new Color(0.18f, 0.24f, 0.34f, 0.9f);
            }
        }

        private void HandleStageLoaded(StageInfo info, StageMetaHint hint, int index, int total)
        {
            currentStageInfo = info;
            currentStageHint = hint;
            currentIndex = index;
            totalStages = Mathf.Max(1, total);
            if (clearPanel != null) clearPanel.SetActive(false);
            RefreshTexts();
        }

        private void HandleBatteryProgress(int collected, int total)
        {
            collectedBatteries = collected;
            totalBatteries = total;
            RefreshTexts();
        }

        private void HandleNotice(string msg)
        {
            if (noticeBanner == null || noticeText == null) return;
            if (noticeCoroutine != null) StopCoroutine(noticeCoroutine);
            noticeCoroutine = StartCoroutine(ShowNoticeRoutine(msg));
        }

        private IEnumerator ShowNoticeRoutine(string msg)
        {
            noticeText.text = msg;
            noticeBanner.SetActive(true);
            yield return new WaitForSeconds(2.4f);
            noticeBanner.SetActive(false);
            noticeCoroutine = null;
        }

        private void HandleTrainChanged(int count)
        {
            RefreshTexts();
        }

        private void HandleStageCleared(StageInfo info, int usedBlocks, int stars)
        {
            if (clearPanel != null) clearPanel.SetActive(true);
            if (clearTitleText != null)
            {
                clearTitleText.text = info != null ? $"{info.StageName} クリア！" : "ステージ クリア！";
            }
            if (clearStarsText != null)
            {
                string filled = new string('★', Mathf.Clamp(stars, 1, 3));
                string empty = new string('☆', 3 - Mathf.Clamp(stars, 1, 3));
                clearStarsText.text = filled + empty;
            }
            if (clearDetailText != null)
            {
                int par = info != null ? info.ParBlockCount : 6;
                clearDetailText.text = $"つないだブロック: {usedBlocks} こ（もくひょう: {par} こ以内）";
            }
        }

        private void RefreshTexts()
        {
            if (stageTitleText != null)
            {
                stageTitleText.text = currentStageInfo != null
                    ? currentStageInfo.StageName
                    : "3D ブロック列車迷路";
            }
            if (stageHintText != null)
            {
                stageHintText.text = currentStageHint != null
                    ? $"[{currentStageHint.GimmickTag}] {currentStageHint.HintMessage}"
                    : "ブロックをつないで ゴールをめざそう！";
            }
            if (blockCountText != null)
            {
                int count = blockBoard != null ? blockBoard.CommandCount : 0;
                int par = currentStageInfo != null ? currentStageInfo.ParBlockCount : 6;
                string batteryPart = totalBatteries > 0 ? $"  |  バッテリー: {collectedBatteries}/{totalBatteries}" : "";
                blockCountText.text = $"ブロック: {count} / もくひょう {par}{batteryPart}";
            }
            if (stageIndexText != null)
            {
                stageIndexText.text = $"{currentIndex + 1} / {totalStages}";
            }
        }
    }
}
