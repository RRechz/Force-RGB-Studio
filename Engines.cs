using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GamePowerRgbStudio
{
    public static class ColorUtils
    {
        public static Color ParseHex(string hex, Color fallback)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(hex)) return fallback;
                string c = hex.Trim().TrimStart('#');
                if (c.Length == 6)
                {
                    int r = Convert.ToInt32(c.Substring(0, 2), 16);
                    int g = Convert.ToInt32(c.Substring(2, 2), 16);
                    int b = Convert.ToInt32(c.Substring(4, 2), 16);
                    return Color.FromArgb(r, g, b);
                }
            }
            catch { }
            return fallback;
        }

        public static string ToHex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static Color Lerp(Color a, Color b, double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color FromHsv(double hue, double sat, double val)
        {
            hue = ((hue % 360.0) + 360.0) % 360.0;
            sat = Math.Max(0.0, Math.Min(1.0, sat));
            val = Math.Max(0.0, Math.Min(1.0, val));
            double c = val * sat;
            double x = c * (1.0 - Math.Abs((hue / 60.0) % 2.0 - 1.0));
            double m = val - c;
            double r = 0, g = 0, b = 0;
            if (hue < 60) { r = c; g = x; b = 0; }
            else if (hue < 120) { r = x; g = c; b = 0; }
            else if (hue < 180) { r = 0; g = c; b = x; }
            else if (hue < 240) { r = 0; g = x; b = c; }
            else if (hue < 300) { r = x; g = 0; b = c; }
            else { r = c; g = 0; b = x; }
            return Color.FromArgb(
                (int)Math.Round((r + m) * 255),
                (int)Math.Round((g + m) * 255),
                (int)Math.Round((b + m) * 255));
        }

        public static void ToHsv(Color color, out double hue, out double sat, out double val)
        {
            double r = color.R / 255.0;
            double g = color.G / 255.0;
            double b = color.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double delta = max - min;

            hue = 0;
            if (delta > 0.0001)
            {
                if (max == r) hue = 60.0 * (((g - b) / delta) % 6.0);
                else if (max == g) hue = 60.0 * (((b - r) / delta) + 2.0);
                else hue = 60.0 * (((r - g) / delta) + 4.0);
                if (hue < 0) hue += 360.0;
            }
            sat = max <= 0.0001 ? 0 : delta / max;
            val = max;
        }
    }

    // Ultra-lightweight Ambilight using native StretchBlt into a tiny 24x14 buffer (~1 KB RAM, <0.1% CPU)
    public class AmbilightEngine : IDisposable
    {
        private const int SW = 24;
        private const int SH = 14;
        private const int SRCCOPY = 0x00CC0020;
        private const int HALFTONE = 4;

        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] private static extern int SetStretchBltMode(IntPtr hdc, int mode);
        [DllImport("gdi32.dll")] private static extern bool StretchBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest, IntPtr hdcSrc, int xSrc, int ySrc, int wSrc, int hSrc, int rop);

        private Bitmap _tinyBmp;
        private double _emaR = 0, _emaG = 180, _emaB = 255;
        private bool _hasSample = false;

        public Color Sample(string region, int smoothingPct)
        {
            IntPtr screenDc = IntPtr.Zero;
            try
            {
                if (_tinyBmp == null) _tinyBmp = new Bitmap(SW, SH, PixelFormat.Format24bppRgb);
                Rectangle bounds = Screen.PrimaryScreen.Bounds;
                Rectangle roi = bounds;
                if (region == "Center")
                    roi = new Rectangle(bounds.X + bounds.Width / 4, bounds.Y + bounds.Height / 4, bounds.Width / 2, bounds.Height / 2);
                else if (region == "Top")
                    roi = new Rectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height / 3);
                else if (region == "Bottom")
                    roi = new Rectangle(bounds.X, bounds.Y + (bounds.Height * 2) / 3, bounds.Width, bounds.Height / 3);

                screenDc = GetDC(IntPtr.Zero);
                using (var g = Graphics.FromImage(_tinyBmp))
                {
                    IntPtr destDc = g.GetHdc();
                    try
                    {
                        SetStretchBltMode(destDc, HALFTONE);
                        StretchBlt(destDc, 0, 0, SW, SH, screenDc, roi.X, roi.Y, roi.Width, roi.Height, SRCCOPY);
                    }
                    finally { g.ReleaseHdc(destDc); }
                }
                ReleaseDC(IntPtr.Zero, screenDc);
                screenDc = IntPtr.Zero;

                double rSum = 0, gSum = 0, bSum = 0, wSum = 0;
                for (int y = 0; y < SH; y++)
                {
                    for (int x = 0; x < SW; x++)
                    {
                        Color p = _tinyBmp.GetPixel(x, y);
                        int max = Math.Max(p.R, Math.Max(p.G, p.B));
                        int min = Math.Min(p.R, Math.Min(p.G, p.B));
                        double sat = max == 0 ? 0 : (double)(max - min) / max;
                        double w = 0.2 + sat * sat * 3.5;
                        rSum += p.R * w; gSum += p.G * w; bSum += p.B * w; wSum += w;
                    }
                }

                double rawR = wSum > 0 ? rSum / wSum : 0;
                double rawG = wSum > 0 ? gSum / wSum : 180;
                double rawB = wSum > 0 ? bSum / wSum : 255;

                double mx = Math.Max(rawR, Math.Max(rawG, rawB));
                if (mx > 22 && mx < 235)
                {
                    double boost = 235.0 / mx;
                    rawR = Math.Min(255, rawR * boost);
                    rawG = Math.Min(255, rawG * boost);
                    rawB = Math.Min(255, rawB * boost);
                }

                double smooth = Math.Max(0, Math.Min(90, smoothingPct)) / 100.0;
                double alpha = 1.0 - smooth;
                if (!_hasSample) { _emaR = rawR; _emaG = rawG; _emaB = rawB; _hasSample = true; }
                else
                {
                    _emaR = _emaR * (1.0 - alpha) + rawR * alpha;
                    _emaG = _emaG * (1.0 - alpha) + rawG * alpha;
                    _emaB = _emaB * (1.0 - alpha) + rawB * alpha;
                }

                return Color.FromArgb(
                    Math.Min(255, Math.Max(0, (int)Math.Round(_emaR))),
                    Math.Min(255, Math.Max(0, (int)Math.Round(_emaG))),
                    Math.Min(255, Math.Max(0, (int)Math.Round(_emaB))));
            }
            catch { return Color.FromArgb(0, 180, 255); }
            finally { if (screenDc != IntPtr.Zero) ReleaseDC(IntPtr.Zero, screenDc); }
        }

        public void ReleaseBuffer()
        {
            if (_tinyBmp != null) { _tinyBmp.Dispose(); _tinyBmp = null; }
            _hasSample = false;
        }

        public void Dispose() { ReleaseBuffer(); }
    }

    // Lazy zero-overhead Windows CoreAudio peak meter (only initialized when Audio mode is active!)
    public class SystemAudioMeter : IDisposable
    {
        private IAudioMeterInformation _meter;
        private IMMDevice _device;
        private IMMDeviceEnumerator _enumerator;

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorCom { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int NotImpl1();
            [PreserveSig]
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioMeterInformation
        {
            [PreserveSig]
            int GetPeakValue(out float pfPeak);
        }

        private void EnsureInit()
        {
            if (_meter != null) return;
            try
            {
                _enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorCom());
                if (_enumerator.GetDefaultAudioEndpoint(0, 1, out _device) == 0 && _device != null)
                {
                    Guid iid = new Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064");
                    object obj;
                    if (_device.Activate(ref iid, 23, IntPtr.Zero, out obj) == 0)
                        _meter = obj as IAudioMeterInformation;
                }
            }
            catch { _meter = null; }
        }

        public float GetPeak()
        {
            try
            {
                EnsureInit();
                if (_meter == null) return 0f;
                float peak;
                if (_meter.GetPeakValue(out peak) == 0)
                    return Math.Max(0f, Math.Min(1f, peak));
            }
            catch { Dispose(); }
            return 0f;
        }

        public void Dispose()
        {
            try { if (_meter != null) Marshal.ReleaseComObject(_meter); } catch { }
            try { if (_device != null) Marshal.ReleaseComObject(_device); } catch { }
            try { if (_enumerator != null) Marshal.ReleaseComObject(_enumerator); } catch { }
            _meter = null; _device = null; _enumerator = null;
        }
    }

    // Lazy CPU Load Monitor (zero startup cost — only initialized if CpuLoad mode is selected!)
    public class SystemLoadMonitor : IDisposable
    {
        private PerformanceCounter _cpuCounter;
        private double _emaCpu = 15.0;

        private void EnsureInit()
        {
            if (_cpuCounter != null) return;
            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                _cpuCounter.NextValue();
            }
            catch { _cpuCounter = null; }
        }

        public double GetCpuPercent()
        {
            try
            {
                EnsureInit();
                if (_cpuCounter != null)
                {
                    double v = _cpuCounter.NextValue();
                    _emaCpu = _emaCpu * 0.65 + v * 0.35;
                    return Math.Max(0, Math.Min(100, _emaCpu));
                }
            }
            catch { }
            return _emaCpu;
        }

        public Color GetLoadColor()
        {
            double pct = GetCpuPercent();
            if (pct < 40.0)
                return ColorUtils.Lerp(Color.FromArgb(0, 220, 255), Color.FromArgb(0, 255, 110), pct / 40.0);
            if (pct < 75.0)
                return ColorUtils.Lerp(Color.FromArgb(0, 255, 110), Color.FromArgb(255, 150, 0), (pct - 40.0) / 35.0);
            return ColorUtils.Lerp(Color.FromArgb(255, 150, 0), Color.FromArgb(255, 20, 20), (pct - 75.0) / 25.0);
        }

        public void Dispose()
        {
            try { if (_cpuCounter != null) { _cpuCounter.Dispose(); _cpuCounter = null; } } catch { }
        }
    }

    public static class NativeHotkeys
    {
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_NOREPEAT = 0x4000;

        public const int HK_NEXT_PROFILE = 101;
        public const int HK_NEXT_MODE = 102;
        public const int HK_TOGGLE_OFF = 103;

        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr hIcon);
    }
}
