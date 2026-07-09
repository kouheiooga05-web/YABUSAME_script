using UnityEngine;
using Unity.Cinemachine; 
using System.Collections;
using System.Collections.Generic;

public class YabusameAim2 : MonoBehaviour
{
    public enum AimState { Normal, Scope, BulletCam }

    [Header("現在のモード")]
    [SerializeField] private AimState currentState = AimState.Normal;

    [Header("カメラ接続（Cinemachine v3）")]
    [SerializeField] private CinemachineCamera normalCamera; // 三人称
    [SerializeField] private CinemachineCamera scopeCamera;  // 一人称
    [SerializeField] private CinemachineCamera bulletCamera; // 弾道追従用

    [Header("弾（矢）のプレハブ設定")]
    [SerializeField] private GameObject bulletPrefab;        
    [SerializeField] private Transform muzzlePoint;          

    [Header("エイム感度設定")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float scopeSensitivityMultiplier = 0.5f; 
    [SerializeField] private LayerMask targetLayer;

    [Header("角度制限設定")]
    [SerializeField] private float maxYawAngle = 90f;   
    [SerializeField] private float scopeYawAngle = 45f;  
    private float currentYaw = 0f;   
    private float currentPitch = 0f; 

    [Header("自動視線誘導（通常時のみ）")]
    [SerializeField] private float guideRadius = 25f; 
    [SerializeField] private float guideStrength = 0.05f; // 滑らかに追従する強さ

    [Header("ロックオンアシスト設定（スコープ時）")]
    [SerializeField] private float scopeAssistRadius = 15f;     
    [SerializeField] private float scopeAssistStrength = 0.2f; 

    [Header("撃ち損ね的の許容距離")]
    [SerializeField] private float passTargetToleranceDistance = 8f; 

    [Header("フィードバック ＆ オーディオ")]
    [SerializeField] private CinemachineImpulseSource impulseSource;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip shotSound;
    [SerializeField] private AudioClip heavyKickSound;

    // 演出中および右クリック押しっぱなし対策用のフラグ
    private bool isNormalTargetSequenceRunning = false;
    private bool inputLockUntilRelease = false; // ★撃った後、ボタンを離すまで一人称化を禁止するフラグ

    void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();

        SetCameraState(AimState.Normal);
    }

    void Update()
    {
        // 演出中（バレットカム作動中、または通常敵の戻り演出中）はプレイヤー入力をロック
        if (currentState == AimState.BulletCam || isNormalTargetSequenceRunning) return;

        // エイムボタン（右クリックまたはQキー）の状態を取得
        bool isAimInputPressed = Input.GetMouseButton(1) || Input.GetKey(KeyCode.Q);

        // ★撃った後に押しっぱなしにされている場合、一度離されるまでロックする
        if (inputLockUntilRelease)
        {
            if (!isAimInputPressed)
            {
                inputLockUntilRelease = false; // 離されたのでロック解除
            }
        }

        // 1. 入力によるモード切り替え（ロックがかかっていない場合のみ一人称移行を許可）
        if (isAimInputPressed && !inputLockUntilRelease) 
        {
            if (currentState != AimState.Scope) SetCameraState(AimState.Scope);
        }
        else
        {
            if (currentState != AimState.Normal) SetCameraState(AimState.Normal);
        }

        // 2. マウス視点移動処理（追従ロジック内包）
        HandleCameraRotation();

        // 3. 射撃処理（スコープモード中、左クリックで発砲）
        if (currentState == AimState.Scope && Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            HandleShootingTrigger(ray);
        }
    }

