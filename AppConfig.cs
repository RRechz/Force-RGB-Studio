using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GamePowerRgbStudio
{
    public class GameProfile
    {
        public string GameName { get; set; }
        public string ProcessName { get; set; }
        public string HexColor { get; set; }
        public string Mode { get; set; }
        public int Brightness { get; set; }
        public bool Enabled { get; set; }

        public GameProfile()
        {
            GameName = "";
            ProcessName = "";
            HexColor = "#00FFFF";
            Mode = "Solid";
            Brightness = 100;
            Enabled = true;
        }
    }

    public class QuickProfile
    {
        public string Name { get; set; }
        public string HexColor { get; set; }
        public string SecondaryHex { get; set; }
        public string Mode { get; set; }
        public int Brightness { get; set; }

        public QuickProfile()
        {
            Name = "Yeni Profil";
            HexColor = "#00D4FF";
            SecondaryHex = "#A000FF";
            Mode = "Solid";
            Brightness = 100;
        }
    }

    public class AppConfig
    {
        public string ControllerMac { get; set; }
        public string Player2Mac { get; set; }
        public bool OpenRgbSyncEnabled { get; set; }
        public bool NightModeEnabled { get; set; }
        public string LastUpdateCheckUtc { get; set; }
        public string DefaultHexColor { get; set; }
        public string SecondaryHexColor { get; set; }
        public string DefaultMode { get; set; } // Solid, Breathing, Rainbow, DualPulse, Fire, Audio, CpuLoad, Ambilight, Off
        public int DefaultBrightness { get; set; }
        public int EffectSpeed { get; set; } // 1..10
        public string AmbilightRegion { get; set; } // Full, Center, Top, Bottom
        public int AmbilightSmoothing { get; set; } // 0..90
        public bool AutoGameProfiles { get; set; }
        public bool MinimizeToTray { get; set; }
        public bool GlobalHotkeysEnabled { get; set; }
        public string ThemeMode { get; set; } // Light, Dark, Dynamic
        public string Language { get; set; } // auto, tr, en, de, fr, es, pt, ru, ja, ko, zh
        public int MotorLeftPct { get; set; }
        public int MotorRightPct { get; set; }
        public bool SmartHapticTrigger { get; set; }
        public bool SmartHapticGsi { get; set; }
        public bool SmartHapticBass { get; set; }
        public bool BatteryRgbAlerts { get; set; }
        public string[] SlotHexColors { get; set; }
        public List<QuickProfile> QuickProfiles { get; set; }
        public List<GameProfile> Profiles { get; set; }

        public AppConfig()
        {
            ControllerMac = "98:B6:ED:72:22:DD";
            Player2Mac = "";
            OpenRgbSyncEnabled = false;
            NightModeEnabled = false;
            LastUpdateCheckUtc = "";
            DefaultHexColor = "#00D4FF";
            SecondaryHexColor = "#A000FF";
            DefaultMode = "Solid";
            DefaultBrightness = 100;
            EffectSpeed = 5;
            AmbilightRegion = "Full";
            AmbilightSmoothing = 55;
            AutoGameProfiles = true;
            MinimizeToTray = true;
            GlobalHotkeysEnabled = true;
            ThemeMode = "Light";
            Language = "auto";
            MotorLeftPct = 100;
            MotorRightPct = 100;
            SmartHapticTrigger = false;
            SmartHapticGsi = false;
            SmartHapticBass = false;
            BatteryRgbAlerts = true;
            SlotHexColors = new[] { "#FF0033", "#00FF66", "#0088FF", "#A000FF" };
            QuickProfiles = new List<QuickProfile>
            {
                new QuickProfile { Name = "PlayStation Mavi", HexColor = "#00439C", SecondaryHex = "#00D4FF", Mode = "Solid", Brightness = 100 },
                new QuickProfile { Name = "Neon Siber", HexColor = "#00FFFF", SecondaryHex = "#FF0099", Mode = "DualPulse", Brightness = 100 },
                new QuickProfile { Name = "Müzik Tepkili", HexColor = "#A000FF", SecondaryHex = "#00FFFF", Mode = "Audio", Brightness = 100 },
                new QuickProfile { Name = "Ekran Ambilight", HexColor = "#00D4FF", SecondaryHex = "#FFFFFF", Mode = "Ambilight", Brightness = 100 },
                new QuickProfile { Name = "Şömine Ateşi", HexColor = "#FF3300", SecondaryHex = "#FFAA00", Mode = "Fire", Brightness = 100 }
            };
            Profiles = new List<GameProfile>
            {
                new GameProfile { GameName = "Cyberpunk 2077", ProcessName = "Cyberpunk2077", HexColor = "#FFE600", Mode = "Solid", Brightness = 100, Enabled = true },
                new GameProfile { GameName = "God of War", ProcessName = "GoW", HexColor = "#0070FF", Mode = "Breathing", Brightness = 100, Enabled = true },
                new GameProfile { GameName = "Red Dead Redemption 2", ProcessName = "RDR2", HexColor = "#FF1E00", Mode = "Fire", Brightness = 100, Enabled = true },
                new GameProfile { GameName = "Elden Ring", ProcessName = "eldenring", HexColor = "#FFAA00", Mode = "Breathing", Brightness = 95, Enabled = true },
                new GameProfile { GameName = "EA FC / FIFA", ProcessName = "FC25", HexColor = "#00FF66", Mode = "Solid", Brightness = 100, Enabled = true },
                new GameProfile { GameName = "GTA V", ProcessName = "GTA5", HexColor = "#00E676", Mode = "Solid", Brightness = 100, Enabled = true },
                new GameProfile { GameName = "Rocket League", ProcessName = "RocketLeague", HexColor = "#FF5500", Mode = "Rainbow", Brightness = 100, Enabled = true },
                new GameProfile { GameName = "Hollow Knight", ProcessName = "hollow_knight", HexColor = "#DDEEFF", Mode = "Breathing", Brightness = 90, Enabled = true }
            };
        }

        public static string ConfigPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "GamePowerRgbStudio");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "config.json");
            }
        }

        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    var ser = new JavaScriptSerializer();
                    var cfg = ser.Deserialize<AppConfig>(json);
                    if (cfg != null)
                    {
                        var def = new AppConfig();
                        if (cfg.Profiles == null) cfg.Profiles = def.Profiles;
                        if (cfg.QuickProfiles == null || cfg.QuickProfiles.Count == 0) cfg.QuickProfiles = def.QuickProfiles;
                        if (cfg.SlotHexColors == null || cfg.SlotHexColors.Length < 4) cfg.SlotHexColors = def.SlotHexColors;
                        if (string.IsNullOrWhiteSpace(cfg.DefaultHexColor)) cfg.DefaultHexColor = def.DefaultHexColor;
                        if (string.IsNullOrWhiteSpace(cfg.SecondaryHexColor)) cfg.SecondaryHexColor = def.SecondaryHexColor;
                        if (string.IsNullOrWhiteSpace(cfg.DefaultMode)) cfg.DefaultMode = def.DefaultMode;
                        if (string.IsNullOrWhiteSpace(cfg.AmbilightRegion)) cfg.AmbilightRegion = "Full";
                        if (string.IsNullOrWhiteSpace(cfg.ThemeMode)) cfg.ThemeMode = "Light";
                        if (string.IsNullOrWhiteSpace(cfg.Language)) cfg.Language = "auto";
                        if (cfg.EffectSpeed < 1 || cfg.EffectSpeed > 10) cfg.EffectSpeed = 5;
                        return cfg;
                    }
                }
            }
            catch { }
            return new AppConfig();
        }

        public void Save()
        {
            try
            {
                var ser = new JavaScriptSerializer();
                File.WriteAllText(ConfigPath, ser.Serialize(this));
            }
            catch { }
        }
    }

    public static class StartupHelper
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "GamePowerRgbStudio";

        public static bool IsEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (key == null) return false;
                    var val = key.GetValue(AppName) as string;
                    return !string.IsNullOrEmpty(val);
                }
            }
            catch { return false; }
        }

        public static void SetEnabled(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (key == null) return;
                    if (enable)
                        key.SetValue(AppName, "\"" + Application.ExecutablePath + "\" --minimized");
                    else
                        key.DeleteValue(AppName, false);
                }
            }
            catch { }
        }
    }
}
