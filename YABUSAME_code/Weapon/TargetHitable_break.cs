using UnityEngine;

public class TargetHitable_break : MonoBehaviour
{
    [Header("破壊後の演出設定")]
    [Tooltip("Unity上で作成した、小さなキューブ群（Rigidbody付き）をまとめた親オブジェクトのプレハブ")]
    [SerializeField] private GameObject destroyedPiecesPrefab;

    [Tooltip("Cartoon FXなどの光のパーティクルプレハブ")]
    [SerializeField] private GameObject hitEffectPrefab;

    [Header("物理吹っ飛びパラメータ")]
    [SerializeField] private float explosionForce = 500f;    // 爆発の威力
    [SerializeField] private float explosionRadius = 3f;      // 爆発の有効半径
    [SerializeField] private float upwardsModifier = 1.0f;    // 破片が上に少し浮き上がるような演出用係数

    private bool isDestroyed = false;

    /// <summary>
    /// 🏹 矢が着弾したときにYabusameShooterから呼び出されるメイン処理
    /// </summary>
    /// <param name="shootDirection">矢の飛んできた方向</param>
    /// <param name="hitPoint">着弾した正確な座標</param>
    public void OnHit(Vector3 shootDirection, Vector3 hitPoint)
    {
        // 多重着弾によるバグを防ぐガード
        if (isDestroyed) return;
        isDestroyed = true;

        // 1. 💥 光のパーティクル（エフェクト）を完全同期で生成
        if (hitEffectPrefab != null)
        {
            // 的の中心、または着弾点（今回は中心ベース）に生成
            GameObject fx = Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 2.0f); // 2秒後に自動削除
        }

        // 2. 🧱 バラバラの破片（物理オブジェクト）を生成して吹き飛ばす
        if (destroyedPiecesPrefab != null)
        {
            // 元の的と同じ位置・回転で破片の束を生成
            GameObject piecesGroup = Instantiate(destroyedPiecesPrefab, transform.position, transform.rotation);

            // 破片の親オブジェクト（プレハブの一番上）のスケールを元の的に合わせる
            piecesGroup.transform.localScale = transform.localScale;

            // 子要素（バラバラの破片たち）に入っているすべてのRigidbodyを検出して力を加える
            Rigidbody[] rbs = piecesGroup.GetComponentsInChildren<Rigidbody>();
            foreach (Rigidbody rb in rbs)
            {
                // 着弾点を中心とした球状の爆発力をそれぞれの破片に加える
                rb.AddExplosionForce(explosionForce, transform.position, explosionRadius, upwardsModifier);
                
                // 矢が飛んできた方向への推進力も少しプラスして、奥に吹き飛ぶ気持ちよさを強化
                rb.AddForce(shootDirection * (explosionForce * 0.3f), ForceMode.Impulse);
            }

            // 破片オブジェクト自体も、散らばった後に重くならないよう数秒後に消滅させる（お好みで調整）
            Destroy(piecesGroup, 5.0f);
        }

        // 3. 👻 元の的を消去（Destroyだと即座に処理が途切れるリスクがあるため、非アクティブにしてから消去）
        gameObject.SetActive(false);
        Destroy(gameObject, 0.1f);
    }
}
