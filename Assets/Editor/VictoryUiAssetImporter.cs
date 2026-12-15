using System.IO;
using UnityEditor;
using UnityEngine;
using KindFall.UI;

namespace KindFall.Editor
{
    /// <summary>
    /// Assets/Resources/UI/Victory altındaki özel zafer ekranı görsellerini otomatik olarak
    /// doğru 9-slice kenarlıkları ve yüksek kalite Sprite ayarlarıyla içeri aktarır.
    /// </summary>
    [InitializeOnLoad]
    public class VictoryUiAssetImporter : AssetPostprocessor
    {
        private const string VictoryFolderPrefix = "Assets/Resources/UI/Victory/";

        static VictoryUiAssetImporter()
        {
            EditorApplication.delayCall += EnsureAllVictorySpritesConfigured;
            EditorApplication.delayCall += EnsureMysticFontAndThemeReady;
        }

        private static void EnsureMysticFontAndThemeReady()
        {
            const string mysticSdfPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/KindFallMystic_SDF.asset";
            const string themePath = "Assets/Resources/KindFallHudTheme.asset";

            bool missingSdf = !File.Exists(mysticSdfPath);
            KindFallHudTheme theme = AssetDatabase.LoadAssetAtPath<KindFallHudTheme>(themePath);
            bool themeNeedsUpdate = theme == null || theme.sdfFont == null || theme.sdfFont.name != "KindFallMystic_SDF";

            if (missingSdf || themeNeedsUpdate)
            {
                LevelBuilder.EnsureKindFallHudTheme();
            }
        }

        private static void EnsureAllVictorySpritesConfigured()
        {
            if (!Directory.Exists(VictoryFolderPrefix)) return;

            string[] files = Directory.GetFiles(VictoryFolderPrefix, "*.png");
            for (int i = 0; i < files.Length; i++)
            {
                string path = files[i].Replace('\\', '/');
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                bool needsBorder = path.EndsWith("VictoryPanelFrame.png")
                    || path.EndsWith("VictoryBtnPrimary.png")
                    || path.EndsWith("VictoryBtnSecondary.png")
                    || path.EndsWith("VictoryStatBox.png");

                if (imp.textureType != TextureImporterType.Sprite || (needsBorder && imp.spriteBorder == Vector4.zero))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(VictoryFolderPrefix)) return;

            TextureImporter imp = assetImporter as TextureImporter;
            if (imp == null) return;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100f;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;

            if (assetPath.EndsWith("VictoryPanelFrame.png"))
            {
                imp.spriteBorder = new Vector4(38f, 38f, 38f, 38f);
            }
            else if (assetPath.EndsWith("VictoryBtnPrimary.png") || assetPath.EndsWith("VictoryBtnSecondary.png"))
            {
                imp.spriteBorder = new Vector4(34f, 24f, 34f, 24f);
            }
            else if (assetPath.EndsWith("VictoryStatBox.png"))
            {
                imp.spriteBorder = new Vector4(20f, 20f, 20f, 20f);
            }
        }

        [MenuItem("KindFall/Test: Preview Level Complete Screen (Play Mode)", false, 40)]
        private static void PreviewLevelCompleteMenu()
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "KindFall Önizleme",
                    "Bölüm geçiş ekranını önizlemek için önce Play Mode'a (Cmd + P) girin, ardından bu menüye tıklayın.",
                    "Tamam");
                return;
            }

            LevelCompleteUI.Show("Level_02", unlockedNextIsland: false);
        }

        [MenuItem("KindFall/Test: Preview Game Over Screen (Play Mode)", false, 41)]
        private static void PreviewGameOverMenu()
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "KindFall Önizleme",
                    "Ölüm ekranını önizlemek için önce Play Mode'a (Cmd + P) girin, ardından bu menüye tıklayın.",
                    "Tamam");
                return;
            }

            GameOverUI.Show(fallenIsDragon: false);
        }
    }
}
