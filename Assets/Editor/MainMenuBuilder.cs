using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KindFall.Core;
using KindFall.UI;

namespace KindFall.Editor
{
    /// <summary>
    /// 5 kara parçalı (her birinde 4 bölüm) Dünya Haritası Ana Menü sahnesini (MainMenu.unity) kurar.
    /// </summary>
    public static class MainMenuBuilder
    {
        private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        private const string IntroScenePath = "Assets/Scenes/IntroScene.unity";
        private const string UiArtDir = "Assets/Art/UI";

        [MenuItem("KindFall/Build & Open MainMenu (Dünya Haritası)", false, 20)]
        public static void BuildMainMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Sprite bgSprite = ConfigureUiSprite($"{UiArtDir}/WorldMapBg.png", 100f, readable: false);
            Sprite btnPlaqueSprite = ConfigureUiSprite($"{UiArtDir}/MenuButton_Normal.png", 100f, readable: false);
            Sprite padlockSprite = ConfigureUiSprite($"{UiArtDir}/GothicPadlock.png", 100f, readable: false);
            Sprite[] islandSprites = new Sprite[GameProgressManager.IslandCount];
            for (int i = 0; i < GameProgressManager.IslandCount; i++)
            {
                islandSprites[i] = ConfigureUiSprite($"{UiArtDir}/Island_{i}.png", 100f, readable: true);
            }

            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Kamera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.11f, 1f);
            cam.orthographic = true;

            // EventSystem
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            esObj.AddComponent<StandaloneInputModule>();
#endif

