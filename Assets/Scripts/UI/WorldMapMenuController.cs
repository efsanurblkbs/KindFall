using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KindFall.Core;

namespace KindFall.UI
{
    /// <summary>
    /// 5 kara parçası (her birinde 4 bölüm) içeren Dünya Haritası Ana Menü kontrolcüsü.
    /// Kilitli kara parçalarını karartır, önceki kara parçasının 4 bölümü bitince sıradakini açar.
    /// </summary>
    public class WorldMapMenuController : MonoBehaviour
    {
        [Serializable]
        public class IslandSlotUI
        {
            public Button button;
            public Image islandImage;
            public Text titleText;
            public Text statusText;
            public GameObject lockBadge;
        }

        [Header("Kara Parçaları (5 Adet)")]
        [SerializeField] private IslandSlotUI[] islandSlots = new IslandSlotUI[GameProgressManager.IslandCount];

        [Header("4 Bölümlü Seçim Paneli")]
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private Text panelTitleText;
        [SerializeField] private Text panelSubtitleText;
        [SerializeField] private Button[] levelButtons = new Button[GameProgressManager.LevelsPerIsland];
        [SerializeField] private Text[] levelTitleTexts = new Text[GameProgressManager.LevelsPerIsland];
        [SerializeField] private Text[] levelStatusTexts = new Text[GameProgressManager.LevelsPerIsland];
        [SerializeField] private Button closePanelButton;

        [Header("Üst Menü & Büyücü Odası")]
        [SerializeField] private Button wizardRoomButton;
        [SerializeField] private Text wizardRoomButtonText;
        [SerializeField] private Text princessGoldText;
        [SerializeField] private Text dragonGoldText;
        [SerializeField] private GameObject wizardRoomPanel;
        [SerializeField] private Text wizardRoomTitleText;
        [SerializeField] private Text wizardRoomBalanceText;
        [SerializeField] private Text wizardRoomDescText;
        [SerializeField] private Button closeWizardRoomButton;
        [SerializeField] private Text closeWizardRoomText;

        private int selectedIslandIndex = -1;
        private bool isTransitioning;
        private RectTransform mapZoomRoot;
        private GameObject islandPathOverlay;
        private Text pathIslandTitleText;
        private Text pathIslandSubtitleText;
        private Text pathBackButtonText;
        private Image fadeOverlayImage;
        private readonly Button[] pathNodeButtons = new Button[GameProgressManager.LevelsPerIsland];
        private readonly Image[] pathNodeBackgrounds = new Image[GameProgressManager.LevelsPerIsland];
        private readonly Text[] pathNodeNumbers = new Text[GameProgressManager.LevelsPerIsland];
        private readonly Text[] pathNodeTitles = new Text[GameProgressManager.LevelsPerIsland];
        private readonly Text[] pathNodeStatuses = new Text[GameProgressManager.LevelsPerIsland];
        private readonly RectTransform[] pathNodeRects = new RectTransform[GameProgressManager.LevelsPerIsland];
        private readonly Sprite[] discPlayableSprites = new Sprite[GameProgressManager.LevelsPerIsland];
        private readonly Sprite[] discCompletedSprites = new Sprite[GameProgressManager.LevelsPerIsland];
        private readonly Sprite[] discLockedSprites = new Sprite[GameProgressManager.LevelsPerIsland];
        private readonly List<Texture2D> generatedTextures = new List<Texture2D>();
        private readonly List<Sprite> generatedSprites = new List<Sprite>();

        private static readonly Vector2[] IslandFocusOffsets =
        {
            new Vector2(70f, -195f),
            new Vector2(-375f, -55f),
            new Vector2(385f, -5f),
            new Vector2(-335f, 185f),
            new Vector2(10f, 290f)
        };

        private static readonly Vector2[,] IslandLevelNodeOffsets =
        {
            { new Vector2(195f, -105f), new Vector2(65f, -190f), new Vector2(-110f, -165f), new Vector2(-280f, -85f) },
            { new Vector2(-235f, -85f), new Vector2(-55f, 25f), new Vector2(125f, -35f), new Vector2(245f, 80f) },
            { new Vector2(-220f, -60f), new Vector2(-35f, 40f), new Vector2(135f, -45f), new Vector2(250f, 65f) },
            { new Vector2(-220f, -40f), new Vector2(-45f, 55f), new Vector2(125f, -20f), new Vector2(235f, 75f) },
            { new Vector2(-210f, -75f), new Vector2(-65f, 20f), new Vector2(85f, 80f), new Vector2(220f, -35f) }
        };

