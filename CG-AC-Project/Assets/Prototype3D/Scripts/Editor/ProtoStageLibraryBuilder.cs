using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Prototype3D.Editor
{
    /// <summary>
    /// 新ギミック（氷・スイッチ/扉・コンベア・ワープ・バッテリー・開閉壁・ハードル・穴）を含む
    /// ステップ式 10 ステージの Prefab を一括生成するビルダー。
    /// 既存の Assets/Prefab/ 以下には一切触れず、Assets/Prototype3D/Prefabs/Stages/ に保存する。
    /// </summary>
    public static class ProtoStageLibraryBuilder
    {
        private const string StagesDir = "Assets/Prototype3D/Prefabs/Stages";
        private const string MatDir = "Assets/Prototype3D/Materials/Gimmicks";

        public static readonly string[] StagePrefabPaths =
        {
            StagesDir + "/ProtoStage01_Basic3x3.prefab",
            StagesDir + "/ProtoStage02_JumpHurdle.prefab",
            StagesDir + "/ProtoStage03_JumpGap.prefab",
            StagesDir + "/ProtoStage04_IceSlide.prefab",
            StagesDir + "/ProtoStage05_SwitchGate.prefab",
            StagesDir + "/ProtoStage06_Conveyor.prefab",
            StagesDir + "/ProtoStage07_WarpPortal.prefab",
            StagesDir + "/ProtoStage08_Collectibles.prefab",
            StagesDir + "/ProtoStage09_ToggleWall.prefab",
            StagesDir + "/ProtoStage10_GrandMix7x7.prefab"
        };

        [MenuItem("Tools/CG-AC/ステップ式 10ステージPrefabを一括生成")]
        public static List<GameObject> BuildAllStages()
        {
            EnsureFolder("Assets/Prototype3D");
            EnsureFolder("Assets/Prototype3D/Materials");
            EnsureFolder(MatDir);
            EnsureFolder("Assets/Prototype3D/Prefabs");
            EnsureFolder(StagesDir);

            // ギミック用マテリアル準備
            var mats = EnsureGimmickMaterials();

            var created = new List<GameObject>
            {
                // Stage 01: 基本移動 (3x3)
                BuildStage(
                    StagePrefabPaths[0],
                    "Stage 01: きほんの 3x3",
                    "きほん",
                    "『すすむ』『みぎ』『ひだり』を つないで ゴールへ いこう！",
                    "..G\n" +
                    "##.\n" +
                    "S..",
                    camDist: 7.0f, camHeight: 5.0f, par: 5, mats),

                // Stage 02: ハードル + ジャンプ (5x5)
                BuildStage(
                    StagePrefabPaths[1],
                    "Stage 02: ハードル ジャンプ",
                    "ジャンプ",
                    "『ジャンプ』で オレンジの ハードルを とびこえよう！",
                    "....G\n" +
                    "..###\n" +
                    "#H#..\n" +
                    "....#\n" +
                    ".S..#",
                    camDist: 10.5f, camHeight: 7.5f, par: 5, mats),

                // Stage 03: 1マス穴 + ジャンプ (5x5)
                BuildStage(
                    StagePrefabPaths[2],
                    "Stage 03: しまわたり",
                    "あなジャンプ",
                    "『ジャンプ』で ゆかの ない すきまを とびこえよう！",
                    ".._.G\n" +
                    ".._..\n" +
                    "_____\n" +
                    ".._..\n" +
                    "S._..",
                    camDist: 10.5f, camHeight: 7.5f, par: 7, mats),

                // Stage 04: 氷の床 (5x5)
                BuildStage(
                    StagePrefabPaths[3],
                    "Stage 04: こおりの ゆか",
                    "こおり",
                    "こおりの ゆかでは カベや ふつうのゆかまで つるつる すべるよ！",
                    ".#..G\n" +
                    ".III.\n" +
                    ".I##.\n" +
                    ".I..#\n" +
                    "S...#",
                    camDist: 10.5f, camHeight: 7.5f, par: 7, mats),

                // Stage 05: スイッチ & レーザー扉 (5x5)
                BuildStage(
                    StagePrefabPaths[4],
                    "Stage 05: スイッチと とびら",
                    "スイッチ扉",
                    "あかい スイッチを ふむと レーザーの とびらが ひらくよ！",
                    "K..DG\n" +
                    ".#.##\n" +
                    "...#.\n" +
                    "##...\n" +
                    "S..#.",
                    camDist: 10.5f, camHeight: 7.5f, par: 9, mats),

                // Stage 06: 一方通行ベルトコンベア (5x5)
                BuildStage(
                    StagePrefabPaths[5],
                    "Stage 06: ベルトコンベア",
                    "コンベア",
                    "コンベアに のると やじるしの ほうへ じどうで すすむよ！",
                    ">>v#G\n" +
                    "^.#^.\n" +
                    "^..^.\n" +
                    ".#.#.\n" +
                    "S..#.",
                    camDist: 10.5f, camHeight: 7.5f, par: 7, mats),

                // Stage 07: ワープポータル (5x5)
                BuildStage(
                    StagePrefabPaths[6],
                    "Stage 07: ワープ ポータル",
                    "ワープ",
                    "ひかる ワープに のると もうひとつの ワープへ しゅんかんいどう！",
                    "1.#.G\n" +
                    "#.#.#\n" +
                    "..#1.\n" +
                    "..#.#\n" +
                    "S.#..",
                    camDist: 10.5f, camHeight: 7.5f, par: 10, mats),

                // Stage 08: バッテリー回収 (5x5)
                BuildStage(
                    StagePrefabPaths[7],
                    "Stage 08: バッテリー 回収",
                    "アイテム",
                    "ひかる バッテリーを ぜんぶ ひろってから ゴールへ いこう！",
                    "C.#.G\n" +
                    "..#..\n" +
                    "...C.\n" +
                    ".#.##\n" +
                    "S....",
                    camDist: 10.5f, camHeight: 7.5f, par: 9, mats),

                // Stage 09: タイミング開閉壁 + 制御ブロック (7x7)
                BuildStage(
                    StagePrefabPaths[8],
                    "Stage 09: うごく カベ (7x7)",
                    "うごくカベ",
                    "点めつする カベは 1アクションごとに あがったり さがったり！",
                    "##..t.G\n" +
                    "...###.\n" +
                    ".#...#.\n" +
                    ".T.#.##\n" +
                    ".#.###.\n" +
                    ".#.....\n" +
                    "S......",
                    camDist: 13.8f, camHeight: 9.8f, par: 10, mats),

                // Stage 10: 全ギミック総まとめ 7x7 大迷路
                BuildStage(
                    StagePrefabPaths[9],
                    "Stage 10: ぜんギミック だいめいろ",
                    "総まとめ",
                    "ハードル・こおり・スイッチ扉・コンベア・ワープを ぜんぶ つかおう！",
                    "KII..1G\n" +
                    "###..##\n" +
                    "...H.#.\n" +
                    ".###v#.\n" +
                    ".#.#C#.\n" +
                    ".#.#D#.\n" +
                    "S###1#.",
                    camDist: 14.0f, camHeight: 10.0f, par: 14, mats)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ProtoStageLibraryBuilder] 全 {created.Count} ステージの Prefab を生成しました！");
            return created;
        }

        private class GimmickMats
        {
            public Material FloorLight;
            public Material FloorDark;
            public Material Wall;
            public Material Start;
            public Material Goal;
            public Material Ice;
            public Material IceShine;
            public Material SwitchBase;
            public Material SwitchRed;
            public Material GateLaser;
            public Material ConveyorBase;
            public Material ConveyorArrow;
            public Material WarpBase;
            public Material WarpRing;
            public Material BatteryGold;
            public Material BatteryGlow;
            public Material ToggleWall;
            public Material DarkMetal;
            public Material HurdleOrange;
            public Material White;
        }

        private static GimmickMats EnsureGimmickMaterials()
        {
            return new GimmickMats
            {
                FloorLight = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Floor_Light.mat") ?? CreateMat("Mat_G_FloorL", new Color(0.86f, 0.88f, 0.90f)),
                FloorDark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Floor_Dark.mat") ?? CreateMat("Mat_G_FloorD", new Color(0.70f, 0.74f, 0.78f)),
                Wall = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Wall.mat") ?? CreateMat("Mat_G_Wall", new Color(0.26f, 0.30f, 0.38f)),
                Start = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Start.mat") ?? CreateMat("Mat_G_Start", new Color(0.22f, 0.56f, 0.88f)),
                Goal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_Goal.mat") ?? CreateMat("Mat_G_Goal", new Color(0.95f, 0.76f, 0.15f)),
                Ice = CreateMat("Mat_G_Ice", new Color(0.50f, 0.86f, 1.00f)),
                IceShine = CreateMat("Mat_G_IceShine", new Color(0.88f, 0.97f, 1.00f)),
                SwitchBase = CreateMat("Mat_G_SwitchBase", new Color(0.25f, 0.28f, 0.34f)),
                SwitchRed = CreateMat("Mat_G_SwitchRed", new Color(0.95f, 0.22f, 0.22f)),
                GateLaser = CreateMat("Mat_G_GateLaser", new Color(1.00f, 0.24f, 0.28f)),
                ConveyorBase = CreateMat("Mat_G_ConveyorBase", new Color(0.22f, 0.26f, 0.32f)),
                ConveyorArrow = CreateMat("Mat_G_ConveyorArrow", new Color(0.98f, 0.82f, 0.14f)),
                WarpBase = CreateMat("Mat_G_WarpBase", new Color(0.24f, 0.14f, 0.42f)),
                WarpRing = CreateMat("Mat_G_WarpRing", new Color(0.68f, 0.32f, 1.00f)),
                BatteryGold = CreateMat("Mat_G_BatteryGold", new Color(1.00f, 0.82f, 0.12f)),
                BatteryGlow = CreateMat("Mat_G_BatteryGlow", new Color(0.20f, 0.95f, 0.88f)),
                ToggleWall = CreateMat("Mat_G_ToggleWall", new Color(0.92f, 0.42f, 0.12f)),
                DarkMetal = CreateMat("Mat_G_DarkMetal", new Color(0.18f, 0.20f, 0.25f)),
                HurdleOrange = CreateMat("Mat_G_HurdleOrange", new Color(0.96f, 0.48f, 0.10f)),
                White = CreateMat("Mat_G_White", new Color(0.96f, 0.96f, 0.96f))
            };
        }

        private static Material CreateMat(string name, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static GameObject BuildStage(
            string savePath,
            string displayName,
            string gimmickTag,
            string hintMessage,
            string layoutText,
            float camDist,
            float camHeight,
            int par,
            GimmickMats mats)
        {
            string[] rawLines = layoutText.Replace("\r\n", "\n").Split('\n');
            var rows = new List<string>();
            foreach (string line in rawLines)
            {
                if (!string.IsNullOrEmpty(line)) rows.Add(line);
            }

            int depth = rows.Count;
            int width = 0;
            foreach (string r in rows) if (r.Length > width) width = r.Length;
            int gridSize = Mathf.Max(width, depth);
            float offsetX = (width - 1) * 0.5f;
            float offsetZ = (depth - 1) * 0.5f;

            var root = new GameObject(Path.GetFileNameWithoutExtension(savePath));
            var stageInfo = root.AddComponent<StageInfo>();
            var metaHint = root.AddComponent<StageMetaHint>();
            metaHint.Configure(gimmickTag, hintMessage);

            var floors = new GameObject("Floors");
            floors.transform.SetParent(root.transform, false);
            var obstacles = new GameObject("Obstacles");
            obstacles.transform.SetParent(root.transform, false);
            var items = new GameObject("Items");
            items.transform.SetParent(root.transform, false);

            Transform startPoint = null;
            Transform goalPoint = null;

            for (int row = 0; row < depth; row++)
            {
                string line = rows[row];
                float z = (depth - 1 - row) - offsetZ;

                for (int col = 0; col < line.Length; col++)
                {
                    char ch = line[col];
                    if (ch == '_' || ch == ' ') continue; // 穴（床なし）

                    float x = col - offsetX;
                    bool isLight = ((row + col) % 2) == 0;

                    // 1. 床生成
                    switch (ch)
                    {
                        case 'S':
                            CreateFloorCube($"Start_{col}_{row}", floors.transform, new Vector3(x, 0f, z), "Floor", mats.Start);
                            var sp = new GameObject("StartPoint");
                            sp.transform.SetParent(root.transform, false);
                            sp.transform.localPosition = new Vector3(x, 0.1f, z);
                            startPoint = sp.transform;
                            break;

                        case 'G':
                            CreateGoalTile($"Goal_{col}_{row}", floors.transform, new Vector3(x, 0f, z), mats.Goal);
                            var gp = new GameObject("GoalPoint");
                            gp.transform.SetParent(root.transform, false);
                            gp.transform.localPosition = new Vector3(x, 0.1f, z);
                            goalPoint = gp.transform;
                            break;

                        case 'I':
                            CreateIceTile($"Ice_{col}_{row}", floors.transform, new Vector3(x, 0f, z), mats);
                            break;

                        case 'K':
                            CreateSwitchTile($"Switch_{col}_{row}", floors.transform, new Vector3(x, 0f, z), linkId: 1, mats);
                            break;

                        case '^':
                            CreateConveyorTile($"ConveyorN_{col}_{row}", floors.transform, new Vector3(x, 0f, z), Vector3.forward, mats);
                            break;
                        case 'v':
                            CreateConveyorTile($"ConveyorS_{col}_{row}", floors.transform, new Vector3(x, 0f, z), Vector3.back, mats);
                            break;
                        case '>':
                            CreateConveyorTile($"ConveyorE_{col}_{row}", floors.transform, new Vector3(x, 0f, z), Vector3.right, mats);
                            break;
                        case '<':
                            CreateConveyorTile($"ConveyorW_{col}_{row}", floors.transform, new Vector3(x, 0f, z), Vector3.left, mats);
                            break;

                        case '1':
                            CreateWarpTile($"Warp1_{col}_{row}", floors.transform, new Vector3(x, 0f, z), linkId: 1, mats);
                            break;

                        default:
                            CreateFloorCube($"Floor_{col}_{row}", floors.transform, new Vector3(x, 0f, z), "Floor", isLight ? mats.FloorLight : mats.FloorDark);
                            break;
                    }

                    // 2. 障害物・アイテム生成
                    switch (ch)
                    {
                        case '#':
                            CreateWallObstacle($"Wall_{col}_{row}", obstacles.transform, new Vector3(x, 0.5f, z), mats.Wall);
                            break;

                        case 'H':
                            CreateHurdleObstacle($"Hurdle_{col}_{row}", obstacles.transform, new Vector3(x, 0.325f, z), mats);
                            break;

                        case 'D':
                            CreateGateObstacle($"LaserGate_{col}_{row}", obstacles.transform, new Vector3(x, 0.5f, z), linkId: 1, mats);
                            break;

                        case 'T':
                            CreateToggleWall($"ToggleWallClosed_{col}_{row}", obstacles.transform, new Vector3(x, 0.5f, z), startsClosed: true, mats);
                            break;

                        case 't':
                            CreateToggleWall($"ToggleWallOpen_{col}_{row}", obstacles.transform, new Vector3(x, 0.5f, z), startsClosed: false, mats);
                            break;

                        case 'C':
                            CreateBatteryItem($"Battery_{col}_{row}", items.transform, new Vector3(x, 0.5f, z), mats);
                            break;
                    }
                }
            }

            stageInfo.Configure(displayName, gridSize, startPoint, goalPoint, camDist, camHeight, par);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, savePath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject CreateFloorCube(string name, Transform parent, Vector3 pos, string tag, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.tag = tag;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(0.9f, 0.2f, 0.9f);
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void CreateGoalTile(string name, Transform parent, Vector3 pos, Material matGoal)
        {
            var root = new GameObject(name);
            root.tag = "Goal";
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            var floor = CreateFloorCube("GoalFloor", root.transform, Vector3.zero, "Goal", matGoal);
            var marker = CreateNoCol(PrimitiveType.Cube, "GoalMarker", root.transform, new Vector3(0f, 0.65f, 0f), new Vector3(0.28f, 0.28f, 0.28f), matGoal);
            marker.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
        }

        private static void CreateIceTile(string name, Transform parent, Vector3 pos, GimmickMats mats)
        {
            var root = new GameObject(name);
            root.tag = "Floor";
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            var st = root.AddComponent<SpecialTile>();
            st.Configure(SpecialTileType.Ice);

            CreateFloorCube("IceFloor", root.transform, Vector3.zero, "Floor", mats.Ice);
            var shine1 = CreateNoCol(PrimitiveType.Cube, "Shine1", root.transform, new Vector3(-0.14f, 0.11f, 0.10f), new Vector3(0.38f, 0.02f, 0.08f), mats.IceShine);
            shine1.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
            var shine2 = CreateNoCol(PrimitiveType.Cube, "Shine2", root.transform, new Vector3(0.16f, 0.11f, -0.14f), new Vector3(0.28f, 0.02f, 0.06f), mats.IceShine);
            shine2.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
        }

        private static void CreateSwitchTile(string name, Transform parent, Vector3 pos, int linkId, GimmickMats mats)
        {
            var root = new GameObject(name);
            root.tag = "Floor";
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            CreateFloorCube("SwitchBase", root.transform, Vector3.zero, "Floor", mats.SwitchBase);
            var button = CreateNoCol(PrimitiveType.Cylinder, "SwitchButton", root.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.56f, 0.08f, 0.56f), mats.SwitchRed);

            var st = root.AddComponent<SpecialTile>();
            st.Configure(SpecialTileType.Switch, id: linkId, highlight: button.transform);
        }

        private static void CreateConveyorTile(string name, Transform parent, Vector3 pos, Vector3 dir, GimmickMats mats)
        {
            var root = new GameObject(name);
            root.tag = "Floor";
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            CreateFloorCube("ConveyorBase", root.transform, Vector3.zero, "Floor", mats.ConveyorBase);

            var arrowHolder = new GameObject("ArrowVisual");
            arrowHolder.transform.SetParent(root.transform, false);
            arrowHolder.transform.localPosition = new Vector3(0f, 0.115f, 0f);
            arrowHolder.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);

            CreateNoCol(PrimitiveType.Cube, "Shaft", arrowHolder.transform, new Vector3(0f, 0f, -0.08f), new Vector3(0.16f, 0.03f, 0.34f), mats.ConveyorArrow);
            var l = CreateNoCol(PrimitiveType.Cube, "TipL", arrowHolder.transform, new Vector3(-0.10f, 0f, 0.10f), new Vector3(0.30f, 0.03f, 0.12f), mats.ConveyorArrow);
            l.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            var r = CreateNoCol(PrimitiveType.Cube, "TipR", arrowHolder.transform, new Vector3(0.10f, 0f, 0.10f), new Vector3(0.30f, 0.03f, 0.12f), mats.ConveyorArrow);
            r.transform.localRotation = Quaternion.Euler(0f, -45f, 0f);

            var st = root.AddComponent<SpecialTile>();
            st.Configure(SpecialTileType.Conveyor, conveyorDir: dir);
        }

        private static void CreateWarpTile(string name, Transform parent, Vector3 pos, int linkId, GimmickMats mats)
        {
            var root = new GameObject(name);
            root.tag = "Floor";
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            CreateFloorCube("WarpBase", root.transform, Vector3.zero, "Floor", mats.WarpBase);
            CreateNoCol(PrimitiveType.Cylinder, "WarpRingOuter", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.72f, 0.03f, 0.72f), mats.WarpRing);
            CreateNoCol(PrimitiveType.Cylinder, "WarpCore", root.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.42f, 0.03f, 0.42f), mats.BatteryGlow);

            var st = root.AddComponent<SpecialTile>();
            st.Configure(SpecialTileType.Warp, id: linkId);
        }

        private static void CreateWallObstacle(string name, Transform parent, Vector3 pos, Material matWall)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.tag = "Wall";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(0.9f, 1.0f, 0.9f);
            if (matWall != null) go.GetComponent<Renderer>().sharedMaterial = matWall;
            var obs = go.AddComponent<ObstacleBase>();
            obs.Configure(ObstacleType.Wall, blocks: true, jumpable: false, resets: false);
        }

        private static void CreateHurdleObstacle(string name, Transform parent, Vector3 pos, GimmickMats mats)
        {
            var root = new GameObject(name);
            root.tag = "Wall";
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.85f, 0.45f, 0.85f);

            var obs = root.AddComponent<ObstacleBase>();
            obs.Configure(ObstacleType.LowBarrier, blocks: true, jumpable: true, resets: false);

            var visual = new GameObject("HurdleVisual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, -0.225f, 0f);

            CreateNoCol(PrimitiveType.Cube, "Post_FL", visual.transform, new Vector3(-0.34f, 0.22f, -0.26f), new Vector3(0.08f, 0.44f, 0.08f), mats.DarkMetal);
            CreateNoCol(PrimitiveType.Cube, "Post_FR", visual.transform, new Vector3(0.34f, 0.22f, -0.26f), new Vector3(0.08f, 0.44f, 0.08f), mats.DarkMetal);
            CreateNoCol(PrimitiveType.Cube, "Post_BL", visual.transform, new Vector3(-0.34f, 0.22f, 0.26f), new Vector3(0.08f, 0.44f, 0.08f), mats.DarkMetal);
            CreateNoCol(PrimitiveType.Cube, "Post_BR", visual.transform, new Vector3(0.34f, 0.22f, 0.26f), new Vector3(0.08f, 0.44f, 0.08f), mats.DarkMetal);

            CreateNoCol(PrimitiveType.Cube, "BarF_1", visual.transform, new Vector3(-0.24f, 0.38f, -0.26f), new Vector3(0.24f, 0.11f, 0.10f), mats.HurdleOrange);
            CreateNoCol(PrimitiveType.Cube, "BarF_2", visual.transform, new Vector3(0.00f, 0.38f, -0.26f), new Vector3(0.24f, 0.11f, 0.10f), mats.White);
            CreateNoCol(PrimitiveType.Cube, "BarF_3", visual.transform, new Vector3(0.24f, 0.38f, -0.26f), new Vector3(0.24f, 0.11f, 0.10f), mats.HurdleOrange);

            CreateNoCol(PrimitiveType.Cube, "BarB_1", visual.transform, new Vector3(-0.24f, 0.38f, 0.26f), new Vector3(0.24f, 0.11f, 0.10f), mats.HurdleOrange);
            CreateNoCol(PrimitiveType.Cube, "BarB_2", visual.transform, new Vector3(0.00f, 0.38f, 0.26f), new Vector3(0.24f, 0.11f, 0.10f), mats.White);
            CreateNoCol(PrimitiveType.Cube, "BarB_3", visual.transform, new Vector3(0.24f, 0.38f, 0.26f), new Vector3(0.24f, 0.11f, 0.10f), mats.HurdleOrange);

            CreateNoCol(PrimitiveType.Cube, "SideBar_L", visual.transform, new Vector3(-0.34f, 0.38f, 0f), new Vector3(0.10f, 0.10f, 0.52f), mats.HurdleOrange);
            CreateNoCol(PrimitiveType.Cube, "SideBar_R", visual.transform, new Vector3(0.34f, 0.38f, 0f), new Vector3(0.10f, 0.10f, 0.52f), mats.HurdleOrange);
        }

        private static void CreateGateObstacle(string name, Transform parent, Vector3 pos, int linkId, GimmickMats mats)
        {
            var root = new GameObject(name);
            root.tag = "Wall";
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.9f, 1.0f, 0.9f);

            var obs = root.AddComponent<ObstacleBase>();
            obs.Configure(ObstacleType.Wall, blocks: true, jumpable: false, resets: false);

            var moving = new GameObject("GateVisual");
            moving.transform.SetParent(root.transform, false);
            CreateNoCol(PrimitiveType.Cube, "PillarL", moving.transform, new Vector3(-0.36f, 0f, 0f), new Vector3(0.14f, 0.96f, 0.18f), mats.DarkMetal);
            CreateNoCol(PrimitiveType.Cube, "PillarR", moving.transform, new Vector3(0.36f, 0f, 0f), new Vector3(0.14f, 0.96f, 0.18f), mats.DarkMetal);
            CreateNoCol(PrimitiveType.Cube, "Laser1", moving.transform, new Vector3(0f, -0.22f, 0f), new Vector3(0.66f, 0.10f, 0.10f), mats.GateLaser);
            CreateNoCol(PrimitiveType.Cube, "Laser2", moving.transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.66f, 0.10f, 0.10f), mats.GateLaser);
            CreateNoCol(PrimitiveType.Cube, "Laser3", moving.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.66f, 0.10f, 0.10f), mats.GateLaser);

            var barrier = root.AddComponent<DynamicBarrier>();
            barrier.Configure(DynamicBarrier.BarrierMode.SwitchGate, linkId, initialClosed: true, visual: moving.transform);
        }

        private static void CreateToggleWall(string name, Transform parent, Vector3 pos, bool startsClosed, GimmickMats mats)
        {
            var root = new GameObject(name);
            root.tag = "Wall";
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.86f, 1.0f, 0.86f);

            var obs = root.AddComponent<ObstacleBase>();
            obs.Configure(ObstacleType.Wall, blocks: true, jumpable: false, resets: false);

            var moving = new GameObject("ToggleVisual");
            moving.transform.SetParent(root.transform, false);
            CreateNoCol(PrimitiveType.Cube, "Core", moving.transform, Vector3.zero, new Vector3(0.82f, 0.92f, 0.82f), mats.ToggleWall);
            CreateNoCol(PrimitiveType.Cube, "StripeTop", moving.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.86f, 0.14f, 0.86f), mats.DarkMetal);
            CreateNoCol(PrimitiveType.Cube, "StripeBot", moving.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.86f, 0.14f, 0.86f), mats.DarkMetal);

            var barrier = root.AddComponent<DynamicBarrier>();
            barrier.Configure(DynamicBarrier.BarrierMode.TogglePerAction, 0, initialClosed: startsClosed, visual: moving.transform);
        }

        private static void CreateBatteryItem(string name, Transform parent, Vector3 pos, GimmickMats mats)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            var col = root.AddComponent<SphereCollider>();
            col.radius = 0.34f;
            col.isTrigger = true;

            var visual = new GameObject("BatteryVisual");
            visual.transform.SetParent(root.transform, false);
            CreateNoCol(PrimitiveType.Cylinder, "Body", visual.transform, Vector3.zero, new Vector3(0.28f, 0.24f, 0.28f), mats.BatteryGold);
            CreateNoCol(PrimitiveType.Cylinder, "Core", visual.transform, Vector3.zero, new Vector3(0.31f, 0.10f, 0.31f), mats.BatteryGlow);
            CreateNoCol(PrimitiveType.Cylinder, "Cap", visual.transform, new Vector3(0f, 0.26f, 0f), new Vector3(0.14f, 0.05f, 0.14f), mats.DarkMetal);

            var comp = root.AddComponent<CollectibleBattery>();
            comp.Configure(visual.transform);
        }

        private static GameObject CreateNoCol(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
