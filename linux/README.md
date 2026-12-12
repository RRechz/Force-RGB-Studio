# Force RGB Studio — Linux & Steam Deck (SteamOS) Edition

Native **BlueZ D-Bus** BLE GATT controller lighting studio for **Ubuntu, Arch, Fedora, Bazzite, and Steam Deck (SteamOS)**.

Works completely in user-space (`~/.local`) — **100% compatible with immutable filesystems like SteamOS and Bazzite** without `sudo` or disabling read-only mode.

---

## Quick Install

```bash
cd linux
chmod +x install-linux.sh
./install-linux.sh
```

## CLI Usage (Ideal for Steam Deck & Scripts)

```bash
# Scan nearby compatible controllers
force-rgb --scan

# Set solid color at full hardware brightness
force-rgb --color "#00D4FF" --brightness 100

# Run live Rainbow or Breathing effects
force-rgb --mode rainbow --speed 5
force-rgb --mode breathing --color "#FF0044"

# Turn LEDs off or restore factory lighting
force-rgb --off
force-rgb --factory
```

## Steam / Steam Deck Per-Game Launch Options

Automatically switch your controller's RGB color when launching any Steam game on Linux or Steam Deck by setting its **Launch Options**:

```bash
force-rgb --color "#FFE600" --brightness 100 & %command%
```

## Desktop GUI

Launch the minimalist GUI directly from your Application Menu (**Force RGB Studio**) or run:

```bash
force-rgb --gui
```

---

Created and owned by **Mustafa Burak Özcan ([RRechz](https://github.com/RRechz))**.
