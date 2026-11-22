using System;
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
                }

                if (slot.islandImage != null)
                {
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
            if (!GameProgressManager.IsIslandUnlocked(islandIndex)) return;

            // Kilitli olmayan kara parçasına basınca doğrudan sıradaki açık bölümü (ilk açılışta 1. bölümü) başlat
            for (int l = 0; l < GameProgressManager.LevelsPerIsland; l++)
            {
                if (!GameProgressManager.IsLevelCompleted(islandIndex, l) && GameProgressManager.IsLevelUnlocked(islandIndex, l))
                {
                    string nextPlayable = GameProgressManager.GetSceneName(islandIndex, l);
                    if (GameProgressManager.SceneExistsInBuild(nextPlayable))
                    {
                        SceneManager.LoadScene(nextPlayable);
                        return;
                    }
                }
            }

            // Tüm bölümler tamamlandıysa veya doğrudan seçim gerekiyorsa 4 bölümlük paneli aç
            selectedIslandIndex = islandIndex;
            if (levelSelectPanel != null) levelSelectPanel.SetActive(true);

            if (panelTitleText != null)
            {
                panelTitleText.text = GameProgressManager.IslandNames[islandIndex];
            }
            if (panelSubtitleText != null)
            {
                panelSubtitleText.text = GameProgressManager.IslandSubtitles[islandIndex];
            }

            for (int l = 0; l < GameProgressManager.LevelsPerIsland; l++)
            {
                string sceneName = GameProgressManager.GetSceneName(islandIndex, l);
                bool levelUnlocked = GameProgressManager.IsLevelUnlocked(islandIndex, l);
                bool completed = GameProgressManager.IsLevelCompleted(islandIndex, l);
                bool sceneBuilt = GameProgressManager.SceneExistsInBuild(sceneName);

                if (levelTitleTexts[l] != null)
                {
                    levelTitleTexts[l].text = $"{islandIndex + 1}.{l + 1}  {GameProgressManager.LevelDisplayNames[islandIndex, l]}";
                }

                if (levelStatusTexts[l] != null)
                {
                    if (!levelUnlocked)
                    {
                        levelStatusTexts[l].text = "KİLİTLİ";
                        levelStatusTexts[l].color = new Color(0.75f, 0.42f, 0.42f, 1f);
                    }
                    else if (!sceneBuilt)
                    {
                        levelStatusTexts[l].text = "YAKINDA";
                        levelStatusTexts[l].color = new Color(0.72f, 0.74f, 0.80f, 1f);
                    }
                    else if (completed)
                    {
                        levelStatusTexts[l].text = "TAMAMLANDI ✓  (Tekrar Oyna)";
                        levelStatusTexts[l].color = new Color(0.45f, 1f, 0.72f, 1f);
                    }
                    else
                    {
                        levelStatusTexts[l].text = "OYNA ▶";
                        levelStatusTexts[l].color = new Color(1f, 0.88f, 0.42f, 1f);
                    }
                }

                if (levelButtons[l] != null)
                {
                    levelButtons[l].interactable = levelUnlocked && sceneBuilt;
                    Image img = levelButtons[l].GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = !levelUnlocked || !sceneBuilt
                            ? new Color(0.14f, 0.16f, 0.21f, 0.9f)
                            : (completed ? new Color(0.14f, 0.34f, 0.28f, 0.98f) : new Color(0.18f, 0.26f, 0.42f, 0.98f));
                    }
                }
            }
        }

        private void PlayLevel(int levelIndex)
        {
            if (selectedIslandIndex < 0) return;
            string sceneName = GameProgressManager.GetSceneName(selectedIslandIndex, levelIndex);
            if (GameProgressManager.SceneExistsInBuild(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
        }

        private void CloseLevelPanel()
        {
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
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
