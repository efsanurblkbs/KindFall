using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KindFall.Core;

namespace KindFall.UI
{
    /// <summary>
    /// Referans piksel art stile uygun, Türkçe/İngilizce destekli Bölüm Tamamlandı geçiş menüsü.
    /// </summary>
    public class LevelCompleteUI : MonoBehaviour
    {
        private static LevelCompleteUI activeInstance;

        private string nextSceneName;
        private string currentSceneName;
        private bool unlockedNextIslandFlag;

        private Text titleText;
        private Text subtitleText;
        private Text nextBtnText;
        private Text replayBtnText;
        private Text menuBtnText;
        private Text langBtnText;

        /// <summary>
        /// Bölüm sonu menüsünü ekranda gösterir; sahnede yoksa dinamik olarak oluşturur.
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

        private void BuildAndDisplay(string nextScene, bool unlockedNextIsland)
        {
            currentSceneName = SceneManager.GetActiveScene().name;
            nextSceneName = nextScene;
            unlockedNextIslandFlag = unlockedNextIsland;

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            GameObject overlay = CreatePanel("Backdrop", transform, new Color(0.03f, 0.04f, 0.07f, 0.84f));
            StretchFull(overlay.GetComponent<RectTransform>());

            GameObject card = CreatePanel("Card", overlay.transform, new Color(0.11f, 0.13f, 0.16f, 0.98f));
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(700f, 540f);

            Outline border = card.AddComponent<Outline>();
            border.effectColor = new Color(0.84f, 0.77f, 0.58f, 0.95f);
            border.effectDistance = new Vector2(4f, -4f);

            GameObject banner = CreatePanel("HeaderBanner", card.transform, new Color(0.84f, 0.77f, 0.58f, 1f));
            RectTransform bRt = banner.GetComponent<RectTransform>();
            bRt.anchoredPosition = new Vector2(0f, 185f);
            bRt.sizeDelta = new Vector2(600f, 92f);
            Outline bOut = banner.AddComponent<Outline>();
            bOut.effectColor = new Color(0.14f, 0.11f, 0.08f, 1f);
            bOut.effectDistance = new Vector2(3f, -3f);

            titleText = CreateText(banner.transform, "Title", "", 42, FontStyle.Bold,
                new Color(0.99f, 0.97f, 0.92f, 1f), Vector2.zero, new Vector2(580f, 80f));
            Outline tOut = titleText.gameObject.AddComponent<Outline>();
            tOut.effectColor = new Color(0.16f, 0.12f, 0.09f, 1f);
            tOut.effectDistance = new Vector2(3f, -3f);

            subtitleText = CreateText(card.transform, "Subtitle", "", 22, FontStyle.Bold,
                new Color(0.95f, 0.88f, 0.62f, 1f), new Vector2(0f, 92f), new Vector2(620f, 70f));

            bool hasNext = GameProgressManager.SceneExistsInBuild(nextSceneName);
            Button nextBtn = CreateRetroButton(card.transform, "NextButton", new Vector2(0f, -5f),
                new Vector2(480f, 64f), hasNext ? new Color(0.20f, 0.36f, 0.28f, 0.95f) : new Color(0.18f, 0.19f, 0.22f, 0.8f),
                HandleNextClicked, out nextBtnText);
            nextBtn.interactable = hasNext;

            CreateRetroButton(card.transform, "ReplayButton", new Vector2(0f, -86f),
                new Vector2(480f, 64f), new Color(0.18f, 0.24f, 0.34f, 0.95f),
                HandleReplayClicked, out replayBtnText);

            bool hasMainMenu = GameProgressManager.SceneExistsInBuild("MainMenu");
            Button menuBtn = CreateRetroButton(card.transform, "MainMenuButton", new Vector2(0f, -167f),
                new Vector2(480f, 64f), new Color(0.28f, 0.20f, 0.22f, 0.95f),
                HandleMainMenuClicked, out menuBtnText);
            menuBtn.interactable = hasMainMenu;

            CreateRetroButton(card.transform, "LangButton", new Vector2(265f, 240f),
                new Vector2(120f, 38f), new Color(0.20f, 0.22f, 0.28f, 0.95f),
                () => LocalizationManager.ToggleLanguage(), out langBtnText, 18);

            RefreshTexts();
        }

        private void RefreshTexts()
        {
            bool hasNext = GameProgressManager.SceneExistsInBuild(nextSceneName);
            if (titleText != null) titleText.text = LocalizationManager.Get("level_complete");
            if (nextBtnText != null)
            {
                string lbl = hasNext ? LocalizationManager.Get("next_level") : LocalizationManager.Get("next_level_soon");
                nextBtnText.text = hasNext ? $"▷  {lbl}" : lbl;
            }
            if (replayBtnText != null) replayBtnText.text = $"▷  {LocalizationManager.Get("replay_level")}";
            if (menuBtnText != null) menuBtnText.text = $"▷  {LocalizationManager.Get("main_menu")}";
            if (langBtnText != null) langBtnText.text = LocalizationManager.CurrentLanguage == GameLanguage.Turkish ? "TR / EN" : "EN / TR";

            if (subtitleText != null)
            {
                string sub = GetReadableLevelTitle(currentSceneName);
                if (unlockedNextIslandFlag)
                {
                    sub += $"\n{LocalizationManager.Get("next_island_unlocked")}";
                }
                subtitleText.text = sub;
            }
        }

        private void HandleNextClicked()
        {
            if (GameProgressManager.SceneExistsInBuild(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
        }

        private void HandleReplayClicked()
        {
            SceneManager.LoadScene(currentSceneName);
        }

        private void HandleMainMenuClicked()
        {
            if (GameProgressManager.SceneExistsInBuild("MainMenu"))
            {
                SceneManager.LoadScene("MainMenu");
            }
        }

        private static string GetReadableLevelTitle(string sceneName)
        {
            if (GameProgressManager.TryParseSceneName(sceneName, out int island, out int level))
            {
                return $"{GameProgressManager.IslandNames[island]} — {GameProgressManager.LevelDisplayNames[island, level]}";
            }
            return sceneName;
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

        private static Text CreateText(Transform parent, string name, string content, int size, FontStyle style, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            Text txt = obj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            return txt;
        }

        private static Button CreateRetroButton(Transform parent, string name, Vector2 pos, Vector2 sizeDelta, Color bgColor, UnityEngine.Events.UnityAction onClick, out Text labelOut, int fontSize = 26)
        {
            GameObject obj = CreatePanel(name, parent, bgColor);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = obj.GetComponent<Image>();
            btn.onClick.AddListener(onClick);

            Outline outline = obj.AddComponent<Outline>();
            outline.effectColor = new Color(0.84f, 0.77f, 0.58f, 0.45f);
            outline.effectDistance = new Vector2(2f, -2f);

            labelOut = CreateText(obj.transform, "Label", "", fontSize, FontStyle.Bold,
                new Color(0.96f, 0.92f, 0.80f, 1f), Vector2.zero, sizeDelta);
            StretchFull(labelOut.GetComponent<RectTransform>());
            return btn;
        }
    }
}
