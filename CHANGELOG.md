# Changelog

All notable changes to **Force RGB Studio** (by **Babel Software · Mustafa Burak Özcan / RRechz**) are documented in this file.

---

## [v1.2.0] — 2026-12-12

### Added
- **Controller Firmware Update Checker (Read-Only `0x91` + Catalog):**
  - Automatically reads hardware **VID / PID** and **Firmware Version** over BLE GATT (`0x91`) on connect and includes it in Copy Diagnostics.
  - Compares installed firmware against `firmware-catalog.json` (with built-in offline fallback) and safely guides users to the official OEM updater (`KeyLinker`) if a newer official release exists — never performs risky unofficial OTA flashing.
- **Hardware Vibration Intensity & Live Motor Tester:**
  - Independent **Left Motor (Heavy / Low)** and **Right Motor (Light / High)** hardware intensity sliders (`0–100%`) saved directly to controller memory via KeyLinker `0x33`.
  - Live **Test Left**, **Test Right**, and **Test Both** buttons powered by native `XInputSetState` (`xinput1_4.dll`).
- **Smart Haptics Engine (Zero-Load When Disabled):**
  - **Trigger Haptic:** Progressive tactile rumble when pulling `RT` / `LT` triggers.
  - **In-Game GSI Haptic:** CS2 & Dota 2 damage, flashbang, burning, and bomb explosion tactile feedback.
  - **Bass-to-Haptic:** Tactile pulse synchronized with heavy audio bass transients.
- **One-Click Playstyle Presets (RGB + Vibration + Haptics):**
  - **FPS Competitive:** `0%` vibration, Trigger Reactive RGB, GSI Haptic on.
  - **Cinematic / Story:** `100%` vibration, Screen Ambilight, Trigger + Bass-to-Haptic on.
  - **Quiet Night:** `20%` vibration, `30%` warm amber lighting, Night Mode on, haptics off.
- **Smart Battery RGB Alerts:**
  - Optional visual controller alerts: 3 short red pulses when wireless battery drops to `25%`, and 2 gentle emerald green pulses when charging reaches `100%`, then automatically restores active lighting.

---

## [v1.1.1] — 2026-12-12

### Added
- **Live Controller Battery & Charging Indicator (KeyLinker BLE Power Query):**
  - Reads verified 4-tier battery level (`25% / 50% / 75% / 100%`) and live charging state (`⚡ Charging`) over BLE GATT using the read-only `0x1D [0x02, 0xDF, 0xAB]` query (with unconditional `0x1E NormalMode` exit).
  - Displayed live in the sidebar connection card and System Tray hover tooltip with gentle 60-second background polling (zero BLE congestion).
  - Automatic low-battery Windows tray alert when running wirelessly at `25%`.
- **Linux / Steam Deck CLI `--battery` Flag:** Added `force-rgb --battery` support to `linux/force_rgb_linux.py`.

---

## [v1.1.0] — 2026-12-12

### Added
- **Live In-Game Reactions (PS5 DualSense Experience):**
  - **Trigger & Button Reactive Mode (`xinput1_4.dll`):** Pull `RT` (throttle/fire), `LT` (brake/aim), or press face buttons to dynamically shift color and brightness in any PC game.
  - **Steam Game State Integration (GSI) for CS2 & Dota 2:** Zero-load local listener (`127.0.0.1:47291`) reacts live to low HP, flashbangs, burning, bomb planted/defused/exploded, team side, and hero state.
  - **One-Click Steam Library Scanner & GSI Auto-Installer:** Automatically scans installed Steam games (`libraryfolders.vdf`) and writes `gamestate_integration_forcergb.cfg` directly into CS2 / Dota 2.
- **Desktop Ecosystem & Universal Controller Support:**
  - **Universal Device Catalog (`devices.json`):** Community-editable JSON catalog supporting GamePower / Aolion, EasySMX, Fantech, Machenike, Thunderobot, IINE, and generic KeyLinker BLE controllers without recompiling.
  - **OpenRGB SDK Sync (`127.0.0.1:6742`):** Synchronize your controller's live RGB color with desktop keyboards, mice, RAM, and PC case fans.
  - **Multi-Controller Support (`+ Pair Player 2`):** Connect a second compatible controller simultaneously (Player 1 = Primary, Player 2 = Secondary or mirrored live effects).
- **Official Linux & Steam Deck (SteamOS) Edition (`linux/`):**
  - Native **BlueZ D-Bus** Python CLI & minimalist GUI (`force_rgb_linux.py`) with isolated user-space installer (`install-linux.sh`) compatible with immutable filesystems (SteamOS / Bazzite).
  - WinGet package manifest template (`winget/RRechz.ForceRgbStudio.yaml`).
- **Built-In GitHub Auto-Updater:**
  - Automatically detects **Setup** vs **Portable** builds and downloads/applies the matching asset (`ForceRgbStudio-Setup.exe` or `ForceRgbStudio.exe`) from GitHub Releases.
  - Silent once-per-day update check with a non-intrusive sidebar badge when a new version is available.
- **Smart Effects & Daily Comfort:**
  - **Night Mode (`23:00–07:00`):** Automatically caps brightness to `30%` with a warm amber tint at night.
  - **Enhanced Audio Beat/Bass Detection:** Sharp bass transients trigger vivid pulses toward the secondary color.
  - **Profile Import / Export (`.json`):** Back up and share Game & Quick profiles in one click.
  - **Auto-Off on PC Lock / Sleep (`SessionSwitch` & `PowerModeChanged`):** Automatically turns off controller LEDs when locking Windows (`Win + L`) or entering sleep, and restores lighting on unlock.
  - **Copy Controller Diagnostics & GitHub Issue Templates:** One-click privacy-safe diagnostic report (masked MAC OUI + `0xB7` lighting record) for community device support requests.

### Changed & Fixed
- **Independent Branding:** Rebranded UI and installer to **Babel Software · Force RGB Studio** with a custom multi-resolution minimalist Win32 icon (`app.ico`).
- **Spacious `SYSTEM` Card & Dark Mode Pill Fix:** Reworked the `03 Settings` layout with scrollable spacing and eliminated white corner artifacts around rounded pill buttons in Dark and Dynamic themes.

---

## [v1.0.0] — 2026-12-12

### Initial Release
- Dual-channel operation: play wired over USB / 2.4GHz XInput while controlling RGB live over BLE GATT (no manual Bluetooth pairing required).
- Notion-inspired minimalist fixed-size Windows UI with **Light**, **Dark**, and **Dynamic** (live RGB-adaptive) themes and embedded `Inter`, `Instrument Serif`, and `JetBrains Mono` typography.
- 9 lighting modes: Solid, Breathing, Rainbow, Dual-Color Pulse, Fire, Audio Reactive, CPU Load, Screen Ambilight, and Off.
- True hardware brightness control (`0x00–0xFF`), automatic Steam/Game profiles, in-game global hotkeys (`Ctrl+Alt+F1/F2/F3`), zero-load idle architecture, and 10 auto-detected languages.
- Single-file portable `ForceRgbStudio.exe` and direct Windows installer `ForceRgbStudio-Setup.exe`.