        private void Awake()
        {
            for (int i = 0; i < islandSlots.Length; i++)
            {
                int capturedIndex = i;
                if (islandSlots[i]?.button != null)
                {
                    islandSlots[i].button.onClick.AddListener(() => SelectIsland(capturedIndex));
                }
            }

            for (int l = 0; l < levelButtons.Length; l++)
            {
                int capturedLevel = l;
                if (levelButtons[l] != null)
                {
                    levelButtons[l].onClick.AddListener(() => PlayLevel(capturedLevel));
                }
            }

            if (closePanelButton != null)
            {
                closePanelButton.onClick.AddListener(CloseLevelPanel);
            }

            if (wizardRoomButton != null)
            {
                wizardRoomButton.onClick.AddListener(OpenWizardRoom);
            }

            if (closeWizardRoomButton != null)
            {
                closeWizardRoomButton.onClick.AddListener(CloseWizardRoom);
            }

            SetupCinematicMapHierarchy();
            BuildConnectedPathOverlay();
            BuildFadeOverlay();
            KindFallFontProvider.UpgradeLegacyTextsToSdf(transform);
        }

        private void OnEnable()
        {
            GameProgressManager.OnProgressChanged += RefreshMapUI;
            GameProgressManager.OnCoinsChanged += RefreshCoinLabels;
            LocalizationManager.OnLanguageChanged += RefreshLocalizedAll;
            RefreshLocalizedAll();
            CloseLevelPanel();
            CloseWizardRoom();
        }

        private void OnDisable()
        {
            GameProgressManager.OnProgressChanged -= RefreshMapUI;
            GameProgressManager.OnCoinsChanged -= RefreshCoinLabels;
            LocalizationManager.OnLanguageChanged -= RefreshLocalizedAll;
        }

        private void RefreshLocalizedAll()
        {
            RefreshMapUI();
            RefreshCoinLabels();
            bool isEn = LocalizationManager.CurrentLanguage == GameLanguage.English;
            if (wizardRoomButtonText != null) wizardRoomButtonText.text = isEn ? "Wizard Room" : "Büyücü Odası";
            if (wizardRoomTitleText != null) wizardRoomTitleText.text = isEn ? "WIZARD CHAMBER (COMING SOON)" : "BÜYÜCÜ ODASI (YAKINDA)";
            if (wizardRoomDescText != null)
            {
                wizardRoomDescText.text = isEn
                    ? "Use the gold collected separately by Princess & Dragon\nto buy extra hearts and special abilities for the next level."
                    : "Karakterlerin bölümlerde ayrı ayrı topladığı altınlarla\nsıradaki bölüm için ekstra kalp ve özel yetenekler burada satın alınabilecek.";
            }
            if (closeWizardRoomText != null) closeWizardRoomText.text = isEn ? "Back to Map" : "Haritaya Dön";
        }

        /// <summary>
        /// 5 kara parçasının kilit ve tamamlanma durumunu günceller.
        /// </summary>
        public void RefreshMapUI()
        {
            for (int i = 0; i < islandSlots.Length && i < GameProgressManager.IslandCount; i++)
            {
                IslandSlotUI slot = islandSlots[i];
                if (slot == null) continue;

                bool unlocked = GameProgressManager.IsIslandUnlocked(i);
                int completed = GameProgressManager.GetIslandCompletedCount(i);

                if (slot.button != null) slot.button.interactable = unlocked;
                if (slot.titleText != null && slot.titleText.transform.parent != null)
                {
                    slot.titleText.transform.parent.gameObject.SetActive(unlocked);
                }
                if (slot.lockBadge != null)
                {
                    slot.lockBadge.SetActive(!unlocked);
                    Text lockTxt = slot.lockBadge.GetComponentInChildren<Text>();
                    if (lockTxt != null) lockTxt.text = $"{completed} / {GameProgressManager.LevelsPerIsland}";
                    foreach (Graphic g in slot.lockBadge.GetComponentsInChildren<Graphic>(true))
                    {
                        g.raycastTarget = false;
                    }
                }

                if (slot.islandImage != null)
                {
                    slot.islandImage.raycastTarget = unlocked;
                    slot.islandImage.color = unlocked
                        ? Color.white
                        : new Color(0.28f, 0.30f, 0.36f, 0.92f);
                }

                if (slot.titleText != null)
                {
                    slot.titleText.text = GameProgressManager.GetIslandName(i);
                    slot.titleText.color = new Color(0.98f, 0.94f, 0.80f, 1f);
                }

                if (slot.statusText != null)
                {
                    slot.statusText.text = $"{completed} / {GameProgressManager.LevelsPerIsland}";
                    slot.statusText.color = completed >= GameProgressManager.LevelsPerIsland
                        ? new Color(0.45f, 1f, 0.72f, 1f)
                        : new Color(1f, 0.88f, 0.48f, 1f);
                }
            }
        }

