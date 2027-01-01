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
using KindFall.UI;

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
        private Vector3 restLocalPos;
        private Coroutine flashCoroutine;
        private Coroutine shakeCoroutine;
        private bool isHitStopActive;
        private float hitStopSavedScale = 1f;

        private void OnDisable()
        {
            if (isHitStopActive)
            {
                isHitStopActive = false;
                if (!GameOverUI.IsShowing)
                {
                    Time.timeScale = hitStopSavedScale > 0.01f ? hitStopSavedScale : 1f;
                }
            }
        }

        private void Awake()
        {
            cageCollider = GetComponent<Collider2D>();
            restLocalPos = transform.localPosition;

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
            TriggerHitShake(hitDirection);
            StartCoroutine(ImpactSparksRoutine(hitDirection));
            StartCoroutine(HitStopRoutine(0.045f));

            if (CurrentHealth <= 0f)
            {
                BreakCage(hitDirection);
            }
        }

        private void BreakCage(Vector2 hitDirection)
        {
            IsBroken = true;

            if (shakeCoroutine != null)
            {
                StopCoroutine(shakeCoroutine);
                shakeCoroutine = null;
            }
            transform.localPosition = restLocalPos;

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

            StartCoroutine(BreakDebrisRoutine(hitDirection));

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

        private void TriggerHitShake(Vector2 hitDirection)
        {
            if (shakeCoroutine != null)
            {
                StopCoroutine(shakeCoroutine);
            }
            shakeCoroutine = StartCoroutine(HitShakeRoutine(hitDirection));
        }

        private IEnumerator HitShakeRoutine(Vector2 hitDirection)
        {
            float dirX = Mathf.Abs(hitDirection.x) > 0.1f ? Mathf.Sign(hitDirection.x) : 1f;
            float elapsed = 0f;
            const float duration = 0.14f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damp = 1f - Mathf.Clamp01(elapsed / duration);
                float offsetX = Mathf.Sin(elapsed * 75f) * 0.10f * damp + dirX * 0.06f * damp;
                float offsetY = Mathf.Cos(elapsed * 55f) * 0.04f * damp;
                transform.localPosition = restLocalPos + new Vector3(offsetX, offsetY, 0f);
                yield return null;
            }

            transform.localPosition = restLocalPos;
            shakeCoroutine = null;
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            if (isHitStopActive || Time.timeScale == 0f || GameOverUI.IsShowing) yield break;
            hitStopSavedScale = Time.timeScale;
            isHitStopActive = true;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(duration);
            isHitStopActive = false;
            if (!GameOverUI.IsShowing)
            {
                Time.timeScale = hitStopSavedScale;
            }
        }

        private IEnumerator ImpactSparksRoutine(Vector2 hitDirection)
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            Sprite sparkSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 24f);

            float baseDirX = Mathf.Abs(hitDirection.x) > 0.1f ? Mathf.Sign(hitDirection.x) : 1f;
            var sparks = new List<(Transform tr, SpriteRenderer sr, Vector2 vel, Color col)>();

            for (int i = 0; i < 10; i++)
            {
                GameObject s = new GameObject($"CageSpark_{i}");
                s.transform.position = transform.position + new Vector3(UnityEngine.Random.Range(-0.18f, 0.18f), UnityEngine.Random.Range(-0.22f, 0.22f), 0f);
                SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
                sr.sprite = sparkSprite;
                sr.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder + 2 : 9;

                Color col = (i % 2 == 0)
                    ? new Color(1f, 0.92f, 0.52f, 1f)
                    : new Color(1f, 0.62f, 0.22f, 1f);
                sr.color = col;

                Vector2 vel = new Vector2(
                    baseDirX * UnityEngine.Random.Range(1.2f, 4.4f) + UnityEngine.Random.Range(-1.2f, 1.2f),
                    UnityEngine.Random.Range(0.6f, 3.6f));
                sparks.Add((s.transform, sr, vel, col));
            }

            float elapsed = 0f;
            const float dur = 0.28f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                for (int i = 0; i < sparks.Count; i++)
                {
                    var item = sparks[i];
                    if (item.tr == null) continue;
                    item.vel.y -= 9.5f * Time.deltaTime;
                    item.tr.position += (Vector3)(item.vel * Time.deltaTime);
                    sparks[i] = item;
                    Color c = item.col;
                    c.a = 1f - t;
                    item.sr.color = c;
                }
                yield return null;
            }

            for (int i = 0; i < sparks.Count; i++)
            {
                if (sparks[i].tr != null) Destroy(sparks[i].tr.gameObject);
            }
            Destroy(sparkSprite);
            Destroy(tex);
        }

        private IEnumerator BreakDebrisRoutine(Vector2 hitDirection)
        {
            Texture2D tex = new Texture2D(3, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            Sprite shardSprite = Sprite.Create(tex, new Rect(0, 0, 3, 2), new Vector2(0.5f, 0.5f), 20f);

            float baseDirX = Mathf.Abs(hitDirection.x) > 0.1f ? Mathf.Sign(hitDirection.x) : 1f;
            var shards = new List<(Transform tr, SpriteRenderer sr, Vector2 vel, float rotSpeed, Color col)>();

            for (int i = 0; i < 14; i++)
            {
                GameObject p = new GameObject($"CageDebris_{i}");
                p.transform.position = transform.position + new Vector3(UnityEngine.Random.Range(-0.28f, 0.28f), UnityEngine.Random.Range(-0.30f, 0.30f), 0f);
                float scale = UnityEngine.Random.Range(0.75f, 1.35f);
                p.transform.localScale = new Vector3(scale, scale, 1f);

                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = shardSprite;
                sr.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder + 2 : 9;

                Color col = (i % 3 == 0)
                    ? new Color(0.52f, 0.56f, 0.62f, 1f)
                    : new Color(0.24f, 0.26f, 0.30f, 1f);
                sr.color = col;

                Vector2 vel = new Vector2(
                    baseDirX * UnityEngine.Random.Range(1.0f, 4.8f) + UnityEngine.Random.Range(-2.2f, 2.2f),
                    UnityEngine.Random.Range(1.8f, 5.2f));
                float rotSpeed = UnityEngine.Random.Range(-360f, 360f);
                shards.Add((p.transform, sr, vel, rotSpeed, col));
            }

            float elapsed = 0f;
            const float dur = 0.62f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                for (int i = 0; i < shards.Count; i++)
                {
                    var item = shards[i];
                    if (item.tr == null) continue;
                    item.vel.y -= 11.5f * Time.deltaTime;
                    item.tr.position += (Vector3)(item.vel * Time.deltaTime);
                    item.tr.Rotate(0f, 0f, item.rotSpeed * Time.deltaTime);
                    shards[i] = item;
                    Color c = item.col;
                    c.a = 1f - t;
                    item.sr.color = c;
                }
                yield return null;
            }

            for (int i = 0; i < shards.Count; i++)
            {
                if (shards[i].tr != null) Destroy(shards[i].tr.gameObject);
            }
            Destroy(shardSprite);
            Destroy(tex);
        }
    }
}
