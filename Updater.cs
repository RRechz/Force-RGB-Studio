using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GamePowerRgbStudio
{
    public class UpdateCheckResult
    {
        public bool Success;
        public bool UpdateAvailable;
        public bool IsInstalledMode;
        public string CurrentVersion;
        public string LatestVersion;
        public string AssetName;
        public string DownloadUrl;
        public string ReleaseUrl;
        public string ErrorMessage;
    }

    public class FirmwareCheckResult
    {
        public bool Success;
        public bool UpdateAvailable;
        public bool CatalogMatch;
        public bool UsedOfflineFallback;
        public string InstalledVersion;
        public string LatestVersion;
        public string VidHex;
        public string PidHex;
        public string OemModel;
        public string OfficialUpdater;
        public string Notes;
        public string ErrorMessage;
    }

    public static class FirmwareUpdater
    {
        private const string CatalogUrl = "https://raw.githubusercontent.com/RRechz/Force-RGB-Studio/main/firmware-catalog.json";

        public static Task<FirmwareCheckResult> CheckAsync(DeviceFirmwareInfo hw)
        {
            return Task.Run(() =>
            {
                var res = new FirmwareCheckResult
                {
                    InstalledVersion = hw != null ? hw.VersionCode : "",
                    VidHex = hw != null ? hw.VidHex : "",
                    PidHex = hw != null ? hw.PidHex : "",
                    OemModel = hw != null ? hw.DeviceName : "",
                    OfficialUpdater = "KeyLinker Mobile App (Android / iOS)"
                };

                if (hw == null || string.IsNullOrEmpty(hw.VersionCode))
                {
                    res.Success = false;
                    res.ErrorMessage = "Controller firmware could not be read.";
                    return res;
                }

                string json = null;
                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    var req = (HttpWebRequest)WebRequest.Create(CatalogUrl);
                    req.UserAgent = "ForceRgbStudio-FwCheck/" + AppUpdater.CurrentVersion;
                    req.Timeout = 7000;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        json = sr.ReadToEnd();
                }
                catch
                {
                    res.UsedOfflineFallback = true;
                }

                // Built-in offline fallback catalog
                if (string.IsNullOrWhiteSpace(json))
                {
                    json = "{\"controllers\":[{\"vid\":\"101C\",\"pid\":\"2008\",\"oemModel\":\"AL-NS2286H\",\"latestFirmware\":\"03.68.56\",\"officialUpdater\":\"KeyLinker Mobile App (Android / iOS)\",\"notes\":\"Factory verified BLE + XInput + Hall-Effect firmware.\"}]}";
                }

                try
                {
                    var ser = new JavaScriptSerializer();
                    var root = ser.DeserializeObject(json) as Dictionary<string, object>;
                    if (root != null && root.ContainsKey("controllers") && root["controllers"] is object[])
                    {
                        foreach (var item in (object[])root["controllers"])
                        {
                            var c = item as Dictionary<string, object>;
                            if (c == null) continue;
                            string vid = c.ContainsKey("vid") && c["vid"] != null ? c["vid"].ToString() : "";
                            string pid = c.ContainsKey("pid") && c["pid"] != null ? c["pid"].ToString() : "";
                            if (vid.Equals(hw.VidHex, StringComparison.OrdinalIgnoreCase) &&
                                pid.Equals(hw.PidHex, StringComparison.OrdinalIgnoreCase))
                            {
                                res.CatalogMatch = true;
                                res.LatestVersion = c.ContainsKey("latestFirmware") && c["latestFirmware"] != null ? c["latestFirmware"].ToString() : hw.VersionCode;
                                if (c.ContainsKey("oemModel") && c["oemModel"] != null) res.OemModel = c["oemModel"].ToString();
                                if (c.ContainsKey("officialUpdater") && c["officialUpdater"] != null) res.OfficialUpdater = c["officialUpdater"].ToString();
                                if (c.ContainsKey("notes") && c["notes"] != null) res.Notes = c["notes"].ToString();
                                res.UpdateAvailable = CompareFwStrings(res.LatestVersion, hw.VersionCode) > 0;
                                break;
                            }
                        }
                    }
                    res.Success = true;
                }
                catch (Exception ex)
                {
                    res.Success = false;
                    res.ErrorMessage = ex.Message;
                }
                return res;
            });
        }

        private static int CompareFwStrings(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0;
            string[] pa = a.Split('.');
            string[] pb = b.Split('.');
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                int va = 0, vb = 0;
                if (i < pa.Length) int.TryParse(pa[i], System.Globalization.NumberStyles.HexNumber, null, out va);
                if (i < pb.Length) int.TryParse(pb[i], System.Globalization.NumberStyles.HexNumber, null, out vb);
                if (va != vb) return va.CompareTo(vb);
            }
            return 0;
        }
    }

    public static class AppUpdater
    {
        public const string CurrentVersion = "1.2.0";
        private const string LatestReleaseApi = "https://api.github.com/repos/RRechz/Force-RGB-Studio/releases/latest";
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ForceRgbStudio";

        public static bool IsInstalledBuild()
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Application.ExecutablePath) ?? "";
                string expectedDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ForceRgbStudio");
                if (exeDir.TrimEnd('\\').Equals(expectedDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                    return true;

                using (var key = Registry.CurrentUser.OpenSubKey(UninstallKey, false))
                {
                    if (key != null)
                    {
                        string loc = key.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(loc) &&
                            exeDir.TrimEnd('\\').Equals(loc.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }
            catch { }
            return false;
        }

        public static Task<UpdateCheckResult> CheckForUpdatesAsync()
        {
            return Task.Run(() =>
            {
                bool isSetup = IsInstalledBuild();
                string targetAsset = isSetup ? "ForceRgbStudio-Setup.exe" : "ForceRgbStudio.exe";
                var res = new UpdateCheckResult
                {
                    CurrentVersion = CurrentVersion,
                    IsInstalledMode = isSetup,
                    AssetName = targetAsset
                };

                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    var req = (HttpWebRequest)WebRequest.Create(LatestReleaseApi);
                    req.UserAgent = "ForceRgbStudio-Updater/" + CurrentVersion;
                    req.Accept = "application/vnd.github+json";
                    req.Timeout = 10000;

                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    {
                        string json = sr.ReadToEnd();
                        var ser = new JavaScriptSerializer();
                        var root = ser.DeserializeObject(json) as Dictionary<string, object>;
                        if (root == null)
                        {
                            res.ErrorMessage = "Invalid GitHub API response.";
                            return res;
                        }

                        string tag = root.ContainsKey("tag_name") && root["tag_name"] != null ? root["tag_name"].ToString() : "";
                        string htmlUrl = root.ContainsKey("html_url") && root["html_url"] != null ? root["html_url"].ToString() : "";
                        string cleanLatest = tag.Trim().TrimStart('v', 'V');

                        res.LatestVersion = cleanLatest;
                        res.ReleaseUrl = htmlUrl;
                        res.Success = true;

                        Version curVer, latVer;
                        if (Version.TryParse(CurrentVersion, out curVer) && Version.TryParse(cleanLatest, out latVer))
                        {
                            res.UpdateAvailable = latVer > curVer;
                        }

                        if (root.ContainsKey("assets") && root["assets"] is object[])
                        {
                            foreach (var item in (object[])root["assets"])
                            {
                                var a = item as Dictionary<string, object>;
                                if (a == null) continue;
                                string name = a.ContainsKey("name") && a["name"] != null ? a["name"].ToString() : "";
                                string url = a.ContainsKey("browser_download_url") && a["browser_download_url"] != null ? a["browser_download_url"].ToString() : "";
                                if (name.Equals(targetAsset, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(url))
                                {
                                    res.DownloadUrl = url;
                                    break;
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    res.Success = false;
                    res.ErrorMessage = ex.Message;
                }
                return res;
            });
        }

        public static Task<string> DownloadAssetAsync(string downloadUrl, string fileName)
        {
            return Task.Run(() =>
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                string tempFile = Path.Combine(Path.GetTempPath(), "ForceRgbUpdate_" + fileName);
                if (File.Exists(tempFile)) File.Delete(tempFile);

                using (var wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "ForceRgbStudio-Updater/" + CurrentVersion);
                    wc.DownloadFile(downloadUrl, tempFile);
                }
                return tempFile;
            });
        }

        public static void LaunchDownloadedUpdateAndExit(string downloadedPath, bool isInstalledBuild)
        {
            if (isInstalledBuild)
            {
                // Launch the new Setup EXE — it automatically closes running app, updates install dir, and relaunches
                Process.Start(new ProcessStartInfo
                {
                    FileName = downloadedPath,
                    UseShellExecute = true
                });
            }
            else
            {
                // Portable self-replace script: wait for current EXE to exit, overwrite it, relaunch, self-delete
                string currentExe = Application.ExecutablePath;
                string cmdPath = Path.Combine(Path.GetTempPath(), "forcergb_portable_update.cmd");
                string script =
                    "@echo off\r\n" +
                    "timeout /t 2 /nobreak >nul\r\n" +
                    "move /y \"" + downloadedPath + "\" \"" + currentExe + "\" >nul\r\n" +
                    "start \"\" \"" + currentExe + "\"\r\n" +
                    "del \"%~f0\"\r\n";
                File.WriteAllText(cmdPath, script, Encoding.Default);

                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c \"" + cmdPath + "\"",
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true
                });
            }
        }
    }
}
