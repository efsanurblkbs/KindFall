using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using KindFall.Core;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;
using KindFall.UI;

namespace KindFall.World.Puzzles
{
    /// <summary>
    /// İki karakterin de (Prenses + Yavru Ejderha) aynı anda çıkış portalına ulaştığında
    /// ikisini portalın içine çekerek bir sonraki bölüme geçişi tetikleyen Co-Op seviye bitiş alanı.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelExitTrigger : MonoBehaviour
    {
        [Header("Sahne Geçiş Ayarları")]
        [Tooltip("İki karakter de alana girdiğinde yüklenecek sonraki sahne adı")]
        [SerializeField] private string nextSceneName = "Level_02";

        [Tooltip("Karakterlerin portala çekilme animasyonu süresi (sn)")]
        [SerializeField] private float pullDuration = 0.95f;

        [Tooltip("True ise portal girdap efekti (dönme/küçülme) uygulanır; false ise kapıdan düz yürüyerek geçilir.")]
        [SerializeField] private bool usePortalVortexEffect = true;

        [Header("Görsel & Işık Geri Bildirimi")]
        [SerializeField] private SpriteRenderer portalRenderer;
        [SerializeField] private Light2D portalLight;
        [SerializeField] private Color idleColor = new Color(0.85f, 0.95f, 1f, 1f);
        [SerializeField] private Color partialColor = new Color(0.75f, 1f, 0.90f, 1f);
        [SerializeField] private Color readyColor = new Color(1f, 0.95f, 0.55f, 1f);

        /// <summary>
        /// Çıkış alanındaki oyuncu durumu değiştiğinde tetiklenir (Prenses İçeride, Ejderha İçeride).
        /// </summary>
        public event Action<bool, bool> OnExitProgressChanged;

        /// <summary>
        /// İki oyuncu da çıkışa ulaşıp bölüm tamamlandığında tetiklenir.
        /// </summary>
        public event Action OnLevelCompleted;

        private bool princessInside;
        private bool dragonInside;
        private PrincessController princessInZone;
        private DragonController dragonInZone;
        private bool isTransitioning;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
            if (portalRenderer == null) portalRenderer = GetComponentInChildren<SpriteRenderer>();
            UpdateVisuals(false, false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isTransitioning) return;

            bool changed = false;
            PrincessController p = other.GetComponentInParent<PrincessController>();
            if (p != null && !princessInside)
            {
                princessInside = true;
                princessInZone = p;
                changed = true;
            }

            DragonController d = other.GetComponentInParent<DragonController>();
            if (d != null && !dragonInside)
            {
                dragonInside = true;
                dragonInZone = d;
                changed = true;
            }

            if (changed)
            {
                EvaluateCompletion();
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (isTransitioning) return;

            if (dragonInside && !princessInside && dragonInZone != null && dragonInZone.IsCarryingPrincess)
            {
                princessInZone = dragonInZone.CarriedPrincess;
                princessInside = true;
                EvaluateCompletion();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (isTransitioning) return;

            bool changed = false;
            if (other.GetComponentInParent<PrincessController>() != null && princessInside)
            {
                princessInside = false;
                princessInZone = null;
                changed = true;
            }

            if (other.GetComponentInParent<DragonController>() != null && dragonInside)
            {
                dragonInside = false;
                dragonInZone = null;
                changed = true;
            }

            if (changed)
            {
                UpdateVisuals(princessInside, dragonInside);
                OnExitProgressChanged?.Invoke(princessInside, dragonInside);
            }
        }

        private void EvaluateCompletion()
        {
            bool effectivePrincess = princessInside || (dragonInZone != null && dragonInZone.IsCarryingPrincess);
            UpdateVisuals(effectivePrincess, dragonInside);
            OnExitProgressChanged?.Invoke(effectivePrincess, dragonInside);

            if (effectivePrincess && dragonInside)
            {
                StartCoroutine(CompleteLevelRoutine());
            }
        }

        private void UpdateVisuals(bool pReady, bool dReady)
        {
            Color target = (pReady && dReady) ? readyColor : ((pReady || dReady) ? partialColor : idleColor);
            if (portalRenderer != null) portalRenderer.color = target;

            if (portalLight != null)
            {
                portalLight.color = target;
                portalLight.intensity = (pReady && dReady) ? 2.2f : ((pReady || dReady) ? 1.4f : 0.95f);
            }
        }

        private IEnumerator CompleteLevelRoutine()
        {
            isTransitioning = true;
            OnLevelCompleted?.Invoke();

            PrincessController p = princessInZone != null ? princessInZone : FindFirstObjectByType<PrincessController>();
            DragonController d = dragonInZone != null ? dragonInZone : FindFirstObjectByType<DragonController>();

            if (d != null && d.IsCarryingPrincess)
            {
                d.StopCarry();
            }

            if (p != null)
            {
                p.SetInputLock(10f);
                if (p.Rb != null) p.Rb.simulated = false;
            }

            if (d != null)
            {
                d.SetControlActive(false);
                if (d.Rb != null) d.Rb.simulated = false;
            }

            Vector3 pStartPos = p != null ? p.transform.position : transform.position;
            Vector3 dStartPos = d != null ? d.transform.position : transform.position;
            Vector3 pStartScale = p != null ? p.transform.localScale : Vector3.one;
            Vector3 dStartScale = d != null ? d.transform.localScale : Vector3.one;
            Vector3 vortexCenter = transform.position + new Vector3(0f, -0.05f, 0f);

            SpriteRenderer[] pRenderers = p != null ? p.GetComponentsInChildren<SpriteRenderer>(true) : System.Array.Empty<SpriteRenderer>();
            SpriteRenderer[] dRenderers = d != null ? d.GetComponentsInChildren<SpriteRenderer>(true) : System.Array.Empty<SpriteRenderer>();

            float duration = usePortalVortexEffect ? pullDuration : 0.65f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 2.2f);
                float alpha = 1f - Mathf.Clamp01((t - 0.15f) / 0.85f);

                if (p != null)
                {
                    if (usePortalVortexEffect)
                    {
                        Vector3 swirlOffset = new Vector3(Mathf.Sin(t * 9f), Mathf.Cos(t * 9f), 0f) * (0.22f * (1f - t));
                        p.transform.position = Vector3.Lerp(pStartPos, vortexCenter, ease) + swirlOffset;
                        p.transform.localScale = Vector3.Lerp(pStartScale, pStartScale * 0.12f, ease);
                        p.transform.Rotate(0f, 0f, 240f * Time.deltaTime);
                    }
                    else
                    {
                        Vector3 doorWalkTarget = new Vector3(transform.position.x, pStartPos.y, pStartPos.z);
                        p.transform.position = Vector3.Lerp(pStartPos, doorWalkTarget, ease);
                    }
                    SetRenderersAlpha(pRenderers, alpha);
                }

                if (d != null)
                {
                    if (usePortalVortexEffect)
                    {
                        Vector3 swirlOffset = new Vector3(Mathf.Cos(t * 9f), Mathf.Sin(t * 9f), 0f) * (0.22f * (1f - t));
                        d.transform.position = Vector3.Lerp(dStartPos, vortexCenter, ease) + swirlOffset;
                        d.transform.localScale = Vector3.Lerp(dStartScale, dStartScale * 0.12f, ease);
                        d.transform.Rotate(0f, 0f, -240f * Time.deltaTime);
                    }
                    else
                    {
                        Vector3 doorFlyTarget = new Vector3(transform.position.x, dStartPos.y, dStartPos.z);
                        d.transform.position = Vector3.Lerp(dStartPos, doorFlyTarget, ease);
                    }
                    SetRenderersAlpha(dRenderers, alpha);
                }

                if (portalLight != null)
                {
                    portalLight.intensity = Mathf.Lerp(2.2f, 3.8f, t);
                }

                yield return null;
            }

            string currentScene = SceneManager.GetActiveScene().name;
            bool unlockedNextIsland = GameProgressManager.MarkLevelCompleted(currentScene);
            LevelCompleteUI.Show(nextSceneName, unlockedNextIsland);
        }

        private static void SetRenderersAlpha(SpriteRenderer[] renderers, float alpha)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = renderers[i].color;
                c.a = alpha;
                renderers[i].color = c;
            }
        }
    }
}
