# Force RGB Studio

**Minimalistisches, extrem ressourcenschonendes RGB-Steuerungsstudio für GamePower Force RGB und KeyLinker-kompatible Gamepads unter Windows.**

🌐 **Sprachen:** [English](../README.md) · [Türkçe](README.tr.md) · **Deutsch** · [Français](README.fr.md) · [Español](README.es.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [中文](README.zh.md)

📖 **Entwickler-Dokumentation:** [Technisches Wiki & Protokoll-Handbuch (WIKI.md)](../WIKI.md)

---

## Überblick

Viele Drittanbieter-RGB-Controller wie der **GamePower Force RGB** verbinden sich über USB oder 2,4 GHz im Standard-XInput-Modus, wodurch sich RGB-Beleuchtung nicht per PC-Software oder Steam steuern lässt. **Force RGB Studio** steuert die Beleuchtung in Echtzeit über den integrierten **BLE-GATT**-Kanal — ohne Einfluss auf Eingabelatenz oder Systemleistung.

## Funktionen

- **Notion-inspiriertes Minimal-UI:** Festes Fensterlayout mit **Hell (Light)**, **Dunkel (Dark)** und **Dynamisch (RGB-adaptiv)**.
- **Live-Vorschau & HSV-Farbrad:** Farbrad, Zweifarb-Auswahl, HEX-Eingabe, Schnellpalette und echte **Hardware-Helligkeit (`0%–100%`)**.
- **9 Lichtmodi:** Statisch, Atmend, Regenbogen, Zweifarb-Puls, Feuer, Audio-Reaktiv, CPU-Auslastung, Bildschirm-Ambilight und Aus.
- **Automatische Steam- & Spielprofile:** Wechselt beim Spielstart automatisch die Farbe und kehrt beim Beenden zum Desktop-Profil zurück.
- **Globale Tastenkürzel:** `Ctrl + Alt + F1` (Profil), `Ctrl + Alt + F2` (Modus), `Ctrl + Alt + F3` (Licht Ein/Aus).
- **Null-Last-Architektur:** `0%` CPU im statischen Modus, Lazy-Loading für Audio/CPU-Sensoren und verzögerter Windows-Autostart.
- **10 Sprachen (automatische Systemerkennung).**

## Installation (Windows)

Lade die Dateien auf der **[Releases](https://github.com/RRechz/Force-RGB-Studio/releases)**-Seite herunter:
- **`ForceRgbStudio-Setup.exe`** — Direkter Windows-Installer (Startmenü, Desktop-Verknüpfung & Deinstallation).
- **`ForceRgbStudio.exe`** — Portable Einzeldatei ohne Installation.

## To-Do / Roadmap

- [ ] **Offizielle Linux-Unterstützung** (nativer BlueZ D-Bus BLE-Transport & Desktop-UI)
- [ ] Weitere vorgefertigte Spielprofile & neue kompatible Controller-Modelle
- [ ] Automatische Steam-AppID-Erkennung

## Autor & Lizenz

Erstellt und alleiniges Eigentum von **Mustafa Burak Özcan ([RRechz](https://github.com/RRechz))**.  
Lizenziert unter der **[MIT-Lizenz mit zwingender Namensnennung](../LICENSE)**. Du darfst den Code ansehen, klonen, modifizieren und in eigenen Repositories veröffentlichen — **sofern Mustafa Burak Özcan (RRechz) klar als ursprünglicher Autor genannt wird**.
