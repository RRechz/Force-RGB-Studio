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

    public static class AppUpdater
    {
        public const string CurrentVersion = "1.1.1";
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
