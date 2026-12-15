using System;
using System.Collections.Generic;
using UnityEngine;

namespace KindFall.Core
{
    /// <summary>
    /// 5 kara parçası ve her birinde 4 bölüm (toplam 20 bölüm) için ilerleme ve kilit açma durumunu yönetir.
    /// İlerleme ve toplanan tek seferlik altınlar PlayerPrefs üzerinde saklanır.
    /// </summary>
    public static class GameProgressManager
    {
        public const int IslandCount = 5;
        public const int LevelsPerIsland = 4;

        private const string CompletedKeyPrefix = "KindFall_LevelCompleted_";
        private const string PrincessGoldKey = "KindFall_PrincessGold";
        private const string DragonGoldKey = "KindFall_DragonGold";
        private const string CollectedCoinsKey = "KindFall_CollectedCoinIds";

        private static HashSet<string> collectedCoinIds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCaches()
        {
            collectedCoinIds = null;
        }

        /// <summary>
        /// 5 kara parçasının görünen adları.
        /// </summary>
        public static readonly string[] IslandNames =
        {
            "1. Zümrüt Orman & Zindanlar",
            "2. Sisli Simya Bataklığı",
            "3. Kızıl Kanyon Harabeleri",
            "4. Bazalt Ejderha Ocağı",
            "5. Karanlık Hisar"
        };

        /// <summary>
        /// Her kara parçası için alt başlık / tema açıklaması.
        /// </summary>
        public static readonly string[] IslandSubtitles =
        {
            "Saray Zindanlarından Kaçış",
            "Yosunlu Köprü ve İksir Harabeleri",
            "Kadim Sütunlar ve Ateş Tuzakları",
            "Karanlık Bazalt ve Magma Akıntıları",
            "Son Yüzleşme"
        };

        /// <summary>
        /// Tüm 20 bölümün görünen Türkçe adları.
        /// </summary>
        public static readonly string[,] LevelDisplayNames =
        {
            { "Saray Zindanları: Giriş", "Zindandan Kaçış", "Gizli Mahzen", "Avlu Muhafızları" },
            { "Buzul Geçidi", "Donmuş Köprü", "Kristal Mağarası", "Zirve Kapısı" },
            { "Kızıl Vadi", "Harabe Kuleler", "Lav Kemerleri", "Kanyon Mabedi" },
            { "Kum Fırtınası", "Batık Tapınak", "Magma Ocağı", "Güneş Sunakları" },
            { "Dış Surlar", "Gölge Kulesi", "Ejderha Tahtı", "Büyük Final" }
        };

        public static string GetIslandName(int index)
        {
            string[] en =
            {
                "1. Emerald Forest",
                "2. Misty Alchemist Swamp",
                "3. Crimson Canyon",
                "4. Basalt Dragon Forge",
                "5. Dark Citadel"
            };
            return LocalizationManager.CurrentLanguage == GameLanguage.English ? en[index] : IslandNames[index];
        }

        public static string GetIslandSubtitle(int index)
        {
            string[] en =
            {
                "Escape from the Palace Dungeons",
                "Mossy Bridges & Elixir Ruins",
                "Ancient Pillars & Fire Traps",
                "Dark Basalt & Magma Streams",
                "The Final Confrontation"
            };
            return LocalizationManager.CurrentLanguage == GameLanguage.English ? en[index] : IslandSubtitles[index];
        }

        public static string GetLevelDisplayName(int island, int level)
        {
            string[,] en =
            {
                { "Palace Dungeons: Entry", "Dungeon Escape", "Hidden Vault", "Courtyard Guards" },
                { "Glacier Pass", "Frozen Bridge", "Crystal Cavern", "Summit Gate" },
                { "Crimson Valley", "Ruined Towers", "Lava Arches", "Canyon Shrine" },
                { "Sandstorm", "Sunken Temple", "Magma Forge", "Sun Altars" },
                { "Outer Walls", "Shadow Spire", "Dragon Throne", "Grand Finale" }
            };
            return LocalizationManager.CurrentLanguage == GameLanguage.English ? en[island, level] : LevelDisplayNames[island, level];
        }

        /// <summary>
        /// İlerleme değiştiğinde (bölüm tamamlandığında veya sıfırlandığında) tetiklenir.
        /// </summary>
        public static event Action OnProgressChanged;

        /// <summary>
        /// Prenses veya Ejderha'nın altın miktarı değiştiğinde tetiklenir.
        /// </summary>
        public static event Action OnCoinsChanged;

        /// <summary>
        /// Prenses veya Ejderha için biriken altın miktarını döner.
        /// </summary>
        public static int GetCoins(bool isDragon)
        {
            return PlayerPrefs.GetInt(isDragon ? DragonGoldKey : PrincessGoldKey, 0);
        }

        /// <summary>
        /// Prenses veya Ejderha'nın ayrı cüzdanına altın ekler.
        /// </summary>
        public static void AddCoins(bool isDragon, int amount)
        {
            if (amount == 0) return;
            string key = isDragon ? DragonGoldKey : PrincessGoldKey;
            int updated = Mathf.Max(0, PlayerPrefs.GetInt(key, 0) + amount);
            PlayerPrefs.SetInt(key, updated);
            PlayerPrefs.Save();
            OnCoinsChanged?.Invoke();
        }

        /// <summary>
        /// Belirtilen kimliğe sahip altın (veya tek seferlik altın ödülü) daha önce toplandı mı?
        /// </summary>
        public static bool IsCoinCollected(string coinId)
        {
            if (string.IsNullOrEmpty(coinId)) return false;
            EnsureCollectedCoinsLoaded();
            return collectedCoinIds.Contains(coinId);
        }

