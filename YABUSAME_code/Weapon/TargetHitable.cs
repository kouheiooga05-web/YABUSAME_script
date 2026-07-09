using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Rigidbody))] // Rigidbodyを必須にする


//このコードは的にアタッチするスクリプトです。
//的が撃たれた時の挙動から、的の復活までを管理します。

public class TargetHitable : MonoBehaviour
{
    [Header("サウンド設定")]
    [SerializeField] private AudioClip hitSound; // 被弾時の音（パキィィンなど）
    
    private Rigidbody rb;
    private Collider targetCollider;
    private MeshRenderer meshRenderer;

    private bool isHit = false;

    // 🔄 初期状態を記憶するための変数
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        targetCollider = GetComponent<Collider>();
        meshRenderer = GetComponent<MeshRenderer>();
        
        // 最初は重力で下に落ちないようにキネマティックにしておく
        rb.isKinematic = true; 

        // 💡 復活時のために、ゲーム開始時の正確な位置と回転を記憶しておく
        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

    /// <summary>
    /// 銃で撃ち抜かれた時に呼びされる関数
    /// </summary>
    /// <param name="shootDirection">弾が飛んできた方向</param>
    /// <param name="hitPoint">着弾した座標</param>
    public void OnHit(Vector3 shootDirection, Vector3 hitPoint)
    {
        // 1ステージで何度も当たらないように防衛
        if (isHit) return;
        isHit = true;

        // 1. 物理演算を有効化（重力で落ちる・動くようにする）
        rb.isKinematic = false;

        // 2. 弾の飛んできた方向へ向かって、爆発的な力を加える（吹き飛ばし）
        float blastForce = 25f; // 吹き飛ぶ強さ
        rb.AddForceAtPosition(shootDirection.normalized * blastForce, hitPoint, ForceMode.Impulse);

        // 3. 撃ち抜かれた時に少し回転（トルク）を加えて、派手できれいに飛ばす
        rb.AddTorque(new Vector3(Random.Range(-5f, 5f), Random.Range(-5f, 5f), Random.Range(-5f, 5f)), ForceMode.Impulse);

        // 4. 被弾音をその場で鳴らす（3D空間オーディオ）
        if (hitSound != null)
        {
            AudioSource.PlayClipAtPoint(hitSound, transform.position);
        }

        // 5. 🛑 【変更点】Destroyはせず、3秒後に「見た目と当たり判定だけ」を消すコルーチンを開始
        StartCoroutine(HideTargetAfterDelay(3f));
    }

    /// <summary>
    /// ⏰ 指定秒後に的を非表示にする（物理で転がっていく様子を見せたあとに消す）
    /// </summary>
    private IEnumerator HideTargetAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        // 的が撃たれた後、かつ復活前のみ非表示にする
        if (isHit)
        {
            SetTargetVisibility(false);
        }
    }

    /// <summary>
    /// 🔄 2周目に入ったときに、ステージマネージャー等から呼び出されて的を初期位置に復活させる関数
    /// </summary>
    public void ResetTarget()
    {
        if (!isHit) return; // まだ撃たれていない（最初からある）なら何もしない

        isHit = false;

        // 1. 物理の動きを完全に止め、再び静止状態（Kinematic）に戻す
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;

        // 2. 記憶しておいた初期位置・初期回転に強制ワープさせる
        transform.position = initialPosition;
        transform.rotation = initialRotation;

        // 3. 見た目と判定をONにして復活！
        SetTargetVisibility(true);
    }

    /// <summary>
    /// 見た目と当たり判定の一括切り替え（子オブジェクトも含む）
    /// </summary>
    private void SetTargetVisibility(bool visible)
    {
        if (meshRenderer != null) meshRenderer.enabled = visible;
        if (targetCollider != null) targetCollider.enabled = visible;

        // 子要素にメッシュがある場合も考慮
        foreach (var childRenderer in GetComponentsInChildren<MeshRenderer>())
        {
            if (childRenderer != meshRenderer) childRenderer.enabled = visible;
        }
    }
}