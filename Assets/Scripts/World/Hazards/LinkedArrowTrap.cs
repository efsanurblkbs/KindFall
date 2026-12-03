using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using KindFall.Core.Interfaces;
using KindFall.Player.Common;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;
using KindFall.World.Puzzles;

namespace KindFall.World.Hazards
{
    /// <summary>
    /// Tuzak plakalarına veya işbirliği butonlarına Observer Pattern (IPuzzleTrigger / FireTriggerCrystal) ile
    /// bağlı çalışan zindan ok fırlatıcısı.
    /// Mod 1 (fireOnTrigger = true): Lanetli tuzak plakasına basıldığında yukarıdan veya yandan ok yaylımı fırlatır.
    /// Mod 2 (fireOnTrigger = false): Düzenli ok fırlatır; diğer oyuncu bağlı işbirliği butonuna bastığında
    /// yeşile dönerek durur ve geçiş izni verir.
    /// </summary>
    public class LinkedArrowTrap : MonoBehaviour
    {
        [Header("Bağlı Tetikleyiciler (Observer)")]
        [SerializeField] private List<MonoBehaviour> triggerSources = new List<MonoBehaviour>();
        [Tooltip("True: Tetikleyiciye basılınca ok yaylımı ateşler. False: Düzenli ateşler, tetikleyici aktifken durur (Co-Op kapatma).")]
        [SerializeField] private bool fireOnTrigger = true;

        [Header("Atış & Ok Ayarları")]
        [SerializeField] private Sprite arrowSprite;
        [SerializeField] private Vector2 fireDirection = Vector2.down;
        [SerializeField] private float arrowSpeed = 8.4f;
        [SerializeField] private int burstCount = 2;
        [SerializeField] private float burstDelay = 0.22f;
        [SerializeField] private float fireInterval = 2.0f;
        [SerializeField] private float initialDelay = 0.6f;
        [SerializeField] private float activationRangeX = 14f;
        [SerializeField] private float muzzleOffset = 0.42f;
        [SerializeField] private float retriggerCooldown = 1.15f;

        [Header("Görsel & Işık")]
        [SerializeField] private SpriteRenderer dispenserRenderer;
        [SerializeField] private Light2D statusLight;

        private readonly List<IPuzzleTrigger> puzzleTriggers = new List<IPuzzleTrigger>();
        private readonly List<FireTriggerCrystal> fireCrystals = new List<FireTriggerCrystal>();

        private bool anyTriggerActive;
        private float nextFireTime;
        private float lastBurstTime = -10f;
        private PrincessController princess;
        private DragonController dragon;

        private void Awake()
        {
            if (dispenserRenderer == null) dispenserRenderer = GetComponentInChildren<SpriteRenderer>();

            for (int i = 0; i < triggerSources.Count; i++)
            {
                MonoBehaviour src = triggerSources[i];
                if (src is IPuzzleTrigger pt) puzzleTriggers.Add(pt);
                else if (src is FireTriggerCrystal fc) fireCrystals.Add(fc);
            }

            nextFireTime = Time.time + initialDelay;
        }

        private void Start()
        {
            princess = FindFirstObjectByType<PrincessController>();
            dragon = FindFirstObjectByType<DragonController>();
            EvaluateTriggers(fireImmediately: false);
        }

        private void OnEnable()
        {
            foreach (IPuzzleTrigger pt in puzzleTriggers) pt.OnStateChanged += HandleTriggerChanged;
            foreach (FireTriggerCrystal fc in fireCrystals)
            {
                fc.OnActivated += HandleCrystalOn;
                fc.OnDeactivated += HandleCrystalOff;
            }
        }

        private void OnDisable()
        {
            foreach (IPuzzleTrigger pt in puzzleTriggers) pt.OnStateChanged -= HandleTriggerChanged;
            foreach (FireTriggerCrystal fc in fireCrystals)
            {
                fc.OnActivated -= HandleCrystalOn;
                fc.OnDeactivated -= HandleCrystalOff;
            }
        }

