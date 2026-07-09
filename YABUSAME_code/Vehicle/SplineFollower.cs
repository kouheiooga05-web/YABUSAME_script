using UnityEngine;
using UnityEngine.Splines;

public class SplineFollower : MonoBehaviour
{
    [Header("接続するレール")]
    [SerializeField] private SplineContainer splineContainer;

    [Header("走行速度 (m/s)")]
    [SerializeField] private float speed = 10f;

    // レール上の進捗度（0.0 = スタート、1.0 = ゴール）
    private double progress = 0.0; 
    private float splineLength;

    // 💡 外部（StageManager）から現在の進捗率を安全に読み取るためのプロパティ
    public float Progress => (float)progress;

    void Start()
    {
        if (splineContainer == null)
        {
            Debug.LogError("SplineContainerがセットされていません！");
            return;
        }

        // 全体の長さを取得（速度計算用）
        splineLength = splineContainer.CalculateLength();
    }

    void Update()
    {
        if (splineContainer == null) return;

        // 時間経過と速度から、進むべき「距離の割合」を計算して進捗を更新
        float distanceMoving = speed * Time.deltaTime;
        progress += distanceMoving / splineLength;

        // 💡 自動ループはStageManager側で完結させるため、ここの if (progress > 1.0) は削除しました。
        // 代わりに、進捗が1.0で確実に止まるようにクランプしておきます。
        if (progress > 1.0) progress = 1.0;

        // 進捗度（0〜1）に応じたレール上の「位置」と「向き」を取得
        var position = splineContainer.EvaluatePosition((float)progress);
        var tangent = splineContainer.EvaluateTangent((float)progress);

        // ビークルに位置を適用
        transform.position = (Vector3)position;

        // ビークルが進む方向（tangent）を向くように回転を適用
        if (tangent.Equals(Vector3.zero) == false)
        {
            transform.rotation = Quaternion.LookRotation((Vector3)tangent);
        }
    }

    /// <summary>
    /// 🔄 外部（StageManager）から呼び出されて、走行を最初からリスタートさせる関数
    /// </summary>
    public bool RestartFollow()
    {
        progress = 0.0;
        return true;
    }
}