using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using KindFall.Core;

namespace KindFall.UI
{
    /// <summary>
    /// Piksel art açılış ekranını (Start Game, Load, Settings, Quit + TR/EN dil seçimi) yönetir.
    /// Start Game seçildiğinde giriş jeneriğini (IntroScene) başlatır.
    /// </summary>
    public class StartMenuController : MonoBehaviour
    {
        [Header("Ana Menü Butonları")]
        [SerializeField] private Button startGameButton;
        [SerializeField] private Button loadGameButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Buton Etiketleri")]
        [SerializeField] private Text startLabel;
        [SerializeField] private Text loadLabel;
        [SerializeField] private Text settingsLabel;
        [SerializeField] private Text quitLabel;

        [Header("Ayarlar Paneli")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Text settingsTitleText;
        [SerializeField] private Button languageButton;
        [SerializeField] private Text languageButtonText;
        [SerializeField] private Button turkishButton;
        [SerializeField] private Button englishButton;
        [SerializeField] private Text volumeLabelText;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Text closeSettingsText;

        private void Awake()
        {
            KindFallFontProvider.UpgradeLegacyTextsToSdf(transform);
            AttachHoverEffect(startGameButton, isPrimary: true);
            AttachHoverEffect(loadGameButton, isPrimary: false);
            AttachHoverEffect(settingsButton, isPrimary: false);
            AttachHoverEffect(quitButton, isPrimary: false);

            if (startGameButton != null) startGameButton.onClick.AddListener(HandleStartGame);
            if (loadGameButton != null) loadGameButton.onClick.AddListener(HandleLoadGame);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (quitButton != null) quitButton.onClick.AddListener(HandleQuit);
            if (languageButton != null) languageButton.onClick.AddListener(ToggleLanguage);
            if (turkishButton != null) turkishButton.onClick.AddListener(() => LocalizationManager.CurrentLanguage = GameLanguage.Turkish);
            if (englishButton != null) englishButton.onClick.AddListener(() => LocalizationManager.CurrentLanguage = GameLanguage.English);
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(CloseSettings);

            if (volumeSlider != null)
            {
                volumeSlider.value = AudioListener.volume;
                volumeSlider.onValueChanged.AddListener(val => AudioListener.volume = val);
            }
        }

        private void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += RefreshLocalizedTexts;
            RefreshLocalizedTexts();
            CloseSettings();
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= RefreshLocalizedTexts;
        }

        private void HandleStartGame()
        {
            if (GameProgressManager.SceneExistsInBuild("IntroScene"))
            {
                SceneManager.LoadScene("IntroScene");
            }
            else if (GameProgressManager.SceneExistsInBuild("MainMenu"))
            {
                SceneManager.LoadScene("MainMenu");
            }
        }

        private void HandleLoadGame()
        {
            if (GameProgressManager.SceneExistsInBuild("MainMenu"))
            {
                SceneManager.LoadScene("MainMenu");
            }
        }

        private void OpenSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        private void CloseSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void ToggleLanguage()
        {
            LocalizationManager.ToggleLanguage();
        }

        private void HandleQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void AttachHoverEffect(Button btn, bool isPrimary)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img == null) return;
            btn.transition = Selectable.Transition.None;
            VictoryButtonFx fx = btn.gameObject.GetComponent<VictoryButtonFx>() ?? btn.gameObject.AddComponent<VictoryButtonFx>();
            fx.Initialize(img, btn.interactable, isPrimary);
        }

        private void RefreshLocalizedTexts()
        {
            if (startLabel != null) startLabel.text = $"»  {LocalizationManager.Get("start_game")}";
            if (loadLabel != null) loadLabel.text = LocalizationManager.Get("load_game");
            if (settingsLabel != null) settingsLabel.text = LocalizationManager.Get("settings");
            if (quitLabel != null) quitLabel.text = LocalizationManager.Get("quit_game");
            if (settingsTitleText != null) settingsTitleText.text = LocalizationManager.Get("settings_title");
            if (languageButtonText != null) languageButtonText.text = LocalizationManager.Get("language_label");
            if (volumeLabelText != null) volumeLabelText.text = LocalizationManager.Get("volume_label");
            if (closeSettingsText != null) closeSettingsText.text = LocalizationManager.Get("back");

            bool isTr = LocalizationManager.CurrentLanguage == GameLanguage.Turkish;
            if (turkishButton != null && turkishButton.targetGraphic is Image trImg)
            {
                trImg.color = isTr ? new Color(0.84f, 0.65f, 0.28f, 1f) : new Color(0.20f, 0.24f, 0.34f, 1f);
            }
            if (englishButton != null && englishButton.targetGraphic is Image enImg)
            {
                enImg.color = !isTr ? new Color(0.84f, 0.65f, 0.28f, 1f) : new Color(0.20f, 0.24f, 0.34f, 1f);
            }
        }
    }
}
