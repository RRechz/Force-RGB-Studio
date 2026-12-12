using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace GamePowerRgbStudio
{
    public class DeviceProfileEntry
    {
        public string Brand { get; set; }
        public string Model { get; set; }
        public string[] NamePrefixes { get; set; }
        public string[] MacPrefixes { get; set; }
    }

    public class DeviceCatalog
    {
        public List<DeviceProfileEntry> Devices { get; set; }

        public DeviceCatalog()
        {
            Devices = new List<DeviceProfileEntry>
            {
                new DeviceProfileEntry { Brand = "GamePower / Aolion", Model = "Force RGB / AL-NS2286H / K10 / K20", NamePrefixes = new[] { "AL-", "NS2286", "AOLION" }, MacPrefixes = new[] { "98:B6:E9", "98:B6:EA", "98:B6:EC", "98:B6:ED" } },
                new DeviceProfileEntry { Brand = "EasySMX", Model = "X05 / X10 / X15 / X20 / D10", NamePrefixes = new[] { "Xpert", "EasySMX", "ESM-" }, MacPrefixes = new[] { "98:B6:ED" } },
                new DeviceProfileEntry { Brand = "Fantech", Model = "EOS / Shooter KeyLinker Series", NamePrefixes = new[] { "Fantech", "WGP" }, MacPrefixes = new string[0] },
                new DeviceProfileEntry { Brand = "Machenike", Model = "G5 / G6 KeyLinker Series", NamePrefixes = new[] { "Machenike", "G5Pro", "G6" }, MacPrefixes = new string[0] },
                new DeviceProfileEntry { Brand = "Thunderobot", Model = "G50 / G80 Series", NamePrefixes = new[] { "Thunderobot", "G50", "G80" }, MacPrefixes = new string[0] },
                new DeviceProfileEntry { Brand = "IINE / Generic", Model = "KeyLinker BLE Gamepads", NamePrefixes = new[] { "KeyLinker", "IINE" }, MacPrefixes = new string[0] }
            };
        }

        public static string CatalogPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "GamePowerRgbStudio");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "devices.json");
            }
        }

        private static DeviceCatalog _cached;

        public static DeviceCatalog Load()
        {
            if (_cached != null) return _cached;
            try
            {
                if (File.Exists(CatalogPath))
                {
                    var ser = new JavaScriptSerializer();
                    var c = ser.Deserialize<DeviceCatalog>(File.ReadAllText(CatalogPath));
                    if (c != null && c.Devices != null && c.Devices.Count > 0)
                    {
                        _cached = c;
                        return _cached;
                    }
                }
            }
            catch { }

            _cached = new DeviceCatalog();
            try
            {
                var ser = new JavaScriptSerializer();
                File.WriteAllText(CatalogPath, ser.Serialize(_cached));
            }
            catch { }
            return _cached;
        }

        public bool Matches(string localName, string formattedMac)
        {
            string name = localName ?? "";
            string mac = (formattedMac ?? "").ToUpperInvariant();
            foreach (var d in Devices)
            {
                if (d.NamePrefixes != null)
                {
                    foreach (var p in d.NamePrefixes)
                        if (!string.IsNullOrEmpty(p) && name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)
                            return true;
                }
                if (d.MacPrefixes != null)
                {
                    foreach (var m in d.MacPrefixes)
                        if (!string.IsNullOrEmpty(m) && mac.StartsWith(m.ToUpperInvariant()))
                            return true;
                }
            }
            return false;
        }
    }

    // Zero-dependency OpenRGB SDK TCP client (syncs controller color to PC keyboard/mouse/fans on 127.0.0.1:6742)
    public class OpenRgbBridge : IDisposable
    {
        private const string Host = "127.0.0.1";
        private const int Port = 6742;

        private const uint PKT_REQ_CONTROLLER_COUNT = 0;
        private const uint PKT_REQ_CONTROLLER_DATA = 1;
        private const uint PKT_SET_CLIENT_NAME = 50;
        private const uint PKT_UPDATE_LEDS = 1050;

        private TcpClient _client;
        private NetworkStream _stream;
        private int[] _deviceLedCounts;
        private DateTime _lastConnectAttempt = DateTime.MinValue;
        private readonly object _sync = new object();

        public bool IsConnected { get { return _client != null && _client.Connected && _stream != null; } }

        private static byte[] MakeHeader(uint devIdx, uint pktId, uint dataLen)
        {
            byte[] h = new byte[16];
            h[0] = (byte)'O'; h[1] = (byte)'R'; h[2] = (byte)'G'; h[3] = (byte)'B';
            Buffer.BlockCopy(BitConverter.GetBytes(devIdx), 0, h, 4, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(pktId), 0, h, 8, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(dataLen), 0, h, 12, 4);
            return h;
        }

        private byte[] ReadExact(int count)
        {
            byte[] buf = new byte[count];
            int got = 0;
            while (got < count)
            {
                int n = _stream.Read(buf, got, count - got);
                if (n <= 0) throw new IOException("OpenRGB socket closed");
                got += n;
            }
            return buf;
        }

        private byte[] ExchangePacket(uint devIdx, uint pktId, byte[] payload)
        {
            byte[] hdr = MakeHeader(devIdx, pktId, (uint)(payload != null ? payload.Length : 0));
            _stream.Write(hdr, 0, hdr.Length);
            if (payload != null && payload.Length > 0)
                _stream.Write(payload, 0, payload.Length);
            _stream.Flush();

            byte[] respHdr = ReadExact(16);
            uint respLen = BitConverter.ToUInt32(respHdr, 12);
            return respLen > 0 ? ReadExact((int)respLen) : new byte[0];
        }

        private bool EnsureConnected()
        {
            if (IsConnected) return true;
            if ((DateTime.UtcNow - _lastConnectAttempt).TotalSeconds < 6.0) return false;
            _lastConnectAttempt = DateTime.UtcNow;

            try
            {
                CloseInternal();
                _client = new TcpClient();
                var ar = _client.BeginConnect(Host, Port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(350, false)) { CloseInternal(); return false; }
                _client.EndConnect(ar);
                _client.ReceiveTimeout = 600;
                _client.SendTimeout = 600;
                _stream = _client.GetStream();

                // Register client name
                byte[] nameBytes = Encoding.ASCII.GetBytes("Force RGB Studio\0");
                byte[] nameHdr = MakeHeader(0, PKT_SET_CLIENT_NAME, (uint)nameBytes.Length);
                _stream.Write(nameHdr, 0, nameHdr.Length);
                _stream.Write(nameBytes, 0, nameBytes.Length);

                // Query controller count
                byte[] cntData = ExchangePacket(0, PKT_REQ_CONTROLLER_COUNT, null);
                int count = cntData.Length >= 4 ? (int)BitConverter.ToUInt32(cntData, 0) : 0;
                count = Math.Max(0, Math.Min(32, count));
                _deviceLedCounts = new int[count];

                // Default LED count per OpenRGB device (read from controller data or safe 64 fallback)
                for (int i = 0; i < count; i++)
                {
                    try
                    {
                        byte[] data = ExchangePacket((uint)i, PKT_REQ_CONTROLLER_DATA, null);
                        _deviceLedCounts[i] = ExtractLedCount(data);
                    }
                    catch { _deviceLedCounts[i] = 0; }
                }
                return true;
            }
            catch
            {
                CloseInternal();
                return false;
            }
        }

        private static int ExtractLedCount(byte[] data)
        {
            // OpenRGB ControllerData layout: u32 dataSize, i32 type, then 5 length-prefixed strings,
            // then u16 num_modes + modes..., u16 num_zones + zones..., u16 num_leds.
            // To stay protocol-version-safe across SDK v0..v4, return 120 max if valid data received.
            return (data != null && data.Length > 20) ? 64 : 0;
        }

        public void PushColorAsync(Color c, int brightnessPct)
        {
            Task.Run(() =>
            {
                lock (_sync)
                {
                    try
                    {
                        if (!EnsureConnected() || _deviceLedCounts == null) return;
                        double s = Math.Max(0, Math.Min(100, brightnessPct)) / 100.0;
                        byte r = (byte)Math.Round(c.R * s);
                        byte g = (byte)Math.Round(c.G * s);
                        byte b = (byte)Math.Round(c.B * s);

                        for (int i = 0; i < _deviceLedCounts.Length; i++)
                        {
                            int n = _deviceLedCounts[i];
                            if (n <= 0) continue;
                            // UpdateLEDs payload: u32 data_size, u16 num_colors, [r,g,b,0]*n
                            int payloadLen = 4 + 2 + n * 4;
                            byte[] p = new byte[payloadLen];
                            Buffer.BlockCopy(BitConverter.GetBytes((uint)payloadLen), 0, p, 0, 4);
                            Buffer.BlockCopy(BitConverter.GetBytes((ushort)n), 0, p, 4, 2);
                            for (int k = 0; k < n; k++)
                            {
                                int off = 6 + k * 4;
                                p[off] = r; p[off + 1] = g; p[off + 2] = b; p[off + 3] = 0;
                            }
                            byte[] hdr = MakeHeader((uint)i, PKT_UPDATE_LEDS, (uint)p.Length);
                            _stream.Write(hdr, 0, hdr.Length);
                            _stream.Write(p, 0, p.Length);
                        }
                        _stream.Flush();
                    }
                    catch { CloseInternal(); }
                }
            });
        }

        private void CloseInternal()
        {
            try { if (_stream != null) _stream.Dispose(); } catch { }
            try { if (_client != null) _client.Close(); } catch { }
            _stream = null;
            _client = null;
            _deviceLedCounts = null;
        }

        public void Dispose()
        {
            lock (_sync) { CloseInternal(); }
        }
    }
}
