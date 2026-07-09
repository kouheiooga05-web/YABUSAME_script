using UnityEngine;
using Unity.Cinemachine;
using System.Collections;

[RequireComponent(typeof(YabusameStateManager))]
[RequireComponent(typeof(YabusameCameraController))]
public class YabusameShooter : MonoBehaviour
{
    [Header("弾（矢）のプレハブ設定")]
    [SerializeField] private GameObject bulletPrefab;        
    [SerializeField] private Transform muzzlePoint;          

    [Header("レイキャスト設定")]
    [SerializeField] private LayerMask targetLayer;

    [Header("フィードバック ＆ オーディオ")]
    [SerializeField] private CinemachineImpulseSource impulseSource;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip shotSound;
    [SerializeField] private AudioClip heavyKickSound;

    [Header("エフェクト設定")]
    [SerializeField] private GameObject hitEffectPrefab;

    private YabusameStateManager stateManager;
    private YabusameCameraController cameraController;
    private Camera mainCamera;

    private bool inputLockUntilRelease = false;

    void Awake()
    {
        stateManager = GetComponent<YabusameStateManager>();
        cameraController = GetComponent<YabusameCameraController>();
        mainCamera = Camera.main;

        if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
    }

    void Update()
    {
        if (stateManager.CurrentState == YabusameStateManager.AimState.BulletCam || 
            stateManager.IsNormalTargetSequenceRunning) return;

        bool isAimInputPressed = Input.GetMouseButton(1) || Input.GetKey(KeyCode.Q);

        // 押しっぱなしロックの解除判定
        if (inputLockUntilRelease && !isAimInputPressed)
        {
            inputLockUntilRelease = false;
        }

        // 1. 入力による状態移行の司令
        if (isAimInputPressed && !inputLockUntilRelease) 
        {
            if (stateManager.CurrentState != YabusameStateManager.AimState.Scope) 
                stateManager.SetCameraState(YabusameStateManager.AimState.Scope);
        }
        else
        {
            if (stateManager.CurrentState != YabusameStateManager.AimState.Normal) 
                stateManager.SetCameraState(YabusameStateManager.AimState.Normal);
        }

        // 2. 射撃トリガー判定
        if (stateManager.CurrentState == YabusameStateManager.AimState.Scope && Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            HandleShootingTrigger(ray);
        }
    }

