# Force RGB Studio

**Estudio minimalista y ultraligero de iluminación RGB para GamePower Force RGB y mandos compatibles con KeyLinker en Windows.**

🌐 **Idiomas:** [English](../README.md) · [Türkçe](README.tr.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · **Español** · [Português](README.pt.md) · [Русский](README.ru.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [中文](README.zh.md)

📖 **Documentación técnica:** [Wiki Técnico y Protocolo (WIKI.md)](../WIKI.md)

---

## Descripción

Muchos mandos RGB como **GamePower Force RGB** se conectan a Windows por USB o 2.4GHz en modo XInput estándar, donde el software de PC o Steam no puede cambiar sus luces. **Force RGB Studio** controla la iluminación en tiempo real mediante el canal **BLE GATT** del mando mientras juegas por cable o 2.4GHz, con consumo de CPU prácticamente nulo.

## Características

- **UI Minimalista estilo Notion:** Tamaño fijo con temas **Claro**, **Oscuro** y **Dinámico** (adaptable al color RGB).
- **Vista en vivo y Rueda HSV:** Selector de color, doble color, HEX, paleta rápida y **brillo por hardware (`0%–100%`)**.
- **9 modos de luz:** Fijo, Respiración, Arcoíris, Pulso doble, Fuego, Reactivo al audio, Carga CPU, Ambilight de pantalla y Apagado.
- **Perfiles automáticos de Steam y juegos:** Cambia el color al iniciar un juego y restaura el escritorio al cerrarlo.
- **Atajos globales:** `Ctrl + Alt + F1` (Perfil), `Ctrl + Alt + F2` (Modo), `Ctrl + Alt + F3` (Encender/Apagar).
- **10 idiomas (detección automática del sistema).**

## Instalación (Windows)

Descarga desde **[Releases](https://github.com/RRechz/Force-RGB-Studio/releases)**:
- **`ForceRgbStudio-Setup.exe`** — Instalador directo para Windows.
- **`ForceRgbStudio.exe`** — Ejecutable portátil de un solo archivo.

## Pendientes (To-Do)

- [ ] **Soporte oficial para Linux** (transporte BLE nativo BlueZ D-Bus e interfaz de escritorio)
- [ ] Más perfiles de juegos y compatibilidad con nuevos modelos
- [ ] Detección automática por Steam AppID

## Autor y Licencia

Creado y propiedad exclusiva de **Mustafa Burak Özcan ([RRechz](https://github.com/RRechz))**.  
Bajo **[Licencia MIT con atribución obligatoria](../LICENSE)**. Puedes ver, clonar, modificar y compartir versiones modificadas en tu propio repositorio — **siempre que indiques claramente que el proyecto original pertenece a Mustafa Burak Özcan (RRechz)**.
