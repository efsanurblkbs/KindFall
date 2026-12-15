using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KindFall.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KindFall.UI
{
    /// <summary>
    /// KindFall karanlık-fantastik gotik temasına ve LevelCompleteUI ekranına birebir uyumlu,
    /// sade Ölüm / Yenilgi ekranı. Tekrar Oyna, Dünya Haritası ve Ana Menü seçenekleri sunar.
    /// </summary>
    public class GameOverUI : MonoBehaviour
    {
        private const string UiResourceFolder = "UI/Victory/";
        private const int EmberCount = 22;

        private static GameOverUI activeInstance;

        /// <summary>
        /// Ölüm ekranı şu anda ekranda mı?
        /// </summary>
        public static bool IsShowing => activeInstance != null;

        private struct AshEmber
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Position;
            public float SpeedY;
            public float DriftAmp;
            public float DriftFreq;
            public float Phase;
            public float BaseAlpha;
        }

        private string currentSceneName;
        private bool fallenIsDragon;
        private bool hasWorldMap;
        private bool hasStartMenu;

        private CanvasGroup backdropGroup;
        private CanvasGroup cardGroup;
        private RectTransform cardRect;
        private RectTransform crestRect;
        private Image crestAuraImage;
        private Image backdropGlowImage;

        private KindFallFontProvider.LabelHandle titleLabel;
        private KindFallFontProvider.LabelHandle subtitleLabel;
        private KindFallFontProvider.LabelHandle replayBtnLabel;
        private KindFallFontProvider.LabelHandle worldMapBtnLabel;
        private KindFallFontProvider.LabelHandle startMenuBtnLabel;

        private readonly List<AshEmber> embers = new List<AshEmber>(EmberCount);
        private float openElapsed;
        private bool isTransitioningOut;
        private float previousTimeScale = 1f;

        private Sprite panelFrameSprite;
        private Sprite defeatCrestSprite;
        private Sprite defeatDividerSprite;
        private Sprite primaryBtnSprite;
        private Sprite secondaryBtnSprite;
        private Sprite auraGlowSprite;
        private TMP_FontAsset sdfFont;

        /// <summary>
        /// Bölümde Prenses veya Ejderha öldüğünde ölüm ekranını gösterir ve arka planı duraklatır.
        /// </summary>
        public static void Show(bool fallenIsDragon)
        {
            if (activeInstance != null) return;

            EnsureEventSystem();

            GameObject root = new GameObject("GameOverUI");
            activeInstance = root.AddComponent<GameOverUI>();
            activeInstance.BuildAndDisplay(fallenIsDragon);
        }

        private void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += RefreshTexts;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= RefreshTexts;
        }

        private void OnDestroy()
        {
            RestoreTimeScale();
            if (activeInstance == this) activeInstance = null;
        }

        private void RestoreTimeScale()
        {
            if (Time.timeScale == 0f)
            {
                Time.timeScale = previousTimeScale > 0.01f ? previousTimeScale : 1f;
            }
        }

        private void LoadThemeAssets()
        {
            panelFrameSprite = Resources.Load<Sprite>(UiResourceFolder + "VictoryPanelFrame");
            defeatCrestSprite = Resources.Load<Sprite>(UiResourceFolder + "DefeatCrest");
            defeatDividerSprite = Resources.Load<Sprite>(UiResourceFolder + "DefeatDivider");
            primaryBtnSprite = Resources.Load<Sprite>(UiResourceFolder + "VictoryBtnPrimary");
            secondaryBtnSprite = Resources.Load<Sprite>(UiResourceFolder + "VictoryBtnSecondary");
            auraGlowSprite = Resources.Load<Sprite>(UiResourceFolder + "VictoryAuraGlow");

            KindFallHudTheme hudTheme = Resources.Load<KindFallHudTheme>(KindFallHudTheme.ResourceName);
            if (hudTheme != null) sdfFont = hudTheme.sdfFont;
            if (sdfFont == null) sdfFont = KindFallFontProvider.GetSdfFont();
        }

        private void BuildAndDisplay(bool dragonFell)
        {
            LoadThemeAssets();

            previousTimeScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            currentSceneName = SceneManager.GetActiveScene().name;
            fallenIsDragon = dragonFell;
            hasWorldMap = GameProgressManager.SceneExistsInBuild("MainMenu");
            hasStartMenu = GameProgressManager.SceneExistsInBuild("StartMenu");

            // 1. Canvas
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 210;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            // 2. Kızıl-Karanlık Gece Perdesi + Kor Parçacıkları
            GameObject backdropObj = CreatePanel("CrimsonBackdrop", transform, new Color(0.035f, 0.015f, 0.025f, 0.88f));
            StretchFull(backdropObj.GetComponent<RectTransform>());
            backdropGroup = backdropObj.AddComponent<CanvasGroup>();
            backdropGroup.alpha = 0f;

            GameObject bgGlowObj = new GameObject("CrimsonHalo");
            bgGlowObj.transform.SetParent(backdropObj.transform, false);
            RectTransform bgGlowRt = bgGlowObj.AddComponent<RectTransform>();
            bgGlowRt.anchorMin = new Vector2(0.5f, 0.5f);
            bgGlowRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgGlowRt.anchoredPosition = new Vector2(0f, 10f);
            bgGlowRt.sizeDelta = new Vector2(1260f, 840f);
            backdropGlowImage = bgGlowObj.AddComponent<Image>();
            backdropGlowImage.raycastTarget = false;
            backdropGlowImage.sprite = auraGlowSprite;
            backdropGlowImage.color = new Color(0.56f, 0.10f, 0.16f, 0.30f);

            SpawnEmberParticles(backdropObj.transform);

            // 3. Ana Gotik Obsidyen-Altın Tablet (800 x 510)
            GameObject cardObj = new GameObject("DefeatGothicTablet");
            cardObj.transform.SetParent(backdropObj.transform, false);
            cardRect = cardObj.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2(0f, -24f);
            cardRect.sizeDelta = new Vector2(800f, 510f);
            cardRect.localScale = Vector3.one * 0.88f;

            cardGroup = cardObj.AddComponent<CanvasGroup>();
            cardGroup.alpha = 0f;

            Image cardImg = cardObj.AddComponent<Image>();
            cardImg.raycastTarget = true;
            if (panelFrameSprite != null)
            {
                cardImg.sprite = panelFrameSprite;
                cardImg.type = Image.Type.Sliced;
                cardImg.color = new Color(0.95f, 0.88f, 0.88f, 1f);
            }
            else
            {
                cardImg.color = new Color(0.07f, 0.05f, 0.08f, 0.97f);
                Outline fallbackBorder = cardObj.AddComponent<Outline>();
                fallbackBorder.effectColor = new Color(0.76f, 0.48f, 0.28f, 0.95f);
                fallbackBorder.effectDistance = new Vector2(3f, -3f);
            }

            // 4. Üstte Taşan Kırık Kalpli KindFall Arması + Kızıl Parıltı Halesi
            GameObject crestAuraObj = new GameObject("DefeatCrestAura");
            crestAuraObj.transform.SetParent(cardObj.transform, false);
            RectTransform caRt = crestAuraObj.AddComponent<RectTransform>();
            caRt.anchoredPosition = new Vector2(0f, 254f);
            caRt.sizeDelta = new Vector2(340f, 200f);
            crestAuraImage = crestAuraObj.AddComponent<Image>();
            crestAuraImage.raycastTarget = false;
            crestAuraImage.sprite = auraGlowSprite;
            crestAuraImage.color = new Color(0.92f, 0.22f, 0.30f, 0.36f);

            GameObject crestObj = new GameObject("KindFallDefeatCrest");
            crestObj.transform.SetParent(cardObj.transform, false);
            crestRect = crestObj.AddComponent<RectTransform>();
            crestRect.anchoredPosition = new Vector2(0f, 258f);
            crestRect.sizeDelta = new Vector2(280f, 144f);
            Image crestImg = crestObj.AddComponent<Image>();
            crestImg.raycastTarget = false;
            crestImg.preserveAspect = true;
            if (defeatCrestSprite != null)
            {
                crestImg.sprite = defeatCrestSprite;
                crestImg.color = Color.white;
            }
            else
            {
                crestImg.color = Color.clear;
            }

            // 5. Başlık, Kızıl Filigran Ayırıcı ve Kısa Durum Satırı
            titleLabel = KindFallFontProvider.CreateCrispLabel(
                cardObj.transform, "Title", "", 46f, bold: true,
                new Color(1f, 0.48f, 0.50f, 1f), new Vector2(0f, 134f), new Vector2(700f, 56f),
                sdfFont, characterSpacing: 3.4f, allowAutoShrink: true, minAutoSize: 32f);

            GameObject divObj = new GameObject("DefeatDivider");
            divObj.transform.SetParent(cardObj.transform, false);
            RectTransform divRt = divObj.AddComponent<RectTransform>();
            divRt.anchoredPosition = new Vector2(0f, 86f);
            divRt.sizeDelta = new Vector2(500f, 24f);
            Image divImg = divObj.AddComponent<Image>();
            divImg.raycastTarget = false;
            if (defeatDividerSprite != null)
            {
                divImg.sprite = defeatDividerSprite;
                divImg.preserveAspect = true;
                divImg.color = Color.white;
            }
            else
            {
                divImg.color = new Color(0.84f, 0.28f, 0.34f, 0.75f);
                divRt.sizeDelta = new Vector2(420f, 3f);
            }

            subtitleLabel = KindFallFontProvider.CreateCrispLabel(
                cardObj.transform, "FallenSubtitle", "", 22f, bold: true,
                new Color(0.88f, 0.88f, 0.94f, 0.95f), new Vector2(0f, 44f), new Vector2(680f, 34f),
                sdfFont, characterSpacing: 1.0f, allowAutoShrink: true, minAutoSize: 16f);

            // 7. Aksiyon Butonları: Tekrar Oyna (Ana), Dünya Haritası & Ana Menü (Yan Yana)
            CreateGothicButton(
                cardObj.transform, "ReplayButton", new Vector2(0f, -54f), new Vector2(540f, 74f),
                isPrimary: true, interactable: true, HandleReplayClicked,
                out replayBtnLabel, fontSize: 26f, letterSpacing: 2.2f);

            CreateGothicButton(
                cardObj.transform, "WorldMapButton", new Vector2(-139f, -150f), new Vector2(262f, 62f),
                isPrimary: false, interactable: hasWorldMap, HandleWorldMapClicked,
                out worldMapBtnLabel, fontSize: 20f, letterSpacing: 1.2f);

            CreateGothicButton(
                cardObj.transform, "StartMenuButton", new Vector2(139f, -150f), new Vector2(262f, 62f),
                isPrimary: false, interactable: hasStartMenu, HandleStartMenuClicked,
                out startMenuBtnLabel, fontSize: 20f, letterSpacing: 1.2f);

            RefreshTexts();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            openElapsed += dt;

            // Yumuşak giriş animasyonu (Time.timeScale = 0 iken bile akıcı çalışır)
            float backdropT = Mathf.Clamp01(openElapsed / 0.30f);
            if (backdropGroup != null) backdropGroup.alpha = backdropT;

            float cardT = Mathf.Clamp01((openElapsed - 0.06f) / 0.34f);
            float easeOut = 1f - Mathf.Pow(1f - cardT, 3f);
            if (cardGroup != null) cardGroup.alpha = easeOut;
            if (cardRect != null)
            {
                float s = Mathf.Lerp(0.88f, 1.0f, easeOut);
                cardRect.localScale = new Vector3(s, s, 1f);
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(openElapsed * 2.0f);
            if (crestAuraImage != null)
            {
                crestAuraImage.color = new Color(0.92f, 0.22f, 0.30f, Mathf.Lerp(0.24f, 0.44f, pulse));
            }
            if (backdropGlowImage != null)
            {
                backdropGlowImage.color = new Color(0.56f, 0.10f, 0.16f, Mathf.Lerp(0.22f, 0.34f, pulse));
            }
            if (crestRect != null)
            {
                float bob = Mathf.Sin(openElapsed * 1.5f) * 2.5f;
                crestRect.anchoredPosition = new Vector2(0f, 258f + bob);
            }

            UpdateEmbers(dt);

            if (!isTransitioningOut && openElapsed > 0.45f)
            {
                CheckKeyboardShortcuts();
            }
        }

        private void CheckKeyboardShortcuts()
        {
            bool replayPressed = false;
            bool escPressed = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                replayPressed = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame
                    || kb.spaceKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame;
                escPressed = kb.escapeKey.wasPressedThisFrame;
            }
#else
            replayPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.R);
            escPressed = Input.GetKeyDown(KeyCode.Escape);