        /// <summary>
        /// Belirtilen altını kalıcı olarak toplandı şeklinde işaretler; bölüm tekrar oynandığında aktif olmaz.
        /// </summary>
        public static void MarkCoinCollected(string coinId)
        {
            if (string.IsNullOrEmpty(coinId)) return;
            EnsureCollectedCoinsLoaded();
            if (collectedCoinIds.Add(coinId))
            {
                PlayerPrefs.SetString(CollectedCoinsKey, string.Join("|", collectedCoinIds));
                PlayerPrefs.Save();
            }
        }

        private static void EnsureCollectedCoinsLoaded()
        {
            if (collectedCoinIds != null) return;
            collectedCoinIds = new HashSet<string>();
            string raw = PlayerPrefs.GetString(CollectedCoinsKey, string.Empty);
            if (string.IsNullOrEmpty(raw)) return;

            string[] parts = raw.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                if (!string.IsNullOrEmpty(parts[i]))
                {
                    collectedCoinIds.Add(parts[i]);
                }
            }
        }

        /// <summary>
        /// Belirtilen kara parçası ve bölüm index'ine karşılık gelen sahne adını döner (örn. Level_01).
        /// </summary>
        public static string GetSceneName(int islandIndex, int levelIndex)
        {
            int globalNumber = islandIndex * LevelsPerIsland + levelIndex + 1;
            return $"Level_{globalNumber:00}";
        }

        /// <summary>
        /// Sahne adını (örn. "Level_01") kara parçası ve bölüm index'ine çevirir.
        /// </summary>
        public static bool TryParseSceneName(string sceneName, out int islandIndex, out int levelIndex)
        {
            islandIndex = 0;
            levelIndex = 0;
            if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith("Level_", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string numPart = sceneName.Substring("Level_".Length);
            if (!int.TryParse(numPart, out int globalNumber) || globalNumber < 1 || globalNumber > IslandCount * LevelsPerIsland)
            {
                return false;
            }

            islandIndex = (globalNumber - 1) / LevelsPerIsland;
            levelIndex = (globalNumber - 1) % LevelsPerIsland;
            return true;
        }

        /// <summary>
        /// Belirtilen bölüm daha önce tamamlandı mı?
        /// </summary>
        public static bool IsLevelCompleted(int islandIndex, int levelIndex)
        {
            return PlayerPrefs.GetInt($"{CompletedKeyPrefix}{islandIndex}_{levelIndex}", 0) == 1;
        }

        /// <summary>
        /// Verilen kara parçasında kaç bölümün tamamlandığını döner (0..4).
        /// </summary>
        public static int GetIslandCompletedCount(int islandIndex)
        {
            int count = 0;
            for (int l = 0; l < LevelsPerIsland; l++)
            {
                if (IsLevelCompleted(islandIndex, l)) count++;
            }
            return count;
        }

        /// <summary>
        /// İlk kara parçası başlangıçta açıktır; diğerleri bir önceki kara parçasındaki 4 bölüm bitince açılır.
        /// </summary>
        public static bool IsIslandUnlocked(int islandIndex)
        {
            if (islandIndex <= 0) return true;
            return GetIslandCompletedCount(islandIndex - 1) >= LevelsPerIsland;
        }

        /// <summary>
        /// Bölümün oynanabilir (kilidi açık) olup olmadığını döner.
        /// </summary>
        public static bool IsLevelUnlocked(int islandIndex, int levelIndex)
        {
            if (!IsIslandUnlocked(islandIndex)) return false;
            if (levelIndex <= 0) return true;
            return IsLevelCompleted(islandIndex, levelIndex - 1);
        }

        /// <summary>
        /// Verilen sahne adını tamamlandı olarak işaretler ve bir sonraki kara parçasının kilidi açıldıysa true döner.
        /// </summary>
        public static bool MarkLevelCompleted(string sceneName)
        {
            if (!TryParseSceneName(sceneName, out int islandIndex, out int levelIndex))
            {
                return false;
            }

            bool wasIslandComplete = GetIslandCompletedCount(islandIndex) >= LevelsPerIsland;
            PlayerPrefs.SetInt($"{CompletedKeyPrefix}{islandIndex}_{levelIndex}", 1);
            PlayerPrefs.Save();

            bool isNowIslandComplete = GetIslandCompletedCount(islandIndex) >= LevelsPerIsland;
            bool unlockedNextIsland = !wasIslandComplete && isNowIslandComplete && (islandIndex + 1 < IslandCount);

            OnProgressChanged?.Invoke();
            return unlockedNextIsland;
        }

        /// <summary>
        /// Sahnenin Build Settings içinde yüklü olup olmadığını kontrol eder.
        /// </summary>
        public static bool SceneExistsInBuild(string sceneName)
        {
            return !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
        }

        /// <summary>
        /// Tüm ilerlemeyi sıfırlar (test amaçlı).
        /// </summary>
        public static void ResetProgress()
        {
            for (int i = 0; i < IslandCount; i++)
            {
                for (int l = 0; l < LevelsPerIsland; l++)
                {
                    PlayerPrefs.DeleteKey($"{CompletedKeyPrefix}{i}_{l}");
                }
            }
            PlayerPrefs.DeleteKey(PrincessGoldKey);
            PlayerPrefs.DeleteKey(DragonGoldKey);
            PlayerPrefs.DeleteKey(CollectedCoinsKey);
            collectedCoinIds?.Clear();
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
            OnCoinsChanged?.Invoke();
        }
    }
}
