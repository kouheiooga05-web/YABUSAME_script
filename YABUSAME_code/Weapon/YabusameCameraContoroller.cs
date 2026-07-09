using UnityEngine;

[RequireComponent(typeof(YabusameStateManager))]
[RequireComponent(typeof(YabusameTargetScanner))]
public class YabusameCameraController : MonoBehaviour
{
    [Header("エイム感度設定")]
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float scopeSensitivityMultiplier = 0.5f; 

    [Header("角度制限設定")]
    [SerializeField] private float maxYawAngle = 90f;   
    [SerializeField] private float scopeYawAngle = 45f;  

    [Header("自動視線誘導（通常時のみ）")]
    [SerializeField] private float guideRadius = 25f; 
    [SerializeField] private float guideStrength = 0.05f; 

    [Header("ロックオンアシスト設定（スコープ時）")]
    [SerializeField] private float scopeAssistRadius = 15f;     
    [SerializeField] private float scopeAssistStrength = 0.2f; 

    private YabusameStateManager stateManager;
    private YabusameTargetScanner targetScanner;
    private Camera mainCamera;

    private float currentYaw = 0f;   
    private float currentPitch = 0f; 

    public float CurrentYaw => currentYaw;
    public float CurrentPitch => currentPitch;

    void Awake()
    {
        stateManager = GetComponent<YabusameStateManager>();
        targetScanner = GetComponent<YabusameTargetScanner>();
        mainCamera = Camera.main;
    }

    void Update()
    {
        if (stateManager.CurrentState == YabusameStateManager.AimState.BulletCam || 
            stateManager.IsNormalTargetSequenceRunning) return;

        HandleCameraRotation();
    }

    private void HandleCameraRotation()
    {
        float sensitivity = mouseSensitivity;
        if (stateManager.CurrentState == YabusameStateManager.AimState.Scope) 
            sensitivity *= scopeSensitivityMultiplier;

        currentYaw += Input.GetAxis("Mouse X") * sensitivity;
        currentPitch -= Input.GetAxis("Mouse Y") * sensitivity;

        float allowedYaw = (stateManager.CurrentState == YabusameStateManager.AimState.Normal) ? maxYawAngle : scopeYawAngle;
        currentYaw = Mathf.Clamp(currentYaw, -allowedYaw, allowedYaw);
        currentPitch = Mathf.Clamp(currentPitch, -35f, 35f); 

        Quaternion baseMouseRotation = transform.rotation * Quaternion.Euler(currentPitch, currentYaw, 0f);

        if (stateManager.CurrentState == YabusameStateManager.AimState.Normal)
        {
            Quaternion targetRot = transform.rotation;
            GameObject closestTarget = targetScanner.FindClosestTarget(transform.position, transform.forward, guideRadius);
            
            if (closestTarget != null)
            {
                Vector3 directionToTarget = closestTarget.transform.position - mainCamera.transform.position;
                if (directionToTarget != Vector3.zero)
                {
                    targetRot = Quaternion.LookRotation(directionToTarget);
                }
            }

            stateManager.NormalCamera.transform.rotation = Quaternion.Slerp(
                stateManager.NormalCamera.transform.rotation, 
                targetRot, 
                guideStrength
            );

            // スコープ値をリセット
            currentYaw = 0f;
            currentPitch = 0f;
        }
        else if (stateManager.CurrentState == YabusameStateManager.AimState.Scope)
        {
            GameObject closestTarget = targetScanner.FindClosestTarget(transform.position, transform.forward, scopeAssistRadius);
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
            stateManager.ScopeCamera.transform.rotation = baseMouseRotation;
        }
    }

    public void ResetMouseAccumulation()
    {
        currentYaw = 0f;
        currentPitch = 0f;
    }
}