        private void SelectIsland(int islandIndex)
        {
            if (isTransitioning || !GameProgressManager.IsIslandUnlocked(islandIndex)) return;

            selectedIslandIndex = islandIndex;
            StartCoroutine(CinematicZoomInRoutine(islandIndex));
        }

        private IEnumerator CinematicZoomInRoutine(int islandIndex)
        {
            isTransitioning = true;
            if (wizardRoomButton != null) wizardRoomButton.gameObject.SetActive(false);
            SetIslandLabelsVisible(false);

            Vector2 focusOffset = islandIndex >= 0 && islandIndex < IslandFocusOffsets.Length
                ? IslandFocusOffsets[islandIndex]
                : Vector2.zero;

            const float zoomDuration = 0.85f;
            const float targetScale = 2.15f;
            Vector2 targetPos = -focusOffset * targetScale;

            Vector2 startPos = mapZoomRoot != null ? mapZoomRoot.anchoredPosition : Vector2.zero;
            Vector3 startScale = mapZoomRoot != null ? mapZoomRoot.localScale : Vector3.one;
            Vector3 endScale = new Vector3(targetScale, targetScale, 1f);

            float elapsed = 0f;
            while (elapsed < zoomDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / zoomDuration));

                if (mapZoomRoot != null)
                {
                    mapZoomRoot.anchoredPosition = Vector2.Lerp(startPos, targetPos, t);
                    mapZoomRoot.localScale = Vector3.Lerp(startScale, endScale, t);
                }

                yield return null;
            }

            if (mapZoomRoot != null)
            {
                mapZoomRoot.anchoredPosition = targetPos;
                mapZoomRoot.localScale = endScale;
            }

