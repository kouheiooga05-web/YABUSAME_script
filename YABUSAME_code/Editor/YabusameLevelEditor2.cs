using UnityEngine;
using UnityEditor;

public class YabusameLevelEditor : EditorWindow
{
    [Header("BGM・テンポ設定")]
    private float bpm = 120f;
    private int totalBeats = 16;       // 配置したい総拍数（例: 4小節分なら16拍）
    private int beatInterval = 1;      // 何拍ごとに的を置くか

    [Header("ビークル設定")]
    private float vehicleSpeed = 20f;  // ビークルの移動速度 (m/s)

    [Header("配置オブジェクト")]
    private GameObject targetPrefab;   
    private Transform startPoint;      

    [Header("左右オフセット設定")]
    private float lateralOffset = 5f;  // 左右にずらす距離 (5m)

    [MenuItem("Tools/流鏑馬ステージエディター")]
    public static void ShowWindow()
    {
        GetWindow<YabusameLevelEditor>("流鏑馬エディター");
    }

    void OnGUI()
    {
        GUILayout.Label("🎵 BGM連動的配置ツール (0.0秒完全同期版)", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        bpm = EditorGUILayout.FloatField("BGMのBPM", bpm);
        vehicleSpeed = EditorGUILayout.FloatField("ビークルの速度 (m/s)", vehicleSpeed);
        
        EditorGUILayout.Space();
        GUILayout.Label("🛠️ 配置ルール設定", EditorStyles.boldLabel);
        totalBeats = EditorGUILayout.IntField("総拍数 (配置する長さ)", totalBeats);
        beatInterval = EditorGUILayout.IntField("配置間隔 (何拍ごとにか)", beatInterval);
        lateralOffset = EditorGUILayout.FloatField("左右のズレ幅 (X軸オフセット)", lateralOffset);

        EditorGUILayout.Space();
        GUILayout.Label("📦 生成オブジェクト設定", EditorStyles.boldLabel);
        targetPrefab = (GameObject)EditorGUILayout.ObjectField("的のPrefab", targetPrefab, typeof(GameObject), false);
        startPoint = (Transform)EditorGUILayout.ObjectField("配置開始地点(Transform)", startPoint, typeof(Transform), true);

        EditorGUILayout.Space();
        
        float secPerBeat = 60f / bpm;
        float distancePerBeat = vehicleSpeed * secPerBeat;
        float actualSpawnDistance = distancePerBeat * beatInterval;

        EditorGUILayout.HelpBox(
            $"【仕様確認】\n" +
            $"・開始点 (0.0秒地点) には的を配置しません（スキップ）。\n" +
            $"・的は進行方向に対して ＋{lateralOffset}m と －{lateralOffset}m を交互に繰り返します。\n" +
            $"・配置間隔: 【 {actualSpawnDistance:F2} メートル 】 ごと", 
            MessageType.Info
        );

        EditorGUILayout.Space();

        EditorGUI.BeginDisabledGroup(targetPrefab == null || startPoint == null);
        if (GUILayout.Button("🎸 ビートに合わせて的を自動配置する", GUILayout.Height(40)))
        {
            GenerateTargets(actualSpawnDistance, secPerBeat);
        }
        EditorGUI.EndDisabledGroup();
    }

    private void GenerateTargets(float spawnDistance, float secPerBeat)
    {
        Undo.RegisterCompleteObjectUndo(startPoint, "Auto Generate Targets");

        Vector3 currentPos = startPoint.position;
        Quaternion startRot = startPoint.rotation;
        
        // 進行方向（前）と、それに対する真横（右）のベクトルを取得
        Vector3 forwardDirection = startPoint.forward; 
        Vector3 rightDirection = startPoint.right; 

        int spawnCount = 0;
        bool isRightSide = true; // ＋（右）からスタートするためのフラグ

        for (int i = 0; i < totalBeats; i++)
        {
            // 配置タイミングのチェック
            if (i % beatInterval == 0)
            {
                // ★【追加要望】開始点（i == 0 つまり 0.0秒地点）はオブジェクトを置かずにスキップ
                if (i == 0)
                {
                    Debug.Log("<color=yellow>【スキップ】</color> 開始地点（0.0秒）の的生成をスキップしました。");
                    continue; 
                }

                // 1. 進行方向（前）への純粋な前進距離を計算
                Vector3 baseForwardPos = currentPos + (forwardDirection * (spawnDistance * (i / beatInterval)));

                // 2. 【追加要望】右（+5）か左（-5）かのオフセット方向を決定
                float currentOffsetSign = isRightSide ? 1f : -1f;
                Vector3 offsetVector = rightDirection * (lateralOffset * currentOffsetSign);

                // 3. 前進位置に左右のズレを合算
                Vector3 finalSpawnPos = baseForwardPos + offsetVector;

                // プレハブを生成
                GameObject instantiatedTarget = (GameObject)PrefabUtility.InstantiatePrefab(targetPrefab);
                instantiatedTarget.transform.position = finalSpawnPos;
                instantiatedTarget.transform.rotation = startRot;

                // 右か左かが名前でひと目で分かるように命名
                string sideName = isRightSide ? "Right(+)" : "Left(-)";
                instantiatedTarget.name = $"Target_Beat_{i + 1}_{sideName} (Time:{(i * secPerBeat):F2}s)";
                instantiatedTarget.transform.SetParent(startPoint);

                Undo.RegisterCreatedObjectUndo(instantiatedTarget, "Create Target");
                spawnCount++;

                // 次に生成する的のために、左右フラグを反転させる（＋5m ⇄ －5m の交互ループ）
                isRightSide = !isRightSide;
            }
        }

        Debug.Log($"<color=green>【配置完了】</color> 0.0秒を避けて、左右交互に {spawnCount} 個の的を等間隔配置しました！");
    }
}