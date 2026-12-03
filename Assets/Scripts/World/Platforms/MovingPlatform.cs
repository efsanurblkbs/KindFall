using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using KindFall.Core.Interfaces;
using KindFall.Player.Princess;
using KindFall.World.Puzzles;

namespace KindFall.World.Platforms
{
    /// <summary>
    /// Yatay veya dikey hareket eden gotik taş platform.
    /// Otomatik devriye modunda veya Observer Pattern (IPuzzleTrigger / FireTriggerCrystal) ile
    /// işbirlikçi asansör/köprü olarak çalışır; üzerindeki Prenses'i kaymadan taşır.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class MovingPlatform : MonoBehaviour
    {
        [Header("Hareket Ayarları")]
        [SerializeField] private Vector3 moveOffset = new Vector3(3.4f, 0f, 0f);
        [SerializeField] private float moveSpeed = 2.2f;
        [SerializeField] private float endpointWait = 0.45f;
        [SerializeField] private float startPhaseOffset = 0f;

        [Header("İşbirliği Tetikleyicisi (Opsiyonel)")]
        [Tooltip("True ise platform yalnızca bağlı tetikleyici aktifken hedef konuma (B) gider.")]
        [SerializeField] private bool requireTrigger = false;
        [SerializeField] private MonoBehaviour triggerSource;
        [SerializeField] private bool stayAtDestinationOnceReached = false;

        [Header("Görsel Geri Bildirim")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Light2D runeLight;
        [SerializeField] private Color idleColor = new Color(0.84f, 0.90f, 1f, 1f);
        [SerializeField] private Color activeColor = new Color(0.45f, 0.95f, 1f, 1f);

        private Rigidbody2D rb;
        private BoxCollider2D platformCollider;
        private Vector3 pointA;
        private Vector3 pointB;
        private bool movingToB = true;
        private float waitTimer;
        private bool triggerActive;
        private bool latchedAtB;

        private IPuzzleTrigger puzzleTrigger;
        private FireTriggerCrystal fireCrystal;

        private readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            platformCollider = GetComponent<BoxCollider2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            pointA = transform.position;
            pointB = pointA + moveOffset;

            if (!requireTrigger && startPhaseOffset > 0f)
            {
                float t = Mathf.PingPong(startPhaseOffset, 1f);
                transform.position = Vector3.Lerp(pointA, pointB, t);
            }

            if (triggerSource is IPuzzleTrigger pt) puzzleTrigger = pt;
            else if (triggerSource is FireTriggerCrystal fc) fireCrystal = fc;
        }

        private void OnEnable()
        {
            if (puzzleTrigger != null)
            {
                puzzleTrigger.OnStateChanged += HandleTriggerState;
                HandleTriggerState(puzzleTrigger.IsActive);
            }
            if (fireCrystal != null)
            {
                fireCrystal.OnActivated += HandleCrystalActivated;
                fireCrystal.OnDeactivated += HandleCrystalDeactivated;
                HandleTriggerState(fireCrystal.IsActivated);
            }
        }

        private void OnDisable()
        {
            if (puzzleTrigger != null) puzzleTrigger.OnStateChanged -= HandleTriggerState;
            if (fireCrystal != null)
            {
                fireCrystal.OnActivated -= HandleCrystalActivated;
                fireCrystal.OnDeactivated -= HandleCrystalDeactivated;
            }
        }

        private void HandleTriggerState(bool active)
        {
            triggerActive = active;
            if (active && stayAtDestinationOnceReached) latchedAtB = true;
            UpdateVisualGlow();
        }

        private void HandleCrystalActivated(FireTriggerCrystal _) => HandleTriggerState(true);
        private void HandleCrystalDeactivated(FireTriggerCrystal _) => HandleTriggerState(false);

        private void UpdateVisualGlow()
        {
            bool lit = !requireTrigger || triggerActive || latchedAtB;
            if (runeLight != null)
            {
                runeLight.color = lit ? activeColor : new Color(0.95f, 0.55f, 0.25f, 1f);
                runeLight.intensity = lit ? 0.95f : 0.45f;
            }
            if (spriteRenderer != null)
            {
                spriteRenderer.color = lit ? Color.white : idleColor;
            }
        }

        private void FixedUpdate()
        {
            Vector3 prevPos = rb.position;
            Vector3 target;

            if (requireTrigger)
            {
                bool goToB = triggerActive || latchedAtB;
                target = goToB ? pointB : pointA;
            }
            else
            {
                if (waitTimer > 0f)
                {
                    waitTimer -= Time.fixedDeltaTime;
                    return;
                }

                target = movingToB ? pointB : pointA;
            }

            Vector3 nextPos = Vector3.MoveTowards(prevPos, target, moveSpeed * Time.fixedDeltaTime);
            Vector2 delta = (Vector2)(nextPos - prevPos);

            if (delta.sqrMagnitude > 0.0000001f)
            {
                rb.MovePosition(nextPos);
                MoveRiders(delta);
            }

            if (!requireTrigger && Vector3.Distance(nextPos, target) <= 0.01f)
            {
                movingToB = !movingToB;
                waitTimer = endpointWait;
            }
        }

        private void MoveRiders(Vector2 delta)
        {
            if (riders.Count == 0) return;

            riders.RemoveWhere(r => r == null);
            foreach (Rigidbody2D riderRb in riders)
            {
                riderRb.position += delta;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision) => TrackRider(collision);
        private void OnCollisionStay2D(Collision2D collision) => TrackRider(collision);

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.rigidbody != null)
            {
                riders.Remove(collision.rigidbody);
            }
        }

        private void TrackRider(Collision2D collision)
        {
            if (collision.rigidbody == null || collision.rigidbody.bodyType != RigidbodyType2D.Dynamic) return;
            if (collision.collider.GetComponentInParent<PrincessController>() == null) return;

            // Prenses'in ayakları platformun üst yüzeyindeyse taşı
            if (platformCollider != null && collision.collider.bounds.min.y >= platformCollider.bounds.max.y - 0.34f)
            {
                riders.Add(collision.rigidbody);
                return;
            }

            riders.Remove(collision.rigidbody);
        }
    }
}
