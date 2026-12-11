# Force RGB Studio

**GamePower Force RGB ve KeyLinker uyumlu gamepad'ler için Windows üzerinde çalışan, minimalist ve sıfır yüklü RGB aydınlatma stüdyosu.**

🌐 **Diller:** [English](../README.md) · **Türkçe** · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [中文](README.zh.md)

📖 **Geliştirici Dokümantasyonu:** [Teknik Wiki ve Protokol Rehberi (WIKI.md)](../WIKI.md)

---

## Genel Bakış

**GamePower Force RGB** gibi pek çok 3. parti RGB kontrolcü, Windows'a USB kablo veya 2.4GHz alıcı ile standart XInput modunda bağlandığında resmi PC yazılımı veya Steam üzerinden renk değiştirmeyi desteklemez.

**Force RGB Studio**, sen USB kablo veya 2.4GHz ile gecikmesiz oyun oynarken kontrolcünün dahili **BLE GATT** aydınlatma kanalı üzerinden doğrudan haberleşir — **oyun performansını ve giriş gecikmesini kesinlikle etkilemez**.

## Özellikler

- **Notion Tarzı Minimalist Arayüz:** Sabit boyutlu, göz yormayan **Açık (Light)**, **Koyu (Dark)** ve **Dinamik (Canlı RGB uyumlu)** temalar.
- **Canlı Kontrolcü Önizleme & HSV Renk Tekeri:** Sürüklenebilir renk tekeri, çift renk seçici, HEX girişi, hızlı palet ve gerçek **donanımsal parlaklık kontrolü (`%0–%100`)**.
- **9 Aydınlatma Modu:** Sabit Renk, Nefes Alma, Gökkuşağı, Çift Renk Geçişi, Şömine/Ateş, Müzik/Ses Tepkili, CPU Yüküne Göre Renk, Ekran Ambilight (bölge + yumuşatma) ve Kapalı.
- **Otomatik Steam & Oyun Profilleri:** Seçtiğin oyun açıldığında rengi otomatik değiştirir, oyun kapandığında masaüstü rengine geri döner.
- **Oyun İçi Global Kısayollar:**
  - `Ctrl + Alt + F1` — Kayıtlı hızlı profiller arası geçiş
  - `Ctrl + Alt + F2` — Aydınlatma modunu değiştir
  - `Ctrl + Alt + F3` — Işıkları anında aç / kapat
- **Sıfır Yük Mimarisi:** Sabit modlarda `%0` CPU kullanımı, yalnızca gerektiğinde yüklenen Ses/CPU motorları, mikro tamponlu Ambilight ve gecikmeli düşük öncelikli Windows başlangıcı.
- **10 Dil (Otomatik Algılama):** Windows sistem dilini otomatik algılar (`TR, EN, DE, FR, ES, PT, RU, JA, KO, ZH`).

## Kurulum (Windows)

**[Releases](https://github.com/RRechz/Force-RGB-Studio/releases)** sayfasından indirebilirsin:
- **`ForceRgbStudio-Setup.exe`** — Doğrudan Windows kurulum dosyası (Başlat Menüsü, Masaüstü kısayolu ve Program Ekle/Kaldır desteği).
- **`ForceRgbStudio.exe`** — Tek dosya taşınabilir `.exe` (tüm fontlar gömülü, kurulum gerektirmez).

> **Gereksinim:** Windows 10/11 ve bilgisayarında Bluetooth'un açık olması yeterlidir. Manuel Bluetooth eşleştirmesi gerekmez.

## Kaynaktan Derleme

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

## Yapılacaklar (To-Do)

- [ ] **Linux için resmi destek** (yerel BlueZ D-Bus BLE katmanı ve masaüstü arayüzü)
- [ ] Genişletilmiş oyun profilleri ve topluluk tarafından doğrulanan yeni kontrolcü modelleri
- [ ] Steam AppID tabanlı otomatik oyun algılama

## Geliştirici & Lisans

Bu projenin tüm hakları **Mustafa Burak Özcan ([RRechz](https://github.com/RRechz))**'a aittir.

**[Zorunlu Atıflı MIT Lisansı](../LICENSE)** ile lisanslanmıştır. Kodu inceleyebilir, klonlayabilir, kendin için değiştirebilir ve modifiye edilmiş halini ayrı bir depoda paylaşabilirsin — **ancak projenin orijinal sahibinin Mustafa Burak Özcan (RRechz) olduğunu açıkça belirtmek zorundasın**.
