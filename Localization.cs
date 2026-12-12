using System;
using System.Collections.Generic;
using System.Globalization;

namespace GamePowerRgbStudio
{
    public static class L10n
    {
        public static readonly Tuple<string, string>[] SupportedLanguages = new[]
        {
            Tuple.Create("auto", "Auto (System)"),
            Tuple.Create("tr", "Türkçe"),
            Tuple.Create("en", "English"),
            Tuple.Create("de", "Deutsch"),
            Tuple.Create("fr", "Français"),
            Tuple.Create("es", "Español"),
            Tuple.Create("pt", "Português"),
            Tuple.Create("ru", "Русский"),
            Tuple.Create("ja", "日本語"),
            Tuple.Create("ko", "한국어"),
            Tuple.Create("zh", "中文 (简体)")
        };

        private static string _lang = "en";
        public static string CurrentCode { get { return _lang; } }

        private static readonly Dictionary<string, Dictionary<string, string>> _dict = BuildDict();

        public static void SetLanguage(string code)
        {
            if (string.IsNullOrWhiteSpace(code) || code.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                string sys = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
                _lang = _dict.ContainsKey(sys) ? sys : "en";
            }
            else
            {
                string c = code.ToLowerInvariant();
                _lang = _dict.ContainsKey(c) ? c : "en";
            }
        }

        public static string T(string key)
        {
            Dictionary<string, string> map;
            string val;
            if (_dict.TryGetValue(_lang, out map) && map.TryGetValue(key, out val)) return val;
            if (_dict.TryGetValue("en", out map) && map.TryGetValue(key, out val)) return val;
            return key;
        }

