using System;
using System.Collections.Generic;
using UnityEngine;

public class StageManager : MonoBehaviour
{
    [Header("登録ステージ (3x3 / 5x5 / 7x7 など)")]
    [SerializeField] private List<GameObject> stagePrefabs = new List<GameObject>();
    [SerializeField] private int initialStageIndex = 0;

    [Header("シーン参照")]
    [SerializeField] private GameObject currentStageObject;
    [SerializeField] private PlayerController player;
    [SerializeField] private OrbitalCamera orbitalCamera;
    [SerializeField] private SequenceManager sequenceManager;

    [Header("デバッグ操作 (数字キー1〜9で切替 / Rでリセット)")]
    [SerializeField] private bool enableDebugHotkeys = true;

    public int CurrentStageIndex { get; private set; } = -1;
    public StageInfo CurrentStageInfo { get; private set; }
    public int StageCount => stagePrefabs != null ? stagePrefabs.Count : 0;

    public event Action<StageInfo> OnStageLoaded;
    public event Action<StageInfo> OnStageCleared;

    private void OnEnable()
    {
        if (player != null)
        {
            player.OnGoalReached += HandleGoalReached;
            player.OnHazardHit += HandleHazardHit;
        }
    }

    private void OnDisable()
    {
        if (player != null)
        {
            player.OnGoalReached -= HandleGoalReached;
            player.OnHazardHit -= HandleHazardHit;
        }
    }

    private void Start()
    {
        if (currentStageObject != null)
        {
            CurrentStageInfo = currentStageObject.GetComponent<StageInfo>();
            CurrentStageIndex = Mathf.Clamp(initialStageIndex, 0, Mathf.Max(0, StageCount - 1));
            ApplyStageSetup(resetCameraAngle: true);
        }
        else if (StageCount > 0)
        {
            LoadStage(Mathf.Clamp(initialStageIndex, 0, StageCount - 1));
        }
    }

    private void Update()
    {
        if (!enableDebugHotkeys) return;

        for (int i = 0; i < Mathf.Min(StageCount, 9); i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                LoadStage(i);
                return;
            }
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            ResetPlayerPosition();
        }
    }

    public void LoadStage(int index)
    {
        if (stagePrefabs == null || index < 0 || index >= stagePrefabs.Count)
        {
            Debug.LogWarning($"[StageManager] 無効なステージ番号です: {index}");
            return;
        }

        if (stagePrefabs[index] == null)
        {
            Debug.LogWarning($"[StageManager] ステージ {index} のPrefabが未設定です。");
            return;
        }

        if (sequenceManager != null)
        {
            sequenceManager.StopAndClearSequence();
        }

        if (currentStageObject != null)
        {
            Destroy(currentStageObject);
        }

        currentStageObject = Instantiate(stagePrefabs[index], Vector3.zero, Quaternion.identity);
        currentStageObject.name = stagePrefabs[index].name;
        CurrentStageIndex = index;
        CurrentStageInfo = currentStageObject.GetComponent<StageInfo>();

        ApplyStageSetup(resetCameraAngle: false);
    }

    public void NextStage()
    {
        if (StageCount == 0) return;
        int next = (CurrentStageIndex + 1) % StageCount;
        LoadStage(next);
    }

    public void PreviousStage()
    {
        if (StageCount == 0) return;
        int prev = (CurrentStageIndex - 1 + StageCount) % StageCount;
        LoadStage(prev);
    }

    public void ResetPlayerPosition()
    {
        if (sequenceManager != null)
        {
            sequenceManager.StopExecution();
        }

        if (player == null) return;

        if (CurrentStageInfo != null)
        {
            player.ResetToStart(
                CurrentStageInfo.GetPlayerStartPosition(),
                CurrentStageInfo.GetPlayerStartRotation()
            );
        }
        else
        {
            player.ResetToStart(new Vector3(-1f, 0.7f, -1f), Quaternion.identity);
        }
    }

    private void ApplyStageSetup(bool resetCameraAngle)
    {
        ResetPlayerPosition();

        if (orbitalCamera != null && currentStageObject != null)
        {
            if (CurrentStageInfo != null)
            {
                orbitalCamera.SetStageView(
                    currentStageObject.transform,
                    CurrentStageInfo.CameraDistance,
                    CurrentStageInfo.CameraHeight,
                    resetCameraAngle
                );
                Debug.Log($"[StageManager] ステージ読み込み完了: {CurrentStageInfo.StageName} ({CurrentStageInfo.GridSize}x{CurrentStageInfo.GridSize})");
            }
            else
            {
                orbitalCamera.SetStageView(currentStageObject.transform, 7f, 5f, resetCameraAngle);
            }
        }

        if (CurrentStageInfo != null)
        {
            OnStageLoaded?.Invoke(CurrentStageInfo);
        }
    }

    private void HandleGoalReached()
    {
        string stageLabel = CurrentStageInfo != null ? CurrentStageInfo.StageName : "Current Stage";
        Debug.Log($"[StageManager] ★ ステージクリア！ ({stageLabel})");
        OnStageCleared?.Invoke(CurrentStageInfo);
    }

    private void HandleHazardHit()
    {
        Debug.Log("[StageManager] 危険マスに触れたためスタート位置に戻ります。");
        ResetPlayerPosition();
    }
}
