using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

namespace Prototype3D.Editor
{
    public static class Prototype3DBuilder
    {
        private const string RootDir = "Assets/Prototype3D";
        private const string MatDir = RootDir + "/Materials";
        private const string FontDir = RootDir + "/Fonts";
        private const string PrefabDir = RootDir + "/Prefabs";
        private const string SceneDir = RootDir + "/Scenes";
        private const string ScenePath = SceneDir + "/TrainBlockPrototype.unity";

        private static TMP_FontAsset EnsureJapaneseFontAsset()
        {
            EnsureFolder(RootDir);
            EnsureFolder(FontDir);
            string assetPath = $"{FontDir}/ProtoJP_SDF.asset";

            string preloadChars =
                "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz !?:|/()-+×★☆◀▶[]【】、。「」・" +
                "あいうえおかきくけこさしすせそたちつてとなにぬねのはひふへほまみむめもやゆよらりるれろわをんがぎぐげござじずぜぞだぢづでどばびぶべぼぱぴぷぺぽっゃゅょ" +
                "アイウエオカキクケコサシスセソタチツテトナニヌネノハヒフヘホマミムメモヤユヨラリルレロワヲンガギグゲゴザジズゼゾダヂヅデドバビブベボパピプペポッャュョー" +
                "一歩進向右左出発位置全消次操作視点接続中迷路目標以内個連結完了回数切替車両壁制御回収総扉点音真上変更";

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null && existing.atlasTexture != null && existing.material != null)
            {
                existing.TryAddCharacters(preloadChars, out _);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            string[] candidatePaths =
            {
                "C:/Windows/Fonts/meiryob.ttc",
                "C:/Windows/Fonts/meiryo.ttc",
                "C:/Windows/Fonts/YuGothB.ttc",
                "C:/Windows/Fonts/msgothic.ttc"
            };

            string chosenPath = null;
            foreach (var p in candidatePaths)
            {
                if (System.IO.File.Exists(p)) { chosenPath = p; break; }
            }

            if (string.IsNullOrEmpty(chosenPath))
            {
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MEIRYO SDF.asset");
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(
                chosenPath,
                0,
                44,
                4,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                1024,
                1024);

            if (fontAsset == null)
            {
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MEIRYO SDF.asset");
            }

            fontAsset.name = "ProtoJP_SDF";
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fontAsset.TryAddCharacters(preloadChars, out _);

            AssetDatabase.CreateAsset(fontAsset, assetPath);
            if (fontAsset.atlasTexture != null)
            {
                fontAsset.atlasTexture.name = "ProtoJP_SDF Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = "ProtoJP_SDF Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        [MenuItem("Tools/CG-AC/3Dブロック列車プロトタイプを再構築")]
        public static void BuildAll()
        {
            BuildPrefabs();
            BuildPrototypeScene();
            Debug.Log("[Prototype3DBuilder] Prefab群と TrainBlockPrototype シーンの再構築が完了しました！");
        }

        public static void BuildPrefabs()
        {
            EnsureFolder(RootDir);
            EnsureFolder(PrefabDir);

            // マテリアル読み込み
            var matBody = LoadMat("Mat_Robot_Body");
            var matVisor = LoadMat("Mat_Robot_Visor");
            var matBackpack = LoadMat("Mat_Robot_Backpack");
            var matRed = LoadMat("Mat_Robot_AccentRed");
            var matArrow = LoadMat("Mat_DirectionArrow");

            var matMove = LoadMat("Mat_Block_Move");
            var matRight = LoadMat("Mat_Block_TurnRight");
            var matLeft = LoadMat("Mat_Block_TurnLeft");
            var matJump = LoadMat("Mat_Block_Jump");
            var matLoop = LoadMat("Mat_Block_Loop");
            var matLoopEnd = LoadMat("Mat_Block_LoopEnd");
            var matIf = LoadMat("Mat_Block_If");
            var matUntilWall = LoadMat("Mat_Block_UntilWall");

            var matEngine = LoadMat("Mat_Train_Engine");
            var matMetal = LoadMat("Mat_Train_Metal");
            var matGold = LoadMat("Mat_Train_Gold");
            var matSnapGhost = LoadMat("Mat_SnapGhost");
            ConfigureTransparentMaterial(matSnapGhost, new Color(0.25f, 0.85f, 1.0f, 0.45f));

            var jpFont = EnsureJapaneseFontAsset();

            // 1. RobotPlayer.prefab
            CreateRobotPlayerPrefab(matBody, matVisor, matBackpack, matRed, matArrow);

            // 2. TrainEngine.prefab
            CreateTrainEnginePrefab(matEngine, matMetal, matGold, jpFont);

            // 3. うごき系 3D 車両 Prefab (4種)
            CreateCommandCarPrefab("TrainCar_Move", CommandType.MoveForward, "すすむ", matMove, matMetal, matGold, matBody, matRed, jpFont);
            CreateCommandCarPrefab("TrainCar_TurnRight", CommandType.TurnRight, "みぎ", matRight, matMetal, matGold, matBody, matRed, jpFont);
            CreateCommandCarPrefab("TrainCar_TurnLeft", CommandType.TurnLeft, "ひだり", matLeft, matMetal, matGold, matBody, matRed, jpFont);
            CreateCommandCarPrefab("TrainCar_Jump", CommandType.Jump, "ジャンプ", matJump, matMetal, matGold, matBody, matRed, jpFont);

            // 4. せいぎょ系 3D 車両 Prefab (4種)
            CreateCommandCarPrefab("TrainCar_LoopStart", CommandType.LoopStart, "くりかえし", matLoop, matMetal, matGold, matBody, matRed, jpFont, labelColor: Color.black);
            CreateCommandCarPrefab("TrainCar_LoopEnd", CommandType.LoopEnd, "ここまで", matLoopEnd, matMetal, matGold, matBody, matRed, jpFont);
            CreateCommandCarPrefab("TrainCar_IfWall", CommandType.IfWallAhead, "まえカベ", matIf, matMetal, matGold, matBody, matRed, jpFont);
            CreateCommandCarPrefab("TrainCar_UntilWall", CommandType.MoveUntilWall, "カベまで", matUntilWall, matMetal, matGold, matBody, matRed, jpFont);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void CreateRobotPlayerPrefab(
            Material matBody, Material matVisor, Material matBackpack, Material matRed, Material matArrow)
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer == -1) playerLayer = 0;

            var root = new GameObject("RobotPlayer");
            root.tag = "Player";
            root.layer = playerLayer;

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.radius = 0.28f;
            col.height = 0.9f;

            var controller = root.AddComponent<RobotPlayerController>();

            var visual = new GameObject("VisualRoot");
            visual.transform.SetParent(root.transform, false);
            controller.SetVisualRoot(visual.transform);

            CreatePart(PrimitiveType.Cube, "Foot_L", visual.transform, new Vector3(-0.12f, 0.08f, 0.02f), new Vector3(0.14f, 0.16f, 0.24f), matBackpack);
            CreatePart(PrimitiveType.Cube, "Foot_R", visual.transform, new Vector3(0.12f, 0.08f, 0.02f), new Vector3(0.14f, 0.16f, 0.24f), matBackpack);
            CreatePart(PrimitiveType.Cube, "Torso", visual.transform, new Vector3(0f, 0.34f, 0f), new Vector3(0.42f, 0.36f, 0.30f), matBody);
            CreatePart(PrimitiveType.Cube, "ChestCore", visual.transform, new Vector3(0f, 0.36f, 0.16f), new Vector3(0.16f, 0.10f, 0.04f), matVisor);
            CreatePart(PrimitiveType.Cube, "Arm_L", visual.transform, new Vector3(-0.27f, 0.34f, 0.04f), new Vector3(0.10f, 0.26f, 0.14f), matBody);
            CreatePart(PrimitiveType.Cube, "Arm_R", visual.transform, new Vector3(0.27f, 0.34f, 0.04f), new Vector3(0.10f, 0.26f, 0.14f), matBody);
            CreatePart(PrimitiveType.Cube, "Head", visual.transform, new Vector3(0f, 0.68f, 0.02f), new Vector3(0.38f, 0.30f, 0.34f), matBody);
            CreatePart(PrimitiveType.Cube, "Visor", visual.transform, new Vector3(0f, 0.69f, 0.19f), new Vector3(0.32f, 0.14f, 0.05f), matVisor);
            CreatePart(PrimitiveType.Cylinder, "AntennaStem", visual.transform, new Vector3(0f, 0.89f, 0f), new Vector3(0.03f, 0.08f, 0.03f), matBackpack);
            CreatePart(PrimitiveType.Sphere, "AntennaTip", visual.transform, new Vector3(0f, 0.98f, 0f), new Vector3(0.09f, 0.09f, 0.09f), matRed);
            CreatePart(PrimitiveType.Cube, "Backpack", visual.transform, new Vector3(0f, 0.38f, -0.20f), new Vector3(0.30f, 0.30f, 0.14f), matBackpack);
            CreatePart(PrimitiveType.Cube, "TailLight_L", visual.transform, new Vector3(-0.08f, 0.44f, -0.27f), new Vector3(0.07f, 0.07f, 0.03f), matRed);
            CreatePart(PrimitiveType.Cube, "TailLight_R", visual.transform, new Vector3(0.08f, 0.44f, -0.27f), new Vector3(0.07f, 0.07f, 0.03f), matRed);

            var arrowRoot = new GameObject("DirectionArrow");
            arrowRoot.transform.SetParent(root.transform, false);
            arrowRoot.transform.localPosition = new Vector3(0f, 0.03f, 0.38f);
            CreatePart(PrimitiveType.Cube, "ArrowShaft", arrowRoot.transform, new Vector3(0f, 0f, -0.06f), new Vector3(0.10f, 0.03f, 0.16f), matArrow);
            var tipL = CreatePart(PrimitiveType.Cube, "ArrowHeadL", arrowRoot.transform, new Vector3(-0.06f, 0f, 0.04f), new Vector3(0.16f, 0.03f, 0.07f), matArrow);
            tipL.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            var tipR = CreatePart(PrimitiveType.Cube, "ArrowHeadR", arrowRoot.transform, new Vector3(0.06f, 0f, 0.04f), new Vector3(0.16f, 0.03f, 0.07f), matArrow);
            tipR.transform.localRotation = Quaternion.Euler(0f, -45f, 0f);

            SetLayerRecursive(root, playerLayer);

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/RobotPlayer.prefab");
            Object.DestroyImmediate(root);
        }

        private static void CreateTrainEnginePrefab(Material matEngine, Material matMetal, Material matGold, TMP_FontAsset font)
        {
            int blockLayer = GetBlockUILayer();
            var root = new GameObject("TrainEngine");

            CreatePart(PrimitiveType.Cube, "Chassis", root.transform, new Vector3(0f, 0.16f, 0f), new Vector3(1.40f, 0.18f, 0.96f), matMetal);
            CreatePart(PrimitiveType.Cube, "Cabin", root.transform, new Vector3(0.24f, 0.56f, 0f), new Vector3(0.76f, 0.64f, 0.90f), matEngine);
            CreatePart(PrimitiveType.Cube, "Roof", root.transform, new Vector3(0.24f, 0.91f, 0f), new Vector3(0.86f, 0.08f, 0.98f), matGold);
            var boiler = CreatePart(PrimitiveType.Cylinder, "Boiler", root.transform, new Vector3(-0.34f, 0.44f, 0f), new Vector3(0.56f, 0.34f, 0.56f), matMetal);
            boiler.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreatePart(PrimitiveType.Cylinder, "Chimney", root.transform, new Vector3(-0.46f, 0.80f, 0f), new Vector3(0.20f, 0.22f, 0.20f), matMetal);
            CreatePart(PrimitiveType.Cylinder, "ChimneyRim", root.transform, new Vector3(-0.46f, 0.99f, 0f), new Vector3(0.28f, 0.04f, 0.28f), matGold);
            CreatePart(PrimitiveType.Sphere, "Headlight", root.transform, new Vector3(-0.69f, 0.46f, 0f), new Vector3(0.16f, 0.16f, 0.16f), matGold);

            CreateWheel(root.transform, new Vector3(-0.38f, 0.12f, -0.50f), matGold);
            CreateWheel(root.transform, new Vector3(0.36f, 0.12f, -0.50f), matGold);
            CreateWheel(root.transform, new Vector3(-0.38f, 0.12f, 0.50f), matGold);
            CreateWheel(root.transform, new Vector3(0.36f, 0.12f, 0.50f), matGold);

            CreatePart(PrimitiveType.Cube, "CouplerBar", root.transform, new Vector3(0.78f, 0.20f, 0f), new Vector3(0.22f, 0.10f, 0.16f), matMetal);
            CreatePart(PrimitiveType.Sphere, "CouplerKnob", root.transform, new Vector3(0.90f, 0.20f, 0f), new Vector3(0.20f, 0.20f, 0.20f), matGold);

            CreateBlockLabel(root.transform, "スタート", new Vector3(0.24f, 0.97f, 0f), 2.3f, font, Color.black);

            SetLayerRecursive(root, blockLayer);
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/TrainEngine.prefab");
            Object.DestroyImmediate(root);
        }

        private static void CreateCommandCarPrefab(
            string prefabName,
            CommandType cmdType,
            string label,
            Material matBody,
            Material matMetal,
            Material matGold,
            Material matIcon,
            Material matAccentRed,
            TMP_FontAsset font,
            Color? labelColor = null)
        {
            int blockLayer = GetBlockUILayer();
            var root = new GameObject(prefabName);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.42f, 0f);
            col.size = new Vector3(1.26f, 0.84f, 1.05f);

            var item = root.AddComponent<TrainBlockItem>();

            var visual = new GameObject("BodyRoot");
            visual.transform.SetParent(root.transform, false);

            // 台車
            CreatePart(PrimitiveType.Cube, "Chassis", visual.transform, new Vector3(0f, 0.14f, 0f), new Vector3(1.16f, 0.14f, 0.92f), matMetal);
            // メインブロックボディ
            var mainBody = CreatePart(PrimitiveType.Cube, "CarBody", visual.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.10f, 0.50f, 0.88f), matBody);

            // 前後連結カプラー（-X と +X）
            CreatePart(PrimitiveType.Cube, "CouplerFrontBar", visual.transform, new Vector3(-0.64f, 0.20f, 0f), new Vector3(0.18f, 0.09f, 0.14f), matMetal);
            CreatePart(PrimitiveType.Sphere, "CouplerFrontKnob", visual.transform, new Vector3(-0.72f, 0.20f, 0f), new Vector3(0.16f, 0.16f, 0.16f), matGold);
            CreatePart(PrimitiveType.Cube, "CouplerBackBar", visual.transform, new Vector3(0.64f, 0.20f, 0f), new Vector3(0.18f, 0.09f, 0.14f), matMetal);
            CreatePart(PrimitiveType.Sphere, "CouplerBackKnob", visual.transform, new Vector3(0.72f, 0.20f, 0f), new Vector3(0.16f, 0.16f, 0.16f), matGold);

            // 車輪 × 4
            CreateWheel(visual.transform, new Vector3(-0.32f, 0.11f, -0.47f), matMetal);
            CreateWheel(visual.transform, new Vector3(0.32f, 0.11f, -0.47f), matMetal);
            CreateWheel(visual.transform, new Vector3(-0.32f, 0.11f, 0.47f), matMetal);
            CreateWheel(visual.transform, new Vector3(0.32f, 0.11f, 0.47f), matMetal);

            // 上面 3D アイコン＆制御装飾
            BuildCommand3DIcon(visual.transform, cmdType, matIcon, matGold, matAccentRed, matMetal);

            // 上面ラベル
            float fontSize = label.Length >= 5 ? 2.15f : (label.Length >= 4 ? 2.45f : 3.0f);
            CreateBlockLabel(visual.transform, label, new Vector3(0f, 0.72f, -0.24f), fontSize, font, labelColor ?? Color.white);

            // 立体回数バッジ（右上：×2 〜 ×5）
            var badgeRoot = new GameObject("CountBadge");
            badgeRoot.transform.SetParent(visual.transform, false);
            badgeRoot.transform.localPosition = new Vector3(0.42f, 0.80f, 0.30f);
            CreatePart(PrimitiveType.Cube, "BadgePlate", badgeRoot.transform, Vector3.zero, new Vector3(0.46f, 0.10f, 0.34f), matGold);
            TMP_Text badgeText = CreateBlockLabel(badgeRoot.transform, "×2", new Vector3(0f, 0.07f, 0f), 2.5f, font, Color.black);
            badgeRoot.SetActive(cmdType == CommandType.LoopStart);

            item.Configure(cmdType, paletteSource: false, visualRoot: visual.transform,
                mainRenderer: mainBody.GetComponent<Renderer>(), badgeRoot: badgeRoot, badgeText: badgeText);

            SetLayerRecursive(root, blockLayer);
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{prefabName}.prefab");
            Object.DestroyImmediate(root);
        }

