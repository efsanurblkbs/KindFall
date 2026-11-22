using UnityEngine;
using KindFall.Core;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;

namespace KindFall.World.Collectibles
{
    /// <summary>
    /// Hem Prenses hem de Yavru Ejderha tarafından toplanabilen altın para.
    /// İki karakterin biriktirdiği altınlar GameProgressManager içinde ayrı ayrı tutulur.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CollectibleCoin : MonoBehaviour
    {
        [Header("Altın Ayarları")]
        [SerializeField] private int coinValue = 1;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobSpeed = 3.2f;

        private Vector3 basePosition;
        private bool collected;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
            basePosition = transform.position;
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
                collected = true;
                GameProgressManager.AddCoins(isDragon: false, coinValue);
                Destroy(gameObject);
                return;
            }

            if (other.GetComponentInParent<DragonController>() != null)
            {
                collected = true;
                GameProgressManager.AddCoins(isDragon: true, coinValue);
                Destroy(gameObject);
            }
        }
    }
}
