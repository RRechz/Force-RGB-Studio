using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace GamePowerRgbStudio
{
    public class DeviceFirmwareInfo
    {
        public string DeviceName;
        public string VidHex;
        public string PidHex;
        public string VersionCode;
        public string RawHex;

        public string Summary
        {
            get
            {
                return string.Format("FW {0}  (VID {1} · PID {2})", VersionCode ?? "—", VidHex ?? "—", PidHex ?? "—");
            }
        }
    }

    public class KeyLinkerBle : IDisposable
    {
        public static readonly Guid SVC_UUID = new Guid("d7f010e0-660d-46e9-96c3-19c4148bdab5");
        public static readonly Guid WRITE_UUID = new Guid("d7f010e1-660d-46e9-96c3-19c4148bdab5");
        public static readonly Guid NOTIFY_UUID = new Guid("d7f010e2-660d-46e9-96c3-19c4148bdab5");
        public static readonly Guid BATTERY_SVC_UUID = new Guid("0000180f-0000-1000-8000-00805f9b34fb");
        public static readonly Guid BATTERY_CHAR_UUID = new Guid("00002a19-0000-1000-8000-00805f9b34fb");

        public static readonly byte[] FACTORY_LIGHTING_24 = new byte[] {
            0xFF, 0x00, 0x00, 0x00, 0x00, 0x20,
            0x00, 0xFF, 0x00, 0x10, 0x80, 0x40,
            0x00, 0x00, 0xFF, 0x40, 0x80, 0x80,
            0x80, 0x80, 0x80, 0xA0, 0x80, 0xFF
        };

        private static readonly byte[] SEND_DATA_KEY = new byte[] {
            51, 99, 157, 121, 242, 219, 162, 26, 170, 33, 139, 232, 116, 211, 88
        };

        private static readonly byte[] SERIAL_KEY = new byte[] {
            161, 82, 213, 163, 245, 137, 246, 143, 240, 157, 72, 147, 234, 52, 49, 186, 195, 77, 198, 235,
            73, 96, 216, 163, 218, 42, 83, 141, 244, 97, 24, 191, 174, 215, 111, 81, 228, 160, 217, 146
        };

        private static readonly byte[] CRC_TABLE = BuildCrcTable();

        private readonly SemaphoreSlim _ioLock = new SemaphoreSlim(1, 1);
        private BluetoothLEDevice _device;
        private GattDeviceService _service;
        private GattCharacteristic _writeChar;
        private GattCharacteristic _notifyChar;
        private readonly ConcurrentQueue<byte[]> _rxQueue = new ConcurrentQueue<byte[]>();
        private readonly AutoResetEvent _rxSignal = new AutoResetEvent(false);

        private byte _serialCtr = 0;
        private byte _nonceCtr = 0x5A;
        private byte[] _baseline24;
        private byte[] _motorBaseline;
        private byte[] _stickBaseline;

        public ulong ConnectedAddress { get; private set; }
        public string DeviceName { get; private set; }
        public bool IsConnected { get { return _device != null && _writeChar != null && _notifyChar != null; } }
        public byte[] Baseline24 { get { return _baseline24; } }
        public DeviceFirmwareInfo LastFirmwareInfo { get; private set; }

        private static byte[] BuildCrcTable()
        {
            var table = new byte[256];
            for (int v = 0; v < 256; v++)
            {
                byte crc = (byte)v;
                for (int b = 0; b < 8; b++)
                {
                    if ((crc & 1) != 0) crc = (byte)((crc >> 1) ^ 0xEB);
                    else crc = (byte)(crc >> 1);
                }
                table[v] = crc;
            }
            return table;
        }

        private static byte Crc8(byte[] data, int len)
        {
            byte crc = 0;
            for (int i = 0; i < len; i++) crc = CRC_TABLE[crc ^ data[i]];
            return crc;
        }

        private static byte[] Scramble(byte[] pkt)
        {
            int n = pkt.Length;
            byte[] o = new byte[n];
            byte b2 = pkt[2], b3 = pkt[3];
            byte sum = unchecked((byte)(b2 + b3));
            o[0] = (byte)(pkt[0] ^ unchecked((byte)(sum - 154)));
            o[1] = (byte)(pkt[1] ^ unchecked((byte)(sum + 155)));
            o[2] = (byte)(unchecked((byte)(b2 - 173)) ^ b3);
            o[3] = (byte)(unchecked((byte)(b3 + 191)) ^ 219);
            for (int i = 4; i < n - 1; i++)
                o[i] = (byte)(pkt[i] ^ unchecked((byte)(sum - SEND_DATA_KEY[i - 4])));
            o[n - 1] = pkt[n - 1];
            int off = (o[3] & 2) * 10;
            for (int i = 0; i < n; i++) o[i] ^= SERIAL_KEY[off + i];
            return o;
        }

        private static byte[] Unscramble(byte[] pkt)
        {
            int n = pkt.Length;
            int off = (((pkt[3] ^ SERIAL_KEY[3]) & 2) != 0) ? 20 : 0;
            byte[] o = new byte[n];
            for (int i = 0; i < n; i++) o[i] = (byte)(pkt[i] ^ SERIAL_KEY[off + i]);
            byte b3 = unchecked((byte)((o[3] ^ 219) - 191));
            o[3] = b3;
            byte b2 = unchecked((byte)((o[2] ^ b3) + 173));
            o[2] = b2;
            byte sum = unchecked((byte)(b2 + b3));
            o[1] ^= unchecked((byte)(sum + 155));
            o[0] ^= unchecked((byte)(sum - 154));
            for (int i = 4; i < n - 1; i++)
                o[i] ^= unchecked((byte)(sum - SEND_DATA_KEY[i - 4]));
            return o;
        }

        private static byte[] BuildPacket(byte opcode, byte[] payload, byte serial, byte? lenOverride, byte nonce)
        {
            int totalLen = payload.Length + 5;
            byte lenByte = lenOverride.HasValue ? lenOverride.Value : (byte)totalLen;
            byte[] body = new byte[totalLen];
            body[0] = opcode;
            body[1] = lenByte;
            body[2] = serial;
            body[3] = nonce;
            if (payload.Length > 0) Array.Copy(payload, 0, body, 4, payload.Length);
            body[totalLen - 1] = Crc8(body, totalLen - 1);
            return Scramble(body);
        }

        private static Task<T> Await<T>(IAsyncOperation<T> op)
        {
            var tcs = new TaskCompletionSource<T>();
            op.Completed = (info, status) =>
            {
                if (status == AsyncStatus.Completed) tcs.TrySetResult(info.GetResults());
                else if (status == AsyncStatus.Canceled) tcs.TrySetCanceled();
                else tcs.TrySetException(info.ErrorCode ?? new Exception("WinRT async error: " + status));
            };
            return tcs.Task;
        }

        public static string FormatMac(ulong addr)
        {
            return string.Format("{0:X2}:{1:X2}:{2:X2}:{3:X2}:{4:X2}:{5:X2}",
                (addr >> 40) & 0xFF, (addr >> 32) & 0xFF, (addr >> 24) & 0xFF,
                (addr >> 16) & 0xFF, (addr >> 8) & 0xFF, addr & 0xFF);
        }

        public static ulong ParseMac(string mac)
        {
            if (string.IsNullOrWhiteSpace(mac)) return 0;
            string clean = mac.Replace(":", "").Replace("-", "").Trim();
            ulong val;
            if (ulong.TryParse(clean, System.Globalization.NumberStyles.HexNumber, null, out val))
                return val;
            return 0;
        }

        public static Task<ulong> ScanForControllerAsync(int timeoutMs = 5000)
        {
            var tcs = new TaskCompletionSource<ulong>();
            var catalog = DeviceCatalog.Load();
            var watcher = new BluetoothLEAdvertisementWatcher();
            watcher.ScanningMode = BluetoothLEScanningMode.Active;
            int resolved = 0;

            watcher.Received += (w, e) =>
            {
                string name = e.Advertisement.LocalName ?? "";
                string mac = FormatMac(e.BluetoothAddress);
                if (catalog.Matches(name, mac) && Interlocked.Exchange(ref resolved, 1) == 0)
                {
                    try { watcher.Stop(); } catch { }
                    tcs.TrySetResult(e.BluetoothAddress);
                }
            };

            watcher.Stopped += (w, e) =>
            {
                if (Interlocked.Exchange(ref resolved, 1) == 0)
                    tcs.TrySetResult(0);
            };

            watcher.Start();
            Task.Delay(timeoutMs).ContinueWith(_ =>
            {
                if (Interlocked.Exchange(ref resolved, 1) == 0)
                {
                    try { watcher.Stop(); } catch { }
                    tcs.TrySetResult(0);
                }
            });

            return tcs.Task;
        }

        public static Task<List<Tuple<ulong, string>>> ScanAllControllersAsync(int timeoutMs = 4500)
        {
            var tcs = new TaskCompletionSource<List<Tuple<ulong, string>>>();
            var catalog = DeviceCatalog.Load();
            var found = new ConcurrentDictionary<ulong, string>();
            var watcher = new BluetoothLEAdvertisementWatcher();
            watcher.ScanningMode = BluetoothLEScanningMode.Active;
            int done = 0;

            watcher.Received += (w, e) =>
            {
                string name = e.Advertisement.LocalName ?? "";
                string mac = FormatMac(e.BluetoothAddress);
                if (catalog.Matches(name, mac))
                {
                    found.AddOrUpdate(e.BluetoothAddress,
                        string.IsNullOrEmpty(name) ? mac : name,
                        (k, old) => string.IsNullOrEmpty(name) ? old : name);
                }
            };

            watcher.Start();
            Task.Delay(timeoutMs).ContinueWith(_ =>
            {
                if (Interlocked.Exchange(ref done, 1) == 0)
                {
                    try { watcher.Stop(); } catch { }
                    var list = new List<Tuple<ulong, string>>();
                    foreach (var kv in found) list.Add(Tuple.Create(kv.Key, kv.Value));
                    tcs.TrySetResult(list);
                }
            });
            return tcs.Task;
        }

        public async Task<bool> ConnectAsync(ulong preferredAddress)
        {
            await _ioLock.WaitAsync();
            try
            {
                DisconnectInternal();
                ulong addr = preferredAddress;
                if (addr == 0) addr = await ScanForControllerAsync(5000);
                if (addr == 0) return false;

                bool ok = await TryOpenDeviceAsync(addr);
                if (!ok && preferredAddress != 0)
                {
                    ulong scanned = await ScanForControllerAsync(5000);
                    if (scanned != 0 && scanned != addr)
                        ok = await TryOpenDeviceAsync(scanned);
                }
                return ok;
            }
            finally
            {
                _ioLock.Release();
            }
        }

        private async Task<bool> TryOpenDeviceAsync(ulong addr)
        {
            try
            {
                var dev = await Await(BluetoothLEDevice.FromBluetoothAddressAsync(addr));
                if (dev == null) return false;

                var svcs = await Await(dev.GetGattServicesForUuidAsync(SVC_UUID, BluetoothCacheMode.Uncached));
                if (svcs.Status != GattCommunicationStatus.Success || svcs.Services.Count == 0)
                {
                    dev.Dispose();
                    return false;
                }

                var svc = svcs.Services[0];
                var wRes = await Await(svc.GetCharacteristicsForUuidAsync(WRITE_UUID, BluetoothCacheMode.Uncached));
                var nRes = await Await(svc.GetCharacteristicsForUuidAsync(NOTIFY_UUID, BluetoothCacheMode.Uncached));
                if (wRes.Status != GattCommunicationStatus.Success || wRes.Characteristics.Count == 0 ||
                    nRes.Status != GattCommunicationStatus.Success || nRes.Characteristics.Count == 0)
                {
                    svc.Dispose();
                    dev.Dispose();
                    return false;
                }

                _device = dev;
                _service = svc;
                _writeChar = wRes.Characteristics[0];
                _notifyChar = nRes.Characteristics[0];
                ConnectedAddress = addr;
                DeviceName = string.IsNullOrEmpty(dev.Name) ? "AL-NS2286H" : dev.Name;

                DrainRx();
                _notifyChar.ValueChanged += OnNotifyValueChanged;
                var cccd = await Await(_notifyChar.WriteClientCharacteristicConfigurationDescriptorAsync(
                    GattClientCharacteristicConfigurationDescriptorValue.Notify));
                if (cccd != GattCommunicationStatus.Success)
                {
                    DisconnectInternal();
                    return false;
                }

                try
                {
                    byte[] raw = await ReadRecordInternalAsync(0xB7, new byte[] { 0 });
                    if (raw != null && raw.Length == 25 && raw[0] == 24)
                    {
                        _baseline24 = new byte[24];
                        Array.Copy(raw, 1, _baseline24, 0, 24);
                    }
                }
                catch { }

                if (_baseline24 == null)
                    _baseline24 = (byte[])FACTORY_LIGHTING_24.Clone();

                return true;
            }
            catch
            {
                DisconnectInternal();
                return false;
            }
        }

        private void OnNotifyValueChanged(GattCharacteristic sender, GattValueChangedEventArgs args)
        {
            try
            {
                var r = DataReader.FromBuffer(args.CharacteristicValue);
                byte[] b = new byte[args.CharacteristicValue.Length];
                r.ReadBytes(b);
                _rxQueue.Enqueue(b);
                _rxSignal.Set();
            }
            catch { }
        }

        private void DrainRx()
        {
            byte[] dummy;
            while (_rxQueue.TryDequeue(out dummy)) { }
        }

        private async Task<byte[]> ExchangeInternalAsync(byte opcode, byte[] payload, byte? serOverride, byte? lenOverride, int timeoutMs = 2000)
        {
            if (_writeChar == null) throw new InvalidOperationException("Not connected");

            byte ser;
            if (serOverride.HasValue) ser = serOverride.Value;
            else { _serialCtr++; ser = _serialCtr; }

            _nonceCtr = unchecked((byte)(_nonceCtr * 37 + 11));
            byte[] pkt = BuildPacket(opcode, payload, ser, lenOverride, _nonceCtr);

            DrainRx();
            var writer = new DataWriter();
            writer.WriteBytes(pkt);
            var st = await Await(_writeChar.WriteValueAsync(writer.DetachBuffer(), GattWriteOption.WriteWithResponse));
            if (st != GattCommunicationStatus.Success)
                throw new Exception("BLE write failed: " + st);

            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline)
            {
                byte[] raw;
                while (_rxQueue.TryDequeue(out raw))
                {
                    if (raw.Length < 5) continue;
                    byte[] dec = Unscramble(raw);
                    byte calcCrc = Crc8(dec, dec.Length - 1);
                    if (calcCrc == dec[dec.Length - 1] && (dec[1] & 0x1F) == raw.Length && dec[0] == 0x19 && dec[2] == ser)
                    {
                        byte[] resp = new byte[dec.Length - 5];
                        Array.Copy(dec, 4, resp, 0, resp.Length);
                        return resp;
                    }
                }
                int waitMs = (int)Math.Min(80, (deadline - DateTime.UtcNow).TotalMilliseconds);
                if (waitMs > 0) await Task.Run(() => _rxSignal.WaitOne(waitMs));
            }
            throw new TimeoutException("BLE reply timeout for 0x" + opcode.ToString("X2"));
        }

        private async Task<byte[]> ReadRecordInternalAsync(byte opcode, byte[] args)
        {
            byte[] first = await ExchangeInternalAsync(opcode, args, null, null);
            if (first.Length == 0) return first;
            int expected = first[0] + 1;
            var all = new List<byte>(first);
            byte idx = 1;
            while (all.Count < expected && idx < 16)
            {
                byte[] nextArgs = new byte[args.Length];
                nextArgs[0] = idx;
                for (int i = 1; i < args.Length; i++) nextArgs[i] = args[i];
                byte[] more = await ExchangeInternalAsync(opcode, nextArgs, null, null);
                if (more.Length == 0) break;
                all.AddRange(more);
                idx++;
            }
            return all.ToArray();
        }

        private async Task<bool> WriteRecordInternalAsync(byte opcode, byte[] fullWithLenPrefix, int chunkGapMs)
        {
            // Hard safety guard: only allow verified safe write opcodes (never OTA/0x1D)
            if (opcode != 0x31 && opcode != 0x33 && opcode != 0x37)
                return false;

            int offset = 0;
            int index = 0;
            while (offset < fullWithLenPrefix.Length)
            {
                int chunkLen = Math.Min(15, fullWithLenPrefix.Length - offset);
                byte[] chunk = new byte[chunkLen];
                Array.Copy(fullWithLenPrefix, offset, chunk, 0, chunkLen);

                byte counter = (byte)(index + 1);
                byte ser = (byte)(((counter & 1) << 7) | ((index & 0x0F) << 3) | (counter & 7));
                byte lenByte = (byte)(((counter & 7) << 5) | ((chunkLen + 5) & 0x1F));

                byte[] ack = await ExchangeInternalAsync(opcode, chunk, ser, lenByte, 1800);
                if (ack.Length < 3 || ack[0] != 0x02 || ack[1] != 0xDF || ack[2] != 0xAA)
                    return false;

                offset += chunkLen;
                index++;
                if (offset < fullWithLenPrefix.Length && chunkGapMs > 0)
                    await Task.Delay(chunkGapMs);
            }
            return true;
        }

        public async Task<bool> SetSolidRgbAsync(byte r, byte g, byte b, int brightnessPct, int chunkGapMs = 100)
        {
            int clamped = Math.Max(0, Math.Min(100, brightnessPct));
            byte hwBright = (byte)Math.Round(clamped * 255.0 / 100.0);
            byte sr = clamped == 0 ? (byte)0 : r;
            byte sg = clamped == 0 ? (byte)0 : g;
            byte sb = clamped == 0 ? (byte)0 : b;

            byte[] rec = (byte[])(_baseline24 ?? FACTORY_LIGHTING_24).Clone();
            for (int off = 0; off + 5 < rec.Length; off += 6)
            {
                rec[off] = sr;
                rec[off + 1] = sg;
                rec[off + 2] = sb;
                rec[off + 5] = hwBright;
            }
            return await WriteRawLighting24Async(rec, chunkGapMs);
        }

        public async Task<bool> SetFourSlotRgbAsync(Color[] slots, int brightnessPct)
        {
            if (slots == null || slots.Length < 4) return false;
            int clamped = Math.Max(0, Math.Min(100, brightnessPct));
            byte hwBright = (byte)Math.Round(clamped * 255.0 / 100.0);
            byte[] rec = (byte[])(_baseline24 ?? FACTORY_LIGHTING_24).Clone();
            for (int i = 0; i < 4; i++)
            {
                int off = i * 6;
                rec[off] = clamped == 0 ? (byte)0 : slots[i].R;
                rec[off + 1] = clamped == 0 ? (byte)0 : slots[i].G;
                rec[off + 2] = clamped == 0 ? (byte)0 : slots[i].B;
                rec[off + 5] = hwBright;
            }
            return await WriteRawLighting24Async(rec, 100);
        }

        public async Task<Color[]> ReadFourSlotRgbAsync()
        {
            await _ioLock.WaitAsync();
            try
            {
                if (!IsConnected) return null;
                byte[] raw = await ReadRecordInternalAsync(0xB7, new byte[] { 0 });
                if (raw == null || raw.Length < 25) return null;
                _baseline24 = new byte[24];
                Array.Copy(raw, 1, _baseline24, 0, 24);
                var result = new Color[4];
                for (int i = 0; i < 4; i++)
                {
                    int off = i * 6;
                    result[i] = Color.FromArgb(_baseline24[off], _baseline24[off + 1], _baseline24[off + 2]);
                }
                return result;
            }
            catch { return null; }
            finally { _ioLock.Release(); }
        }

        public async Task<bool> RestoreFactoryLightingAsync()
        {
            return await WriteRawLighting24Async((byte[])FACTORY_LIGHTING_24.Clone(), 80);
        }

        public async Task<bool> WriteRawLighting24Async(byte[] record24, int chunkGapMs = 25)
        {
            await _ioLock.WaitAsync();
            try
            {
                if (!IsConnected) return false;
                byte[] full = new byte[1 + record24.Length];
                full[0] = (byte)record24.Length;
                Array.Copy(record24, 0, full, 1, record24.Length);
                bool ok = await WriteRecordInternalAsync(0x37, full, chunkGapMs);
                if (ok) _baseline24 = (byte[])record24.Clone();
                return ok;
            }
            catch
            {
                DisconnectInternal();
                return false;
            }
            finally
            {
                _ioLock.Release();
            }
        }

        /// Reads read-only VID/PID/Firmware version via KeyLinker 0x91.
        public async Task<DeviceFirmwareInfo> ReadDeviceFirmwareAsync()
        {
            await _ioLock.WaitAsync();
            try
            {
                if (!IsConnected) return null;
                byte[] raw = await ReadRecordInternalAsync(0x91, new byte[] { 0 });
                if (raw == null || raw.Length < 7) return null;

                string vid = raw[1].ToString("X2") + raw[2].ToString("X2");
                string pid = raw[3].ToString("X2") + raw[4].ToString("X2");
                string ver = raw.Length >= 8
                    ? string.Format("{0:X2}.{1:X2}.{2:X2}", raw[5], raw[6], raw[7])
                    : string.Format("{0:X2}.{1:X2}", raw[5], raw[6]);

                var info = new DeviceFirmwareInfo
                {
                    DeviceName = DeviceName ?? "Controller",
                    VidHex = vid,
                    PidHex = pid,
                    VersionCode = ver,
                    RawHex = BitConverter.ToString(raw)
                };
                LastFirmwareInfo = info;
                return info;
            }
            catch { return null; }
            finally { _ioLock.Release(); }
        }

        /// Reads verified 4-tier battery (25/50/75/100%) and charging state via the read-only
        /// KeyLinker power query (0x1D [0x02, 0xDF, 0xAB]) and unconditionally exits with 0x1E.
        public async Task<Tuple<int, bool>> ReadKeyLinkerPowerAsync()
        {
            await _ioLock.WaitAsync();
            try
            {
                if (!IsConnected) return null;
                Tuple<int, bool> result = null;
                try
                {
                    byte[] payload = await ExchangeInternalAsync(0x1D, new byte[] { 0x02, 0xDF, 0xAB }, null, 8, 2200);
                    if (payload != null && payload.Length >= 5 && payload[1] == 0xDF && payload[2] == 0xAA)
                    {
                        byte status = payload[4];
                        bool charging = (status & 0x10) != 0;
                        int level = (status & 0x80) != 0 ? 4 : ((status & 0x40) != 0 ? 3 : ((status & 0x20) != 0 ? 2 : 1));
                        result = Tuple.Create(level * 25, charging);
                    }
                }
                catch { }

                // Always return controller to NormalMode (0x1E)
                try
                {
                    _serialCtr++;
                    _nonceCtr = unchecked((byte)(_nonceCtr * 37 + 11));
                    byte[] normPkt = BuildPacket(0x1E, new byte[0], _serialCtr, null, _nonceCtr);
                    var w = new DataWriter();
                    w.WriteBytes(normPkt);
                    await Await(_writeChar.WriteValueAsync(w.DetachBuffer(), GattWriteOption.WriteWithResponse));
                }
                catch { }

                return result;
            }
            finally { _ioLock.Release(); }
        }

        public async Task<int?> ReadBatteryPercentAsync()
        {
            await _ioLock.WaitAsync();
            try
            {
                if (_device == null) return null;
                var svcs = await Await(_device.GetGattServicesForUuidAsync(BATTERY_SVC_UUID, BluetoothCacheMode.Uncached));
                if (svcs.Status != GattCommunicationStatus.Success || svcs.Services.Count == 0) return null;
                var chs = await Await(svcs.Services[0].GetCharacteristicsForUuidAsync(BATTERY_CHAR_UUID, BluetoothCacheMode.Uncached));
                if (chs.Status != GattCommunicationStatus.Success || chs.Characteristics.Count == 0) return null;
                var val = await Await(chs.Characteristics[0].ReadValueAsync(BluetoothCacheMode.Uncached));
                if (val.Status != GattCommunicationStatus.Success || val.Value == null || val.Value.Length == 0) return null;
                var r = DataReader.FromBuffer(val.Value);
                return r.ReadByte();
            }
            catch { return null; }
            finally { _ioLock.Release(); }
        }

        public async Task<Tuple<int, int>> ReadMotorPercentsAsync()
        {
            await _ioLock.WaitAsync();
            try
            {
                if (!IsConnected) return null;
                byte[] raw = await ReadRecordInternalAsync(0xB3, new byte[] { 0 });
                if (raw == null || raw.Length < 5) return null;
                _motorBaseline = (byte[])raw.Clone();
                int left = (int)Math.Round(raw[1] * 100.0 / 255.0);
                int right = (int)Math.Round(raw[2] * 100.0 / 255.0);
                return Tuple.Create(left, right);
            }
            catch { return null; }
            finally { _ioLock.Release(); }
        }

        public async Task<bool> WriteMotorPercentsAsync(int leftPct, int rightPct)
        {
            await _ioLock.WaitAsync();
            try
            {
                if (!IsConnected) return false;
                if (_motorBaseline == null)
                {
                    byte[] raw = await ReadRecordInternalAsync(0xB3, new byte[] { 0 });
                    if (raw == null || raw.Length < 5) return false;
                    _motorBaseline = (byte[])raw.Clone();
                }
                byte[] outRec = (byte[])_motorBaseline.Clone();
                outRec[1] = (byte)Math.Round(Math.Max(0, Math.Min(100, leftPct)) * 255.0 / 100.0);
                outRec[2] = (byte)Math.Round(Math.Max(0, Math.Min(100, rightPct)) * 255.0 / 100.0);
                bool ok = await WriteRecordInternalAsync(0x33, outRec, 80);
                if (ok) _motorBaseline = outRec;
                return ok;
            }
            catch { return false; }
            finally { _ioLock.Release(); }
        }

        public async Task<Tuple<int, int>> ReadStickDeadzonesAsync()
        {
            await _ioLock.WaitAsync();
            try
            {
                if (!IsConnected) return null;
                byte[] raw = await ReadRecordInternalAsync(0xB1, new byte[] { 0 });
                if (raw == null || raw.Length < 15 || raw[0] != 14) return null;
                _stickBaseline = (byte[])raw.Clone();
                return Tuple.Create((int)raw[1], (int)raw[8]);
            }
            catch { return null; }
            finally { _ioLock.Release(); }
        }

        public async Task<bool> WriteStickDeadzonesAsync(int leftInner, int rightInner)
        {
            await _ioLock.WaitAsync();
            try
            {
                if (!IsConnected) return false;
                if (_stickBaseline == null)
                {
                    byte[] raw = await ReadRecordInternalAsync(0xB1, new byte[] { 0 });
                    if (raw == null || raw.Length < 15 || raw[0] != 14) return false;
                    _stickBaseline = (byte[])raw.Clone();
                }
                byte[] outRec = (byte[])_stickBaseline.Clone();
                outRec[1] = (byte)Math.Max(0, Math.Min(40, leftInner));
                outRec[8] = (byte)Math.Max(0, Math.Min(40, rightInner));
                bool ok = await WriteRecordInternalAsync(0x31, outRec, 80);
                if (ok) _stickBaseline = outRec;
                return ok;
            }
            catch { return false; }
            finally { _ioLock.Release(); }
        }

        public void Disconnect()
        {
            _ioLock.Wait();
            try { DisconnectInternal(); }
            finally { _ioLock.Release(); }
        }

        private void DisconnectInternal()
        {
            try { if (_notifyChar != null) _notifyChar.ValueChanged -= OnNotifyValueChanged; } catch { }
            try { if (_service != null) _service.Dispose(); } catch { }
            try { if (_device != null) _device.Dispose(); } catch { }
            _notifyChar = null;
            _writeChar = null;
            _service = null;
            _device = null;
        }

        public void Dispose()
        {
            Disconnect();
            _ioLock.Dispose();
            _rxSignal.Dispose();
        }
    }
}
