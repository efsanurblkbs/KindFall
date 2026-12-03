using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KindFall.Core;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;

namespace KindFall.UI
{
    /// <summary>
    /// Oyun dünyasında engellerin üzerinde havada süzülen, oyuncular yaklaştıkça parlayan
    /// koyu-altın öğretici tuş rehberi (W Zıpla, S Eğil, L Taşı, Enter Ateş vb.).
    /// Bulanık WorldSpace Canvas yerine ScreenSpaceOverlay + TextMeshPro SDF ile dünya
    /// koordinatını piksel-keskin takip eder.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class TutorialPromptZone : MonoBehaviour
    {
        [Header("Yerelleştirme Anahtarları")]
        [SerializeField] private string keyLocalizationId = "tut_jump_key";
        [SerializeField] private string descLocalizationId = "tut_jump_desc";

        [Header("Görünüm & Mesafe")]
        [SerializeField] private Sprite plaqueSprite;
        [SerializeField] private Sprite keyBadgeSprite;
        [SerializeField] private TMP_FontAsset sdfFont;
        [SerializeField] private float triggerRadius = 4.2f;
        [SerializeField] private float bobAmplitude = 0.06f;
        [SerializeField] private float bobSpeed = 2.4f;
        [SerializeField] private bool alwaysDimlyVisible = true;

        private static RectTransform sharedOverlayCanvasRect;

        private RectTransform cardRect;
        private CanvasGroup canvasGroup;
        private KindFallFontProvider.LabelHandle keyLabel;
        private KindFallFontProvider.LabelHandle descLabel;
        private Vector3 basePosition;
        private Transform princessTr;
        private Transform dragonTr;
        private Camera mainCamera;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            sharedOverlayCanvasRect = null;
        }

        private void Awake()
        {
            basePosition = transform.position;
            BuildOverlaySign();
        }

        private void Start()
        {
            mainCamera = Camera.main;
            PrincessController p = FindFirstObjectByType<PrincessController>();
            if (p != null) princessTr = p.transform;
            DragonController d = FindFirstObjectByType<DragonController>();
            if (d != null) dragonTr = d.transform;
            RefreshTexts();
        }