#endif

            if (replayPressed) HandleReplayClicked();
            else if (escPressed && hasWorldMap) HandleWorldMapClicked();
        }

        private void RefreshTexts()
        {
            if (titleLabel.IsValid) titleLabel.SetText(LocalizationManager.Get("game_over_title"));

            if (subtitleLabel.IsValid)
            {
                string fallenText = LocalizationManager.Get(fallenIsDragon ? "dragon_fallen" : "princess_fallen");
                string levelTitle = GetReadableLevelTitle(currentSceneName);
                subtitleLabel.SetText(string.IsNullOrEmpty(levelTitle) ? fallenText : $"{fallenText}  •  {levelTitle}");
            }

            if (replayBtnLabel.IsValid) replayBtnLabel.SetText($"»   {LocalizationManager.Get("try_again")}");
            if (worldMapBtnLabel.IsValid) worldMapBtnLabel.SetText(LocalizationManager.Get("main_menu"));
            if (startMenuBtnLabel.IsValid) startMenuBtnLabel.SetText(LocalizationManager.Get("title_menu"));
        }

        private Button CreateGothicButton(
            Transform parent, string name, Vector2 pos, Vector2 sizeDelta,
            bool isPrimary, bool interactable, UnityEngine.Events.UnityAction onClick,
            out KindFallFontProvider.LabelHandle labelOut, float fontSize, float letterSpacing)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            Image img = obj.AddComponent<Image>();
            Sprite btnSprite = isPrimary ? primaryBtnSprite : secondaryBtnSprite;
            if (btnSprite != null)
            {
                img.sprite = btnSprite;
                img.type = Image.Type.Sliced;
                img.color = interactable ? Color.white : new Color(0.55f, 0.58f, 0.64f, 0.72f);
            }
            else
            {
                img.color = isPrimary
                    ? new Color(0.28f, 0.11f, 0.16f, 0.96f)
                    : new Color(0.12f, 0.14f, 0.20f, 0.96f);
                Outline o = obj.AddComponent<Outline>();
                o.effectColor = new Color(0.84f, 0.66f, 0.28f, interactable ? 0.90f : 0.40f);
                o.effectDistance = new Vector2(2f, -2f);
            }

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.interactable = interactable;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);

            VictoryButtonFx fx = obj.AddComponent<VictoryButtonFx>();
            fx.Initialize(img, interactable, isPrimary);

            Color labelColor = !interactable
                ? new Color(0.58f, 0.60f, 0.66f, 0.85f)
                : (isPrimary ? new Color(1f, 0.93f, 0.72f, 1f) : new Color(0.92f, 0.94f, 0.98f, 1f));

            labelOut = KindFallFontProvider.CreateCrispLabel(
                obj.transform, "Label", "", fontSize, bold: true,
                labelColor, Vector2.zero, new Vector2(sizeDelta.x - 56f, sizeDelta.y - 14f),
                sdfFont, characterSpacing: letterSpacing, allowAutoShrink: true, minAutoSize: 14f);

            return btn;
        }

        private void SpawnEmberParticles(Transform parent)
        {
            embers.Clear();
            for (int i = 0; i < EmberCount; i++)
            {
                GameObject moteObj = new GameObject($"AshEmber_{i}");
                moteObj.transform.SetParent(parent, false);
                RectTransform rt = moteObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);

                float sz = Random.Range(4f, 8f);
                rt.sizeDelta = new Vector2(sz, sz);
                rt.localRotation = Quaternion.Euler(0f, 0f, 45f);

                Image img = moteObj.AddComponent<Image>();
                img.raycastTarget = false;
                Color c = (i % 3 == 0)
                    ? new Color(0.96f, 0.28f, 0.34f, 1f)  // Kızıl kor
                    : (i % 3 == 1
                        ? new Color(1f, 0.56f, 0.24f, 1f) // Sönük alev
                        : new Color(0.72f, 0.68f, 0.76f, 1f)); // Kül parçacığı
                img.color = c;

                AshEmber mote = new AshEmber
                {
                    Rect = rt,
                    Image = img,
                    Position = new Vector2(Random.Range(-920f, 920f), Random.Range(-540f, 540f)),
                    SpeedY = Random.Range(-48f, -18f), // Ağır ağır süzülen kül/kor
                    DriftAmp = Random.Range(14f, 38f),
                    DriftFreq = Random.Range(0.6f, 1.5f),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    BaseAlpha = Random.Range(0.24f, 0.68f)
                };
                rt.anchoredPosition = mote.Position;
                embers.Add(mote);
            }
        }

        private void UpdateEmbers(float dt)
        {
            for (int i = 0; i < embers.Count; i++)
            {
                AshEmber m = embers[i];
                if (m.Rect == null || m.Image == null) continue;

                m.Position.y += m.SpeedY * dt;
                if (m.Position.y < -580f)
                {
                    m.Position.y = 580f;
                    m.Position.x = Random.Range(-920f, 920f);
                }

                float swayX = Mathf.Sin(openElapsed * m.DriftFreq + m.Phase) * m.DriftAmp;
                m.Rect.anchoredPosition = new Vector2(m.Position.x + swayX, m.Position.y);

                float twinkle = 0.55f + 0.45f * Mathf.Sin(openElapsed * 2.6f + m.Phase);
                Color c = m.Image.color;
                c.a = m.BaseAlpha * twinkle;
                m.Image.color = c;

                embers[i] = m;
            }
        }

        private void HandleReplayClicked()
        {
            if (isTransitioningOut) return;
            isTransitioningOut = true;
            RestoreTimeScale();
            SceneManager.LoadScene(currentSceneName);
        }

        private void HandleWorldMapClicked()
        {
            if (isTransitioningOut || !hasWorldMap) return;
            isTransitioningOut = true;
            RestoreTimeScale();
            SceneManager.LoadScene("MainMenu");
        }

        private void HandleStartMenuClicked()
        {
            if (isTransitioningOut || !hasStartMenu) return;
            isTransitioningOut = true;
            RestoreTimeScale();
            SceneManager.LoadScene("StartMenu");
        }

        private static string GetReadableLevelTitle(string sceneName)
        {
            if (GameProgressManager.TryParseSceneName(sceneName, out int island, out int level))
            {
                return GameProgressManager.GetLevelDisplayName(island, level);
            }
            return string.Empty;
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = color;
            return obj;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
