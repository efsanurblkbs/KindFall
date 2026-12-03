using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KindFall.Core;
using KindFall.Player.Common;
using KindFall.Player.Dragon;
using KindFall.Player.Princess;

namespace KindFall.UI
{
    /// <summary>
    /// Tüm bölümlerde birebir aynı görünümü sunan karanlık-fantastik Co-Op HUD:
    /// Sol üstte Prenses'in yakut kalpleri + altını, sağ üstte Ejderha'nın kalpleri + altını + stamina barı.
    /// TextMeshPro SDF font ve ortak KindFallHudTheme ile tüm bölümlerde keskin ve tutarlı çizilir.
    /// </summary>
    public class CoopHudUI : MonoBehaviour
    {
        [Header("Piksel Art HUD Sprite'ları & Font")]
        [SerializeField] private Sprite princessFrameSprite;
        [SerializeField] private Sprite dragonFrameSprite;
        [SerializeField] private Sprite heartFullSprite;
        [SerializeField] private Sprite heartEmptySprite;
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private TMP_FontAsset sdfFont;

        private readonly List<Image> princessHeartImages = new List<Image>();
        private readonly List<Image> dragonHeartImages = new List<Image>();
        private KindFallFontProvider.LabelHandle princessNameLabel;
        private KindFallFontProvider.LabelHandle dragonNameLabel;
        private KindFallFontProvider.LabelHandle princessCoinsLabel;
        private KindFallFontProvider.LabelHandle dragonCoinsLabel;
        private Image dragonStaminaFill;

        private PlayerHealth princessHealth;
        private PlayerHealth dragonHealth;
        private DragonController dragonController;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            TrySpawnForScene(SceneManager.GetActiveScene().name);
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TrySpawnForScene(scene.name);
        }

        private static void TrySpawnForScene(string sceneName)
        {
            if (!sceneName.StartsWith("Level_") && sceneName != "CoopTestScene") return;
            if (FindFirstObjectByType<CoopHudUI>() != null) return;

            GameObject hudObj = new GameObject("CoopHudUI");
            hudObj.AddComponent<CoopHudUI>();
        }

        private void Awake()
        {
            ApplyThemeDefaults();
            BuildHudCanvas();
        }

        private void Start()
        {
            BindPlayers();
            RefreshAll();
        }

        private void OnEnable()
        {
            GameProgressManager.OnCoinsChanged += RefreshCoins;
            LocalizationManager.OnLanguageChanged += RefreshLocalizedTexts;
        }

        private void OnDisable()
        {
            GameProgressManager.OnCoinsChanged -= RefreshCoins;
            LocalizationManager.OnLanguageChanged -= RefreshLocalizedTexts;
            if (princessHealth != null) princessHealth.OnHealthChanged -= HandlePrincessHealthChanged;
            if (dragonHealth != null) dragonHealth.OnHealthChanged -= HandleDragonHealthChanged;
            if (dragonController != null) dragonController.OnStaminaChanged -= HandleDragonStaminaChanged;
        }

        private void ApplyThemeDefaults()
        {
            KindFallHudTheme theme = Resources.Load<KindFallHudTheme>(KindFallHudTheme.ResourceName);
            if (theme == null) return;

            if (princessFrameSprite == null) princessFrameSprite = theme.princessFrameSprite;
            if (dragonFrameSprite == null) dragonFrameSprite = theme.dragonFrameSprite;
            if (heartFullSprite == null) heartFullSprite = theme.heartFullSprite;
            if (heartEmptySprite == null) heartEmptySprite = theme.heartEmptySprite;
            if (coinSprite == null) coinSprite = theme.coinSprite;
            if (sdfFont == null) sdfFont = theme.sdfFont;
        }

        private void BindPlayers()
        {
            PrincessController princess = FindFirstObjectByType<PrincessController>();
            if (princess != null)
            {
                princessHealth = princess.GetComponent<PlayerHealth>() ?? princess.gameObject.AddComponent<PlayerHealth>();
                princessHealth.OnHealthChanged += HandlePrincessHealthChanged;
            }

            dragonController = FindFirstObjectByType<DragonController>();
            if (dragonController != null)
            {
                dragonHealth = dragonController.GetComponent<PlayerHealth>() ?? dragonController.gameObject.AddComponent<PlayerHealth>();
                dragonHealth.OnHealthChanged += HandleDragonHealthChanged;
                dragonController.OnStaminaChanged += HandleDragonStaminaChanged;
            }
        }

