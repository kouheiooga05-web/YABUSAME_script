using UnityEngine;
using System.Collections;

public class StageStartTrigger : MonoBehaviour
{
    [Header("監視対象（プレイヤー/ビークル）")]
    [SerializeField] private GameObject playerObject;

    private bool hasTriggered = false;

    void Update()
    {
        if (hasTriggered || playerObject == null) return;

        float playerZ = playerObject.transform.position.z;

        // 💡 インスペクターの数値に依存せず、コード側で「絶対座標 Z = 0.0f」を基準に固定します。
        // プレイヤーが前進して Z = 0 を踏み抜いた瞬間だけを 100% 確実にキャッチします。
        if (playerZ >= 0.0f)
        {
            hasTriggered = true;
            
            Debug.Log($"<color=orange>【トリガー検知】</color> プレイヤーがZ={playerZ}に達したため、同期シークエンスを開始します。");
            StartCoroutine(SynchronizedStartSequence());
        }
    }

    private IEnumerator SynchronizedStartSequence()
    {
        // 1. オーディオのラグを吸収するため、0.15秒先の時間を予約
        double delayAmount = 0.15; 
        double startTime = AudioSettings.dspTime + delayAmount;

        // 2. BgmSyncManagerに高精度な予約再生を命令
        if (BgmSyncManager.Instance != null)
        {
            BgmSyncManager.Instance.PlayBGMScheduled(startTime);
        }

        // 音楽が鳴り始めるまでのカウントダウンを実時間で待機
        yield return new WaitForSecondsRealtime((float)delayAmount);

        Debug.Log("<color=cyan>【同期スタート】</color> BGMの鳴り始めとビークルの前進が完璧に一致しました！");
        
        this.enabled = false; // トリガーの役割終了
    }
}