    private void HandleCameraRotation()
    {
        float sensitivity = mouseSensitivity;
        if (currentState == AimState.Scope) sensitivity *= scopeSensitivityMultiplier;

        // マウスの入力を蓄積
        currentYaw += Input.GetAxis("Mouse X") * sensitivity;
        currentPitch -= Input.GetAxis("Mouse Y") * sensitivity;

        // 各モードの角度制限を適用
        float allowedYaw = (currentState == AimState.Normal) ? maxYawAngle : scopeYawAngle;
        currentYaw = Mathf.Clamp(currentYaw, -allowedYaw, allowedYaw);
        currentPitch = Mathf.Clamp(currentPitch, -35f, 35f); 

        // ベースとなるプレイヤーの向きからの回転
        Quaternion baseMouseRotation = transform.rotation * Quaternion.Euler(currentPitch, currentYaw, 0f);

        if (currentState == AimState.Normal)
        {
            
            // 🟢 三人称モード：基本は進行方向、的に近づいたら自動ロックオン追従
            // ==========================================
            
            // ベースは自機（進行方向）の回転
            Quaternion targetRot = transform.rotation;

            // 自動視線誘導の範囲内（guideRadius）に有効な的があるか探す
            GameObject closestTarget = FindClosestTarget(guideRadius);
            
            if (closestTarget != null)
            {
                // 的が見つかったら、カメラから的への方向を計算
                Vector3 directionToTarget = closestTarget.transform.position - mainCamera.transform.position;
                if (directionToTarget != Vector3.zero)
                {
                    // ゴールとなる回転を「的を向く回転」に上書きする
                    targetRot = Quaternion.LookRotation(directionToTarget);
                }
            }

            // 現在のカメラの回転から、ゴール（正面 or 的の方向）に向けて滑らかに回転させる
            // guideStrength（0.05〜0.1など）の強さで追従します
            normalCamera.transform.rotation = Quaternion.Slerp(
                normalCamera.transform.rotation, 
                targetRot, 
                guideStrength
            );

            // スコープモード用のマウス蓄積値は三人称中はリセットしておく
            currentYaw = 0f;
            currentPitch = 0f;
        }
        
        else if (currentState == AimState.Scope)
        {
            // 一人称スコープ時：エイムアシスト
            GameObject closestTarget = FindClosestTarget(scopeAssistRadius);
            if (closestTarget != null)
            {
                Vector3 directionToTarget = closestTarget.transform.position - mainCamera.transform.position;
                if (directionToTarget != Vector3.zero)
                {
                    Quaternion lookAtTargetRot = Quaternion.LookRotation(directionToTarget);
                    baseMouseRotation = Quaternion.Slerp(baseMouseRotation, lookAtTargetRot, scopeAssistStrength);
                    
                    Vector3 euler = (Quaternion.Inverse(transform.rotation) * baseMouseRotation).eulerAngles;
                    currentYaw = Mathf.DeltaAngle(0, euler.y);
                    currentPitch = Mathf.DeltaAngle(0, euler.x);
                }
            }
            scopeCamera.transform.rotation = baseMouseRotation;
        }
    }

