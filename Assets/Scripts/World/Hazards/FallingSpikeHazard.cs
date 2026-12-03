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
    /// Tavandan sarkan, oyuncular yaklaştığında (veya ritmik aralıklarla) kısa bir uyarıyla
    /// aşağı düşen dikenli taş/demir engel. Prenses Kalkan/Parry (G/K) ile engelleyebilir;
    /// ayrıca bağlı bir IPuzzleTrigger / FireTriggerCrystal ile işbirlikçi olarak kilitlenebilir.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class FallingSpikeHazard : MonoBehaviour
    {
        private enum SpikeState
        {
            Idle,
            Warning,
            Falling,
            Impacted,
            Retracting
        }

        [Header("Algılama & Zamanlama")]
        [SerializeField] private float triggerHalfWidth = 1.65f;
        [SerializeField] private float triggerDepth = 6.2f;
        [Tooltip("0'dan büyükse oyuncu beklemeden düzenli aralıklarla düşer.")]
        [SerializeField] private float periodicInterval = 0f;
        [SerializeField] private float phaseOffset = 0f;
        [SerializeField] private float warningDuration = 0.45f;
        [SerializeField] private float fallAcceleration = 28f;
        [SerializeField] private float maxFallSpeed = 14.5f;
        [SerializeField] private float impactHoldDuration = 0.55f;
        [SerializeField] private float retractSpeed = 3.6f;
        [SerializeField] private float cooldownAfterRetract = 1.1f;

        [Header("İşbirlikçi Devre Dışı Bırakma (Opsiyonel)")]
        [SerializeField] private MonoBehaviour disableTriggerSource;

        [Header("Görsel & Katmanlar")]
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private Light2D warningLight;
        [SerializeField] private LayerMask stopLayers;

        private SpikeState state = SpikeState.Idle;
        private Vector3 ceilingPos;
        private float stateTimer;
        private float currentFallSpeed;
        private float nextAllowedTime;
        private bool isDisarmed;
        private bool dealtDamageThisDrop;

        private IPuzzleTrigger puzzleTrigger;
        private FireTriggerCrystal fireCrystal;
        private PrincessController princess;
        private DragonController dragon;
        private static Sprite sparkSprite;

        private void Awake()
        {
            ceilingPos = transform.position;
            if (visualRenderer == null) visualRenderer = GetComponentInChildren<SpriteRenderer>();
            if (stopLayers.value == 0) stopLayers = LayerMask.GetMask("Ground");

            BoxCollider2D col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;

            if (disableTriggerSource is IPuzzleTrigger pt) puzzleTrigger = pt;
            else if (disableTriggerSource is FireTriggerCrystal fc) fireCrystal = fc;

            nextAllowedTime = Time.time + phaseOffset;
        }

        private void Start()
        {
            princess = FindFirstObjectByType<PrincessController>();
            dragon = FindFirstObjectByType<DragonController>();
            UpdateVisualStatus();
        }

        private void OnEnable()
        {
            if (puzzleTrigger != null)
            {
                puzzleTrigger.OnStateChanged += HandleDisarmState;
                HandleDisarmState(puzzleTrigger.IsActive);
            }
            if (fireCrystal != null)
            {
                fireCrystal.OnActivated += HandleCrystalOn;
                fireCrystal.OnDeactivated += HandleCrystalOff;
                HandleDisarmState(fireCrystal.IsActivated);
            }
        }

        private void OnDisable()
        {
            if (puzzleTrigger != null) puzzleTrigger.OnStateChanged -= HandleDisarmState;
            if (fireCrystal != null)
            {
                fireCrystal.OnActivated -= HandleCrystalOn;
                fireCrystal.OnDeactivated -= HandleCrystalOff;
            }
        }

        private void HandleDisarmState(bool disarmed)
        {
            isDisarmed = disarmed;
            if (isDisarmed && state != SpikeState.Idle)
            {
                state = SpikeState.Retracting;
            }
            UpdateVisualStatus();
        }

        private void HandleCrystalOn(FireTriggerCrystal _) => HandleDisarmState(true);
        private void HandleCrystalOff(FireTriggerCrystal _) => HandleDisarmState(false);

        private void Update()
        {
            switch (state)
            {
                case SpikeState.Idle:
                    if (isDisarmed || Time.time < nextAllowedTime) return;
                    if (ShouldTriggerDrop())
                    {
                        state = SpikeState.Warning;
                        stateTimer = warningDuration;
                        dealtDamageThisDrop = false;
                        UpdateVisualStatus();
                    }
                    break;

                case SpikeState.Warning:
                    stateTimer -= Time.deltaTime;
                    float jitterX = Mathf.Sin(Time.time * 58f) * 0.06f;
                    transform.position = ceilingPos + new Vector3(jitterX, 0f, 0f);
                    if (stateTimer <= 0f)
                    {
                        transform.position = ceilingPos;
                        state = SpikeState.Falling;
                        currentFallSpeed = 3.2f;
                        UpdateVisualStatus();
                    }
                    break;

                case SpikeState.Falling:
                    currentFallSpeed = Mathf.Min(maxFallSpeed, currentFallSpeed + fallAcceleration * Time.deltaTime);
                    float step = currentFallSpeed * Time.deltaTime;
                    RaycastHit2D hit = Physics2D.Raycast(transform.position + new Vector3(0f, -0.45f, 0f), Vector2.down, step + 0.16f, stopLayers);
                    if (hit.collider != null)
                    {
                        transform.position = new Vector3(ceilingPos.x, hit.point.y + 0.56f, ceilingPos.z);
                        SpawnImpactBurst(new Vector3(ceilingPos.x, hit.point.y + 0.05f, 0f), new Color(0.68f, 0.72f, 0.80f, 1f));
                        state = SpikeState.Impacted;
                        stateTimer = impactHoldDuration;
                        UpdateVisualStatus();
                    }
                    else
                    {
                        transform.position += Vector3.down * step;
                        if (ceilingPos.y - transform.position.y > triggerDepth + 2.5f)
                        {
                            state = SpikeState.Impacted;
                            stateTimer = impactHoldDuration;
                        }
                    }
                    break;

                case SpikeState.Impacted:
                    stateTimer -= Time.deltaTime;
                    if (stateTimer <= 0f)
                    {
                        state = SpikeState.Retracting;
                        UpdateVisualStatus();
                    }
                    break;

                case SpikeState.Retracting:
                    transform.position = Vector3.MoveTowards(transform.position, ceilingPos, retractSpeed * Time.deltaTime);
                    if (Vector3.Distance(transform.position, ceilingPos) <= 0.02f)
                    {
                        transform.position = ceilingPos;
                        state = SpikeState.Idle;
                        nextAllowedTime = Time.time + (periodicInterval > 0f ? periodicInterval : cooldownAfterRetract);
                        UpdateVisualStatus();
                    }
                    break;
            }
        }

        private bool ShouldTriggerDrop()
        {
            if (periodicInterval > 0f)
            {
                // Oyuncular bu bölgeye yaklaştığında ritmik düşüş başlasın (ekran dışındayken boşuna çalışmasın)
                return IsAnyPlayerNear(10.5f);
            }

            if (princess == null) princess = FindFirstObjectByType<PrincessController>();
            if (dragon == null) dragon = FindFirstObjectByType<DragonController>();

            return IsUnderSpike(princess != null ? princess.transform : null) ||
                   IsUnderSpike(dragon != null ? dragon.transform : null);
        }

        private bool IsAnyPlayerNear(float maxDistX)
        {
            if (princess == null) princess = FindFirstObjectByType<PrincessController>();
            if (dragon == null) dragon = FindFirstObjectByType<DragonController>();

            if (princess != null && Mathf.Abs(princess.transform.position.x - ceilingPos.x) <= maxDistX) return true;
            if (dragon != null && Mathf.Abs(dragon.transform.position.x - ceilingPos.x) <= maxDistX) return true;
            return false;
        }

        private bool IsUnderSpike(Transform target)
        {
            if (target == null) return false;
            float dx = Mathf.Abs(target.position.x - ceilingPos.x);
            float dy = ceilingPos.y - target.position.y;
            return dx <= triggerHalfWidth && dy >= 0.35f && dy <= triggerDepth;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (state != SpikeState.Falling || dealtDamageThisDrop || other == null) return;

            PrincessController p = other.GetComponentInParent<PrincessController>();
            if (p != null)
            {
                dealtDamageThisDrop = true;
                if (p.IsParrying || p.IsShieldActive)
                {
                    // Kalkan ile başarıyla bloklandı! Kıvılcım saçıp geri çekil
                    SpawnImpactBurst(transform.position + Vector3.down * 0.4f, new Color(1f, 0.90f, 0.45f, 1f));
                    state = SpikeState.Retracting;
                    UpdateVisualStatus();
                    return;
                }

                PlayerHealth health = p.GetComponent<PlayerHealth>() ?? p.gameObject.AddComponent<PlayerHealth>();
                health.TakeHeartDamage(1);
                return;
            }

            DragonController d = other.GetComponentInParent<DragonController>();
            if (d != null)
            {
                dealtDamageThisDrop = true;
                PlayerHealth health = d.GetComponent<PlayerHealth>() ?? d.gameObject.AddComponent<PlayerHealth>();
                health.TakeHeartDamage(1);
            }
        }

        private void UpdateVisualStatus()
        {
            if (visualRenderer != null)
            {
                if (isDisarmed) visualRenderer.color = new Color(0.55f, 0.95f, 0.72f, 0.85f);
                else if (state == SpikeState.Warning) visualRenderer.color = new Color(1f, 0.55f, 0.52f, 1f);
                else visualRenderer.color = Color.white;
            }

            if (warningLight != null)
            {
                if (isDisarmed)
                {
                    warningLight.color = new Color(0.32f, 0.95f, 0.62f, 1f);
                    warningLight.intensity = 0.65f;
                }
                else if (state == SpikeState.Warning || state == SpikeState.Falling)
                {
                    warningLight.color = new Color(1f, 0.24f, 0.28f, 1f);
                    warningLight.intensity = 1.35f;
                }
                else
                {
                    warningLight.color = new Color(0.95f, 0.28f, 0.34f, 1f);
                    warningLight.intensity = 0.45f;
                }
            }
        }

        private static void SpawnImpactBurst(Vector3 pos, Color tint)
        {
            EnsureSparkSprite();
            for (int i = 0; i < 6; i++)
            {
                GameObject s = new GameObject("SpikeSpark");
                s.transform.position = pos;
                SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
                sr.sprite = sparkSprite;
                sr.color = tint;
                sr.sortingOrder = 8;

                Rigidbody2D rb = s.AddComponent<Rigidbody2D>();
                rb.gravityScale = 1.8f;
                rb.linearVelocity = new Vector2(Random.Range(-2.6f, 2.6f), Random.Range(1.2f, 3.0f));
                Destroy(s, 0.35f);
            }
        }

        private static void EnsureSparkSprite()
        {
            if (sparkSprite != null) return;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            sparkSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 28f);
        }
    }
}
