using UnityEngine;
using UnityEngine.SceneManagement;
using KindFall.Core;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;

namespace KindFall.World.Collectibles
{
    /// <summary>
    /// Hem Prenses hem de Yavru Ejderha tarafından toplanabilen tek seferlik altın para.
    /// Bir kez toplandığında sahne ve konum kimliğiyle kaydedilir; bölüm tekrar oynandığında
    /// aynı altın bir daha aktif olmaz.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CollectibleCoin : MonoBehaviour
    {
        [Header("Altın Ayarları")]
        [SerializeField] private int coinValue = 1;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobSpeed = 3.2f;

        private Vector3 basePosition;
        private string persistentCoinId;
        private bool collected;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
            basePosition = transform.position;

            string sceneName = SceneManager.GetActiveScene().name;
            int qx = Mathf.RoundToInt(basePosition.x * 10f);
            int qy = Mathf.RoundToInt(basePosition.y * 10f);
            persistentCoinId = $"{sceneName}::{gameObject.name}::{qx}_{qy}";

            // Oyuncu bu altını daha önce topladıysa bölüm tekrarında pasif bırak
            if (GameProgressManager.IsCoinCollected(persistentCoinId))
            {
                collected = true;
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (collected) return;
            float offsetY = Mathf.Sin(Time.time * bobSpeed + basePosition.x) * bobAmplitude;
            transform.position = basePosition + new Vector3(0f, offsetY, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || other == null) return;

            if (other.GetComponentInParent<PrincessController>() != null)
            {
                Collect(isDragon: false);
                return;
            }

            if (other.GetComponentInParent<DragonController>() != null)
            {
                Collect(isDragon: true);
            }
        }

        private void Collect(bool isDragon)
        {
            collected = true;
            GameProgressManager.MarkCoinCollected(persistentCoinId);
            GameProgressManager.AddCoins(isDragon, coinValue);
            Destroy(gameObject);
        }
    }
}
