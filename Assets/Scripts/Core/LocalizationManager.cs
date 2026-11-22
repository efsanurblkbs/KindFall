using System;
using System.Collections.Generic;
using UnityEngine;

namespace KindFall.Core
{
    public enum GameLanguage
    {
        Turkish = 0,
        English = 1
    }

    /// <summary>
    /// Oyun genelinde Türkçe / İngilizce dil desteğini yönetir.
    /// </summary>
    public static class LocalizationManager
    {
        private const string LangKey = "KindFall_Language";

        public static event Action OnLanguageChanged;

        public static GameLanguage CurrentLanguage
        {
            get => (GameLanguage)PlayerPrefs.GetInt(LangKey, (int)GameLanguage.English);
            set
            {
                if (CurrentLanguage == value) return;
                PlayerPrefs.SetInt(LangKey, (int)value);
                PlayerPrefs.Save();
                OnLanguageChanged?.Invoke();
            }
        }

        public static void ToggleLanguage()
        {
            CurrentLanguage = CurrentLanguage == GameLanguage.Turkish
                ? GameLanguage.English
                : GameLanguage.Turkish;
        }

        private static readonly Dictionary<string, (string tr, string en)> Table = new Dictionary<string, (string tr, string en)>
        {
            // Start Menu
            { "start_game", ("OYUNA BAŞLA", "START GAME") },
            { "load_game", ("DEVAM ET", "LOAD") },
            { "settings", ("AYARLAR", "SETTINGS") },
            { "quit_game", ("ÇIKIŞ", "QUIT") },
            { "settings_title", ("AYARLAR", "SETTINGS") },
            { "language_label", ("DİL: TÜRKÇE", "LANGUAGE: ENGLISH") },
            { "volume_label", ("SES DÜZEYİ", "VOLUME") },
            { "back", ("GERİ DÖN", "BACK") },

            // Level Complete UI
            { "level_complete", ("BÖLÜM TAMAMLANDI!", "LEVEL COMPLETE!") },
            { "next_island_unlocked", ("★ YENİ KARA PARÇASININ KİLİDİ AÇILDI! ★", "★ NEW CONTINENT UNLOCKED! ★") },
            { "next_level", ("SONRAKİ BÖLÜM", "NEXT LEVEL") },
            { "next_level_soon", ("SONRAKİ BÖLÜM (YAKINDA)", "NEXT LEVEL (SOON)") },
            { "replay_level", ("TEKRAR OYNA", "REPLAY LEVEL") },
            { "main_menu", ("DÜNYA HARİTASI", "WORLD MAP") },

            // World Map
            { "world_map_title", ("KINDFALL  —  DÜNYA HARİTASI", "KINDFALL  —  WORLD MAP") },
            { "wizard_room", ("BÜYÜCÜ ODASI", "WIZARD ROOM") },
            { "watch_intro", ("JENERİK", "INTRO") },
            { "reset_progress", ("SIFIRLA", "RESET") },
            { "start_screen", ("AÇILIŞ", "TITLE") },
            { "locked", ("KİLİTLİ", "LOCKED") },
            { "levels_btn", ("BÖLÜMLER", "LEVELS") },

            // HUD & Intro
            { "princess", ("PRENSES", "PRINCESS") },
            { "dragon", ("EJDERHA", "DRAGON") },
            { "gold", ("Altın", "Gold") },
            { "skip_btn", ("Geç", "Skip") }
        };

        public static string Get(string key)
        {
            if (Table.TryGetValue(key, out var pair))
            {
                return CurrentLanguage == GameLanguage.Turkish ? pair.tr : pair.en;
            }
            return key;
        }
    }
}