        private static void BuildCommand3DIcon(
            Transform parent, CommandType cmdType,
            Material matIcon, Material matGold, Material matAccentRed, Material matMetal)
        {
            var iconRoot = new GameObject("CommandIcon3D");
            iconRoot.transform.SetParent(parent, false);
            iconRoot.transform.localPosition = new Vector3(0f, 0.72f, 0.15f);

            switch (cmdType)
            {
                case CommandType.MoveForward:
                    CreatePart(PrimitiveType.Cube, "Shaft", iconRoot.transform, new Vector3(0f, 0f, -0.06f), new Vector3(0.14f, 0.05f, 0.28f), matIcon);
                    CreateAngledPart("TipL", iconRoot.transform, new Vector3(-0.08f, 0f, 0.08f), new Vector3(0.24f, 0.05f, 0.10f), 45f, matIcon);
                    CreateAngledPart("TipR", iconRoot.transform, new Vector3(0.08f, 0f, 0.08f), new Vector3(0.24f, 0.05f, 0.10f), -45f, matIcon);
                    break;

                case CommandType.TurnRight:
                    CreatePart(PrimitiveType.Cube, "Vert", iconRoot.transform, new Vector3(-0.10f, 0f, -0.06f), new Vector3(0.12f, 0.05f, 0.24f), matIcon);
                    CreatePart(PrimitiveType.Cube, "Horiz", iconRoot.transform, new Vector3(0.02f, 0f, 0.06f), new Vector3(0.28f, 0.05f, 0.12f), matIcon);
                    CreateAngledPart("Tip1", iconRoot.transform, new Vector3(0.16f, 0f, 0.12f), new Vector3(0.18f, 0.05f, 0.08f), 45f, matIcon);
                    CreateAngledPart("Tip2", iconRoot.transform, new Vector3(0.16f, 0f, 0.00f), new Vector3(0.18f, 0.05f, 0.08f), -45f, matIcon);
                    break;

                case CommandType.TurnLeft:
                    CreatePart(PrimitiveType.Cube, "Vert", iconRoot.transform, new Vector3(0.10f, 0f, -0.06f), new Vector3(0.12f, 0.05f, 0.24f), matIcon);
                    CreatePart(PrimitiveType.Cube, "Horiz", iconRoot.transform, new Vector3(-0.02f, 0f, 0.06f), new Vector3(0.28f, 0.05f, 0.12f), matIcon);
                    CreateAngledPart("Tip1", iconRoot.transform, new Vector3(-0.16f, 0f, 0.12f), new Vector3(0.18f, 0.05f, 0.08f), -45f, matIcon);
                    CreateAngledPart("Tip2", iconRoot.transform, new Vector3(-0.16f, 0f, 0.00f), new Vector3(0.18f, 0.05f, 0.08f), 45f, matIcon);
                    break;

                case CommandType.Jump:
                    // 飛び越える山なりアーチアイコン
                    CreatePart(PrimitiveType.Cube, "ArcL", iconRoot.transform, new Vector3(-0.18f, 0.06f, -0.02f), new Vector3(0.12f, 0.14f, 0.12f), matIcon);
                    CreatePart(PrimitiveType.Cube, "ArcTop", iconRoot.transform, new Vector3(0f, 0.14f, 0.02f), new Vector3(0.32f, 0.10f, 0.12f), matIcon);
                    CreatePart(PrimitiveType.Cube, "ArcR", iconRoot.transform, new Vector3(0.18f, 0.06f, -0.02f), new Vector3(0.12f, 0.14f, 0.12f), matIcon);
                    CreatePart(PrimitiveType.Cube, "MiniBar", iconRoot.transform, new Vector3(0f, 0f, -0.02f), new Vector3(0.16f, 0.08f, 0.08f), matGold);
                    break;

                case CommandType.LoopStart:
                    // 開始カッコ '[' 柱＋ループ枠アイコン
                    CreatePart(PrimitiveType.Cube, "BracketPost", parent, new Vector3(-0.52f, 0.58f, 0f), new Vector3(0.10f, 0.76f, 0.90f), matGold);
                    CreatePart(PrimitiveType.Cube, "LoopTop", iconRoot.transform, new Vector3(0f, 0f, 0.10f), new Vector3(0.36f, 0.05f, 0.08f), matMetal);
                    CreatePart(PrimitiveType.Cube, "LoopBot", iconRoot.transform, new Vector3(0f, 0f, -0.10f), new Vector3(0.36f, 0.05f, 0.08f), matMetal);
                    CreatePart(PrimitiveType.Cube, "LoopL", iconRoot.transform, new Vector3(-0.16f, 0f, 0f), new Vector3(0.08f, 0.05f, 0.24f), matMetal);
                    CreatePart(PrimitiveType.Cube, "LoopR", iconRoot.transform, new Vector3(0.16f, 0f, 0f), new Vector3(0.08f, 0.05f, 0.24f), matMetal);
                    break;

                case CommandType.LoopEnd:
                    // 終了カッコ ']' 柱
                    CreatePart(PrimitiveType.Cube, "BracketEndPost", parent, new Vector3(0.52f, 0.58f, 0f), new Vector3(0.10f, 0.76f, 0.90f), matGold);
                    CreatePart(PrimitiveType.Cube, "StopSq", iconRoot.transform, Vector3.zero, new Vector3(0.24f, 0.05f, 0.24f), matIcon);
                    break;

                case CommandType.IfWallAhead:
                    // センサーレーダーアンテナ
                    CreatePart(PrimitiveType.Cylinder, "RadarStem", parent, new Vector3(-0.34f, 0.84f, 0.24f), new Vector3(0.06f, 0.16f, 0.06f), matMetal);
                    CreatePart(PrimitiveType.Sphere, "RadarTip", parent, new Vector3(-0.34f, 1.00f, 0.24f), new Vector3(0.18f, 0.18f, 0.18f), matGold);
                    CreatePart(PrimitiveType.Cube, "WallMark", iconRoot.transform, new Vector3(0.06f, 0.02f, 0.08f), new Vector3(0.36f, 0.10f, 0.10f), matIcon);
                    CreatePart(PrimitiveType.Sphere, "DetectDot", iconRoot.transform, new Vector3(0.06f, 0.02f, -0.08f), new Vector3(0.14f, 0.08f, 0.14f), matGold);
                    break;

                case CommandType.MoveUntilWall:
                    // 矢印＋壁ストップアイコン
                    CreatePart(PrimitiveType.Cube, "Shaft", iconRoot.transform, new Vector3(0f, 0f, -0.10f), new Vector3(0.12f, 0.05f, 0.20f), matIcon);
                    CreateAngledPart("TipL", iconRoot.transform, new Vector3(-0.07f, 0f, 0.00f), new Vector3(0.20f, 0.05f, 0.08f), 45f, matIcon);
                    CreateAngledPart("TipR", iconRoot.transform, new Vector3(0.07f, 0f, 0.00f), new Vector3(0.20f, 0.05f, 0.08f), -45f, matIcon);
                    CreatePart(PrimitiveType.Cube, "WallBar", iconRoot.transform, new Vector3(0f, 0.02f, 0.14f), new Vector3(0.42f, 0.08f, 0.08f), matGold);
                    break;
            }
        }

