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
            { "level_complete", ("BÖLÜM TAMAMLANDI", "LEVEL COMPLETE") },
            { "next_island_unlocked", ("«  YENİ KARA PARÇASININ KİLİDİ AÇILDI!  »", "«  NEW CONTINENT UNLOCKED!  »") },
            { "next_level", ("SONRAKİ BÖLÜM", "NEXT LEVEL") },
            { "next_level_soon", ("SONRAKİ BÖLÜM (YAKINDA)", "NEXT LEVEL (SOON)") },
            { "replay_level", ("TEKRAR OYNA", "REPLAY LEVEL") },
            { "main_menu", ("DÜNYA HARİTASI", "WORLD MAP") },
            { "title_menu", ("ANA MENÜ", "MAIN MENU") },

            // Game Over UI
            { "game_over_title", ("YENİLDİNİZ", "YOU FELL") },
            { "princess_fallen", ("Prenses düştü", "Princess has fallen") },
            { "dragon_fallen", ("Ejderha düştü", "Dragon has fallen") },
            { "try_again", ("TEKRAR OYNA", "PLAY AGAIN") },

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
            { "skip_btn", ("Geç", "Skip") },

            // Level 1 Tutorial (EN / TR)
            { "tut_welcome_title", ("BÖLÜM 1 — KONTROL REHBERİ", "LEVEL 1 — CONTROLS GUIDE") },
            { "tut_welcome_princess", ("<color=#D9C6FF>PRENSES:</color>   <color=#FFE082>[A / D]</color> Yürü   •   <color=#FFE082>[W]</color> Zıpla   •   <color=#FFE082>[S]</color> Eğil   •   <color=#FFE082>[F]</color> Saldır", "<color=#D9C6FF>PRINCESS:</color>   <color=#FFE082>[A / D]</color> Move   •   <color=#FFE082>[W]</color> Jump   •   <color=#FFE082>[S]</color> Crouch   •   <color=#FFE082>[F]</color> Attack") },
            { "tut_welcome_dragon", ("<color=#FFB84D>EJDERHA:</color>   <color=#FFE082>[YÖN]</color> Uç   •   <color=#FFE082>[R-Shift]</color> Hızlan   •   <color=#FFE082>[L]</color> Taşı   •   <color=#FFE082>[Enter]</color> Ateş Topu", "<color=#FFB84D>DRAGON:</color>   <color=#FFE082>[ARROWS]</color> Fly   •   <color=#FFE082>[R-Shift]</color> Boost   •   <color=#FFE082>[L]</color> Carry   •   <color=#FFE082>[Enter]</color> Fireball") },
            { "tut_welcome_hint", ("Başlamak için hareket et   •   Rehberi gizle / aç: <color=#FFE082>[H]</color>", "Move to begin   •   Toggle guide: <color=#FFE082>[H]</color>") },
            { "tut_move_key", ("A / D   •   YÖN TUŞLARI", "A / D   •   ARROWS") },
            { "tut_move_desc", ("Prenses Yürür  •  Ejderha Uçar", "Princess Walks  •  Dragon Flies") },
            { "tut_jump_key", ("W", "W") },
            { "tut_jump_desc", ("Platformlara Zıpla", "Jump Across Platforms") },
            { "tut_crouch_key", ("S  (Basılı Tut)", "S  (Hold)") },
            { "tut_crouch_desc", ("Eğilerek Altından Geç", "Crouch Under the Arch") },
            { "tut_carry_key", ("L", "L") },
            { "tut_carry_desc", ("Ejderha Prenses'i Taşır", "Dragon Carries Princess") },
            { "tut_fire_key", ("ENTER", "ENTER") },
            { "tut_fire_desc", ("Ateş Topuyla Kristali Yak", "Ignite Crystal with Fireball") },
            { "tut_plate_key", ("İŞ BİRLİĞİ", "CO-OP") },
            { "tut_plate_desc", ("Butona Basılı Tut  •  Geçitten Geç", "Hold Button  •  Pass the Gate") },

            // Level 2 Co-Op Gauntlet Hints (EN / TR)
            { "tut_l2_shield_key", ("G / K", "G / K") },
            { "tut_l2_shield_desc", ("Kalkanla Okları & Dikenleri Engelle", "Block Arrows & Spikes with Shield") },
            { "tut_l2_disarm_key", ("İŞ BİRLİĞİ", "CO-OP") },
            { "tut_l2_disarm_desc", ("Üstteki Buton Ok Tuzağını Durdurur", "Upper Switch Disarms Arrow Trap") },
            { "tut_l2_lift_key", ("İŞ BİRLİĞİ", "CO-OP") },
            { "tut_l2_lift_desc", ("Ejderha Platformu Yükseltir", "Dragon Raises the Bridge") },
            { "tut_l2_dual_key", ("ÇİFT KİLİT", "DUAL LOCK") },
            { "tut_l2_dual_desc", ("İki Butona Aynı Anda Basın", "Hold Both Plates Together") }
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
