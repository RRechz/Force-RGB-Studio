# Force RGB Studio

**专为 GamePower Force RGB 及 KeyLinker 兼容手柄打造的 Windows 极简零负载 RGB 灯效工作室。**

🌐 **语言：** [English](../README.md) · [Türkçe](README.tr.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · **中文**

📖 **开发者文档：** [技术维基与协议指南 (WIKI.md)](../WIKI.md)

---

## 简介

包括 **GamePower Force RGB** 在内的许多第三方 RGB 手柄在通过 USB 或 2.4GHz 连接 Windows 时使用标准 XInput 模式，无法通过 PC 软件或 Steam 控制灯光。**Force RGB Studio** 在您有线或 2.4GHz 畅玩游戏的同时，通过内置 **BLE GATT** 通道实时控制灯效，对输入延迟和系统性能几乎零影响。

## 核心特性

- **Notion 极简界面：** 固定窗口尺寸，支持 **浅色 / 深色 / 动态** 主题。
- **实时手柄预览与 HSV 取色环：** 支持真实 **硬件级亮度控制 (`0%–100%`)**、HEX 颜色输入和快捷色板。
- **9 种灯效模式：** 纯色、呼吸、彩虹、双色渐变、火焰、音乐律动、CPU 负载联动、屏幕氛围灯和关闭。
- **Steam 与游戏自动切换配置** + 游戏内全局快捷键 (`Ctrl + Alt + F1/F2/F3`)。
- **10 种语言支持（自动识别系统语言）。**

## 安装 (Windows)

前往 **[Releases](https://github.com/RRechz/Force-RGB-Studio/releases)** 页面下载：
- **`ForceRgbStudio-Setup.exe`** — Windows 直接安装程序（自动创建快捷方式并支持卸载）。
- **`ForceRgbStudio.exe`** — 单文件便携版（内置全部字体，无需安装）。

## 待办事项 (To-Do)

- [ ] **正式支持 Linux**（原生 BlueZ D-Bus BLE 传输层与桌面界面）
- [ ] 扩展更多游戏配置与社区验证手柄型号
- [ ] 基于 Steam AppID 自动识别游戏

## 作者与许可协议

本项目由 **Mustafa Burak Özcan ([RRechz](https://github.com/RRechz))** 独立创作并拥有全部版权。  
采用 **[附带强制署名条款的 MIT 许可证](../LICENSE)**。您可以自由查看、克隆、修改并在独立仓库中分享修改版本，但 **必须明确注明原作者为 Mustafa Burak Özcan (RRechz)**。