        private static void CreateAngledPart(string name, Transform parent, Vector3 pos, Vector3 scale, float yaw, Material mat)
        {
            var go = CreatePart(PrimitiveType.Cube, name, parent, pos, scale, mat);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private static void CreateWheel(Transform parent, Vector3 localPos, Material mat)
        {
            var w = CreatePart(PrimitiveType.Cylinder, "Wheel", parent, localPos, new Vector3(0.22f, 0.05f, 0.22f), mat);
            w.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        private static TMP_Text CreateBlockLabel(Transform parent, string text, Vector3 localPos, float fontSize, TMP_FontAsset font, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            if (font != null) tmp.font = font;

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1.4f, 0.5f);
            return tmp;
        }

        public static void BuildPrototypeScene()
        {
            EnsureFolder(SceneDir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int blockLayer = GetBlockUILayer();

            // 1. ライティング
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 2. 入力ハブ & 効果音マネージャー & 足跡軌跡ビジュアライザ
            var hubGo = new GameObject("WiimoteInputHub");
            hubGo.AddComponent<WiimoteInputHub>();

            var sfxGo = new GameObject("PrototypeSoundFX");
            sfxGo.AddComponent<PrototypeSoundFX>();

            var trailGo = new GameObject("RobotTrailVisualizer");
            var trailVis = trailGo.AddComponent<RobotTrailVisualizer>();

            // 3. ステップ式 10 ステージ Prefab を生成・読み込み＆初期ステージ配置
            var stagePrefabs = ProtoStageLibraryBuilder.BuildAllStages();
            var s1 = stagePrefabs.Count > 0 ? stagePrefabs[0] : AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Stages/Stage01_3x3.prefab");
            var stageInstance = (GameObject)PrefabUtility.InstantiatePrefab(s1);
            stageInstance.name = s1.name;
            stageInstance.transform.position = Vector3.zero;

            // 4. ロボット Player 配置
            var robotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/RobotPlayer.prefab");
            var robotInstance = (GameObject)PrefabUtility.InstantiatePrefab(robotPrefab);
            robotInstance.name = "RobotPlayer";
            var robotCtrl = robotInstance.GetComponent<RobotPlayerController>();
            robotCtrl.SetTrailVisualizer(trailVis);
            var s1Info = stageInstance.GetComponent<StageInfo>();
            if (s1Info != null)
            {
                robotInstance.transform.position = new Vector3(s1Info.GetPlayerStartPosition().x, 0.1f, s1Info.GetPlayerStartPosition().z);
                robotInstance.transform.rotation = s1Info.GetPlayerStartRotation();
            }

            // 5. 上部 3D 迷路用 Main Camera (Viewport: 上部 70%、FOV 44°で見やすく大きく表示！)
            var mainCamGo = new GameObject("Main Camera");
            mainCamGo.tag = "MainCamera";
            var mainCam = mainCamGo.AddComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.14f, 0.18f, 0.26f, 1f);
            mainCam.rect = new Rect(0f, 0.30f, 1f, 0.70f);
            mainCam.fieldOfView = 44f;
            mainCam.cullingMask = ~(1 << blockLayer);
            mainCam.depth = 0;
            mainCamGo.AddComponent<AudioListener>();
            mainCamGo.AddComponent<UniversalAdditionalCameraData>();
            var orbitalCam = mainCamGo.AddComponent<PrototypeOrbitalCamera>();
            mainCamGo.transform.position = new Vector3(0f, 3.6f, -5.0f);
            mainCamGo.transform.LookAt(new Vector3(0f, 0.25f, 0f));

            var soCam = new SerializedObject(orbitalCam);
            soCam.FindProperty("target").objectReferenceValue = stageInstance.transform;
            soCam.FindProperty("distance").floatValue = 5.0f;
            soCam.FindProperty("height").floatValue = 3.6f;
            soCam.ApplyModifiedProperties();

            // 6. 下部 3D 列車ブロック盤面（ワールド座標 Y=-100 で迷路と完全分離）
            var rigRoot = new GameObject("BlockUIRig");
            rigRoot.transform.position = new Vector3(0f, -100f, 0f);

            var blockCamGo = new GameObject("BlockUICamera");
            blockCamGo.transform.SetParent(rigRoot.transform, false);
            blockCamGo.transform.localPosition = new Vector3(3.3f, 4.9f, -3.75f);
            blockCamGo.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            var blockCam = blockCamGo.AddComponent<Camera>();
            blockCam.clearFlags = CameraClearFlags.SolidColor;
            blockCam.backgroundColor = new Color(0.10f, 0.13f, 0.20f, 1f);
            blockCam.rect = new Rect(0f, 0f, 1f, 0.30f);
            blockCam.fieldOfView = 32f;
            blockCam.cullingMask = (1 << blockLayer);
            blockCam.depth = 1;
            blockCamGo.AddComponent<UniversalAdditionalCameraData>();

            var matMetal = LoadMat("Mat_Train_Metal");
            var matWood = LoadMat("Mat_Rail_Wood");
            var matSnapGhost = LoadMat("Mat_SnapGhost");

            // 線路レール（左右ボタンと重ならないよう余裕をもって配置）
            var railOriginGo = new GameObject("RailOrigin");
            railOriginGo.transform.SetParent(rigRoot.transform, false);
            railOriginGo.transform.localPosition = new Vector3(-2.8f, 0f, -0.58f);

            var railsVisual = new GameObject("RailwayTrack");
            railsVisual.transform.SetParent(railOriginGo.transform, false);
            CreatePart(PrimitiveType.Cube, "RailNorth", railsVisual.transform, new Vector3(14f, 0.03f, 0.44f), new Vector3(44f, 0.06f, 0.08f), matMetal);
            CreatePart(PrimitiveType.Cube, "RailSouth", railsVisual.transform, new Vector3(14f, 0.03f, -0.44f), new Vector3(44f, 0.06f, 0.08f), matMetal);
            for (int i = -6; i < 48; i++)
            {
                CreatePart(PrimitiveType.Cube, $"Sleeper_{i}", railsVisual.transform, new Vector3(i * 0.72f, 0.0f, 0f), new Vector3(0.22f, 0.05f, 1.18f), matWood);
            }

            // パレット棚（奥側 Z = +0.92、4車両が上下に余裕を持って収まる位置）
            var paletteShelf = new GameObject("PaletteShelf");
            paletteShelf.transform.SetParent(rigRoot.transform, false);
            paletteShelf.transform.localPosition = new Vector3(1.1f, 0f, 0.92f);
            CreatePart(PrimitiveType.Cube, "ShelfBase", paletteShelf.transform, new Vector3(0f, -0.05f, 0f), new Vector3(7.0f, 0.10f, 1.25f), matMetal);

            // Prefab 読み込み
            var moveCarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/TrainCar_Move.prefab");
            var rightCarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/TrainCar_TurnRight.prefab");
            var leftCarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/TrainCar_TurnLeft.prefab");
            var jumpCarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/TrainCar_Jump.prefab");
            var loopStartPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/TrainCar_LoopStart.prefab");
            var loopEndPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/TrainCar_LoopEnd.prefab");
            var ifWallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/TrainCar_IfWall.prefab");
            var untilWallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/TrainCar_UntilWall.prefab");
            var enginePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/TrainEngine.prefab");

            // タブ0：うごきパレット（4種）
            var motionPalette = new GameObject("MotionPalette");
            motionPalette.transform.SetParent(paletteShelf.transform, false);
            SpawnPaletteSource(moveCarPrefab, motionPalette.transform, new Vector3(-2.4f, 0f, 0f), "Palette_Move");
            SpawnPaletteSource(rightCarPrefab, motionPalette.transform, new Vector3(-0.8f, 0f, 0f), "Palette_TurnRight");
            SpawnPaletteSource(leftCarPrefab, motionPalette.transform, new Vector3(0.8f, 0f, 0f), "Palette_TurnLeft");
            SpawnPaletteSource(jumpCarPrefab, motionPalette.transform, new Vector3(2.4f, 0f, 0f), "Palette_Jump");

            // タブ1：せいぎょパレット（4種）
            var controlPalette = new GameObject("ControlPalette");
            controlPalette.transform.SetParent(paletteShelf.transform, false);
            SpawnPaletteSource(loopStartPrefab, controlPalette.transform, new Vector3(-2.4f, 0f, 0f), "Palette_LoopStart");
            SpawnPaletteSource(loopEndPrefab, controlPalette.transform, new Vector3(-0.8f, 0f, 0f), "Palette_LoopEnd");
            SpawnPaletteSource(ifWallPrefab, controlPalette.transform, new Vector3(0.8f, 0f, 0f), "Palette_IfWall");
            SpawnPaletteSource(untilWallPrefab, controlPalette.transform, new Vector3(2.4f, 0f, 0f), "Palette_UntilWall");
            controlPalette.SetActive(false);

            // 先頭機関車
            var engineInstance = (GameObject)PrefabUtility.InstantiatePrefab(enginePrefab, railOriginGo.transform);
            engineInstance.name = "TrainEngine";
            engineInstance.transform.localPosition = Vector3.zero;

            // スナップ予測ゴースト
            var ghostGo = CreatePart(PrimitiveType.Cube, "SnapGhost", railOriginGo.transform, new Vector3(1.65f, 0.40f, 0f), new Vector3(1.16f, 0.56f, 0.92f), matSnapGhost);
            ghostGo.SetActive(false);

            // 連結車両コンテナ
            var connectedContainer = new GameObject("ConnectedCars");
            connectedContainer.transform.SetParent(railOriginGo.transform, false);

            SetLayerRecursive(rigRoot, blockLayer);

            // 7. StageTransitionManager & TrainBlockBoard の配線
            var board = rigRoot.AddComponent<TrainBlockBoard>();
            var stageMgrGo = new GameObject("StageTransitionManager");
            var stageMgr = stageMgrGo.AddComponent<StageTransitionManager>();

            var soBoard = new SerializedObject(board);
            soBoard.FindProperty("blockCamera").objectReferenceValue = blockCam;
            soBoard.FindProperty("player").objectReferenceValue = robotCtrl;
            soBoard.FindProperty("stageManager").objectReferenceValue = stageMgr;
            soBoard.FindProperty("moveBlockPrefab").objectReferenceValue = moveCarPrefab;
            soBoard.FindProperty("turnRightBlockPrefab").objectReferenceValue = rightCarPrefab;
            soBoard.FindProperty("turnLeftBlockPrefab").objectReferenceValue = leftCarPrefab;
            soBoard.FindProperty("jumpBlockPrefab").objectReferenceValue = jumpCarPrefab;
            soBoard.FindProperty("loopStartBlockPrefab").objectReferenceValue = loopStartPrefab;
            soBoard.FindProperty("loopEndBlockPrefab").objectReferenceValue = loopEndPrefab;
            soBoard.FindProperty("ifWallBlockPrefab").objectReferenceValue = ifWallPrefab;
            soBoard.FindProperty("moveUntilWallBlockPrefab").objectReferenceValue = untilWallPrefab;
            soBoard.FindProperty("motionPaletteGroup").objectReferenceValue = motionPalette;
            soBoard.FindProperty("controlPaletteGroup").objectReferenceValue = controlPalette;
            soBoard.FindProperty("railOrigin").objectReferenceValue = railOriginGo.transform;
            soBoard.FindProperty("engineVisual").objectReferenceValue = engineInstance.transform;
            soBoard.FindProperty("snapGhost").objectReferenceValue = ghostGo;
            soBoard.FindProperty("connectedContainer").objectReferenceValue = connectedContainer.transform;
            soBoard.ApplyModifiedProperties();

            var soStage = new SerializedObject(stageMgr);
            var listProp = soStage.FindProperty("stagePrefabs");
            listProp.ClearArray();
            for (int i = 0; i < stagePrefabs.Count; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = stagePrefabs[i];
            }
            soStage.FindProperty("initialStageIndex").intValue = 0;
            soStage.FindProperty("currentStageObject").objectReferenceValue = stageInstance;
            soStage.FindProperty("player").objectReferenceValue = robotCtrl;
            soStage.FindProperty("orbitalCamera").objectReferenceValue = orbitalCam;
            soStage.FindProperty("blockBoard").objectReferenceValue = board;
            soStage.ApplyModifiedProperties();

            // 8. EventSystem + 軽量 HUD Canvas
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            BuildHudCanvas(stageMgr, board, orbitalCam);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void SpawnPaletteSource(GameObject prefab, Transform parent, Vector3 localPos, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.localPosition = localPos;
            var item = go.GetComponent<TrainBlockItem>();
            if (item != null)
            {
                var so = new SerializedObject(item);
                so.FindProperty("isPaletteSource").boolValue = true;
                so.ApplyModifiedProperties();
            }
        }

        private static void BuildHudCanvas(StageTransitionManager stageMgr, TrainBlockBoard board, PrototypeOrbitalCamera orbitalCam)
        {
            var jpFont = EnsureJapaneseFontAsset();

            var canvasGo = new GameObject("PrototypeHUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var hud = canvasGo.AddComponent<PrototypeHUD>();

            // 左上情報パネル（ステージ名・ヒント・ブロック数＆バッテリー数）
            var topLeft = CreatePanel(canvasGo.transform, "TopLeftInfo",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -20f), new Vector2(560f, 134f), new Color(0.08f, 0.11f, 0.18f, 0.84f));
            var stageTitleText = CreateUIText(topLeft.transform, "StageTitleText", "Stage 01: きほんの 3x3",
                new Vector2(16f, -10f), new Vector2(528f, 40f), 28f, TextAlignmentOptions.Left, Color.white, jpFont);
            var stageHintText = CreateUIText(topLeft.transform, "StageHintText", "[きほん] ブロックをつないで ゴールをめざそう！",
                new Vector2(16f, -54f), new Vector2(528f, 34f), 19f, TextAlignmentOptions.Left, new Color(1f, 0.90f, 0.45f), jpFont);
            var blockCountText = CreateUIText(topLeft.transform, "BlockCountText", "ブロック: 0 / もくひょう 5",
                new Vector2(16f, -92f), new Vector2(528f, 34f), 21f, TextAlignmentOptions.Left, new Color(0.55f, 0.90f, 1f), jpFont);

            // 上部中央 操作ガイド
            var guideBar = CreatePanel(canvasGo.transform, "GuideBar",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(80f, -20f), new Vector2(740f, 44f), new Color(0.08f, 0.11f, 0.18f, 0.72f));
            var inputStatusText = CreateUIText(guideBar.transform, "InputStatusText",
                "左ドラッグ:連結 | 車両クリック:回数×N | 右ドラッグ/ホイール:視点・ズーム",
                Vector2.zero, new Vector2(720f, 40f), 18f, TextAlignmentOptions.Center, new Color(0.90f, 0.94f, 1f), jpFont, centerStretch: true);

            // ギミックイベント通知バナー（上部中央・ガイドの下）
            var noticeBanner = CreatePanel(canvasGo.transform, "NoticeBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(80f, -74f), new Vector2(640f, 48f), new Color(0.12f, 0.34f, 0.56f, 0.92f));
            var noticeText = CreateUIText(noticeBanner.transform, "NoticeText", "",
                Vector2.zero, new Vector2(620f, 44f), 23f, TextAlignmentOptions.Center, new Color(1f, 0.96f, 0.65f), jpFont, centerStretch: true);
            noticeBanner.SetActive(false);

            // 右上 多ステージ切替コントロール（◀  1 / 10  ▶）
            var stageBtnBar = CreatePanel(canvasGo.transform, "StageButtons",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -20f), new Vector2(310f, 64f), new Color(0.08f, 0.11f, 0.18f, 0.84f));
            var btnPrev = CreateUIButton(stageBtnBar.transform, "Btn_PrevStage", "◀", new Vector2(-114f, 0f), new Vector2(64f, 46f), new Color(0.22f, 0.45f, 0.78f), jpFont, 26f);
            var stageIndexText = CreateUIText(stageBtnBar.transform, "StageIndexText", "1 / 10",
                Vector2.zero, new Vector2(140f, 46f), 26f, TextAlignmentOptions.Center, Color.white, jpFont, centerStretch: false);
            var idxRt = stageIndexText.GetComponent<RectTransform>();
            idxRt.anchorMin = new Vector2(0.5f, 0.5f);
            idxRt.anchorMax = new Vector2(0.5f, 0.5f);
            idxRt.pivot = new Vector2(0.5f, 0.5f);
            idxRt.anchoredPosition = Vector2.zero;
            var btnNextTop = CreateUIButton(stageBtnBar.transform, "Btn_NextStageTop", "▶", new Vector2(114f, 0f), new Vector2(64f, 46f), new Color(0.22f, 0.45f, 0.78f), jpFont, 26f);
            UnityEventTools.AddPersistentListener(btnPrev.onClick, hud.OnClickPrevStage);
            UnityEventTools.AddPersistentListener(btnNextTop.onClick, hud.OnClickNextStage);

            // 右上サブバー（視点切替：ななめ/まうえ、音：ON/OFF）
            var utilBar = CreatePanel(canvasGo.transform, "UtilityButtons",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -94f), new Vector2(310f, 52f), new Color(0.08f, 0.11f, 0.18f, 0.80f));
            var btnView = CreateUIButton(utilBar.transform, "Btn_ViewMode", "視点: ななめ", new Vector2(-64f, 0f), new Vector2(168f, 40f), new Color(0.24f, 0.36f, 0.56f), jpFont, 19f);
            var btnMute = CreateUIButton(utilBar.transform, "Btn_Mute", "音: ON", new Vector2(88f, 0f), new Vector2(114f, 40f), new Color(0.24f, 0.36f, 0.56f), jpFont, 19f);
            UnityEventTools.AddPersistentListener(btnView.onClick, hud.OnClickToggleViewMode);
            UnityEventTools.AddPersistentListener(btnMute.onClick, hud.OnClickToggleMute);

            // 下部パレット領域の左上：パレットタブ（「うごき」 / 「せいぎょ」）
            var tabBar = CreatePanel(canvasGo.transform, "PaletteTabBar",
                new Vector2(0f, 0.30f), new Vector2(0f, 0.30f), new Vector2(0f, 0f),
                new Vector2(20f, 4f), new Vector2(320f, 52f), new Color(0.06f, 0.09f, 0.15f, 0.88f));
            var btnTabMotion = CreateUIButton(tabBar.transform, "Btn_TabMotion", "うごき", new Vector2(-78f, 0f), new Vector2(146f, 42f), new Color(0.20f, 0.72f, 0.36f), jpFont, 22f);
            var btnTabControl = CreateUIButton(tabBar.transform, "Btn_TabControl", "せいぎょ", new Vector2(78f, 0f), new Vector2(146f, 42f), new Color(0.18f, 0.24f, 0.34f), jpFont, 22f);
            UnityEventTools.AddIntPersistentListener(btnTabMotion.onClick, hud.OnClickPaletteTab, 0);
            UnityEventTools.AddIntPersistentListener(btnTabControl.onClick, hud.OnClickPaletteTab, 1);

            // ホバー説明ツールチップ（パレットタブの右隣）
            var hoverTooltipPanel = CreatePanel(canvasGo.transform, "HoverTooltipPanel",
                new Vector2(0f, 0.30f), new Vector2(0f, 0.30f), new Vector2(0f, 0f),
                new Vector2(354f, 4f), new Vector2(1020f, 52f), new Color(0.07f, 0.12f, 0.22f, 0.92f));
            var hoverTooltipText = CreateUIText(hoverTooltipPanel.transform, "HoverTooltipText", "",
                Vector2.zero, new Vector2(990f, 46f), 20f, TextAlignmentOptions.Left, new Color(0.95f, 0.97f, 1f), jpFont, centerStretch: true);
            hoverTooltipText.margin = new Vector4(16f, 0f, 16f, 0f);
            hoverTooltipPanel.SetActive(false);

            // ドラッグ中のみ出現する赤いゴミ箱ゾーン
            var trashZonePanel = CreatePanel(canvasGo.transform, "TrashZonePanel",
                new Vector2(1f, 0.30f), new Vector2(1f, 0.30f), new Vector2(1f, 0f),
                new Vector2(-20f, 4f), new Vector2(500f, 56f), new Color(0.55f, 0.16f, 0.18f, 0.90f));
            var trashZoneText = CreateUIText(trashZonePanel.transform, "TrashZoneText", "ゴミばこ（せんろの そとで はなすと けす）",
                Vector2.zero, new Vector2(480f, 50f), 21f, TextAlignmentOptions.Center, Color.white, jpFont, centerStretch: true);
            trashZonePanel.SetActive(false);

            // レール左右スクロールボタン
            var scrollLeftHolder = CreatePanel(canvasGo.transform, "ScrollLeftHolder",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(14f, 22f), new Vector2(56f, 110f), new Color(0f, 0f, 0f, 0f));
            var btnScrollL = CreateUIButton(scrollLeftHolder.transform, "Btn_ScrollLeft", "◀", Vector2.zero, new Vector2(52f, 100f), new Color(0.16f, 0.22f, 0.34f, 0.85f), jpFont, 28f);
            UnityEventTools.AddIntPersistentListener(btnScrollL.onClick, hud.OnClickScrollRail, -1);

            var scrollRightHolder = CreatePanel(canvasGo.transform, "ScrollRightHolder",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-276f, 22f), new Vector2(56f, 110f), new Color(0f, 0f, 0f, 0f));
            var btnScrollR = CreateUIButton(scrollRightHolder.transform, "Btn_ScrollRight", "▶", Vector2.zero, new Vector2(52f, 100f), new Color(0.16f, 0.22f, 0.34f, 0.85f), jpFont, 28f);
            UnityEventTools.AddIntPersistentListener(btnScrollR.onClick, hud.OnClickScrollRail, 1);

            // 下部右端 操作ボタン（出発 / 1コマ・2x / リセット・全消し）
            var actionPanel = CreatePanel(canvasGo.transform, "ActionButtons",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-20f, 16f), new Vector2(246f, 290f), new Color(0.07f, 0.10f, 0.16f, 0.90f));
            var btnExec = CreateUIButton(actionPanel.transform, "Btn_Execute", "出発！", new Vector2(0f, 92f), new Vector2(218f, 76f), new Color(0.18f, 0.72f, 0.34f), jpFont, 30f);
            var btnStep = CreateUIButton(actionPanel.transform, "Btn_Step", "1コマ", new Vector2(-56f, 8f), new Vector2(106f, 62f), new Color(0.86f, 0.56f, 0.14f), jpFont, 22f);
            var btnSpeed = CreateUIButton(actionPanel.transform, "Btn_Speed", "1x", new Vector2(56f, 8f), new Vector2(106f, 62f), new Color(0.24f, 0.32f, 0.46f), jpFont, 24f);
            var btnReset = CreateUIButton(actionPanel.transform, "Btn_Reset", "リセット", new Vector2(-56f, -76f), new Vector2(106f, 62f), new Color(0.22f, 0.50f, 0.82f), jpFont, 20f);
            var btnClear = CreateUIButton(actionPanel.transform, "Btn_Clear", "全消し", new Vector2(56f, -76f), new Vector2(106f, 62f), new Color(0.76f, 0.25f, 0.25f), jpFont, 20f);

