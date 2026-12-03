using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KindFall.UI
{
    /// <summary>
    /// Oyun içi UI yazılarının (özellikle öğretici plaka ve rehberlerin) TextMeshPro SDF ile
    /// her çözünürlükte jilet gibi keskin çizilmesini sağlar. TMP Essentials henüz içeri
    /// aktarılmadıysa güvenli şekilde standart UGUI Text'e düşer.
    /// </summary>
    public static class KindFallFontProvider
    {
        public const string KindFallSdfResourcePath = "Fonts & Materials/KindFall_SDF";

        private static TMP_FontAsset cachedSdfFont;
        private static bool sdfSearchDone;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedSdfFont = null;
            sdfSearchDone = false;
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
        /// Kayıtlı KindFall_SDF (veya varsayılan TMP SDF) fontunu döndürür.
        /// </summary>
        public static TMP_FontAsset GetSdfFont(TMP_FontAsset overrideFont = null)
        {
            if (overrideFont != null && overrideFont.material != null)
            {
                return overrideFont;
            }

            if (sdfSearchDone && cachedSdfFont != null)
            {
                return cachedSdfFont;
            }

            sdfSearchDone = true;

            // TMP Settings mevcut değilse hata/uyarı üretmeden null dön
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                return null;
            }

            cachedSdfFont = Resources.Load<TMP_FontAsset>(KindFallSdfResourcePath);
            if (cachedSdfFont != null && cachedSdfFont.material != null)
            {
                return cachedSdfFont;
            }

            if (TMP_Settings.defaultFontAsset != null && TMP_Settings.defaultFontAsset.material != null)
            {
                cachedSdfFont = TMP_Settings.defaultFontAsset;
                return cachedSdfFont;
            }

            return null;
        }

        /// <summary>
        /// Verilen ebeveyn altında keskin, gölgeli, kırpılmayan bir UI metin etiketi oluşturur.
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
            float characterSpacing = 0.5f,
            bool allowAutoShrink = true,
            float minAutoSize = 14f,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            Vector2? anchorAndPivot = null)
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
                tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
                tmp.color = color;
                tmp.alignment = ToTmpAlignment(alignment);
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Overflow;
                tmp.characterSpacing = characterSpacing;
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

            // TMP henüz kurulmadıysa ScreenSpaceOverlay UGUI Text yedek yolu
            Text txt = obj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = content;
            txt.fontSize = Mathf.RoundToInt(fontSize);
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = true;
            txt.raycastTarget = false;

            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.92f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return new LabelHandle(txt);
        }

        private static TextAlignmentOptions ToTmpAlignment(TextAnchor anchor)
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
}
