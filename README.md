# Force RGB Studio

**Minimalist, zero-overhead RGB lighting studio for GamePower Force RGB & KeyLinker-compatible gamepads on Windows.**

🌐 **Languages:** **English** · [Türkçe](docs/README.tr.md) · [Deutsch](docs/README.de.md) · [Français](docs/README.fr.md) · [Español](docs/README.es.md) · [Português](docs/README.pt.md) · [Русский](docs/README.ru.md) · [日本語](docs/README.ja.md) · [한국어](docs/README.ko.md) · [中文](docs/README.zh.md)

📖 **Documentation:** [Technical Wiki (WIKI.md)](WIKI.md) · [Linux & Steam Deck Guide](linux/README.md) · [Changelog](CHANGELOG.md)

---

## Overview

Many third-party RGB gamepads — such as the **GamePower Force RGB** — connect to Windows over USB or 2.4GHz in standard XInput mode, where RGB lighting cannot be controlled by PC software or Steam.

**Force RGB Studio** solves this cleanly by communicating with the controller's onboard **BLE GATT** lighting channel in real time, even while you play wired over USB or 2.4GHz — with **zero input latency impact** and **near-zero CPU/RAM usage**.

## Key Features

- **Notion-Inspired Minimalist UI:** Clean, fixed-size interface with **Light**, **Dark**, and **Dynamic** (live RGB-adaptive) themes and custom typography (`Inter`, `Instrument Serif`, `JetBrains Mono`).
- **Live Controller Preview & HSV Color Wheel:** Interactive color wheel, dual-color selector, HEX input, quick color palette, and true **hardware-level brightness control (`0%–100%`)**.
- **9 Lighting Modes:** Solid, Breathing, Rainbow Cycle, Dual-Color Pulse, Fire/Ember, Audio Reactive (Windows CoreAudio), CPU Load Reactive, Screen Ambilight (region + smoothing), and Lights Off.
- **Automatic Steam & Game Profiles:** Automatically switches controller color/mode when a game launches and restores your desktop lighting when it closes.
- **In-Game Global Hotkeys:**
  - `Ctrl + Alt + F1` — Cycle saved quick profiles
  - `Ctrl + Alt + F2` — Cycle lighting modes
  - `Ctrl + Alt + F3` — Toggle lights on/off
- **Zero-Load Engineering:** `0%` CPU idle in static modes, lazy-loaded audio/CPU engines, micro-buffer `StretchBlt` Ambilight, and delayed `BelowNormal` priority Windows startup.
- **10 Languages (Auto-Detected):** Automatically matches your Windows language (`TR, EN, DE, FR, ES, PT, RU, JA, KO, ZH`).

## Installation (Windows)

Download from the **[Releases](https://github.com/RRechz/Force-RGB-Studio/releases)** page:
- **`ForceRgbStudio-Setup.exe`** — Direct Windows installer (Start Menu & Desktop shortcuts + clean Add/Remove Programs uninstall).
- **`ForceRgbStudio.exe`** — Single-file portable executable (all fonts embedded, no installation required).

> **Requirement:** Windows 10/11 with Bluetooth enabled on your PC/laptop. No manual Bluetooth pairing is required.

## Build From Source

Requires only Windows 10/11 (uses the built-in .NET Framework `csc.exe`, zero NuGet packages):

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Outputs `dist\ForceRgbStudio.exe` and `dist\ForceRgbStudio-Setup.exe`.

## To-Do / Roadmap

- [x] **Official Linux & Steam Deck support** (native BlueZ D-Bus BLE transport — see [`linux/`](linux/README.md))
- [x] **Live In-Game Reactions** (XInput Trigger/Button Reactive + Steam GSI for CS2/Dota 2 + Steam Library Scanner)
- [x] **OpenRGB SDK Sync, Multi-Controller & Universal `devices.json` Catalog**
- [x] **Built-in GitHub Auto-Updater (Setup & Portable)**
- [ ] Flatpak / SteamOS Gaming Mode Decky Loader plugin
- [ ] Expanded community-verified controller database

## Author & License

Created and owned exclusively by **Mustafa Burak Özcan ([RRechz](https://github.com/RRechz))**.

Licensed under the **[MIT License with Mandatory Attribution](LICENSE)**. You are free to view, clone, modify, and publish modified versions in your own repository — **provided you clearly credit Mustafa Burak Özcan (RRechz) as the original author**.
