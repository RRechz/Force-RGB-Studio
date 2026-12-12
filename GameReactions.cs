using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace GamePowerRgbStudio
{
    // Native Windows XInput reader (zero external dependencies)
    public static class XInputReader
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct XINPUT_GAMEPAD
        {
            public ushort wButtons;
            public byte bLeftTrigger;
            public byte bRightTrigger;
            public short sThumbLX;
            public short sThumbLY;
            public short sThumbRX;
            public short sThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct XINPUT_STATE
        {
            public uint dwPacketNumber;
            public XINPUT_GAMEPAD Gamepad;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct XINPUT_VIBRATION
        {
            public ushort wLeftMotorSpeed;
            public ushort wRightMotorSpeed;
        }

        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState14(uint dwUserIndex, out XINPUT_STATE pState);

        [DllImport("xinput1_4.dll", EntryPoint = "XInputSetState")]
        private static extern uint XInputSetState14(uint dwUserIndex, ref XINPUT_VIBRATION pVibration);

        private static int _pulseSeq = 0;

        public static bool SetVibration(int leftPct, int rightPct)
        {
            int lp = Math.Max(0, Math.Min(100, leftPct));
            int rp = Math.Max(0, Math.Min(100, rightPct));
            var vib = new XINPUT_VIBRATION
            {
                wLeftMotorSpeed = (ushort)Math.Round(lp * 65535.0 / 100.0),
                wRightMotorSpeed = (ushort)Math.Round(rp * 65535.0 / 100.0)
            };
            bool anyOk = false;
            try
            {
                for (uint i = 0; i < 4; i++)
                {
                    XINPUT_STATE st;
                    if (XInputGetState14(i, out st) == 0)
                    {
                        if (XInputSetState14(i, ref vib) == 0) anyOk = true;
                        break;
                    }
                }
            }
            catch { }
            return anyOk;
        }

        public static void StopVibration()
        {
            Interlocked.Increment(ref _pulseSeq);
            var zero = new XINPUT_VIBRATION { wLeftMotorSpeed = 0, wRightMotorSpeed = 0 };
            try
            {
                for (uint i = 0; i < 4; i++)
                    XInputSetState14(i, ref zero);
            }
            catch { }
        }

        public static void TriggerPulse(int leftPct, int rightPct, int durationMs)
        {
            int seq = Interlocked.Increment(ref _pulseSeq);
            if (!SetVibration(leftPct, rightPct)) return;
            Task.Delay(Math.Max(40, Math.Min(2500, durationMs))).ContinueWith(_ =>
            {
                if (Volatile.Read(ref _pulseSeq) == seq)
                {
                    var zero = new XINPUT_VIBRATION { wLeftMotorSpeed = 0, wRightMotorSpeed = 0 };
                    try
                    {
                        for (uint i = 0; i < 4; i++) XInputSetState14(i, ref zero);
                    }
                    catch { }
                }
            });
        }

        public static bool TryReadAny(out XINPUT_GAMEPAD pad)
        {
            pad = default(XINPUT_GAMEPAD);
            try
            {
                for (uint i = 0; i < 4; i++)
                {
                    XINPUT_STATE st;
                    if (XInputGetState14(i, out st) == 0)
                    {
                        pad = st.Gamepad;
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        public static void ComputeReactiveColor(Color primary, Color secondary, int baseBright, out Color outColor, out int outBright, out string telemetry)
        {
            XINPUT_GAMEPAD pad;
            if (!TryReadAny(out pad))
            {
                outColor = primary;
                outBright = baseBright;
                telemetry = "XINPUT IDLE";
                return;
            }

            double rt = pad.bRightTrigger / 255.0;
            double lt = pad.bLeftTrigger / 255.0;
            bool anyBtn = pad.wButtons != 0;

            if (rt > 0.08)
            {
                // RT (Fire / Throttle): blend toward secondary color + surge brightness
                outColor = ColorUtils.Lerp(primary, secondary, Math.Min(1.0, rt * 1.15));
                outBright = Math.Min(100, (int)Math.Round(baseBright * (0.55 + 0.45 * rt)));
                telemetry = "RT " + (int)(rt * 100) + "%";
            }
            else if (lt > 0.08)
            {
                // LT (Aim / Brake): crisp ice-white tint
                outColor = ColorUtils.Lerp(primary, Color.FromArgb(225, 245, 255), lt * 0.75);
                outBright = Math.Min(100, (int)Math.Round(baseBright * (0.60 + 0.40 * lt)));
                telemetry = "LT " + (int)(lt * 100) + "%";
            }
            else if (anyBtn)
            {
                // Face button press: subtle vivid pulse
                outColor = ColorUtils.Lerp(primary, secondary, 0.35);
                outBright = baseBright;
                telemetry = "BTN ACTIVE";
            }
            else
            {
                // Calm resting glow
                outColor = primary;
                outBright = Math.Max(15, (int)Math.Round(baseBright * 0.55));
                telemetry = "XINPUT READY";
            }
        }
    }

    // Lazy local HTTP Game State Integration (GSI) listener for CS2 & Dota 2
    public class SteamGsiServer : IDisposable
    {
        public const int Port = 47291;
        private HttpListener _listener;
        private CancellationTokenSource _cts;
        private readonly object _stateLock = new object();

        private Color _gsiColor = Color.FromArgb(0, 180, 255);
        private int _gsiBright = 100;
        private string _gsiLabel = "GSI WAITING";
        private DateTime _lastPacketUtc = DateTime.MinValue;
        private int _prevHp = -1;
        private int _prevFlashed = 0;
        private string _prevBomb = "";
        private bool _pendingHaptic = false;
        private int _hapticLeft = 0, _hapticRight = 0, _hapticMs = 0;

        public bool IsRunning { get { return _listener != null && _listener.IsListening; } }

        public bool TryConsumeHapticEvent(out int leftPct, out int rightPct, out int durationMs)
        {
            lock (_stateLock)
            {
                if (!_pendingHaptic)
                {
                    leftPct = 0; rightPct = 0; durationMs = 0;
                    return false;
                }
                _pendingHaptic = false;
                leftPct = _hapticLeft;
                rightPct = _hapticRight;
                durationMs = _hapticMs;
                return true;
            }
        }

        public void EnsureStarted()
        {
            if (IsRunning) return;
            try
            {
                _cts = new CancellationTokenSource();
                _listener = new HttpListener();
                _listener.Prefixes.Add("http://127.0.0.1:" + Port + "/");
                _listener.Start();
                Task.Run(() => ListenLoopAsync(_cts.Token));
            }
            catch
            {
                Stop();
            }
        }

        public void Stop()
        {
            try { if (_cts != null) _cts.Cancel(); } catch { }
            try { if (_listener != null) { _listener.Stop(); _listener.Close(); } } catch { }
            _listener = null;
            _cts = null;
        }

        public bool TryGetLiveState(Color fallbackColor, int maxBright, out Color color, out int bright, out string telemetry)
        {
            lock (_stateLock)
            {
                if ((DateTime.UtcNow - _lastPacketUtc).TotalSeconds > 8.0)
                {
                    color = fallbackColor;
                    bright = maxBright;
                    telemetry = "GSI :" + Port;
                    return false;
                }
                color = _gsiColor;
                bright = (int)Math.Round(_gsiBright * (maxBright / 100.0));
                telemetry = _gsiLabel;
                return true;
            }
        }

        private async Task ListenLoopAsync(CancellationToken ct)
        {
            var ser = new JavaScriptSerializer();
            while (!ct.IsCancellationRequested && _listener != null && _listener.IsListening)
            {
                try
                {
                    var ctx = await _listener.GetContextAsync();
                    try
                    {
                        using (var reader = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                        {
                            string json = await reader.ReadToEndAsync();
                            if (!string.IsNullOrWhiteSpace(json))
                                ParseGsiJson(ser, json);
                        }
                        ctx.Response.StatusCode = 200;
                        ctx.Response.Close();
                    }
                    catch
                    {
                        try { ctx.Response.Close(); } catch { }
                    }
                }
                catch { break; }
            }
        }

        private void ParseGsiJson(JavaScriptSerializer ser, string json)
        {
            var root = ser.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) return;

            // Detect CS2 vs Dota 2
            var player = GetDict(root, "player");
            var hero = GetDict(root, "hero");
            var round = GetDict(root, "round");

            Color c = Color.FromArgb(0, 180, 255);
            int br = 90;
            string label = "GSI LIVE";

            int hLeft = 0, hRight = 0, hMs = 0;

            if (hero != null)
            {
                // Dota 2 GSI
                bool alive = GetBool(hero, "alive", true);
                int hpPct = GetInt(hero, "health_percent", 100);
                if (_prevHp > 0 && hpPct < _prevHp - 4)
                {
                    int drop = Math.Min(50, _prevHp - hpPct);
                    hLeft = Math.Min(95, 35 + drop); hRight = Math.Min(85, 25 + drop); hMs = 170;
                }
                _prevHp = alive ? hpPct : 0;

                if (!alive) { c = Color.FromArgb(120, 0, 10); br = 30; label = "DOTA DEAD"; }
                else if (hpPct <= 25) { c = Color.FromArgb(255, 15, 15); br = 100; label = "HP " + hpPct + "%"; }
                else if (hpPct <= 55) { c = Color.FromArgb(255, 145, 0); br = 90; label = "HP " + hpPct + "%"; }
                else { c = Color.FromArgb(0, 230, 130); br = 85; label = "HP " + hpPct + "%"; }
            }
            else if (player != null)
            {
                // CS2 GSI
                var state = GetDict(player, "state");
                int hp = state != null ? GetInt(state, "health", 100) : 100;
                int flashed = state != null ? GetInt(state, "flashed", 0) : 0;
                int burning = state != null ? GetInt(state, "burning", 0) : 0;
                string team = GetStr(player, "team");
                string bomb = round != null ? GetStr(round, "bomb") : "";

                if (flashed > 90 && _prevFlashed <= 90) { hLeft = 80; hRight = 100; hMs = 260; }
                else if (bomb == "exploded" && _prevBomb != "exploded") { hLeft = 100; hRight = 90; hMs = 420; }
                else if (_prevHp > 0 && hp < _prevHp)
                {
                    int dmg = Math.Min(60, _prevHp - hp);
                    hLeft = Math.Min(95, 40 + dmg); hRight = Math.Min(85, 30 + dmg); hMs = 160;
                }
                else if (burning > 10) { hLeft = 25; hRight = 45; hMs = 110; }

                _prevHp = hp;
                _prevFlashed = flashed;
                _prevBomb = bomb;

                if (flashed > 90) { c = Color.White; br = 100; label = "FLASHED!"; }
                else if (burning > 10) { c = Color.FromArgb(255, 65, 0); br = 100; label = "BURNING!"; }
                else if (bomb == "planted") { c = Color.FromArgb(255, 110, 0); br = 100; label = "BOMB PLANTED"; }
                else if (bomb == "exploded") { c = Color.FromArgb(255, 20, 0); br = 100; label = "BOOM"; }
                else if (bomb == "defused") { c = Color.FromArgb(0, 255, 120); br = 100; label = "DEFUSED"; }
                else if (hp <= 0) { c = Color.FromArgb(120, 0, 10); br = 25; label = "ELIMINATED"; }
                else if (hp <= 25) { c = Color.FromArgb(255, 15, 20); br = 100; label = "LOW HP " + hp; }
                else if (team == "CT") { c = Color.FromArgb(0, 125, 255); br = 85; label = "CT · HP " + hp; }
                else if (team == "T") { c = Color.FromArgb(255, 165, 0); br = 85; label = "T · HP " + hp; }
                else { c = Color.FromArgb(0, 200, 255); br = 80; label = "CS2 · HP " + hp; }
            }

            lock (_stateLock)
            {
                _gsiColor = c;
                _gsiBright = br;
                _gsiLabel = label;
                _lastPacketUtc = DateTime.UtcNow;
                if (hMs > 0)
                {
                    _pendingHaptic = true;
                    _hapticLeft = hLeft;
                    _hapticRight = hRight;
                    _hapticMs = hMs;
                }
            }
        }

        private static Dictionary<string, object> GetDict(Dictionary<string, object> d, string k)
        {
            object v; return (d != null && d.TryGetValue(k, out v)) ? v as Dictionary<string, object> : null;
        }
        private static int GetInt(Dictionary<string, object> d, string k, int def)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                try { return Convert.ToInt32(v); } catch { }
            }
            return def;
        }
        private static bool GetBool(Dictionary<string, object> d, string k, bool def)
        {
            object v;
            if (d != null && d.TryGetValue(k, out v) && v != null)
            {
                try { return Convert.ToBoolean(v); } catch { }
            }
            return def;
        }
        private static string GetStr(Dictionary<string, object> d, string k)
        {
            object v; return (d != null && d.TryGetValue(k, out v) && v != null) ? v.ToString() : "";
        }

        public void Dispose() { Stop(); }
    }

    public class InstalledSteamGame
    {
        public string AppId;
        public string Name;
        public string ProcessName;
        public string InstallPath;
        public override string ToString() { return Name + "  [" + ProcessName + ".exe]"; }
    }

    public static class SteamLibraryScanner
    {
        public static List<string> GetSteamLibraryPaths()
        {
            var libs = new List<string>();
            try
            {
                string steamPath = null;
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam", false))
                    if (key != null) steamPath = key.GetValue("SteamPath") as string;

                if (string.IsNullOrEmpty(steamPath))
                {
                    string def = @"C:\Program Files (x86)\Steam";
                    if (Directory.Exists(def)) steamPath = def;
                }
                if (string.IsNullOrEmpty(steamPath)) return libs;
                steamPath = steamPath.Replace('/', '\\');
                if (Directory.Exists(steamPath)) libs.Add(steamPath);

                string vdf = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf))
                {
                    string txt = File.ReadAllText(vdf);
                    foreach (Match m in Regex.Matches(txt, "\"path\"\\s+\"([^\"]+)\""))
                    {
                        string p = m.Groups[1].Value.Replace("\\\\", "\\");
                        if (Directory.Exists(p) && !libs.Any(x => x.Equals(p, StringComparison.OrdinalIgnoreCase)))
                            libs.Add(p);
                    }
                }
            }
            catch { }
            return libs;
        }

        public static List<InstalledSteamGame> ScanInstalledGames()
        {
            var result = new List<InstalledSteamGame>();
            foreach (string lib in GetSteamLibraryPaths())
            {
                string appsDir = Path.Combine(lib, "steamapps");
                if (!Directory.Exists(appsDir)) continue;
                foreach (string acf in Directory.GetFiles(appsDir, "appmanifest_*.acf"))
                {
                    try
                    {
                        string content = File.ReadAllText(acf);
                        string appId = MatchVal(content, "appid");
                        string name = MatchVal(content, "name");
                        string installDir = MatchVal(content, "installdir");
                        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(installDir)) continue;
                        if (name.IndexOf("Steamworks Common", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                        string fullDir = Path.Combine(appsDir, "common", installDir);
                        string exe = FindMainExe(fullDir, installDir);
                        result.Add(new InstalledSteamGame
                        {
                            AppId = appId,
                            Name = name,
                            ProcessName = exe,
                            InstallPath = fullDir
                        });
                    }
                    catch { }
                }
            }
            return result.OrderBy(g => g.Name).ToList();
        }

        private static string MatchVal(string text, string key)
        {
            var m = Regex.Match(text, "\"" + key + "\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : "";
        }

        private static string FindMainExe(string dir, string fallback)
        {
            try
            {
                if (!Directory.Exists(dir)) return fallback;
                var exes = Directory.GetFiles(dir, "*.exe", SearchOption.TopDirectoryOnly)
                    .Where(f =>
                    {
                        string n = Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
                        return !n.Contains("unins") && !n.Contains("crash") && !n.Contains("redist") && !n.Contains("setup");
                    })
                    .OrderByDescending(f => new FileInfo(f).Length)
                    .ToList();
                if (exes.Count > 0) return Path.GetFileNameWithoutExtension(exes[0]);
            }
            catch { }
            return fallback;
        }

        public static string InstallGsiConfigs()
        {
            int installed = 0;
            var installedList = new List<string>();
            string cfgText =
                "\"Force RGB Studio GSI\"\n" +
                "{\n" +
                "  \"uri\" \"http://127.0.0.1:" + SteamGsiServer.Port + "\"\n" +
                "  \"timeout\" \"5.0\"\n" +
                "  \"buffer\" \"0.1\"\n" +
                "  \"throttle\" \"0.2\"\n" +
                "  \"heartbeat\" \"10.0\"\n" +
                "  \"data\"\n" +
                "  {\n" +
                "    \"provider\" \"1\"\n" +
                "    \"map\" \"1\"\n" +
                "    \"round\" \"1\"\n" +
                "    \"player_id\" \"1\"\n" +
                "    \"player_state\" \"1\"\n" +
                "    \"hero\" \"1\"\n" +
                "  }\n" +
                "}\n";

            foreach (string lib in GetSteamLibraryPaths())
            {
                string cs2Cfg = Path.Combine(lib, "steamapps", "common", "Counter-Strike Global Offensive", "game", "csgo", "cfg");
                if (Directory.Exists(cs2Cfg))
                {
                    File.WriteAllText(Path.Combine(cs2Cfg, "gamestate_integration_forcergb.cfg"), cfgText);
                    installed++; installedList.Add("CS2");
                }
                string dotaCfg = Path.Combine(lib, "steamapps", "common", "dota 2 beta", "game", "dota", "cfg");
                if (Directory.Exists(dotaCfg))
                {
                    File.WriteAllText(Path.Combine(dotaCfg, "gamestate_integration_forcergb.cfg"), cfgText);
                    installed++; installedList.Add("Dota 2");
                }
            }

            if (installed == 0) return "CS2 / Dota 2 not found in Steam libraries.";
            return "GSI configured for: " + string.Join(", ", installedList);
        }
    }
}
