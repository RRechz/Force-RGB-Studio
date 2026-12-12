using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GamePowerRgbStudio
{
    public class ThemePalette
    {
        public bool IsDark;
        public Color CanvasBg;
        public Color SidebarBg;
        public Color CardBg;
        public Color SubtleBg;
        public Color Hairline;
        public Color InkPrimary;
        public Color InkBody;
        public Color InkMuted;
        public Color Accent;
        public Color FilledBtnBg;
        public Color FilledBtnHover;
        public Color FilledBtnText;
        public Color OutlinedBtnBg;
        public Color OutlinedBtnHover;
        public Color NavActiveBg;
        public Color NavHoverBg;
        public Color SliderTrackBg;
        public Color PreviewCardBg;
        public Color PreviewCardBorder;

        public static bool IsWindowsDarkMode()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("AppsUseLightTheme");
                        if (v is int) return ((int)v) == 0;
                    }
                }
            }
            catch { }
            return false;
        }

        public static ThemePalette Build(string mode, Color liveRgb)
        {
            bool dark = mode == "Dark" || (mode == "Dynamic" && IsWindowsDarkMode());
            bool dynamic = mode == "Dynamic";

            // Ensure dynamic tint color is visible (fallback if black/off)
            Color tint = (liveRgb.R + liveRgb.G + liveRgb.B < 30) ? Color.FromArgb(0, 180, 255) : liveRgb;

            if (!dark)
            {
                Color canvas = Color.FromArgb(248, 247, 244);
                Color sidebar = Color.FromArgb(242, 241, 237);
                Color card = Color.White;
                Color subtle = Color.FromArgb(244, 243, 239);
                Color hairline = Color.FromArgb(230, 228, 223);
                Color ink = Color.FromArgb(20, 20, 19);
                Color accent = ink;

                if (dynamic)
                {
                    canvas = ColorUtils.Lerp(canvas, tint, 0.045);
                    sidebar = ColorUtils.Lerp(sidebar, tint, 0.065);
                    subtle = ColorUtils.Lerp(subtle, tint, 0.075);
                    hairline = ColorUtils.Lerp(hairline, tint, 0.16);
                    accent = ColorUtils.Lerp(ink, tint, 0.45);
                }

                return new ThemePalette
                {
                    IsDark = false,
                    CanvasBg = canvas,
                    SidebarBg = sidebar,
                    CardBg = card,
                    SubtleBg = subtle,
                    Hairline = hairline,
                    InkPrimary = ink,
                    InkBody = Color.FromArgb(46, 45, 42),
                    InkMuted = Color.FromArgb(120, 118, 112),
                    Accent = accent,
                    FilledBtnBg = dynamic ? ColorUtils.Lerp(ink, tint, 0.28) : ink,
                    FilledBtnHover = dynamic ? ColorUtils.Lerp(Color.FromArgb(44, 44, 42), tint, 0.38) : Color.FromArgb(44, 44, 42),
                    FilledBtnText = Color.White,
                    OutlinedBtnBg = card,
                    OutlinedBtnHover = subtle,
                    NavActiveBg = dynamic ? ColorUtils.Lerp(Color.FromArgb(232, 230, 224), tint, 0.12) : Color.FromArgb(232, 230, 224),
                    NavHoverBg = dynamic ? ColorUtils.Lerp(Color.FromArgb(238, 236, 231), tint, 0.08) : Color.FromArgb(238, 236, 231),
                    SliderTrackBg = Color.FromArgb(226, 224, 218),
                    PreviewCardBg = Color.FromArgb(20, 20, 19),
                    PreviewCardBorder = dynamic ? ColorUtils.Lerp(Color.FromArgb(20, 20, 19), tint, 0.35) : Color.FromArgb(20, 20, 19)
                };
            }
            else
            {
                // Authentic Notion Charcoal Dark Mode
                Color canvas = Color.FromArgb(25, 25, 25);    // #191919
                Color sidebar = Color.FromArgb(32, 32, 32);   // #202020
                Color card = Color.FromArgb(37, 37, 37);      // #252525
                Color subtle = Color.FromArgb(47, 47, 47);    // #2F2F2F
                Color hairline = Color.FromArgb(56, 56, 54);  // #383836
                Color ink = Color.FromArgb(236, 236, 233);    // #ECECE9
                Color accent = ink;

                if (dynamic)
                {
                    canvas = ColorUtils.Lerp(canvas, tint, 0.055);
                    sidebar = ColorUtils.Lerp(sidebar, tint, 0.07);
                    card = ColorUtils.Lerp(card, tint, 0.06);
                    subtle = ColorUtils.Lerp(subtle, tint, 0.09);
                    hairline = ColorUtils.Lerp(hairline, tint, 0.22);
                    accent = ColorUtils.Lerp(ink, tint, 0.65);
                }

                return new ThemePalette
                {
                    IsDark = true,
                    CanvasBg = canvas,
                    SidebarBg = sidebar,
                    CardBg = card,
                    SubtleBg = subtle,
                    Hairline = hairline,
                    InkPrimary = ink,
                    InkBody = Color.FromArgb(212, 211, 206),
                    InkMuted = Color.FromArgb(148, 146, 140),
                    Accent = accent,
                    FilledBtnBg = dynamic ? ColorUtils.Lerp(ink, tint, 0.55) : ink,
                    FilledBtnHover = dynamic ? ColorUtils.Lerp(Color.White, tint, 0.45) : Color.White,
                    FilledBtnText = Color.FromArgb(20, 20, 19),
                    OutlinedBtnBg = card,
                    OutlinedBtnHover = subtle,
                    NavActiveBg = dynamic ? ColorUtils.Lerp(Color.FromArgb(50, 50, 48), tint, 0.16) : Color.FromArgb(50, 50, 48),
                    NavHoverBg = dynamic ? ColorUtils.Lerp(Color.FromArgb(42, 42, 40), tint, 0.10) : Color.FromArgb(42, 42, 40),
                    SliderTrackBg = Color.FromArgb(62, 62, 60),
                    PreviewCardBg = Color.FromArgb(17, 17, 16),
                    PreviewCardBorder = dynamic ? ColorUtils.Lerp(hairline, tint, 0.40) : hairline
                };
            }
        }
    }
    public static class FontKit
    {
        private static readonly PrivateFontCollection _pfc = new PrivateFontCollection();
        private static FontFamily _sans;
        private static FontFamily _serifItalic;
        private static FontFamily _mono;
        private static bool _initialized = false;

        public static void Init()
        {
            if (_initialized) return;
            _initialized = true;
            try
            {
                string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fonts");
                _sans = LoadEmbeddedOrFile("Inter.ttf", Path.Combine(dir, "Inter.ttf"));
                _serifItalic = LoadEmbeddedOrFile("InstrumentSerif-Italic.ttf", Path.Combine(dir, "InstrumentSerif-Italic.ttf"));
                _mono = LoadEmbeddedOrFile("JetBrainsMono.ttf", Path.Combine(dir, "JetBrainsMono.ttf"));
            }
            catch { }
        }

        private static FontFamily LoadEmbeddedOrFile(string resName, string filePath)
        {
            try
            {
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName))
                {
                    if (stream != null)
                    {
                        byte[] data = new byte[stream.Length];
                        stream.Read(data, 0, data.Length);
                        IntPtr ptr = Marshal.AllocCoTaskMem(data.Length);
                        Marshal.Copy(data, 0, ptr, data.Length);
                        int before = _pfc.Families.Length;
                        _pfc.AddMemoryFont(ptr, data.Length);
                        if (_pfc.Families.Length > before)
                            return _pfc.Families[_pfc.Families.Length - 1];
                    }
                }
            }
            catch { }

            try
            {
                if (File.Exists(filePath))
                {
                    int before = _pfc.Families.Length;
                    _pfc.AddFontFile(filePath);
                    if (_pfc.Families.Length > before)
                        return _pfc.Families[_pfc.Families.Length - 1];
                }
            }
            catch { }
            return null;
        }

        public static Font Sans(float size, FontStyle style = FontStyle.Regular)
        {
            Init();
            if (_sans != null && _sans.IsStyleAvailable(style)) return new Font(_sans, size, style);
            if (_sans != null && _sans.IsStyleAvailable(FontStyle.Regular)) return new Font(_sans, size, FontStyle.Regular);
            return new Font("Segoe UI", size, style);
        }

        public static Font SerifItalic(float size)
        {
            Init();
            if (_serifItalic != null)
            {
                if (_serifItalic.IsStyleAvailable(FontStyle.Italic)) return new Font(_serifItalic, size, FontStyle.Italic);
                if (_serifItalic.IsStyleAvailable(FontStyle.Regular)) return new Font(_serifItalic, size, FontStyle.Regular);
            }
            return new Font("Georgia", size, FontStyle.Italic);
        }

        public static Font Mono(float size, FontStyle style = FontStyle.Regular)
        {
            Init();
            if (_mono != null && _mono.IsStyleAvailable(style)) return new Font(_mono, size, style);
            if (_mono != null && _mono.IsStyleAvailable(FontStyle.Regular)) return new Font(_mono, size, FontStyle.Regular);
            return new Font("Consolas", size, style);
        }
    }

    public class RoundedPanel : Panel
    {
        public int CornerRadius { get; set; }
        public Color BorderColor { get; set; }
        public Color FillColor { get; set; }

        public RoundedPanel()
        {
            DoubleBuffered = true;
            CornerRadius = 12;
            BorderColor = Color.FromArgb(230, 228, 223);
            FillColor = Color.White;
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = CreateRoundRect(rect, CornerRadius))
            using (var brush = new SolidBrush(FillColor))
            using (var pen = new Pen(BorderColor, 1f))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(pen, path);
            }
        }

        public static GraphicsPath CreateRoundRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = Math.Max(2, radius * 2);
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class PillButton : Control
    {
        private bool _hover;
        public bool Filled { get; set; }
        public Color FillColor { get; set; }
        public Color HoverColor { get; set; }
        public Color OutlinedBgColor { get; set; }
        public Color OutlinedHoverColor { get; set; }
        public Color BorderColor { get; set; }
        public Color TextColor { get; set; }
        public Color FilledTextColor { get; set; }

        public PillButton()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(140, 34);
            Font = FontKit.Sans(9f, FontStyle.Bold);
            Filled = false;
            FillColor = Color.FromArgb(20, 20, 19);
            HoverColor = Color.FromArgb(44, 44, 42);
            OutlinedBgColor = Color.White;
            OutlinedHoverColor = Color.FromArgb(240, 239, 235);
            BorderColor = Color.FromArgb(30, 30, 28);
            TextColor = Color.FromArgb(25, 25, 24);
            FilledTextColor = Color.White;
        }

        public void ApplyTheme(ThemePalette t)
        {
            BackColor = (Parent is RoundedPanel) ? ((RoundedPanel)Parent).FillColor : (Parent != null ? Parent.BackColor : t.CardBg);
            FillColor = t.FilledBtnBg;
            HoverColor = t.FilledBtnHover;
            FilledTextColor = t.FilledBtnText;
            OutlinedBgColor = t.OutlinedBtnBg;
            OutlinedHoverColor = t.OutlinedBtnHover;
            BorderColor = t.Hairline;
            if (TextColor != Color.Firebrick && TextColor != Color.IndianRed)
                TextColor = t.InkPrimary;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            var rect = new Rectangle(1, 1, Width - 3, Height - 3);
            int rad = (Height - 3) / 2;
            using (var path = RoundedPanel.CreateRoundRect(rect, rad))
            {
                if (Filled)
                {
                    using (var br = new SolidBrush(_hover ? HoverColor : FillColor))
                        g.FillPath(br, path);
                }
                else
                {
                    using (var br = new SolidBrush(_hover ? OutlinedHoverColor : OutlinedBgColor))
                        g.FillPath(br, path);
                    using (var pen = new Pen(BorderColor, 1.1f))
                        g.DrawPath(pen, path);
                }
            }

            Color fg = Filled ? FilledTextColor : TextColor;
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var br = new SolidBrush(fg))
                g.DrawString(Text, Font, br, new RectangleF(0, 0, Width, Height), sf);
        }
    }

    public class SidebarButton : Control
    {
        private bool _active;
        private bool _hover;
        public string IndexLabel { get; set; }
        public Color ActiveBg { get; set; }
        public Color HoverBg { get; set; }
        public Color ActiveTextColor { get; set; }
        public Color InactiveTextColor { get; set; }
        public Color MutedNumColor { get; set; }

        public bool Active
        {
            get { return _active; }
            set { _active = value; Invalidate(); }
        }

        public SidebarButton()
        {
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            Size = new Size(184, 36);
            Font = FontKit.Sans(9.2f, FontStyle.Regular);
            IndexLabel = "01";
            ActiveBg = Color.FromArgb(232, 230, 224);
            HoverBg = Color.FromArgb(238, 236, 231);
            ActiveTextColor = Color.FromArgb(20, 20, 19);
            InactiveTextColor = Color.FromArgb(95, 93, 88);
            MutedNumColor = Color.FromArgb(148, 146, 140);
        }

        public void ApplyTheme(ThemePalette t)
        {
            ActiveBg = t.NavActiveBg;
            HoverBg = t.NavHoverBg;
            ActiveTextColor = t.InkPrimary;
            InactiveTextColor = t.InkBody;
            MutedNumColor = t.InkMuted;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            if (_active || _hover)
            {
                Color bg = _active ? ActiveBg : HoverBg;
                using (var path = RoundedPanel.CreateRoundRect(new Rectangle(2, 1, Width - 5, Height - 3), 7))
                using (var br = new SolidBrush(bg))
                    g.FillPath(br, path);
            }

            Color numCol = _active ? ActiveTextColor : MutedNumColor;
            Color txtCol = _active ? ActiveTextColor : InactiveTextColor;
            using (var mf = FontKit.Mono(8f, FontStyle.Regular))
            using (var tf = FontKit.Sans(9.2f, _active ? FontStyle.Bold : FontStyle.Regular))
            using (var nBr = new SolidBrush(numCol))
            using (var tBr = new SolidBrush(txtCol))
            {
                g.DrawString(IndexLabel, mf, nBr, 12, 11);
                g.DrawString(Text, tf, tBr, 38, 9);
            }
        }
    }

    public class ModernSlider : Control
    {
        private int _min = 0;
        private int _max = 100;
        private int _val = 50;
        private bool _dragging = false;

        public Color AccentColor { get; set; }
        public Color TrackBgColor { get; set; }
        public Color ThumbFillColor { get; set; }
        public event EventHandler ValueChanged;

        public int Minimum { get { return _min; } set { _min = value; Invalidate(); } }
        public int Maximum { get { return _max; } set { _max = Math.Max(_min + 1, value); Invalidate(); } }
        public int Value
        {
            get { return _val; }
            set
            {
                int clamped = Math.Max(_min, Math.Min(_max, value));
                if (clamped != _val)
                {
                    _val = clamped;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public ModernSlider()
        {
            DoubleBuffered = true;
            Height = 24;
            Cursor = Cursors.Hand;
            AccentColor = Color.FromArgb(20, 20, 19);
            TrackBgColor = Color.FromArgb(228, 226, 220);
            ThumbFillColor = Color.White;
        }

        public void ApplyTheme(ThemePalette t)
        {
            AccentColor = t.Accent;
            TrackBgColor = t.SliderTrackBg;
            ThumbFillColor = t.CardBg;
            Invalidate();
        }

        private void UpdateFromX(int x)
        {
            int pad = 9;
            double ratio = Math.Max(0.0, Math.Min(1.0, (double)(x - pad) / Math.Max(1, Width - pad * 2)));
            Value = _min + (int)Math.Round(ratio * (_max - _min));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _dragging = true; UpdateFromX(e.X); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging) UpdateFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int pad = 9;
            int trackY = Height / 2 - 2;
            int trackW = Width - pad * 2;
            double ratio = (double)(_val - _min) / Math.Max(1, _max - _min);
            int fillW = (int)Math.Round(trackW * ratio);

            using (var bg = new SolidBrush(TrackBgColor))
            using (var bgPath = RoundedPanel.CreateRoundRect(new Rectangle(pad, trackY, trackW, 4), 2))
                g.FillPath(bg, bgPath);

            if (fillW > 2)
            {
                using (var fg = new SolidBrush(AccentColor))
                using (var fgPath = RoundedPanel.CreateRoundRect(new Rectangle(pad, trackY, fillW, 4), 2))
                    g.FillPath(fg, fgPath);
            }

            int thumbX = pad + fillW;
            using (var thumb = new SolidBrush(ThumbFillColor))
            using (var border = new Pen(AccentColor, 2f))
            {
                g.FillEllipse(thumb, thumbX - 6, Height / 2 - 6, 12, 12);
                g.DrawEllipse(border, thumbX - 6, Height / 2 - 6, 12, 12);
            }
        }
    }

    public class ColorWheelControl : Control
    {
        private Bitmap _wheelBmp;
        private double _hue = 190;
        private double _sat = 1.0;
        private bool _dragging = false;

        public event EventHandler ColorChanged;

        public Color SelectedColor
        {
            get { return ColorUtils.FromHsv(_hue, _sat, 1.0); }
            set
            {
                double h, s, v;
                ColorUtils.ToHsv(value, out h, out s, out v);
                _hue = h;
                _sat = s;
                Invalidate();
            }
        }

        public ColorWheelControl()
        {
            DoubleBuffered = true;
            Size = new Size(164, 164);
            Cursor = Cursors.Cross;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            BuildWheelBitmap();
        }

        private void BuildWheelBitmap()
        {
            if (_wheelBmp != null) { _wheelBmp.Dispose(); _wheelBmp = null; }
            int size = Math.Min(Width, Height);
            if (size < 20) return;

            _wheelBmp = new Bitmap(size, size);
            double cx = size / 2.0;
            double cy = size / 2.0;
            double radius = size / 2.0 - 5;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    double dx = x - cx;
                    double dy = y - cy;
                    double dist = Math.Sqrt(dx * dx + dy * dy);
                    if (dist <= radius)
                    {
                        double angle = Math.Atan2(dy, dx) * 180.0 / Math.PI;
                        if (angle < 0) angle += 360.0;
                        double sat = dist / radius;
                        Color c = ColorUtils.FromHsv(angle, sat, 1.0);
                        int alpha = dist > radius - 1.5 ? (int)Math.Max(0, (radius - dist) / 1.5 * 255) : 255;
                        _wheelBmp.SetPixel(x, y, Color.FromArgb(alpha, c));
                    }
                    else _wheelBmp.SetPixel(x, y, Color.Transparent);
                }
            }
        }

        private void PickAt(int x, int y)
        {
            int size = Math.Min(Width, Height);
            double cx = size / 2.0;
            double cy = size / 2.0;
            double radius = size / 2.0 - 5;
            double dx = x - cx;
            double dy = y - cy;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            double angle = Math.Atan2(dy, dx) * 180.0 / Math.PI;
            if (angle < 0) angle += 360.0;
            _hue = angle;
            _sat = Math.Min(1.0, dist / Math.Max(1.0, radius));
            Invalidate();
            if (ColorChanged != null) ColorChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _dragging = true; PickAt(e.X, e.Y); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging) PickAt(e.X, e.Y);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_wheelBmp == null) BuildWheelBitmap();
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_wheelBmp != null) g.DrawImage(_wheelBmp, 0, 0);

            int size = Math.Min(Width, Height);
            double cx = size / 2.0;
            double cy = size / 2.0;
            double radius = size / 2.0 - 5;
            double rad = _hue * Math.PI / 180.0;
            float px = (float)(cx + Math.Cos(rad) * _sat * radius);
            float py = (float)(cy + Math.Sin(rad) * _sat * radius);

            using (var outer = new Pen(Color.White, 2.5f))
            using (var inner = new Pen(Color.FromArgb(20, 20, 19), 1.4f))
            {
                g.DrawEllipse(outer, px - 6, py - 6, 12, 12);
                g.DrawEllipse(inner, px - 7.5f, py - 7.5f, 15, 15);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _wheelBmp != null) { _wheelBmp.Dispose(); _wheelBmp = null; }
            base.Dispose(disposing);
        }
    }

    // Minimalist glowing GamePower Force RGB preview on matte obsidian surface
    public class GamepadPreviewControl : Control
    {
        private Color _glowColor = Color.FromArgb(0, 212, 255);
        private int _brightness = 100;
        private string _statusBadge = "SOLID";

        public GamepadPreviewControl()
        {
            DoubleBuffered = true;
            Size = new Size(340, 188);
            BackColor = Color.FromArgb(20, 20, 19);
        }

        public void SetLiveColor(Color c, int brightnessPct, string badge)
        {
            _glowColor = c;
            _brightness = Math.Max(0, Math.Min(100, brightnessPct));
            _statusBadge = badge ?? "";
            Invalidate();
        }

        private Color Scale(Color c)
        {
            double s = _brightness / 100.0;
            return Color.FromArgb((int)(c.R * s), (int)(c.G * s), (int)(c.B * s));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color c = Scale(_glowColor);
            float cx = Width / 2f;
            float cy = Height / 2f - 2f;

            // Soft radial glow behind gamepad
            using (var ambPath = new GraphicsPath())
            {
                ambPath.AddEllipse(cx - 125, cy - 68, 250, 136);
                using (var pgb = new PathGradientBrush(ambPath))
                {
                    pgb.CenterColor = Color.FromArgb(65, c);
                    pgb.SurroundColors = new[] { Color.Transparent };
                    g.FillPath(pgb, ambPath);
                }
            }

            // Minimalist silhouette
            using (var body = new GraphicsPath())
            {
                body.AddBezier(cx - 58, cy - 52, cx - 18, cy - 60, cx + 18, cy - 60, cx + 58, cy - 52);
                body.AddBezier(cx + 58, cy - 52, cx + 98, cy - 45, cx + 115, cy + 5, cx + 106, cy + 50);
                body.AddBezier(cx + 106, cy + 50, cx + 98, cy + 76, cx + 70, cy + 76, cx + 58, cy + 50);
                body.AddBezier(cx + 58, cy + 50, cx + 42, cy + 28, cx - 42, cy + 28, cx - 58, cy + 50);
                body.AddBezier(cx - 58, cy + 50, cx - 70, cy + 76, cx - 98, cy + 76, cx - 106, cy + 50);
                body.AddBezier(cx - 106, cy + 50, cx - 115, cy + 5, cx - 98, cy - 45, cx - 58, cy - 52);
                body.CloseFigure();

                using (var bodyBr = new SolidBrush(Color.FromArgb(30, 30, 29)))
                using (var bodyPen = new Pen(Color.FromArgb(62, 62, 60), 1.3f))
                {
                    g.FillPath(bodyBr, body);
                    g.DrawPath(bodyPen, body);
                }
            }

            // Side RGB strips
            DrawGlowArc(g, cx - 98, cy - 16, 28, 64, 145, 70, c);
            DrawGlowArc(g, cx + 70, cy - 16, 28, 64, -35, 70, c);

            // Joysticks + RGB rings
            DrawGlowingStick(g, cx - 56, cy - 14, 18, c);
            DrawGlowingStick(g, cx + 30, cy + 10, 18, c);

            // Center Home ring
            DrawGlowingRing(g, cx, cy - 23, 9.5f, c);

            // D-pad & ABXY minimalist dots
            using (var dp = new SolidBrush(Color.FromArgb(54, 54, 52)))
            {
                g.FillRectangle(dp, cx - 35, cy + 4, 8, 22);
                g.FillRectangle(dp, cx - 42, cy + 11, 22, 8);
                g.FillEllipse(dp, cx + 54, cy - 31, 10, 10);
                g.FillEllipse(dp, cx + 67, cy - 19, 10, 10);
                g.FillEllipse(dp, cx + 54, cy - 7, 10, 10);
                g.FillEllipse(dp, cx + 41, cy - 19, 10, 10);
            }

            if (!string.IsNullOrEmpty(_statusBadge))
            {
                using (var f = FontKit.Mono(7.5f))
                using (var br = new SolidBrush(Color.FromArgb(148, 146, 140)))
                {
                    var sz = g.MeasureString(_statusBadge, f);
                    g.DrawString(_statusBadge, f, br, cx - sz.Width / 2f, Height - 19);
                }
            }
        }

        private void DrawGlowingStick(Graphics g, float x, float y, float r, Color c)
        {
            DrawGlowingRing(g, x, y, r, c);
            using (var cap = new SolidBrush(Color.FromArgb(24, 24, 23)))
                g.FillEllipse(cap, x - r + 4, y - r + 4, (r - 4) * 2, (r - 4) * 2);
        }

        private void DrawGlowingRing(Graphics g, float x, float y, float r, Color c)
        {
            using (var g1 = new Pen(Color.FromArgb(55, c), 6.5f))
                g.DrawEllipse(g1, x - r, y - r, r * 2, r * 2);
            using (var g2 = new Pen(Color.FromArgb(150, c), 3f))
                g.DrawEllipse(g2, x - r, y - r, r * 2, r * 2);
            using (var core = new Pen(c, 1.8f))
                g.DrawEllipse(core, x - r, y - r, r * 2, r * 2);
        }

        private void DrawGlowArc(Graphics g, float x, float y, float w, float h, float start, float sweep, Color c)
        {
            using (var g1 = new Pen(Color.FromArgb(65, c), 5.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(g1, x, y, w, h, start, sweep);
            using (var g2 = new Pen(c, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(g2, x, y, w, h, start, sweep);
        }
    }
}
