using System.Collections;
using UnityEngine;
using TMPro;

namespace Prototype3D
{
    /// <summary>
    /// 3D列車型コマンドブロック1車両分のコンポーネント。
    /// 掴み状態・連結バウンス・実行中ハイライト・回数バッジ（×1〜×5）を管理する。
    /// </summary>
    public class TrainBlockItem : MonoBehaviour
    {
        [Header("ブロック設定")]
        [SerializeField] private CommandType commandType = CommandType.MoveForward;
        [SerializeField] private bool isPaletteSource = false;
        [SerializeField] private int repeatCount = 1;

        [Header("ビジュアル参照")]
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private GameObject countBadgeRoot;
        [SerializeField] private TMP_Text countBadgeText;

        private Vector3 baseLocalScale = Vector3.one;
        private Color baseColor = Color.white;
        private MaterialPropertyBlock propBlock;
        private Coroutine bounceCoroutine;
        private bool isGrabbed;

        public CommandType CommandType => commandType;
        public bool IsPaletteSource => isPaletteSource;
        public int RepeatCount => repeatCount;

        public bool SupportsRepeatCount =>
            commandType == CommandType.MoveForward ||
            commandType == CommandType.TurnRight ||
            commandType == CommandType.TurnLeft ||
            commandType == CommandType.Jump ||
            commandType == CommandType.LoopStart;

        private int MinRepeatCount => commandType == CommandType.LoopStart ? 2 : 1;
        private int MaxRepeatCount => 5;

        private void Awake()
        {
            if (bodyRoot == null) bodyRoot = transform;
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<Renderer>();
            baseLocalScale = bodyRoot.localScale;
            propBlock = new MaterialPropertyBlock();

            if (bodyRenderer != null && bodyRenderer.sharedMaterial != null && bodyRenderer.sharedMaterial.HasProperty("_BaseColor"))
            {
                baseColor = bodyRenderer.sharedMaterial.GetColor("_BaseColor");
            }

            repeatCount = Mathf.Clamp(repeatCount, MinRepeatCount, MaxRepeatCount);
            RefreshBadge();
        }

        public void Configure(
            CommandType type,
            bool paletteSource,
            Transform visualRoot = null,
            Renderer mainRenderer = null,
            GameObject badgeRoot = null,
            TMP_Text badgeText = null)
        {
            commandType = type;
            isPaletteSource = paletteSource;
            repeatCount = type == CommandType.LoopStart ? 2 : 1;
            if (visualRoot != null) bodyRoot = visualRoot;
            if (mainRenderer != null) bodyRenderer = mainRenderer;
            if (badgeRoot != null) countBadgeRoot = badgeRoot;
            if (badgeText != null) countBadgeText = badgeText;
            RefreshBadge();
        }

        public void SetPaletteSource(bool value)
        {
            isPaletteSource = value;
            RefreshBadge();
        }

        public void SetRepeatCount(int count)
        {
            if (!SupportsRepeatCount) return;
            repeatCount = Mathf.Clamp(count, MinRepeatCount, MaxRepeatCount);
            RefreshBadge();
        }

        public void CycleRepeatCount()
        {
            if (!SupportsRepeatCount) return;
            repeatCount++;
            if (repeatCount > MaxRepeatCount) repeatCount = MinRepeatCount;
            RefreshBadge();
            PlaySnapBounce();
        }

        public void ShowRuntimeCount(int remaining)
        {
            if (countBadgeRoot == null || countBadgeText == null) return;
            countBadgeRoot.SetActive(true);
            countBadgeText.text = $"×{remaining}";
        }

        public void ResetRuntimeCount()
        {
            RefreshBadge();
        }

        private void RefreshBadge()
        {
            if (countBadgeRoot == null || countBadgeText == null) return;

            bool show = SupportsRepeatCount &&
                        !isPaletteSource &&
                        (commandType == CommandType.LoopStart || repeatCount > 1);
            // パレット上の LoopStart にはデフォルトの「×2」を常に見せて分かりやすくする
            if (isPaletteSource && commandType == CommandType.LoopStart)
            {
                show = true;
            }

            countBadgeRoot.SetActive(show);
            if (show)
            {
                countBadgeText.text = $"×{repeatCount}";
            }
        }

        public void SetGrabbed(bool grabbed)
        {
            isGrabbed = grabbed;
            if (bodyRoot == null) return;

            if (grabbed)
            {
                bodyRoot.localScale = baseLocalScale * 1.12f;
                bodyRoot.localRotation = Quaternion.Euler(-10f, 0f, 5f);
            }
            else
            {
                bodyRoot.localScale = baseLocalScale;
                bodyRoot.localRotation = Quaternion.identity;
            }
        }

        public void SetHighlighted(bool highlighted)
        {
            if (bodyRenderer != null)
            {
                if (propBlock == null) propBlock = new MaterialPropertyBlock();
                bodyRenderer.GetPropertyBlock(propBlock);
                Color c = highlighted ? Color.Lerp(baseColor, Color.white, 0.55f) : baseColor;
                propBlock.SetColor("_BaseColor", c);
                propBlock.SetColor("_EmissionColor", highlighted ? baseColor * 0.8f : Color.black);
                bodyRenderer.SetPropertyBlock(propBlock);
            }

            if (highlighted && gameObject.activeInHierarchy)
            {
                PlayBounce(1.22f, 0.20f);
            }
        }

        public void PlaySnapBounce()
        {
            if (gameObject.activeInHierarchy)
            {
                PlayBounce(1.24f, 0.20f);
            }
        }

        private void PlayBounce(float peakScale, float duration)
        {
            if (bounceCoroutine != null) StopCoroutine(bounceCoroutine);
            bounceCoroutine = StartCoroutine(BounceRoutine(peakScale, duration));
        }

        private IEnumerator BounceRoutine(float peakScale, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float pulse = Mathf.Sin(t * Mathf.PI);
                float scale = Mathf.Lerp(1f, peakScale, pulse);
                if (bodyRoot != null)
                {
                    bodyRoot.localScale = baseLocalScale * scale;
                    bodyRoot.localPosition = new Vector3(0f, pulse * 0.16f, 0f);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (bodyRoot != null && !isGrabbed)
            {
                bodyRoot.localScale = baseLocalScale;
                bodyRoot.localPosition = Vector3.zero;
            }
            bounceCoroutine = null;
        }
    }
}
