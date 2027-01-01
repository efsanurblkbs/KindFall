using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KindFall.UI
{
    /// <summary>
    /// Oyun genelinde tüm UI yazılarının KindFall'un mistik orta çağ/gotik yazı tipiyle
    /// (KindFallMystic_SDF / KindFallMystic.ttf) keskin ve tutarlı çizilmesini sağlar.
    /// </summary>
    public static class KindFallFontProvider
    {
        public const string KindFallSdfResourcePath = "Fonts & Materials/KindFallMystic_SDF";
        public const string LegacySdfResourcePath = "Fonts & Materials/KindFall_SDF";
        public const string MysticFontResourcePath = "Fonts/KindFallMystic";

        private static TMP_FontAsset cachedSdfFont;
        private static bool sdfSearchDone;
        private static Font cachedMysticFont;
        private static bool mysticFontSearchDone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedSdfFont = null;
            sdfSearchDone = false;
            cachedMysticFont = null;
            mysticFontSearchDone = false;
        }

        /// <summary>
        /// TMP veya standart Text etiketini tek arayüzden güncelleyen hafif sarmalayıcı.
        /// </summary>
        public readonly struct LabelHandle
        {
            private readonly TextMeshProUGUI tmpText;
            private readonly Text legacyText;

            public LabelHandle(TextMeshProUGUI tmp)
            {
                tmpText = tmp;
                legacyText = null;
            }

            public LabelHandle(Text legacy)
            {
                tmpText = null;
                legacyText = legacy;
            }

            public bool IsValid => tmpText != null || legacyText != null;

            public void SetText(string value)
            {
                if (tmpText != null) tmpText.text = value;
                else if (legacyText != null) legacyText.text = value;
            }
        }

        /// <summary>
        /// Oyunun mistik gotik TrueType fontunu (KindFallMystic.ttf) döndürür.
        /// </summary>
        public static Font GetMysticFont()
        {
            if (mysticFontSearchDone && cachedMysticFont != null)
            {
                return cachedMysticFont;
            }

            mysticFontSearchDone = true;
            cachedMysticFont = Resources.Load<Font>(MysticFontResourcePath);
            if (cachedMysticFont != null)
            {
                return cachedMysticFont;
            }

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>
        /// Verilen ebeveyn altındaki tüm standart UGUI Text bileşenlerine mistik fontu uygular.
        /// </summary>
        public static void ApplyMysticFontToHierarchy(Transform root)
        {
            if (root == null) return;
            Font mystic = GetMysticFont();
            if (mystic == null) return;

            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null)
                {
                    texts[i].font = mystic;
                }
            }
        }

        /// <summary>
        /// Verilen hiyerarşideki tüm eski/bulanık UGUI Text bileşenlerini (sahne referanslarını
        /// bozmadan) jilet gibi keskin TextMeshPro SDF (KindFallMystic_SDF) görseline yükseltir.
        /// </summary>
        public static void UpgradeLegacyTextsToSdf(Transform root)
        {
            if (root == null) return;

            TMP_FontAsset sdf = GetSdfFont();
            if (sdf == null)
            {
                ApplyMysticFontToHierarchy(root);
                return;
            }

            Text[] legacyTexts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < legacyTexts.Length; i++)
            {
                Text lt = legacyTexts[i];
                if (lt == null) continue;
                if (lt.GetComponent<KindFallSdfTextMirror>() != null) continue;

                KindFallSdfTextMirror mirror = lt.gameObject.AddComponent<KindFallSdfTextMirror>();
                mirror.Initialize(lt, sdf);
            }
        }

        /// <summary>
        /// Öncelikli olarak KindFallMystic_SDF fontunu, yoksa uyumlu bir SDF fontunu döndürür.
        /// </summary>
        public static TMP_FontAsset GetSdfFont(TMP_FontAsset overrideFont = null)
        {
            if (!sdfSearchDone || cachedSdfFont == null)
            {
                sdfSearchDone = true;
                if (Resources.Load<TMP_Settings>("TMP Settings") != null)
                {
                    cachedSdfFont = Resources.Load<TMP_FontAsset>(KindFallSdfResourcePath);
                }
            }

            // Her zaman yeni mistik SDF fontu varsa onu tercih et (eski sahne referanslarını otomatik yükseltir)
            if (cachedSdfFont != null && cachedSdfFont.material != null)
            {
                return cachedSdfFont;
            }

            if (overrideFont != null && overrideFont.material != null)
            {
                return overrideFont;
            }

            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                return null;
            }

            TMP_FontAsset legacySdf = Resources.Load<TMP_FontAsset>(LegacySdfResourcePath);
            if (legacySdf != null && legacySdf.material != null)
            {
                return legacySdf;
            }

            if (TMP_Settings.defaultFontAsset != null && TMP_Settings.defaultFontAsset.material != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            return null;
        }

        /// <summary>
        /// Verilen ebeveyn altında mistik yazı tipli, keskin ve kırpılmayan bir UI metin etiketi oluşturur.
        /// </summary>
        public static LabelHandle CreateCrispLabel(
            Transform parent,
            string name,
            string content,
            float fontSize,
            bool bold,
            Color color,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            TMP_FontAsset overrideFont = null,
            float characterSpacing = 0.8f,
            bool allowAutoShrink = true,
            float minAutoSize = 14f,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            Vector2? anchorAndPivot = null,
            bool wordWrap = false)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            Vector2 ap = anchorAndPivot ?? new Vector2(0.5f, 0.5f);
            rt.anchorMin = ap;
            rt.anchorMax = ap;
            rt.pivot = ap;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            TMP_FontAsset sdf = GetSdfFont(overrideFont);
            if (sdf != null)
            {
                TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
                tmp.font = sdf;
                tmp.text = content;
                tmp.fontSize = fontSize;
                // MedievalSharp zaten dolgun gotik hatlıdır; yapay Bold şişirmesi serifleri bulanıklaştırmasın
                bool isMystic = sdf.name.Contains("Mystic");
                tmp.fontStyle = (bold && !isMystic) ? FontStyles.Bold : FontStyles.Normal;
                tmp.color = color;
                tmp.alignment = ToTmpAlignment(alignment);
                tmp.textWrappingMode = wordWrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.characterSpacing = isMystic ? Mathf.Max(characterSpacing, 1.1f) : characterSpacing;
                tmp.richText = true;
                tmp.raycastTarget = false;
                if (allowAutoShrink)
                {
                    tmp.enableAutoSizing = true;
                    tmp.fontSizeMin = Mathf.Min(minAutoSize, fontSize);
                    tmp.fontSizeMax = fontSize;
                }
                return new LabelHandle(tmp);
            }

            // TMP henüz kurulmadıysa doğrudan mistik TTF ile ScreenSpaceOverlay UGUI Text
            Text txt = obj.AddComponent<Text>();
            txt.font = GetMysticFont();
            txt.text = content;
            txt.fontSize = Mathf.RoundToInt(fontSize);
            txt.fontStyle = FontStyle.Normal;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = wordWrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = true;
            txt.raycastTarget = false;

            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.92f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return new LabelHandle(txt);
        }

        internal static TextAlignmentOptions ToTmpAlignment(TextAnchor anchor)
        {
            return anchor switch
            {
                TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
                TextAnchor.UpperCenter => TextAlignmentOptions.Top,
                TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
                TextAnchor.MiddleLeft => TextAlignmentOptions.MidlineLeft,
                TextAnchor.MiddleRight => TextAlignmentOptions.MidlineRight,
                TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
                TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
                TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
                _ => TextAlignmentOptions.Center
            };
        }
    }

    /// <summary>
    /// Sahnede kayıtlı eski UGUI Text bileşenlerini referanslarını kırmadan gizler ve
    /// üstünde birebir senkronize, jilet gibi keskin TextMeshPro SDF metni çizer.
    /// </summary>
    public class KindFallSdfTextMirror : MonoBehaviour
    {
        private Text legacyText;
        private TextMeshProUGUI tmpText;
        private string lastSyncedText;
        private Color lastSyncedColor;
        private int lastSyncedSize = -1;
        private HorizontalWrapMode lastSyncedWrap = (HorizontalWrapMode)(-1);
        private TextAnchor lastSyncedAlignment = (TextAnchor)(-1);

        public void Initialize(Text source, TMP_FontAsset sdfFont)
        {
            legacyText = source;
            if (legacyText == null || sdfFont == null) return;

            // Bulanıklaştıran eski Text ve kalın Outline/Shadow bileşenlerini kapat
            legacyText.enabled = false;
            BaseMeshEffect[] effects = legacyText.GetComponents<BaseMeshEffect>();
            for (int i = 0; i < effects.Length; i++)
            {
                effects[i].enabled = false;
            }

            GameObject child = new GameObject("SdfMirrorLabel");
            child.transform.SetParent(legacyText.transform, false);
            RectTransform rt = child.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            tmpText = child.AddComponent<TextMeshProUGUI>();
            tmpText.font = sdfFont;
            bool isMystic = sdfFont.name.Contains("Mystic");
            tmpText.fontStyle = (!isMystic && (legacyText.fontStyle == FontStyle.Bold || legacyText.fontStyle == FontStyle.BoldAndItalic))
                ? FontStyles.Bold
                : FontStyles.Normal;
            tmpText.alignment = KindFallFontProvider.ToTmpAlignment(legacyText.alignment);
            tmpText.textWrappingMode = legacyText.horizontalOverflow == HorizontalWrapMode.Wrap
                ? TextWrappingModes.Normal
                : TextWrappingModes.NoWrap;
            tmpText.overflowMode = TextOverflowModes.Overflow;
            tmpText.characterSpacing = isMystic ? 1.4f : 0.6f;
            tmpText.richText = legacyText.supportRichText;
            tmpText.raycastTarget = false;

            SyncNow();
        }

        private void OnEnable()
        {
            SyncNow();
        }

        private void LateUpdate()
        {
            SyncNow();
        }

        private void SyncNow()
        {
            if (legacyText == null || tmpText == null) return;

            if (lastSyncedText != legacyText.text)
            {
                lastSyncedText = legacyText.text;
                tmpText.text = lastSyncedText;
            }

            if (lastSyncedColor != legacyText.color)
            {
                lastSyncedColor = legacyText.color;
                tmpText.color = lastSyncedColor;
            }

            if (lastSyncedSize != legacyText.fontSize)
            {
                lastSyncedSize = legacyText.fontSize;
                tmpText.fontSize = lastSyncedSize;
            }

            if (lastSyncedWrap != legacyText.horizontalOverflow)
            {
                lastSyncedWrap = legacyText.horizontalOverflow;
                tmpText.textWrappingMode = lastSyncedWrap == HorizontalWrapMode.Wrap
                    ? TextWrappingModes.Normal
                    : TextWrappingModes.NoWrap;
            }

            if (lastSyncedAlignment != legacyText.alignment)
            {
                lastSyncedAlignment = legacyText.alignment;
                tmpText.alignment = KindFallFontProvider.ToTmpAlignment(lastSyncedAlignment);
            }
        }
    }
}
