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
    /// Oyun açılışındaki giriş sinematiği (VideoPlayer) sahnesini ve seçili dile göre
    /// yüksek çözünürlüklü İngilizce / Türkçe altyazı gösterimini yönetir.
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

        private Text subtitleText;
        private Button skipButton;
        private Text skipButtonText;

        private void Awake()
        {
            videoPlayer = GetComponent<VideoPlayer>();
            BuildOverlayCanvas();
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
            if (subtitleText == null || subtitles == null) return;
            double videoTime = videoPlayer != null ? videoPlayer.time : (Time.time - startTime);
            subtitleText.text = GetSubtitleAtTime((float)videoTime);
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
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame ||
                                     keyboard.enterKey.wasPressedThisFrame ||
                                     keyboard.escapeKey.wasPressedThisFrame))
            {
                return true;
            }
#endif
            return Input.GetKeyDown(KeyCode.Space) ||
                   Input.GetKeyDown(KeyCode.Return) ||
                   Input.GetKeyDown(KeyCode.Escape);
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

            // Yüksek çözünürlüklü, arkasında siyah kutu olmayan kibar altyazı metni
            GameObject subObj = new GameObject("SubtitleText");
            subObj.transform.SetParent(canvasObj.transform, false);
            RectTransform subRt = subObj.AddComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0f);
            subRt.anchorMax = new Vector2(0.5f, 0f);
            subRt.pivot = new Vector2(0.5f, 0f);
            subRt.anchoredPosition = new Vector2(0f, 44f);
            subRt.sizeDelta = new Vector2(1280f, 76f);

            subtitleText = subObj.AddComponent<Text>();
            subtitleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            subtitleText.fontSize = 26;
            subtitleText.fontStyle = FontStyle.Bold;
            subtitleText.alignment = TextAnchor.MiddleCenter;
            subtitleText.color = new Color(0.98f, 0.95f, 0.84f, 1f);
            subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            subtitleText.verticalOverflow = VerticalWrapMode.Overflow;

            Outline subOutline = subObj.AddComponent<Outline>();
            subOutline.effectColor = new Color(0f, 0f, 0f, 0.95f);
            subOutline.effectDistance = new Vector2(2f, -2f);

            // Sağ altta açılış ekranı plakasıyla uyumlu ufak, kibar Geç / Skip butonu
            GameObject skipObj = new GameObject("SkipButton");
            skipObj.transform.SetParent(canvasObj.transform, false);
            RectTransform skipRt = skipObj.AddComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1f, 0f);
            skipRt.anchorMax = new Vector2(1f, 0f);
            skipRt.pivot = new Vector2(1f, 0f);
            skipRt.anchoredPosition = new Vector2(-28f, 24f);
            skipRt.sizeDelta = new Vector2(144f, 44f);

            Image skipImg = skipObj.AddComponent<Image>();
            if (skipButtonSprite != null)
            {
                skipImg.sprite = skipButtonSprite;
                skipImg.preserveAspect = true;
            }
            else
            {
                skipImg.color = new Color(0.08f, 0.10f, 0.14f, 0.88f);
                Outline btnFrame = skipObj.AddComponent<Outline>();
                btnFrame.effectColor = new Color(0.84f, 0.68f, 0.34f, 0.78f);
                btnFrame.effectDistance = new Vector2(1.5f, -1.5f);
            }

            skipButton = skipObj.AddComponent<Button>();
            skipButton.targetGraphic = skipImg;
            skipButton.onClick.AddListener(LoadNextScene);

            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(skipObj.transform, false);
            RectTransform lblRt = lblObj.AddComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;

            skipButtonText = lblObj.AddComponent<Text>();
            skipButtonText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            skipButtonText.text = LocalizationManager.Get("skip_btn");
            skipButtonText.fontSize = 20;
            skipButtonText.fontStyle = FontStyle.Bold;
            skipButtonText.alignment = TextAnchor.MiddleCenter;
            skipButtonText.color = new Color(0.98f, 0.92f, 0.76f, 1f);

            Outline lblOut = lblObj.AddComponent<Outline>();
            lblOut.effectColor = new Color(0.04f, 0.04f, 0.06f, 1f);
            lblOut.effectDistance = new Vector2(1.5f, -1.5f);

            skipObj.SetActive(false);
        }
    }
}
