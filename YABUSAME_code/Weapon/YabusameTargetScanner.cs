using UnityEngine;
using System.Collections.Generic;

public class YabusameTargetScanner : MonoBehaviour
{
    [Header("設定")]
    [SerializeField] private float passTargetToleranceDistance = 8f; 
    [SerializeField] private Camera mainCamera;

    void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;
    }

    /// <summary>
    /// 🔍 破壊済み除外・撃ち損ね遅延無視を含んだ最寄りターゲット探索
    /// </summary>
    public GameObject FindClosestTarget(Vector3 originPos, Vector3 forwardDir, float radius)
    {
        List<GameObject> allTargets = new List<GameObject>();
        allTargets.AddRange(GameObject.FindGameObjectsWithTag("Target"));
        allTargets.AddRange(GameObject.FindGameObjectsWithTag("LastTarget"));
        
        GameObject closestTarget = null;
        float closestDist = radius;

        foreach (GameObject target in allTargets)
        {
            if (target == null || target.activeInHierarchy == false) continue;

            Vector3 diff = target.transform.position - originPos;
            float dist = diff.magnitude;

            if (dist < closestDist)
            {
                float dot = Vector3.Dot(forwardDir, diff.normalized);
                
                if (dot < 0) // 真横より後ろに入った場合
                {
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
}
