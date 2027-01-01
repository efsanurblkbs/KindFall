using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using KindFall.Player.Common;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;

namespace KindFall.World.Hazards
{
    /// <summary>
    /// Level 2'de belirli aralıklarla aniden Yavru Ejderha'ya doğru buzlu oklar fırlatan tuzak.
    /// Genişletilmiş bölüm boyunca Ejderha'nın ilerisinden ateşler; ok Ejderha'ya çarparsa 1 kalp hasar verir.
    /// </summary>
    public class IceArrowTrap : MonoBehaviour
    {
        [Header("Buzlu Ok Tuzağı Ayarları")]
        [SerializeField] private Sprite arrowSprite;
        [SerializeField] private float minInterval = 3.6f;
        [SerializeField] private float maxInterval = 5.4f;
        [SerializeField] private float arrowSpeed = 7.8f;
        [SerializeField] private bool spawnRelativeToDragon = true;
        [SerializeField] private float spawnOffsetAhead = 11.5f;
        [SerializeField] private float spawnX = 16.2f;
        [SerializeField] private float maxSpawnX = 59.0f;
        [SerializeField] private float minTargetX = -12.0f;
        [SerializeField] private float maxTargetX = 54.0f;

        private float nextFireTime;
        private DragonController dragon;

        private void Awake()
        {
            if (SceneManager.GetActiveScene().name == "Level_02")
            {
                gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            dragon = FindFirstObjectByType<DragonController>();
            nextFireTime = Time.time + 2.2f;
        }

        private void Update()
        {
            if (dragon == null)
            {
                dragon = FindFirstObjectByType<DragonController>();
                if (dragon == null) return;
            }

            if (Time.time >= nextFireTime)
            {
                nextFireTime = Time.time + Random.Range(minInterval, maxInterval);

                // Yalnızca Ejderha aktif oyun alanındayken aniden ok fırlat
                float dx = dragon.transform.position.x;
                if (dx >= minTargetX && dx <= maxTargetX)
                {
                    FireIceArrowAtDragon();
                }
            }
        }

        private void FireIceArrowAtDragon()
        {
            float fireFromX = spawnRelativeToDragon
                ? Mathf.Min(maxSpawnX, dragon.transform.position.x + spawnOffsetAhead)
                : spawnX;
            float spawnY = Mathf.Clamp(dragon.transform.position.y + Random.Range(-0.35f, 0.35f), 0.2f, 4.9f);
            Vector3 origin = new Vector3(fireFromX, spawnY, 0f);
            Vector2 dir = ((Vector2)dragon.transform.position - (Vector2)origin).normalized;

            GameObject arrowObj = new GameObject("IceArrow");
            arrowObj.transform.position = origin;

            float angle = Mathf.Atan2(dir.y, -dir.x) * Mathf.Rad2Deg;
            arrowObj.transform.rotation = Quaternion.Euler(0f, 0f, -angle);

            SpriteRenderer sr = arrowObj.AddComponent<SpriteRenderer>();
            sr.sprite = arrowSprite != null ? arrowSprite : CreateFallbackIceSprite();
            sr.sortingOrder = 6;

            BoxCollider2D col = arrowObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.75f, 0.22f);

            Rigidbody2D rb = arrowObj.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = dir * arrowSpeed;

            GameObject lightObj = new GameObject("IceGlow");
            lightObj.transform.SetParent(arrowObj.transform, false);
            Light2D l = lightObj.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = new Color(0.45f, 0.88f, 1f, 1f);
            l.intensity = 1.1f;
            l.pointLightInnerRadius = 0.25f;
            l.pointLightOuterRadius = 1.8f;

            arrowObj.AddComponent<IceArrowProjectile>();
        }

        private static Sprite CreateFallbackIceSprite()
        {
            Texture2D tex = new Texture2D(12, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] cols = new Color[48];
            for (int i = 0; i < cols.Length; i++) cols[i] = new Color(0.65f, 0.92f, 1f, 1f);
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 12, 4), new Vector2(0.5f, 0.5f), 16f);
        }
    }

    /// <summary>
    /// Fırlatılan buzlu okun Ejderha'ya çarptığında 1 kalp götürmesini sağlar.
    /// </summary>
    public class IceArrowProjectile : MonoBehaviour
    {
        private float lifeTime = 5.0f;

        private void Update()
        {
            lifeTime -= Time.deltaTime;
            if (lifeTime <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;

            PrincessController princess = other.GetComponentInParent<PrincessController>();
            if (princess != null && (princess.IsShieldActive || princess.IsParrying))
            {
                Destroy(gameObject);
                return;
            }

            DragonController dragon = other.GetComponentInParent<DragonController>();
            if (dragon != null)
            {
                PlayerHealth health = dragon.GetComponent<PlayerHealth>() ?? dragon.gameObject.AddComponent<PlayerHealth>();
                health.TakeHeartDamage(1);
                Destroy(gameObject);
            }
        }
    }
}
