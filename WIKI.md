# Force RGB Studio — Technical Wiki & Developer Guide

> **Author & Owner:** Mustafa Burak Özcan ([RRechz](https://github.com/RRechz))  
> **Target Platform:** Windows 10 / 11 (x64, .NET Framework 4.x + WinRT BLE API)  
> **Protocol Layer:** Bluetooth Low Energy (BLE) GATT Control Channel

---

## Table of Contents

1. [System Architecture](#1-system-architecture)
2. [How Dual-Channel Operation Works (USB / 2.4GHz + BLE)](#2-how-dual-channel-operation-works-usb--24ghz--ble)
3. [BLE GATT Service & Packet Framing Specification](#3-ble-gatt-service--packet-framing-specification)
4. [Hardware RGB Memory Layout & Brightness Control](#4-hardware-rgb-memory-layout--brightness-control)
5. [Zero-Load Performance & Engine Design](#5-zero-load-performance--engine-design)
6. [Supported & Potentially Compatible Controllers](#6-supported--potentially-compatible-controllers)
7. [Developer Guide: Testing & Extending Hardware Support](#7-developer-guide-testing--extending-hardware-support)

---

## 1. System Architecture

Force RGB Studio is a native, zero-external-dependency Windows desktop application compiled directly via the built-in .NET Framework C# compiler (`csc.exe`) against Windows Runtime metadata (`Windows.Devices.winmd`).

```mermaid
flowchart LR
    UI["Minimalist WinForms UI\n(Light / Dark / Dynamic)"] --> Engine["Effect & Profile Engine\n(Solid, Ambilight, Audio, CPU, Games)"]
    Engine --> BLE["KeyLinkerBle Transport\n(WinRT BLE GATT)"]
    BLE -->|"BLE GATT Write (0x37)\nChunked + CRC8 + Scrambled"| MCU["Controller MCU\n(RGB LED Driver)"]
    USB["USB Cable / 2.4GHz Dongle\n(Standard XInput)"] <-->|"Zero-latency Game Inputs"| PC["Windows / Steam Games"]
    USB -.->|"Same physical controller"| MCU
```

### Key Source Modules

| File | Responsibility |
| :--- | :--- |
| `KeyLinkerBle.cs` | BLE advertisement scanning, GATT session management, CRC-8 calculation, frame scrambling/unscrambling, chunked `0xB7`/`0x37` lighting I/O. |
| `Engines.cs` | `AmbilightEngine` (`StretchBlt` 24×14 sampler + EMA smoothing), lazy `SystemAudioMeter` (CoreAudio COM), lazy `SystemLoadMonitor` (CPU%), `ColorUtils`, and Win32 `RegisterHotKey` / `DestroyIcon` bindings. |
| `CustomControls.cs` | `FontKit` (embedded `.ttf` loader via `PrivateFontCollection`), `ThemePalette` (`Light` / `Dark` / `Dynamic`), `ColorWheelControl`, `GamepadPreviewControl`, `ModernSlider`, `PillButton`. |
| `Localization.cs` | 10-language dictionary (`tr`, `en`, `de`, `fr`, `es`, `pt`, `ru`, `ja`, `ko`, `zh`) with automatic `CultureInfo.CurrentUICulture` detection. |
| `MainForm.cs` | Fixed-size minimalist UI, smart timer lifecycle (0% CPU in static modes), game process monitor, global hotkeys, and System Tray integration. |
| `Installer.cs` | Self-contained Windows installer (`ForceRgbStudio-Setup.exe`) embedding `ForceRgbStudio.exe`, creating shortcuts, and registering Windows Add/Remove Programs uninstall support. |

---

## 2. How Dual-Channel Operation Works (USB / 2.4GHz + BLE)

When connected to Windows via **USB Type-C cable** or **2.4GHz wireless dongle**, controllers like the **GamePower Force RGB** enumerate as a standard **Xbox 360 XInput Controller** (`VID_045E&PID_028E`, `xusb22.inf`).

> [!IMPORTANT]
> The standard Xbox 360 XInput USB protocol does **not** define RGB color output reports — it only supports dual-motor rumble and 4-quadrant Player LED patterns.

However, the controller's onboard MCU keeps its **Bluetooth Low Energy (BLE) GATT configuration radio active simultaneously** while operating over USB or 2.4GHz:

| Connection Mode | Game Input Channel | RGB Control Channel | Simultaneous Support |
| :--- | :--- | :--- | :--- |
| **Wired (USB-C)** | USB XInput (`VID_045E&PID_028E`) | BLE GATT (`d7f010e0-...`) | ✅ Yes (No BT pairing required) |
| **2.4GHz Wireless Dongle** | 2.4GHz Receiver (XInput) | BLE GATT (`d7f010e0-...`) | ✅ Yes (No BT pairing required) |
| **Bluetooth Mode** | Bluetooth HID / DInput / Switch | BLE GATT (`d7f010e0-...`) | ✅ Yes |

Because Windows WinRT `BluetoothLEDevice.FromBluetoothAddressAsync` can open an unbonded GATT session directly, Force RGB Studio controls RGB lighting in real time **without interfering with USB/2.4GHz input latency** and **without requiring manual Windows Bluetooth pairing**.

---

## 3. BLE GATT Service & Packet Framing Specification

### Discovery & UUIDs

Force RGB Studio discovers compatible controllers via active BLE advertisement scanning (`BluetoothLEAdvertisementWatcher`) matching:
- Local Name prefixes: `AL-`, `NS2286`, `KeyLinker`
- Known BLE MAC OUI prefixes: `98:B6:E9`, `98:B6:EA`, `98:B6:EC`, `98:B6:ED`

| Attribute | UUID | Properties | Purpose |
| :--- | :--- | :--- | :--- |
| **Config Service** | `d7f010e0-660d-46e9-96c3-19c4148bdab5` | Primary | Controller configuration service |
| **Write Characteristic** | `d7f010e1-660d-46e9-96c3-19c4148bdab5` | `Write` | Outbound command frames (max 20 bytes) |
| **Notify Characteristic** | `d7f010e2-660d-46e9-96c3-19c4148bdab5` | `Notify` | Inbound response / ACK frames (`0x19`) |

### Frame Structure (Max 20 Bytes per BLE MTU)

Every outbound and inbound packet uses a 5-byte frame overhead:

```text
+--------+--------+--------+-------+-------------------+------+
| Byte 0 | Byte 1 | Byte 2 | Byte3 | Bytes 4 .. (N-2)  | N-1  |
+--------+--------+--------+-------+-------------------+------+
| Opcode | Length | Serial | Nonce | Payload (0..15 B) | CRC8 |
+--------+--------+--------+-------+-------------------+------+
```

- **CRC-8:** Reflected polynomial `0xEB`, computed over bytes `0 .. N-2`.
- **Obfuscation Layer:** Before transmission, the frame is XOR-scrambled using `(Serial + Nonce)`, a 15-byte `SEND_DATA_KEY`, and a 40-byte `SERIAL_KEY` table (offset `0` or `20` based on bit 1 of scrambled `Byte 3`).
- **Chunking:** Records larger than 15 bytes (such as the 25-byte lighting payload: `1 byte length prefix + 24 bytes data`) are split into 15-byte chunks. Each chunk expects an ACK payload of `02 DF AA` inside an `0x19` response frame with matching `Serial`.
- **Safety Guard:** `KeyLinkerBle.WriteRecordInternalAsync` enforces a strict write allowlist and blocks firmware/OTA opcodes (`0x1D`) unconditionally.

### Verified Opcodes

| Opcode | Name | Direction | Description |
| :--- | :--- | :--- | :--- |
| `0xB7` | `HostLighting` | Read | Reads the 24-byte RGB lighting record (prefixed with `0x18`). |
| `0x37` | `WriteLighting` | Write | Writes the 24-byte RGB lighting record in 15-byte chunks. |
| `0x19` | `Response` | Notify | Controller reply carrying read payload or `02 DF AA` ACK. |

---

## 4. Hardware RGB Memory Layout & Brightness Control

Reading `0xB7` returns `25 bytes`: `0x18` (24) followed by four 6-byte lighting entries:

```text
Offset  0.. 5:  [ R0, G0, B0, data4, data5, Brightness0 ]
Offset  6..11:  [ R1, G1, B1, data4, data5, Brightness1 ]
Offset 12..17:  [ R2, G2, B2, data4, data5, Brightness2 ]
Offset 18..23:  [ R3, G3, B3, data4, data5, Brightness3 ]
```

> [!TIP]
> **Hardware Brightness Register:** Byte `+5` of each 6-byte entry (`0x00`–`0xFF`) directly controls the controller's hardware LED brightness. Writing `0xFF` delivers full manual-level brightness, while `0x00` turns the LEDs off cleanly without color quantization artifacts.

### BLE Stability Pacing

Realtek Bluetooth adapters on Windows 11 can stall if flooded with rapid `WriteWithResponse` GATT packets. Force RGB Studio enforces:
- `100ms` inter-chunk pacing gap on `0x37` writes.
- `650ms` effect tick interval for animated modes.
- Coalesced pending-write queue (`_pendingApply`) so rapid color wheel drags never flood the BLE stack.

---

## 5. Zero-Load Performance & Engine Design

Force RGB Studio is engineered to have **zero measurable impact on gaming FPS or Windows boot time**:

1. **Idle Static Modes (`Solid` / `Off`):** The effect timer is completely stopped (`0.0%` CPU).
2. **Lazy Native Resources:** CoreAudio COM (`SystemAudioMeter`) and Windows `PerformanceCounter` (`SystemLoadMonitor`) are never allocated at startup — they initialize only if `Audio` or `CpuLoad` mode is selected, and dispose immediately when switched away.
3. **Micro-Buffer Ambilight:** Uses native GDI `StretchBlt` directly from the desktop DC into a reusable `24×14` bitmap (~1 KB RAM) rather than full-screen `1080p`/`4K` allocations.
4. **Tray & Boot Optimization:** When minimized to tray or launched via `--minimized` on Windows startup, process priority drops to `BelowNormal`, UI repainting suspends, and initial BLE connection delays by `6 seconds` so Windows boot completes cleanly.
5. **Clean Resource Hygiene:** All `Process` objects from game detection and GDI `HICON` handles (`DestroyIcon`) are explicitly released.

---

## 6. Supported & Potentially Compatible Controllers

### Officially Verified Hardware

| Brand & Model | OEM Hardware ID | BLE Name | Status |
| :--- | :--- | :--- | :--- |
| **GamePower Force RGB** | Aolion `AL-NS2286H` (`VID_045E&PID_028E` over USB) | `AL-NS2286H` | ✅ **Fully Verified** (Wired, 2.4GHz, BT) |

### Potentially Compatible Controllers

Force RGB Studio is architected around the standard **KeyLinker BLE GATT lighting protocol**. Any third-party wireless/wired gamepad that meets **all three** technical criteria below has high compatibility potential:

1. **Supports the KeyLinker mobile ecosystem** (Android/iOS KeyLinker app).
2. **Exposes BLE GATT Service** `d7f010e0-660d-46e9-96c3-19c4148bdab5` with Write (`d7f010e1`) and Notify (`d7f010e2`) characteristics.
3. **Implements `0xB7` / `0x37` 24-byte RGB records** (controllers with onboard Hall-effect sticks + RGB rings/strips from OEM families such as **Aolion K10 / K20 / NS2286H**, **EasySMX X05 / X10 / X15 / X20**, **Fantech**, **Machenike**, **Thunderobot**, **IINE**, and similar KeyLinker-based OEM gamepads).

> [!NOTE]
> Controllers that use a **different** proprietary USB HID lighting protocol (e.g., official Sony DualSense, Xbox Elite Series 2, Razer Wolverine, or pure hardware-only RGB pads without BLE GATT) are not supported by the KeyLinker BLE transport.

---

## 7. Developer Guide: Testing & Extending Hardware Support

If you own another KeyLinker-compatible gamepad and want to test or add support:

1. **Find Your Controller's BLE MAC:**
   - Open `03 Settings & Keys` → click **Scan & Connect**, or enter your controller's BLE MAC address manually in `BLE MAC ADDRESS`.
2. **Add Custom Advertisement Filters:**
   - In `KeyLinkerBle.cs` → `ScanForControllerAsync`, add your controller's BLE advertised `LocalName` prefix or MAC OUI prefix.
3. **Build From Source (Zero External SDKs Required):**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1
   ```
   This compiles both `dist\ForceRgbStudio.exe` (single-file portable with embedded fonts) and `dist\ForceRgbStudio-Setup.exe` (Windows installer) using the built-in Windows .NET Framework `csc.exe`.
4. **Contributing / Forking:**
   - You are welcome to inspect, clone, modify, and share forks in your own repository — please retain clear attribution to **Mustafa Burak Özcan (`RRechz`)** and this repository as specified in [LICENSE](LICENSE).
