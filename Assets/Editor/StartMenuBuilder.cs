using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KindFall.UI;

namespace KindFall.Editor
{
    /// <summary>
    /// KindFall atmosferine uygun piksel art açılış ekranını (StartMenu.unity) kurar.
    /// Start Game -> IntroScene -> MainMenu (Dünya Haritası) akışını başlatır.
    /// </summary>
    public static class StartMenuBuilder
    {
        private const string StartMenuPath = "Assets/Scenes/StartMenu.unity";
        private const string StartBackdropPath = "Assets/Art/UI/StartMenuBackdrop.png";
        private const string LogoPath = "Assets/Art/UI/KindFallLogo.png";
        private const string BtnPrimaryPath = "Assets/Art/UI/MenuButton_Primary.png";
        private const string BtnNormalPath = "Assets/Art/UI/MenuButton_Normal.png";

        [MenuItem("KindFall/Build & Open StartMenu (Açılış Ekranı)", false, 19)]
        public static void BuildStartMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Sprite bgSprite = ConfigureHiResSprite(StartBackdropPath);
            Sprite logoSprite = ConfigureHiResSprite(LogoPath);
            Sprite btnPrimarySprite = ConfigureHiResSprite(BtnPrimaryPath);
            Sprite btnNormalSprite = ConfigureHiResSprite(BtnNormalPath);

            Scene startScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.11f, 1f);
            cam.orthographic = true;

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif

            GameObject canvasObj = new GameObject("StartMenuCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Arka plan (Karanlık sisli orman)
            GameObject bgObj = new GameObject("Backdrop");
            bgObj.transform.SetParent(canvasObj.transform, false);
            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.color = new Color(0.85f, 0.90f, 0.95f, 1f);
            StretchFull(bgObj.GetComponent<RectTransform>());

            // Hafif karanlık atmosfer filtresi
            GameObject tintObj = CreatePanel("AtmosphereTint", canvasObj.transform, new Color(0.03f, 0.05f, 0.09f, 0.35f));
            StretchFull(tintObj.GetComponent<RectTransform>());

            // Epik Savaşçı Arması + KINDFALL Logosu (Tam ekran ortası)
            GameObject logoObj = new GameObject("KindFallLogo");
            logoObj.transform.SetParent(canvasObj.transform, false);
            RectTransform lRt = logoObj.AddComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.5f, 0.5f);
            lRt.anchorMax = new Vector2(0.5f, 0.5f);
            lRt.pivot = new Vector2(0.5f, 0.5f);
            lRt.anchoredPosition = new Vector2(0f, 225f);
            lRt.sizeDelta = new Vector2(980f, 306f);
            Image logoImg = logoObj.AddComponent<Image>();
            logoImg.sprite = logoSprite;
            logoImg.preserveAspect = true;

            // Epik Piksel Art Menü Butonları (Zırh/Altın Çerçeveli Plakalar)
            Button startBtn = CreatePlaqueButton(canvasObj.transform, "StartButton", "▷  START GAME", new Vector2(0f, -25f), 32, btnPrimarySprite, out Text startLbl);
            Button loadBtn = CreatePlaqueButton(canvasObj.transform, "LoadButton", "LOAD", new Vector2(0f, -115f), 28, btnNormalSprite, out Text loadLbl);
            Button settingsBtn = CreatePlaqueButton(canvasObj.transform, "SettingsButton", "SETTINGS", new Vector2(0f, -205f), 28, btnNormalSprite, out Text settingsLbl);
            Button quitBtn = CreatePlaqueButton(canvasObj.transform, "QuitButton", "QUIT", new Vector2(0f, -295f), 28, btnNormalSprite, out Text quitLbl);

            // Ayarlar Paneli (Dil + Ses)
            GameObject settingsOverlay = CreatePanel("SettingsPanel", canvasObj.transform, new Color(0.02f, 0.03f, 0.06f, 0.85f));
            StretchFull(settingsOverlay.GetComponent<RectTransform>());
            GameObject sCard = CreatePanel("SettingsCard", settingsOverlay.transform, new Color(0.10f, 0.12f, 0.17f, 0.98f));
            sCard.GetComponent<RectTransform>().sizeDelta = new Vector2(620f, 440f);
            Outline sOutline = sCard.AddComponent<Outline>();
            sOutline.effectColor = new Color(0.84f, 0.77f, 0.58f, 0.9f);
            sOutline.effectDistance = new Vector2(4f, -4f);

            Text sTitle = CreateText(sCard.transform, "SettingsTitle", "AYARLAR", 40, FontStyle.Bold,
                new Color(0.84f, 0.77f, 0.58f, 1f), new Vector2(0f, 160f), new Vector2(560f, 56f));

