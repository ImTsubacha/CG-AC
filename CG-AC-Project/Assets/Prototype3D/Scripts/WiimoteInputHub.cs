using System.Collections;
using UnityEngine;
using WiimoteApi;

namespace Prototype3D
{
    /// <summary>
    /// Wiiリモコン入力とマウス/キーボード入力を一元管理するハブ。
    /// Wiiリモコン未接続時はマウス＋キーボードで完全に同じ操作が可能。
    /// </summary>
    public class WiimoteInputHub : MonoBehaviour
    {
        public static WiimoteInputHub Instance { get; private set; }

        [Header("Wiiリモコン設定")]
        [SerializeField] private bool autoReconnect = true;
        [SerializeField] private float reconnectInterval = 2.0f;
        [SerializeField] private float pointerSmoothSpeed = 20f;
        [SerializeField] private float shakeThreshold = 2.4f;
        [SerializeField] private float shakeCooldown = 1.0f;

        private Wiimote wiimote;
        private float reconnectTimer;
        private float lastShakeTime = -10f;
        private Coroutine rumbleCoroutine;

        private bool lastA;
        private bool lastB;
        private bool lastPlus;
        private bool lastMinus;

        public bool IsWiimoteConnected => wiimote != null;
        public bool UsingIrPointer { get; private set; }

        /// <summary>現在のポインター座標（スクリーン座標）</summary>
        public Vector2 PointerScreenPosition { get; private set; }

        /// <summary>掴みボタン（マウス左クリック または Wiiリモコン A / B）</summary>
        public bool GrabDown { get; private set; }
        public bool GrabHeld { get; private set; }
        public bool GrabUp { get; private set; }

        /// <summary>3Dカメラ水平回転入力（-1 〜 +1）</summary>
        public float HorizontalInput { get; private set; }

        /// <summary>3Dカメラズーム入力（+で寄る / -で引く）</summary>
        public float ZoomInput { get; private set; }

        /// <summary>実行トリガー（Wiiリモコン＋ボタン / リモコン振り）</summary>
        public bool ExecuteTriggered { get; private set; }

        /// <summary>リセットトリガー（Wiiリモコン−ボタン / キーボードR）</summary>
        public bool ResetTriggered { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            PointerScreenPosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        }

        private void Start()
        {
            TryConnectWiimote();
        }

