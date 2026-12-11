using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace GamePowerRgbStudio
{
    static class Program
    {
        private static Mutex _singleInstanceMutex;

        public static void ReleaseSingleInstanceMutex()
        {
            try
            {
                if (_singleInstanceMutex != null)
                {
                    _singleInstanceMutex.ReleaseMutex();
                    _singleInstanceMutex.Dispose();
                    _singleInstanceMutex = null;
                }
            }
            catch { }
        }

        [STAThread]
        static void Main(string[] args)
        {
            bool minimized = args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));
            if (minimized)
            {
                try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
            }

            var cfg = AppConfig.Load();
            L10n.SetLanguage(cfg.Language);

            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "GamePowerRgbStudio_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                if (!minimized)
                    MessageBox.Show(L10n.T("already_running"), "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(minimized));
            }
            finally
            {
                ReleaseSingleInstanceMutex();
            }
        }
    }
}