        private void RefreshAll()
        {
            if (princessHealth != null) HandlePrincessHealthChanged(princessHealth.CurrentHearts, princessHealth.MaxHearts);
            if (dragonHealth != null) HandleDragonHealthChanged(dragonHealth.CurrentHearts, dragonHealth.MaxHearts);
            if (dragonController != null) HandleDragonStaminaChanged(dragonController.CurrentStamina, dragonController.MaxStamina);
            RefreshLocalizedTexts();
            RefreshCoins();
        }

        private void RefreshLocalizedTexts()
        {
            if (princessNameLabel.IsValid) princessNameLabel.SetText(LocalizationManager.Get("princess"));
            if (dragonNameLabel.IsValid) dragonNameLabel.SetText(LocalizationManager.Get("dragon"));
            RefreshCoins();
        }

        private void HandlePrincessHealthChanged(int current, int max)
        {
            UpdateHeartIcons(princessHeartImages, current, max);
        }

        private void HandleDragonHealthChanged(int current, int max)
        {
            UpdateHeartIcons(dragonHeartImages, current, max);
        }

        private void UpdateHeartIcons(List<Image> icons, int current, int max)
        {
            for (int i = 0; i < icons.Count; i++)
            {
                if (icons[i] == null) continue;
                bool activeSlot = i < max;
                icons[i].gameObject.SetActive(activeSlot);
                if (!activeSlot) continue;

                bool full = i < current;
                if (heartFullSprite != null && heartEmptySprite != null)
                {
                    icons[i].sprite = full ? heartFullSprite : heartEmptySprite;
                    icons[i].color = Color.white;
                }
                else
                {
                    icons[i].color = full ? new Color(0.92f, 0.20f, 0.30f, 1f) : new Color(0.22f, 0.24f, 0.30f, 0.9f);
                }
            }
        }

        private void HandleDragonStaminaChanged(float current, float max)
        {
            if (dragonStaminaFill != null && max > 0f)
            {
                dragonStaminaFill.fillAmount = Mathf.Clamp01(current / max);
            }
        }

        private void RefreshCoins()
        {
            int pCoins = GameProgressManager.GetCoins(isDragon: false);
            int dCoins = GameProgressManager.GetCoins(isDragon: true);
            if (princessCoinsLabel.IsValid) princessCoinsLabel.SetText(pCoins.ToString());
            if (dragonCoinsLabel.IsValid) dragonCoinsLabel.SetText(dCoins.ToString());
        }

        private void BuildHudCanvas()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Sol Üst: Prenses Gotik Plakası
            GameObject pPanel = CreateFramePanel("PrincessHudPanel", transform, princessFrameSprite,
                new Vector2(0f, 1f), new Vector2(22f, -18f), new Vector2(376f, 100f));

            princessNameLabel = KindFallFontProvider.CreateCrispLabel(
                pPanel.transform, "Name", LocalizationManager.Get("princess"), 20f, bold: true,
                new Color(0.94f, 0.90f, 1f, 1f), new Vector2(22f, -12f), new Vector2(190f, 26f),
                sdfFont, characterSpacing: 1.5f, allowAutoShrink: true, minAutoSize: 15f,
                alignment: TextAnchor.MiddleLeft, anchorAndPivot: new Vector2(0f, 1f));

            CreateHeartRow(pPanel.transform, princessHeartImages, startX: 22f, y: -48f, dir: 1f);
            princessCoinsLabel = CreateCoinCounter(pPanel.transform, coinSprite, yPos: -64f, align: TextAnchor.MiddleRight);

            // Sağ Üst: Ejderha Gotik Plakası
            GameObject dPanel = CreateFramePanel("DragonHudPanel", transform, dragonFrameSprite,
                new Vector2(1f, 1f), new Vector2(-22f, -18f), new Vector2(376f, 116f));

            dragonNameLabel = KindFallFontProvider.CreateCrispLabel(
                dPanel.transform, "Name", LocalizationManager.Get("dragon"), 20f, bold: true,
                new Color(1f, 0.82f, 0.44f, 1f), new Vector2(-22f, -12f), new Vector2(190f, 26f),
                sdfFont, characterSpacing: 1.5f, allowAutoShrink: true, minAutoSize: 15f,
                alignment: TextAnchor.MiddleRight, anchorAndPivot: new Vector2(1f, 1f));

            CreateHeartRow(dPanel.transform, dragonHeartImages, startX: -22f, y: -48f, dir: -1f);
            dragonCoinsLabel = CreateCoinCounter(dPanel.transform, coinSprite, yPos: -64f, align: TextAnchor.MiddleLeft);

            // Stamina Barı
            GameObject staminaBg = CreatePanel("StaminaBg", dPanel.transform, new Color(0.08f, 0.09f, 0.14f, 1f));
            RectTransform sBgRt = staminaBg.GetComponent<RectTransform>();
            sBgRt.anchorMin = new Vector2(0.5f, 0f);
            sBgRt.anchorMax = new Vector2(0.5f, 0f);
            sBgRt.pivot = new Vector2(0.5f, 0f);
            sBgRt.anchoredPosition = new Vector2(0f, 14f);
            sBgRt.sizeDelta = new Vector2(332f, 10f);

