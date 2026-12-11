# Force RGB Studio

**Studio d'éclairage RGB minimaliste et ultra-léger pour GamePower Force RGB et manettes compatibles KeyLinker sous Windows.**

🌐 **Langues :** [English](../README.md) · [Türkçe](README.tr.md) · [Deutsch](README.de.md) · **Français** · [Español](README.es.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [中文](README.zh.md)

📖 **Documentation développeur :** [Wiki Technique & Protocole (WIKI.md)](../WIKI.md)

---

## Aperçu

Les manettes RGB tierces telles que la **GamePower Force RGB** se connectent en USB ou 2,4 GHz en mode XInput standard, où aucun logiciel PC ne peut modifier l'éclairage. **Force RGB Studio** communique directement via le canal **BLE GATT** intégré tout en jouant en filaire ou 2,4 GHz — sans latence ni charge CPU.

## Fonctionnalités

- **Interface minimaliste style Notion :** Fenêtre à taille fixe avec thèmes **Clair**, **Sombre** et **Dynamique** (adaptatif au RGB).
- **Aperçu en direct & Roue HSV :** Roue chromatique, double couleur, code HEX, palette rapide et **luminosité matérielle réelle (`0%–100%`)**.
- **9 modes d'éclairage :** Fixe, Respiration, Arc-en-ciel, Double couleur, Feu, Réactif audio, Charge CPU, Ambilight écran et Éteint.
- **Profils automatiques Steam & Jeux :** Change la couleur automatiquement au lancement d'un jeu.
- **Raccourcis globaux :** `Ctrl + Alt + F1` (Profil), `Ctrl + Alt + F2` (Mode), `Ctrl + Alt + F3` (Allumer/Éteindre).
- **Architecture zéro charge :** `0%` CPU en mode fixe et démarrage Windows différé basse priorité.
- **10 langues (détection automatique du système).**

## Installation (Windows)

Téléchargez depuis **[Releases](https://github.com/RRechz/Force-RGB-Studio/releases)** :
- **`ForceRgbStudio-Setup.exe`** — Installateur Windows direct.
- **`ForceRgbStudio.exe`** — Exécutable portable autonome (fichier unique).

## Feuille de route (To-Do)

- [ ] **Support officiel de Linux** (transport BLE BlueZ D-Bus natif & interface bureau)
- [ ] Nouveaux profils de jeux et modèles de manettes compatibles
- [ ] Détection automatique par Steam AppID

## Auteur & Licence

Créé et détenu exclusivement par **Mustafa Burak Özcan ([RRechz](https://github.com/RRechz))**.  
Distribué sous **[Licence MIT avec attribution obligatoire](../LICENSE)**. Vous pouvez consulter, cloner, modifier et republier le code dans un autre dépôt — **à condition de mentionner clairement Mustafa Burak Özcan (RRechz) comme auteur original**.
