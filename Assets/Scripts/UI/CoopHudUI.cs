using System.Collections.Generic;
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
    /// Bölüm içi karanlık-fantastik piksel art Co-Op HUD:
    /// Sol üstte Prenses'in yakut kalpleri + altını, sağ üstte Ejderha'nın kalpleri + altını + stamina barı.
    /// </summary>
    public class CoopHudUI : MonoBehaviour
    {
        [Header("Piksel Art HUD Sprite'ları")]
        [SerializeField] private Sprite princessFrameSprite;
        [SerializeField] private Sprite dragonFrameSprite;
        [SerializeField] private Sprite heartFullSprite;
        [SerializeField] private Sprite heartEmptySprite;
        [SerializeField] private Sprite coinSprite;

        private readonly List<Image> princessHeartImages = new List<Image>();
        private readonly List<Image> dragonHeartImages = new List<Image>();
        private Text princessCoinsText;
        private Text dragonCoinsText;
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
            LocalizationManager.OnLanguageChanged += RefreshCoins;
        }

        private void OnDisable()
        {
            GameProgressManager.OnCoinsChanged -= RefreshCoins;
            LocalizationManager.OnLanguageChanged -= RefreshCoins;
            if (princessHealth != null) princessHealth.OnHealthChanged -= HandlePrincessHealthChanged;
            if (dragonHealth != null) dragonHealth.OnHealthChanged -= HandleDragonHealthChanged;
            if (dragonController != null) dragonController.OnStaminaChanged -= HandleDragonStaminaChanged;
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
            if (princessCoinsText != null) princessCoinsText.text = pCoins.ToString();
            if (dragonCoinsText != null) dragonCoinsText.text = dCoins.ToString();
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

            // Sol Üst: Prenses Piksel Art Plakası
            GameObject pPanel = CreateFramePanel("PrincessHudPanel", transform, princessFrameSprite, new Vector2(0f, 1f), new Vector2(22f, -18f), new Vector2(360f, 98f));
            CreateText(pPanel.transform, "Name", LocalizationManager.Get("princess"), 17, FontStyle.Bold,
                new Color(0.90f, 0.84f, 1f, 1f), new Vector2(20f, -12f), new Vector2(180f, 22f), TextAnchor.MiddleLeft);

            CreateHeartRow(pPanel.transform, princessHeartImages, startX: 20f, y: -42f, dir: 1f);
            princessCoinsText = CreateCoinCounter(pPanel.transform, coinSprite, new Vector2(290f, -52f), TextAnchor.MiddleRight);

            // Sağ Üst: Ejderha Piksel Art Plakası
            GameObject dPanel = CreateFramePanel("DragonHudPanel", transform, dragonFrameSprite, new Vector2(1f, 1f), new Vector2(-22f, -18f), new Vector2(370f, 112f));
            CreateText(dPanel.transform, "Name", LocalizationManager.Get("dragon"), 17, FontStyle.Bold,
                new Color(1f, 0.80f, 0.42f, 1f), new Vector2(-20f, -12f), new Vector2(180f, 22f), TextAnchor.MiddleRight);

            CreateHeartRow(dPanel.transform, dragonHeartImages, startX: -20f, y: -40f, dir: -1f);
            dragonCoinsText = CreateCoinCounter(dPanel.transform, coinSprite, new Vector2(-295f, -48f), TextAnchor.MiddleLeft);

            // Stamina Barı
            GameObject staminaBg = CreatePanel("StaminaBg", dPanel.transform, new Color(0.10f, 0.11f, 0.16f, 1f));
            RectTransform sBgRt = staminaBg.GetComponent<RectTransform>();
            sBgRt.anchorMin = new Vector2(0.5f, 0f);
            sBgRt.anchorMax = new Vector2(0.5f, 0f);
            sBgRt.pivot = new Vector2(0.5f, 0f);
            sBgRt.anchoredPosition = new Vector2(0f, 13f);
            sBgRt.sizeDelta = new Vector2(320f, 10f);

            GameObject staminaFillObj = CreatePanel("StaminaFill", staminaBg.transform, new Color(1f, 0.62f, 0.16f, 1f));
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
                img.sprite = heartFullSprite;
                img.preserveAspect = true;
                list.Add(img);
            }
        }

        private static Text CreateCoinCounter(Transform parent, Sprite coinSp, Vector2 pos, TextAnchor align)
        {
            bool right = align == TextAnchor.MiddleRight;
            GameObject iconObj = new GameObject("CoinIcon");
            iconObj.transform.SetParent(parent, false);
            RectTransform iRt = iconObj.AddComponent<RectTransform>();
            iRt.anchorMin = right ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            iRt.anchorMax = iRt.anchorMin;
            iRt.pivot = new Vector2(0.5f, 0.5f);
            iRt.anchoredPosition = new Vector2(right ? -34f : 34f, pos.y);
            iRt.sizeDelta = new Vector2(28f, 28f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = coinSp;
            iconImg.color = coinSp != null ? Color.white : new Color(1f, 0.84f, 0.25f, 1f);
            iconImg.preserveAspect = true;

            return CreateText(parent, "CoinCount", "0", 24, FontStyle.Bold,
                new Color(1f, 0.86f, 0.34f, 1f), new Vector2(right ? -54f : 54f, pos.y + 15f), new Vector2(90f, 32f), align);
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
            if (frameSprite != null)
            {
                img.sprite = frameSprite;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.06f, 0.08f, 0.12f, 0.88f);
                Outline goldBorder = obj.AddComponent<Outline>();
                goldBorder.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.85f);
                goldBorder.effectDistance = new Vector2(2f, -2f);
            }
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

        private static Text CreateText(Transform parent, string name, string content, int size, FontStyle style, Color color, Vector2 pos, Vector2 sizeDelta, TextAnchor anchor)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchor == TextAnchor.MiddleRight ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            rt.anchorMax = rt.anchorMin;
            rt.pivot = rt.anchorMin;
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            Text txt = obj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = anchor;

            Outline shadow = obj.AddComponent<Outline>();
            shadow.effectColor = new Color(0.03f, 0.03f, 0.05f, 1f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return txt;
        }
    }
}
