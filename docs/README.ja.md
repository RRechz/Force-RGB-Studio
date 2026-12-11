# Force RGB Studio

**GamePower Force RGB および KeyLinker 対応ゲームパッド向けの、ミニマルで超軽量な Windows 用 RGB ライティングスタジオ。**

🌐 **言語:** [English](../README.md) · [Türkçe](README.tr.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Português](README.pt.md) · [Русский](README.ru.md) · **日本語** · [한국어](README.ko.md) · [中文](README.zh.md)

📖 **開発者向けドキュメント:** [技術 Wiki とプロトコル仕様 (WIKI.md)](../WIKI.md)

---

## 概要

**GamePower Force RGB** などのサードパーティ製 RGB コントローラーは USB / 2.4GHz 接続時に標準 XInput モードで動作するため、PC ソフトや Steam から RGB を変更できません。**Force RGB Studio** は内蔵の **BLE GATT** 制御チャネルを通じてリアルタイムに照明を制御し、入力遅延や PC 負荷をゼロに保ちます。

## 主な機能

- **Notion 風ミニマル UI:** 固定サイズウィンドウ、**ライト / ダーク / ダイナミック**テーマ。
- **ライブプレビュー & HSV カラーホイール:** ハードウェアレベルの**明るさ制御 (`0%–100%`)**、HEX 入力、クイックパレット。
- **9 種類のライティングモード:** 単色、ブリージング、レインボー、2色パルス、炎、オーディオ連動、CPU 負荷連動、画面アンビライト、消灯。
- **Steam / ゲーム自動プロファイル** & グローバルショートカット (`Ctrl + Alt + F1/F2/F3`)。
- **10 言語対応（Windows システム言語を自動検出）。**

## インストール (Windows)

**[Releases](https://github.com/RRechz/Force-RGB-Studio/releases)** ページからダウンロード：
- **`ForceRgbStudio-Setup.exe`** — Windows 直接インストーラー。
- **`ForceRgbStudio.exe`** — 単一ファイルのポータブル実行ファイル。

## 今後の予定 (To-Do)

- [ ] **Linux の公式サポート**（ネイティブ BlueZ D-Bus BLE トランスポート & デスクトップ UI）
- [ ] ゲームプロファイルと対応コントローラーモデルの拡充
- [ ] Steam AppID による自動検出

## 作者 & ライセンス

**Mustafa Burak Özcan ([RRechz](https://github.com/RRechz))** によって単独で開発・所有されています。  
**[帰属表示義務付き MIT ライセンス](../LICENSE)** で公開されています。コードの閲覧・クローン・改変・別リポジトリでの公開は自由ですが、**元の作者が Mustafa Burak Özcan (RRechz) であることを明記する必要があります**。
