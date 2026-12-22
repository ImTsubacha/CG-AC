using UnityEngine;

namespace Prototype3D
{
    public interface IStageGimmickResettable
    {
        void ResetGimmick();
    }

    public enum SpecialTileType
    {
        None,
        Ice,
        Conveyor,
        Switch,
        Warp
    }

    /// <summary>
    /// 氷・ベルトコンベア・スイッチ・ワープ等の特殊床コンポーネント。
    /// </summary>
    public class SpecialTile : MonoBehaviour, IStageGimmickResettable
    {
        [Header("特殊床設定")]
        [SerializeField] private SpecialTileType tileType = SpecialTileType.None;
        [SerializeField] private Vector3 conveyorDirection = Vector3.forward;
        [SerializeField] private int linkId = 0; // スイッチ⇔扉、ワープペアの紐づけID
        [SerializeField] private Transform visualHighlight;

        private bool isActivated;

        public SpecialTileType TileType => tileType;
        public Vector3 ConveyorWorldDirection => transform.TransformDirection(conveyorDirection).normalized;
        public int LinkId => linkId;
        public bool IsActivated => isActivated;

        public void Configure(SpecialTileType type, int id = 0, Vector3 conveyorDir = default, Transform highlight = null)
        {
            tileType = type;
            linkId = id;
            conveyorDirection = conveyorDir == default ? Vector3.forward : conveyorDir.normalized;
            visualHighlight = highlight;
        }

        public bool TryActivateSwitch()
        {
            if (tileType != SpecialTileType.Switch || isActivated) return false;
            isActivated = true;
            if (visualHighlight != null)
            {
                visualHighlight.localPosition = new Vector3(0f, 0.06f, 0f);
            }
            return true;
        }

        public void ResetGimmick()
        {
            isActivated = false;
            if (tileType == SpecialTileType.Switch && visualHighlight != null)
            {
                visualHighlight.localPosition = new Vector3(0f, 0.14f, 0f);
            }
        }
    }
}