    private void HandleShootingTrigger(Ray ray)
    {
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 100f, targetLayer))
        {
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

        if (audioSource != null && shotSound != null) audioSource.PlayOneShot(shotSound);
    }

    /// <summary>
    /// 🎯 普通の的を撃ち落とした場合の処理（3人称強制復帰＆0.3秒キープ）
    /// </summary>
    private IEnumerator NormalTargetShootSequence(Ray ray, RaycastHit hit)
    {
        isNormalTargetSequenceRunning = true;
        inputLockUntilRelease = true; // ★発砲したため、ボタンを離すまでロックを有効化

        // 垂直交差判定（ぴったりかどうか）
        bool isJustTiming = CheckVerticalJustTiming(hit.collider.gameObject);

        // 即座に3人称（Normal）へ強制復帰
        SetCameraState(AimState.Normal);

        // 的がくるくる回る様子を見せるため、時間をスローにして0.3秒間保持
        Time.timeScale = 0.2f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        if (audioSource != null && shotSound != null) audioSource.PlayOneShot(shotSound);
        if (impulseSource != null) impulseSource.GenerateImpulse(isJustTiming ? 2.0f : 1.0f);
        if (isJustTiming && audioSource != null && heavyKickSound != null) audioSource.PlayOneShot(heavyKickSound);

        TargetHitable target = hit.collider.GetComponent<TargetHitable>();
        if (target != null)
        {
            target.OnHit(ray.direction, hit.point);
        }

        // スローモーションのまま0.3秒間、三人称で的の回転を見せる
        yield return new WaitForSecondsRealtime(0.3f);

        // ★ここで演出終了フラグを下げ、等速に戻す
        isNormalTargetSequenceRunning = false;
        SetCameraState(AimState.Normal); // 時間を1.0にリセットする処理を確実に走らせる
    }

    /// <summary>
    /// 📐 自分と的が垂直（一番距離が近い場所）にいるかどうかのジャスト判定
    /// </summary>
    private bool CheckVerticalJustTiming(GameObject targetObj)
    {
        if (targetObj == null) return false;

        Vector3 toTarget = targetObj.transform.position - transform.position;
        toTarget.y = 0; 
        
        Vector3 myForward = transform.forward;
        myForward.y = 0;

        float dotProduct = Vector3.Dot(myForward.normalized, toTarget.normalized);

        // 内積がほぼ0（真横・垂直）に近い場合をぴったりと判定
        if (Mathf.Abs(dotProduct) < 0.15f)
        {
            Debug.Log("<color=orange>【✨ VERTICAL JUST SHOT! ✨】</color> 完璧な真横から射抜いた！");
            return true;
        }
        return false;
    }

    /// <summary>
    /// 🎬 最後の的専用：弾道追従コルーチン
    /// </summary>
    private IEnumerator BulletCamSequence(Ray ray, RaycastHit hit)
    {
        currentState = AimState.BulletCam;

        Time.timeScale = 0.02f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        if (audioSource != null && shotSound != null) audioSource.PlayOneShot(shotSound);
        if (impulseSource != null) impulseSource.GenerateImpulse(1.5f);

        Vector3 spawnPos = (muzzlePoint != null) ? muzzlePoint.position : ray.origin;
        GameObject activeBullet = Instantiate(bulletPrefab, spawnPos, Quaternion.LookRotation(ray.direction));
        
        Rigidbody rb = activeBullet.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = ray.direction * 150f; 
        }

        bulletCamera.Target.TrackingTarget = activeBullet.transform;

        normalCamera.Priority = 5;
        scopeCamera.Priority = 5;
        bulletCamera.Priority = 30;

        yield return new WaitForSecondsRealtime(0.5f);

        bulletCamera.Priority = 5;
        scopeCamera.Priority = 10;

        TargetHitable lastTarget = hit.collider.GetComponent<TargetHitable>();
        if (lastTarget != null)
        {
            if (audioSource != null && heavyKickSound != null) audioSource.PlayOneShot(heavyKickSound);
            if (impulseSource != null) impulseSource.GenerateImpulse(3.0f);

            lastTarget.OnHit(ray.direction, hit.point);
        }

        Destroy(activeBullet);

        float elapsed = 0f;
        while (elapsed < 1f)
        {
            elapsed += Time.unscaledDeltaTime * 1.5f;
            Time.timeScale = Mathf.Lerp(0.02f, 1.0f, elapsed);
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            yield return null;
        }

        SetCameraState(AimState.Normal);
    }

    /// <summary>
    /// 🔍 破壊済み除外・撃ち損ね遅延無視を含んだ最寄りターゲット探索
    /// </summary>
    private GameObject FindClosestTarget(float radius)
    {
        List<GameObject> allTargets = new List<GameObject>();
        allTargets.AddRange(GameObject.FindGameObjectsWithTag("Target"));
        allTargets.AddRange(GameObject.FindGameObjectsWithTag("LastTarget"));
        
        GameObject closestTarget = null;
        float closestDist = radius;

        Vector3 myPos = transform.position;
        Vector3 myForward = transform.forward;

        foreach (GameObject target in allTargets)
        {
            TargetHitable hitable = target.GetComponent<TargetHitable>();
            // 的側が非アクティブ、またはコンコン等で非表示にされている場合は除外
            if (target.activeInHierarchy == false) continue;

            Vector3 diff = target.transform.position - myPos;
            float dist = diff.magnitude;

            if (dist < closestDist)
            {
                float dot = Vector3.Dot(myForward, diff.normalized);
                
                if (dot < 0) // 真横より後ろに入った場合
                {
                    // 後ろにいっても設定距離(m)以内ならまだ猶予を与えてロック対象にする
                    if (dist > passTargetToleranceDistance)
                    {
                        continue; 
                    }
                }

                Vector3 viewPos = mainCamera.WorldToViewportPoint(target.transform.position);
                if (viewPos.z > 0) 
                {
                    closestDist = dist;
                    closestTarget = target;
                }
            }
        }
        return closestTarget;
    }

    private void SetCameraState(AimState newState)
    {
        currentState = newState;

        if (currentState == AimState.Scope)
        {
            normalCamera.Priority = 5;
            scopeCamera.Priority = 10;
            bulletCamera.Priority = 5;

            Time.timeScale = 0.3f;
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            
            currentYaw = 0f;
            currentPitch = 0f;
        }
        else if (currentState == AimState.Normal)
        {
            normalCamera.Priority = 10;
            scopeCamera.Priority = 5;
            bulletCamera.Priority = 5;

            // ★バレットタイム（スロー）を完全に終了して等速にする
            Time.timeScale = 1.0f;
            Time.fixedDeltaTime = 0.02f;
        }
    }

    void OnGUI()
    {
        if (currentState == AimState.Scope)
        {
            GUI.color = Color.green;
            float centerX = Screen.width / 2f;
            float centerY = Screen.height / 2f;
            GUI.Box(new Rect(centerX - 5, centerY - 5, 10, 10), "");
        }
    }
}