        private void Update()
        {
            // Wiiリモコン自動接続
            if (wiimote == null && autoReconnect)
            {
                reconnectTimer += Time.unscaledDeltaTime;
                if (reconnectTimer >= reconnectInterval)
                {
                    reconnectTimer = 0f;
                    TryConnectWiimote();
                }
            }

            // Wiiリモコンデータ読み込み（シーン内でここ1箇所だけに統一）
            bool wiiA = false, wiiB = false, wiiPlus = false, wiiMinus = false;
            bool wiiADown = false, wiiBDown = false, wiiAUp = false, wiiBUp = false;
            bool wiiPlusDown = false, wiiMinusDown = false;
            bool wiiShake = false;
            float wiiHoriz = 0f;
            float wiiZoom = 0f;
            UsingIrPointer = false;

            if (wiimote != null)
            {
                int ret;
                do
                {
                    ret = wiimote.ReadWiimoteData();
                } while (ret > 0);

                wiiA = wiimote.Button.a;
                wiiB = wiimote.Button.b;
                wiiPlus = wiimote.Button.plus;
                wiiMinus = wiimote.Button.minus;

                wiiADown = wiiA && !lastA;
                wiiBDown = wiiB && !lastB;
                wiiAUp = !wiiA && lastA;
                wiiBUp = !wiiB && lastB;
                wiiPlusDown = wiiPlus && !lastPlus;
                wiiMinusDown = wiiMinus && !lastMinus;

                if (wiimote.Button.d_left) wiiHoriz -= 1f;
                if (wiimote.Button.d_right) wiiHoriz += 1f;
                if (wiimote.Button.d_up || wiimote.Button.one) wiiZoom += 1f;
                if (wiimote.Button.d_down || wiimote.Button.two) wiiZoom -= 1f;

                // IRポインター取得
                float[] pointer = wiimote.Ir.GetPointingPosition();
                if (pointer != null && pointer.Length >= 2 &&
                    pointer[0] >= 0f && pointer[0] <= 1f &&
                    pointer[1] >= 0f && pointer[1] <= 1f)
                {
                    Vector2 targetScreen = new Vector2(pointer[0] * Screen.width, pointer[1] * Screen.height);
                    PointerScreenPosition = Vector2.Lerp(PointerScreenPosition, targetScreen, Time.unscaledDeltaTime * pointerSmoothSpeed);
                    UsingIrPointer = true;
                }

                // 加速度による「振って実行」検知
                float[] accel = wiimote.Accel.GetCalibratedAccelData();
                if (accel != null && accel.Length >= 3)
                {
                    float mag = Mathf.Sqrt(accel[0] * accel[0] + accel[1] * accel[1] + accel[2] * accel[2]);
                    if (mag > shakeThreshold && Time.unscaledTime - lastShakeTime > shakeCooldown)
                    {
                        wiiShake = true;
                        lastShakeTime = Time.unscaledTime;
                    }
                }

                lastA = wiiA;
                lastB = wiiB;
                lastPlus = wiiPlus;
                lastMinus = wiiMinus;
            }

            // マウス位置フォールバック（IRポインターが無効なとき）
            if (!UsingIrPointer)
            {
                PointerScreenPosition = Input.mousePosition;
            }

            // 掴み入力統合（マウス左クリック OR Wiiリモコン A / B）
            bool mouseDown = Input.GetMouseButtonDown(0);
            bool mouseHeld = Input.GetMouseButton(0);
            bool mouseUp = Input.GetMouseButtonUp(0);

            bool prevGrab = GrabHeld;
            GrabHeld = mouseHeld || wiiA || wiiB;
            GrabDown = mouseDown || wiiADown || wiiBDown || (GrabHeld && !prevGrab);
            GrabUp = mouseUp || wiiAUp || wiiBUp || (!GrabHeld && prevGrab);

            // カメラ水平回転入力統合
            float keyHoriz = Input.GetAxisRaw("Horizontal");
            HorizontalInput = Mathf.Clamp(keyHoriz + wiiHoriz, -1f, 1f);

            // カメラズーム入力統合（マウスホイール / 上下・Q・E / Wiiリモコン上下・1・2）
            float scroll = Input.mouseScrollDelta.y * 4.5f;
            float keyZoom = 0f;
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.E)) keyZoom += 1f;
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.Q)) keyZoom -= 1f;
            ZoomInput = scroll + keyZoom + wiiZoom;

            // 実行 / リセット
            ExecuteTriggered = wiiPlusDown || wiiShake;
            ResetTriggered = wiiMinusDown || Input.GetKeyDown(KeyCode.R);
        }

        public void PulseRumble(float duration = 0.12f)
        {
            if (wiimote == null) return;
            if (rumbleCoroutine != null) StopCoroutine(rumbleCoroutine);
            rumbleCoroutine = StartCoroutine(RumbleRoutine(duration));
        }

        private IEnumerator RumbleRoutine(float duration)
        {
            wiimote.RumbleOn = true;
            wiimote.SendStatusInfoRequest();
            yield return new WaitForSecondsRealtime(duration);
            if (wiimote != null)
            {
                wiimote.RumbleOn = false;
                wiimote.SendStatusInfoRequest();
            }
            rumbleCoroutine = null;
        }

        private void TryConnectWiimote()
        {
            WiimoteManager.FindWiimotes();
            if (WiimoteManager.HasWiimote())
            {
                wiimote = WiimoteManager.Wiimotes[0];
                wiimote.SendPlayerLED(true, false, false, false);
                wiimote.SetupIRCamera(IRDataType.BASIC);
                Debug.Log("[WiimoteInputHub] Wiiリモコン接続完了（IR＋ボタン待機中）");
            }
        }

        private void OnApplicationQuit()
        {
            if (wiimote != null)
            {
                wiimote.RumbleOn = false;
                WiimoteManager.Cleanup(wiimote);
                wiimote = null;
            }
        }
    }
}
