using System.Collections;
using UnityEngine;

namespace Prototype3D
{
    /// <summary>
    /// スイッチ連動レーザー扉、および1アクションごとに開閉するタイミング壁。
    /// 既存の ObstacleBase / Wall 判定を活かして開閉時にコライダーと見た目を切り替える。
    /// </summary>
    public class DynamicBarrier : MonoBehaviour, IStageGimmickResettable
    {
        public enum BarrierMode
        {
            SwitchGate,
            TogglePerAction
        }

        [Header("動的障壁設定")]
        [SerializeField] private BarrierMode mode = BarrierMode.SwitchGate;
        [SerializeField] private int linkId = 0;
        [SerializeField] private bool startsClosed = true;
        [SerializeField] private Transform movingVisual;

        private Collider barrierCollider;
        private bool isClosed;
        private Coroutine animCoroutine;

        public BarrierMode Mode => mode;
        public int LinkId => linkId;
        public bool IsClosed => isClosed;

        private void Awake()
        {
            barrierCollider = GetComponent<Collider>();
            isClosed = startsClosed;
            ApplyImmediateState();
        }

        public void Configure(BarrierMode barrierMode, int id, bool initialClosed, Transform visual)
        {
            mode = barrierMode;
            linkId = id;
            startsClosed = initialClosed;
            movingVisual = visual;
            isClosed = initialClosed;
        }

        public void OpenGate()
        {
            if (!isClosed) return;
            SetClosed(false, animate: true);
        }

        public void ToggleState(Vector3 playerWorldPos)
        {
            if (mode != BarrierMode.TogglePerAction) return;

            // プレイヤーが真上に乗っている間は安全のため閉じない
            if (!isClosed)
            {
                Vector2 myXZ = new Vector2(transform.position.x, transform.position.z);
                Vector2 pXZ = new Vector2(playerWorldPos.x, playerWorldPos.z);
                if (Vector2.Distance(myXZ, pXZ) < 0.45f) return;
            }

            SetClosed(!isClosed, animate: true);
        }

        public void ResetGimmick()
        {
            if (animCoroutine != null) StopCoroutine(animCoroutine);
            isClosed = startsClosed;
            ApplyImmediateState();
        }

        private void SetClosed(bool closed, bool animate)
        {
            isClosed = closed;
            if (barrierCollider == null) barrierCollider = GetComponent<Collider>();
            if (barrierCollider != null) barrierCollider.enabled = isClosed;

            if (!animate || !gameObject.activeInHierarchy || movingVisual == null)
            {
                ApplyImmediateState();
                return;
            }

            if (animCoroutine != null) StopCoroutine(animCoroutine);
            animCoroutine = StartCoroutine(AnimateBarrier(isClosed));
        }

        private void ApplyImmediateState()
        {
            if (barrierCollider == null) barrierCollider = GetComponent<Collider>();
            if (barrierCollider != null) barrierCollider.enabled = isClosed;

            if (movingVisual != null)
            {
                movingVisual.localScale = isClosed ? Vector3.one : new Vector3(1f, 0.08f, 1f);
                movingVisual.localPosition = isClosed ? Vector3.zero : new Vector3(0f, -0.42f, 0f);
            }
        }

        private IEnumerator AnimateBarrier(bool closed)
        {
            Vector3 fromScale = movingVisual.localScale;
            Vector3 toScale = closed ? Vector3.one : new Vector3(1f, 0.08f, 1f);
            Vector3 fromPos = movingVisual.localPosition;
            Vector3 toPos = closed ? Vector3.zero : new Vector3(0f, -0.42f, 0f);

            float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);
                movingVisual.localScale = Vector3.Lerp(fromScale, toScale, ease);
                movingVisual.localPosition = Vector3.Lerp(fromPos, toPos, ease);
                elapsed += Time.deltaTime;
                yield return null;
            }

            movingVisual.localScale = toScale;
            movingVisual.localPosition = toPos;
            animCoroutine = null;
        }
    }
}
