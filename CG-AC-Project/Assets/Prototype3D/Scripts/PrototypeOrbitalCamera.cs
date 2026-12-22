using UnityEngine;

namespace Prototype3D
{
    /// <summary>
    /// 上部3D迷路用の360度回転＆ズーム対応カメラ。
    /// ステージ全体が大きく見やすく収まるよう基準距離を最適化し、
    /// マウスホイール / W・S・上下キー / Wiiリモコン1・2ボタンで自由に寄り引きできる。
    /// </summary>
    public class PrototypeOrbitalCamera : MonoBehaviour
    {
        [Header("ターゲット設定")]
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 5.0f;
        [SerializeField] private float height = 3.6f;

        [Header("見やすさ・ズーム設定")]
        [SerializeField] private float stageFramingScale = 0.72f; // StageInfo推奨値から見やすく寄せる係数
        [SerializeField] private float zoomSpeed = 4.0f;
        [SerializeField] private float minZoomMultiplier = 0.55f;
        [SerializeField] private float maxZoomMultiplier = 1.55f;

        [Header("操作設定")]
        [SerializeField] private float rotateSpeed = 100.0f;
        [SerializeField] private float mouseDragSpeed = 0.35f;
        [SerializeField] private float smoothSpeed = 6.5f;
        [SerializeField] private float celebrationRotateSpeed = 38.0f;

        private float currentAngle = 0f;
        private float baseDistance;
        private float baseHeight;
        private float zoomMultiplier = 1.0f;
        private Vector3 currentLookTarget;
        private bool isCelebrationMode;
        private bool isTopDownMode;
        private Transform celebrationFocus;
        private Vector3 lastMousePos;

        public bool IsTopDownMode => isTopDownMode;

        public event System.Action<bool> OnViewModeChanged;

        public void ToggleTopDownView()
        {
            SetTopDownMode(!isTopDownMode);
        }

        public void SetTopDownMode(bool topDown)
        {
            isTopDownMode = topDown;
            OnViewModeChanged?.Invoke(isTopDownMode);
        }

        private void Start()
        {
            baseDistance = distance;
            baseHeight = height;
            if (target != null)
            {
                currentLookTarget = target.position;
            }
        }

        public void SetStageView(Transform newTarget, float newDistance, float newHeight, bool resetAngle = false)
        {
            target = newTarget;
            baseDistance = newDistance * stageFramingScale;
            baseHeight = newHeight * stageFramingScale;
            zoomMultiplier = 1.0f;
            isCelebrationMode = false;
            celebrationFocus = null;
            if (resetAngle)
            {
                currentAngle = 0f;
            }
        }

        public void SetCelebrationMode(bool enabled, Transform focusTarget = null)
        {
            isCelebrationMode = enabled;
            celebrationFocus = focusTarget;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (isCelebrationMode)
            {
                currentAngle += celebrationRotateSpeed * Time.deltaTime;
            }
            else
            {
                float horiz = WiimoteInputHub.Instance != null
                    ? WiimoteInputHub.Instance.HorizontalInput
                    : Input.GetAxisRaw("Horizontal");
                currentAngle += horiz * rotateSpeed * Time.deltaTime;

                float zoomIn = WiimoteInputHub.Instance != null
                    ? WiimoteInputHub.Instance.ZoomInput
                    : Input.mouseScrollDelta.y * 4.5f;
                if (Mathf.Abs(zoomIn) > 0.001f)
                {
                    zoomMultiplier = Mathf.Clamp(
                        zoomMultiplier - zoomIn * zoomSpeed * 0.18f * Time.deltaTime,
                        minZoomMultiplier,
                        maxZoomMultiplier);
                }

                // PC操作用：マウス右ドラッグでも自由に360°見回せる
                if (Input.GetMouseButtonDown(1))
                {
                    lastMousePos = Input.mousePosition;
                }
                else if (Input.GetMouseButton(1))
                {
                    float dx = Input.mousePosition.x - lastMousePos.x;
                    currentAngle += dx * mouseDragSpeed;
                    lastMousePos = Input.mousePosition;
                }
            }

            if (!isCelebrationMode && Input.GetKeyDown(KeyCode.V))
            {
                ToggleTopDownView();
            }

            float targetDist = baseDistance * zoomMultiplier;
            float targetHeight = baseHeight * zoomMultiplier;

            float desiredDist;
            float desiredHeight;
            if (isCelebrationMode)
            {
                desiredDist = Mathf.Max(3.4f, baseDistance * 0.68f);
                desiredHeight = Mathf.Max(2.5f, baseHeight * 0.70f);
            }
            else if (isTopDownMode)
            {
                // 真上ビュー：ほぼ垂直からステージ全体を見下ろす（ジンバルロック防止のため微小オフセット）
                desiredDist = 0.45f;
                desiredHeight = Mathf.Max(5.8f, baseDistance * 1.48f * zoomMultiplier);
            }
            else
            {
                desiredDist = targetDist;
                desiredHeight = targetHeight;
            }

            Vector3 desiredLook = (isCelebrationMode && celebrationFocus != null)
                ? celebrationFocus.position + Vector3.up * 0.35f
                : target.position + Vector3.up * (isTopDownMode ? 0.0f : 0.25f);

            distance = Mathf.Lerp(distance, desiredDist, Time.deltaTime * smoothSpeed);
            height = Mathf.Lerp(height, desiredHeight, Time.deltaTime * smoothSpeed);
            currentLookTarget = Vector3.Lerp(currentLookTarget, desiredLook, Time.deltaTime * smoothSpeed);

            Quaternion rot = Quaternion.Euler(0f, currentAngle, 0f);
            Vector3 offset = new Vector3(0f, height, -distance);
            transform.position = rot * offset + currentLookTarget;
            transform.LookAt(currentLookTarget);
        }
    }
}