            UnityEventTools.AddPersistentListener(btnExec.onClick, hud.OnClickExecute);
            UnityEventTools.AddPersistentListener(btnStep.onClick, hud.OnClickStep);
            UnityEventTools.AddPersistentListener(btnSpeed.onClick, hud.OnClickToggleSpeed);
            UnityEventTools.AddPersistentListener(btnReset.onClick, hud.OnClickResetPlayer);
            UnityEventTools.AddPersistentListener(btnClear.onClick, hud.OnClickClearTrain);

            // クリアバナー（中央上部）
            var clearPanel = CreatePanel(canvasGo.transform, "ClearPanel",
                new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(620f, 320f), new Color(0.06f, 0.10f, 0.18f, 0.94f));
            var clearTitleText = CreateUIText(clearPanel.transform, "ClearTitle", "Stage 01 クリア！",
                new Vector2(0f, -26f), new Vector2(580f, 56f), 42f, TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.25f), jpFont, topCenter: true);
            var clearStarsText = CreateUIText(clearPanel.transform, "ClearStars", "★★★",
                new Vector2(0f, -88f), new Vector2(580f, 68f), 54f, TextAlignmentOptions.Center, new Color(1f, 0.80f, 0.12f), jpFont, topCenter: true);
            var clearDetailText = CreateUIText(clearPanel.transform, "ClearDetail", "つないだブロック: 6 こ",
                new Vector2(0f, -162f), new Vector2(580f, 40f), 24f, TextAlignmentOptions.Center, Color.white, jpFont, topCenter: true);