        private static Dictionary<string, Dictionary<string, string>> BuildDict()
        {
            var d = new Dictionary<string, Dictionary<string, string>>();

            d["tr"] = new Dictionary<string, string>
            {
                { "nav_studio", "RGB Studio" }, { "nav_games", "Oyun Profilleri" }, { "nav_settings", "Ayarlar & Tuşlar" },
                { "lbl_theme", "TEMA" }, { "theme_light", "Açık" }, { "theme_dark", "Koyu" }, { "theme_dyn", "Dinamik" },
                { "lbl_conn", "BAĞLANTI" }, { "btn_reconnect", "Yeniden Bağlan" },
                { "st_connecting", "Bağlanıyor..." }, { "st_searching", "Kontrolcü aranıyor..." },
                { "st_connected", "Bağlı" }, { "st_sent", "Gönderildi" }, { "st_disconnected", "Bağlı değil" },
                { "st_reconnecting", "Yeniden bağlanıyor..." }, { "prof_desktop", "Profil: Masaüstü" }, { "prof_game", "Oyun: " },
                { "h0_tag", "01 / 03  —  RGB STUDIO" }, { "h0_sans", "Kontrolcü aydınlatması," }, { "h0_serif", "tek dokunuşla." },
                { "h1_tag", "02 / 03  —  OYUN PROFİLLERİ" }, { "h1_sans", "Steam & oyunlar," }, { "h1_serif", "otomatik renk." },
                { "h2_tag", "03 / 03  —  AYARLAR & TUŞLAR" }, { "h2_sans", "Sade sistem," }, { "h2_serif", "tam kontrol." },
                { "live_preview", "CANLI ÖNİZLEME" }, { "color_picker", "RENK SEÇİCİ" },
                { "primary_color", "ANA RENK" }, { "secondary_color", "2. RENK" },
                { "btn_apply", "Rengi Uygula  →" }, { "btn_add_prof", "+ Profil" },
                { "lbl_mode", "AYDINLATMA MODU" }, { "lbl_bright", "PARLAKLIK" }, { "lbl_speed", "EFEKT HIZI" },
                { "lbl_palette", "HIZLI PALET" }, { "btn_factory", "Fabrika RGB" },
                { "lbl_quick", "HIZLI PROFİLLER  ·  CTRL + ALT + F1 İLE GEÇİŞ" },
                { "m_solid", "Sabit Renk (Solid)" }, { "m_breath", "Nefes Alma (Breathing)" }, { "m_rainbow", "Gökkuşağı (Rainbow)" },
                { "m_dual", "Çift Renk Geçişi (Dual Pulse)" }, { "m_fire", "Şömine / Ateş (Fire)" }, { "m_audio", "Müzik / Ses Tepkili (Audio)" },
                { "m_cpu", "CPU Yüküne Göre (Sistem)" }, { "m_ambi", "Ekran Ambilight (Canlı)" },
                { "m_trigger", "Tetik / Tuş Tepkili (DualSense)" }, { "m_gsi", "Steam GSI (CS2 / Dota 2 Canlı)" }, { "m_off", "Kapalı (Off)" },
                { "btn_scan_steam", "Steam Kütüphanesini Tara" }, { "btn_install_gsi", "CS2 / Dota 2 GSI Kur" },
                { "chk_auto_game", "Oyun açıldığında kontrolcü rengini otomatik değiştir" },
                { "col_game", "Oyun Adı" }, { "col_proc", "İşlem (.exe)" }, { "col_color", "Renk" }, { "col_mode", "Mod" }, { "col_bright", "Parlaklık" },
                { "lbl_gname", "OYUN ADI" }, { "lbl_gproc", "İŞLEM (.EXE OLMADAN)" }, { "btn_pick_proc", "Açık Uygulamadan Seç" },
                { "btn_save_prof", "Ekle / Güncelle  →" }, { "btn_del_prof", "Seçiliyi Sil" },
                { "card_theme", "GÖRÜNÜM, TEMA & DİL" }, { "lbl_lang", "DİL" },
                { "card_ambi", "EKRAN AMBİLIGHT" }, { "lbl_region", "Bölge" }, { "lbl_smooth", "Yumuşak Geçiş (Smoothing)" },
                { "r_full", "Tüm Ekran (Full)" }, { "r_center", "Merkez / Oyun Odağı (Center)" }, { "r_top", "Üst Kenar (Top)" }, { "r_bottom", "Alt Kenar (Bottom)" },
                { "card_hk", "OYUN İÇİ KISAYOLLAR" }, { "chk_hk", "Global klavye kısayollarını etkinleştir" },
                { "hk_prof", "PROFİL GEÇİŞİ" }, { "hk_mode", "MOD DEĞİŞTİR" }, { "hk_off", "IŞIK AÇ / KAPAT" },
                { "card_sys", "SİSTEM" }, { "chk_startup", "Windows başlangıcında arka planda başlat (sıfır yük)" },
                { "chk_tray", "Pencereyi kapatınca Sistem Tepsisine gizle" }, { "lbl_mac", "BLE MAC ADRESİ" },
                { "btn_scan", "Tara & Bağlan  →" }, { "btn_cfg_dir", "Ayar Klasörü" },
                { "btn_check_upd", "Güncelleme Denetle" }, { "upd_checking", "Denetleniyor..." },
                { "upd_latest", "Zaten en güncel sürümü kullanıyorsun!" },
                { "upd_avail", "Yeni sürüm bulundu: v{0}\nMevcut: v{1} ({2})\n\nİndirilip otomatik güncellensin mi?" },
                { "upd_downloading", "İndiriliyor..." }, { "upd_err", "Güncelleme denetlenemedi: " },
                { "chk_openrgb", "OpenRGB SDK Senkronizasyonu (Klavye / Fare / Fanlar · :6742)" },
                { "btn_p2_scan", "+ 2. Kol Bağla" }, { "p2_none", "2. uyumlu kontrolcü bulunamadı." },
                { "p2_ok", "2. Kontrolcü (Player 2) bağlandı: " },
                { "chk_night", "Gece Modu (23:00–07:00 arası otomatik %30 sıcak amber)" },
                { "btn_export_prof", "Dışa Aktar" }, { "btn_import_prof", "İçe Aktar" },
                { "prof_exported", "Profiller dışa aktarıldı!" }, { "prof_imported", "Profiller içe aktarıldı!" },
                { "btn_diag", "Tanılama Kopyala" }, { "diag_copied", "Kontrolcü tanılama raporu panoya kopyalandı (GitHub Issue'ya yapıştırabilirsin)." },
                { "upd_badge", "Yeni sürüm: v{0} →" },
                { "bat_lbl", "Pil: %{0}" }, { "bat_chg", "⚡ Şarj" }, { "bat_low", "Kontrolcü pili düşük (%25)!" },
                { "bat_full", "Kontrolcü şarjı doldu (%100)!" },
                { "chk_bat_rgb", "Akıllı Pil RGB Bildirimi (Düşük pilde kırmızı nabız, %100'de yeşil)" },
                { "lbl_presets", "OYUN TARZI PRESETLERİ (RGB + TİTREŞİM + HAPTIC)" },
                { "preset_fps", "FPS Rekabetçi" }, { "preset_cinema", "Sinematik / Hikaye" }, { "preset_night", "Gece Sessiz" },
                { "preset_applied", "Preset uygulandı: " },
                { "card_vib", "TİTREŞİM & AKILLI HAPTIC" },
                { "lbl_motor_l", "Sol Motor (Ağır / Bas)" }, { "lbl_motor_r", "Sağ Motor (İnce / Tiz)" },
                { "btn_test_l", "Sol Test" }, { "btn_test_r", "Sağ Test" }, { "btn_test_both", "İkisini Test Et" },
                { "btn_save_motor", "Kola Kaydet  →" },
                { "motor_saved", "Donanımsal titreşim şiddeti kumanda hafızasına kaydedildi!" },
                { "motor_err", "Kumandaya kaydedilemedi. BLE bağlantısını kontrol edin." },
                { "motor_noxinput", "XInput kontrolcü algılanamadı (USB veya 2.4 GHz bağlı olmalı)." },
                { "chk_hap_trig", "Tetik Haptic (RT/LT basışında kademeli dokunsal titreşim)" },
                { "chk_hap_gsi", "Oyun İçi GSI Haptic (CS2 / Dota 2 hasar, flaş ve patlama tepkisi)" },
                { "chk_hap_bass", "Bass-to-Haptic (Müzik ve patlamalardaki derin baslarda titreşim)" },
                { "card_fw", "KONTROLCÜ FİRMWARE KONTROLÜ" },
                { "fw_unknown", "Bağlandığında otomatik okunur (0x91)" },
                { "btn_fw_check", "Firmware Denetle" },
                { "fw_uptodate", "Kontrolcü firmware'in güncel!\n\nModel: {0}\nKurulu: {1}  (VID {2} · PID {3})\nBilinen En Güncel: {4}\n\nNot: Güvenlik (brick koruması) için OTA güncelleme yalnızca resmi {5} üzerinden yapılmalıdır." },
                { "fw_update_avail", "Yeni resmi OEM firmware mevcut!\n\nModel: {0}\nKurulu: {1}\nYeni Sürüm: {2}\n\nGüvenlik nedeniyle doğrudan flash yapılmaz. Güncellemek için resmi {3} uygulamasını kullanın." },
                { "fw_unlisted", "Firmware bilgisi okundu (katalogda kayıtlı değil):\n\nModel: {0}\nKurulu: {1}  (VID {2} · PID {3})\n\nResmi güncellemeler için {4} uygulamasını kontrol edebilirsiniz." },
                { "fw_not_conn", "Firmware okumak için önce kontrolcüye BLE ile bağlanın." },
                { "tray_open", "Pencereyi Aç" }, { "tray_off", "Işığı Kapat" }, { "tray_exit", "Çıkış" },
                { "tray_ball", "Sistem tepsisinde sessizce çalışıyor." }, { "already_running", "Uygulama zaten çalışıyor (Sistem Tepsisini kontrol edin)." }
            };

            d["en"] = new Dictionary<string, string>
            {
                { "nav_studio", "RGB Studio" }, { "nav_games", "Game Profiles" }, { "nav_settings", "Settings & Keys" },
                { "lbl_theme", "THEME" }, { "theme_light", "Light" }, { "theme_dark", "Dark" }, { "theme_dyn", "Dynamic" },
                { "lbl_conn", "CONNECTION" }, { "btn_reconnect", "Reconnect" },
                { "st_connecting", "Connecting..." }, { "st_searching", "Scanning controller..." },
                { "st_connected", "Connected" }, { "st_sent", "Applied" }, { "st_disconnected", "Disconnected" },
                { "st_reconnecting", "Reconnecting..." }, { "prof_desktop", "Profile: Desktop" }, { "prof_game", "Game: " },
                { "h0_tag", "01 / 03  —  RGB STUDIO" }, { "h0_sans", "Controller lighting," }, { "h0_serif", "effortlessly." },
                { "h1_tag", "02 / 03  —  GAME PROFILES" }, { "h1_sans", "Steam & games," }, { "h1_serif", "automatic color." },
                { "h2_tag", "03 / 03  —  SETTINGS & KEYS" }, { "h2_sans", "Quiet system," }, { "h2_serif", "full control." },
                { "live_preview", "LIVE PREVIEW" }, { "color_picker", "COLOR PICKER" },
                { "primary_color", "PRIMARY" }, { "secondary_color", "SECONDARY" },
                { "btn_apply", "Apply Color  →" }, { "btn_add_prof", "+ Profile" },
                { "lbl_mode", "LIGHTING MODE" }, { "lbl_bright", "BRIGHTNESS" }, { "lbl_speed", "EFFECT SPEED" },
                { "lbl_palette", "QUICK PALETTE" }, { "btn_factory", "Factory RGB" },
                { "lbl_quick", "QUICK PROFILES  ·  PRESS CTRL + ALT + F1 TO CYCLE" },
                { "m_solid", "Solid Color" }, { "m_breath", "Breathing" }, { "m_rainbow", "Rainbow Cycle" },
                { "m_dual", "Dual-Color Pulse" }, { "m_fire", "Fire / Ember" }, { "m_audio", "Audio Reactive" },
                { "m_cpu", "CPU Load Reactive" }, { "m_ambi", "Screen Ambilight" },
                { "m_trigger", "Trigger / Button Reactive (DualSense)" }, { "m_gsi", "Steam GSI Live (CS2 / Dota 2)" }, { "m_off", "Lights Off" },
                { "btn_scan_steam", "Scan Steam Library" }, { "btn_install_gsi", "Install CS2 / Dota 2 GSI" },
                { "chk_auto_game", "Automatically switch controller color when a game launches" },
                { "col_game", "Game Name" }, { "col_proc", "Process (.exe)" }, { "col_color", "Color" }, { "col_mode", "Mode" }, { "col_bright", "Brightness" },
                { "lbl_gname", "GAME NAME" }, { "lbl_gproc", "PROCESS (NO .EXE)" }, { "btn_pick_proc", "Pick Running App" },
                { "btn_save_prof", "Add / Update  →" }, { "btn_del_prof", "Delete Selected" },
                { "card_theme", "APPEARANCE, THEME & LANGUAGE" }, { "lbl_lang", "LANGUAGE" },
                { "card_ambi", "SCREEN AMBILIGHT" }, { "lbl_region", "Region" }, { "lbl_smooth", "Smoothing" },
                { "r_full", "Full Screen" }, { "r_center", "Center (Game Focus)" }, { "r_top", "Top Edge" }, { "r_bottom", "Bottom Edge" },
                { "card_hk", "IN-GAME HOTKEYS" }, { "chk_hk", "Enable global keyboard shortcuts" },
                { "hk_prof", "NEXT PROFILE" }, { "hk_mode", "CYCLE MODE" }, { "hk_off", "TOGGLE LIGHTS" },
                { "card_sys", "SYSTEM" }, { "chk_startup", "Start silently on Windows boot (zero load)" },
                { "chk_tray", "Minimize to System Tray on close" }, { "lbl_mac", "BLE MAC ADDRESS" },
                { "btn_scan", "Scan & Connect  →" }, { "btn_cfg_dir", "Config Folder" },
                { "btn_check_upd", "Check for Updates" }, { "upd_checking", "Checking..." },
                { "upd_latest", "You are already on the latest version!" },
                { "upd_avail", "New version available: v{0}\nCurrent: v{1} ({2})\n\nDownload and update automatically?" },
                { "upd_downloading", "Downloading..." }, { "upd_err", "Update check failed: " },
                { "chk_openrgb", "OpenRGB SDK Sync (Desktop Keyboard / Mouse / Fans · :6742)" },
                { "btn_p2_scan", "+ Pair Player 2" }, { "p2_none", "No second compatible controller found." },
                { "p2_ok", "Player 2 controller connected: " },
                { "chk_night", "Night Mode (Auto 30% warm amber between 23:00–07:00)" },
                { "btn_export_prof", "Export" }, { "btn_import_prof", "Import" },
                { "prof_exported", "Profiles exported!" }, { "prof_imported", "Profiles imported!" },
                { "btn_diag", "Copy Diagnostics" }, { "diag_copied", "Controller diagnostics copied to clipboard (ready to paste into a GitHub Issue)." },
                { "upd_badge", "Update: v{0} →" },
                { "bat_lbl", "Battery: {0}%" }, { "bat_chg", "⚡ Charging" }, { "bat_low", "Controller battery low (25%)!" },
                { "bat_full", "Controller fully charged (100%)!" },
                { "chk_bat_rgb", "Smart Battery RGB Alerts (Red pulse on low battery, green at 100%)" },
                { "lbl_presets", "PLAYSTYLE PRESETS (RGB + VIBRATION + HAPTICS)" },
                { "preset_fps", "FPS Competitive" }, { "preset_cinema", "Cinematic / Story" }, { "preset_night", "Quiet Night" },
                { "preset_applied", "Preset applied: " },
                { "card_vib", "VIBRATION & SMART HAPTICS" },
                { "lbl_motor_l", "Left Motor (Heavy / Low)" }, { "lbl_motor_r", "Right Motor (Light / High)" },
                { "btn_test_l", "Test Left" }, { "btn_test_r", "Test Right" }, { "btn_test_both", "Test Both" },
                { "btn_save_motor", "Save to Pad  →" },
                { "motor_saved", "Hardware vibration intensity saved to controller memory!" },
                { "motor_err", "Could not save to controller. Check BLE connection." },
                { "motor_noxinput", "No XInput controller detected (connect via USB or 2.4 GHz)." },
                { "chk_hap_trig", "Trigger Haptic (progressive tactile rumble on RT/LT)" },
                { "chk_hap_gsi", "In-Game GSI Haptic (CS2 / Dota 2 damage, flash & explosion)" },
                { "chk_hap_bass", "Bass-to-Haptic (tactile pulse on heavy audio bass hits)" },
                { "card_fw", "CONTROLLER FIRMWARE CHECK" },
                { "fw_unknown", "Reads automatically on connect (0x91)" },
                { "btn_fw_check", "Check Firmware" },
                { "fw_uptodate", "Your controller firmware is up to date!\n\nModel: {0}\nInstalled: {1}  (VID {2} · PID {3})\nLatest Known: {4}\n\nNote: For brick safety, OTA flashing should only be done via the official {5}." },
                { "fw_update_avail", "New official OEM firmware available!\n\nModel: {0}\nInstalled: {1}\nLatest: {2}\n\nFor safety, direct flashing is disabled. Please update using the official {3}." },
                { "fw_unlisted", "Firmware read successfully (not yet in catalog):\n\nModel: {0}\nInstalled: {1}  (VID {2} · PID {3})\n\nCheck the official {4} for OEM updates." },
                { "fw_not_conn", "Connect the controller via BLE first to read firmware." },
                { "tray_open", "Open Window" }, { "tray_off", "Turn Off Lights" }, { "tray_exit", "Exit" },
                { "tray_ball", "Running quietly in System Tray." }, { "already_running", "App is already running (check System Tray)." }
            };

            d["de"] = new Dictionary<string, string>
            {
                { "nav_studio", "RGB Studio" }, { "nav_games", "Spielprofile" }, { "nav_settings", "Einstellungen" },
                { "lbl_theme", "DESIGN" }, { "theme_light", "Hell" }, { "theme_dark", "Dunkel" }, { "theme_dyn", "Dynamisch" },
                { "lbl_conn", "VERBINDUNG" }, { "btn_reconnect", "Neu verbinden" },
                { "st_connecting", "Verbinden..." }, { "st_searching", "Controller suchen..." },
                { "st_connected", "Verbunden" }, { "st_sent", "Gesendet" }, { "st_disconnected", "Getrennt" },
                { "st_reconnecting", "Neu verbinden..." }, { "prof_desktop", "Profil: Desktop" }, { "prof_game", "Spiel: " },
                { "h0_tag", "01 / 03  —  RGB STUDIO" }, { "h0_sans", "Controller-Licht," }, { "h0_serif", "mühelos." },
                { "h1_tag", "02 / 03  —  SPIELPROFILE" }, { "h1_sans", "Steam & Spiele," }, { "h1_serif", "automatische Farbe." },
                { "h2_tag", "03 / 03  —  EINSTELLUNGEN" }, { "h2_sans", "Ruhiges System," }, { "h2_serif", "volle Kontrolle." },
                { "live_preview", "LIVE-VORSCHAU" }, { "color_picker", "FARBWÄHLER" },
                { "primary_color", "HAUPTFARBE" }, { "secondary_color", "2. FARBE" },
                { "btn_apply", "Anwenden  →" }, { "btn_add_prof", "+ Profil" },
                { "lbl_mode", "LICHTMODUS" }, { "lbl_bright", "HELLIGKEIT" }, { "lbl_speed", "GESCHWINDIGKEIT" },
                { "lbl_palette", "SCHNELLPALETTE" }, { "btn_factory", "Werkseinstellung" },
                { "lbl_quick", "SCHNELLPROFILE  ·  STRG + ALT + F1" },
                { "m_solid", "Statische Farbe" }, { "m_breath", "Atmend" }, { "m_rainbow", "Regenbogen" },
                { "m_dual", "Zweifarb-Puls" }, { "m_fire", "Feuer / Glut" }, { "m_audio", "Audio-Reaktiv" },
                { "m_cpu", "CPU-Auslastung" }, { "m_ambi", "Bildschirm-Ambilight" }, { "m_off", "Aus" },
                { "chk_auto_game", "Farbe automatisch wechseln, wenn ein Spiel startet" },
                { "col_game", "Spielname" }, { "col_proc", "Prozess (.exe)" }, { "col_color", "Farbe" }, { "col_mode", "Modus" }, { "col_bright", "Helligkeit" },
                { "lbl_gname", "SPIELNAME" }, { "lbl_gproc", "PROZESS (OHNE .EXE)" }, { "btn_pick_proc", "Offene App wählen" },
                { "btn_save_prof", "Speichern  →" }, { "btn_del_prof", "Löschen" },
                { "card_theme", "DESIGN & SPRACHE" }, { "lbl_lang", "SPRACHE" },
                { "card_ambi", "BILDSCHIRM-AMBILIGHT" }, { "lbl_region", "Bereich" }, { "lbl_smooth", "Glättung" },
                { "r_full", "Vollbild" }, { "r_center", "Mitte" }, { "r_top", "Oben" }, { "r_bottom", "Unten" },
                { "card_hk", "TASTENKÜRZEL" }, { "chk_hk", "Globale Tastenkürzel aktivieren" },
                { "hk_prof", "NÄCHSTES PROFIL" }, { "hk_mode", "MODUS WECHSELN" }, { "hk_off", "LICHT EIN / AUS" },
                { "card_sys", "SYSTEM & BLUETOOTH" }, { "chk_startup", "Mit Windows lautlos starten" },
                { "chk_tray", "Beim Schließen in den Tray minimieren" }, { "lbl_mac", "BLE MAC-ADRESSE" },
                { "btn_scan", "Suchen & Verbinden →" }, { "btn_cfg_dir", "Konfig-Ordner" },
                { "tray_open", "Öffnen" }, { "tray_off", "Licht aus" }, { "tray_exit", "Beenden" },
                { "tray_ball", "Läuft leise im Infobereich." }, { "already_running", "Die App läuft bereits (Infobereich prüfen)." }
            };

            d["fr"] = new Dictionary<string, string>
            {
                { "nav_studio", "Studio RGB" }, { "nav_games", "Profils Jeux" }, { "nav_settings", "Paramètres" },
                { "lbl_theme", "THÈME" }, { "theme_light", "Clair" }, { "theme_dark", "Sombre" }, { "theme_dyn", "Dynamique" },
                { "lbl_conn", "CONNEXION" }, { "btn_reconnect", "Reconnecter" },
                { "st_connecting", "Connexion..." }, { "st_searching", "Recherche..." },
                { "st_connected", "Connecté" }, { "st_sent", "Appliqué" }, { "st_disconnected", "Déconnecté" },
                { "st_reconnecting", "Reconnexion..." }, { "prof_desktop", "Profil : Bureau" }, { "prof_game", "Jeu : " },
                { "h0_tag", "01 / 03  —  STUDIO RGB" }, { "h0_sans", "Éclairage manette," }, { "h0_serif", "en un geste." },
                { "h1_tag", "02 / 03  —  PROFILS JEUX" }, { "h1_sans", "Steam & jeux," }, { "h1_serif", "couleur auto." },
                { "h2_tag", "03 / 03  —  PARAMÈTRES" }, { "h2_sans", "Système calme," }, { "h2_serif", "contrôle total." },
                { "live_preview", "APERÇU DIRECT" }, { "color_picker", "COULEUR" },
                { "primary_color", "PRINCIPALE" }, { "secondary_color", "SECONDAIRE" },
                { "btn_apply", "Appliquer  →" }, { "btn_add_prof", "+ Profil" },
                { "lbl_mode", "MODE D'ÉCLAIRAGE" }, { "lbl_bright", "LUMINOSITÉ" }, { "lbl_speed", "VITESSE" },
                { "lbl_palette", "PALETTE RAPIDE" }, { "btn_factory", "RGB Usine" },
                { "lbl_quick", "PROFILS RAPIDES  ·  CTRL + ALT + F1" },
                { "m_solid", "Couleur fixe" }, { "m_breath", "Respiration" }, { "m_rainbow", "Arc-en-ciel" },
                { "m_dual", "Double couleur" }, { "m_fire", "Feu / Braise" }, { "m_audio", "Réactif audio" },
                { "m_cpu", "Charge CPU" }, { "m_ambi", "Ambilight écran" }, { "m_off", "Éteint" },
                { "chk_auto_game", "Changer automatiquement la couleur au lancement d'un jeu" },
                { "col_game", "Jeu" }, { "col_proc", "Processus" }, { "col_color", "Couleur" }, { "col_mode", "Mode" }, { "col_bright", "Luminosité" },
                { "lbl_gname", "NOM DU JEU" }, { "lbl_gproc", "PROCESSUS (SANS .EXE)" }, { "btn_pick_proc", "Choisir app active" },
                { "btn_save_prof", "Enregistrer  →" }, { "btn_del_prof", "Supprimer" },
                { "card_theme", "THÈME & LANGUE" }, { "lbl_lang", "LANGUE" },
                { "card_ambi", "AMBILIGHT ÉCRAN" }, { "lbl_region", "Zone" }, { "lbl_smooth", "Lissage" },
                { "r_full", "Plein écran" }, { "r_center", "Centre" }, { "r_top", "Haut" }, { "r_bottom", "Bas" },
                { "card_hk", "RACCOURCIS" }, { "chk_hk", "Activer les raccourcis globaux" },
                { "hk_prof", "PROFIL SUIVANT" }, { "hk_mode", "CHANGER MODE" }, { "hk_off", "ALLUMER / ÉTEINDRE" },
                { "card_sys", "SYSTÈME & BLUETOOTH" }, { "chk_startup", "Démarrer silencieusement avec Windows" },
                { "chk_tray", "Réduire dans la zone de notification" }, { "lbl_mac", "ADRESSE MAC BLE" },
                { "btn_scan", "Scanner  →" }, { "btn_cfg_dir", "Dossier config" },
                { "tray_open", "Ouvrir" }, { "tray_off", "Éteindre" }, { "tray_exit", "Quitter" },
                { "tray_ball", "Actif dans la barre système." }, { "already_running", "L'application est déjà ouverte." }
            };

            d["es"] = new Dictionary<string, string>
            {
                { "nav_studio", "Estudio RGB" }, { "nav_games", "Perfiles Juego" }, { "nav_settings", "Ajustes" },
                { "lbl_theme", "TEMA" }, { "theme_light", "Claro" }, { "theme_dark", "Oscuro" }, { "theme_dyn", "Dinámico" },
                { "lbl_conn", "CONEXIÓN" }, { "btn_reconnect", "Reconectar" },
                { "st_connecting", "Conectando..." }, { "st_searching", "Buscando mando..." },
                { "st_connected", "Conectado" }, { "st_sent", "Aplicado" }, { "st_disconnected", "Desconectado" },
                { "st_reconnecting", "Reconectando..." }, { "prof_desktop", "Perfil: Escritorio" }, { "prof_game", "Juego: " },
                { "h0_tag", "01 / 03  —  ESTUDIO RGB" }, { "h0_sans", "Iluminación del mando," }, { "h0_serif", "sin esfuerzo." },
                { "h1_tag", "02 / 03  —  PERFILES JUEGO" }, { "h1_sans", "Steam y juegos," }, { "h1_serif", "color automático." },
                { "h2_tag", "03 / 03  —  AJUSTES" }, { "h2_sans", "Sistema limpio," }, { "h2_serif", "control total." },
                { "live_preview", "VISTA EN VIVO" }, { "color_picker", "SELECTOR COLOR" },
                { "primary_color", "PRINCIPAL" }, { "secondary_color", "SECUNDARIO" },
                { "btn_apply", "Aplicar Color  →" }, { "btn_add_prof", "+ Perfil" },
                { "lbl_mode", "MODO DE LUZ" }, { "lbl_bright", "BRILLO" }, { "lbl_speed", "VELOCIDAD" },
                { "lbl_palette", "PALETA RÁPIDA" }, { "btn_factory", "RGB Fábrica" },
                { "lbl_quick", "PERFILES RÁPIDOS  ·  CTRL + ALT + F1" },
                { "m_solid", "Color fijo" }, { "m_breath", "Respiración" }, { "m_rainbow", "Arcoíris" },
                { "m_dual", "Pulso doble color" }, { "m_fire", "Fuego" }, { "m_audio", "Reactivo al audio" },
                { "m_cpu", "Carga de CPU" }, { "m_ambi", "Ambilight pantalla" }, { "m_off", "Apagado" },
                { "chk_auto_game", "Cambiar color automáticamente al abrir un juego" },
                { "col_game", "Juego" }, { "col_proc", "Proceso" }, { "col_color", "Color" }, { "col_mode", "Modo" }, { "col_bright", "Brillo" },
                { "lbl_gname", "NOMBRE JUEGO" }, { "lbl_gproc", "PROCESO (SIN .EXE)" }, { "btn_pick_proc", "Elegir app abierta" },
                { "btn_save_prof", "Guardar  →" }, { "btn_del_prof", "Eliminar" },
                { "card_theme", "TEMA E IDIOMA" }, { "lbl_lang", "IDIOMA" },
                { "card_ambi", "AMBILIGHT PANTALLA" }, { "lbl_region", "Zona" }, { "lbl_smooth", "Suavizado" },
                { "r_full", "Pantalla completa" }, { "r_center", "Centro" }, { "r_top", "Superior" }, { "r_bottom", "Inferior" },
                { "card_hk", "ATAJOS DE TECLADO" }, { "chk_hk", "Activar atajos globales" },
                { "hk_prof", "SIGUIENTE PERFIL" }, { "hk_mode", "CAMBIAR MODO" }, { "hk_off", "ENCENDER / APAGAR" },
                { "card_sys", "SISTEMA Y BLUETOOTH" }, { "chk_startup", "Iniciar silenciosamente con Windows" },
                { "chk_tray", "Minimizar a la bandeja al cerrar" }, { "lbl_mac", "DIRECCIÓN MAC BLE" },
                { "btn_scan", "Escanear  →" }, { "btn_cfg_dir", "Carpeta config" },
                { "tray_open", "Abrir" }, { "tray_off", "Apagar luz" }, { "tray_exit", "Salir" },
                { "tray_ball", "Ejecutándose en la bandeja." }, { "already_running", "La aplicación ya está abierta." }
            };

            d["pt"] = new Dictionary<string, string>
            {
                { "nav_studio", "Estúdio RGB" }, { "nav_games", "Perfis de Jogos" }, { "nav_settings", "Configurações" },
                { "lbl_theme", "TEMA" }, { "theme_light", "Claro" }, { "theme_dark", "Escuro" }, { "theme_dyn", "Dinâmico" },
                { "lbl_conn", "CONEXÃO" }, { "btn_reconnect", "Reconectar" },
                { "st_connecting", "Conectando..." }, { "st_searching", "Buscando controle..." },
                { "st_connected", "Conectado" }, { "st_sent", "Aplicado" }, { "st_disconnected", "Desconectado" },
                { "st_reconnecting", "Reconectando..." }, { "prof_desktop", "Perfil: Área de trabalho" }, { "prof_game", "Jogo: " },
                { "h0_tag", "01 / 03  —  ESTÚDIO RGB" }, { "h0_sans", "Luz do controle," }, { "h0_serif", "sem esforço." },
                { "h1_tag", "02 / 03  —  PERFIS DE JOGOS" }, { "h1_sans", "Steam & jogos," }, { "h1_serif", "cor automática." },
                { "h2_tag", "03 / 03  —  CONFIGURAÇÕES" }, { "h2_sans", "Sistema leve," }, { "h2_serif", "controle total." },
                { "live_preview", "PRÉVIA AO VIVO" }, { "color_picker", "SELETOR DE COR" },
                { "primary_color", "PRINCIPAL" }, { "secondary_color", "SECUNDÁRIA" },
                { "btn_apply", "Aplicar Cor  →" }, { "btn_add_prof", "+ Perfil" },
                { "lbl_mode", "MODO DE LUZ" }, { "lbl_bright", "BRILHO" }, { "lbl_speed", "VELOCIDADE" },
                { "lbl_palette", "PALETA RÁPIDA" }, { "btn_factory", "RGB Fábrica" },
                { "lbl_quick", "PERFIS RÁPIDOS  ·  CTRL + ALT + F1" },
                { "m_solid", "Cor fixa" }, { "m_breath", "Respiração" }, { "m_rainbow", "Arco-íris" },
                { "m_dual", "Pulso duas cores" }, { "m_fire", "Fogo" }, { "m_audio", "Reativo ao áudio" },
                { "m_cpu", "Uso de CPU" }, { "m_ambi", "Ambilight tela" }, { "m_off", "Desligado" },
                { "chk_auto_game", "Alterar cor automaticamente ao abrir um jogo" },
                { "col_game", "Jogo" }, { "col_proc", "Processo" }, { "col_color", "Cor" }, { "col_mode", "Modo" }, { "col_bright", "Brilho" },
                { "lbl_gname", "NOME DO JOGO" }, { "lbl_gproc", "PROCESSO (SEM .EXE)" }, { "btn_pick_proc", "Escolher app aberto" },
                { "btn_save_prof", "Salvar  →" }, { "btn_del_prof", "Excluir" },
                { "card_theme", "TEMA E IDIOMA" }, { "lbl_lang", "IDIOMA" },
                { "card_ambi", "AMBILIGHT TELA" }, { "lbl_region", "Região" }, { "lbl_smooth", "Suavização" },
                { "r_full", "Tela cheia" }, { "r_center", "Centro" }, { "r_top", "Topo" }, { "r_bottom", "Base" },
                { "card_hk", "ATALHOS" }, { "chk_hk", "Ativar atalhos globais" },
                { "hk_prof", "PRÓXIMO PERFIL" }, { "hk_mode", "MUDAR MODO" }, { "hk_off", "LIGAR / DESLIGAR" },
                { "card_sys", "SISTEMA E BLUETOOTH" }, { "chk_startup", "Iniciar silenciosamente com o Windows" },
                { "chk_tray", "Minimizar para a bandeja ao fechar" }, { "lbl_mac", "ENDEREÇO MAC BLE" },
                { "btn_scan", "Buscar  →" }, { "btn_cfg_dir", "Pasta config" },
                { "tray_open", "Abrir" }, { "tray_off", "Desligar luz" }, { "tray_exit", "Sair" },
                { "tray_ball", "Executando na bandeja." }, { "already_running", "O aplicativo já está aberto." }
            };

            d["ru"] = new Dictionary<string, string>
            {
                { "nav_studio", "RGB Студия" }, { "nav_games", "Профили игр" }, { "nav_settings", "Настройки" },
                { "lbl_theme", "ТЕМА" }, { "theme_light", "Свет" }, { "theme_dark", "Тёмн" }, { "theme_dyn", "Динам." },
                { "lbl_conn", "ПОДКЛЮЧЕНИЕ" }, { "btn_reconnect", "Переподкл." },
                { "st_connecting", "Подключение..." }, { "st_searching", "Поиск геймпада..." },
                { "st_connected", "Подключено" }, { "st_sent", "Применено" }, { "st_disconnected", "Отключено" },
                { "st_reconnecting", "Переподкл..." }, { "prof_desktop", "Профиль: Рабочий стол" }, { "prof_game", "Игра: " },
                { "h0_tag", "01 / 03  —  RGB СТУДИЯ" }, { "h0_sans", "Подсветка геймпада," }, { "h0_serif", "в один клик." },
                { "h1_tag", "02 / 03  —  ПРОФИЛИ ИГР" }, { "h1_sans", "Steam и игры," }, { "h1_serif", "авто-цвет." },
                { "h2_tag", "03 / 03  —  НАСТРОЙКИ" }, { "h2_sans", "Лёгкая система," }, { "h2_serif", "полный контроль." },
                { "live_preview", "ПРЕДПРОСМОТР" }, { "color_picker", "ВЫБОР ЦВЕТА" },
                { "primary_color", "ОСНОВНОЙ" }, { "secondary_color", "ВТОРОЙ" },
                { "btn_apply", "Применить  →" }, { "btn_add_prof", "+ Профиль" },
                { "lbl_mode", "РЕЖИМ ПОДСВЕТКИ" }, { "lbl_bright", "ЯРКОСТЬ" }, { "lbl_speed", "СКОРОСТЬ" },
                { "lbl_palette", "ПАЛИТРА" }, { "btn_factory", "Заводской RGB" },
                { "lbl_quick", "БЫСТРЫЕ ПРОФИЛИ  ·  CTRL + ALT + F1" },
                { "m_solid", "Статичный цвет" }, { "m_breath", "Дыхание" }, { "m_rainbow", "Радуга" },
                { "m_dual", "Двойной пульс" }, { "m_fire", "Огонь" }, { "m_audio", "Реакция на звук" },
                { "m_cpu", "Нагрузка ЦП" }, { "m_ambi", "Экран Ambilight" }, { "m_off", "Выкл" },
                { "chk_auto_game", "Автоматически менять цвет при запуске игры" },
                { "col_game", "Игра" }, { "col_proc", "Процесс" }, { "col_color", "Цвет" }, { "col_mode", "Режим" }, { "col_bright", "Яркость" },
                { "lbl_gname", "НАЗВАНИЕ ИГРЫ" }, { "lbl_gproc", "ПРОЦЕСС (БЕЗ .EXE)" }, { "btn_pick_proc", "Выбрать окно" },
                { "btn_save_prof", "Сохранить  →" }, { "btn_del_prof", "Удалить" },
                { "card_theme", "ТЕМА И ЯЗЫК" }, { "lbl_lang", "ЯЗЫК" },
                { "card_ambi", "ЭКРАН AMBILIGHT" }, { "lbl_region", "Область" }, { "lbl_smooth", "Плавность" },
                { "r_full", "Весь экран" }, { "r_center", "Центр" }, { "r_top", "Верх" }, { "r_bottom", "Низ" },
                { "card_hk", "ГОРЯЧИЕ КЛАВИШИ" }, { "chk_hk", "Включить глобальные клавиши" },
                { "hk_prof", "СЛЕД. ПРОФИЛЬ" }, { "hk_mode", "СМЕНИТЬ РЕЖИМ" }, { "hk_off", "ВКЛ / ВЫКЛ СВЕТ" },
                { "card_sys", "СИСТЕМА И BLUETOOTH" }, { "chk_startup", "Тихий запуск с Windows" },
                { "chk_tray", "Сворачивать в трей при закрытии" }, { "lbl_mac", "BLE MAC-АДРЕС" },
                { "btn_scan", "Поиск  →" }, { "btn_cfg_dir", "Папка настроек" },
                { "tray_open", "Открыть" }, { "tray_off", "Выкл. свет" }, { "tray_exit", "Выход" },
                { "tray_ball", "Работает в трее." }, { "already_running", "Приложение уже запущено." }
            };

            d["ja"] = new Dictionary<string, string>
            {
                { "nav_studio", "RGB スタジオ" }, { "nav_games", "ゲームプロファイル" }, { "nav_settings", "設定" },
                { "lbl_theme", "テーマ" }, { "theme_light", "ライト" }, { "theme_dark", "ダーク" }, { "theme_dyn", "動的" },
                { "lbl_conn", "接続" }, { "btn_reconnect", "再接続" },
                { "st_connecting", "接続中..." }, { "st_searching", "検索中..." },
                { "st_connected", "接続済み" }, { "st_sent", "適用済み" }, { "st_disconnected", "未接続" },
                { "st_reconnecting", "再接続中..." }, { "prof_desktop", "プロファイル: デスクトップ" }, { "prof_game", "ゲーム: " },
                { "h0_tag", "01 / 03  —  RGB STUDIO" }, { "h0_sans", "コントローラー照明、" }, { "h0_serif", "シンプルに。" },
                { "h1_tag", "02 / 03  —  GAME PROFILES" }, { "h1_sans", "ゲーム連動、" }, { "h1_serif", "自動カラー。" },
                { "h2_tag", "03 / 03  —  SETTINGS" }, { "h2_sans", "静かな設計、" }, { "h2_serif", "完全制御。" },
                { "live_preview", "ライブプレビュー" }, { "color_picker", "カラー選択" },
                { "primary_color", "メイン色" }, { "secondary_color", "サブ色" },
                { "btn_apply", "適用  →" }, { "btn_add_prof", "+ 保存" },
                { "lbl_mode", "ライトモード" }, { "lbl_bright", "明るさ" }, { "lbl_speed", "速度" },
                { "lbl_palette", "クイック色" }, { "btn_factory", "初期化" },
                { "lbl_quick", "クイックプロファイル  ·  CTRL + ALT + F1" },
                { "m_solid", "単色 (Solid)" }, { "m_breath", "ブリージング" }, { "m_rainbow", "レインボー" },
                { "m_dual", "2色パルス" }, { "m_fire", "炎エフェクト" }, { "m_audio", "オーディオ連動" },
                { "m_cpu", "CPU負荷連動" }, { "m_ambi", "画面アンビライト" }, { "m_off", "消灯" },
                { "chk_auto_game", "ゲーム起動時に自動で色を切り替える" },
                { "col_game", "ゲーム名" }, { "col_proc", "プロセス" }, { "col_color", "色" }, { "col_mode", "モード" }, { "col_bright", "明るさ" },
                { "lbl_gname", "ゲーム名" }, { "lbl_gproc", "プロセス (.EXE不要)" }, { "btn_pick_proc", "起動中アプリ選択" },
                { "btn_save_prof", "保存  →" }, { "btn_del_prof", "削除" },
                { "card_theme", "テーマと言語" }, { "lbl_lang", "言語" },
                { "card_ambi", "画面アンビライト" }, { "lbl_region", "範囲" }, { "lbl_smooth", "滑らかさ" },
                { "r_full", "全画面" }, { "r_center", "中央" }, { "r_top", "上部" }, { "r_bottom", "下部" },
                { "card_hk", "ショートカット" }, { "chk_hk", "グローバルショートカットを有効化" },
                { "hk_prof", "次のプロファイル" }, { "hk_mode", "モード切替" }, { "hk_off", "ライト ON/OFF" },
                { "card_sys", "システムとBluetooth" }, { "chk_startup", "Windows起動時に静かに自動起動" },
                { "chk_tray", "閉じるときトレイに格納" }, { "lbl_mac", "BLE MACアドレス" },
                { "btn_scan", "スキャン  →" }, { "btn_cfg_dir", "設定フォルダ" },
                { "tray_open", "開く" }, { "tray_off", "消灯" }, { "tray_exit", "終了" },
                { "tray_ball", "トレイで動作中です。" }, { "already_running", "すでに起動しています。" }
            };

            d["ko"] = new Dictionary<string, string>
            {
                { "nav_studio", "RGB 스튜디오" }, { "nav_games", "게임 프로필" }, { "nav_settings", "설정 및 단축키" },
                { "lbl_theme", "테마" }, { "theme_light", "라이트" }, { "theme_dark", "다크" }, { "theme_dyn", "다이나믹" },
                { "lbl_conn", "연결" }, { "btn_reconnect", "다시 연결" },
                { "st_connecting", "연결 중..." }, { "st_searching", "컨트롤러 검색 중..." },
                { "st_connected", "연결됨" }, { "st_sent", "적용됨" }, { "st_disconnected", "연결 안 됨" },
                { "st_reconnecting", "재연결 중..." }, { "prof_desktop", "프로필: 데스크톱" }, { "prof_game", "게임: " },
                { "h0_tag", "01 / 03  —  RGB STUDIO" }, { "h0_sans", "컨트롤러 조명," }, { "h0_serif", "간편하게." },
                { "h1_tag", "02 / 03  —  GAME PROFILES" }, { "h1_sans", "게임 자동 연동," }, { "h1_serif", "스마트 컬러." },
                { "h2_tag", "03 / 03  —  SETTINGS" }, { "h2_sans", "가벼운 시스템," }, { "h2_serif", "완벽한 제어." },
                { "live_preview", "실시간 미리보기" }, { "color_picker", "색상 선택" },
                { "primary_color", "기본 색상" }, { "secondary_color", "보조 색상" },
                { "btn_apply", "색상 적용  →" }, { "btn_add_prof", "+ 프로필" },
                { "lbl_mode", "조명 모드" }, { "lbl_bright", "밝기" }, { "lbl_speed", "효과 속도" },
                { "lbl_palette", "빠른 색상" }, { "btn_factory", "기본값 복원" },
                { "lbl_quick", "빠른 프로필  ·  CTRL + ALT + F1" },
                { "m_solid", "단색 (Solid)" }, { "m_breath", "숨쉬기" }, { "m_rainbow", "레인보우" },
                { "m_dual", "듀얼 펄스" }, { "m_fire", "불꽃" }, { "m_audio", "오디오 반응" },
                { "m_cpu", "CPU 사용량" }, { "m_ambi", "화면 앰비라이트" }, { "m_off", "끄기" },
                { "chk_auto_game", "게임 실행 시 자동으로 색상 변경" },
                { "col_game", "게임 이름" }, { "col_proc", "프로세스" }, { "col_color", "색상" }, { "col_mode", "모드" }, { "col_bright", "밝기" },
                { "lbl_gname", "게임 이름" }, { "lbl_gproc", "프로세스 (.EXE 제외)" }, { "btn_pick_proc", "실행 중인 앱 선택" },
                { "btn_save_prof", "저장  →" }, { "btn_del_prof", "삭제" },
                { "card_theme", "테마 및 언어" }, { "lbl_lang", "언어" },
                { "card_ambi", "화면 앰비라이트" }, { "lbl_region", "영역" }, { "lbl_smooth", "부드러움" },
                { "r_full", "전체 화면" }, { "r_center", "중앙" }, { "r_top", "상단" }, { "r_bottom", "하단" },
                { "card_hk", "단축키" }, { "chk_hk", "전역 단축키 사용" },
                { "hk_prof", "다음 프로필" }, { "hk_mode", "모드 변경" }, { "hk_off", "조명 켜기/끄기" },
                { "card_sys", "시스템 및 블루투스" }, { "chk_startup", "Windows 시작 시 백그라운드 자동 실행" },
                { "chk_tray", "닫을 때 트레이로 최소화" }, { "lbl_mac", "BLE MAC 주소" },
                { "btn_scan", "검색 및 연결 →" }, { "btn_cfg_dir", "설정 폴더" },
                { "tray_open", "열기" }, { "tray_off", "조명 끄기" }, { "tray_exit", "종료" },
                { "tray_ball", "트레이에서 실행 중입니다." }, { "already_running", "앱이 이미 실행 중입니다." }
            };

            d["zh"] = new Dictionary<string, string>
            {
                { "nav_studio", "RGB 工作室" }, { "nav_games", "游戏配置" }, { "nav_settings", "设置与快捷键" },
                { "lbl_theme", "主题" }, { "theme_light", "浅色" }, { "theme_dark", "深色" }, { "theme_dyn", "动态" },
                { "lbl_conn", "连接状态" }, { "btn_reconnect", "重新连接" },
                { "st_connecting", "正在连接..." }, { "st_searching", "搜索手柄..." },
                { "st_connected", "已连接" }, { "st_sent", "已应用" }, { "st_disconnected", "未连接" },
                { "st_reconnecting", "正在重连..." }, { "prof_desktop", "配置: 桌面" }, { "prof_game", "游戏: " },
                { "h0_tag", "01 / 03  —  RGB 工作室" }, { "h0_sans", "手柄灯效，" }, { "h0_serif", "触手可及。" },
                { "h1_tag", "02 / 03  —  游戏配置" }, { "h1_sans", "Steam 与游戏，" }, { "h1_serif", "自动配色。" },
                { "h2_tag", "03 / 03  —  设置与快捷键" }, { "h2_sans", "极简轻量，" }, { "h2_serif", "完全掌控。" },
                { "live_preview", "实时预览" }, { "color_picker", "取色器" },
                { "primary_color", "主色" }, { "secondary_color", "副色" },
                { "btn_apply", "应用颜色  →" }, { "btn_add_prof", "+ 保存" },
                { "lbl_mode", "灯光模式" }, { "lbl_bright", "亮度" }, { "lbl_speed", "速度" },
                { "lbl_palette", "快捷色板" }, { "btn_factory", "恢复默认" },
                { "lbl_quick", "快捷配置  ·  按 CTRL + ALT + F1 切换" },
                { "m_solid", "纯色常亮" }, { "m_breath", "呼吸灯" }, { "m_rainbow", "彩虹循环" },
                { "m_dual", "双色渐变" }, { "m_fire", "火焰效果" }, { "m_audio", "音乐律动" },
                { "m_cpu", "CPU 负载联动" }, { "m_ambi", "屏幕氛围灯" }, { "m_off", "关闭灯光" },
                { "chk_auto_game", "启动游戏时自动切换手柄灯效" },
                { "col_game", "游戏名称" }, { "col_proc", "进程名" }, { "col_color", "颜色" }, { "col_mode", "模式" }, { "col_bright", "亮度" },
                { "lbl_gname", "游戏名称" }, { "lbl_gproc", "进程名 (不含 .EXE)" }, { "btn_pick_proc", "选择运行中程序" },
                { "btn_save_prof", "保存  →" }, { "btn_del_prof", "删除" },
                { "card_theme", "主题与语言" }, { "lbl_lang", "语言" },
                { "card_ambi", "屏幕氛围灯" }, { "lbl_region", "采样区域" }, { "lbl_smooth", "平滑度" },
                { "r_full", "全屏" }, { "r_center", "中心" }, { "r_top", "顶部" }, { "r_bottom", "底部" },
                { "card_hk", "全局快捷键" }, { "chk_hk", "启用游戏内快捷键" },
                { "hk_prof", "切换配置" }, { "hk_mode", "切换模式" }, { "hk_off", "开关灯光" },
                { "card_sys", "系统与蓝牙" }, { "chk_startup", "随 Windows 静默启动 (零负载)" },
                { "chk_tray", "关闭时最小化到托盘" }, { "lbl_mac", "BLE MAC 地址" },
                { "btn_scan", "扫描并连接 →" }, { "btn_cfg_dir", "配置目录" },
                { "tray_open", "打开窗口" }, { "tray_off", "关闭灯光" }, { "tray_exit", "退出" },
                { "tray_ball", "已在托盘静默运行。" }, { "already_running", "程序已在运行中。" }
            };

            return d;
        }
    }
}