            RefreshConnectedPathUI(islandIndex);
            if (islandPathOverlay != null) islandPathOverlay.SetActive(true);
            isTransitioning = false;
        }

        private IEnumerator CinematicZoomOutRoutine()
        {
            isTransitioning = true;
            if (islandPathOverlay != null) islandPathOverlay.SetActive(false);

            const float zoomDuration = 0.55f;
            Vector2 startPos = mapZoomRoot != null ? mapZoomRoot.anchoredPosition : Vector2.zero;
            Vector3 startScale = mapZoomRoot != null ? mapZoomRoot.localScale : Vector3.one;

            float elapsed = 0f;
            while (elapsed < zoomDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / zoomDuration));

                if (mapZoomRoot != null)
                {
                    mapZoomRoot.anchoredPosition = Vector2.Lerp(startPos, Vector2.zero, t);
                    mapZoomRoot.localScale = Vector3.Lerp(startScale, Vector3.one, t);
                }

                yield return null;
            }

            if (mapZoomRoot != null)
            {
                mapZoomRoot.anchoredPosition = Vector2.zero;
                mapZoomRoot.localScale = Vector3.one;
            }

            if (wizardRoomButton != null) wizardRoomButton.gameObject.SetActive(true);
            RefreshMapUI();
            selectedIslandIndex = -1;
            isTransitioning = false;
        }

        private void SetIslandLabelsVisible(bool visible)
        {
            for (int i = 0; i < islandSlots.Length; i++)
            {
                IslandSlotUI slot = islandSlots[i];
                if (slot == null) continue;
                if (slot.titleText != null && slot.titleText.transform.parent != null)
                {
                    slot.titleText.transform.parent.gameObject.SetActive(visible);
                }
                if (slot.lockBadge != null)
                {
                    slot.lockBadge.SetActive(visible && !GameProgressManager.IsIslandUnlocked(i));
                }
            }
        }

        private IEnumerator CinematicLoadLevelRoutine(string sceneName)
        {
            isTransitioning = true;
            if (fadeOverlayImage != null)
            {
                fadeOverlayImage.gameObject.SetActive(true);
                fadeOverlayImage.raycastTarget = true;
            }

            Vector2 startPos = mapZoomRoot != null ? mapZoomRoot.anchoredPosition : Vector2.zero;
            Vector3 startScale = mapZoomRoot != null ? mapZoomRoot.localScale : Vector3.one;
            Vector3 endScale = startScale * 1.15f;

            const float fadeDuration = 0.35f;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);

                if (mapZoomRoot != null)
                {
                    mapZoomRoot.localScale = Vector3.Lerp(startScale, endScale, t);
                    mapZoomRoot.anchoredPosition = Vector2.Lerp(startPos, startPos * 1.15f, t);
                }

                if (fadeOverlayImage != null)
                {
                    fadeOverlayImage.color = new Color(0.02f, 0.03f, 0.05f, t);
                }

                yield return null;
            }

            SceneManager.LoadScene(sceneName);
        }

        private void PlayLevel(int levelIndex)
        {
            if (isTransitioning || selectedIslandIndex < 0) return;
            if (!GameProgressManager.IsLevelUnlocked(selectedIslandIndex, levelIndex)) return;

            string sceneName = GameProgressManager.GetSceneName(selectedIslandIndex, levelIndex);
            if (GameProgressManager.SceneExistsInBuild(sceneName))
            {
                StartCoroutine(CinematicLoadLevelRoutine(sceneName));
            }
        }

        private void CloseLevelPanel()
        {
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
            if (islandPathOverlay != null && islandPathOverlay.activeSelf && !isTransitioning)
            {
                StartCoroutine(CinematicZoomOutRoutine());
            }
        }

        private void SetupCinematicMapHierarchy()
        {
            GameObject zoomObj = new GameObject("MapZoomRoot");
            zoomObj.transform.SetParent(transform, false);
            zoomObj.transform.SetAsFirstSibling();

            mapZoomRoot = zoomObj.AddComponent<RectTransform>();
            mapZoomRoot.anchorMin = Vector2.zero;
            mapZoomRoot.anchorMax = Vector2.one;
            mapZoomRoot.offsetMin = Vector2.zero;
            mapZoomRoot.offsetMax = Vector2.zero;

            List<Transform> toReparent = new List<Transform>();
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child == mapZoomRoot) continue;
                if (child.name == "WorldMapBackground" || child.name.StartsWith("IslandSlot_", StringComparison.Ordinal))
                {
                    toReparent.Add(child);
                }
            }

            foreach (Transform child in toReparent)
            {
                child.SetParent(mapZoomRoot, true);
                RectTransform childRt = child.GetComponent<RectTransform>();
                if (childRt != null)
                {
                    childRt.anchorMin = Vector2.zero;
                    childRt.anchorMax = Vector2.one;
                    childRt.offsetMin = Vector2.zero;
                    childRt.offsetMax = Vector2.zero;
                }

                Image childImg = child.GetComponent<Image>();
                if (childImg != null)
                {
                    childImg.preserveAspect = false;
                }
            }

            for (int i = 0; i < islandSlots.Length && i < IslandFocusOffsets.Length; i++)
            {
                IslandSlotUI slot = islandSlots[i];
                if (slot == null) continue;

                if (slot.titleText != null && slot.titleText.transform.parent != null)
                {
                    RectTransform labelRt = slot.titleText.transform.parent.GetComponent<RectTransform>();
                    if (labelRt != null) labelRt.anchoredPosition = IslandFocusOffsets[i];
                }

                if (slot.lockBadge != null)
                {
                    RectTransform lockRt = slot.lockBadge.GetComponent<RectTransform>();
                    if (lockRt != null) lockRt.anchoredPosition = IslandFocusOffsets[i] + new Vector2(0f, 44f);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (Sprite s in generatedSprites)
            {
                if (s != null) Destroy(s);
            }
            foreach (Texture2D t in generatedTextures)
            {
                if (t != null) Destroy(t);
            }
        }

        private void BuildConnectedPathOverlay()
        {
            for (int l = 0; l < GameProgressManager.LevelsPerIsland; l++)
            {
                int num = l + 1;
                discPlayableSprites[l] = CreateStoneDiscSprite(num, new Color(0.20f, 0.62f, 0.96f, 1f), new Color(0.55f, 0.85f, 1f, 1f));
                discCompletedSprites[l] = CreateStoneDiscSprite(num, new Color(0.18f, 0.72f, 0.42f, 1f), new Color(0.52f, 0.96f, 0.68f, 1f));
                discLockedSprites[l] = CreateStoneDiscSprite(num, new Color(0.32f, 0.36f, 0.43f, 1f), new Color(0.50f, 0.55f, 0.64f, 1f));
            }

            islandPathOverlay = new GameObject("IslandPathOverlay");
            islandPathOverlay.transform.SetParent(transform, false);
            RectTransform overlayRt = islandPathOverlay.AddComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;

            Font font = KindFallFontProvider.GetMysticFont();

            pathIslandTitleText = CreatePathText(islandPathOverlay.transform, "IslandTitle", "", 40, FontStyle.Bold,
                new Color(0.98f, 0.92f, 0.68f, 1f), new Vector2(0f, 445f), new Vector2(960f, 58f), font);
            pathIslandTitleText.raycastTarget = false;
            pathIslandSubtitleText = CreatePathText(islandPathOverlay.transform, "IslandSubtitle", "", 22, FontStyle.Normal,
                new Color(0.84f, 0.90f, 0.96f, 1f), new Vector2(0f, 400f), new Vector2(900f, 38f), font);
            pathIslandSubtitleText.raycastTarget = false;

            for (int l = 0; l < GameProgressManager.LevelsPerIsland; l++)
            {
                int capturedLevel = l;
                GameObject nodeObj = new GameObject($"LevelNode_{l + 1}");
                nodeObj.transform.SetParent(islandPathOverlay.transform, false);
                RectTransform nRt = nodeObj.AddComponent<RectTransform>();
                nRt.anchoredPosition = IslandLevelNodeOffsets[0, l];
                nRt.sizeDelta = new Vector2(86f, 86f);

                Image nodeBg = nodeObj.AddComponent<Image>();
                nodeBg.sprite = discLockedSprites[l];
                nodeBg.preserveAspect = true;

                Button nodeBtn = nodeObj.AddComponent<Button>();
                nodeBtn.targetGraphic = nodeBg;
                ColorBlock cb = nodeBtn.colors;
                cb.disabledColor = Color.white;
                nodeBtn.colors = cb;
                nodeBtn.onClick.AddListener(() => PlayLevel(capturedLevel));

                Text numTxt = CreatePathText(nodeObj.transform, "Number", "", 16, FontStyle.Bold,
                    Color.clear, Vector2.zero, Vector2.zero, font);
                numTxt.raycastTarget = false;
                numTxt.gameObject.SetActive(false);

                Text titleTxt = CreatePathText(nodeObj.transform, "Title", $"Bölüm {l + 1}", 15, FontStyle.Bold,
                    new Color(0.98f, 0.97f, 0.92f, 1f), new Vector2(0f, -54f), new Vector2(200f, 28f), font);
                titleTxt.raycastTarget = false;

                Text statusTxt = CreatePathText(nodeObj.transform, "Status", "", 13, FontStyle.Bold,
                    new Color(1f, 0.88f, 0.42f, 1f), new Vector2(0f, -74f), new Vector2(180f, 22f), font);
                statusTxt.raycastTarget = false;

                pathNodeRects[l] = nRt;
                pathNodeButtons[l] = nodeBtn;
                pathNodeBackgrounds[l] = nodeBg;
                pathNodeNumbers[l] = numTxt;
                pathNodeTitles[l] = titleTxt;
                pathNodeStatuses[l] = statusTxt;
            }

            GameObject backObj = new GameObject("BackToMapButton");
            backObj.transform.SetParent(islandPathOverlay.transform, false);
            RectTransform backRt = backObj.AddComponent<RectTransform>();
            backRt.anchoredPosition = new Vector2(0f, -445f);
            backRt.sizeDelta = new Vector2(250f, 52f);

            Image backImg = backObj.AddComponent<Image>();
            backImg.color = new Color(0.16f, 0.14f, 0.20f, 0.94f);
            Outline backOut = backObj.AddComponent<Outline>();
            backOut.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.9f);
            backOut.effectDistance = new Vector2(2f, -2f);

            Button backBtn = backObj.AddComponent<Button>();
            backBtn.targetGraphic = backImg;
            backBtn.onClick.AddListener(() =>
            {
                if (!isTransitioning) StartCoroutine(CinematicZoomOutRoutine());
            });

            pathBackButtonText = CreatePathText(backObj.transform, "Label", "Haritaya Dön", 22, FontStyle.Bold,
                new Color(0.98f, 0.94f, 0.82f, 1f), Vector2.zero, new Vector2(230f, 44f), font);
            pathBackButtonText.raycastTarget = false;

            islandPathOverlay.SetActive(false);
        }

        private Sprite CreateStoneDiscSprite(int number, Color topColor, Color highlightColor)
        {
            const int size = 18;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point
            };

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color groundShadow = new Color(0.03f, 0.05f, 0.07f, 0.60f);
            Color baseDark = new Color(0.24f, 0.27f, 0.32f, 1f);
            Color baseStone = new Color(0.54f, 0.58f, 0.64f, 1f);
            Color rimDark = new Color(0.10f, 0.12f, 0.16f, 1f);

            const float cx = 8.5f;
            const float shadowCy = 5.5f;
            const float baseCy = 7.0f;
            const float topCy = 10.0f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - cx) / 7.8f;
                    float dyShadow = (y - shadowCy) / 5.2f;
                    float dyBase = (y - baseCy) / 5.8f;
                    float dyTop = (y - topCy) / 5.6f;

                    float rShadow = dx * dx + dyShadow * dyShadow;
                    float rBase = dx * dx + dyBase * dyBase;
                    float rTop = dx * dx + dyTop * dyTop;

                    Color px = clear;
                    if (rShadow <= 1.0f) px = groundShadow;
                    if (rBase <= 1.0f)
                    {
                        px = rBase > 0.78f ? rimDark : (y < 6 ? baseDark : baseStone);
                    }
                    if (rTop <= 0.94f)
                    {
                        if (rTop > 0.72f) px = baseStone;
                        else if (rTop > 0.56f) px = rimDark;
                        else px = (y > 11 && x < 11) ? highlightColor : topColor;
                    }
                    tex.SetPixel(x, y, px);
                }
            }

            DrawPixelDigit(tex, number, 7, 8, Color.white, rimDark);
            tex.Apply();
            generatedTextures.Add(tex);

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 18f);
            generatedSprites.Add(sp);
            return sp;
        }

        private static void DrawPixelDigit(Texture2D tex, int digit, int ox, int oy, Color fg, Color outline)
        {
            string[] mask;
            switch (digit)
            {
                case 1:
                    mask = new[] { "010", "110", "010", "010", "111" };
                    break;
                case 2:
                    mask = new[] { "111", "001", "111", "100", "111" };
                    break;
                case 3:
                    mask = new[] { "111", "001", "111", "001", "111" };
                    break;
                default:
                    mask = new[] { "101", "101", "111", "001", "001" };
                    break;
            }

            // 1px dark drop shadow behind pixel digit
            for (int row = 0; row < 5; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if (mask[row][col] == '1')
                    {
                        int px = ox + col;
                        int py = oy + (4 - row);
                        tex.SetPixel(px + 1, py - 1, outline);
                    }
                }
            }
            for (int row = 0; row < 5; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if (mask[row][col] == '1')
                    {
                        int px = ox + col;
                        int py = oy + (4 - row);
                        tex.SetPixel(px, py, fg);
                    }
                }
            }
        }

        private void BuildFadeOverlay()
        {
            GameObject fadeObj = new GameObject("FadeOverlay");
            fadeObj.transform.SetParent(transform, false);
            RectTransform rt = fadeObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            fadeOverlayImage = fadeObj.AddComponent<Image>();
            fadeOverlayImage.color = new Color(0.02f, 0.03f, 0.05f, 0f);
            fadeOverlayImage.raycastTarget = false;
            fadeObj.SetActive(false);
        }

        private void RefreshConnectedPathUI(int islandIndex)
        {
            bool isEn = LocalizationManager.CurrentLanguage == GameLanguage.English;
            if (pathIslandTitleText != null) pathIslandTitleText.text = GameProgressManager.GetIslandName(islandIndex);
            if (pathIslandSubtitleText != null) pathIslandSubtitleText.text = GameProgressManager.GetIslandSubtitle(islandIndex);
            if (pathBackButtonText != null) pathBackButtonText.text = isEn ? "Back to Map" : "Haritaya Dön";

            for (int l = 0; l < GameProgressManager.LevelsPerIsland; l++)
            {
                string sceneName = GameProgressManager.GetSceneName(islandIndex, l);
                bool levelUnlocked = GameProgressManager.IsLevelUnlocked(islandIndex, l);
                bool completed = GameProgressManager.IsLevelCompleted(islandIndex, l);
                bool sceneBuilt = GameProgressManager.SceneExistsInBuild(sceneName);
                bool playable = levelUnlocked && sceneBuilt;

                if (pathNodeTitles[l] != null)
                {
                    pathNodeTitles[l].text = GameProgressManager.GetLevelDisplayName(islandIndex, l);
                }

                if (pathNodeStatuses[l] != null)
                {
                    if (!levelUnlocked)
                    {
                        pathNodeStatuses[l].text = isEn ? "LOCKED" : "KİLİTLİ";
                        pathNodeStatuses[l].color = new Color(0.75f, 0.42f, 0.42f, 1f);
                    }
                    else if (!sceneBuilt)
                    {
                        pathNodeStatuses[l].text = isEn ? "COMING SOON" : "YAKINDA";
                        pathNodeStatuses[l].color = new Color(0.72f, 0.74f, 0.80f, 1f);
                    }
                    else if (completed)
                    {
                        pathNodeStatuses[l].text = isEn ? "COMPLETED ✓" : "TAMAMLANDI ✓";
                        pathNodeStatuses[l].color = new Color(0.45f, 1f, 0.72f, 1f);
                    }
                    else
                    {
                        pathNodeStatuses[l].text = isEn ? "PLAY ▶" : "OYNA ▶";
                        pathNodeStatuses[l].color = new Color(1f, 0.88f, 0.42f, 1f);
                    }
                }

                if (pathNodeRects[l] != null && islandIndex >= 0 && islandIndex < GameProgressManager.IslandCount)
                {
                    pathNodeRects[l].anchoredPosition = IslandLevelNodeOffsets[islandIndex, l];
                }

                if (pathNodeButtons[l] != null) pathNodeButtons[l].interactable = playable;
                if (pathNodeBackgrounds[l] != null)
                {
                    pathNodeBackgrounds[l].sprite = !playable
                        ? discLockedSprites[l]
                        : (completed ? discCompletedSprites[l] : discPlayableSprites[l]);
                    pathNodeBackgrounds[l].color = Color.white;
                }
            }
        }

        private static Text CreatePathText(Transform parent, string name, string content, int fontSize, FontStyle style,
            Color color, Vector2 anchoredPos, Vector2 size, Font font)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Text txt = obj.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;

            Outline outline = obj.AddComponent<Outline>();
            outline.effectColor = new Color(0.03f, 0.04f, 0.07f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);
            return txt;
        }

        private void WatchIntro()
        {
            if (GameProgressManager.SceneExistsInBuild("IntroScene"))
            {
                SceneManager.LoadScene("IntroScene");
            }
        }

        private void OpenWizardRoom()
        {
            RefreshCoinLabels();
            if (wizardRoomPanel != null) wizardRoomPanel.SetActive(true);
        }

        private void CloseWizardRoom()
        {
            if (wizardRoomPanel != null) wizardRoomPanel.SetActive(false);
        }

        private void RefreshCoinLabels()
        {
            int pGold = GameProgressManager.GetCoins(isDragon: false);
            int dGold = GameProgressManager.GetCoins(isDragon: true);
            bool isEn = LocalizationManager.CurrentLanguage == GameLanguage.English;
            if (princessGoldText != null) princessGoldText.text = isEn ? $"Princess: {pGold} Gold" : $"Prenses: {pGold} Altın";
            if (dragonGoldText != null) dragonGoldText.text = isEn ? $"Dragon: {dGold} Gold" : $"Ejderha: {dGold} Altın";
            if (wizardRoomBalanceText != null)
            {
                wizardRoomBalanceText.text = isEn
                    ? $"Princess Gold: {pGold}   |   Dragon Gold: {dGold}"
                    : $"Prenses Altını: {pGold}   |   Ejderha Altını: {dGold}";
            }
        }

        private void ResetAllProgress()
        {
            GameProgressManager.ResetProgress();
            CloseLevelPanel();
            CloseWizardRoom();
        }
    }
}
