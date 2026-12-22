using System;
using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveDistance = 1.0f;  // 1マスの距離（ブロック0.9 + 隙間0.1）
    [SerializeField] private float moveDuration = 0.4f;  // 移動にかかる時間（秒）
    [SerializeField] private float rotateDuration = 0.3f; // 回転にかかる時間（秒）
    [SerializeField] private float bumpDistance = 0.15f; // 壁・端衝突時の押し戻し演出距離
    [SerializeField] private float bumpDuration = 0.18f; // 衝突演出時間（秒）

    public bool IsGoalReached { get; private set; }

    public event Action OnGoalReached;
    public event Action OnHazardHit;

    // スタート位置へリセット
    public void ResetToStart(Vector3 startPosition, Quaternion startRotation)
    {
        StopAllCoroutines();
        transform.SetPositionAndRotation(startPosition, startRotation);
        IsGoalReached = false;
    }

    // SequenceManager から呼ばれるコマンド実行処理
    public IEnumerator ExecuteCommand(string command)
    {
        if (IsGoalReached) yield break;

        switch (command)
        {
            case "1歩進む":
                yield return StartCoroutine(MoveForward());
                break;

            case "右を向く":
                yield return StartCoroutine(Rotate(90f));
                break;

            case "左を向く":
                yield return StartCoroutine(Rotate(-90f));
                break;
        }
    }

    // 1マスなめらかに前進する（壁・障害物・床外判定付き）
    private IEnumerator MoveForward()
    {
        int layerMask = GetNonPlayerLayerMask();
        Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;

        // シーン画面に前方判定線（赤色）を表示
        Debug.DrawRay(rayOrigin, transform.forward * moveDistance, Color.red, 1.0f);

        // 1. 前方の壁・障害物チェック
        if (Physics.Raycast(rayOrigin, transform.forward, out RaycastHit hit, moveDistance, layerMask, QueryTriggerInteraction.Ignore))
        {
            ObstacleBase obstacle = hit.collider.GetComponentInParent<ObstacleBase>();
            if ((obstacle != null && obstacle.BlocksMovement) || hit.collider.CompareTag("Wall"))
            {
                Debug.Log($"障害物に阻まれました: {hit.collider.name}");
                yield return StartCoroutine(BumpAnimation());
                yield break;
            }
        }

        // 2. 移動先の足元に床があるかチェック（ステージ外・穴への落下防止）
        Vector3 targetPos = transform.position + transform.forward * moveDistance;
        Vector3 floorCheckOrigin = new Vector3(targetPos.x, transform.position.y + 0.5f, targetPos.z);
        Debug.DrawRay(floorCheckOrigin, Vector3.down * 1.5f, Color.cyan, 1.0f);

        if (!Physics.Raycast(floorCheckOrigin, Vector3.down, out RaycastHit floorHit, 1.5f, layerMask, QueryTriggerInteraction.Collide))
        {
            Debug.Log("この先に床がありません（ステージ端または穴）！");
            yield return StartCoroutine(BumpAnimation());
            yield break;
        }

        // 3. なめらかに1マス移動
        Vector3 startPos = transform.position;
        float elapsedTime = 0f;

        while (elapsedTime < moveDuration)
        {
            transform.position = Vector3.Lerp(startPos, targetPos, elapsedTime / moveDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        transform.position = targetPos;

        // 4. 到着マスの判定（ゴール / 危険マス）
        yield return StartCoroutine(CheckCurrentTile(layerMask));
    }

    // 到着したマスのギミック（ゴール / ハザード）判定
    private IEnumerator CheckCurrentTile(int layerMask)
    {
        Vector3 checkOrigin = transform.position + Vector3.up * 0.5f;
        RaycastHit[] hits = Physics.RaycastAll(checkOrigin, Vector3.down, 1.5f, layerMask, QueryTriggerInteraction.Collide);

        foreach (RaycastHit h in hits)
        {
            if (h.collider.CompareTag("Goal"))
            {
                IsGoalReached = true;
                Debug.Log("ゴールに到達しました！");
                yield return StartCoroutine(GoalCelebrationHop());
                OnGoalReached?.Invoke();
                yield break;
            }

            ObstacleBase obstacle = h.collider.GetComponentInParent<ObstacleBase>();
            if (obstacle != null && obstacle.ResetsPlayerOnEnter)
            {
                Debug.Log($"危険マスに接触しました: {h.collider.name}");
                OnHazardHit?.Invoke();
                yield break;
            }
        }
    }

    // ぶつかった時の軽い押し戻し演出
    private IEnumerator BumpAnimation()
    {
        Vector3 startPos = transform.position;
        Vector3 bumpPos = startPos + transform.forward * bumpDistance;
        float halfDuration = bumpDuration * 0.5f;

        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            transform.position = Vector3.Lerp(startPos, bumpPos, elapsed / halfDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            transform.position = Vector3.Lerp(bumpPos, startPos, elapsed / halfDuration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = startPos;
    }

    // ゴール到達時の小さなジャンプ演出
    private IEnumerator GoalCelebrationHop()
    {
        Vector3 basePos = transform.position;
        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float yOffset = Mathf.Sin(t * Mathf.PI) * 0.35f;
            transform.position = basePos + Vector3.up * yOffset;
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = basePos;
    }

    // なめらかに90度回転する（正の値で右回転、負の値で左回転）
    private IEnumerator Rotate(float angle)
    {
        Quaternion startRotation = transform.rotation;
        Quaternion targetRotation = startRotation * Quaternion.Euler(0, angle, 0);
        float elapsedTime = 0f;

        while (elapsedTime < rotateDuration)
        {
            transform.rotation = Quaternion.Slerp(startRotation, targetRotation, elapsedTime / rotateDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        transform.rotation = targetRotation;
    }

    private int GetNonPlayerLayerMask()
    {
        int playerLayerIndex = LayerMask.NameToLayer("Player");
        return playerLayerIndex != -1 ? ~(1 << playerLayerIndex) : Physics.DefaultRaycastLayers;
    }
}
