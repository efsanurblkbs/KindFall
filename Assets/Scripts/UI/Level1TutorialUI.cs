using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KindFall.Core;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KindFall.UI
{
    /// <summary>
    /// 1. Bölüm açılışında oyunculara temel kontrolleri tanıtan şık, koyu-altın öğretici girizgah paneli.
    /// TextMeshPro SDF ile her çözünürlükte keskin çizilir; oyuncular hareket etmeye başladıktan kısa süre
    /// sonra yumuşakça solar ve H tuşuyla tekrar açılıp kapatılabilir.
    /// </summary>
    public class Level1TutorialUI : MonoBehaviour
    {
        [Header("Görsel & Zamanlama")]
        [SerializeField] private Sprite plaqueSprite;
        [SerializeField] private TMP_FontAsset sdfFont;
        [SerializeField] private float autoFadeAfterMoveDelay = 3.2f;
        [SerializeField] private float maxAutoVisibleDuration = 10.5f;
        [SerializeField] private float fadeSpeed = 2.4f;

        private CanvasGroup canvasGroup;
        private KindFallFontProvider.LabelHandle titleLabel;
        private KindFallFontProvider.LabelHandle princessLabel;
        private KindFallFontProvider.LabelHandle dragonLabel;
        private KindFallFontProvider.LabelHandle hintLabel;

        private PrincessController princess;
        private DragonController dragon;
        private Vector3 princessStartPos;
        private Vector3 dragonStartPos;

        private float elapsed;
        private float movedElapsed;
        private bool hasMoved;
        private bool manuallyToggled;
        private bool targetVisible = true;

        private void Awake()
        {
            BuildBannerCanvas();
        }

        private void Start()
        {
            princess = FindFirstObjectByType<PrincessController>();
            dragon = FindFirstObjectByType<DragonController>();
            if (princess != null) princessStartPos = princess.transform.position;
            if (dragon != null) dragonStartPos = dragon.transform.position;
            RefreshLocalizedTexts();
        }

        private void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += RefreshLocalizedTexts;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= RefreshLocalizedTexts;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;

            if (WasToggleKeyPressed())
            {
                manuallyToggled = true;
                targetVisible = !targetVisible;
            }

            if (!manuallyToggled && targetVisible)
            {
                if (!hasMoved)
                {
                    bool pMoved = princess != null && Vector3.Distance(princess.transform.position, princessStartPos) > 1.2f;
                    bool dMoved = dragon != null && Vector3.Distance(dragon.transform.position, dragonStartPos) > 1.6f;
                    if (pMoved || dMoved) hasMoved = true;
                }

                if (hasMoved)
                {
                    movedElapsed += Time.deltaTime;
                    if (movedElapsed >= autoFadeAfterMoveDelay) targetVisible = false;
                }
                else if (elapsed >= maxAutoVisibleDuration)
                {
                    targetVisible = false;
                }
            }

            if (canvasGroup != null)
            {
                float targetAlpha = targetVisible ? 1f : 0f;
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, fadeSpeed * Time.deltaTime);
            }
        }

        private static bool WasToggleKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.hKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.H);
#endif
        }

        private void RefreshLocalizedTexts()
        {
            if (titleLabel.IsValid) titleLabel.SetText(LocalizationManager.Get("tut_welcome_title"));
            if (princessLabel.IsValid) princessLabel.SetText(LocalizationManager.Get("tut_welcome_princess"));
            if (dragonLabel.IsValid) dragonLabel.SetText(LocalizationManager.Get("tut_welcome_dragon"));
            if (hintLabel.IsValid) hintLabel.SetText(LocalizationManager.Get("tut_welcome_hint"));
        }

        private void BuildBannerCanvas()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject card = new GameObject("TutorialWelcomeBanner");
            card.transform.SetParent(transform, false);
            RectTransform rt = card.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 24f);
            rt.sizeDelta = new Vector2(1260f, 206f);

            canvasGroup = card.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            Image bg = card.AddComponent<Image>();
            bg.raycastTarget = false;
            if (plaqueSprite != null)
            {
                bg.sprite = plaqueSprite;
                bg.type = Image.Type.Sliced;
                bg.color = new Color(1f, 1f, 1f, 0.95f);
            }
            else
            {
                bg.color = new Color(0.05f, 0.07f, 0.11f, 0.92f);
                Outline border = card.AddComponent<Outline>();
                border.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.85f);
                border.effectDistance = new Vector2(2f, -2f);
            }

            titleLabel = KindFallFontProvider.CreateCrispLabel(
                card.transform, "Title", "", 28f, bold: true,
                new Color(0.99f, 0.88f, 0.52f, 1f), new Vector2(0f, 64f), new Vector2(1180f, 38f),
                sdfFont, characterSpacing: 2.5f, allowAutoShrink: true, minAutoSize: 20f);

            princessLabel = KindFallFontProvider.CreateCrispLabel(
                card.transform, "PrincessLine", "", 23f, bold: true,
                new Color(0.96f, 0.96f, 1f, 1f), new Vector2(0f, 18f), new Vector2(1180f, 34f),
                sdfFont, characterSpacing: 0.4f, allowAutoShrink: true, minAutoSize: 17f);

            dragonLabel = KindFallFontProvider.CreateCrispLabel(
                card.transform, "DragonLine", "", 23f, bold: true,
                new Color(1f, 0.94f, 0.84f, 1f), new Vector2(0f, -22f), new Vector2(1180f, 34f),
                sdfFont, characterSpacing: 0.4f, allowAutoShrink: true, minAutoSize: 17f);

            hintLabel = KindFallFontProvider.CreateCrispLabel(
                card.transform, "Hint", "", 20f, bold: true,
                new Color(0.82f, 0.86f, 0.94f, 0.96f), new Vector2(0f, -64f), new Vector2(1180f, 32f),
                sdfFont, characterSpacing: 0.4f, allowAutoShrink: true, minAutoSize: 15f);
        }
    }
}