    private void HandleShootingTrigger(Ray ray)
    {
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 100f, targetLayer))
        {
            // 💡 ここでの多重処理（OnHitやInstantiate）を廃止し、すべてコルーチン側に引数を渡して一任します
            if (hit.collider.CompareTag("LastTarget"))
            {
                StartCoroutine(BulletCamSequence(ray, hit));
                return;
            }
            else if (hit.collider.CompareTag("Target"))
            {
                StartCoroutine(NormalTargetShootSequence(ray, hit));
                return;
            }
        }

        // 空撃ちの時だけ発射音を鳴らす
        if (audioSource != null && shotSound != null) audioSource.PlayOneShot(shotSound);
    }

    /// <summary>
    /// 🎯 普通の的を撃ち落とした場合の演出（演出をコルーチンに完全集約）
    /// </summary>
    private IEnumerator NormalTargetShootSequence(Ray ray, RaycastHit hit)
    {
        stateManager.IsNormalTargetSequenceRunning = true;
        inputLockUntilRelease = true; 

        bool isJustTiming = CheckVerticalJustTiming(hit.collider.gameObject);

        // 即座に3人称（Normal）へ強制復帰
        stateManager.SetCameraState(YabusameStateManager.AimState.Normal);

        // タイムスケールをスローに変更
        Time.timeScale = 0.2f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        // 🔊 サウンド・振動フィードバックの実行
        if (audioSource != null && shotSound != null) audioSource.PlayOneShot(shotSound);
        if (impulseSource != null) impulseSource.GenerateImpulse(isJustTiming ? 2.0f : 1.0f);
        if (isJustTiming && audioSource != null && heavyKickSound != null) audioSource.PlayOneShot(heavyKickSound);

        // 💥 スローモーションがかかった直後のタイミングで正確にエフェクトを生成
        if (hitEffectPrefab != null)
        {
            GameObject fx = Instantiate(hitEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal));
            Destroy(fx, 2.0f); // 2秒後に自動消滅
        }

        // 🎯 的側のヒットスクリプトを呼び出す（1回のみ実行）
        TargetHitable target = hit.collider.GetComponent<TargetHitable>();
        if (target != null) target.OnHit(ray.direction, hit.point);

        // スローモーションのまま、三人称で的の回転を見せる
        yield return new WaitForSecondsRealtime(0.3f);

        stateManager.IsNormalTargetSequenceRunning = false;
        stateManager.SetCameraState(YabusameStateManager.AimState.Normal); // 時間を1.0に戻す
    }

    /// <summary>
    /// 🎬 最後の的専用：弾道追従演出（演出をコルーチンに完全集約）
    /// </summary>
    private IEnumerator BulletCamSequence(Ray ray, RaycastHit hit)
    {
        stateManager.SetCameraState(YabusameStateManager.AimState.BulletCam);

        Time.timeScale = 0.02f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        if (audioSource != null && shotSound != null) audioSource.PlayOneShot(shotSound);
        if (impulseSource != null) impulseSource.GenerateImpulse(1.5f);

        Vector3 spawnPos = (muzzlePoint != null) ? muzzlePoint.position : ray.origin;
        GameObject activeBullet = Instantiate(bulletPrefab, spawnPos, Quaternion.LookRotation(ray.direction));
        
        Rigidbody rb = activeBullet.GetComponent<Rigidbody>();
        if (rb != null) rb.linearVelocity = ray.direction * 150f; 

        stateManager.BulletCamera.Target.TrackingTarget = activeBullet.transform;
        stateManager.SetRawPriorities(5, 5, 30);

        // 弾が飛んでいく演出時間
        yield return new WaitForSecondsRealtime(0.5f);

        stateManager.SetRawPriorities(5, 10, 5);

        // 💥 着弾の瞬間に正確にエフェクトを生成
        if (hitEffectPrefab != null)
        {
            GameObject fx = Instantiate(hitEffectPrefab, hit.point, Quaternion.LookRotation(hit.normal));
            Destroy(fx, 2.0f);
        }

        // 🎯 的側のヒットスクリプトを呼び出す（着弾の瞬間、1回のみ）
        TargetHitable lastTarget = hit.collider.GetComponent<TargetHitable>();
        if (lastTarget != null)
        {
            if (audioSource != null && heavyKickSound != null) audioSource.PlayOneShot(heavyKickSound);
            if (impulseSource != null) impulseSource.GenerateImpulse(3.0f);
            lastTarget.OnHit(ray.direction, hit.point);
        }

        Destroy(activeBullet);

        // スローモーションから等速へ滑らかに復帰
        float elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.unscaledDeltaTime * 1.5f;
            Time.timeScale = Mathf.Lerp(0.02f, 1.0f, elapsed);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            yield return null;
        }

        stateManager.SetCameraState(YabusameStateManager.AimState.Normal);
    }

    private bool CheckVerticalJustTiming(GameObject targetObj)
    {
        if (targetObj == null) return false;

        Vector3 toTarget = targetObj.transform.position - transform.position;
        toTarget.y = 0; 
        
        Vector3 myForward = transform.forward;
        myForward.y = 0;

        float dotProduct = Vector3.Dot(myForward.normalized, toTarget.normalized);

        if (Mathf.Abs(dotProduct) < 0.15f)
        {
            Debug.Log("<color=orange>【✨ VERTICAL JUST SHOT! ✨】</color> 完璧な真横から射抜いた！");
            return true;
        }
        return false;
    }

    void OnGUI()
    {
        if (stateManager.CurrentState == YabusameStateManager.AimState.Scope)
        {
            GUI.color = Color.green;
            float centerX = Screen.width / 2f;
            float centerY = Screen.height / 2f;
            GUI.Box(new Rect(centerX - 5, centerY - 5, 10, 10), "");
        }
    }
}