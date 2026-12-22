using UnityEngine;

public enum ObstacleType
{
    Wall,
    LowBarrier,
    Hazard
}

public class ObstacleBase : MonoBehaviour
{
    [Header("障害物設定")]
    [SerializeField] private ObstacleType obstacleType = ObstacleType.Wall;
    [SerializeField] private bool blocksMovement = true;
    [SerializeField] private bool canJumpOver = false;
    [SerializeField] private bool resetsPlayerOnEnter = false;

    public ObstacleType Type => obstacleType;
    public bool BlocksMovement => blocksMovement;
    public bool CanJumpOver => canJumpOver;
    public bool ResetsPlayerOnEnter => resetsPlayerOnEnter;

    public void Configure(ObstacleType type, bool blocks, bool jumpable, bool resets)
    {
        obstacleType = type;
        blocksMovement = blocks;
        canJumpOver = jumpable;
        resetsPlayerOnEnter = resets;
    }
}
