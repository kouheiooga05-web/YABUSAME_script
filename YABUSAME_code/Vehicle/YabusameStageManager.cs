using UnityEngine;
using System.Collections.Generic;

public class YabusameStageManager : MonoBehaviour
{
    [Header("ループ制御設定")]
    [SerializeField] private SplineFollower splineFollower; // 💡 自作のSplineFollowerをアタッチ

    [Header("管理対象の的リスト")]
    [SerializeField] private List<TargetHitable> targetsInStage = new List<TargetHitable>();

    private bool isWaitingForRestart = false;
    private int currentLoopCount = 1; 

    void Start()
    {
        if (targetsInStage.Count == 0)
        {
            targetsInStage.AddRange(FindObjectsByType<TargetHitable>(FindObjectsSortMode.None));
            Debug.Log($"<color=cyan>【StageManager】</color> シーン内から {targetsInStage.Count} 個の的を自動登録しました。");
        }

        if (splineFollower == null)
        {
            Debug.LogError("SplineFollower がアタッチされていません！インスペクターから登録してください。");
        }
    }

    void Update()
    {
        if (splineFollower == null || isWaitingForRestart) return;

        // 💡 自作スクリプトのプロパティを参照し、終点（1.0）に達したか監視
        if (splineFollower.Progress >= 0.99f)
        {
            HandleStageLoop();
        }
    }

    /// <summary>
    /// 🔄 終点に達した時のワープ＆リセット処理
    /// </summary>
    private void HandleStageLoop()
    {
        isWaitingForRestart = true;
        currentLoopCount++;
        Debug.Log($"<color=yellow>【周回完了】</color> 終点に達しました。次の周回（ {currentLoopCount} 周目）を開始します！");

        // 1. 🎯 シーン内のすべての的を一斉に復活させる
        foreach (TargetHitable target in targetsInStage)
        {
            if (target != null) target.ResetTarget();
        }

        // 2. 🏎️ プレイヤーの移動位置をスプラインの始点にリセット
        splineFollower.RestartFollow(); 
        
        isWaitingForRestart = false;
    }
}