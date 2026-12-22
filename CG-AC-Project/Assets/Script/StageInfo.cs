using UnityEngine;

public class StageInfo : MonoBehaviour
{
    [Header("ステージ基本設定")]
    [SerializeField] private string stageName = "Stage 01";
    [SerializeField] private int gridSize = 3;
    [SerializeField] private int parBlockCount = 6;

    [Header("基準ポイント")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform goalPoint;

    [Header("推奨カメラ設定")]
    [SerializeField] private float cameraDistance = 7.0f;
    [SerializeField] private float cameraHeight = 5.0f;

    public string StageName => stageName;
    public int GridSize => gridSize;
    public int ParBlockCount => parBlockCount;
    public Transform StartPoint => startPoint;
    public Transform GoalPoint => goalPoint;
    public float CameraDistance => cameraDistance;
    public float CameraHeight => cameraHeight;

    public void Configure(
        string name,
        int size,
        Transform start,
        Transform goal,
        float camDistance,
        float camHeight,
        int parBlocks)
    {
        stageName = name;
        gridSize = size;
        startPoint = start;
        goalPoint = goal;
        cameraDistance = camDistance;
        cameraHeight = camHeight;
        parBlockCount = parBlocks;
    }

    public Vector3 GetPlayerStartPosition(float playerY = 0.7f)
    {
        if (startPoint != null)
        {
            return new Vector3(startPoint.position.x, playerY, startPoint.position.z);
        }

        float half = (gridSize - 1) * 0.5f;
        return new Vector3(-half, playerY, -half);
    }

    public Quaternion GetPlayerStartRotation()
    {
        return startPoint != null ? startPoint.rotation : Quaternion.identity;
    }

    private void OnDrawGizmos()
    {
        if (startPoint != null)
        {
            Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.9f);
            Vector3 p = startPoint.position + Vector3.up * 0.35f;
            Gizmos.DrawSphere(p, 0.2f);
            Gizmos.DrawRay(p, startPoint.forward * 0.6f);
        }

        if (goalPoint != null)
        {
            Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.9f);
            Gizmos.DrawWireSphere(goalPoint.position + Vector3.up * 0.4f, 0.3f);
        }
    }
}
