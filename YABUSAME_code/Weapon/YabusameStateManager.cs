using UnityEngine;
using Unity.Cinemachine;

public class YabusameStateManager : MonoBehaviour
{
    public enum AimState { Normal, Scope, BulletCam }

    [Header("現在のモード")]
    [SerializeField] private AimState currentState = AimState.Normal;
    public AimState CurrentState => currentState;

    [Header("カメラ接続（Cinemachine v3）")]
    [SerializeField] private CinemachineCamera normalCamera;
    [SerializeField] private CinemachineCamera scopeCamera;
    [SerializeField] private CinemachineCamera bulletCamera;

    public CinemachineCamera BulletCamera => bulletCamera;
    public CinemachineCamera NormalCamera => normalCamera;
    public CinemachineCamera ScopeCamera => scopeCamera;

    // 演出中かどうかを外部からON/OFFするためのプロパティ
    public bool IsNormalTargetSequenceRunning { get; set; } = false;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetCameraState(AimState.Normal);
    }

    /// <summary>
    /// 状態を安全に切り替え、カメラ優先度とTimeScaleを同期させる
    /// </summary>
    public void SetCameraState(AimState newState)
    {
        currentState = newState;

        if (currentState == AimState.Scope)
        {
            normalCamera.Priority = 5;
            scopeCamera.Priority = 10;
            bulletCamera.Priority = 5;

            Time.timeScale = 0.3f;
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
        }
        else if (currentState == AimState.Normal)
        {
            normalCamera.Priority = 10;
            scopeCamera.Priority = 5;
            bulletCamera.Priority = 5;

            Time.timeScale = 1.0f;
            Time.fixedDeltaTime = 0.02f;
        }
    }

    // デバッグ・他からの強制カメラ優先度変更用
    public void SetRawPriorities(int normal, int scope, int bullet)
    {
        normalCamera.Priority = normal;
        scopeCamera.Priority = scope;
        bulletCamera.Priority = bullet;
    }
}