            Outline barFrame = staminaBg.AddComponent<Outline>();
            barFrame.effectColor = new Color(0.68f, 0.54f, 0.26f, 0.75f);
            barFrame.effectDistance = new Vector2(1f, -1f);

            GameObject staminaFillObj = CreatePanel("StaminaFill", staminaBg.transform, new Color(1f, 0.64f, 0.18f, 1f));
            RectTransform sFillRt = staminaFillObj.GetComponent<RectTransform>();
            sFillRt.anchorMin = Vector2.zero;
            sFillRt.anchorMax = Vector2.one;
            sFillRt.offsetMin = Vector2.zero;
            sFillRt.offsetMax = Vector2.zero;
            dragonStaminaFill = staminaFillObj.GetComponent<Image>();
            dragonStaminaFill.type = Image.Type.Filled;
            dragonStaminaFill.fillMethod = Image.FillMethod.Horizontal;
        }

        private void CreateHeartRow(Transform parent, List<Image> list, float startX, float y, float dir)
        {
            for (int i = 0; i < 4; i++)
            {
                GameObject hObj = new GameObject($"Heart_{i}");
                hObj.transform.SetParent(parent, false);
                RectTransform rt = hObj.AddComponent<RectTransform>();
                rt.anchorMin = dir > 0 ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
                rt.anchorMax = rt.anchorMin;
                rt.pivot = rt.anchorMin;
                rt.anchoredPosition = new Vector2(startX + dir * (i * 36f), y);
                rt.sizeDelta = new Vector2(32f, 32f);

                Image img = hObj.AddComponent<Image>();
                img.raycastTarget = false;
                img.sprite = heartFullSprite;
                img.preserveAspect = true;
                list.Add(img);
            }
        }

        private KindFallFontProvider.LabelHandle CreateCoinCounter(Transform parent, Sprite coinSp, float yPos, TextAnchor align)
        {
            bool right = align == TextAnchor.MiddleRight;

            GameObject iconObj = new GameObject("CoinIcon");
            iconObj.transform.SetParent(parent, false);
            RectTransform iRt = iconObj.AddComponent<RectTransform>();
            iRt.anchorMin = right ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            iRt.anchorMax = iRt.anchorMin;
            iRt.pivot = new Vector2(0.5f, 0.5f);
            iRt.anchoredPosition = new Vector2(right ? -34f : 34f, yPos);
            iRt.sizeDelta = new Vector2(28f, 28f);

            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.raycastTarget = false;
            iconImg.sprite = coinSp;
            iconImg.color = coinSp != null ? Color.white : new Color(1f, 0.84f, 0.25f, 1f);
            iconImg.preserveAspect = true;

            // Altın rakamını ikonla yatayda tam ortala
            GameObject labelObj = new GameObject("CoinCount");
            labelObj.transform.SetParent(parent, false);
            RectTransform lRt = labelObj.AddComponent<RectTransform>();
            Vector2 topAnchor = right ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            lRt.anchorMin = topAnchor;
            lRt.anchorMax = topAnchor;
            lRt.pivot = new Vector2(right ? 1f : 0f, 0.5f);
            lRt.anchoredPosition = new Vector2(right ? -56f : 56f, yPos);
            lRt.sizeDelta = new Vector2(100f, 34f);

            return KindFallFontProvider.CreateCrispLabel(
                labelObj.transform, "Value", "0", 26f, bold: true,
                new Color(1f, 0.88f, 0.36f, 1f), Vector2.zero, new Vector2(100f, 34f),
                sdfFont, characterSpacing: 0.6f, allowAutoShrink: true, minAutoSize: 18f,
                alignment: align, anchorAndPivot: new Vector2(0.5f, 0.5f));
        }

        private static GameObject CreateFramePanel(string name, Transform parent, Sprite frameSprite, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = obj.AddComponent<Image>();
            img.raycastTarget = false;
            if (frameSprite != null)
            {
                img.sprite = frameSprite;
                img.type = Image.Type.Sliced;
                img.color = new Color(1f, 1f, 1f, 0.96f);
            }
            else
            {
                img.color = new Color(0.06f, 0.08f, 0.12f, 0.92f);
                Outline goldBorder = obj.AddComponent<Outline>();
                goldBorder.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.88f);
                goldBorder.effectDistance = new Vector2(2f, -2f);
            }
            return obj;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.raycastTarget = false;
            img.color = color;
            return obj;
        }
    }
}
