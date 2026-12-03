using TMPro;
using UnityEngine;

namespace KindFall.UI
{
    /// <summary>
    /// Tüm bölümlerde (Level_01, Level_02, Level_03...) birebir aynı HUD tasarımının ve
    /// TextMeshPro SDF fontunun kullanılmasını sağlayan ortak tema varlığı.
    /// Assets/Resources/KindFallHudTheme.asset olarak kaydedilir.
    /// </summary>
    public class KindFallHudTheme : ScriptableObject
    {
        public const string ResourceName = "KindFallHudTheme";

        [Header("HUD Çerçeve ve İkonlar")]
        public Sprite princessFrameSprite;
        public Sprite dragonFrameSprite;
        public Sprite heartFullSprite;
        public Sprite heartEmptySprite;
        public Sprite coinSprite;

        [Header("SDF Font")]
        public TMP_FontAsset sdfFont;
    }
}
