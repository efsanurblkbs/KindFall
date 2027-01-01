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
        [SerializeField] private Button backToStartButton;
        [SerializeField] private Text backToStartButtonText;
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
            { new Vector2(155f, -205f), new Vector2(15f, -265f), new Vector2(-135f, -230f), new Vector2(-270f, -110f) },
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
            EnsureBackToStartButton();
            BuildConnectedPathOverlay();
            BuildFadeOverlay();
            KindFallFontProvider.UpgradeLegacyTextsToSdf(transform);
            AttachButtonHoverFx(backToStartButton);
            AttachButtonHoverFx(wizardRoomButton);
        }

        private void Update()
        {
            if (isTransitioning || !WasEscapePressedThisFrame()) return;

            if (wizardRoomPanel != null && wizardRoomPanel.activeSelf)
            {
                CloseWizardRoom();
            }
            else if (islandPathOverlay != null && islandPathOverlay.activeSelf)
            {
                CloseLevelPanel();
            }
            else if (levelSelectPanel != null && levelSelectPanel.activeSelf)
            {
                CloseLevelPanel();
            }
            else
            {
                ReturnToStartMenu();
            }
        }

        private static bool WasEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) return true;
#endif
            return false;
        }

        private static void AttachButtonHoverFx(Button btn)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img == null) return;
            btn.transition = Selectable.Transition.None;
            VictoryButtonFx fx = btn.gameObject.GetComponent<VictoryButtonFx>() ?? btn.gameObject.AddComponent<VictoryButtonFx>();
            fx.Initialize(img, btn.interactable, isPrimary: false);
        }

        private void EnsureBackToStartButton()
        {
            if (backToStartButton == null)
            {
                Transform existing = transform.Find("BackToStartMenuButton");
                if (existing != null)
                {
                    backToStartButton = existing.GetComponent<Button>();
                    backToStartButtonText = existing.GetComponentInChildren<Text>(true);
                }
            }

            if (backToStartButton == null)
            {
                GameObject btnObj = new GameObject("BackToStartMenuButton");
                btnObj.transform.SetParent(transform, false);

                if (wizardRoomButton != null && wizardRoomButton.transform.parent == transform)
                {
                    btnObj.transform.SetSiblingIndex(wizardRoomButton.transform.GetSiblingIndex());
                }
                else if (mapZoomRoot != null)
                {
                    btnObj.transform.SetSiblingIndex(mapZoomRoot.GetSiblingIndex() + 1);
                }

                RectTransform rt = btnObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(168f, -53f);
                rt.sizeDelta = new Vector2(280f, 58f);

                Image img = btnObj.AddComponent<Image>();
                Image wizImg = wizardRoomButton != null ? wizardRoomButton.GetComponent<Image>() : null;
                if (wizImg != null && wizImg.sprite != null)
                {
                    img.sprite = wizImg.sprite;
                    img.type = wizImg.type;
                    img.color = Color.white;
                    img.preserveAspect = true;
                }
                else
                {
                    img.color = new Color(0.14f, 0.12f, 0.18f, 0.94f);
                    Outline border = btnObj.AddComponent<Outline>();
                    border.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.9f);
                    border.effectDistance = new Vector2(2f, -2f);
                }

                backToStartButton = btnObj.AddComponent<Button>();
                backToStartButton.targetGraphic = img;

                Font font = KindFallFontProvider.GetMysticFont();
                backToStartButtonText = CreatePathText(
                    btnObj.transform,
                    "Label",
                    "«  Main Menu",
                    22,
                    FontStyle.Bold,
                    new Color(0.99f, 0.94f, 0.78f, 1f),
                    Vector2.zero,
                    new Vector2(250f, 50f),
                    font);
                backToStartButtonText.raycastTarget = false;
                Outline txtOut = backToStartButtonText.GetComponent<Outline>();
                if (txtOut != null)
                {
                    txtOut.effectColor = new Color(0.05f, 0.04f, 0.07f, 1f);
                    txtOut.effectDistance = new Vector2(2f, -2f);
                }
            }

            if (backToStartButton != null)
            {
                backToStartButton.onClick.RemoveListener(ReturnToStartMenu);
                backToStartButton.onClick.AddListener(ReturnToStartMenu);
            }
        }

        public void ReturnToStartMenu()
        {
            if (isTransitioning) return;

            if (GameProgressManager.SceneExistsInBuild("StartMenu"))
            {
                StartCoroutine(FadeToSceneRoutine("StartMenu"));
            }
            else if (SceneManager.sceneCountInBuildSettings > 0)
            {
                StartCoroutine(FadeToSceneByIndexRoutine(0));
            }
        }

        private IEnumerator FadeToSceneRoutine(string sceneName)
        {
            isTransitioning = true;
            yield return FadeOutOverlayRoutine(0.24f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        private IEnumerator FadeToSceneByIndexRoutine(int buildIndex)
        {
            isTransitioning = true;
            yield return FadeOutOverlayRoutine(0.24f);
            Time.timeScale = 1f;
            SceneManager.LoadScene(buildIndex);
        }

        private IEnumerator FadeOutOverlayRoutine(float duration)
        {
            if (fadeOverlayImage != null)
            {
                fadeOverlayImage.transform.SetAsLastSibling();
                fadeOverlayImage.gameObject.SetActive(true);
                fadeOverlayImage.raycastTarget = true;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (fadeOverlayImage != null)
                {
                    fadeOverlayImage.color = new Color(0.02f, 0.03f, 0.05f, t);
                }
                yield return null;
            }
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
            if (backToStartButtonText != null) backToStartButtonText.text = isEn ? "«  Main Menu" : "«  Ana Menü";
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
                    if (slot.titleText.transform.parent != null)
                    {
                        Transform labelBgTr = slot.titleText.transform.parent;
                        RectTransform bgRt = labelBgTr.GetComponent<RectTransform>();
                        if (bgRt != null) bgRt.sizeDelta = new Vector2(320f, 72f);

                        Image labelImg = labelBgTr.GetComponent<Image>();
                        Image wizImg = wizardRoomButton != null ? wizardRoomButton.GetComponent<Image>() : null;
                        if (labelImg != null && wizImg != null && wizImg.sprite != null)
                        {
                            labelImg.sprite = wizImg.sprite;
                            labelImg.type = wizImg.type;
                            labelImg.color = Color.white;
                            labelImg.preserveAspect = false;
                        }

                        Outline labelOutline = labelBgTr.GetComponent<Outline>();
                        if (labelOutline != null) labelOutline.enabled = false;
                    }

                    RectTransform titleRt = slot.titleText.GetComponent<RectTransform>();
                    if (titleRt != null)
                    {
                        titleRt.anchoredPosition = new Vector2(0f, 12f);
                        titleRt.sizeDelta = new Vector2(290f, 28f);
                    }

                    slot.titleText.text = GameProgressManager.GetIslandName(i);
                    slot.titleText.fontStyle = FontStyle.Bold;
                    slot.titleText.alignment = TextAnchor.MiddleCenter;
                    slot.titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
                    slot.titleText.color = new Color(0.99f, 0.96f, 0.84f, 1f);
                    EnsureBoldOutline(slot.titleText);
                }

                if (slot.statusText != null)
                {
                    RectTransform statusRt = slot.statusText.GetComponent<RectTransform>();
                    if (statusRt != null)
                    {
                        statusRt.anchoredPosition = new Vector2(0f, -13f);
                        statusRt.sizeDelta = new Vector2(290f, 24f);
                    }

                    slot.statusText.text = $"{completed} / {GameProgressManager.LevelsPerIsland}";
                    slot.statusText.fontStyle = FontStyle.Bold;
                    slot.statusText.alignment = TextAnchor.MiddleCenter;
                    slot.statusText.color = completed >= GameProgressManager.LevelsPerIsland
                        ? new Color(0.45f, 1f, 0.72f, 1f)
                        : new Color(1f, 0.88f, 0.48f, 1f);
                    EnsureBoldOutline(slot.statusText);
                }
            }
        }

        private static void EnsureBoldOutline(Text text)
        {
            Outline outline = text.GetComponent<Outline>();
            if (outline == null) outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.04f, 0.02f, 0.95f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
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
            if (backToStartButton != null) backToStartButton.gameObject.SetActive(false);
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

            if (backToStartButton != null) backToStartButton.gameObject.SetActive(true);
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

                Text numTxt = CreatePathText(nodeObj.transform, "Number", (l + 1).ToString(), 38, FontStyle.Bold,
                    Color.white, new Vector2(0f, 6f), new Vector2(80f, 56f), font);
                numTxt.raycastTarget = false;
                Outline numOutline = numTxt.GetComponent<Outline>();
                if (numOutline != null) numOutline.effectDistance = new Vector2(2f, -2f);

                Text titleTxt = CreatePathText(nodeObj.transform, "Title", $"Bölüm {l + 1}", 20, FontStyle.Bold,
                    new Color(0.99f, 0.98f, 0.94f, 1f), new Vector2(0f, -60f), new Vector2(260f, 34f), font);
                titleTxt.raycastTarget = false;
                Outline titleOutline = titleTxt.GetComponent<Outline>();
                if (titleOutline != null) titleOutline.effectDistance = new Vector2(1.8f, -1.8f);

                Text statusTxt = CreatePathText(nodeObj.transform, "Status", "", 16, FontStyle.Bold,
                    new Color(1f, 0.88f, 0.42f, 1f), new Vector2(0f, -86f), new Vector2(220f, 28f), font);
                statusTxt.raycastTarget = false;
                Outline statusOutline = statusTxt.GetComponent<Outline>();
                if (statusOutline != null) statusOutline.effectDistance = new Vector2(1.5f, -1.5f);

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
            backRt.anchoredPosition = new Vector2(0f, -475f);
            backRt.sizeDelta = new Vector2(290f, 60f);

            Image backImg = backObj.AddComponent<Image>();
            Image wizBtnImg = wizardRoomButton != null ? wizardRoomButton.GetComponent<Image>() : null;
            if (wizBtnImg != null && wizBtnImg.sprite != null)
            {
                backImg.sprite = wizBtnImg.sprite;
                backImg.type = wizBtnImg.type;
                backImg.color = Color.white;
                backImg.preserveAspect = true;
            }
            else
            {
                backImg.color = new Color(0.16f, 0.14f, 0.20f, 0.94f);
                Outline backOut = backObj.AddComponent<Outline>();
                backOut.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.9f);
                backOut.effectDistance = new Vector2(2f, -2f);
            }

            Button backBtn = backObj.AddComponent<Button>();
            backBtn.targetGraphic = backImg;
            backBtn.onClick.AddListener(() =>
            {
                if (!isTransitioning) StartCoroutine(CinematicZoomOutRoutine());
            });

            pathBackButtonText = CreatePathText(backObj.transform, "Label", "Haritaya Dön", 24, FontStyle.Bold,
                new Color(0.99f, 0.96f, 0.84f, 1f), Vector2.zero, new Vector2(260f, 50f), font);
            pathBackButtonText.raycastTarget = false;
            Outline backTxtOut = pathBackButtonText.GetComponent<Outline>();
            if (backTxtOut != null) backTxtOut.effectDistance = new Vector2(1.5f, -1.5f);

            islandPathOverlay.SetActive(false);
        }

        private Sprite CreateStoneDiscSprite(int number, Color topColor, Color highlightColor)
        {
            const int size = 36;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point
            };

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color groundShadow = new Color(0.03f, 0.05f, 0.07f, 0.62f);
            Color baseDark = new Color(0.24f, 0.27f, 0.32f, 1f);
            Color baseStone = new Color(0.54f, 0.58f, 0.64f, 1f);
            Color rimDark = new Color(0.10f, 0.12f, 0.16f, 1f);

            const float cx = 17.5f;
            const float shadowCy = 11.0f;
            const float baseCy = 14.0f;
            const float topCy = 20.0f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - cx) / 15.6f;
                    float dyShadow = (y - shadowCy) / 10.4f;
                    float dyBase = (y - baseCy) / 11.6f;
                    float dyTop = (y - topCy) / 11.2f;

                    float rShadow = dx * dx + dyShadow * dyShadow;
                    float rBase = dx * dx + dyBase * dyBase;
                    float rTop = dx * dx + dyTop * dyTop;

                    Color px = clear;
                    if (rShadow <= 1.0f) px = groundShadow;
                    if (rBase <= 1.0f)
                    {
                        px = rBase > 0.80f ? rimDark : (y < 12 ? baseDark : baseStone);
                    }
                    if (rTop <= 0.94f)
                    {
                        if (rTop > 0.74f) px = baseStone;
                        else if (rTop > 0.60f) px = rimDark;
                        else px = (y > 22 && x < 22) ? highlightColor : topColor;
                    }
                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            generatedTextures.Add(tex);

            Sprite sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 36f);
            generatedSprites.Add(sp);
            return sp;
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
                        pathNodeStatuses[l].text = isEn ? "COMPLETED" : "TAMAMLANDI";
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