            // Canvas
            GameObject canvasObj = new GameObject("WorldMapCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            // Arka plan
            GameObject bgObj = CreateImageObj("WorldMapBackground", canvasObj.transform, bgSprite, new Color(0.9f, 0.95f, 1f, 1f));
            StretchFull(bgObj.GetComponent<RectTransform>());

            // Sol Üst Köşe: Başlangıç (Ana) Menüsüne geri dönme butonu
            GameObject backStartObj = new GameObject("BackToStartMenuButton");
            backStartObj.transform.SetParent(canvasObj.transform, false);
            RectTransform backStartRt = backStartObj.AddComponent<RectTransform>();
            backStartRt.anchorMin = new Vector2(0f, 1f);
            backStartRt.anchorMax = new Vector2(0f, 1f);
            backStartRt.pivot = new Vector2(0.5f, 0.5f);
            backStartRt.anchoredPosition = new Vector2(168f, -53f);
            backStartRt.sizeDelta = new Vector2(280f, 58f);

            Image backStartImg = backStartObj.AddComponent<Image>();
            backStartImg.sprite = btnPlaqueSprite;
            backStartImg.preserveAspect = true;
            Button backStartBtn = backStartObj.AddComponent<Button>();
            backStartBtn.targetGraphic = backStartImg;

            Text backStartTxt = CreateText(backStartObj.transform, "Label", "«  Main Menu", 22, FontStyle.Bold,
                new Color(0.99f, 0.94f, 0.78f, 1f), Vector2.zero, new Vector2(250f, 50f));
            Outline backStartOut = backStartTxt.gameObject.AddComponent<Outline>();
            backStartOut.effectColor = new Color(0.05f, 0.04f, 0.07f, 1f);
            backStartOut.effectDistance = new Vector2(2f, -2f);

            // Sağ Üst Köşe: Açılış ekranıyla aynı stilde epik Büyücü Odası butonu (Coin bilgisi sadece Büyücü Odası içinde!)
            GameObject wizBtnObj = new GameObject("WizardRoomButton");
            wizBtnObj.transform.SetParent(canvasObj.transform, false);
            RectTransform wizRt = wizBtnObj.AddComponent<RectTransform>();
            wizRt.anchorMin = new Vector2(1f, 1f);
            wizRt.anchorMax = new Vector2(1f, 1f);
            wizRt.pivot = new Vector2(1f, 1f);
            wizRt.anchoredPosition = new Vector2(-28f, -24f);
            wizRt.sizeDelta = new Vector2(280f, 58f);

            Image wizBtnImg = wizBtnObj.AddComponent<Image>();
            wizBtnImg.sprite = btnPlaqueSprite;
            wizBtnImg.preserveAspect = true;
            Button wizardBtn = wizBtnObj.AddComponent<Button>();
            wizardBtn.targetGraphic = wizBtnImg;

            Text wizardBtnTxt = CreateText(wizBtnObj.transform, "Label", "Wizard Room", 22, FontStyle.Bold,
                new Color(0.99f, 0.94f, 0.78f, 1f), Vector2.zero, new Vector2(250f, 50f));
            Outline wizTxtOut = wizardBtnTxt.gameObject.AddComponent<Outline>();
            wizTxtOut.effectColor = new Color(0.05f, 0.04f, 0.07f, 1f);
            wizTxtOut.effectDistance = new Vector2(2f, -2f);

            // 5 Parçaya Bölünmüş Ana Kara (Tümü aynı 1440x916 merkez çerçevesinde kilitlenir)
            Vector2[] labelOffsets =
            {
                new Vector2(-95f, -35f),    // 0: Merkez-Sol Zümrüt Orman
                new Vector2(260f, 155f),    // 1: Sağ Üst Buzul Zirveleri
                new Vector2(-345f, 165f),   // 2: Sol Üst Kızıl Kanyon
                new Vector2(-310f, -185f),  // 3: Sol Alt Çöl & Lav
                new Vector2(295f, -155f)    // 4: Sağ Alt Karanlık Hisar
            };

            WorldMapMenuController menuCtrl = canvasObj.AddComponent<WorldMapMenuController>();
            SerializedObject mSO = new SerializedObject(menuCtrl);
            SerializedProperty slotsProp = mSO.FindProperty("islandSlots");
            slotsProp.arraySize = GameProgressManager.IslandCount;

            for (int i = 0; i < GameProgressManager.IslandCount; i++)
            {
                GameObject slotObj = new GameObject($"IslandSlot_{i}");
                slotObj.transform.SetParent(canvasObj.transform, false);
                RectTransform sRt = slotObj.AddComponent<RectTransform>();
                sRt.anchoredPosition = new Vector2(0f, -10f);
                sRt.sizeDelta = new Vector2(1440f, 916f);

                Image islandImg = slotObj.AddComponent<Image>();
                islandImg.sprite = islandSprites[i];
                islandImg.color = Color.white;
                islandImg.preserveAspect = true;
                islandImg.alphaHitTestMinimumThreshold = 0.1f;

                Button btn = slotObj.AddComponent<Button>();
                btn.targetGraphic = islandImg;

                GameObject labelBg = CreatePanel("LabelBg", slotObj.transform, new Color(0.05f, 0.07f, 0.11f, 0.72f));
                RectTransform lRt = labelBg.GetComponent<RectTransform>();
                lRt.anchoredPosition = labelOffsets[i];
                lRt.sizeDelta = new Vector2(216f, 48f);
                Outline lOut = labelBg.AddComponent<Outline>();
                lOut.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.55f);
                lOut.effectDistance = new Vector2(1.5f, -1.5f);

                Text titleTxt = CreateText(labelBg.transform, "Title", GameProgressManager.IslandNames[i], 16, FontStyle.Bold,
                    Color.white, new Vector2(0f, 10f), new Vector2(208f, 22f));
                Text statusTxt = CreateText(labelBg.transform, "Status", "0 / 4", 15, FontStyle.Bold,
                    new Color(1f, 0.88f, 0.48f, 1f), new Vector2(0f, -11f), new Vector2(208f, 20f));

                // Kilitli kara parçalarında sadece şık gotik kilit + bölüm sayısı (0 / 4) görünür
                GameObject lockBadge = new GameObject("LockBadge");
                lockBadge.transform.SetParent(slotObj.transform, false);
                RectTransform lockRt = lockBadge.AddComponent<RectTransform>();
                lockRt.anchoredPosition = labelOffsets[i];
                lockRt.sizeDelta = new Vector2(100f, 92f);

                GameObject lockIconObj = CreateImageObj("LockIcon", lockBadge.transform, padlockSprite, Color.white);
                RectTransform liRt = lockIconObj.GetComponent<RectTransform>();
                liRt.anchoredPosition = new Vector2(0f, 14f);
                liRt.sizeDelta = new Vector2(44f, 52f);
                lockIconObj.GetComponent<Image>().preserveAspect = true;

                Text lockCountTxt = CreateText(lockBadge.transform, "LockCount", "0 / 4", 18, FontStyle.Bold,
                    new Color(0.98f, 0.90f, 0.68f, 1f), new Vector2(0f, -26f), new Vector2(96f, 26f));
                Outline lcOut = lockCountTxt.gameObject.AddComponent<Outline>();
                lcOut.effectColor = new Color(0.04f, 0.04f, 0.06f, 1f);
                lcOut.effectDistance = new Vector2(1.5f, -1.5f);

                SerializedProperty el = slotsProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("button").objectReferenceValue = btn;
                el.FindPropertyRelative("islandImage").objectReferenceValue = islandImg;
                el.FindPropertyRelative("titleText").objectReferenceValue = titleTxt;
                el.FindPropertyRelative("statusText").objectReferenceValue = statusTxt;
                el.FindPropertyRelative("lockBadge").objectReferenceValue = lockBadge;
            }

