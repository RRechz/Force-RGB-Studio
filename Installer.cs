using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ForceRgbInstaller
{
    static class InstallerProgram
    {
        private const string AppName = "Force RGB Studio";
        private const string Publisher = "Babel Software · Mustafa Burak Özcan (RRechz)";
        private const string Version = "1.2.0";
        private const string ExeName = "ForceRgbStudio.exe";
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ForceRgbStudio";

        private static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ForceRgbStudio"); }
        }

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool uninstall = args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase));
            bool silent = args.Any(a => a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("--silent", StringComparison.OrdinalIgnoreCase));

            if (uninstall)
            {
                DoUninstall(silent);
                return;
            }

            if (silent)
            {
                DoInstall(true, false);
                return;
            }

            Application.Run(new SetupForm());
        }

        public static void DoInstall(bool createDesktopShortcut, bool launchAfter)
        {
            // Stop any running instance cleanly
            foreach (var p in Process.GetProcessesByName("ForceRgbStudio").Concat(Process.GetProcessesByName("GamePowerRgbStudio")))
            {
                try { p.Kill(); p.WaitForExit(1500); } catch { }
                finally { p.Dispose(); }
            }

            Directory.CreateDirectory(InstallDir);
            string targetExe = Path.Combine(InstallDir, ExeName);
            string uninstallerExe = Path.Combine(InstallDir, "ForceRgbStudio-Setup.exe");

            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ExeName))
            {
                if (stream == null) throw new Exception("Embedded application binary not found.");
                using (var fs = File.Create(targetExe))
                    stream.CopyTo(fs);
            }

            // Copy setup executable for Add/Remove Programs uninstall support
            try
            {
                string self = Application.ExecutablePath;
                if (!self.Equals(uninstallerExe, StringComparison.OrdinalIgnoreCase))
                    File.Copy(self, uninstallerExe, true);
            }
            catch { }

            // Create Start Menu shortcut
            string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
            Directory.CreateDirectory(startMenuDir);
            CreateShortcut(Path.Combine(startMenuDir, AppName + ".lnk"), targetExe, "Babel Software — Minimalist RGB Studio for Wireless & Wired Gamepads");

            // Create Desktop shortcut
            if (createDesktopShortcut)
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desktop, AppName + ".lnk"), targetExe, "Babel Software — Minimalist RGB Studio for Wireless & Wired Gamepads");
            }

            // Register in Windows Installed Apps (Add/Remove Programs)
            using (var key = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                if (key != null)
                {
                    key.SetValue("DisplayName", AppName);
                    key.SetValue("DisplayVersion", Version);
                    key.SetValue("Publisher", Publisher);
                    key.SetValue("InstallLocation", InstallDir);
                    key.SetValue("DisplayIcon", targetExe);
                    key.SetValue("UninstallString", "\"" + uninstallerExe + "\" --uninstall");
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    key.SetValue("EstimatedSize", 1400, RegistryValueKind.DWord);
                }
            }

            if (launchAfter)
            {
                Process.Start(new ProcessStartInfo { FileName = targetExe, UseShellExecute = true });
            }
        }

        private static void DoUninstall(bool silent)
        {
            if (!silent)
            {
                var r = MessageBox.Show("Uninstall " + AppName + "?", AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;
            }

            foreach (var p in Process.GetProcessesByName("ForceRgbStudio"))
            {
                try { p.Kill(); p.WaitForExit(1500); } catch { }
                finally { p.Dispose(); }
            }

            try
            {
                using (var run = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    if (run != null) run.DeleteValue("GamePowerRgbStudio", false);
            }
            catch { }

            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }
            try { File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk")); } catch { }
            try { Directory.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName), true); } catch { }
            try { File.Delete(Path.Combine(InstallDir, ExeName)); } catch { }

            if (!silent)
                MessageBox.Show(AppName + " has been uninstalled.", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void CreateShortcut(string lnkPath, string targetPath, string description)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic sc = shell.CreateShortcut(lnkPath);
                sc.TargetPath = targetPath;
                sc.WorkingDirectory = Path.GetDirectoryName(targetPath);
                sc.Description = description;
                sc.IconLocation = targetPath + ",0";
                sc.Save();
            }
            catch { }
        }

        class SetupForm : Form
        {
            private CheckBox _chkDesktop;
            private CheckBox _chkLaunch;
            private Label _lblStatus;
            private Button _btnInstall;

            public SetupForm()
            {
                Text = "Force RGB Studio — Setup";
                FormBorderStyle = FormBorderStyle.FixedSingle;
                MaximizeBox = false;
                Size = new Size(460, 290);
                StartPosition = FormStartPosition.CenterScreen;
                BackColor = Color.FromArgb(248, 247, 244);
                ForeColor = Color.FromArgb(20, 20, 19);
                Font = new Font("Segoe UI", 9.5f);

                var tag = new Label { Text = "BABEL SOFTWARE  ·  FORCE RGB STUDIO V1.1.1", Font = new Font("Consolas", 8f), ForeColor = Color.FromArgb(120, 118, 112), AutoSize = true, Location = new Point(26, 22) };
                var title = new Label { Text = "Install Force RGB Studio", Font = new Font("Segoe UI", 16f, FontStyle.Bold), ForeColor = Color.FromArgb(20, 20, 19), AutoSize = true, Location = new Point(24, 42) };
                var sub = new Label { Text = "Installs to: " + InstallDir, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(110, 108, 102), AutoSize = true, Location = new Point(26, 78) };

                _chkDesktop = new CheckBox { Text = "Create Desktop shortcut", Checked = true, AutoSize = true, Location = new Point(26, 114) };
                _chkLaunch = new CheckBox { Text = "Launch Force RGB Studio after install", Checked = true, AutoSize = true, Location = new Point(26, 142) };

                _lblStatus = new Label { Text = "By Mustafa Burak Özcan (RRechz)", Font = new Font("Segoe UI", 8.2f), ForeColor = Color.FromArgb(120, 118, 112), AutoSize = true, Location = new Point(26, 208) };

                _btnInstall = new Button
                {
                    Text = "Install  →",
                    Size = new Size(134, 36),
                    Location = new Point(292, 194),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(20, 20, 19),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                _btnInstall.FlatAppearance.BorderSize = 0;
                _btnInstall.Click += (s, e) =>
                {
                    try
                    {
                        _btnInstall.Enabled = false;
                        _lblStatus.Text = "Installing...";
                        Application.DoEvents();
                        DoInstall(_chkDesktop.Checked, _chkLaunch.Checked);
                        _lblStatus.Text = "Installation complete!";
                        Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Install failed: " + ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        _btnInstall.Enabled = true;
                    }
                };

                Controls.AddRange(new Control[] { tag, title, sub, _chkDesktop, _chkLaunch, _lblStatus, _btnInstall });
            }
        }
    }
}
