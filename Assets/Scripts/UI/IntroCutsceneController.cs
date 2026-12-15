using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using KindFall.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KindFall.UI
{
    /// <summary>
    /// Oyun açılışındaki giriş sinematiği (VideoPlayer) sahnesini, KindFall mistik SDF
    /// altyazılarını ve gotik Geç / Skip butonunu yönetir.
    /// </summary>
    [RequireComponent(typeof(VideoPlayer))]
    public class IntroCutsceneController : MonoBehaviour
    {
        [Serializable]
        public struct SubtitleCue
        {
            public float startTime;
            public float endTime;
            [TextArea] public string englishText;
            [TextArea] public string turkishText;
        }

        [Header("Sahne Geçiş Ayarları")]
        [Tooltip("Video bittiğinde yüklenecek ana menü veya ilk sahne adı")]
        [SerializeField] private string nextSceneName = "MainMenu";

        [Tooltip("Oyuncunun videoyu atlayabilmesi için gereken minimum bekleme süresi (sn)")]
        [SerializeField] private float skipUnlockDelay = 0.6f;

        [Header("Geç Butonu Görseli (Opsiyonel)")]
        [SerializeField] private Sprite skipButtonSprite;

        [Header("Altyazı Zamanlamaları (EN / TR)")]
        [SerializeField] private SubtitleCue[] subtitles =
        {
            new SubtitleCue
            {
                startTime = 2.6f, endTime = 7.6f,
                englishText = "Your wishes are ready, my queen. The elixir of immortality is brewing.",
                turkishText = "Dilekleriniz hazır kraliçem. Ölümsüzlük iksiri kaynıyor."
            },
            new SubtitleCue
            {
                startTime = 15.8f, endTime = 20.6f,
                englishText = "I remember the fear in your eyes. Together, we...",
                turkishText = "Gözlerindeki korkuyu hatırlıyorum. Birlikte, biz..."
            }
        };

        private VideoPlayer videoPlayer;
        private float startTime;
        private bool isTransitioning;

        private KindFallFontProvider.LabelHandle subtitleLabel;
        private Button skipButton;
        private KindFallFontProvider.LabelHandle skipButtonLabel;

        private void Awake()
        {
            videoPlayer = GetComponent<VideoPlayer>();
            BuildOverlayCanvas();
        }

        private void OnEnable()
        {
            LocalizationManager.OnLanguageChanged += RefreshSkipLabel;
        }

        private void OnDisable()
        {
            LocalizationManager.OnLanguageChanged -= RefreshSkipLabel;
        }

        private void Start()
        {
            startTime = Time.time;

            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached += HandleVideoFinished;
                videoPlayer.errorReceived += HandleVideoError;
                videoPlayer.Play();
            }
            else
            {
                LoadNextScene();
            }
        }

        private void OnDestroy()
        {
            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= HandleVideoFinished;
                videoPlayer.errorReceived -= HandleVideoError;
            }
        }

        private void Update()
        {
            if (isTransitioning) return;

            UpdateSubtitleText();

            bool canSkip = Time.time - startTime >= skipUnlockDelay;
            if (skipButton != null && skipButton.gameObject.activeSelf != canSkip)
            {
                skipButton.gameObject.SetActive(canSkip);
            }

            if (canSkip && IsSkipPressed())
            {
                LoadNextScene();
            }
        }

        private void UpdateSubtitleText()
        {
            if (!subtitleLabel.IsValid || subtitles == null) return;
            double videoTime = videoPlayer != null ? videoPlayer.time : (Time.time - startTime);
            subtitleLabel.SetText(GetSubtitleAtTime((float)videoTime));
        }

        private void RefreshSkipLabel()
        {
            if (skipButtonLabel.IsValid)
            {
                skipButtonLabel.SetText($"{LocalizationManager.Get("skip_btn").ToUpperInvariant()}  »");
            }
        }

        private string GetSubtitleAtTime(float t)
        {
            bool isTr = LocalizationManager.CurrentLanguage == GameLanguage.Turkish;
            for (int i = 0; i < subtitles.Length; i++)
            {
                if (t >= subtitles[i].startTime && t <= subtitles[i].endTime)
                {
                    return isTr ? subtitles[i].turkishText : subtitles[i].englishText;
                }
            }
            return string.Empty;
        }

        private bool IsSkipPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            return keyboard != null && (keyboard.spaceKey.wasPressedThisFrame ||
                                        keyboard.enterKey.wasPressedThisFrame ||
                                        keyboard.escapeKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Space) ||
                   Input.GetKeyDown(KeyCode.Return) ||
                   Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private void HandleVideoFinished(VideoPlayer vp)
        {
            LoadNextScene();
        }

        private void HandleVideoError(VideoPlayer vp, string message)
        {
            Debug.LogWarning($"[IntroCutsceneController] Video oynatma hatası: {message}");
            LoadNextScene();
        }

        private void LoadNextScene()
        {
            if (isTransitioning) return;
            isTransitioning = true;

            if (videoPlayer != null && videoPlayer.isPlaying)
            {
                videoPlayer.Stop();
            }

            if (Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Debug.Log($"[IntroCutsceneController] Jenerik tamamlandı! '{nextSceneName}' sahnesi Build Settings'e eklendiğinde otomatik açılacak.");
            }
        }

        private void BuildOverlayCanvas()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            GameObject canvasObj = new GameObject("IntroOverlayCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Mistik SDF sinematik altyazı metni (kalın Outline olmadan keskin SDF gölge ile)
            subtitleLabel = KindFallFontProvider.CreateCrispLabel(
                canvasObj.transform, "SubtitleText", string.Empty, 32f, bold: false,
                new Color(0.99f, 0.95f, 0.84f, 1f), new Vector2(0f, 52f), new Vector2(1340f, 92f),
                overrideFont: null, characterSpacing: 1.2f, allowAutoShrink: false, minAutoSize: 22f,
                alignment: TextAnchor.MiddleCenter, anchorAndPivot: new Vector2(0.5f, 0f), wordWrap: true);

            // Sağ altta oyunla birebir uyumlu 9-slice obsidyen-altın gotik Geç / Skip butonu
            Sprite gothicBtn = Resources.Load<Sprite>("UI/Victory/VictoryBtnSecondary") ?? skipButtonSprite;

            GameObject skipObj = new GameObject("SkipButton");
            skipObj.transform.SetParent(canvasObj.transform, false);
            RectTransform skipRt = skipObj.AddComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1f, 0f);
            skipRt.anchorMax = new Vector2(1f, 0f);
            skipRt.pivot = new Vector2(1f, 0f);
            skipRt.anchoredPosition = new Vector2(-34f, 28f);
            skipRt.sizeDelta = new Vector2(196f, 54f);

            Image skipImg = skipObj.AddComponent<Image>();
            if (gothicBtn != null)
            {
                skipImg.sprite = gothicBtn;
                skipImg.type = Image.Type.Sliced;
                skipImg.color = new Color(1f, 1f, 1f, 0.95f);
            }
            else
            {
                skipImg.color = new Color(0.08f, 0.10f, 0.15f, 0.92f);
                Outline btnFrame = skipObj.AddComponent<Outline>();
                btnFrame.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.88f);
                btnFrame.effectDistance = new Vector2(2f, -2f);
            }

            skipButton = skipObj.AddComponent<Button>();
            skipButton.targetGraphic = skipImg;
            skipButton.transition = Selectable.Transition.None;
            skipButton.onClick.AddListener(LoadNextScene);

            VictoryButtonFx fx = skipObj.AddComponent<VictoryButtonFx>();
            fx.Initialize(skipImg, interactable: true, isPrimary: false);

            skipButtonLabel = KindFallFontProvider.CreateCrispLabel(
                skipObj.transform, "Label", string.Empty, 22f, bold: false,
                new Color(1f, 0.91f, 0.64f, 1f), Vector2.zero, new Vector2(146f, 40f),
                overrideFont: null, characterSpacing: 2.0f, allowAutoShrink: true, minAutoSize: 15f);

            RefreshSkipLabel();
            skipObj.SetActive(false);
        }
    }
}