            var btnRetry = CreateUIButton(clearPanel.transform, "Btn_Retry", "もういちど", new Vector2(-130f, -108f), new Vector2(210f, 60f), new Color(0.25f, 0.52f, 0.82f), jpFont, 24f);
            var btnNext = CreateUIButton(clearPanel.transform, "Btn_NextStage", "つぎのステージへ", new Vector2(130f, -108f), new Vector2(230f, 60f), new Color(0.18f, 0.74f, 0.36f), jpFont, 24f);
            UnityEventTools.AddPersistentListener(btnRetry.onClick, hud.OnClickResetPlayer);
            UnityEventTools.AddPersistentListener(btnNext.onClick, hud.OnClickNextStage);
            clearPanel.SetActive(false);

            // Wiiリモコン仮想カーソル
            var cursorGo = new GameObject("WiimoteCursor");
            cursorGo.transform.SetParent(canvasGo.transform, false);
            var cursorRt = cursorGo.AddComponent<RectTransform>();
            cursorRt.sizeDelta = new Vector2(36f, 36f);
            var cursorImg = cursorGo.AddComponent<Image>();
            cursorImg.color = new Color(0.2f, 0.92f, 1f, 0.88f);
            cursorImg.raycastTarget = false;
            cursorGo.SetActive(false);