        private void HandleTriggerChanged(bool _) => EvaluateTriggers(fireImmediately: true);
        private void HandleCrystalOn(FireTriggerCrystal _) => EvaluateTriggers(fireImmediately: true);
        private void HandleCrystalOff(FireTriggerCrystal _) => EvaluateTriggers(fireImmediately: false);

        private void EvaluateTriggers(bool fireImmediately)
        {
            bool active = false;
            foreach (IPuzzleTrigger pt in puzzleTriggers)
            {
                if (pt != null && pt.IsActive) { active = true; break; }
            }
            if (!active)
            {
                foreach (FireTriggerCrystal fc in fireCrystals)
                {
                    if (fc != null && fc.IsActivated) { active = true; break; }
                }
            }

            bool risingEdge = active && !anyTriggerActive;
            anyTriggerActive = active;
            UpdateStatusVisuals();

            if (fireOnTrigger && fireImmediately && risingEdge && Time.time >= lastBurstTime + retriggerCooldown)
            {
                lastBurstTime = Time.time;
                StartCoroutine(FireBurstRoutine());
            }
        }

        private void Update()
        {
            if (fireOnTrigger) return;

            // Co-Op kapatma aktifse ateş etme
            if (anyTriggerActive) return;

            if (Time.time >= nextFireTime)
            {
                nextFireTime = Time.time + fireInterval;
                if (IsAnyPlayerInRange())
                {
                    StartCoroutine(FireBurstRoutine());
                }
            }
        }

        private bool IsAnyPlayerInRange()
        {
            if (princess == null) princess = FindFirstObjectByType<PrincessController>();
            if (dragon == null) dragon = FindFirstObjectByType<DragonController>();

            float myX = transform.position.x;
            if (princess != null && Mathf.Abs(princess.transform.position.x - myX) <= activationRangeX) return true;
            if (dragon != null && Mathf.Abs(dragon.transform.position.x - myX) <= activationRangeX) return true;
            return false;
        }

        private IEnumerator FireBurstRoutine()
        {
            // Kısa uyarı parlaması
            if (statusLight != null)
            {
                statusLight.color = new Color(1f, 0.55f, 0.16f, 1f);
                statusLight.intensity = 1.6f;
            }
            yield return new WaitForSeconds(0.14f);

            int count = Mathf.Max(1, burstCount);
            for (int i = 0; i < count; i++)
            {
                if (!fireOnTrigger && anyTriggerActive) break;
                SpawnArrow();
                if (i < count - 1) yield return new WaitForSeconds(burstDelay);
            }

            UpdateStatusVisuals();
        }

        private void SpawnArrow()
        {
            Vector2 dir = fireDirection.sqrMagnitude > 0.001f ? fireDirection.normalized : Vector2.down;
            Vector3 spawnPos = transform.position + (Vector3)(dir * muzzleOffset);

            GameObject arrowObj = new GameObject("DungeonTrapArrow");
            arrowObj.transform.position = spawnPos;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            arrowObj.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            SpriteRenderer sr = arrowObj.AddComponent<SpriteRenderer>();
            sr.sprite = arrowSprite != null ? arrowSprite : CreateFallbackArrowSprite();
            sr.sortingOrder = 7;

            BoxCollider2D col = arrowObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.72f, 0.20f);

            Rigidbody2D rb = arrowObj.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = dir * arrowSpeed;

            GameObject glowObj = new GameObject("ArrowGlow");
            glowObj.transform.SetParent(arrowObj.transform, false);
            Light2D glow = glowObj.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(1f, 0.42f, 0.24f, 1f);
            glow.intensity = 0.85f;
            glow.pointLightInnerRadius = 0.18f;
            glow.pointLightOuterRadius = 1.4f;

            arrowObj.AddComponent<DungeonArrowProjectile>();
        }

