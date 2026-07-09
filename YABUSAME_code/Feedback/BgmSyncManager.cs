using UnityEngine;

public class BgmSyncManager : MonoBehaviour
{
    public static BgmSyncManager Instance { get; private set; }

    [Header("BGM設定")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private float bpm = 120f;          
    [SerializeField] private int beatsPerMeasure = 4;   

    [Header("音ハメ猶予キャッチ（秒）")]
    [SerializeField] private float beatThreshold = 0.15f; 

    [Header("🔊 バレットタイム・オーディオエフェクト設定")]
    [SerializeField] private AudioLowPassFilter lowPassFilter;
    [SerializeField] private float normalCutoff = 22000f; // 通常時のクリアな音（高周波まで通す）
    [SerializeField] private float bulletTimeCutoff = 800f; // スローモーション時のこもった音（重低音メイン）
    [SerializeField] private float filterLerpSpeed = 10f;  // フィルターが切り替わる滑らかさ

    // リズム計算用の内部変数
    private float secPerBeat;          
    private double bgmStartTime;       
    private bool isBgmStarted = false; 

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else { Destroy(gameObject); return; }

        secPerBeat = 60f / bpm;

        // もしインスペクターで未設定なら、自身からコンポーネントの取得を試みる
        if (lowPassFilter == null) lowPassFilter = GetComponent<AudioLowPassFilter>();
    }

    void Update()
    {
        if (!isBgmStarted || bgmSource == null || !bgmSource.isPlaying) return;

        // ==========================================
        // 🔄 タイムスケール（スロー）に合わせたピッチ＆フィルター制御
        // ==========================================
        
        // 1. ピッチは以前の設定（Time.timeScaleそのまま）に追従させる
        // これにより、バレットタイム中はBGMのテンポも引き伸ばされて遅くなります
        bgmSource.pitch = Time.timeScale;

        // 2. ローパスフィルターの制御
        if (lowPassFilter != null)
        {
            // 時間が巻き戻る・進むスピード（timeScale）が 1.0 未満ならバレットタイム中とみなす
            float targetCutoff = (Time.timeScale < 0.9f) ? bulletTimeCutoff : normalCutoff;

            // ターゲットの周波数に向けて、耳に心地よく滑らかに数値を変化させる（Lerp）
            // 💡 Time.deltaTime を使うとスロー中に変化が遅くなってしまうため、実時間（Time.unscaledDeltaTime）を使用
            lowPassFilter.cutoffFrequency = Mathf.Lerp(
                lowPassFilter.cutoffFrequency, 
                targetCutoff, 
                Time.unscaledDeltaTime * filterLerpSpeed
            );
        }
    }

    /// <summary>
    /// 🎵 指定された dspTime から BGM を同期開始
    /// </summary>
    public void PlayBGMScheduled(double scheduledDspTime)
    {
        if (isBgmStarted || bgmSource == null) return;

        isBgmStarted = true;
        bgmSource.loop = true;
        bgmSource.time = 0f; 

        // フィルターを初期状態（通常時のクリアな音）にしておく
        if (lowPassFilter != null) lowPassFilter.cutoffFrequency = normalCutoff;

        bgmStartTime = scheduledDspTime;
        bgmSource.PlayScheduled(scheduledDspTime);
        
        Debug.Log($"<color=lime>【BGM】</color> dspTime: {scheduledDspTime} での再生を予約しました。");
    }

    public bool IsOnBeat()
    {
        if (!isBgmStarted || bgmSource == null || !bgmSource.isPlaying) return false;

        // 💡 BGMの進行速度（pitch = timeScale）が変化するため、
        // 経過時間は「実時間の経過（dspTime）」ではなく「BGMが実際に再生した内部タイム（time）」をベースに計算
        double currentPosition = bgmSource.time;
        double currentBeat = currentPosition / secPerBeat;
        double closestBeat = System.Math.Round(currentBeat);
        double differenceInBeats = System.Math.Abs(currentBeat - closestBeat);
        
        float differenceInSeconds = (float)differenceInBeats * secPerBeat;
        
        // バレットタイム中は、プレイヤー側の「エイム入力・認識速度」もスロー基準に引き伸ばされるため、
        // 音ハメの猶予時間（秒数）も timeScale に応じて自動で引き伸ばし、体感のジャスト判定を維持します
        float dynamicThreshold = beatThreshold * Mathf.Max(Time.timeScale, 0.1f);

        return differenceInSeconds <= dynamicThreshold;
    }

    public bool IsBgmStarted => isBgmStarted;
}