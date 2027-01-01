using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KindFall.Core;
using KindFall.Player.Common;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KindFall.UI
{
    /// <summary>
    /// KindFall karanlık-fantastik gotik temasına uygun, sade ve şık Bölüm Tamamlandı geçiş ekranı.
    /// TextMeshPro SDF tipografi, özel 9-slice gotik çerçeve/arma/buton görselleri, Prenses & Ejderha
    /// kalp/altın özet kartları ve yüzen kıvılcım parçacıkları içerir.
    /// </summary>
    public class LevelCompleteUI : MonoBehaviour
    {
        private const string VictoryResourceFolder = "UI/Victory/";
        private const int EmberCount = 24;

        private static LevelCompleteUI activeInstance;

        private struct EmberMote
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

        private string nextSceneName;
        private string currentSceneName;
        private bool unlockedNextIslandFlag;
        private bool hasNextScene;
        private bool hasMainMenu;

        private CanvasGroup backdropGroup;
        private CanvasGroup cardGroup;
        private RectTransform cardRect;
        private RectTransform crestRect;
        private Image crestAuraImage;
        private Image backdropGlowImage;

        private KindFallFontProvider.LabelHandle titleLabel;
        private KindFallFontProvider.LabelHandle subtitleLabel;
        private KindFallFontProvider.LabelHandle princessNameLabel;
        private KindFallFontProvider.LabelHandle dragonNameLabel;
        private KindFallFontProvider.LabelHandle nextBtnLabel;
        private KindFallFontProvider.LabelHandle replayBtnLabel;
        private KindFallFontProvider.LabelHandle menuBtnLabel;

        private readonly List<EmberMote> embers = new List<EmberMote>(EmberCount);
        private float openElapsed;
        private bool isTransitioningOut;

        private Sprite panelFrameSprite;
        private Sprite crestSprite;
        private Sprite dividerSprite;
        private Sprite primaryBtnSprite;
        private Sprite secondaryBtnSprite;
        private Sprite statBoxSprite;
        private Sprite auraGlowSprite;
        private Sprite heartFullSprite;
        private Sprite heartEmptySprite;
        private Sprite coinSprite;
        private TMP_FontAsset sdfFont;

        /// <summary>
        /// Bölüm sonu geçiş ekranını gösterir; sahnede yoksa dinamik olarak kurar.
        /// </summary>
        public static void Show(string nextScene, bool unlockedNextIsland)
        {
            if (activeInstance != null)
            {
                Destroy(activeInstance.gameObject);
            }

            EnsureEventSystem();

            GameObject root = new GameObject("LevelCompleteUI");
            activeInstance = root.AddComponent<LevelCompleteUI>();
            activeInstance.BuildAndDisplay(nextScene, unlockedNextIsland);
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
            if (activeInstance == this) activeInstance = null;
        }

        private void LoadThemeAssets()
        {
            panelFrameSprite = Resources.Load<Sprite>(VictoryResourceFolder + "VictoryPanelFrame");
            crestSprite = Resources.Load<Sprite>(VictoryResourceFolder + "VictoryCrest");
            dividerSprite = Resources.Load<Sprite>(VictoryResourceFolder + "VictoryDivider");
            primaryBtnSprite = Resources.Load<Sprite>(VictoryResourceFolder + "VictoryBtnPrimary");
            secondaryBtnSprite = Resources.Load<Sprite>(VictoryResourceFolder + "VictoryBtnSecondary");
            statBoxSprite = Resources.Load<Sprite>(VictoryResourceFolder + "VictoryStatBox");
            auraGlowSprite = Resources.Load<Sprite>(VictoryResourceFolder + "VictoryAuraGlow");

            KindFallHudTheme hudTheme = Resources.Load<KindFallHudTheme>(KindFallHudTheme.ResourceName);
            if (hudTheme != null)
            {
                heartFullSprite = hudTheme.heartFullSprite;
                heartEmptySprite = hudTheme.heartEmptySprite;
                coinSprite = hudTheme.coinSprite;
                sdfFont = hudTheme.sdfFont;
            }

            if (sdfFont == null)
            {
                sdfFont = KindFallFontProvider.GetSdfFont();
            }
        }

        private void BuildAndDisplay(string nextScene, bool unlockedNextIsland)
        {
            LoadThemeAssets();

            currentSceneName = SceneManager.GetActiveScene().name;
            nextSceneName = nextScene;
            unlockedNextIslandFlag = unlockedNextIsland;
            hasNextScene = GameProgressManager.SceneExistsInBuild(nextSceneName);
            hasMainMenu = GameProgressManager.SceneExistsInBuild("MainMenu");

            // Oyuncuların kalan can ve altın bilgilerini anlık olarak oku
            int pHearts = 3, pMaxHearts = 3;
            int dHearts = 3, dMaxHearts = 3;
            PrincessController princess = FindFirstObjectByType<PrincessController>();
            if (princess != null && princess.TryGetComponent(out PlayerHealth pHealth))
            {
                pHearts = pHealth.CurrentHearts;
                pMaxHearts = pHealth.MaxHearts;
            }

            DragonController dragon = FindFirstObjectByType<DragonController>();
            if (dragon != null && dragon.TryGetComponent(out PlayerHealth dHealth))
            {
                dHearts = dHealth.CurrentHearts;
                dMaxHearts = dHealth.MaxHearts;
            }

            int pCoins = GameProgressManager.GetCoins(isDragon: false);
            int dCoins = GameProgressManager.GetCoins(isDragon: true);

            // 1. Canvas
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            // 2. Karanlık Ay Işığı Perdesi + Yüzen Kıvılcımlar
            GameObject backdropObj = CreatePanel("TwilightBackdrop", transform, new Color(0.025f, 0.035f, 0.065f, 0.86f));
            StretchFull(backdropObj.GetComponent<RectTransform>());
            backdropGroup = backdropObj.AddComponent<CanvasGroup>();
            backdropGroup.alpha = 0f;

            GameObject bgGlowObj = new GameObject("MoonlightHalo");
            bgGlowObj.transform.SetParent(backdropObj.transform, false);
            RectTransform bgGlowRt = bgGlowObj.AddComponent<RectTransform>();
            bgGlowRt.anchorMin = new Vector2(0.5f, 0.5f);
            bgGlowRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgGlowRt.anchoredPosition = new Vector2(0f, 20f);
            bgGlowRt.sizeDelta = new Vector2(1340f, 880f);
            backdropGlowImage = bgGlowObj.AddComponent<Image>();
            backdropGlowImage.raycastTarget = false;
            backdropGlowImage.sprite = auraGlowSprite;
            backdropGlowImage.color = new Color(0.16f, 0.44f, 0.48f, 0.28f);

            SpawnEmberParticles(backdropObj.transform);

            // 3. Ana Gotik Obsidyen-Altın Tablet (860 x 610 — sade ve dengeli)
            GameObject cardObj = new GameObject("VictoryGothicTablet");
            cardObj.transform.SetParent(backdropObj.transform, false);
            cardRect = cardObj.AddComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = new Vector2(0f, -22f);
            cardRect.sizeDelta = new Vector2(860f, 610f);
            cardRect.localScale = Vector3.one * 0.88f;

            cardGroup = cardObj.AddComponent<CanvasGroup>();
            cardGroup.alpha = 0f;

            Image cardImg = cardObj.AddComponent<Image>();
            cardImg.raycastTarget = true;
            if (panelFrameSprite != null)
            {
                cardImg.sprite = panelFrameSprite;
                cardImg.type = Image.Type.Sliced;
                cardImg.color = Color.white;
            }
            else
            {
                cardImg.color = new Color(0.06f, 0.08f, 0.13f, 0.97f);
                Outline fallbackBorder = cardObj.AddComponent<Outline>();
                fallbackBorder.effectColor = new Color(0.84f, 0.66f, 0.28f, 0.95f);
                fallbackBorder.effectDistance = new Vector2(3f, -3f);
            }

            // 4. Üstte Taşan KindFall Zafer Arması + Altın Parıltı Halesi
            GameObject crestAuraObj = new GameObject("CrestAura");
            crestAuraObj.transform.SetParent(cardObj.transform, false);
            RectTransform caRt = crestAuraObj.AddComponent<RectTransform>();
            caRt.anchoredPosition = new Vector2(0f, 304f);
            caRt.sizeDelta = new Vector2(350f, 210f);
            crestAuraImage = crestAuraObj.AddComponent<Image>();
            crestAuraImage.raycastTarget = false;
            crestAuraImage.sprite = auraGlowSprite;
            crestAuraImage.color = new Color(0.98f, 0.78f, 0.30f, 0.34f);

            GameObject crestObj = new GameObject("KindFallVictoryCrest");
            crestObj.transform.SetParent(cardObj.transform, false);
            crestRect = crestObj.AddComponent<RectTransform>();
            crestRect.anchoredPosition = new Vector2(0f, 308f);
            crestRect.sizeDelta = new Vector2(280f, 144f);
            Image crestImg = crestObj.AddComponent<Image>();
            crestImg.raycastTarget = false;
            crestImg.preserveAspect = true;
            if (crestSprite != null)
            {
                crestImg.sprite = crestSprite;
                crestImg.color = Color.white;
            }
            else
            {
                crestImg.color = Color.clear;
            }

            // 5. Sade Başlık & Filigran Ayırıcı
            titleLabel = KindFallFontProvider.CreateCrispLabel(
                cardObj.transform, "Title", "", 44f, bold: true,
                new Color(1f, 0.91f, 0.58f, 1f), new Vector2(0f, 190f), new Vector2(760f, 54f),
                sdfFont, characterSpacing: 2.6f, allowAutoShrink: true, minAutoSize: 30f);

            GameObject divObj = new GameObject("OrnateDivider");
            divObj.transform.SetParent(cardObj.transform, false);
            RectTransform divRt = divObj.AddComponent<RectTransform>();
            divRt.anchoredPosition = new Vector2(0f, 146f);
            divRt.sizeDelta = new Vector2(520f, 24f);
            Image divImg = divObj.AddComponent<Image>();
            divImg.raycastTarget = false;
            if (dividerSprite != null)
            {
                divImg.sprite = dividerSprite;
                divImg.preserveAspect = true;
                divImg.color = Color.white;
            }
            else
            {
                divImg.color = new Color(0.84f, 0.66f, 0.28f, 0.7f);
                divRt.sizeDelta = new Vector2(440f, 3f);
            }

            // Yalnızca gerçek bölüm adı (veya yeni kara parçası kilidi açıldıysa o bildirim)
            Color subColor = unlockedNextIslandFlag
                ? new Color(0.42f, 0.96f, 0.74f, 1f)
                : new Color(0.88f, 0.92f, 0.97f, 0.96f);
            subtitleLabel = KindFallFontProvider.CreateCrispLabel(
                cardObj.transform, "LevelSubtitle", "", 21f, bold: true,
                subColor, new Vector2(0f, 108f), new Vector2(740f, 34f),
                sdfFont, characterSpacing: 0.9f, allowAutoShrink: true, minAutoSize: 16f);

            // 7. İkili Kahraman Özet Kartları (Prenses & Yavru Ejderha)
            princessNameLabel = CreateHeroSummaryCard(
                cardObj.transform, "PrincessSummaryCard", new Vector2(-192f, 16f),
                new Color(0.86f, 0.78f, 1f, 1f), pHearts, pMaxHearts, pCoins);

            dragonNameLabel = CreateHeroSummaryCard(
                cardObj.transform, "DragonSummaryCard", new Vector2(192f, 16f),
                new Color(1f, 0.78f, 0.40f, 1f), dHearts, dMaxHearts, dCoins);

            // 8. Ana ve İkincil Gotik Aksiyon Butonları
            CreateGothicButton(
                cardObj.transform, "NextLevelButton", new Vector2(0f, -112f), new Vector2(556f, 74f),
                isPrimary: true, interactable: hasNextScene, HandleNextClicked,
                out nextBtnLabel, fontSize: 26f, letterSpacing: 2.2f);

            CreateGothicButton(
                cardObj.transform, "ReplayButton", new Vector2(-143f, -204f), new Vector2(270f, 62f),
                isPrimary: false, interactable: true, HandleReplayClicked,
                out replayBtnLabel, fontSize: 20f, letterSpacing: 1.2f);

            CreateGothicButton(
                cardObj.transform, "WorldMapButton", new Vector2(143f, -204f), new Vector2(270f, 62f),
                isPrimary: false, interactable: hasMainMenu, HandleMainMenuClicked,
                out menuBtnLabel, fontSize: 20f, letterSpacing: 1.2f);

            RefreshTexts();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            openElapsed += dt;

            // Yumuşak sinematik açılış animasyonu
            float backdropT = Mathf.Clamp01(openElapsed / 0.30f);
            if (backdropGroup != null) backdropGroup.alpha = backdropT;

            float cardT = Mathf.Clamp01((openElapsed - 0.06f) / 0.36f);
            float easeOut = 1f - Mathf.Pow(1f - cardT, 3f);
            if (cardGroup != null) cardGroup.alpha = easeOut;
            if (cardRect != null)
            {
                float s = Mathf.Lerp(0.88f, 1.0f, easeOut);
                cardRect.localScale = new Vector3(s, s, 1f);
            }

            // Arma ve ay ışığı halesi için zarif nefes alan parıltı
            float pulse = 0.5f + 0.5f * Mathf.Sin(openElapsed * 2.2f);
            if (crestAuraImage != null)
            {
                crestAuraImage.color = new Color(0.98f, 0.78f, 0.30f, Mathf.Lerp(0.24f, 0.44f, pulse));
            }
            if (backdropGlowImage != null)
            {
                backdropGlowImage.color = new Color(0.16f, 0.46f, 0.48f, Mathf.Lerp(0.22f, 0.34f, pulse));
            }
            if (crestRect != null)
            {
                float crestBob = Mathf.Sin(openElapsed * 1.8f) * 3.0f;
                crestRect.anchoredPosition = new Vector2(0f, 308f + crestBob);
            }

            UpdateEmbers(dt);

            if (!isTransitioningOut && openElapsed > 0.45f)
            {
                CheckKeyboardShortcuts();
            }
        }

        private void CheckKeyboardShortcuts()
        {
            bool enterPressed = false;
            bool replayPressed = false;
            bool escPressed = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                enterPressed = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
                replayPressed = kb.rKey.wasPressedThisFrame;
                escPressed = kb.escapeKey.wasPressedThisFrame;
            }
#else
            enterPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
            replayPressed = Input.GetKeyDown(KeyCode.R);
            escPressed = Input.GetKeyDown(KeyCode.Escape);
#endif

            if (enterPressed && hasNextScene) HandleNextClicked();
            else if (replayPressed) HandleReplayClicked();
            else if (escPressed && hasMainMenu) HandleMainMenuClicked();
        }

        private void RefreshTexts()
        {
            if (titleLabel.IsValid) titleLabel.SetText(LocalizationManager.Get("level_complete"));

            if (subtitleLabel.IsValid)
            {
                string sub = unlockedNextIslandFlag
                    ? LocalizationManager.Get("next_island_unlocked")
                    : GetReadableLevelTitle(currentSceneName);
                subtitleLabel.SetText(sub);
            }

            if (princessNameLabel.IsValid) princessNameLabel.SetText(LocalizationManager.Get("princess"));
            if (dragonNameLabel.IsValid) dragonNameLabel.SetText(LocalizationManager.Get("dragon"));

            if (nextBtnLabel.IsValid)
            {
                string lbl = hasNextScene ? LocalizationManager.Get("next_level") : LocalizationManager.Get("next_level_soon");
                nextBtnLabel.SetText(hasNextScene ? $"»   {lbl}" : lbl);
            }

            if (replayBtnLabel.IsValid) replayBtnLabel.SetText(LocalizationManager.Get("replay_level"));
            if (menuBtnLabel.IsValid) menuBtnLabel.SetText(LocalizationManager.Get("main_menu"));
        }

        private KindFallFontProvider.LabelHandle CreateHeroSummaryCard(
            Transform parent, string name, Vector2 anchoredPos, Color nameColor,
            int currentHearts, int maxHearts, int coins)
        {
            GameObject boxObj = new GameObject(name);
            boxObj.transform.SetParent(parent, false);
            RectTransform rt = boxObj.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(366f, 114f);

            Image bg = boxObj.AddComponent<Image>();
            bg.raycastTarget = false;
            if (statBoxSprite != null)
            {
                bg.sprite = statBoxSprite;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }
            else
            {
                bg.color = new Color(0.05f, 0.07f, 0.11f, 0.92f);
                Outline o = boxObj.AddComponent<Outline>();
                o.effectColor = new Color(0.68f, 0.54f, 0.28f, 0.75f);
                o.effectDistance = new Vector2(2f, -2f);
            }

            // Karakter Adı (Sol Üst)
            KindFallFontProvider.LabelHandle nameLbl = KindFallFontProvider.CreateCrispLabel(
                boxObj.transform, "HeroName", "", 19f, bold: true,
                nameColor, new Vector2(22f, -14f), new Vector2(180f, 26f),
                sdfFont, characterSpacing: 1.8f, allowAutoShrink: true, minAutoSize: 14f,
                alignment: TextAnchor.MiddleLeft, anchorAndPivot: new Vector2(0f, 1f));

            // Yakut Kalpler Sırası (Sol Alt)
            int slots = Mathf.Clamp(maxHearts, 1, 5);
            for (int i = 0; i < slots; i++)
            {
                GameObject hObj = new GameObject($"Heart_{i}");
                hObj.transform.SetParent(boxObj.transform, false);
                RectTransform hRt = hObj.AddComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0f, 1f);
                hRt.anchorMax = new Vector2(0f, 1f);
                hRt.pivot = new Vector2(0f, 1f);
                hRt.anchoredPosition = new Vector2(22f + i * 35f, -52f);
                hRt.sizeDelta = new Vector2(30f, 30f);

                Image hImg = hObj.AddComponent<Image>();
                hImg.raycastTarget = false;
                hImg.preserveAspect = true;
                bool isFull = i < currentHearts;
                if (heartFullSprite != null && heartEmptySprite != null)
                {
                    hImg.sprite = isFull ? heartFullSprite : heartEmptySprite;
                    hImg.color = Color.white;
                }
                else
                {
                    hImg.color = isFull ? new Color(0.92f, 0.22f, 0.30f, 1f) : new Color(0.24f, 0.26f, 0.32f, 0.9f);
                }
            }

            // Altın İkonu + Sayacı (Sağ Taraf — kalp sırasıyla dikey hizalı)
            GameObject coinIconObj = new GameObject("CoinIcon");
            coinIconObj.transform.SetParent(boxObj.transform, false);
            RectTransform cRt = coinIconObj.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = new Vector2(-34f, -67f);
            cRt.sizeDelta = new Vector2(28f, 28f);

            Image cImg = coinIconObj.AddComponent<Image>();
            cImg.raycastTarget = false;
            cImg.preserveAspect = true;
            cImg.sprite = coinSprite;
            cImg.color = coinSprite != null ? Color.white : new Color(1f, 0.84f, 0.26f, 1f);

            GameObject coinCountWrap = new GameObject("CoinCount");
            coinCountWrap.transform.SetParent(boxObj.transform, false);
            RectTransform cwRt = coinCountWrap.AddComponent<RectTransform>();
            cwRt.anchorMin = new Vector2(1f, 1f);
            cwRt.anchorMax = new Vector2(1f, 1f);
            cwRt.pivot = new Vector2(1f, 0.5f);
            cwRt.anchoredPosition = new Vector2(-56f, -67f);
            cwRt.sizeDelta = new Vector2(110f, 34f);

            KindFallFontProvider.CreateCrispLabel(
                coinCountWrap.transform, "Value", coins.ToString(), 26f, bold: true,
                new Color(1f, 0.88f, 0.38f, 1f), Vector2.zero, new Vector2(110f, 34f),
                sdfFont, characterSpacing: 0.8f, allowAutoShrink: true, minAutoSize: 18f,
                alignment: TextAnchor.MiddleRight, anchorAndPivot: new Vector2(0.5f, 0.5f));

            return nameLbl;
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
                    ? (interactable ? new Color(0.24f, 0.13f, 0.19f, 0.96f) : new Color(0.16f, 0.17f, 0.20f, 0.75f))
                    : new Color(0.12f, 0.15f, 0.21f, 0.96f);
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
                : (isPrimary ? new Color(1f, 0.93f, 0.70f, 1f) : new Color(0.92f, 0.94f, 0.98f, 1f));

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
                GameObject moteObj = new GameObject($"Ember_{i}");
                moteObj.transform.SetParent(parent, false);
                RectTransform rt = moteObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);

                float sz = Random.Range(4f, 9f);
                rt.sizeDelta = new Vector2(sz, sz);
                rt.localRotation = Quaternion.Euler(0f, 0f, 45f);

                Image img = moteObj.AddComponent<Image>();
                img.raycastTarget = false;
                Color c = (i % 3 == 0)
                    ? new Color(0.36f, 0.94f, 0.72f, 1f)
                    : (i % 3 == 1
                        ? new Color(1f, 0.86f, 0.42f, 1f)
                        : new Color(1f, 0.58f, 0.24f, 1f));
                img.color = c;

                EmberMote mote = new EmberMote
                {
                    Rect = rt,
                    Image = img,
                    Position = new Vector2(Random.Range(-920f, 920f), Random.Range(-540f, 540f)),
                    SpeedY = Random.Range(24f, 62f),
                    DriftAmp = Random.Range(14f, 42f),
                    DriftFreq = Random.Range(0.7f, 1.8f),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    BaseAlpha = Random.Range(0.28f, 0.78f)
                };
                rt.anchoredPosition = mote.Position;
                embers.Add(mote);
            }
        }

        private void UpdateEmbers(float dt)
        {
            for (int i = 0; i < embers.Count; i++)
            {
                EmberMote m = embers[i];
                if (m.Rect == null || m.Image == null) continue;

                m.Position.y += m.SpeedY * dt;
                if (m.Position.y > 580f)
                {
                    m.Position.y = -580f;
                    m.Position.x = Random.Range(-920f, 920f);
                }

                float swayX = Mathf.Sin(openElapsed * m.DriftFreq + m.Phase) * m.DriftAmp;
                m.Rect.anchoredPosition = new Vector2(m.Position.x + swayX, m.Position.y);

                float twinkle = 0.55f + 0.45f * Mathf.Sin(openElapsed * 3.1f + m.Phase);
                Color c = m.Image.color;
                c.a = m.BaseAlpha * twinkle;
                m.Image.color = c;

                embers[i] = m;
            }
        }

        private void HandleNextClicked()
        {
            if (isTransitioningOut || !hasNextScene) return;
            isTransitioningOut = true;
            SceneManager.LoadScene(nextSceneName);
        }

        private void HandleReplayClicked()
        {
            if (isTransitioningOut) return;
            isTransitioningOut = true;
            SceneManager.LoadScene(currentSceneName);
        }

        private void HandleMainMenuClicked()
        {
            if (isTransitioningOut || !hasMainMenu) return;
            isTransitioningOut = true;
            SceneManager.LoadScene("MainMenu");
        }

        private static string GetReadableLevelTitle(string sceneName)
        {
            if (GameProgressManager.TryParseSceneName(sceneName, out int island, out int level))
            {
                return $"{GameProgressManager.GetIslandName(island)}  —  {GameProgressManager.GetLevelDisplayName(island, level)}";
            }
            // StartMenu / MainMenu gibi bölüm dışı sahnelerden önizlenirken ham sahne adını yazma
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

    /// <summary>
    /// Gotik butonlara akıcı ölçeklenme ve altın parlama hover/tıklama tepkisi verir.
    /// </summary>
    public class VictoryButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Image targetImage;
        private bool canInteract;
        private bool hovered;
        private bool pressed;
        private Color baseColor;
        private Color hoverColor;
        private Color pressedColor;

        public void Initialize(Image img, bool interactable, bool isPrimary)
        {
            targetImage = img;
            canInteract = interactable;
            baseColor = img != null ? img.color : Color.white;
            hoverColor = isPrimary
                ? new Color(1.16f, 1.08f, 0.96f, 1f)
                : new Color(1.14f, 1.14f, 1.18f, 1f);
            pressedColor = new Color(0.86f, 0.84f, 0.82f, 1f);
        }

        private void OnDisable()
        {
            hovered = false;
            pressed = false;
            transform.localScale = Vector3.one;
            if (targetImage != null)
            {
                targetImage.color = baseColor;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (canInteract) hovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (canInteract) pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
        }

        private void Update()
        {
            if (!canInteract) return;

            float targetScale = pressed ? 0.97f : (hovered ? 1.035f : 1.0f);
            float dt = Time.unscaledDeltaTime * 14f;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * targetScale, dt);

            if (targetImage != null)
            {
                Color targetCol = pressed ? pressedColor : (hovered ? hoverColor : baseColor);
                targetImage.color = Color.Lerp(targetImage.color, targetCol, dt);
            }
        }
    }
}