        private void UpdateStatusVisuals()
        {
            bool disarmedSafe = !fireOnTrigger && anyTriggerActive;

            if (dispenserRenderer != null)
            {
                dispenserRenderer.color = disarmedSafe
                    ? new Color(0.62f, 1f, 0.74f, 1f)
                    : Color.white;
            }

            if (statusLight != null)
            {
                if (disarmedSafe)
                {
                    statusLight.color = new Color(0.28f, 0.96f, 0.56f, 1f);
                    statusLight.intensity = 0.95f;
                }
                else
                {
                    statusLight.color = new Color(1f, 0.26f, 0.28f, 1f);
                    statusLight.intensity = fireOnTrigger ? 0.65f : 1.05f;
                }
            }
        }

        private static Sprite CreateFallbackArrowSprite()
        {
            Texture2D tex = new Texture2D(12, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] cols = new Color[48];
            for (int i = 0; i < cols.Length; i++) cols[i] = new Color(1f, 0.48f, 0.28f, 1f);
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 12, 4), new Vector2(0.5f, 0.5f), 16f);
        }
    }

    /// <summary>
    /// Fırlatılan zindan okunun hem Prenses'e hem Ejderha'ya hasar vermesini,
    /// Prenses'in Kalkan/Parry (G/K) ile oku savuşturabilmesini ve taş duvarlarda kırılmasını sağlar.
    /// </summary>
    public class DungeonArrowProjectile : MonoBehaviour
    {
        private float lifeTime = 4.2f;
        private float spawnTime;
        private int groundLayer;
        private int wallLayer;
        private static Sprite sparkSprite;

        private void Awake()
        {
            spawnTime = Time.time;
            groundLayer = LayerMask.NameToLayer("Ground");
            wallLayer = LayerMask.NameToLayer("Wall");
        }

        private void Update()
        {
            lifeTime -= Time.deltaTime;
            if (lifeTime <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;

            PrincessController p = other.GetComponentInParent<PrincessController>();
            if (p != null)
            {
                if (p.IsParrying || p.IsShieldActive)
                {
                    SpawnSparks(transform.position, new Color(1f, 0.92f, 0.48f, 1f));
                    Destroy(gameObject);
                    return;
                }

                PlayerHealth health = p.GetComponent<PlayerHealth>() ?? p.gameObject.AddComponent<PlayerHealth>();
                health.TakeHeartDamage(1);
                SpawnSparks(transform.position, new Color(1f, 0.35f, 0.30f, 1f));
                Destroy(gameObject);
                return;
            }

            DragonController d = other.GetComponentInParent<DragonController>();
            if (d != null)
            {
                PlayerHealth health = d.GetComponent<PlayerHealth>() ?? d.gameObject.AddComponent<PlayerHealth>();
                health.TakeHeartDamage(1);
                SpawnSparks(transform.position, new Color(1f, 0.35f, 0.30f, 1f));
                Destroy(gameObject);
                return;
            }

            // Çıkış anından 0.08 sn sonra taş zemin/duvar/platforma çarpınca yok ol (siper mekaniği!)
            if (Time.time - spawnTime >= 0.08f && !other.isTrigger)
            {
                int layer = other.gameObject.layer;
                if (layer == groundLayer || layer == wallLayer)
                {
                    SpawnSparks(transform.position, new Color(0.85f, 0.85f, 0.90f, 1f));
                    Destroy(gameObject);
                }
            }
        }

        private static void SpawnSparks(Vector3 pos, Color color)
        {
            if (sparkSprite == null)
            {
                Texture2D tex = new Texture2D(3, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                Color[] cols = new Color[9];
                for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
                tex.SetPixels(cols);
                tex.Apply();
                sparkSprite = Sprite.Create(tex, new Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f), 24f);
            }

            for (int i = 0; i < 4; i++)
            {
                GameObject s = new GameObject("ArrowSpark");
                s.transform.position = pos;
                SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
                sr.sprite = sparkSprite;
                sr.color = color;
                sr.sortingOrder = 8;

                Rigidbody2D rb = s.AddComponent<Rigidbody2D>();
                rb.gravityScale = 1.6f;
                rb.linearVelocity = new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(0.8f, 2.4f));
                Destroy(s, 0.25f);
            }
        }
    }
}
