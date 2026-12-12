using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GamePowerRgbStudio
{
    public class MainForm : Form
    {
        private readonly AppConfig _config;
        private readonly KeyLinkerBle _ble = new KeyLinkerBle();
        private readonly KeyLinkerBle _bleP2 = new KeyLinkerBle();
        private readonly OpenRgbBridge _openRgb = new OpenRgbBridge();
        private readonly AmbilightEngine _ambilight = new AmbilightEngine();
        private readonly SystemAudioMeter _audioMeter = new SystemAudioMeter();
        private readonly SystemLoadMonitor _cpuMonitor = new SystemLoadMonitor();
        private readonly SteamGsiServer _gsiServer = new SteamGsiServer();
        private readonly Random _rng = new Random();
        private readonly bool _startMinimized;

        // Default Light Palette
        private static readonly Color PaperBg = Color.FromArgb(248, 247, 244);
        private static readonly Color SidebarBg = Color.FromArgb(242, 241, 237);
        private static readonly Color CardBg = Color.White;
        private static readonly Color SubtleBg = Color.FromArgb(244, 243, 239);
        private static readonly Color Hairline = Color.FromArgb(230, 228, 223);
        private static readonly Color InkDark = Color.FromArgb(20, 20, 19);
        private static readonly Color InkBody = Color.FromArgb(46, 45, 42);
        private static readonly Color InkMuted = Color.FromArgb(120, 118, 112);

        // Theme & Layout
        private ThemePalette _theme;
        private Panel _sidebar;
        private Panel _hostPanel;
        private RoundedPanel _cardPreview;
        private PillButton[] _themeBtns;
        private PillButton[] _settingsThemeBtns;
        private ComboBox _cmbLanguage;
        private DateTime _lastDynamicThemeUpdate = DateTime.MinValue;

        // Sidebar & Views
        private SidebarButton[] _navButtons;
        private Panel[] _views;
        private Label _lblBleStatus;
        private Label _lblBattery;
        private Label _lblActiveProfile;
        private Label _lblUpdateBadge;
        private PillButton _btnReconnect;
        private PillButton _btnCheckUpd;
        private bool _sessionLocked = false;
        private bool _lowBatWarned = false;
        private bool _wasChargingBelowFull = false;
        private bool _fullBatNotified = false;
        private System.Windows.Forms.Timer _batteryTimer;

        // View 0: RGB Studio
        private GamepadPreviewControl _gamepadPreview;
        private ColorWheelControl _colorWheel;
        private TextBox _txtHex1, _txtHex2;
        private Panel _pnlSwatch1, _pnlSwatch2;
        private ComboBox _cmbMode;
        private ModernSlider _sldBright, _sldSpeed;
        private Label _lblBrightVal, _lblSpeedVal, _lblLiveTelemetry;
        private FlowLayoutPanel _flpQuickProfiles;

        // View 1: Game Profiles
        private CheckBox _chkAutoProfiles;
        private ListView _lvProfiles;
        private TextBox _txtProfName, _txtProfProc, _txtProfHex;
        private Panel _pnlProfColor;
        private ComboBox _cmbProfMode;
        private NumericUpDown _numProfBright;

        // View 2: Settings
        private ComboBox _cmbAmbiRegion;
        private ModernSlider _sldAmbiSmooth;
        private Label _lblAmbiSmooth;
        private CheckBox _chkHotkeys, _chkStartup, _chkMinTray, _chkOpenRgb, _chkNightMode, _chkBatRgb;
        private TextBox _txtMac;
        private ModernSlider _sldMotorL, _sldMotorR;
        private Label _lblMotorL, _lblMotorR, _lblFwInfo;
        private CheckBox _chkHapTrig, _chkHapGsi, _chkHapBass;
        private PillButton _btnCheckFw;

        // Smart Haptics Timer
        private System.Windows.Forms.Timer _hapticTimer;
        private bool _hapticTrigActive = false;
        private float _prevHapticPeak = 0f;
        private DateTime _lastBassHapticUtc = DateTime.MinValue;

        // Tray & Icon handle tracking (zero GDI leak)
        private NotifyIcon _tray;
        private IntPtr _currentIconHandle = IntPtr.Zero;
        private bool _realExit = false;

        // Live State
        private bool _updatingUi = false;
        private Color _primaryColor = Color.FromArgb(0, 180, 255);
        private Color _secondaryColor = Color.FromArgb(145, 70, 255);
        private string _currentMode = "Solid";
        private int _currentBrightness = 100;
        private int _quickProfileIdx = 0;
        private GameProfile _activeGameProfile = null;
        private string _preToggleMode = "Solid";

        // Timers & Concurrency
        private System.Windows.Forms.Timer _effectTimer;
        private System.Windows.Forms.Timer _gameTimer;
        private System.Windows.Forms.Timer _debounceTimer;
        private int _bleBusy = 0;
        private volatile bool _pendingApply = false;
        private double _effectPhase = 0;
        private float _prevAudioPeak = 0f;
        private Color _lastSentColor = Color.Empty;
        private int _lastSentBright = -1;

        private static readonly string[] AllModes = new[]
        {
            "Solid", "Breathing", "Rainbow", "DualPulse", "Fire", "Audio", "CpuLoad", "Ambilight", "TriggerReactive", "SteamGsi", "Off"
        };

        private static string[] GetModeDisplayNames()
        {
            return new[]
            {
                L10n.T("m_solid"), L10n.T("m_breath"), L10n.T("m_rainbow"),
                L10n.T("m_dual"), L10n.T("m_fire"), L10n.T("m_audio"),
                L10n.T("m_cpu"), L10n.T("m_ambi"), L10n.T("m_trigger"),
                L10n.T("m_gsi"), L10n.T("m_off")
            };
        }

        public MainForm(bool startMinimized)
        {
            FontKit.Init();
            _startMinimized = startMinimized;
            _config = AppConfig.Load();
            L10n.SetLanguage(_config.Language);

            _primaryColor = ColorUtils.ParseHex(_config.DefaultHexColor, Color.FromArgb(0, 180, 255));
            _secondaryColor = ColorUtils.ParseHex(_config.SecondaryHexColor, Color.FromArgb(145, 70, 255));
            _currentMode = _config.DefaultMode;
            _currentBrightness = _config.DefaultBrightness;

            InitializeForm();
            InitializeTray();
            InitializeTimers();
            SyncUiFromState();
            RefreshProfileList();
            RefreshQuickProfilesStrip();
            SwitchView(0);
            ApplyTheme(_primaryColor);
            SyncTimerLifecycle();
        }

        private void InitializeForm()
        {
            Text = "Force RGB Studio — Babel Software";
            // Fixed window size — no maximize, no resize!
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            Size = new Size(920, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = PaperBg;
            ForeColor = InkDark;
            Font = FontKit.Sans(9.2f);
            UpdateAppIcon(_primaryColor);

            // Left Sidebar
            _sidebar = new Panel { Dock = DockStyle.Left, Width = 210, BackColor = SidebarBg };
            _sidebar.Paint += (s, e) =>
            {
                Color hrCol = _theme != null ? _theme.Hairline : Hairline;
                using (var pen = new Pen(hrCol, 1f))
                    e.Graphics.DrawLine(pen, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
            };

            var lblMonoTop = new Label { Text = "BABEL SOFTWARE  ·  STUDIO", Font = FontKit.Mono(7.5f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 22), Tag = "muted" };
            var lblBrand = new Label { Text = "Force RGB.", Font = FontKit.SerifItalic(19f), ForeColor = InkDark, AutoSize = true, Location = new Point(15, 38), Tag = "primary" };
            var divTop = new Panel { Location = new Point(18, 78), Size = new Size(172, 1), BackColor = Hairline, Tag = "hairline" };

            var btnNav0 = new SidebarButton { Text = L10n.T("nav_studio"), IndexLabel = "01", Location = new Point(12, 94) };
            var btnNav1 = new SidebarButton { Text = L10n.T("nav_games"), IndexLabel = "02", Location = new Point(12, 136) };
            var btnNav2 = new SidebarButton { Text = L10n.T("nav_settings"), IndexLabel = "03", Location = new Point(12, 178) };

            _navButtons = new[] { btnNav0, btnNav1, btnNav2 };
            for (int i = 0; i < _navButtons.Length; i++)
            {
                int idx = i;
                _navButtons[i].Click += (s, e) => SwitchView(idx);
            }

            // Silent daily update notification badge (hidden unless a newer release exists)
            _lblUpdateBadge = new Label
            {
                Text = "",
                Visible = false,
                Cursor = Cursors.Hand,
                Font = FontKit.Mono(7.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 130, 75),
                Location = new Point(16, 366),
                Size = new Size(178, 20),
                Tag = "status"
            };
            _lblUpdateBadge.Click += async (s, e) => { if (_btnCheckUpd != null) await CheckAndApplyUpdateAsync(_btnCheckUpd); };

            // Sidebar Quick Theme Switcher
            var lblThemeTag = new Label { Text = L10n.T("lbl_theme"), Font = FontKit.Mono(7f), ForeColor = InkMuted, AutoSize = true, Location = new Point(16, 394), Tag = "muted" };
            var btnTLight = new PillButton { Text = L10n.T("theme_light"), Size = new Size(54, 26), Location = new Point(14, 412), Font = FontKit.Sans(7.6f, FontStyle.Bold) };
            var btnTDark = new PillButton { Text = L10n.T("theme_dark"), Size = new Size(54, 26), Location = new Point(72, 412), Font = FontKit.Sans(7.6f, FontStyle.Bold) };
            var btnTDyn = new PillButton { Text = L10n.T("theme_dyn"), Size = new Size(64, 26), Location = new Point(130, 412), Font = FontKit.Sans(7.6f, FontStyle.Bold) };
            _themeBtns = new[] { btnTLight, btnTDark, btnTDyn };
            btnTLight.Click += (s, e) => SetThemeMode("Light");
            btnTDark.Click += (s, e) => SetThemeMode("Dark");
            btnTDyn.Click += (s, e) => SetThemeMode("Dynamic");

            // Connection Card
            var connCard = new RoundedPanel { Location = new Point(14, 444), Size = new Size(180, 144), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 10 };
            var lblConnTag = new Label { Text = L10n.T("lbl_conn"), Font = FontKit.Mono(7f), ForeColor = InkMuted, AutoSize = true, Location = new Point(12, 10), Tag = "muted" };
            _lblBleStatus = new Label { Text = L10n.T("st_connecting"), Location = new Point(12, 26), Size = new Size(156, 30), ForeColor = InkBody, Font = FontKit.Sans(8f, FontStyle.Bold), Tag = "status" };
            _lblBattery = new Label { Text = "Pil: --", Location = new Point(12, 58), Size = new Size(156, 17), ForeColor = InkMuted, Font = FontKit.Mono(7.4f, FontStyle.Bold), Tag = "status" };
            _lblActiveProfile = new Label { Text = L10n.T("prof_desktop"), Location = new Point(12, 77), Size = new Size(156, 17), ForeColor = InkMuted, Font = FontKit.Mono(7.1f), Tag = "muted" };
            _btnReconnect = new PillButton { Text = L10n.T("btn_reconnect"), Location = new Point(12, 102), Size = new Size(156, 28), Filled = false, Font = FontKit.Sans(8.2f, FontStyle.Bold) };
            _btnReconnect.Click += async (s, e) => await ConnectControllerAsync(false);

            connCard.Controls.AddRange(new Control[] { lblConnTag, _lblBleStatus, _lblBattery, _lblActiveProfile, _btnReconnect });
            _sidebar.Controls.AddRange(new Control[] { lblMonoTop, lblBrand, divTop, btnNav0, btnNav1, btnNav2, _lblUpdateBadge, lblThemeTag, btnTLight, btnTDark, btnTDyn, connCard });

            // Main Content Area
            _hostPanel = new Panel { Dock = DockStyle.Fill, BackColor = PaperBg, Padding = new Padding(22, 16, 22, 16) };
            _views = new Panel[3];
            for (int i = 0; i < 3; i++)
            {
                _views[i] = new Panel { Dock = DockStyle.Fill, BackColor = PaperBg, Visible = false };
                _hostPanel.Controls.Add(_views[i]);
            }

            BuildStudioView(_views[0]);
            BuildGamesView(_views[1]);
            BuildSettingsView(_views[2]);

            Controls.Add(_hostPanel);
            Controls.Add(_sidebar);

            Load += async (s, e) =>
            {
                RegisterHotkeysIfEnabled();
                SystemEvents.SessionSwitch += OnSessionSwitch;
                SystemEvents.PowerModeChanged += OnPowerModeChanged;
                if (_startMinimized)
                {
                    BeginInvoke(new Action(() => Hide()));
                    // Zero boot-load: wait 6 seconds so Windows startup finishes cleanly before BLE connect
                    await Task.Delay(6000);
                }
                else
                {
                    var _ = RunSilentDailyUpdateCheckAsync();
                }
                await ConnectControllerAsync(false);
            };

            FormClosing += (s, e) =>
            {
                if (!_realExit && _config.MinimizeToTray)
                {
                    e.Cancel = true;
                    Hide();
                    try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
                    _tray.ShowBalloonTip(1200, "Force RGB Studio", L10n.T("tray_ball"), ToolTipIcon.Info);
                    return;
                }
                try { SystemEvents.SessionSwitch -= OnSessionSwitch; } catch { }
                try { SystemEvents.PowerModeChanged -= OnPowerModeChanged; } catch { }
                UnregisterHotkeys();
                _config.Save();
                _effectTimer.Stop();
                _gameTimer.Stop();
                _debounceTimer.Stop();
                if (_batteryTimer != null) _batteryTimer.Stop();
                if (_hapticTimer != null) _hapticTimer.Stop();
                XInputReader.StopVibration();
                _tray.Visible = false;
                _tray.Dispose();
                try { _ambilight.Dispose(); } catch { }
                try { _audioMeter.Dispose(); } catch { }
                try { _cpuMonitor.Dispose(); } catch { }
                try { _gsiServer.Dispose(); } catch { }
                try { _openRgb.Dispose(); } catch { }
                Task.Run(() => { try { _ble.Dispose(); } catch { } try { _bleP2.Dispose(); } catch { } }).Wait(350);
                Program.ReleaseSingleInstanceMutex();
                Environment.Exit(0);
            };
        }

        private void SwitchView(int idx)
        {
            for (int i = 0; i < _views.Length; i++)
            {
                _views[i].Visible = (i == idx);
                _navButtons[i].Active = (i == idx);
            }
        }

        private void AddEditorialHeader(Panel root, string monoTag, string sansHead, string serifAccent)
        {
            var tag = new Label { Text = monoTag, Font = FontKit.Mono(7.8f), ForeColor = InkMuted, AutoSize = true, Location = new Point(2, 0), Tag = "muted" };
            var hr = new Panel { Location = new Point(2, 20), Size = new Size(656, 1), BackColor = Hairline, Tag = "hairline" };
            var h1 = new Label { Text = sansHead, Font = FontKit.Sans(15.5f, FontStyle.Bold), ForeColor = InkDark, AutoSize = true, Location = new Point(0, 28), Tag = "primary" };
            var h2 = new Label { Text = serifAccent, Font = FontKit.SerifItalic(17.5f), ForeColor = InkDark, AutoSize = true, Location = new Point(h1.PreferredWidth + 4, 25), Tag = "primary" };
            root.Controls.AddRange(new Control[] { tag, hr, h1, h2 });
        }

        // ===================== THEME ENGINE =====================
        private void SetThemeMode(string mode)
        {
            _config.ThemeMode = mode;
            _config.Save();
            ApplyTheme(_primaryColor);
        }

        private void ApplyTheme(Color liveRgb)
        {
            var t = ThemePalette.Build(_config.ThemeMode ?? "Light", liveRgb);
            _theme = t;

            BackColor = t.CanvasBg;
            ForeColor = t.InkPrimary;
            if (_sidebar != null) { _sidebar.BackColor = t.SidebarBg; _sidebar.Invalidate(); }
            if (_hostPanel != null) _hostPanel.BackColor = t.CanvasBg;
            if (_views != null) foreach (var v in _views) v.BackColor = t.CanvasBg;

            string m = _config.ThemeMode ?? "Light";
            if (_themeBtns != null && _themeBtns.Length == 3)
            {
                _themeBtns[0].Filled = (m == "Light");
                _themeBtns[1].Filled = (m == "Dark");
                _themeBtns[2].Filled = (m == "Dynamic");
            }
            if (_settingsThemeBtns != null && _settingsThemeBtns.Length == 3)
            {
                _settingsThemeBtns[0].Filled = (m == "Light");
                _settingsThemeBtns[1].Filled = (m == "Dark");
                _settingsThemeBtns[2].Filled = (m == "Dynamic");
            }

            ApplyThemeRecursive(this, t);

            if (_cardPreview != null)
            {
                _cardPreview.FillColor = t.PreviewCardBg;
                _cardPreview.BorderColor = t.PreviewCardBorder;
                _cardPreview.Invalidate();
            }
            if (_gamepadPreview != null)
            {
                _gamepadPreview.BackColor = t.PreviewCardBg;
                _gamepadPreview.Invalidate();
            }
            if (_flpQuickProfiles != null)
                foreach (Control c in _flpQuickProfiles.Controls) c.Invalidate();
        }

        private void ApplyThemeRecursive(Control parent, ThemePalette t)
        {
            foreach (Control c in parent.Controls)
            {
                string tag = c.Tag as string;
                if (tag == "preview" || tag == "fixed-light")
                {
                    if (c.HasChildren) ApplyThemeRecursive(c, t);
                    continue;
                }

                if (c is RoundedPanel)
                {
                    var rp = (RoundedPanel)c;
                    rp.FillColor = t.CardBg;
                    rp.BorderColor = t.Hairline;
                    rp.Invalidate();
                }
                else if (c is PillButton) ((PillButton)c).ApplyTheme(t);
                else if (c is SidebarButton) ((SidebarButton)c).ApplyTheme(t);
                else if (c is ModernSlider) ((ModernSlider)c).ApplyTheme(t);
                else if (c is TextBox || c is ComboBox || c is NumericUpDown)
                {
                    c.BackColor = t.SubtleBg;
                    c.ForeColor = t.InkPrimary;
                }
                else if (c is ListView)
                {
                    c.BackColor = t.CardBg;
                    c.ForeColor = t.InkBody;
                }
                else if (c is CheckBox) c.ForeColor = t.InkBody;
                else if (c is Label)
                {
                    if (tag == "status") { }
                    else if (tag == "muted" || c.Font.FontFamily.Name.IndexOf("Mono", StringComparison.OrdinalIgnoreCase) >= 0 || c.Font.FontFamily.Name.Equals("Consolas", StringComparison.OrdinalIgnoreCase))
                        c.ForeColor = t.InkMuted;
                    else if (tag == "primary") c.ForeColor = t.InkPrimary;
                    else c.ForeColor = t.InkBody;
                }
                else if (c is Panel && tag == "hairline") c.BackColor = t.Hairline;

                if (c.HasChildren) ApplyThemeRecursive(c, t);
            }
        }

        // ===================== VIEW 0: RGB STUDIO =====================
        private void BuildStudioView(Panel root)
        {
            AddEditorialHeader(root, L10n.T("h0_tag"), L10n.T("h0_sans"), L10n.T("h0_serif"));

            _cardPreview = new RoundedPanel { Location = new Point(2, 66), Size = new Size(348, 228), FillColor = InkDark, BorderColor = InkDark, CornerRadius = 12, Tag = "preview" };
            var lblPrevTag = new Label { Text = L10n.T("live_preview"), Font = FontKit.Mono(7.2f), ForeColor = Color.FromArgb(148, 146, 140), AutoSize = true, Location = new Point(16, 13), Tag = "fixed-light" };
            _lblLiveTelemetry = new Label { Text = "", Font = FontKit.Mono(7.2f), ForeColor = Color.FromArgb(200, 198, 192), Location = new Point(195, 13), Size = new Size(138, 16), TextAlign = ContentAlignment.TopRight, Tag = "fixed-light" };
            _gamepadPreview = new GamepadPreviewControl { Location = new Point(4, 34), Size = new Size(340, 186) };
            _cardPreview.Controls.AddRange(new Control[] { lblPrevTag, _lblLiveTelemetry, _gamepadPreview });

            var cardWheel = new RoundedPanel { Location = new Point(364, 66), Size = new Size(294, 228), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };
            var lblWheelTag = new Label { Text = L10n.T("color_picker"), Font = FontKit.Mono(7.2f), ForeColor = InkMuted, AutoSize = true, Location = new Point(16, 13), Tag = "muted" };

            _colorWheel = new ColorWheelControl { Location = new Point(12, 34), Size = new Size(146, 146) };
            _colorWheel.ColorChanged += (s, e) =>
            {
                if (_updatingUi) return;
                _primaryColor = _colorWheel.SelectedColor;
                _config.DefaultHexColor = ColorUtils.ToHex(_primaryColor);
                if (_currentMode == "Off") { _currentMode = "Solid"; _config.DefaultMode = "Solid"; SyncTimerLifecycle(); }
                SyncColorReadouts();
                ScheduleDebouncedApply();
            };

            var lblC1 = new Label { Text = L10n.T("primary_color"), Font = FontKit.Mono(7f), ForeColor = InkMuted, AutoSize = true, Location = new Point(170, 36), Tag = "muted" };
            _pnlSwatch1 = new Panel { Location = new Point(170, 52), Size = new Size(108, 22), BackColor = _primaryColor, Cursor = Cursors.Hand };
            _pnlSwatch1.Click += (s, e) => PickColorDialog(true);
            _txtHex1 = new TextBox { Location = new Point(170, 78), Size = new Size(108, 22), BackColor = SubtleBg, ForeColor = InkDark, BorderStyle = BorderStyle.FixedSingle, Font = FontKit.Mono(8.5f) };
            _txtHex1.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { ApplyPrimaryColor(ColorUtils.ParseHex(_txtHex1.Text, _primaryColor)); e.SuppressKeyPress = true; } };

            var lblC2 = new Label { Text = L10n.T("secondary_color"), Font = FontKit.Mono(7f), ForeColor = InkMuted, AutoSize = true, Location = new Point(170, 110), Tag = "muted" };
            _pnlSwatch2 = new Panel { Location = new Point(170, 126), Size = new Size(108, 22), BackColor = _secondaryColor, Cursor = Cursors.Hand };
            _pnlSwatch2.Click += (s, e) => PickColorDialog(false);
            _txtHex2 = new TextBox { Location = new Point(170, 152), Size = new Size(108, 22), BackColor = SubtleBg, ForeColor = InkDark, BorderStyle = BorderStyle.FixedSingle, Font = FontKit.Mono(8.5f) };
            _txtHex2.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    _secondaryColor = ColorUtils.ParseHex(_txtHex2.Text, _secondaryColor);
                    _config.SecondaryHexColor = ColorUtils.ToHex(_secondaryColor);
                    _config.Save();
                    SyncColorReadouts();
                    e.SuppressKeyPress = true;
                }
            };

            var btnApply = new PillButton { Text = L10n.T("btn_apply"), Location = new Point(14, 186), Size = new Size(148, 30), Filled = true, Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            btnApply.Click += (s, e) => { _config.Save(); _lastSentColor = Color.Empty; TriggerImmediateApply(); };

            var btnSaveQuick = new PillButton { Text = L10n.T("btn_add_prof"), Location = new Point(170, 186), Size = new Size(108, 30), Filled = false, Font = FontKit.Sans(8.3f, FontStyle.Bold) };
            btnSaveQuick.Click += (s, e) => SaveCurrentAsQuickProfile();

            cardWheel.Controls.AddRange(new Control[] { lblWheelTag, _colorWheel, lblC1, _pnlSwatch1, _txtHex1, lblC2, _pnlSwatch2, _txtHex2, btnApply, btnSaveQuick });

            var cardCtrl = new RoundedPanel { Location = new Point(2, 308), Size = new Size(656, 138), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };

            var lblMode = new Label { Text = L10n.T("lbl_mode"), Font = FontKit.Mono(7.2f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 15), Tag = "muted" };
            _cmbMode = new ComboBox { Location = new Point(18, 35), Size = new Size(224, 28), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = SubtleBg, ForeColor = InkDark, FlatStyle = FlatStyle.Flat, Font = FontKit.Sans(9f) };
            _cmbMode.Items.AddRange(GetModeDisplayNames());
            _cmbMode.SelectedIndexChanged += (s, e) =>
            {
                if (_updatingUi) return;
                _currentMode = AllModes[Math.Max(0, _cmbMode.SelectedIndex)];
                _config.DefaultMode = _currentMode;
                _config.Save();
                SyncTimerLifecycle();
                _lastSentColor = Color.Empty;
                TriggerImmediateApply();
            };

            var lblBr = new Label { Text = L10n.T("lbl_bright"), Font = FontKit.Mono(7.2f), ForeColor = InkMuted, AutoSize = true, Location = new Point(264, 15), Tag = "muted" };
            _lblBrightVal = new Label { Text = "100%", Font = FontKit.Mono(7.5f, FontStyle.Bold), ForeColor = InkDark, Location = new Point(406, 15), Size = new Size(44, 16), TextAlign = ContentAlignment.TopRight, Tag = "primary" };
            _sldBright = new ModernSlider { Location = new Point(258, 36), Size = new Size(194, 24), Minimum = 0, Maximum = 100, Value = _currentBrightness };
            _sldBright.ValueChanged += (s, e) =>
            {
                if (_updatingUi) return;
                _currentBrightness = _sldBright.Value;
                _lblBrightVal.Text = _currentBrightness + "%";
                _config.DefaultBrightness = _currentBrightness;
                ScheduleDebouncedApply();
            };

            var lblSp = new Label { Text = L10n.T("lbl_speed"), Font = FontKit.Mono(7.2f), ForeColor = InkMuted, AutoSize = true, Location = new Point(474, 15), Tag = "muted" };
            _lblSpeedVal = new Label { Text = "5", Font = FontKit.Mono(7.5f, FontStyle.Bold), ForeColor = InkDark, Location = new Point(604, 15), Size = new Size(34, 16), TextAlign = ContentAlignment.TopRight, Tag = "primary" };
            _sldSpeed = new ModernSlider { Location = new Point(468, 36), Size = new Size(172, 24), Minimum = 1, Maximum = 10, Value = _config.EffectSpeed };
            _sldSpeed.ValueChanged += (s, e) =>
            {
                if (_updatingUi) return;
                _lblSpeedVal.Text = _sldSpeed.Value.ToString();
                _config.EffectSpeed = _sldSpeed.Value;
                _config.Save();
            };

            var hrMid = new Panel { Location = new Point(18, 76), Size = new Size(620, 1), BackColor = Hairline, Tag = "hairline" };
            var lblDots = new Label { Text = L10n.T("lbl_palette"), Font = FontKit.Mono(7.2f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 96), Tag = "muted" };

            string[] quickHexes = { "#00439C", "#00D4FF", "#7B2CBF", "#E63946", "#FF6B00", "#FFD60A", "#2EC4B6", "#06D6A0", "#FF4D8D", "#FFFFFF", "#000000" };
            for (int i = 0; i < quickHexes.Length; i++)
            {
                string hx = quickHexes[i];
                Color col = ColorUtils.ParseHex(hx, Color.Black);
                var dot = new Panel { Size = new Size(26, 26), Location = new Point(116 + i * 34, 92), Cursor = Cursors.Hand, BackColor = Color.Transparent };
                dot.Paint += (s, pe) =>
                {
                    pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var br = new SolidBrush(col)) pe.Graphics.FillEllipse(br, 2, 2, 21, 21);
                    using (var pen = new Pen(Color.FromArgb(190, 188, 182), 1.2f)) pe.Graphics.DrawEllipse(pen, 2, 2, 21, 21);
                    if (hx == "#000000")
                    {
                        using (var xpen = new Pen(Color.White, 1.5f))
                        {
                            pe.Graphics.DrawLine(xpen, 9, 9, 16, 16);
                            pe.Graphics.DrawLine(xpen, 16, 9, 9, 16);
                        }
                    }
                };
                dot.Click += (s, e) =>
                {
                    if (hx == "#000000") { _currentMode = "Off"; _config.DefaultMode = "Off"; }
                    else
                    {
                        if (_currentMode == "Off") { _currentMode = "Solid"; _config.DefaultMode = "Solid"; }
                        _primaryColor = col; _config.DefaultHexColor = hx;
                    }
                    _config.Save();
                    SyncUiFromState();
                    SyncTimerLifecycle();
                    _lastSentColor = Color.Empty;
                    TriggerImmediateApply();
                };
                cardCtrl.Controls.Add(dot);
            }

            var btnFactory = new PillButton { Text = L10n.T("btn_factory"), Location = new Point(520, 91), Size = new Size(118, 28), Filled = false, Font = FontKit.Sans(8f, FontStyle.Bold) };
            btnFactory.Click += async (s, e) =>
            {
                bool ok = await _ble.RestoreFactoryLightingAsync();
                UpdateBleLabel(ok ? L10n.T("st_sent") : L10n.T("st_disconnected"), ok ? Color.FromArgb(22, 130, 75) : Color.Firebrick);
            };

            cardCtrl.Controls.AddRange(new Control[] { lblMode, _cmbMode, lblBr, _lblBrightVal, _sldBright, lblSp, _lblSpeedVal, _sldSpeed, hrMid, lblDots, btnFactory });

            var cardQuick = new RoundedPanel { Location = new Point(2, 460), Size = new Size(656, 108), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };
            var lblQuickTag = new Label { Text = L10n.T("lbl_quick"), Font = FontKit.Mono(7.2f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 14), Tag = "muted" };
            _flpQuickProfiles = new FlowLayoutPanel { Location = new Point(14, 38), Size = new Size(628, 58), AutoScroll = true, BackColor = Color.Transparent };
            cardQuick.Controls.AddRange(new Control[] { lblQuickTag, _flpQuickProfiles });

            root.Controls.AddRange(new Control[] { _cardPreview, cardWheel, cardCtrl, cardQuick });
        }

        // ===================== VIEW 1: GAME PROFILES =====================
        private void BuildGamesView(Panel root)
        {
            AddEditorialHeader(root, L10n.T("h1_tag"), L10n.T("h1_sans"), L10n.T("h1_serif"));

            _chkAutoProfiles = new CheckBox { Text = L10n.T("chk_auto_game"), Location = new Point(4, 68), AutoSize = true, Checked = _config.AutoGameProfiles, ForeColor = InkBody, Font = FontKit.Sans(9.2f, FontStyle.Bold) };
            _chkAutoProfiles.CheckedChanged += (s, e) =>
            {
                _config.AutoGameProfiles = _chkAutoProfiles.Checked;
                _config.Save();
                SyncTimerLifecycle();
                if (!_chkAutoProfiles.Checked)
                {
                    _activeGameProfile = null;
                    _lblActiveProfile.Text = L10n.T("prof_desktop");
                    _lastSentColor = Color.Empty;
                    TriggerImmediateApply();
                }
            };

            var btnExport = new PillButton { Text = L10n.T("btn_export_prof"), Location = new Point(492, 64), Size = new Size(80, 26), Filled = false, Font = FontKit.Sans(7.8f, FontStyle.Bold) };
            btnExport.Click += (s, e) => ExportProfilesJson();
            var btnImport = new PillButton { Text = L10n.T("btn_import_prof"), Location = new Point(578, 64), Size = new Size(80, 26), Filled = false, Font = FontKit.Sans(7.8f, FontStyle.Bold) };
            btnImport.Click += (s, e) => ImportProfilesJson();

            var listCard = new RoundedPanel { Location = new Point(2, 98), Size = new Size(656, 256), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };
            _lvProfiles = new ListView { Location = new Point(10, 10), Size = new Size(636, 236), View = View.Details, FullRowSelect = true, BackColor = CardBg, ForeColor = InkBody, BorderStyle = BorderStyle.None, Font = FontKit.Sans(9f) };
            _lvProfiles.Columns.Add(L10n.T("col_game"), 185);
            _lvProfiles.Columns.Add(L10n.T("col_proc"), 135);
            _lvProfiles.Columns.Add(L10n.T("col_color"), 85);
            _lvProfiles.Columns.Add(L10n.T("col_mode"), 145);
            _lvProfiles.Columns.Add(L10n.T("col_bright"), 70);
            _lvProfiles.SelectedIndexChanged += (s, e) =>
            {
                if (_lvProfiles.SelectedItems.Count == 0) return;
                var p = _lvProfiles.SelectedItems[0].Tag as GameProfile;
                if (p == null) return;
                _txtProfName.Text = p.GameName;
                _txtProfProc.Text = p.ProcessName;
                _txtProfHex.Text = p.HexColor;
                _pnlProfColor.BackColor = ColorUtils.ParseHex(p.HexColor, InkDark);
                _cmbProfMode.SelectedIndex = Math.Max(0, Array.IndexOf(AllModes, p.Mode));
                _numProfBright.Value = Math.Max(0, Math.Min(100, p.Brightness));
            };
            listCard.Controls.Add(_lvProfiles);

            var editCard = new RoundedPanel { Location = new Point(2, 368), Size = new Size(656, 200), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };

            var l1 = new Label { Text = L10n.T("lbl_gname"), Font = FontKit.Mono(7f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 16), Tag = "muted" };
            _txtProfName = new TextBox { Location = new Point(18, 34), Size = new Size(185, 25), BackColor = SubtleBg, ForeColor = InkDark, BorderStyle = BorderStyle.FixedSingle };

            var l2 = new Label { Text = L10n.T("lbl_gproc"), Font = FontKit.Mono(7f), ForeColor = InkMuted, AutoSize = true, Location = new Point(216, 16), Tag = "muted" };
            _txtProfProc = new TextBox { Location = new Point(216, 34), Size = new Size(165, 25), BackColor = SubtleBg, ForeColor = InkDark, BorderStyle = BorderStyle.FixedSingle };

            var btnPickProc = new PillButton { Text = L10n.T("btn_pick_proc"), Location = new Point(394, 32), Size = new Size(168, 28), Filled = false, Font = FontKit.Sans(8.2f, FontStyle.Bold) };
            btnPickProc.Click += (s, e) => PickRunningProcess();

            var l3 = new Label { Text = L10n.T("col_color").ToUpperInvariant(), Font = FontKit.Mono(7f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 76), Tag = "muted" };
            _txtProfHex = new TextBox { Location = new Point(18, 94), Size = new Size(88, 25), Text = "#00D4FF", BackColor = SubtleBg, ForeColor = InkDark, BorderStyle = BorderStyle.FixedSingle, Font = FontKit.Mono(8.5f) };
            _pnlProfColor = new Panel { Location = new Point(112, 94), Size = new Size(28, 24), BackColor = Color.FromArgb(0, 212, 255), Cursor = Cursors.Hand };
            _pnlProfColor.Click += (s, e) =>
            {
                using (var dlg = new ColorDialog { Color = _pnlProfColor.BackColor, FullOpen = true })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        _pnlProfColor.BackColor = dlg.Color;
                        _txtProfHex.Text = ColorUtils.ToHex(dlg.Color);
                    }
                }
            };

            var l4 = new Label { Text = L10n.T("col_mode").ToUpperInvariant(), Font = FontKit.Mono(7f), ForeColor = InkMuted, AutoSize = true, Location = new Point(156, 76), Tag = "muted" };
            _cmbProfMode = new ComboBox { Location = new Point(156, 94), Size = new Size(210, 25), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = SubtleBg, ForeColor = InkDark };
            _cmbProfMode.Items.AddRange(GetModeDisplayNames());
            _cmbProfMode.SelectedIndex = 0;

            var l5 = new Label { Text = L10n.T("lbl_bright") + " %", Font = FontKit.Mono(7f), ForeColor = InkMuted, AutoSize = true, Location = new Point(380, 76), Tag = "muted" };
            _numProfBright = new NumericUpDown { Location = new Point(380, 94), Size = new Size(68, 25), Minimum = 0, Maximum = 100, Value = 100, BackColor = SubtleBg, ForeColor = InkDark };

            var btnSave = new PillButton { Text = L10n.T("btn_save_prof"), Location = new Point(18, 144), Size = new Size(150, 32), Filled = true, Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            btnSave.Click += (s, e) =>
            {
                string proc = _txtProfProc.Text.Trim().Replace(".exe", "").Replace(".EXE", "");
                if (string.IsNullOrEmpty(proc)) return;
                string name = string.IsNullOrWhiteSpace(_txtProfName.Text) ? proc : _txtProfName.Text.Trim();
                var existing = _config.Profiles.FirstOrDefault(p => p.ProcessName.Equals(proc, StringComparison.OrdinalIgnoreCase));
                if (existing == null) { existing = new GameProfile(); _config.Profiles.Add(existing); }
                existing.GameName = name;
                existing.ProcessName = proc;
                existing.HexColor = ColorUtils.ToHex(ColorUtils.ParseHex(_txtProfHex.Text, InkDark));
                existing.Mode = AllModes[Math.Max(0, _cmbProfMode.SelectedIndex)];
                existing.Brightness = (int)_numProfBright.Value;
                existing.Enabled = true;
                _config.Save();
                RefreshProfileList();
                SyncTimerLifecycle();
            };

            var btnDel = new PillButton { Text = L10n.T("btn_del_prof"), Location = new Point(178, 144), Size = new Size(124, 32), Filled = false, TextColor = Color.Firebrick, Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            btnDel.Click += (s, e) =>
            {
                if (_lvProfiles.SelectedItems.Count == 0) return;
                var p = _lvProfiles.SelectedItems[0].Tag as GameProfile;
                if (p != null) { _config.Profiles.Remove(p); _config.Save(); RefreshProfileList(); SyncTimerLifecycle(); }
            };

            var btnScanSteam = new PillButton { Text = L10n.T("btn_scan_steam"), Location = new Point(314, 144), Size = new Size(164, 32), Filled = false, Font = FontKit.Sans(8.2f, FontStyle.Bold) };
            btnScanSteam.Click += (s, e) => PickFromSteamLibrary();

            var btnInstallGsi = new PillButton { Text = L10n.T("btn_install_gsi"), Location = new Point(486, 144), Size = new Size(152, 32), Filled = false, Font = FontKit.Sans(8.2f, FontStyle.Bold) };
            btnInstallGsi.Click += (s, e) =>
            {
                string msg = SteamLibraryScanner.InstallGsiConfigs();
                MessageBox.Show(msg, "Force RGB Studio — Steam GSI", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            editCard.Controls.AddRange(new Control[]
            {
                l1, _txtProfName, l2, _txtProfProc, btnPickProc,
                l3, _txtProfHex, _pnlProfColor, l4, _cmbProfMode, l5, _numProfBright, btnSave, btnDel, btnScanSteam, btnInstallGsi
            });

            root.Controls.AddRange(new Control[] { _chkAutoProfiles, btnExport, btnImport, listCard, editCard });
        }

            // ===================== VIEW 2: SETTINGS & KEYS =====================
        private void BuildSettingsView(Panel root)
        {
            root.AutoScroll = true;
            root.AutoScrollMargin = new Size(0, 18);
            AddEditorialHeader(root, L10n.T("h2_tag"), L10n.T("h2_sans"), L10n.T("h2_serif"));

            int cw = 636;
            var cardTheme = new RoundedPanel { Location = new Point(2, 66), Size = new Size(cw, 80), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };
            var lblTh = new Label { Text = L10n.T("card_theme"), Font = FontKit.Mono(7.5f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 12), Tag = "muted" };
            var stLight = new PillButton { Text = L10n.T("theme_light"), Location = new Point(18, 36), Size = new Size(102, 30), Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            var stDark = new PillButton { Text = L10n.T("theme_dark"), Location = new Point(128, 36), Size = new Size(102, 30), Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            var stDyn = new PillButton { Text = L10n.T("theme_dyn"), Location = new Point(238, 36), Size = new Size(112, 30), Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            _settingsThemeBtns = new[] { stLight, stDark, stDyn };
            stLight.Click += (s, e) => SetThemeMode("Light");
            stDark.Click += (s, e) => SetThemeMode("Dark");
            stDyn.Click += (s, e) => SetThemeMode("Dynamic");

            var lblLang = new Label { Text = L10n.T("lbl_lang"), Font = FontKit.Mono(7.2f), ForeColor = InkMuted, AutoSize = true, Location = new Point(386, 12), Tag = "muted" };
            _cmbLanguage = new ComboBox { Location = new Point(386, 38), Size = new Size(230, 26), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = SubtleBg, ForeColor = InkDark, Font = FontKit.Sans(9f) };
            int selLangIdx = 0;
            for (int i = 0; i < L10n.SupportedLanguages.Length; i++)
            {
                _cmbLanguage.Items.Add(L10n.SupportedLanguages[i].Item2);
                if (L10n.SupportedLanguages[i].Item1.Equals(_config.Language ?? "auto", StringComparison.OrdinalIgnoreCase))
                    selLangIdx = i;
            }
            _cmbLanguage.SelectedIndex = selLangIdx;
            _cmbLanguage.SelectedIndexChanged += (s, e) =>
            {
                if (_updatingUi) return;
                string newCode = L10n.SupportedLanguages[Math.Max(0, _cmbLanguage.SelectedIndex)].Item1;
                if (newCode.Equals(_config.Language, StringComparison.OrdinalIgnoreCase)) return;
                _config.Language = newCode;
                _config.Save();
                _realExit = true;
                Program.ReleaseSingleInstanceMutex();
                Process.Start(Application.ExecutablePath);
                Close();
            };
            cardTheme.Controls.AddRange(new Control[] { lblTh, stLight, stDark, stDyn, lblLang, _cmbLanguage });

            var cardAmbi = new RoundedPanel { Location = new Point(2, 158), Size = new Size(cw, 106), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };
            var lblA = new Label { Text = L10n.T("card_ambi"), Font = FontKit.Mono(7.5f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 12), Tag = "muted" };

            var lReg = new Label { Text = L10n.T("lbl_region"), Font = FontKit.Sans(8.5f, FontStyle.Bold), ForeColor = InkBody, AutoSize = true, Location = new Point(18, 36) };
            _cmbAmbiRegion = new ComboBox { Location = new Point(18, 58), Size = new Size(220, 26), DropDownStyle = ComboBoxStyle.DropDownList, BackColor = SubtleBg, ForeColor = InkDark };
            _cmbAmbiRegion.Items.AddRange(new object[] { L10n.T("r_full"), L10n.T("r_center"), L10n.T("r_top"), L10n.T("r_bottom") });
            _cmbAmbiRegion.SelectedIndex = _config.AmbilightRegion == "Center" ? 1 : (_config.AmbilightRegion == "Top" ? 2 : (_config.AmbilightRegion == "Bottom" ? 3 : 0));
            _cmbAmbiRegion.SelectedIndexChanged += (s, e) =>
            {
                string[] map = { "Full", "Center", "Top", "Bottom" };
                _config.AmbilightRegion = map[Math.Max(0, _cmbAmbiRegion.SelectedIndex)];
                _config.Save();
            };

            var lSm = new Label { Text = L10n.T("lbl_smooth"), Font = FontKit.Sans(8.5f, FontStyle.Bold), ForeColor = InkBody, AutoSize = true, Location = new Point(264, 36) };
            _lblAmbiSmooth = new Label { Text = _config.AmbilightSmoothing + "%", Font = FontKit.Mono(8f, FontStyle.Bold), ForeColor = InkDark, Location = new Point(568, 36), Size = new Size(46, 16), TextAlign = ContentAlignment.TopRight, Tag = "primary" };
            _sldAmbiSmooth = new ModernSlider { Location = new Point(258, 58), Size = new Size(358, 24), Minimum = 0, Maximum = 90, Value = _config.AmbilightSmoothing };
            _sldAmbiSmooth.ValueChanged += (s, e) =>
            {
                _lblAmbiSmooth.Text = _sldAmbiSmooth.Value + "%";
                _config.AmbilightSmoothing = _sldAmbiSmooth.Value;
                _config.Save();
            };
            cardAmbi.Controls.AddRange(new Control[] { lblA, lReg, _cmbAmbiRegion, lSm, _lblAmbiSmooth, _sldAmbiSmooth });

            var cardHk = new RoundedPanel { Location = new Point(2, 276), Size = new Size(cw, 134), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };
            var lblH = new Label { Text = L10n.T("card_hk"), Font = FontKit.Mono(7.5f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 12), Tag = "muted" };
            _chkHotkeys = new CheckBox { Text = L10n.T("chk_hk"), Location = new Point(18, 34), AutoSize = true, Checked = _config.GlobalHotkeysEnabled, ForeColor = InkDark, Font = FontKit.Sans(9f, FontStyle.Bold) };
            _chkHotkeys.CheckedChanged += (s, e) =>
            {
                _config.GlobalHotkeysEnabled = _chkHotkeys.Checked;
                _config.Save();
                UnregisterHotkeys();
                RegisterHotkeysIfEnabled();
            };
            AddKeyValueRow(cardHk, 64, L10n.T("hk_prof"), "Ctrl + Alt + F1");
            AddKeyValueRow(cardHk, 86, L10n.T("hk_mode"), "Ctrl + Alt + F2");
            AddKeyValueRow(cardHk, 108, L10n.T("hk_off"), "Ctrl + Alt + F3");
            cardHk.Controls.AddRange(new Control[] { lblH, _chkHotkeys });

            // Spacious, breathing SYSTEM card (zero overlap, 2 clean button rows!)
            var cardSys = new RoundedPanel { Location = new Point(2, 422), Size = new Size(cw, 294), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };
            var lblSy = new Label { Text = L10n.T("card_sys"), Font = FontKit.Mono(7.5f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 14), Tag = "muted" };

            string buildTag = "v" + AppUpdater.CurrentVersion + " · " + (AppUpdater.IsInstalledBuild() ? "Setup" : "Portable");
            var lblVer = new Label { Text = buildTag, Font = FontKit.Mono(7.5f), ForeColor = InkMuted, Location = new Point(438, 14), Size = new Size(180, 16), TextAlign = ContentAlignment.TopRight, Tag = "muted" };

            _chkStartup = new CheckBox { Text = L10n.T("chk_startup"), Location = new Point(18, 42), AutoSize = true, Checked = StartupHelper.IsEnabled(), ForeColor = InkBody };
            _chkStartup.CheckedChanged += (s, e) => StartupHelper.SetEnabled(_chkStartup.Checked);

            _chkMinTray = new CheckBox { Text = L10n.T("chk_tray"), Location = new Point(18, 68), AutoSize = true, Checked = _config.MinimizeToTray, ForeColor = InkBody };
            _chkMinTray.CheckedChanged += (s, e) => { _config.MinimizeToTray = _chkMinTray.Checked; _config.Save(); };

            _chkOpenRgb = new CheckBox { Text = L10n.T("chk_openrgb"), Location = new Point(18, 94), AutoSize = true, Checked = _config.OpenRgbSyncEnabled, ForeColor = InkBody };
            _chkOpenRgb.CheckedChanged += (s, e) =>
            {
                _config.OpenRgbSyncEnabled = _chkOpenRgb.Checked;
                _config.Save();
                if (!_chkOpenRgb.Checked) _openRgb.Dispose();
                else TriggerImmediateApply();
            };

            _chkNightMode = new CheckBox { Text = L10n.T("chk_night"), Location = new Point(18, 120), AutoSize = true, Checked = _config.NightModeEnabled, ForeColor = InkBody };
            _chkNightMode.CheckedChanged += (s, e) =>
            {
                _config.NightModeEnabled = _chkNightMode.Checked;
                _config.Save();
                _lastSentColor = Color.Empty;
                TriggerImmediateApply();
            };

            _chkBatRgb = new CheckBox { Text = L10n.T("chk_bat_rgb"), Location = new Point(18, 146), AutoSize = true, Checked = _config.BatteryRgbAlerts, ForeColor = InkBody };
            _chkBatRgb.CheckedChanged += (s, e) => { _config.BatteryRgbAlerts = _chkBatRgb.Checked; _config.Save(); };

            var hrSys = new Panel { Location = new Point(18, 178), Size = new Size(600, 1), BackColor = Hairline, Tag = "hairline" };

            var lMac = new Label { Text = L10n.T("lbl_mac"), Font = FontKit.Mono(7f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 190), Tag = "muted" };
            _txtMac = new TextBox { Location = new Point(18, 208), Size = new Size(196, 28), Text = _config.ControllerMac, BackColor = SubtleBg, ForeColor = InkDark, BorderStyle = BorderStyle.FixedSingle, Font = FontKit.Mono(9f) };

            var btnScan = new PillButton { Text = L10n.T("btn_scan"), Location = new Point(226, 205), Size = new Size(188, 32), Filled = true, Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            btnScan.Click += async (s, e) => await ConnectControllerAsync(true);

            var btnP2 = new PillButton { Text = L10n.T("btn_p2_scan"), Location = new Point(426, 205), Size = new Size(192, 32), Filled = false, Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            btnP2.Click += async (s, e) => await ConnectPlayer2Async(btnP2);

            var btnOpenCfg = new PillButton { Text = L10n.T("btn_cfg_dir"), Location = new Point(18, 248), Size = new Size(190, 32), Filled = false, Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            btnOpenCfg.Click += (s, e) => { DeviceCatalog.Load(); try { Process.Start("explorer.exe", Path.GetDirectoryName(AppConfig.ConfigPath)); } catch { } };

            var btnDiag = new PillButton { Text = L10n.T("btn_diag"), Location = new Point(220, 248), Size = new Size(194, 32), Filled = false, Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            btnDiag.Click += (s, e) => CopyDiagnosticsToClipboard();

            _btnCheckUpd = new PillButton { Text = L10n.T("btn_check_upd"), Location = new Point(426, 248), Size = new Size(192, 32), Filled = false, Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            _btnCheckUpd.Click += async (s, e) => await CheckAndApplyUpdateAsync(_btnCheckUpd);

            cardSys.Controls.AddRange(new Control[] { lblSy, lblVer, _chkStartup, _chkMinTray, _chkOpenRgb, _chkNightMode, _chkBatRgb, hrSys, lMac, _txtMac, btnScan, btnP2, btnOpenCfg, btnDiag, _btnCheckUpd });

            // VIBRATION, PLAYSTYLE PRESETS & SMART HAPTICS CARD
            var cardVib = new RoundedPanel { Location = new Point(2, 728), Size = new Size(cw, 324), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };
            var lblV = new Label { Text = L10n.T("card_vib"), Font = FontKit.Mono(7.5f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 14), Tag = "muted" };

            var lblPr = new Label { Text = L10n.T("lbl_presets"), Font = FontKit.Mono(6.9f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 36), Tag = "muted" };
            var btnPreFps = new PillButton { Text = L10n.T("preset_fps"), Location = new Point(18, 54), Size = new Size(192, 30), Filled = false, Font = FontKit.Sans(8.3f, FontStyle.Bold) };
            btnPreFps.Click += async (s, e) => await ApplyPlaystylePresetAsync("fps");
            var btnPreCin = new PillButton { Text = L10n.T("preset_cinema"), Location = new Point(222, 54), Size = new Size(192, 30), Filled = false, Font = FontKit.Sans(8.3f, FontStyle.Bold) };
            btnPreCin.Click += async (s, e) => await ApplyPlaystylePresetAsync("cinema");
            var btnPreNight = new PillButton { Text = L10n.T("preset_night"), Location = new Point(426, 54), Size = new Size(192, 30), Filled = false, Font = FontKit.Sans(8.3f, FontStyle.Bold) };
            btnPreNight.Click += async (s, e) => await ApplyPlaystylePresetAsync("night");

            var hrPre = new Panel { Location = new Point(18, 96), Size = new Size(600, 1), BackColor = Hairline, Tag = "hairline" };

            var lML = new Label { Text = L10n.T("lbl_motor_l"), Font = FontKit.Sans(8.3f, FontStyle.Bold), ForeColor = InkBody, AutoSize = true, Location = new Point(18, 108) };
            _lblMotorL = new Label { Text = _config.MotorLeftPct + "%", Font = FontKit.Mono(8f, FontStyle.Bold), ForeColor = InkDark, Location = new Point(260, 108), Size = new Size(44, 16), TextAlign = ContentAlignment.TopRight, Tag = "primary" };
            _sldMotorL = new ModernSlider { Location = new Point(14, 128), Size = new Size(292, 22), Minimum = 0, Maximum = 100, Value = Math.Max(0, Math.Min(100, _config.MotorLeftPct)) };
            _sldMotorL.ValueChanged += (s, e) => { _config.MotorLeftPct = _sldMotorL.Value; _lblMotorL.Text = _sldMotorL.Value + "%"; _config.Save(); };

            var lMR = new Label { Text = L10n.T("lbl_motor_r"), Font = FontKit.Sans(8.3f, FontStyle.Bold), ForeColor = InkBody, AutoSize = true, Location = new Point(328, 108) };
            _lblMotorR = new Label { Text = _config.MotorRightPct + "%", Font = FontKit.Mono(8f, FontStyle.Bold), ForeColor = InkDark, Location = new Point(570, 108), Size = new Size(44, 16), TextAlign = ContentAlignment.TopRight, Tag = "primary" };
            _sldMotorR = new ModernSlider { Location = new Point(324, 128), Size = new Size(292, 22), Minimum = 0, Maximum = 100, Value = Math.Max(0, Math.Min(100, _config.MotorRightPct)) };
            _sldMotorR.ValueChanged += (s, e) => { _config.MotorRightPct = _sldMotorR.Value; _lblMotorR.Text = _sldMotorR.Value + "%"; _config.Save(); };

            var btnTestL = new PillButton { Text = L10n.T("btn_test_l"), Location = new Point(18, 160), Size = new Size(134, 30), Filled = false, Font = FontKit.Sans(8.3f, FontStyle.Bold) };
            btnTestL.Click += (s, e) => RunMotorTest(_config.MotorLeftPct > 0 ? _config.MotorLeftPct : 65, 0);

            var btnTestR = new PillButton { Text = L10n.T("btn_test_r"), Location = new Point(162, 160), Size = new Size(134, 30), Filled = false, Font = FontKit.Sans(8.3f, FontStyle.Bold) };
            btnTestR.Click += (s, e) => RunMotorTest(0, _config.MotorRightPct > 0 ? _config.MotorRightPct : 65);

            var btnTestBoth = new PillButton { Text = L10n.T("btn_test_both"), Location = new Point(306, 160), Size = new Size(144, 30), Filled = false, Font = FontKit.Sans(8.3f, FontStyle.Bold) };
            btnTestBoth.Click += (s, e) => RunMotorTest(_config.MotorLeftPct > 0 ? _config.MotorLeftPct : 65, _config.MotorRightPct > 0 ? _config.MotorRightPct : 65);

            var btnSaveMotor = new PillButton { Text = L10n.T("btn_save_motor"), Location = new Point(460, 160), Size = new Size(158, 30), Filled = true, Font = FontKit.Sans(8.3f, FontStyle.Bold) };
            btnSaveMotor.Click += async (s, e) => await SaveHardwareMotorsAsync(btnSaveMotor);

            var hrVib = new Panel { Location = new Point(18, 202), Size = new Size(600, 1), BackColor = Hairline, Tag = "hairline" };

            _chkHapTrig = new CheckBox { Text = L10n.T("chk_hap_trig"), Location = new Point(18, 216), AutoSize = true, Checked = _config.SmartHapticTrigger, ForeColor = InkBody };
            _chkHapTrig.CheckedChanged += (s, e) => { _config.SmartHapticTrigger = _chkHapTrig.Checked; _config.Save(); SyncTimerLifecycle(); };

            _chkHapGsi = new CheckBox { Text = L10n.T("chk_hap_gsi"), Location = new Point(18, 246), AutoSize = true, Checked = _config.SmartHapticGsi, ForeColor = InkBody };
            _chkHapGsi.CheckedChanged += (s, e) => { _config.SmartHapticGsi = _chkHapGsi.Checked; _config.Save(); SyncTimerLifecycle(); };

            _chkHapBass = new CheckBox { Text = L10n.T("chk_hap_bass"), Location = new Point(18, 276), AutoSize = true, Checked = _config.SmartHapticBass, ForeColor = InkBody };
            _chkHapBass.CheckedChanged += (s, e) => { _config.SmartHapticBass = _chkHapBass.Checked; _config.Save(); SyncTimerLifecycle(); };

            cardVib.Controls.AddRange(new Control[] { lblV, lblPr, btnPreFps, btnPreCin, btnPreNight, hrPre, lML, _lblMotorL, _sldMotorL, lMR, _lblMotorR, _sldMotorR, btnTestL, btnTestR, btnTestBoth, btnSaveMotor, hrVib, _chkHapTrig, _chkHapGsi, _chkHapBass });

            // CONTROLLER FIRMWARE CHECK CARD
            var cardFw = new RoundedPanel { Location = new Point(2, 1064), Size = new Size(cw, 86), FillColor = CardBg, BorderColor = Hairline, CornerRadius = 12 };
            var lblFwTitle = new Label { Text = L10n.T("card_fw"), Font = FontKit.Mono(7.5f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, 14), Tag = "muted" };
            _lblFwInfo = new Label { Text = L10n.T("fw_unknown"), Font = FontKit.Mono(8.5f, FontStyle.Bold), ForeColor = InkBody, Location = new Point(18, 42), Size = new Size(416, 22), Tag = "primary" };
            _btnCheckFw = new PillButton { Text = L10n.T("btn_fw_check"), Location = new Point(444, 34), Size = new Size(174, 32), Filled = false, Font = FontKit.Sans(8.5f, FontStyle.Bold) };
            _btnCheckFw.Click += async (s, e) => await CheckControllerFirmwareAsync(_btnCheckFw);
            cardFw.Controls.AddRange(new Control[] { lblFwTitle, _lblFwInfo, _btnCheckFw });

            root.Controls.AddRange(new Control[] { cardTheme, cardAmbi, cardHk, cardSys, cardVib, cardFw });
        }

        private void AddKeyValueRow(Panel parent, int y, string key, string val)
        {
            var lk = new Label { Text = key, Font = FontKit.Mono(7.5f), ForeColor = InkMuted, AutoSize = true, Location = new Point(18, y), Tag = "muted" };
            var lv = new Label { Text = val, Font = FontKit.Sans(8.8f, FontStyle.Bold), ForeColor = InkDark, Location = new Point(340, y - 2), Size = new Size(276, 18), TextAlign = ContentAlignment.TopRight, Tag = "primary" };
            parent.Controls.AddRange(new Control[] { lk, lv });
        }

        // ===================== QUICK PROFILES =====================
        private void RefreshQuickProfilesStrip()
        {
            _flpQuickProfiles.Controls.Clear();
            foreach (var qp in _config.QuickProfiles)
            {
                var p = qp;
                Color c1 = ColorUtils.ParseHex(p.HexColor, InkDark);
                var pill = new Panel { Size = new Size(142, 42), Margin = new Padding(4), Cursor = Cursors.Hand, BackColor = Color.Transparent };
                pill.Paint += (s, pe) =>
                {
                    pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Color bg = _theme != null ? _theme.SubtleBg : SubtleBg;
                    Color hr = _theme != null ? _theme.Hairline : Hairline;
                    Color fg1 = _theme != null ? _theme.InkPrimary : InkDark;
                    Color fg2 = _theme != null ? _theme.InkMuted : InkMuted;
                    using (var path = RoundedPanel.CreateRoundRect(new Rectangle(0, 0, pill.Width - 1, pill.Height - 1), 8))
                    using (var br = new SolidBrush(bg))
                    using (var pen = new Pen(hr, 1f))
                    {
                        pe.Graphics.FillPath(br, path);
                        pe.Graphics.DrawPath(pen, path);
                    }
                    using (var dot = new SolidBrush(c1)) pe.Graphics.FillEllipse(dot, 10, 15, 11, 11);
                    using (var f1 = FontKit.Sans(8.2f, FontStyle.Bold))
                    using (var f2 = FontKit.Mono(6.8f))
                    using (var b1 = new SolidBrush(fg1))
                    using (var b2 = new SolidBrush(fg2))
                    {
                        pe.Graphics.DrawString(p.Name, f1, b1, 28, 7);
                        pe.Graphics.DrawString(p.Mode.ToUpperInvariant(), f2, b2, 28, 23);
                    }
                };
                pill.Click += (s, e) => ApplyQuickProfile(p);
                _flpQuickProfiles.Controls.Add(pill);
            }
        }

        private void ApplyQuickProfile(QuickProfile p)
        {
            _primaryColor = ColorUtils.ParseHex(p.HexColor, _primaryColor);
            _secondaryColor = ColorUtils.ParseHex(p.SecondaryHex, _secondaryColor);
            _currentMode = p.Mode;
            _currentBrightness = p.Brightness;
            _config.DefaultHexColor = p.HexColor;
            _config.SecondaryHexColor = p.SecondaryHex;
            _config.DefaultMode = p.Mode;
            _config.DefaultBrightness = p.Brightness;
            _config.Save();
            SyncUiFromState();
            SyncTimerLifecycle();
            _lastSentColor = Color.Empty;
            TriggerImmediateApply();
        }

        private void SaveCurrentAsQuickProfile()
        {
            string name = "Profile " + (_config.QuickProfiles.Count + 1);
            using (var dlg = new Form { Text = L10n.T("btn_add_prof"), Size = new Size(340, 148), StartPosition = FormStartPosition.CenterParent, BackColor = _theme.CanvasBg, ForeColor = _theme.InkPrimary, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false })
            {
                var tb = new TextBox { Text = name, Location = new Point(16, 26), Size = new Size(292, 26), BackColor = _theme.SubtleBg, ForeColor = _theme.InkPrimary, BorderStyle = BorderStyle.FixedSingle };
                var ok = new PillButton { Text = "OK", Location = new Point(216, 68), Size = new Size(92, 30), Filled = true };
                ok.ApplyTheme(_theme);
                ok.Click += (s, e) => { name = tb.Text.Trim(); dlg.DialogResult = DialogResult.OK; dlg.Close(); };
                dlg.Controls.AddRange(new Control[] { tb, ok });
                if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(name)) return;
            }
            _config.QuickProfiles.Add(new QuickProfile
            {
                Name = name,
                HexColor = ColorUtils.ToHex(_primaryColor),
                SecondaryHex = ColorUtils.ToHex(_secondaryColor),
                Mode = _currentMode,
                Brightness = _currentBrightness
            });
            _config.Save();
            RefreshQuickProfilesStrip();
        }

        // ===================== HOTKEYS & TRAY =====================
        private void RegisterHotkeysIfEnabled()
        {
            if (!_config.GlobalHotkeysEnabled || !IsHandleCreated) return;
            uint mods = NativeHotkeys.MOD_CONTROL | NativeHotkeys.MOD_ALT | NativeHotkeys.MOD_NOREPEAT;
            NativeHotkeys.RegisterHotKey(Handle, NativeHotkeys.HK_NEXT_PROFILE, mods, (uint)Keys.F1);
            NativeHotkeys.RegisterHotKey(Handle, NativeHotkeys.HK_NEXT_MODE, mods, (uint)Keys.F2);
            NativeHotkeys.RegisterHotKey(Handle, NativeHotkeys.HK_TOGGLE_OFF, mods, (uint)Keys.F3);
        }

        private void UnregisterHotkeys()
        {
            if (!IsHandleCreated) return;
            NativeHotkeys.UnregisterHotKey(Handle, NativeHotkeys.HK_NEXT_PROFILE);
            NativeHotkeys.UnregisterHotKey(Handle, NativeHotkeys.HK_NEXT_MODE);
            NativeHotkeys.UnregisterHotKey(Handle, NativeHotkeys.HK_TOGGLE_OFF);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeHotkeys.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == NativeHotkeys.HK_NEXT_PROFILE && _config.QuickProfiles.Count > 0)
                {
                    _quickProfileIdx = (_quickProfileIdx + 1) % _config.QuickProfiles.Count;
                    ApplyQuickProfile(_config.QuickProfiles[_quickProfileIdx]);
                }
                else if (id == NativeHotkeys.HK_NEXT_MODE)
                {
                    string[] cycle = { "Solid", "Breathing", "Rainbow", "Ambilight", "Audio", "Fire" };
                    int idx = (Array.IndexOf(cycle, _currentMode) + 1) % cycle.Length;
                    _currentMode = cycle[idx];
                    _config.DefaultMode = _currentMode;
                    _config.Save();
                    SyncUiFromState();
                    SyncTimerLifecycle();
                    _lastSentColor = Color.Empty;
                    TriggerImmediateApply();
                }
                else if (id == NativeHotkeys.HK_TOGGLE_OFF)
                {
                    if (_currentMode == "Off") _currentMode = _preToggleMode;
                    else { _preToggleMode = _currentMode; _currentMode = "Off"; }
                    _config.DefaultMode = _currentMode;
                    _config.Save();
                    SyncUiFromState();
                    SyncTimerLifecycle();
                    _lastSentColor = Color.Empty;
                    TriggerImmediateApply();
                }
            }
            base.WndProc(ref m);
        }

        private void InitializeTray()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add(L10n.T("tray_open"), null, (s, e) => RestoreFromTray());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L10n.T("m_rainbow"), null, (s, e) => QuickTrayAction(null, "Rainbow"));
            menu.Items.Add(L10n.T("m_audio"), null, (s, e) => QuickTrayAction(null, "Audio"));
            menu.Items.Add(L10n.T("m_ambi"), null, (s, e) => QuickTrayAction(null, "Ambilight"));
            menu.Items.Add(L10n.T("tray_off"), null, (s, e) => QuickTrayAction("#000000", "Off"));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L10n.T("tray_exit"), null, (s, e) => { _realExit = true; Close(); });

            _tray = new NotifyIcon
            {
                Text = "Force RGB Studio — Babel Software",
                Icon = Icon,
                ContextMenuStrip = menu,
                Visible = true
            };
            _tray.DoubleClick += (s, e) => RestoreFromTray();
        }

        private void RestoreFromTray()
        {
            try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal; } catch { }
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void QuickTrayAction(string hex, string mode)
        {
            if (hex != null) { _primaryColor = ColorUtils.ParseHex(hex, _primaryColor); _config.DefaultHexColor = hex; }
            _currentMode = mode;
            _config.DefaultMode = mode;
            _config.Save();
            SyncUiFromState();
            SyncTimerLifecycle();
            _lastSentColor = Color.Empty;
            TriggerImmediateApply();
        }

        // ===================== ZERO-LOAD TIMER LIFECYCLE =====================
        private void InitializeTimers()
        {
            _debounceTimer = new System.Windows.Forms.Timer { Interval = 240 };
            _debounceTimer.Tick += (s, e) => { _debounceTimer.Stop(); _config.Save(); TriggerImmediateApply(); };

            _effectTimer = new System.Windows.Forms.Timer { Interval = 650 };
            _effectTimer.Tick += async (s, e) => await OnEffectTickAsync();

            _gameTimer = new System.Windows.Forms.Timer { Interval = 4000 };
            _gameTimer.Tick += (s, e) => CheckRunningGames();

            // Gentle 60-second battery poll (zero BLE congestion)
            _batteryTimer = new System.Windows.Forms.Timer { Interval = 60000 };
            _batteryTimer.Tick += async (s, e) => await PollBatteryAsync();
            _batteryTimer.Start();

            // Snappy 85ms XInput Smart Haptics timer (completely stopped when all haptics are off!)
            _hapticTimer = new System.Windows.Forms.Timer { Interval = 85 };
            _hapticTimer.Tick += (s, e) => OnHapticTick();
        }

        private void SyncTimerLifecycle()
        {
            Color c; string mode; int bright;
            GetEffectiveTarget(out c, out mode, out bright);

            bool needsEffectTimer = (mode != "Solid" && mode != "Off");
            if (needsEffectTimer && !_effectTimer.Enabled) _effectTimer.Start();
            else if (!needsEffectTimer && _effectTimer.Enabled) _effectTimer.Stop();

            bool needsHaptic = _config.SmartHapticTrigger || _config.SmartHapticGsi || _config.SmartHapticBass;
            if (needsHaptic && !_hapticTimer.Enabled) _hapticTimer.Start();
            else if (!needsHaptic && _hapticTimer.Enabled)
            {
                _hapticTimer.Stop();
                if (_hapticTrigActive) { _hapticTrigActive = false; XInputReader.StopVibration(); }
            }

            // Free optional native resources immediately when not in use!
            if (mode != "Audio" && !_config.SmartHapticBass) _audioMeter.Dispose();
            if (mode != "CpuLoad") _cpuMonitor.Dispose();
            if (mode != "Ambilight") _ambilight.ReleaseBuffer();
            if (mode == "SteamGsi" || _config.SmartHapticGsi) _gsiServer.EnsureStarted();
            else _gsiServer.Stop();

            // Faster poll interval for snappy Trigger/GSI reactions (still gentle on BLE via dedupe!)
            _effectTimer.Interval = (mode == "TriggerReactive" || mode == "SteamGsi") ? 320 : 650;

            bool needsGameTimer = _config.AutoGameProfiles && _config.Profiles.Count > 0;
            if (needsGameTimer && !_gameTimer.Enabled) _gameTimer.Start();
            else if (!needsGameTimer && _gameTimer.Enabled) _gameTimer.Stop();
        }

        // ===================== BLE & LIVE LOOP =====================
        private async Task ConnectControllerAsync(bool forceScan)
        {
            UpdateBleLabel(L10n.T("st_searching"), InkMuted);
            _btnReconnect.Enabled = false;
            try
            {
                ulong mac = forceScan ? 0 : KeyLinkerBle.ParseMac(_txtMac != null ? _txtMac.Text : _config.ControllerMac);
                bool ok = await _ble.ConnectAsync(mac);
                if (ok)
                {
                    string foundMac = KeyLinkerBle.FormatMac(_ble.ConnectedAddress);
                    _config.ControllerMac = foundMac;
                    _config.Save();
                    if (_txtMac != null) _txtMac.Text = foundMac;
                    UpdateBleLabel(L10n.T("st_connected") + " · " + _ble.DeviceName + "\n" + foundMac, Color.FromArgb(22, 130, 75));
                    _lastSentColor = Color.Empty;
                    TriggerImmediateApply();
                    // Read live battery gently 2s after initial RGB apply, then firmware ID at 3.8s
                    var _b = Task.Delay(2000).ContinueWith(_ => PollBatteryAsync());
                    var _fw = Task.Delay(3800).ContinueWith(_ => PollFirmwareInfoAsync());
                }
                else UpdateBleLabel(L10n.T("st_disconnected"), Color.Firebrick);
            }
            finally { _btnReconnect.Enabled = true; }
        }

        private void GetEffectiveTarget(out Color color, out string mode, out int brightness)
        {
            if (_config.AutoGameProfiles && _activeGameProfile != null)
            {
                color = ColorUtils.ParseHex(_activeGameProfile.HexColor, _primaryColor);
                mode = _activeGameProfile.Mode;
                brightness = _activeGameProfile.Brightness;
            }
            else
            {
                color = _primaryColor;
                mode = _currentMode;
                brightness = _currentBrightness;
            }
        }

        private void TriggerImmediateApply()
        {
            _pendingApply = true;
            var _ = ApplyCurrentFrameAsync(true);
        }

        private async Task OnEffectTickAsync()
        {
            Color c; string mode; int bright;
            GetEffectiveTarget(out c, out mode, out bright);
            if (mode != "Solid" && mode != "Off")
                await ApplyCurrentFrameAsync(false);
        }

        private async Task ApplyCurrentFrameAsync(bool force)
        {
            if (Interlocked.CompareExchange(ref _bleBusy, 1, 0) != 0)
            {
                if (force) _pendingApply = true;
                return;
            }
            try
            {
                do
                {
                    _pendingApply = false;
                    Color baseColor; string mode; int bright;
                    GetEffectiveTarget(out baseColor, out mode, out bright);

                    Color sendColor = baseColor;
                    int sendBright = bright;
                    string telemetry = "";

                    if (mode == "Off") { sendColor = Color.Black; sendBright = 0; }
                    else if (mode == "Rainbow")
                    {
                        _effectPhase = (_effectPhase + _config.EffectSpeed * 5.0) % 360.0;
                        sendColor = ColorUtils.FromHsv(_effectPhase, 1.0, 1.0);
                    }
                    else if (mode == "Breathing")
                    {
                        _effectPhase = (_effectPhase + _config.EffectSpeed * 0.09) % (Math.PI * 2.0);
                        double wave = 0.15 + 0.85 * (0.5 + 0.5 * Math.Sin(_effectPhase));
                        sendBright = (int)Math.Round(bright * wave);
                    }
                    else if (mode == "DualPulse")
                    {
                        _effectPhase = (_effectPhase + _config.EffectSpeed * 0.08) % (Math.PI * 2.0);
                        double t = 0.5 + 0.5 * Math.Sin(_effectPhase);
                        sendColor = ColorUtils.Lerp(baseColor, _secondaryColor, t);
                    }
                    else if (mode == "Fire")
                    {
                        double flicker = 0.5 + _rng.NextDouble() * 0.5;
                        sendColor = ColorUtils.Lerp(Color.FromArgb(255, 25, 0), Color.FromArgb(255, 165, 10), _rng.NextDouble());
                        sendBright = (int)Math.Round(bright * flicker);
                    }
                    else if (mode == "Audio")
                    {
                        float peak = _audioMeter.GetPeak();
                        float delta = peak - _prevAudioPeak;
                        _prevAudioPeak = peak * 0.7f + _prevAudioPeak * 0.3f;
                        // Bass/beat transient burst shifts sharply toward Secondary Color
                        bool beatHit = delta > 0.14f && peak > 0.25f;
                        double boosted = Math.Min(1.0, Math.Pow(peak, 0.70) * 1.40);
                        sendColor = ColorUtils.Lerp(baseColor, _secondaryColor, beatHit ? 1.0 : boosted * 0.75);
                        sendBright = (int)Math.Round(bright * (beatHit ? 1.0 : (0.15 + 0.85 * boosted)));
                        telemetry = (beatHit ? "BEAT! " : "AUDIO ") + (int)(peak * 100) + "%";
                    }
                    else if (mode == "CpuLoad")
                    {
                        double cpu = _cpuMonitor.GetCpuPercent();
                        sendColor = _cpuMonitor.GetLoadColor();
                        telemetry = "CPU " + (int)Math.Round(cpu) + "%";
                    }
                    else if (mode == "Ambilight")
                    {
                        sendColor = await Task.Run(() => _ambilight.Sample(_config.AmbilightRegion, _config.AmbilightSmoothing));
                        telemetry = _config.AmbilightRegion.ToUpperInvariant();
                    }
                    else if (mode == "TriggerReactive")
                    {
                        XInputReader.ComputeReactiveColor(baseColor, _secondaryColor, bright, out sendColor, out sendBright, out telemetry);
                    }
                    else if (mode == "SteamGsi")
                    {
                        _gsiServer.EnsureStarted();
                        _gsiServer.TryGetLiveState(baseColor, bright, out sendColor, out sendBright, out telemetry);
                    }

                    // Night Mode comfort filter (23:00–07:00 -> cap 30% + gentle warm amber tint)
                    if (_config.NightModeEnabled && mode != "Off")
                    {
                        int hr = DateTime.Now.Hour;
                        if (hr >= 23 || hr < 7)
                        {
                            sendColor = ColorUtils.Lerp(sendColor, Color.FromArgb(255, 155, 60), 0.55);
                            sendBright = Math.Min(sendBright, 30);
                            telemetry = string.IsNullOrEmpty(telemetry) ? "NIGHT 30%" : telemetry + " · NIGHT";
                        }
                    }

                    // Skip UI redraw when hidden in tray (saves GPU/CPU!)
                    if (!IsDisposed && Visible)
                    {
                        BeginInvoke(new Action(() =>
                        {
                            _gamepadPreview.SetLiveColor(sendColor, sendBright, mode.ToUpperInvariant() + "  ·  " + ColorUtils.ToHex(sendColor) + "  ·  " + sendBright + "%");
                            _lblLiveTelemetry.Text = telemetry;
                            if (_config.ThemeMode == "Dynamic" && (DateTime.UtcNow - _lastDynamicThemeUpdate).TotalMilliseconds > 650)
                            {
                                _lastDynamicThemeUpdate = DateTime.UtcNow;
                                ApplyTheme(sendColor);
                            }
                        }));
                    }

                    if (!_ble.IsConnected)
                    {
                        if (!force) return;
                        UpdateBleLabel(L10n.T("st_reconnecting"), InkMuted);
                        bool reconnected = await _ble.ConnectAsync(KeyLinkerBle.ParseMac(_config.ControllerMac));
                        if (!reconnected) { UpdateBleLabel(L10n.T("st_disconnected"), Color.Firebrick); return; }
                    }

                    if (!force && sendColor.ToArgb() == _lastSentColor.ToArgb() && sendBright == _lastSentBright)
                        return;

                    bool ok = await _ble.SetSolidRgbAsync(sendColor.R, sendColor.G, sendColor.B, sendBright, 100);
                    if (ok)
                    {
                        _lastSentColor = sendColor;
                        _lastSentBright = sendBright;
                        if (force) UpdateBleLabel(L10n.T("st_sent") + " · " + ColorUtils.ToHex(sendColor) + "\n" + _ble.DeviceName, Color.FromArgb(22, 130, 75));

                        // Push to OpenRGB desktop devices if enabled
                        if (_config.OpenRgbSyncEnabled)
                            _openRgb.PushColorAsync(sendColor, sendBright);

                        // Push to Player 2 controller if connected (Solid uses Secondary color; animated mirrors!)
                        if (_bleP2.IsConnected)
                        {
                            Color p2Col = (mode == "Solid") ? _secondaryColor : sendColor;
                            var _p2 = _bleP2.SetSolidRgbAsync(p2Col.R, p2Col.G, p2Col.B, sendBright, 100);
                        }
                    }
                    else
                    {
                        UpdateBleLabel(L10n.T("st_reconnecting"), InkMuted);
                        bool reok = await _ble.ConnectAsync(KeyLinkerBle.ParseMac(_config.ControllerMac));
                        if (reok)
                        {
                            bool retry = await _ble.SetSolidRgbAsync(sendColor.R, sendColor.G, sendColor.B, sendBright, 100);
                            if (retry)
                            {
                                _lastSentColor = sendColor;
                                _lastSentBright = sendBright;
                                UpdateBleLabel(L10n.T("st_sent") + " · " + ColorUtils.ToHex(sendColor) + "\n" + _ble.DeviceName, Color.FromArgb(22, 130, 75));
                            }
                        }
                        else UpdateBleLabel(L10n.T("st_disconnected"), Color.Firebrick);
                    }
                    force = true;
                }
                while (_pendingApply);
            }
            finally { Interlocked.Exchange(ref _bleBusy, 0); }
        }

        private void CheckRunningGames()
        {
            if (!_config.AutoGameProfiles || _config.Profiles.Count == 0) return;
            Process[] procs = null;
            try
            {
                procs = Process.GetProcesses();
                var running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < procs.Length; i++)
                {
                    try { running.Add(procs[i].ProcessName); } catch { }
                }

                var matched = _config.Profiles.FirstOrDefault(p => p.Enabled && !string.IsNullOrWhiteSpace(p.ProcessName) && running.Contains(p.ProcessName));
                if (matched != _activeGameProfile)
                {
                    _activeGameProfile = matched;
                    _lblActiveProfile.Text = matched != null ? L10n.T("prof_game") + matched.GameName : L10n.T("prof_desktop");
                    _lblActiveProfile.ForeColor = matched != null ? Color.FromArgb(22, 130, 75) : (_theme != null ? _theme.InkMuted : InkMuted);
                    SyncTimerLifecycle();
                    _lastSentColor = Color.Empty;
                    TriggerImmediateApply();
                }
            }
            catch { }
            finally
            {
                if (procs != null)
                {
                    for (int i = 0; i < procs.Length; i++)
                        try { procs[i].Dispose(); } catch { }
                }
            }
        }

        // ===================== HELPERS =====================
        private void PickColorDialog(bool isPrimary)
        {
            using (var dlg = new ColorDialog { Color = isPrimary ? _primaryColor : _secondaryColor, FullOpen = true })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    if (isPrimary) ApplyPrimaryColor(dlg.Color);
                    else { _secondaryColor = dlg.Color; _config.SecondaryHexColor = ColorUtils.ToHex(dlg.Color); _config.Save(); SyncColorReadouts(); }
                }
            }
        }

        private void ApplyPrimaryColor(Color c)
        {
            _primaryColor = c;
            _config.DefaultHexColor = ColorUtils.ToHex(c);
            if (_currentMode == "Off") { _currentMode = "Solid"; _config.DefaultMode = "Solid"; SyncTimerLifecycle(); }
            _config.Save();
            SyncUiFromState();
            _lastSentColor = Color.Empty;
            TriggerImmediateApply();
        }

        private void SyncUiFromState()
        {
            _updatingUi = true;
            _colorWheel.SelectedColor = _primaryColor;
            _sldBright.Value = Math.Max(0, Math.Min(100, _currentBrightness));
            _lblBrightVal.Text = _currentBrightness + "%";
            _sldSpeed.Value = Math.Max(1, Math.Min(10, _config.EffectSpeed));
            _lblSpeedVal.Text = _config.EffectSpeed.ToString();
            _cmbMode.SelectedIndex = Math.Max(0, Array.IndexOf(AllModes, _currentMode));
            SyncColorReadouts();
            _updatingUi = false;
        }

        private void SyncColorReadouts()
        {
            _pnlSwatch1.BackColor = _primaryColor;
            _txtHex1.Text = ColorUtils.ToHex(_primaryColor);
            _pnlSwatch2.BackColor = _secondaryColor;
            _txtHex2.Text = ColorUtils.ToHex(_secondaryColor);
            _gamepadPreview.SetLiveColor(_currentMode == "Off" ? Color.Black : _primaryColor, _currentBrightness, _currentMode.ToUpperInvariant() + "  ·  " + ColorUtils.ToHex(_primaryColor));
            if (_config.ThemeMode == "Dynamic" && _theme != null) ApplyTheme(_primaryColor);
            UpdateAppIcon(_primaryColor);
        }

        private void UpdateAppIcon(Color c)
        {
            try
            {
                using (var bmp = new Bitmap(32, 32))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (var bg = new SolidBrush(Color.FromArgb(20, 20, 19))) g.FillEllipse(bg, 1, 1, 30, 30);
                    using (var pen = new Pen(c, 4.5f)) g.DrawEllipse(pen, 5, 5, 22, 22);
                    using (var dot = new SolidBrush(c)) g.FillEllipse(dot, 12, 12, 8, 8);
                    IntPtr newH = bmp.GetHicon();
                    var ico = Icon.FromHandle(newH);
                    Icon = ico;
                    if (_tray != null) _tray.Icon = ico;
                    if (_currentIconHandle != IntPtr.Zero) NativeHotkeys.DestroyIcon(_currentIconHandle);
                    _currentIconHandle = newH;
                }
            }
            catch { }
        }

        private void ScheduleDebouncedApply() { _debounceTimer.Stop(); _debounceTimer.Start(); }

        private void UpdateBleLabel(string text, Color c)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => UpdateBleLabel(text, c))); return; }
            _lblBleStatus.Text = text;
            _lblBleStatus.ForeColor = c;
        }

        private void RefreshProfileList()
        {
            _lvProfiles.Items.Clear();
            foreach (var p in _config.Profiles)
            {
                var item = new ListViewItem(p.GameName);
                item.SubItems.Add(p.ProcessName + ".exe");
                item.SubItems.Add(p.HexColor);
                item.SubItems.Add(p.Mode);
                item.SubItems.Add(p.Brightness + "%");
                item.Tag = p;
                _lvProfiles.Items.Add(item);
            }
        }

        private void PickRunningProcess()
        {
            var procs = Process.GetProcesses();
            var items = new List<ProcItem>();
            foreach (var p in procs)
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(p.MainWindowTitle))
                        items.Add(new ProcItem { Name = p.ProcessName, Title = p.MainWindowTitle });
                }
                catch { }
                finally { try { p.Dispose(); } catch { } }
            }
            items.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));

            using (var dlg = new Form { Text = L10n.T("btn_pick_proc"), Size = new Size(460, 360), StartPosition = FormStartPosition.CenterParent, BackColor = _theme.CanvasBg, ForeColor = _theme.InkPrimary, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false })
            {
                var lb = new ListBox { Dock = DockStyle.Fill, BackColor = _theme.CardBg, ForeColor = _theme.InkBody, Font = FontKit.Sans(9.2f), BorderStyle = BorderStyle.None };
                foreach (var it in items) lb.Items.Add(it);
                var btnOk = new PillButton { Text = "OK", Dock = DockStyle.Bottom, Height = 36, Filled = true };
                btnOk.ApplyTheme(_theme);
                btnOk.Click += (s, e) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); };
                lb.DoubleClick += (s, e) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); };
                dlg.Controls.Add(lb); dlg.Controls.Add(btnOk);
                if (dlg.ShowDialog(this) == DialogResult.OK && lb.SelectedItem is ProcItem)
                {
                    var sel = (ProcItem)lb.SelectedItem;
                    _txtProfProc.Text = sel.Name;
                    _txtProfName.Text = sel.Title;
                }
            }
        }

        private void RunMotorTest(int leftPct, int rightPct)
        {
            XInputReader.XINPUT_GAMEPAD pad;
            if (!XInputReader.TryReadAny(out pad))
            {
                MessageBox.Show(L10n.T("motor_noxinput"), "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            XInputReader.TriggerPulse(leftPct, rightPct, 420);
        }

        private async Task SaveHardwareMotorsAsync(PillButton btn)
        {
            string orig = btn.Text;
            btn.Enabled = false;
            btn.Text = "...";
            btn.Invalidate();
            try
            {
                if (!_ble.IsConnected)
                {
                    MessageBox.Show(L10n.T("motor_err"), "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                bool ok = await _ble.WriteMotorPercentsAsync(_config.MotorLeftPct, _config.MotorRightPct);
                MessageBox.Show(L10n.T(ok ? "motor_saved" : "motor_err"), "Force RGB Studio", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            finally
            {
                if (!IsDisposed) { btn.Text = orig; btn.Enabled = true; btn.Invalidate(); }
            }
        }

        private void OnHapticTick()
        {
            if (_sessionLocked) return;
            double capL = Math.Max(0, Math.Min(100, _config.MotorLeftPct)) / 100.0;
            double capR = Math.Max(0, Math.Min(100, _config.MotorRightPct)) / 100.0;

            // 1. In-Game GSI Haptic (highest priority)
            if (_config.SmartHapticGsi)
            {
                int gl, gr, gms;
                if (_gsiServer.TryConsumeHapticEvent(out gl, out gr, out gms))
                {
                    XInputReader.TriggerPulse((int)Math.Round(gl * capL), (int)Math.Round(gr * capR), gms);
                    return;
                }
            }

            // 2. Bass-to-Haptic
            if (_config.SmartHapticBass && (DateTime.UtcNow - _lastBassHapticUtc).TotalMilliseconds > 220)
            {
                float peak = _audioMeter.GetPeak();
                float delta = peak - _prevHapticPeak;
                _prevHapticPeak = peak * 0.65f + _prevHapticPeak * 0.35f;
                if (delta > 0.16f && peak > 0.30f)
                {
                    _lastBassHapticUtc = DateTime.UtcNow;
                    int strength = (int)Math.Round(Math.Min(1.0, peak * 1.15) * 75.0);
                    XInputReader.TriggerPulse((int)Math.Round(strength * capL), (int)Math.Round(strength * 0.45 * capR), 95);
                    return;
                }
            }

            // 3. Trigger Haptic (progressive tactile rumble on RT/LT)
            if (_config.SmartHapticTrigger)
            {
                XInputReader.XINPUT_GAMEPAD pad;
                if (XInputReader.TryReadAny(out pad))
                {
                    double rt = pad.bRightTrigger / 255.0;
                    double lt = pad.bLeftTrigger / 255.0;
                    if (rt > 0.12 || lt > 0.12)
                    {
                        int lv = (int)Math.Round(Math.Max(rt * 60.0, lt * 35.0) * capL);
                        int rv = (int)Math.Round(Math.Max(rt * 45.0, lt * 55.0) * capR);
                        XInputReader.SetVibration(lv, rv);
                        _hapticTrigActive = true;
                    }
                    else if (_hapticTrigActive)
                    {
                        _hapticTrigActive = false;
                        XInputReader.StopVibration();
                    }
                }
            }
        }

        private async Task PollFirmwareInfoAsync()
        {
            if (!_ble.IsConnected || _sessionLocked) return;
            try
            {
                var info = await _ble.ReadDeviceFirmwareAsync();
                if (info != null && !IsDisposed && _lblFwInfo != null)
                {
                    BeginInvoke(new Action(() =>
                    {
                        _lblFwInfo.Text = info.Summary;
                    }));
                }
            }
            catch { }
        }

        private async Task CheckControllerFirmwareAsync(PillButton btn)
        {
            if (!_ble.IsConnected)
            {
                MessageBox.Show(L10n.T("fw_not_conn"), "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string orig = btn.Text;
            btn.Enabled = false;
            btn.Text = L10n.T("upd_checking");
            btn.Invalidate();
            try
            {
                var hw = _ble.LastFirmwareInfo ?? await _ble.ReadDeviceFirmwareAsync();
                if (hw == null)
                {
                    MessageBox.Show(L10n.T("fw_not_conn"), "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (_lblFwInfo != null) _lblFwInfo.Text = hw.Summary;

                var res = await FirmwareUpdater.CheckAsync(hw);
                if (!res.Success)
                {
                    MessageBox.Show(L10n.T("upd_err") + res.ErrorMessage, "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!res.CatalogMatch)
                {
                    MessageBox.Show(string.Format(L10n.T("fw_unlisted"), res.OemModel, res.InstalledVersion, res.VidHex, res.PidHex, res.OfficialUpdater),
                        "Force RGB Studio — Firmware", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (res.UpdateAvailable)
                {
                    MessageBox.Show(string.Format(L10n.T("fw_update_avail"), res.OemModel, res.InstalledVersion, res.LatestVersion, res.OfficialUpdater),
                        "Force RGB Studio — Firmware", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(string.Format(L10n.T("fw_uptodate"), res.OemModel, res.InstalledVersion, res.VidHex, res.PidHex, res.LatestVersion, res.OfficialUpdater),
                        "Force RGB Studio — Firmware", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            finally
            {
                if (!IsDisposed) { btn.Text = orig; btn.Enabled = true; btn.Invalidate(); }
            }
        }

        private async Task ApplyPlaystylePresetAsync(string id)
        {
            string label = "";
            if (id == "fps")
            {
                label = L10n.T("preset_fps");
                _primaryColor = Color.FromArgb(0, 229, 255);
                _secondaryColor = Color.FromArgb(255, 42, 75);
                _currentMode = "TriggerReactive";
                _currentBrightness = 100;
                _config.MotorLeftPct = 0;
                _config.MotorRightPct = 0;
                _config.SmartHapticTrigger = false;
                _config.SmartHapticGsi = true;
                _config.SmartHapticBass = false;
                _config.NightModeEnabled = false;
            }
            else if (id == "cinema")
            {
                label = L10n.T("preset_cinema");
                _primaryColor = Color.FromArgb(0, 180, 255);
                _secondaryColor = Color.FromArgb(145, 70, 255);
                _currentMode = "Ambilight";
                _currentBrightness = 100;
                _config.MotorLeftPct = 100;
                _config.MotorRightPct = 100;
                _config.SmartHapticTrigger = true;
                _config.SmartHapticGsi = false;
                _config.SmartHapticBass = true;
                _config.NightModeEnabled = false;
            }
            else if (id == "night")
            {
                label = L10n.T("preset_night");
                _primaryColor = Color.FromArgb(255, 155, 60);
                _secondaryColor = Color.FromArgb(255, 110, 30);
                _currentMode = "Solid";
                _currentBrightness = 30;
                _config.MotorLeftPct = 20;
                _config.MotorRightPct = 20;
                _config.SmartHapticTrigger = false;
                _config.SmartHapticGsi = false;
                _config.SmartHapticBass = false;
                _config.NightModeEnabled = true;
            }
            else return;

            _config.DefaultHexColor = ColorUtils.ToHex(_primaryColor);
            _config.SecondaryHexColor = ColorUtils.ToHex(_secondaryColor);
            _config.DefaultMode = _currentMode;
            _config.DefaultBrightness = _currentBrightness;
            _config.Save();

            _updatingUi = true;
            if (_sldMotorL != null) { _sldMotorL.Value = _config.MotorLeftPct; _lblMotorL.Text = _config.MotorLeftPct + "%"; }
            if (_sldMotorR != null) { _sldMotorR.Value = _config.MotorRightPct; _lblMotorR.Text = _config.MotorRightPct + "%"; }
            if (_chkHapTrig != null) _chkHapTrig.Checked = _config.SmartHapticTrigger;
            if (_chkHapGsi != null) _chkHapGsi.Checked = _config.SmartHapticGsi;
            if (_chkHapBass != null) _chkHapBass.Checked = _config.SmartHapticBass;
            if (_chkNightMode != null) _chkNightMode.Checked = _config.NightModeEnabled;
            _updatingUi = false;

            SyncUiFromState();
            SyncTimerLifecycle();
            _lastSentColor = Color.Empty;
            TriggerImmediateApply();

            if (_ble.IsConnected)
            {
                try { await _ble.WriteMotorPercentsAsync(_config.MotorLeftPct, _config.MotorRightPct); } catch { }
            }
            UpdateBleLabel(L10n.T("preset_applied") + label, Color.FromArgb(22, 130, 75));
        }

        private async Task FlashBatteryRgbAlertAsync(Color alertColor, int pulses)
        {
            if (!_ble.IsConnected || _sessionLocked) return;
            try
            {
                for (int i = 0; i < pulses; i++)
                {
                    if (!_ble.IsConnected || _sessionLocked) break;
                    await _ble.SetSolidRgbAsync(alertColor.R, alertColor.G, alertColor.B, 100, 90);
                    await Task.Delay(380);
                    await _ble.SetSolidRgbAsync(0, 0, 0, 0, 90);
                    await Task.Delay(300);
                }
                _lastSentColor = Color.Empty;
                TriggerImmediateApply();
            }
            catch { }
        }

        private async Task PollBatteryAsync()
        {
            if (!_ble.IsConnected || _sessionLocked) return;
            try
            {
                var pwr = await _ble.ReadKeyLinkerPowerAsync();
                if (pwr == null || IsDisposed) return;
                int pct = pwr.Item1;
                bool chg = pwr.Item2;
                string txt = string.Format(L10n.T("bat_lbl"), pct) + (chg ? "  " + L10n.T("bat_chg") : "");
                Color col = chg ? Color.FromArgb(22, 130, 75) : (pct <= 25 ? Color.Firebrick : (_theme != null ? _theme.InkBody : InkBody));

                bool lowJustTriggered = false;
                bool triggerLowRgb = false;
                bool triggerFullRgb = false;

                if (chg && pct < 100)
                {
                    _wasChargingBelowFull = true;
                    _fullBatNotified = false;
                }
                else if (chg && pct >= 100 && _wasChargingBelowFull && !_fullBatNotified)
                {
                    _fullBatNotified = true;
                    _wasChargingBelowFull = false;
                    triggerFullRgb = _config.BatteryRgbAlerts;
                }
                else if (!chg)
                {
                    _wasChargingBelowFull = false;
                    _fullBatNotified = false;
                }

                if (!chg && pct <= 25 && !_lowBatWarned)
                {
                    _lowBatWarned = true;
                    lowJustTriggered = true;
                    triggerLowRgb = _config.BatteryRgbAlerts;
                }
                else if (chg || pct > 25)
                {
                    _lowBatWarned = false;
                }

                BeginInvoke(new Action(() =>
                {
                    if (_lblBattery != null) { _lblBattery.Text = txt; _lblBattery.ForeColor = col; }
                    if (_tray != null)
                    {
                        string tip = "Force RGB Studio · " + txt;
                        _tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
                        if (lowJustTriggered)
                            _tray.ShowBalloonTip(3500, "Force RGB Studio", L10n.T("bat_low"), ToolTipIcon.Warning);
                        if (triggerFullRgb)
                            _tray.ShowBalloonTip(3500, "Force RGB Studio", L10n.T("bat_full"), ToolTipIcon.Info);
                    }
                }));

                if (triggerLowRgb)
                    await FlashBatteryRgbAlertAsync(Color.FromArgb(255, 20, 30), 3);
                else if (triggerFullRgb)
                    await FlashBatteryRgbAlertAsync(Color.FromArgb(0, 230, 118), 2);
            }
            catch { }
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock)
                HandleSystemSleepOrLock();
            else if (e.Reason == SessionSwitchReason.SessionUnlock)
                HandleSystemWakeOrUnlock();
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Suspend)
                HandleSystemSleepOrLock();
            else if (e.Mode == PowerModes.Resume)
                HandleSystemWakeOrUnlock();
        }

        private void HandleSystemSleepOrLock()
        {
            if (_sessionLocked) return;
            _sessionLocked = true;
            try
            {
                XInputReader.StopVibration();
                if (!IsDisposed) BeginInvoke(new Action(() => { _effectTimer.Stop(); if (_hapticTimer != null) _hapticTimer.Stop(); }));
                if (_ble.IsConnected)
                {
                    var _ = _ble.SetSolidRgbAsync(0, 0, 0, 0, 80);
                }
                if (_bleP2.IsConnected)
                {
                    var _2 = _bleP2.SetSolidRgbAsync(0, 0, 0, 0, 80);
                }
            }
            catch { }
        }

        private void HandleSystemWakeOrUnlock()
        {
            if (!_sessionLocked) return;
            _sessionLocked = false;
            try
            {
                if (!IsDisposed)
                {
                    BeginInvoke(new Action(async () =>
                    {
                        await Task.Delay(1200);
                        SyncTimerLifecycle();
                        _lastSentColor = Color.Empty;
                        TriggerImmediateApply();
                    }));
                }
            }
            catch { }
        }

        private async Task RunSilentDailyUpdateCheckAsync()
        {
            try
            {
                DateTime last;
                if (!string.IsNullOrEmpty(_config.LastUpdateCheckUtc) &&
                    DateTime.TryParse(_config.LastUpdateCheckUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out last) &&
                    (DateTime.UtcNow - last).TotalHours < 24.0)
                    return;

                await Task.Delay(3500);
                var res = await AppUpdater.CheckForUpdatesAsync();
                _config.LastUpdateCheckUtc = DateTime.UtcNow.ToString("o");
                _config.Save();

                if (res.Success && res.UpdateAvailable && !IsDisposed)
                {
                    BeginInvoke(new Action(() =>
                    {
                        _lblUpdateBadge.Text = string.Format(L10n.T("upd_badge"), res.LatestVersion);
                        _lblUpdateBadge.Visible = true;
                    }));
                }
            }
            catch { }
        }

        private void CopyDiagnosticsToClipboard()
        {
            try
            {
                string macFull = _ble.IsConnected ? KeyLinkerBle.FormatMac(_ble.ConnectedAddress) : (_config.ControllerMac ?? "none");
                string macOui = macFull.Length >= 8 ? macFull.Substring(0, 8) + ":XX:XX:XX" : macFull;
                string baseHex = _ble.Baseline24 != null ? BitConverter.ToString(_ble.Baseline24) : "(not read)";
                string fwStr = _ble.LastFirmwareInfo != null ? _ble.LastFirmwareInfo.Summary + " [" + _ble.LastFirmwareInfo.RawHex + "]" : "(not read)";
                string report =
                    "Force RGB Studio Diagnostics\n" +
                    "----------------------------\n" +
                    "App Version : v" + AppUpdater.CurrentVersion + " (" + (AppUpdater.IsInstalledBuild() ? "Setup" : "Portable") + ")\n" +
                    "OS          : " + Environment.OSVersion + "\n" +
                    "Connected   : " + _ble.IsConnected + "\n" +
                    "BLE Name    : " + (_ble.DeviceName ?? "unknown") + "\n" +
                    "Firmware    : " + fwStr + "\n" +
                    "MAC OUI     : " + macOui + "\n" +
                    "0xB7 Record : " + baseHex + "\n";
                Clipboard.SetText(report);
                MessageBox.Show(L10n.T("diag_copied"), "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch { }
        }

        private void ExportProfilesJson()
        {
            using (var sfd = new SaveFileDialog { Filter = "JSON Profile Pack (*.json)|*.json", FileName = "ForceRgbStudio-Profiles.json" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var pack = new { Profiles = _config.Profiles, QuickProfiles = _config.QuickProfiles };
                    var ser = new System.Web.Script.Serialization.JavaScriptSerializer();
                    File.WriteAllText(sfd.FileName, ser.Serialize(pack));
                    MessageBox.Show(L10n.T("prof_exported"), "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private void ImportProfilesJson()
        {
            using (var ofd = new OpenFileDialog { Filter = "JSON Profile Pack (*.json)|*.json" })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var ser = new System.Web.Script.Serialization.JavaScriptSerializer();
                    var imported = ser.Deserialize<AppConfig>(File.ReadAllText(ofd.FileName));
                    if (imported != null)
                    {
                        if (imported.Profiles != null && imported.Profiles.Count > 0) _config.Profiles = imported.Profiles;
                        if (imported.QuickProfiles != null && imported.QuickProfiles.Count > 0) _config.QuickProfiles = imported.QuickProfiles;
                        _config.Save();
                        RefreshProfileList();
                        RefreshQuickProfilesStrip();
                        SyncTimerLifecycle();
                        MessageBox.Show(L10n.T("prof_imported"), "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private async Task ConnectPlayer2Async(PillButton btn)
        {
            string orig = btn.Text;
            btn.Enabled = false;
            btn.Text = "...";
            btn.Invalidate();
            try
            {
                var all = await KeyLinkerBle.ScanAllControllersAsync(4500);
                var second = all.FirstOrDefault(x => x.Item1 != _ble.ConnectedAddress);
                if (second == null)
                {
                    MessageBox.Show(L10n.T("p2_none"), "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                bool ok = await _bleP2.ConnectAsync(second.Item1);
                if (ok)
                {
                    _config.Player2Mac = KeyLinkerBle.FormatMac(second.Item1);
                    _config.Save();
                    MessageBox.Show(L10n.T("p2_ok") + second.Item2 + " (" + _config.Player2Mac + ")", "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    _lastSentColor = Color.Empty;
                    TriggerImmediateApply();
                }
                else
                {
                    MessageBox.Show(L10n.T("p2_none"), "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            finally
            {
                if (!IsDisposed) { btn.Text = orig; btn.Enabled = true; btn.Invalidate(); }
            }
        }

        private async Task CheckAndApplyUpdateAsync(PillButton btn)
        {
            string origText = btn.Text;
            btn.Enabled = false;
            btn.Text = L10n.T("upd_checking");
            btn.Invalidate();
            try
            {
                var res = await AppUpdater.CheckForUpdatesAsync();
                if (!res.Success)
                {
                    MessageBox.Show(L10n.T("upd_err") + res.ErrorMessage, "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!res.UpdateAvailable)
                {
                    MessageBox.Show(L10n.T("upd_latest") + "\n(v" + res.CurrentVersion + " · " + (res.IsInstalledMode ? "Setup" : "Portable") + ")", "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string modeStr = res.IsInstalledMode ? "Setup" : "Portable";
                string prompt = string.Format(L10n.T("upd_avail"), res.LatestVersion, res.CurrentVersion, modeStr);
                if (MessageBox.Show(prompt, "Force RGB Studio", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes)
                    return;

                if (string.IsNullOrEmpty(res.DownloadUrl))
                {
                    if (!string.IsNullOrEmpty(res.ReleaseUrl)) Process.Start(res.ReleaseUrl);
                    return;
                }

                btn.Text = L10n.T("upd_downloading");
                btn.Invalidate();
                string file = await AppUpdater.DownloadAssetAsync(res.DownloadUrl, res.AssetName);
                _realExit = true;
                Program.ReleaseSingleInstanceMutex();
                AppUpdater.LaunchDownloadedUpdateAndExit(file, res.IsInstalledMode);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(L10n.T("upd_err") + ex.Message, "Force RGB Studio", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed)
                {
                    btn.Text = origText;
                    btn.Enabled = true;
                    btn.Invalidate();
                }
            }
        }

        private void PickFromSteamLibrary()
        {
            var games = SteamLibraryScanner.ScanInstalledGames();
            if (games.Count == 0)
            {
                MessageBox.Show("No installed Steam games found.", "Steam Library", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (var dlg = new Form { Text = L10n.T("btn_scan_steam"), Size = new Size(460, 380), StartPosition = FormStartPosition.CenterParent, BackColor = _theme.CanvasBg, ForeColor = _theme.InkPrimary, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false })
            {
                var lb = new ListBox { Dock = DockStyle.Fill, BackColor = _theme.CardBg, ForeColor = _theme.InkBody, Font = FontKit.Sans(9.2f), BorderStyle = BorderStyle.None };
                foreach (var g in games) lb.Items.Add(g);
                var btnOk = new PillButton { Text = "OK", Dock = DockStyle.Bottom, Height = 36, Filled = true };
                btnOk.ApplyTheme(_theme);
                btnOk.Click += (s, e) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); };
                lb.DoubleClick += (s, e) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); };
                dlg.Controls.Add(lb); dlg.Controls.Add(btnOk);
                if (dlg.ShowDialog(this) == DialogResult.OK && lb.SelectedItem is InstalledSteamGame)
                {
                    var sel = (InstalledSteamGame)lb.SelectedItem;
                    _txtProfName.Text = sel.Name;
                    _txtProfProc.Text = sel.ProcessName;
                }
            }
        }

        private class ProcItem
        {
            public string Name; public string Title;
            public override string ToString() { return Title + "  [" + Name + ".exe]"; }
        }
    }
}
