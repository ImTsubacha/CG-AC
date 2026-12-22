using UnityEngine;

namespace Prototype3D
{
    /// <summary>
    /// 回収アイテム（バッテリー）。ステージ内の全バッテリーを回収するとゴール可能になる。
    /// </summary>
    public class CollectibleBattery : MonoBehaviour, IStageGimmickResettable
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float rotateSpeed = 90f;
        [SerializeField] private float bobAmplitude = 0.08f;

        private Vector3 baseVisualPos;
        private bool isCollected;

        public bool IsCollected => isCollected;

        private void Awake()
        {
            if (visualRoot == null) visualRoot = transform;
            baseVisualPos = visualRoot.localPosition;
        }

        public void Configure(Transform visual)
        {
            visualRoot = visual;
        }

        private void Update()
        {
            if (isCollected || visualRoot == null) return;
            visualRoot.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);
            float bob = Mathf.Sin(Time.time * 3.2f) * bobAmplitude;
            visualRoot.localPosition = baseVisualPos + Vector3.up * bob;
        }

        public bool TryCollect()
        {
            if (isCollected) return false;
            isCollected = true;
            if (visualRoot != null) visualRoot.gameObject.SetActive(false);
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            return true;
        }

        public void ResetGimmick()
        {
            isCollected = false;
            if (visualRoot != null)
            {
                visualRoot.gameObject.SetActive(true);
                visualRoot.localPosition = baseVisualPos;
            }
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = true;
        }
    }
}
