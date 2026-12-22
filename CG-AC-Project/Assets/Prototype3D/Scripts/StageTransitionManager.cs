using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Prototype3D
{
    /// <summary>
    /// 1シーン＋Prefab切替で多ステージ（全10ステージ〜任意追加）を管理し、
    /// ブロック組み上がり演出・クリア演出・全ギミックの連動とリセットを統括する。
    /// </summary>
    public class StageTransitionManager : MonoBehaviour
    {
        [Header("ステージ登録 (ステップ式に複数Prefabを登録可能)")]
        [SerializeField] private List<GameObject> stagePrefabs = new List<GameObject>();
        [SerializeField] private int initialStageIndex = 0;

        [Header("シーン参照")]
        [SerializeField] private GameObject currentStageObject;
        [SerializeField] private RobotPlayerController player;
        [SerializeField] private PrototypeOrbitalCamera orbitalCamera;
        [SerializeField] private TrainBlockBoard blockBoard;

        [Header("演出パラメータ")]
        [SerializeField] private float buildDuration = 0.50f;
        [SerializeField] private float dismantleDuration = 0.22f;

        private Coroutine transitionCoroutine;

        public int CurrentStageIndex { get; private set; } = -1;
        public StageInfo CurrentStageInfo { get; private set; }
        public StageMetaHint CurrentStageHint { get; private set; }
        public int StageCount => stagePrefabs != null ? stagePrefabs.Count : 0;
        public bool IsTransitioning { get; private set; }

        public event Action<StageInfo, StageMetaHint, int, int> OnStageLoaded; // (info, hint, idx, total)
        public event Action<StageInfo, int, int> OnStageCleared; // (StageInfo, usedBlocks, stars)
        public event Action<int, int> OnBatteryProgressChanged; // (collected, total)
        public event Action<string> OnNotice;

        private void OnEnable()
        {
            if (player != null)
            {
                player.OnGoalReached += HandleGoalReached;
                player.OnHazardHit += HandleHazardHit;
                player.OnActionCompleted += HandlePlayerActionCompleted;
                player.OnSwitchActivated += HandleSwitchActivated;
                player.OnBatteryCollected += HandleBatteryCollected;
                player.OnNoticeMessage += HandleNotice;
                player.SetGoalCondition(AreAllBatteriesCollected);
            }
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.OnGoalReached -= HandleGoalReached;
                player.OnHazardHit -= HandleHazardHit;
                player.OnActionCompleted -= HandlePlayerActionCompleted;
                player.OnSwitchActivated -= HandleSwitchActivated;
                player.OnBatteryCollected -= HandleBatteryCollected;
                player.OnNoticeMessage -= HandleNotice;
            }
        }

        private void Start()
        {
            if (currentStageObject != null)
            {
                CurrentStageInfo = currentStageObject.GetComponent<StageInfo>();
                CurrentStageHint = currentStageObject.GetComponent<StageMetaHint>();
                CurrentStageIndex = Mathf.Clamp(initialStageIndex, 0, Mathf.Max(0, StageCount - 1));
                StartCoroutine(InitialStageRevealRoutine());
            }
            else if (StageCount > 0)
            {
                LoadStage(Mathf.Clamp(initialStageIndex, 0, StageCount - 1));
            }
        }

        private void Update()
        {
            if (IsTransitioning) return;

            for (int i = 0; i < Mathf.Min(StageCount, 9); i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    LoadStage(i);
                    return;
                }
            }
            if (StageCount >= 10 && Input.GetKeyDown(KeyCode.Alpha0))
            {
                LoadStage(9);
                return;
            }

            if (WiimoteInputHub.Instance != null && WiimoteInputHub.Instance.ResetTriggered)
            {
                ResetPlayerOnly();
            }
        }

        public void LoadStage(int index)
        {
            if (IsTransitioning) return;
            if (stagePrefabs == null || index < 0 || index >= stagePrefabs.Count || stagePrefabs[index] == null) return;

            if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
            transitionCoroutine = StartCoroutine(TransitionToStageRoutine(index));
        }

        public void NextStage()
        {
            if (StageCount == 0) return;
            LoadStage((CurrentStageIndex + 1) % StageCount);
        }

        public void PreviousStage()
        {
            if (StageCount == 0) return;
            LoadStage((CurrentStageIndex - 1 + StageCount) % StageCount);
        }

        public void ResetPlayerOnly()
        {
            if (IsTransitioning) return;
            if (blockBoard != null) blockBoard.StopExecution();
            if (orbitalCamera != null) orbitalCamera.SetCelebrationMode(false);

            ResetCurrentStageGimmicks();

            if (player != null && CurrentStageInfo != null)
            {
                player.ResetToStart(
                    CurrentStageInfo.GetPlayerStartPosition(),
                    CurrentStageInfo.GetPlayerStartRotation(),
                    playDropIn: true);
            }
        }

        public (int collected, int total) GetBatteryCounts()
        {
            if (currentStageObject == null) return (0, 0);
            var items = currentStageObject.GetComponentsInChildren<CollectibleBattery>(true);
            int collected = 0;
            foreach (var item in items)
            {
                if (item.IsCollected) collected++;
            }
            return (collected, items.Length);
        }

        private bool AreAllBatteriesCollected()
        {
            var (collected, total) = GetBatteryCounts();
            return total == 0 || collected >= total;
        }

        private void ResetCurrentStageGimmicks()
        {
            if (currentStageObject == null) return;
            var resettables = currentStageObject.GetComponentsInChildren<IStageGimmickResettable>(true);
            foreach (var r in resettables)
            {
                r.ResetGimmick();
            }
            NotifyBatteryProgress();
        }

        private void NotifyBatteryProgress()
        {
            var (collected, total) = GetBatteryCounts();
            OnBatteryProgressChanged?.Invoke(collected, total);
        }

        private IEnumerator InitialStageRevealRoutine()
        {
            IsTransitioning = true;
            DecorateLowBarriersAsHurdles(currentStageObject);
            SetupCameraForCurrentStage(resetAngle: true);
            if (player != null) player.gameObject.SetActive(false);

            yield return StartCoroutine(PlayStageBuildAnimation(currentStageObject));

            ResetCurrentStageGimmicks();
            if (player != null && CurrentStageInfo != null)
            {
                player.gameObject.SetActive(true);
                player.ResetToStart(
                    CurrentStageInfo.GetPlayerStartPosition(),
                    CurrentStageInfo.GetPlayerStartRotation(),
                    playDropIn: true);
            }

            IsTransitioning = false;
            OnStageLoaded?.Invoke(CurrentStageInfo, CurrentStageHint, CurrentStageIndex, StageCount);
            NotifyBatteryProgress();
        }

        private IEnumerator TransitionToStageRoutine(int nextIndex)
        {
            IsTransitioning = true;

            if (blockBoard != null) blockBoard.StopAndClearTrain();
            if (orbitalCamera != null) orbitalCamera.SetCelebrationMode(false);
            if (player != null)
            {
                player.StopAllCoroutines();
                player.ClearTrail();
                player.gameObject.SetActive(false);
            }

            if (currentStageObject != null)
            {
                yield return StartCoroutine(PlayStageDismantleAnimation(currentStageObject));
                Destroy(currentStageObject);
            }

            currentStageObject = Instantiate(stagePrefabs[nextIndex], Vector3.zero, Quaternion.identity);
            currentStageObject.name = stagePrefabs[nextIndex].name;
            CurrentStageIndex = nextIndex;
            CurrentStageInfo = currentStageObject.GetComponent<StageInfo>();
            CurrentStageHint = currentStageObject.GetComponent<StageMetaHint>();
            DecorateLowBarriersAsHurdles(currentStageObject);

            SetupCameraForCurrentStage(resetAngle: false);

            yield return StartCoroutine(PlayStageBuildAnimation(currentStageObject));

            ResetCurrentStageGimmicks();
            if (player != null && CurrentStageInfo != null)
            {
                player.gameObject.SetActive(true);
                player.ResetToStart(
                    CurrentStageInfo.GetPlayerStartPosition(),
                    CurrentStageInfo.GetPlayerStartRotation(),
                    playDropIn: true);
            }

            IsTransitioning = false;
            OnStageLoaded?.Invoke(CurrentStageInfo, CurrentStageHint, CurrentStageIndex, StageCount);
            NotifyBatteryProgress();
            Debug.Log($"[StageTransitionManager] ステージ切替完了: {(CurrentStageInfo != null ? CurrentStageInfo.StageName : currentStageObject.name)}");
        }

        private void SetupCameraForCurrentStage(bool resetAngle)
        {
            if (orbitalCamera == null || currentStageObject == null) return;
            if (CurrentStageInfo != null)
            {
                orbitalCamera.SetStageView(
                    currentStageObject.transform,
                    CurrentStageInfo.CameraDistance,
                    CurrentStageInfo.CameraHeight,
                    resetAngle);
            }
            else
            {
                orbitalCamera.SetStageView(currentStageObject.transform, 7f, 5f, resetAngle);
            }
        }

        private IEnumerator PlayStageDismantleAnimation(GameObject stageRoot)
        {
            float elapsed = 0f;
            Vector3 startPos = stageRoot.transform.position;
            Vector3 startScale = stageRoot.transform.localScale;

            while (elapsed < dismantleDuration)
            {
                float t = Mathf.Clamp01(elapsed / dismantleDuration);
                float ease = t * t;
                stageRoot.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, ease);
                stageRoot.transform.position = startPos + Vector3.down * (ease * 1.2f);
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        private IEnumerator PlayStageBuildAnimation(GameObject stageRoot)
        {
            if (stageRoot == null) yield break;

            var pieces = new List<(Transform tr, Vector3 targetPos, Vector3 targetScale, float delay)>();
            Vector3 origin = CurrentStageInfo != null && CurrentStageInfo.StartPoint != null
                ? CurrentStageInfo.StartPoint.position
                : Vector3.zero;

            CollectDirectChildren(stageRoot.transform.Find("Floors"), pieces, origin);
            CollectDirectChildren(stageRoot.transform.Find("Obstacles"), pieces, origin);
            CollectDirectChildren(stageRoot.transform.Find("Items"), pieces, origin);

            if (pieces.Count == 0) yield break;

            float maxDelay = 0f;
            foreach (var p in pieces)
            {
                if (p.delay > maxDelay) maxDelay = p.delay;
                p.tr.localScale = Vector3.zero;
                p.tr.localPosition = p.targetPos + Vector3.down * 0.6f;
            }

            float pieceAnimDuration = 0.25f;
            float totalTime = maxDelay + pieceAnimDuration;
            float elapsed = 0f;

            while (elapsed < totalTime)
            {
                for (int i = 0; i < pieces.Count; i++)
                {
                    var p = pieces[i];
                    float localT = Mathf.Clamp01((elapsed - p.delay) / pieceAnimDuration);
                    if (localT <= 0f) continue;

                    float scaleEase = EaseOutBack(localT);
                    float posEase = 1f - Mathf.Pow(1f - localT, 3f);

                    p.tr.localScale = p.targetScale * scaleEase;
                    p.tr.localPosition = Vector3.Lerp(p.targetPos + Vector3.down * 0.6f, p.targetPos, posEase);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            for (int i = 0; i < pieces.Count; i++)
            {
                pieces[i].tr.localScale = pieces[i].targetScale;
                pieces[i].tr.localPosition = pieces[i].targetPos;
            }
        }

        private void CollectDirectChildren(
            Transform container,
            List<(Transform tr, Vector3 targetPos, Vector3 targetScale, float delay)> list,
            Vector3 origin)
        {
            if (container == null) return;
            for (int i = 0; i < container.childCount; i++)
            {
                Transform child = container.GetChild(i);
                float dist = Vector3.Distance(
                    new Vector3(child.position.x, 0f, child.position.z),
                    new Vector3(origin.x, 0f, origin.z));
                float delay = Mathf.Clamp(dist * 0.05f, 0f, buildDuration);
                list.Add((child, child.localPosition, child.localScale, delay));
            }
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        private void HandlePlayerActionCompleted()
        {
            if (currentStageObject == null || player == null) return;
            var barriers = currentStageObject.GetComponentsInChildren<DynamicBarrier>(true);
            foreach (var b in barriers)
            {
                if (b.Mode == DynamicBarrier.BarrierMode.TogglePerAction)
                {
                    b.ToggleState(player.transform.position);
                }
            }
        }

        private void HandleSwitchActivated(int linkId)
        {
            if (currentStageObject == null) return;
            var barriers = currentStageObject.GetComponentsInChildren<DynamicBarrier>(true);
            foreach (var b in barriers)
            {
                if (b.Mode == DynamicBarrier.BarrierMode.SwitchGate && b.LinkId == linkId)
                {
                    b.OpenGate();
                }
            }
        }

        private void HandleBatteryCollected()
        {
            NotifyBatteryProgress();
            var (collected, total) = GetBatteryCounts();
            if (total > 0 && collected >= total)
            {
                OnNotice?.Invoke("バッテリー ぜんぶ 回収！ ゴールへ むかおう！");
            }
            else
            {
                OnNotice?.Invoke($"バッテリー 回収！ ({collected}/{total})");
            }
        }

        private void HandleNotice(string msg)
        {
            OnNotice?.Invoke(msg);
        }

        private void HandleGoalReached()
        {
            int usedBlocks = blockBoard != null ? blockBoard.CommandCount : 0;
            int par = CurrentStageInfo != null ? Mathf.Max(1, CurrentStageInfo.ParBlockCount) : 6;
            int stars = usedBlocks <= par ? 3 : (usedBlocks <= par + 3 ? 2 : 1);

            if (orbitalCamera != null && player != null)
            {
                orbitalCamera.SetCelebrationMode(true, player.transform);
            }

            PrototypeSoundFX.Instance?.PlayClearFanfare();
            Vector3 burstPos = player != null ? player.transform.position + Vector3.up * 0.6f : Vector3.up;
            SpawnClearConfetti(burstPos);

            Debug.Log($"[StageTransitionManager] ★ STAGE CLEAR! 使用ブロック: {usedBlocks} / 目標: {par} → ★{stars}");
            OnStageCleared?.Invoke(CurrentStageInfo, usedBlocks, stars);
        }

        private void HandleHazardHit()
        {
            ResetPlayerOnly();
        }

        private void SpawnClearConfetti(Vector3 worldPos)
        {
            var go = new GameObject("ClearConfettiBurst");
            go.transform.position = worldPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 1.6f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.gravityModifier = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.82f, 0.15f), 0f),
                    new GradientColorKey(new Color(0.25f, 0.85f, 1f), 0.35f),
                    new GradientColorKey(new Color(1f, 0.4f, 0.65f), 0.7f),
                    new GradientColorKey(new Color(0.4f, 1f, 0.45f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
            main.startColor = new ParticleSystem.MinMaxGradient(gradient);

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 55) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            Shader urpParticles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (urpParticles != null) renderer.material = new Material(urpParticles);

            ps.Play();
            Destroy(go, 3.0f);
        }

        private void DecorateLowBarriersAsHurdles(GameObject stageRoot)
        {
            if (stageRoot == null) return;
            var obstacles = stageRoot.GetComponentsInChildren<ObstacleBase>(true);
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            Material matPost = litShader != null ? new Material(litShader) : null;
            Material matOrange = litShader != null ? new Material(litShader) : null;
            Material matWhite = litShader != null ? new Material(litShader) : null;
            if (matPost != null) matPost.SetColor("_BaseColor", new Color(0.18f, 0.20f, 0.24f));
            if (matOrange != null) matOrange.SetColor("_BaseColor", new Color(0.96f, 0.48f, 0.10f));
            if (matWhite != null) matWhite.SetColor("_BaseColor", new Color(0.96f, 0.96f, 0.96f));

            foreach (var obs in obstacles)
            {
                if (obs.Type != ObstacleType.LowBarrier) continue;
                if (obs.transform.Find("HurdleVisual") != null) continue;

                var origRenderer = obs.GetComponent<MeshRenderer>();
                if (origRenderer != null) origRenderer.enabled = false;

                var visual = new GameObject("HurdleVisual");
                visual.transform.SetParent(obs.transform, false);
                Vector3 parentScale = obs.transform.localScale;
                visual.transform.localScale = new Vector3(
                    parentScale.x != 0f ? 1f / parentScale.x : 1f,
                    parentScale.y != 0f ? 1f / parentScale.y : 1f,
                    parentScale.z != 0f ? 1f / parentScale.z : 1f);
                visual.transform.localPosition = new Vector3(0f, -0.5f, 0f);

                CreateHurdlePart(visual.transform, "Post_FL", new Vector3(-0.34f, 0.22f, -0.26f), new Vector3(0.08f, 0.44f, 0.08f), matPost);
                CreateHurdlePart(visual.transform, "Post_FR", new Vector3(0.34f, 0.22f, -0.26f), new Vector3(0.08f, 0.44f, 0.08f), matPost);
                CreateHurdlePart(visual.transform, "Post_BL", new Vector3(-0.34f, 0.22f, 0.26f), new Vector3(0.08f, 0.44f, 0.08f), matPost);
                CreateHurdlePart(visual.transform, "Post_BR", new Vector3(0.34f, 0.22f, 0.26f), new Vector3(0.08f, 0.44f, 0.08f), matPost);

                CreateHurdlePart(visual.transform, "BarF_1", new Vector3(-0.24f, 0.38f, -0.26f), new Vector3(0.24f, 0.11f, 0.10f), matOrange);
                CreateHurdlePart(visual.transform, "BarF_2", new Vector3(0.00f, 0.38f, -0.26f), new Vector3(0.24f, 0.11f, 0.10f), matWhite);
                CreateHurdlePart(visual.transform, "BarF_3", new Vector3(0.24f, 0.38f, -0.26f), new Vector3(0.24f, 0.11f, 0.10f), matOrange);

                CreateHurdlePart(visual.transform, "BarB_1", new Vector3(-0.24f, 0.38f, 0.26f), new Vector3(0.24f, 0.11f, 0.10f), matOrange);
                CreateHurdlePart(visual.transform, "BarB_2", new Vector3(0.00f, 0.38f, 0.26f), new Vector3(0.24f, 0.11f, 0.10f), matWhite);
                CreateHurdlePart(visual.transform, "BarB_3", new Vector3(0.24f, 0.38f, 0.26f), new Vector3(0.24f, 0.11f, 0.10f), matOrange);

                CreateHurdlePart(visual.transform, "SideBar_L", new Vector3(-0.34f, 0.38f, 0f), new Vector3(0.10f, 0.10f, 0.52f), matOrange);
                CreateHurdlePart(visual.transform, "SideBar_R", new Vector3(0.34f, 0.38f, 0f), new Vector3(0.10f, 0.10f, 0.52f), matOrange);
            }
        }

        private static void CreateHurdlePart(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
