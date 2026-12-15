using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using KindFall.Core;
using KindFall.Core.Interfaces;
using KindFall.Player.Common;
using KindFall.Player.Princess;

namespace KindFall.Mechanics.Puzzle
{
    /// <summary>
    /// Prenses'in kılıç vuruşlarıyla (IDamageable) hasar alıp kırılan asma kilitli kurtarma kafesi.
    /// Hasar aldığında görsel tepki verir; canı sıfırlandığında kırılır ve Observer olayını tetikler.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CageController : MonoBehaviour, IDamageable
    {
        [Header("Kafes Dayanıklılık Ayarları")]
        [Tooltip("Kafesin kırılması için gereken toplam can (Prenses vuruşu varsayılan 25 hasardır).")]
        [SerializeField] private float maxHealth = 50f;

        [Tooltip("Kırıldığında kafesin engelleyici collider'ı kapatılsın mı?")]
        [SerializeField] private bool disableColliderOnBreak = true;

        [Tooltip("İşaretliyse kafes kırıldığında mavi-yeşil büyü fışkırır ve Prenses'e 2 altın verir.")]
        [SerializeField] private bool grantPrincessGoldOnBreak = true;
        [SerializeField] private int goldReward = 2;

        [Header("Görsel Geri Bildirim (Opsiyonel)")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite intactSprite;
        [SerializeField] private Sprite brokenSprite;
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField] private float hitFlashDuration = 0.1f;

        /// <summary>
        /// Kafesin güncel can değeri.
        /// </summary>
        public float CurrentHealth { get; private set; }

        /// <summary>
        /// Kafes kırıldı mı?
        /// </summary>
        public bool IsBroken { get; private set; }

        /// <summary>
        /// Kafes hasar aldığında tetiklenir (Güncel Can, Maksimum Can).
        /// </summary>
        public event Action<float, float> OnCageDamaged;

        /// <summary>
        /// Kafes tamamen kırıldığında tetiklenen Observer olayı.
        /// </summary>
        public event Action OnCageBroken;

        private Collider2D cageCollider;
        private Color originalColor = Color.white;
        private Coroutine flashCoroutine;

        private void Awake()
        {
            cageCollider = GetComponent<Collider2D>();

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
                if (intactSprite != null)
                {
                    spriteRenderer.sprite = intactSprite;
                }
            }

            CurrentHealth = maxHealth;
        }

        /// <summary>
        /// IDamageable uygulaması: Kafese hasar uygular ve canı biterse kafesi kırar.
        /// </summary>
        /// <param name="damage">Gelen hasar miktarı.</param>
        /// <param name="hitDirection">Darbe yönü.</param>
        public void TakeDamage(float damage, Vector2 hitDirection)
        {
            if (IsBroken || damage <= 0f) return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
            OnCageDamaged?.Invoke(CurrentHealth, maxHealth);

            TriggerHitFlash();

            if (CurrentHealth <= 0f)
            {
                BreakCage();
            }
        }

        private void BreakCage()
        {
            IsBroken = true;

            if (disableColliderOnBreak && cageCollider != null)
            {
                cageCollider.enabled = false;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
                if (brokenSprite != null)
                {
                    spriteRenderer.sprite = brokenSprite;
                }
            }

            if (grantPrincessGoldOnBreak)
            {
                string sceneName = SceneManager.GetActiveScene().name;
                string rewardId = $"{sceneName}::CageReward::{gameObject.name}::{Mathf.RoundToInt(transform.position.x * 10f)}";
                if (!GameProgressManager.IsCoinCollected(rewardId))
                {
                    GameProgressManager.MarkCoinCollected(rewardId);
                    GameProgressManager.AddCoins(isDragon: false, goldReward);
                }
                StartCoroutine(MagicBurstRoutine());
            }

            OnCageBroken?.Invoke();
        }

        private IEnumerator MagicBurstRoutine()
        {
            Texture2D tex = new Texture2D(3, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] cols = new Color[9];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            Sprite orbSprite = Sprite.Create(tex, new Rect(0, 0, 3, 3), new Vector2(0.5f, 0.5f), 24f);

            GameObject lightObj = new GameObject("CageMagicBurstLight");
            lightObj.transform.position = transform.position;
            Light2D burstLight = lightObj.AddComponent<Light2D>();
            burstLight.lightType = Light2D.LightType.Point;
            burstLight.color = new Color(0.25f, 0.95f, 0.85f, 1f);
            burstLight.intensity = 2.6f;
            burstLight.pointLightOuterRadius = 5.0f;

            var particles = new List<(Transform tr, SpriteRenderer sr, Vector2 vel, Color baseCol)>();
            for (int i = 0; i < 28; i++)
            {
                GameObject p = new GameObject($"MagicSpark_{i}");
                p.transform.position = transform.position + new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), UnityEngine.Random.Range(-0.2f, 0.2f), 0f);
                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = orbSprite;
                sr.sortingOrder = 8;

                bool isBlue = i % 2 == 0;
                Color baseCol = isBlue ? new Color(0.24f, 0.72f, 1f, 1f) : new Color(0.28f, 1f, 0.74f, 1f);
                sr.color = baseCol;

                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float speed = UnityEngine.Random.Range(1.8f, 5.2f);
                particles.Add((p.transform, sr, new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 1.4f), baseCol));
            }

            float elapsed = 0f;
            const float dur = 0.85f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                burstLight.intensity = Mathf.Lerp(2.6f, 0f, t);

                for (int i = 0; i < particles.Count; i++)
                {
                    var item = particles[i];
                    if (item.tr == null) continue;
                    item.vel.y -= 2.2f * Time.deltaTime;
                    item.tr.position += (Vector3)(item.vel * Time.deltaTime);
                    particles[i] = item;

                    Color c = item.baseCol;
                    c.a = 1f - t;
                    item.sr.color = c;
                }
                yield return null;
            }

            for (int i = 0; i < particles.Count; i++)
            {
                if (particles[i].tr != null) Destroy(particles[i].tr.gameObject);
            }
            Destroy(lightObj);
            Destroy(orbSprite);
            Destroy(tex);
        }

        private void TriggerHitFlash()
        {
            if (spriteRenderer == null) return;

            if (flashCoroutine != null)
            {
                StopCoroutine(flashCoroutine);
            }

            flashCoroutine = StartCoroutine(HitFlashRoutine());
        }

        private IEnumerator HitFlashRoutine()
        {
            spriteRenderer.color = hitFlashColor;
            yield return new WaitForSeconds(hitFlashDuration);

            if (!IsBroken && spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }

            flashCoroutine = null;
        }
    }
}