        private void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += RefreshTexts;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= RefreshTexts;
            if (cardRect != null) cardRect.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (cardRect != null) Destroy(cardRect.gameObject);
        }

        private void LateUpdate()
        {
            if (cardRect == null || sharedOverlayCanvasRect == null) return;

            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            float yOff = Mathf.Sin(Time.time * bobSpeed + basePosition.x) * bobAmplitude;
            Vector3 worldPos = basePosition + new Vector3(0f, yOff, 0f);

            Vector3 vp = mainCamera.WorldToViewportPoint(worldPos);
            bool inFrontAndVisible = vp.z > 0f && vp.x > -0.02f && vp.x < 1.02f && vp.y > -0.02f && vp.y < 1.02f;

            if (!inFrontAndVisible)
            {
                if (cardRect.gameObject.activeSelf) cardRect.gameObject.SetActive(false);
                return;
            }

            if (!cardRect.gameObject.activeSelf) cardRect.gameObject.SetActive(true);

            Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(sharedOverlayCanvasRect, screenPos, null, out Vector2 localPos))
            {
                cardRect.anchoredPosition = localPos;
            }

            // Ekran kenarlarına yaklaşan tabelaları keskin kesilme olmadan yumuşakça gizle
            float edgeFadeX = Mathf.Min(Mathf.InverseLerp(0.02f, 0.13f, vp.x), Mathf.InverseLerp(0.98f, 0.87f, vp.x));
            float edgeFadeY = Mathf.Min(Mathf.InverseLerp(0.02f, 0.12f, vp.y), Mathf.InverseLerp(0.98f, 0.88f, vp.y));
            float edgeAlpha = Mathf.Clamp01(Mathf.Min(edgeFadeX, edgeFadeY));

            float minDist = float.MaxValue;
            if (princessTr != null) minDist = Mathf.Min(minDist, Vector2.Distance(basePosition, princessTr.position));
            if (dragonTr != null) minDist = Mathf.Min(minDist, Vector2.Distance(basePosition, dragonTr.position));

            float proximityAlpha = minDist <= triggerRadius ? 1f : (alwaysDimlyVisible ? 0.50f : 0f);
            float targetAlpha = proximityAlpha * edgeAlpha;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, 4.0f * Time.deltaTime);
            }
        }

        private void RefreshTexts()
        {
            if (keyLabel.IsValid) keyLabel.SetText(LocalizationManager.Get(keyLocalizationId));
            if (descLabel.IsValid) descLabel.SetText(LocalizationManager.Get(descLocalizationId));
        }

        private static RectTransform EnsureSharedOverlayCanvas()
        {
            if (sharedOverlayCanvasRect != null) return sharedOverlayCanvasRect;

            GameObject canvasObj = new GameObject("TutorialSignsOverlayCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            sharedOverlayCanvasRect = canvasObj.GetComponent<RectTransform>();
            return sharedOverlayCanvasRect;
        }

        private void BuildOverlaySign()
        {
            RectTransform root = EnsureSharedOverlayCanvas();

            GameObject cardObj = new GameObject($"{gameObject.name}_Card");
            cardObj.transform.SetParent(root, false);

            cardRect = cardObj.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(416f, 126f);

            canvasGroup = cardObj.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            // Arka plaka (9-slice gotik altın çerçeve)
            Image bgImg = cardObj.AddComponent<Image>();
            bgImg.raycastTarget = false;
            if (plaqueSprite != null)
            {
                bgImg.sprite = plaqueSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = new Color(1f, 1f, 1f, 0.95f);
            }
            else
            {
                bgImg.color = new Color(0.05f, 0.07f, 0.11f, 0.92f);
                Outline frame = cardObj.AddComponent<Outline>();
                frame.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.85f);
                frame.effectDistance = new Vector2(2f, -2f);
            }

            // Üst altın tuş rozeti
            GameObject keyBadge = new GameObject("KeyBadge");
            keyBadge.transform.SetParent(cardObj.transform, false);
            RectTransform kbRt = keyBadge.AddComponent<RectTransform>();
            kbRt.anchorMin = new Vector2(0.5f, 0.5f);
            kbRt.anchorMax = new Vector2(0.5f, 0.5f);
            kbRt.pivot = new Vector2(0.5f, 0.5f);
            kbRt.anchoredPosition = new Vector2(0f, 24f);
            kbRt.sizeDelta = new Vector2(292f, 44f);

            Image kbImg = keyBadge.AddComponent<Image>();
            kbImg.raycastTarget = false;
            if (keyBadgeSprite != null)
            {
                kbImg.sprite = keyBadgeSprite;
                kbImg.color = Color.white;
            }
            else
            {
                kbImg.color = new Color(0.16f, 0.14f, 0.10f, 0.96f);
                Outline kbOut = keyBadge.AddComponent<Outline>();
                kbOut.effectColor = new Color(0.95f, 0.78f, 0.34f, 0.95f);
                kbOut.effectDistance = new Vector2(1.5f, -1.5f);
            }

            keyLabel = KindFallFontProvider.CreateCrispLabel(
                keyBadge.transform, "KeyLabel", "", 23f, bold: true,
                new Color(1f, 0.92f, 0.62f, 1f), Vector2.zero, new Vector2(272f, 40f),
                sdfFont, characterSpacing: 1.0f, allowAutoShrink: true, minAutoSize: 16f);

            // Alt açıklama metni
            descLabel = KindFallFontProvider.CreateCrispLabel(
                cardObj.transform, "DescLabel", "", 20f, bold: true,
                new Color(0.96f, 0.97f, 1f, 1f), new Vector2(0f, -29f), new Vector2(384f, 36f),
                sdfFont, characterSpacing: 0.4f, allowAutoShrink: true, minAutoSize: 15f);
        }
    }
}