            // 4 Bölümlü Seçim Paneli (Popup)
            GameObject panelOverlay = CreatePanel("LevelSelectPanel", canvasObj.transform, new Color(0.02f, 0.03f, 0.06f, 0.82f));
            StretchFull(panelOverlay.GetComponent<RectTransform>());

            GameObject card = CreatePanel("Card", panelOverlay.transform, new Color(0.09f, 0.11f, 0.16f, 0.98f));
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.sizeDelta = new Vector2(760f, 620f);
            Outline cardOutline = card.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.35f, 0.82f, 0.62f, 0.85f);
            cardOutline.effectDistance = new Vector2(3f, -3f);

            Text pTitle = CreateText(card.transform, "PanelTitle", "1. Zümrüt Orman", 34, FontStyle.Bold,
                new Color(0.60f, 1f, 0.80f, 1f), new Vector2(0f, 240f), new Vector2(700f, 50f));
            Text pSub = CreateText(card.transform, "PanelSubtitle", "Saray Zindanlarından Kaçış", 20, FontStyle.Normal,
                new Color(0.80f, 0.84f, 0.90f, 1f), new Vector2(0f, 195f), new Vector2(700f, 36f));

            SerializedProperty lvlBtnsProp = mSO.FindProperty("levelButtons");
            SerializedProperty lvlTitlesProp = mSO.FindProperty("levelTitleTexts");
            SerializedProperty lvlStatsProp = mSO.FindProperty("levelStatusTexts");
            lvlBtnsProp.arraySize = GameProgressManager.LevelsPerIsland;
            lvlTitlesProp.arraySize = GameProgressManager.LevelsPerIsland;
            lvlStatsProp.arraySize = GameProgressManager.LevelsPerIsland;

            for (int l = 0; l < GameProgressManager.LevelsPerIsland; l++)
            {
                float y = 105f - l * 92f;
                Button lBtn = CreateButton(card.transform, $"LevelBtn_{l}", "", new Vector2(0f, y), new Vector2(640f, 76f),
                    new Color(0.18f, 0.25f, 0.38f, 1f));
                Text oldLbl = lBtn.GetComponentInChildren<Text>();
                if (oldLbl != null) Object.DestroyImmediate(oldLbl.gameObject);

                Text lTitle = CreateText(lBtn.transform, "LevelTitle", $"Bölüm {l + 1}", 22, FontStyle.Bold,
                    Color.white, new Vector2(-120f, 0f), new Vector2(360f, 60f));
                lTitle.alignment = TextAnchor.MiddleLeft;

                Text lStatus = CreateText(lBtn.transform, "LevelStatus", "OYNA", 19, FontStyle.Bold,
                    new Color(1f, 0.88f, 0.42f, 1f), new Vector2(185f, 0f), new Vector2(230f, 60f));
                lStatus.alignment = TextAnchor.MiddleRight;

                lvlBtnsProp.GetArrayElementAtIndex(l).objectReferenceValue = lBtn;
                lvlTitlesProp.GetArrayElementAtIndex(l).objectReferenceValue = lTitle;
                lvlStatsProp.GetArrayElementAtIndex(l).objectReferenceValue = lStatus;
            }

            Button closeBtn = CreateButton(card.transform, "CloseButton", "Haritaya Dön", new Vector2(0f, -248f),
                new Vector2(260f, 54f), new Color(0.32f, 0.22f, 0.26f, 1f));

            panelOverlay.SetActive(false);

            // Geçici Büyücü Odası Paneli
            GameObject wizardOverlay = CreatePanel("WizardRoomPanel", canvasObj.transform, new Color(0.02f, 0.03f, 0.06f, 0.84f));
            StretchFull(wizardOverlay.GetComponent<RectTransform>());
            GameObject wizCard = CreatePanel("WizardCard", wizardOverlay.transform, new Color(0.11f, 0.09f, 0.17f, 0.98f));
            wizCard.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 420f);
            Outline wizOutline = wizCard.AddComponent<Outline>();
            wizOutline.effectColor = new Color(0.68f, 0.45f, 1f, 0.85f);
            wizOutline.effectDistance = new Vector2(3f, -3f);

            Text wizTitle = CreateText(wizCard.transform, "WizTitle", "WIZARD CHAMBER (COMING SOON)", 34, FontStyle.Bold,
                new Color(0.84f, 0.68f, 1f, 1f), new Vector2(0f, 130f), new Vector2(620f, 56f));
            Text wizBalance = CreateText(wizCard.transform, "WizBalance", "Princess Gold: 0   |   Dragon Gold: 0", 24, FontStyle.Bold,
                new Color(1f, 0.86f, 0.36f, 1f), new Vector2(0f, 45f), new Vector2(620f, 42f));
            Text wizDesc = CreateText(wizCard.transform, "WizDesc",
                "Use the gold collected separately by Princess & Dragon\nto buy extra hearts and special abilities for the next level.",
                22, FontStyle.Normal, new Color(0.86f, 0.88f, 0.94f, 1f), new Vector2(0f, -40f), new Vector2(620f, 110f));
            Button closeWizBtn = CreateButton(wizCard.transform, "CloseWizButton", "Back to Map", new Vector2(0f, -145f),
                new Vector2(260f, 54f), new Color(0.32f, 0.22f, 0.38f, 1f));
            Text closeWizTxt = closeWizBtn.GetComponentInChildren<Text>();
            wizardOverlay.SetActive(false);

            mSO.FindProperty("levelSelectPanel").objectReferenceValue = panelOverlay;
            mSO.FindProperty("panelTitleText").objectReferenceValue = pTitle;
            mSO.FindProperty("panelSubtitleText").objectReferenceValue = pSub;
            mSO.FindProperty("closePanelButton").objectReferenceValue = closeBtn;
            mSO.FindProperty("backToStartButton").objectReferenceValue = backStartBtn;
            mSO.FindProperty("backToStartButtonText").objectReferenceValue = backStartTxt;
            mSO.FindProperty("wizardRoomButton").objectReferenceValue = wizardBtn;
            mSO.FindProperty("wizardRoomButtonText").objectReferenceValue = wizardBtnTxt;
            mSO.FindProperty("wizardRoomPanel").objectReferenceValue = wizardOverlay;
            mSO.FindProperty("wizardRoomTitleText").objectReferenceValue = wizTitle;
            mSO.FindProperty("wizardRoomBalanceText").objectReferenceValue = wizBalance;
            mSO.FindProperty("wizardRoomDescText").objectReferenceValue = wizDesc;
            mSO.FindProperty("closeWizardRoomButton").objectReferenceValue = closeWizBtn;
            mSO.FindProperty("closeWizardRoomText").objectReferenceValue = closeWizTxt;
            mSO.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(MainMenuPath)!);
            EditorSceneManager.SaveScene(menuScene, MainMenuPath);
            IntroSceneBuilder.EnsureSceneInBuildSettings(MainMenuPath, insertAtStart: false);

            // IntroScene artık MainMenu'ye yönlendirsin
            UpdateIntroTargetScene();

            AssetDatabase.Refresh();
            Debug.Log($"[KindFall] 5 Kara Parçalı Dünya Haritası Ana Menüsü oluşturuldu: {MainMenuPath}");
        }

        private static void UpdateIntroTargetScene()
        {
            if (!File.Exists(IntroScenePath)) return;
            Scene current = SceneManager.GetActiveScene();
            string currentPath = current.path;

            Scene intro = EditorSceneManager.OpenScene(IntroScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in intro.GetRootGameObjects())
            {
                IntroCutsceneController ctrl = root.GetComponentInChildren<IntroCutsceneController>(true);
                if (ctrl != null)
                {
                    SerializedObject so = new SerializedObject(ctrl);
                    so.FindProperty("nextSceneName").stringValue = "MainMenu";
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorSceneManager.SaveScene(intro);
                    break;
                }
            }
            EditorSceneManager.CloseScene(intro, true);
            if (!string.IsNullOrEmpty(currentPath))
            {
                EditorSceneManager.OpenScene(currentPath, OpenSceneMode.Single);
            }
        }

        private static void CreateConnectorLine(Transform parent, string name, Vector2 a, Vector2 b)
        {
            GameObject line = CreatePanel(name, parent, new Color(0.75f, 0.85f, 1f, 0.22f));
            RectTransform rt = line.GetComponent<RectTransform>();
            Vector2 dir = b - a;
            rt.anchoredPosition = (a + b) * 0.5f;
            rt.sizeDelta = new Vector2(dir.magnitude, 6f);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private static Sprite ConfigureUiSprite(string path, float ppu, bool readable)
        {
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.isReadable = readable;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static GameObject CreateImageObj(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return obj;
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
            txt.font = KindFallFontProvider.GetMysticFont();
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 sizeDelta, Color bgColor)
        {
            GameObject obj = CreatePanel(name, parent, bgColor);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = obj.GetComponent<Image>();

            Outline outline = obj.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.25f);
            outline.effectDistance = new Vector2(2f, -2f);

            Text txt = CreateText(obj.transform, "Label", label, 22, FontStyle.Bold, Color.white, Vector2.zero, sizeDelta);
            StretchFull(txt.GetComponent<RectTransform>());
            return btn;
        }
    }
}