            CreateText(sCard.transform, "LangHeader", "DİL / LANGUAGE", 22, FontStyle.Bold,
                new Color(0.88f, 0.88f, 0.94f, 1f), new Vector2(0f, 95f), new Vector2(460f, 34f));

            Button trBtn = CreateBoxButton(sCard.transform, "TurkishButton", "TÜRKÇE",
                new Vector2(-115f, 40f), new Vector2(205f, 58f), new Color(0.84f, 0.65f, 0.28f, 1f), out _);
            Button enBtn = CreateBoxButton(sCard.transform, "EnglishButton", "ENGLISH",
                new Vector2(115f, 40f), new Vector2(205f, 58f), new Color(0.20f, 0.24f, 0.34f, 1f), out _);

            Text volLbl = CreateText(sCard.transform, "VolumeLabel", "SES DÜZEYİ", 24, FontStyle.Bold,
                Color.white, new Vector2(0f, -35f), new Vector2(420f, 34f));

            Slider volSlider = CreateSimpleSlider(sCard.transform, new Vector2(0f, -80f), new Vector2(400f, 28f));

            Button closeSettingsBtn = CreateBoxButton(sCard.transform, "CloseSettingsButton", "GERİ DÖN",
                new Vector2(0f, -155f), new Vector2(260f, 56f), new Color(0.36f, 0.22f, 0.24f, 1f), out Text closeSettingsLbl);

            settingsOverlay.SetActive(false);

            StartMenuController ctrl = canvasObj.AddComponent<StartMenuController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("startGameButton").objectReferenceValue = startBtn;
            so.FindProperty("loadGameButton").objectReferenceValue = loadBtn;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("quitButton").objectReferenceValue = quitBtn;
            so.FindProperty("startLabel").objectReferenceValue = startLbl;
            so.FindProperty("loadLabel").objectReferenceValue = loadLbl;
            so.FindProperty("settingsLabel").objectReferenceValue = settingsLbl;
            so.FindProperty("quitLabel").objectReferenceValue = quitLbl;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsOverlay;
            so.FindProperty("settingsTitleText").objectReferenceValue = sTitle;
            so.FindProperty("turkishButton").objectReferenceValue = trBtn;
            so.FindProperty("englishButton").objectReferenceValue = enBtn;
            so.FindProperty("volumeLabelText").objectReferenceValue = volLbl;
            so.FindProperty("volumeSlider").objectReferenceValue = volSlider;
            so.FindProperty("closeSettingsButton").objectReferenceValue = closeSettingsBtn;
            so.FindProperty("closeSettingsText").objectReferenceValue = closeSettingsLbl;
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(StartMenuPath)!);
            EditorSceneManager.SaveScene(startScene, StartMenuPath);
            IntroSceneBuilder.EnsureSceneInBuildSettings(StartMenuPath, insertAtStart: true);
            AssetDatabase.Refresh();

            Debug.Log($"[KindFall] Açılış ekranı oluşturuldu: {StartMenuPath}");
        }

        private static Sprite ConfigureHiResSprite(string path)
        {
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Button CreatePlaqueButton(Transform parent, string name, string label, Vector2 pos, int fontSize, Sprite plaqueSprite, out Text textOut)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(460f, 74f);

            Image img = obj.AddComponent<Image>();
            img.sprite = plaqueSprite;
            img.color = Color.white;
            img.preserveAspect = true;

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.95f, 0.80f, 1f);
            cb.pressedColor = new Color(0.82f, 0.78f, 0.70f, 1f);
            btn.colors = cb;

            textOut = CreateText(obj.transform, "Label", label, fontSize, FontStyle.Bold,
                new Color(0.99f, 0.94f, 0.78f, 1f), Vector2.zero, new Vector2(400f, 64f));
            Outline shadow = textOut.gameObject.AddComponent<Outline>();
            shadow.effectColor = new Color(0.05f, 0.04f, 0.07f, 1f);
            shadow.effectDistance = new Vector2(2.5f, -2.5f);
            return btn;
        }

        private static Button CreateBoxButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bg, out Text textOut)
        {
            GameObject obj = CreatePanel(name, parent, bg);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = obj.GetComponent<Image>();
            textOut = CreateText(obj.transform, "Label", label, 24, FontStyle.Bold, Color.white, Vector2.zero, size);
            return btn;
        }

        private static Slider CreateSimpleSlider(Transform parent, Vector2 pos, Vector2 size)
        {
            GameObject root = CreatePanel("VolumeSlider", parent, new Color(0.18f, 0.20f, 0.26f, 1f));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(root.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            StretchFull(faRt);

            GameObject fill = CreatePanel("Fill", fillArea.transform, new Color(0.84f, 0.77f, 0.58f, 1f));
            RectTransform fRt = fill.GetComponent<RectTransform>();
            StretchFull(fRt);

            Slider slider = root.AddComponent<Slider>();
            slider.fillRect = fRt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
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
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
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
    }
}