            // HUD 参照配線
            var soHud = new SerializedObject(hud);
            soHud.FindProperty("stageManager").objectReferenceValue = stageMgr;
            soHud.FindProperty("blockBoard").objectReferenceValue = board;
            soHud.FindProperty("orbitalCamera").objectReferenceValue = orbitalCam;
            soHud.FindProperty("stageTitleText").objectReferenceValue = stageTitleText;
            soHud.FindProperty("stageHintText").objectReferenceValue = stageHintText;
            soHud.FindProperty("blockCountText").objectReferenceValue = blockCountText;
            soHud.FindProperty("stageIndexText").objectReferenceValue = stageIndexText;
            soHud.FindProperty("inputStatusText").objectReferenceValue = inputStatusText;
            soHud.FindProperty("noticeText").objectReferenceValue = noticeText;
            soHud.FindProperty("noticeBanner").objectReferenceValue = noticeBanner;
            soHud.FindProperty("wiimoteCursorRect").objectReferenceValue = cursorRt;
            soHud.FindProperty("hoverTooltipPanel").objectReferenceValue = hoverTooltipPanel;
            soHud.FindProperty("hoverTooltipText").objectReferenceValue = hoverTooltipText;
            soHud.FindProperty("trashZonePanel").objectReferenceValue = trashZonePanel;
            soHud.FindProperty("trashZoneImage").objectReferenceValue = trashZonePanel.GetComponent<Image>();
            soHud.FindProperty("trashZoneText").objectReferenceValue = trashZoneText;
            soHud.FindProperty("executeButtonText").objectReferenceValue = btnExec.GetComponentInChildren<TMP_Text>();
            soHud.FindProperty("speedButtonText").objectReferenceValue = btnSpeed.GetComponentInChildren<TMP_Text>();
            soHud.FindProperty("speedButtonImage").objectReferenceValue = btnSpeed.GetComponent<Image>();
            soHud.FindProperty("viewModeButtonText").objectReferenceValue = btnView.GetComponentInChildren<TMP_Text>();
            soHud.FindProperty("muteButtonText").objectReferenceValue = btnMute.GetComponentInChildren<TMP_Text>();
            soHud.FindProperty("motionTabImage").objectReferenceValue = btnTabMotion.GetComponent<Image>();
            soHud.FindProperty("controlTabImage").objectReferenceValue = btnTabControl.GetComponent<Image>();
            soHud.FindProperty("clearPanel").objectReferenceValue = clearPanel;
            soHud.FindProperty("clearTitleText").objectReferenceValue = clearTitleText;
            soHud.FindProperty("clearStarsText").objectReferenceValue = clearStarsText;
            soHud.FindProperty("clearDetailText").objectReferenceValue = clearDetailText;
            soHud.ApplyModifiedProperties();
        }

        private static GameObject CreatePanel(
            Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            return go;
        }

        private static TMP_Text CreateUIText(
            Transform parent, string name, string text,
            Vector2 pos, Vector2 size, float fontSize,
            TextAlignmentOptions align, Color color, TMP_FontAsset font,
            bool centerStretch = false, bool topCenter = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            if (centerStretch)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            else if (topCenter)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
            }
            else
            {
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
            }

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static Button CreateUIButton(
            Transform parent, string name, string label,
            Vector2 anchoredPos, Vector2 size, Color bgColor,
            TMP_FontAsset font, float fontSize = 24f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var trt = textGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;
            tmp.raycastTarget = false;
            if (font != null) tmp.font = font;

            return btn;
        }

        private static GameObject CreatePart(
            PrimitiveType type, string name, Transform parent,
            Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Material LoadMat(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat");
        }

        private static void ConfigureTransparentMaterial(Material mat, Color color)
        {
            if (mat == null) return;
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
        }

        private static int GetBlockUILayer()
        {
            int l = LayerMask.NameToLayer("BlockUI");
            return l != -1 ? l : 6;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursive(child.gameObject, layer);
            }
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
