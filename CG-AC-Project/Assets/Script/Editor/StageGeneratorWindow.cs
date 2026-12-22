using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class StageGeneratorWindow : EditorWindow
{
    private const string PartsFolder = "Assets/Prefab/StageParts";
    private const string StagesFolder = "Assets/Prefab/Stages";
    private const string MaterialsFolder = "Assets/Materials";

    private string stageName = "Stage_Custom";
    private int parBlockCount = 8;
    private float startYaw = 0f;
    private float cameraDistance = 10.5f;
    private float cameraHeight = 7.5f;
    private string mapText =
        "....G\n" +
        ".###.\n" +
        "...#.\n" +
        ".#.#.\n" +
        "S#...";

    private Vector2 scrollPos;

    [MenuItem("Tools/CG-AC/ステージ生成ツール")]
    public static void ShowWindow()
    {
        var window = GetWindow<StageGeneratorWindow>("ステージ生成ツール");
        window.minSize = new Vector2(420, 520);
    }

    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        EditorGUILayout.LabelField("3D迷路 ステージ Prefab ジェネレーター", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "記号ルール（上が奥 +Z / 下が手前 -Z）:\n" +
            "  . = 床   # = 壁 (Wall)   B = 低い障害物 (LowBarrier)\n" +
            "  S = スタート   G = ゴール   _ = 穴 (床なし)",
            MessageType.Info);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("プリセット読み込み", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("3x3 テンプレート"))
        {
            stageName = "Stage_New_3x3";
            parBlockCount = 6;
            startYaw = 0f;
            cameraDistance = 7.0f;
            cameraHeight = 5.0f;
            mapText =
                "..G\n" +
                "##.\n" +
                "S..";
        }
        if (GUILayout.Button("5x5 テンプレート"))
        {
            stageName = "Stage_New_5x5";
            parBlockCount = 12;
            startYaw = 0f;
            cameraDistance = 10.5f;
            cameraHeight = 7.5f;
            mapText =
                "....G\n" +
                ".###.\n" +
                "...#.\n" +
                ".B.#.\n" +
                "S....";
        }
        if (GUILayout.Button("7x7 テンプレート"))
        {
            stageName = "Stage_New_7x7";
            parBlockCount = 18;
            startYaw = 0f;
            cameraDistance = 14.0f;
            cameraHeight = 10.0f;
            mapText =
                "......G\n" +
                ".#####.\n" +
                ".#___#.\n" +
                ".#.B.#.\n" +
                ".#.#...\n" +
                "...###.\n" +
                "S......";
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(8);
        stageName = EditorGUILayout.TextField("ステージ名", stageName);
        parBlockCount = EditorGUILayout.IntField("目標ブロック数 (Par)", parBlockCount);
        startYaw = EditorGUILayout.FloatField("スタート向き (Y角度)", startYaw);
        cameraDistance = EditorGUILayout.FloatField("推奨カメラ距離", cameraDistance);
        cameraHeight = EditorGUILayout.FloatField("推奨カメラ高さ", cameraHeight);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("マップレイアウト (テキスト入力)", EditorStyles.boldLabel);
        GUIStyle monoStyle = new GUIStyle(EditorStyles.textArea)
        {
            fontSize = 14
        };
        mapText = EditorGUILayout.TextArea(mapText, monoStyle, GUILayout.MinHeight(150));

        EditorGUILayout.Space(10);
        if (GUILayout.Button("ステージ Prefab を生成・保存", GUILayout.Height(36)))
        {
            string savePath = $"{StagesFolder}/{stageName}.prefab";
            var prefab = BuildAndSaveStagePrefab(stageName, savePath, mapText, startYaw, cameraDistance, cameraHeight, parBlockCount);
            if (prefab != null)
            {
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
                EditorUtility.DisplayDialog("生成完了", $"ステージを保存しました:\n{savePath}", "OK");
            }
        }

        EditorGUILayout.EndScrollView();
    }

    public static void EnsureStagePartsPrefabs()
    {
        EnsureFolder("Assets/Prefab");
        EnsureFolder(PartsFolder);
        EnsureFolder(StagesFolder);

        var matFloorLight = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/Mat_Floor_Light.mat");
        var matFloorDark = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/Mat_Floor_Dark.mat");
        var matWall = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/Mat_Wall.mat");
        var matObstacleLow = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/Mat_Obstacle_Low.mat");
        var matStart = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/Mat_Start.mat");
        var matGoal = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/Mat_Goal.mat");

        // 1. Tile_Floor_Light
        CreateCubePartPrefab($"{PartsFolder}/Tile_Floor_Light.prefab", "Tile_Floor_Light",
            new Vector3(0.9f, 0.2f, 0.9f), "Floor", matFloorLight, null);

        // 2. Tile_Floor_Dark
        CreateCubePartPrefab($"{PartsFolder}/Tile_Floor_Dark.prefab", "Tile_Floor_Dark",
            new Vector3(0.9f, 0.2f, 0.9f), "Floor", matFloorDark, null);

        // 3. Tile_Start
        CreateCubePartPrefab($"{PartsFolder}/Tile_Start.prefab", "Tile_Start",
            new Vector3(0.9f, 0.2f, 0.9f), "Floor", matStart, null);

        // 4. Tile_Goal (ルートは均一スケール1,1,1にし、子に床と歪みのない目印クリスタルを配置)
        {
            string path = $"{PartsFolder}/Tile_Goal.prefab";
            var root = new GameObject("Tile_Goal");
            root.tag = "Goal";

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "GoalFloor";
            floor.tag = "Goal";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = Vector3.zero;
            floor.transform.localScale = new Vector3(0.9f, 0.2f, 0.9f);
            if (matGoal != null) floor.GetComponent<Renderer>().sharedMaterial = matGoal;

            // 上に少し浮く目印クリスタル（コライダーなし・親が均一スケールなので歪まない）
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "GoalMarker";
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            marker.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            marker.transform.localScale = new Vector3(0.28f, 0.28f, 0.28f);
            if (matGoal != null) marker.GetComponent<Renderer>().sharedMaterial = matGoal;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // 5. Obstacle_Wall (高い壁: 通行不可)
        CreateCubePartPrefab($"{PartsFolder}/Obstacle_Wall.prefab", "Obstacle_Wall",
            new Vector3(0.9f, 1.0f, 0.9f), "Wall", matWall, go =>
            {
                var obs = go.AddComponent<ObstacleBase>();
                obs.Configure(ObstacleType.Wall, blocks: true, jumpable: false, resets: false);
            });

        // 6. Obstacle_LowBarrier (低い障害物: 通行不可・将来ジャンプ拡張用)
        CreateCubePartPrefab($"{PartsFolder}/Obstacle_LowBarrier.prefab", "Obstacle_LowBarrier",
            new Vector3(0.85f, 0.45f, 0.85f), "Wall", matObstacleLow, go =>
            {
                var obs = go.AddComponent<ObstacleBase>();
                obs.Configure(ObstacleType.LowBarrier, blocks: true, jumpable: true, resets: false);
            });

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    public static GameObject BuildAndSaveStagePrefab(
        string displayName,
        string savePath,
        string layoutText,
        float startYaw,
        float camDistance,
        float camHeight,
        int parBlocks)
    {
        EnsureStagePartsPrefabs();

        var floorLightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PartsFolder}/Tile_Floor_Light.prefab");
        var floorDarkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PartsFolder}/Tile_Floor_Dark.prefab");
        var startTilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PartsFolder}/Tile_Start.prefab");
        var goalTilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PartsFolder}/Tile_Goal.prefab");
        var wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PartsFolder}/Obstacle_Wall.prefab");
        var lowBarrierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PartsFolder}/Obstacle_LowBarrier.prefab");

        string[] rawLines = layoutText.Replace("\r\n", "\n").Split('\n');
        var rows = new List<string>();
        foreach (string line in rawLines)
        {
            if (!string.IsNullOrEmpty(line))
            {
                rows.Add(line);
            }
        }

        if (rows.Count == 0)
        {
            Debug.LogError("[StageGenerator] レイアウトが空です。");
            return null;
        }

        int depth = rows.Count;
        int width = 0;
        foreach (string r in rows)
        {
            if (r.Length > width) width = r.Length;
        }
        int gridSize = Mathf.Max(width, depth);

        float offsetX = (width - 1) * 0.5f;
        float offsetZ = (depth - 1) * 0.5f;

        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(savePath));
        var stageInfo = root.AddComponent<StageInfo>();

        GameObject floorsContainer = new GameObject("Floors");
        floorsContainer.transform.SetParent(root.transform, false);

        GameObject obstaclesContainer = new GameObject("Obstacles");
        obstaclesContainer.transform.SetParent(root.transform, false);

        Transform startPoint = null;
        Transform goalPoint = null;

        for (int row = 0; row < depth; row++)
        {
            string line = rows[row];
            // 上の行ほど +Z（奥）、下の行ほど -Z（手前）
            float z = (depth - 1 - row) - offsetZ;

            for (int col = 0; col < line.Length; col++)
            {
                char ch = line[col];
                if (ch == '_' || ch == ' ')
                {
                    // 床なし（穴・空間）
                    continue;
                }

                float x = col - offsetX;
                bool isLight = ((row + col) % 2) == 0;

                // 床の配置
                GameObject tilePrefab = ch switch
                {
                    'S' => startTilePrefab,
                    'G' => goalTilePrefab,
                    _ => isLight ? floorLightPrefab : floorDarkPrefab
                };

                GameObject floorObj = (GameObject)PrefabUtility.InstantiatePrefab(tilePrefab, floorsContainer.transform);
                floorObj.name = $"Floor_{col}_{row}";
                floorObj.transform.localPosition = new Vector3(x, 0f, z);

                // 特殊ポイント・障害物の配置
                if (ch == 'S')
                {
                    var sp = new GameObject("StartPoint");
                    sp.transform.SetParent(root.transform, false);
                    sp.transform.localPosition = new Vector3(x, 0.1f, z);
                    sp.transform.localRotation = Quaternion.Euler(0f, startYaw, 0f);
                    startPoint = sp.transform;
                }
                else if (ch == 'G')
                {
                    var gp = new GameObject("GoalPoint");
                    gp.transform.SetParent(root.transform, false);
                    gp.transform.localPosition = new Vector3(x, 0.1f, z);
                    goalPoint = gp.transform;
                }
                else if (ch == '#')
                {
                    GameObject wallObj = (GameObject)PrefabUtility.InstantiatePrefab(wallPrefab, obstaclesContainer.transform);
                    wallObj.name = $"Wall_{col}_{row}";
                    wallObj.transform.localPosition = new Vector3(x, 0.5f, z);
                }
                else if (ch == 'B')
                {
                    GameObject barrierObj = (GameObject)PrefabUtility.InstantiatePrefab(lowBarrierPrefab, obstaclesContainer.transform);
                    barrierObj.name = $"LowBarrier_{col}_{row}";
                    barrierObj.transform.localPosition = new Vector3(x, 0.325f, z);
                }
            }
        }

        stageInfo.Configure(displayName, gridSize, startPoint, goalPoint, camDistance, camHeight, parBlocks);

        EnsureFolder(Path.GetDirectoryName(savePath).Replace("\\", "/"));
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return savedPrefab;
    }

    private static void CreateCubePartPrefab(
        string path,
        string objName,
        Vector3 scale,
        string tag,
        Material mat,
        System.Action<GameObject> onCustomize)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = objName;
        go.tag = tag;
        go.transform.localScale = scale;

        if (mat != null)
        {
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        onCustomize?.Invoke(go);

        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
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
