# Force RGB Studio

**GamePower Force RGB 및 KeyLinker 호환 게임패드를 위한 Windows용 미니멀 초경량 RGB 조명 스튜디오.**

🌐 **언어:** [English](../README.md) · [Türkçe](README.tr.md) · [Deutsch](README.de.md) · [Français](README.fr.md) · [Español](README.es.md) · [Português](README.pt.md) · [Русский](README.ru.md) · [日本語](README.ja.md) · **한국어** · [中文](README.zh.md)

📖 **개발자 문서:** [기술 위키 및 프로토콜 가이드 (WIKI.md)](../WIKI.md)

---

## 개요

**GamePower Force RGB** 같은 서드파티 RGB 컨트롤러는 USB 또는 2.4GHz 연결 시 표준 XInput 모드로 인식되어 PC 소프트웨어나 Steam에서 색상을 제어할 수 없습니다. **Force RGB Studio**는 내장 **BLE GATT** 채널로 실시간 RGB를 제어하며 입력 지연이나 PC 부하를 주지 않습니다.

## 주요 기능

- **Notion 스타일 미니멀 UI:** 고정 크기 창, **라이트 / 다크 / 다이나믹** 테마.
- **실시간 미리보기 & HSV 컬러 휠:** 실제 **하드웨어 밝기 제어 (`0%–100%`)**, HEX 입력, 빠른 팔레트.
- **9가지 조명 모드:** 단색, 숨쉬기, 레인보우, 듀얼 펄스, 불꽃, 오디오 반응, CPU 사용량, 화면 앰비라이트, 끄기.
- **Steam & 게임 자동 프로필** 및 전역 단축키 (`Ctrl + Alt + F1/F2/F3`).
- **10개 언어 지원 (Windows 시스템 언어 자동 감지).**

## 설치 (Windows)

**[Releases](https://github.com/RRechz/Force-RGB-Studio/releases)** 페이지에서 다운로드:
- **`ForceRgbStudio-Setup.exe`** — Windows 직접 설치 프로그램.
- **`ForceRgbStudio.exe`** — 단일 파일 포터블 실행 파일.

## 향후 계획 (To-Do)

- [ ] **Linux 공식 지원** (네이티브 BlueZ D-Bus BLE 전송 및 데스크톱 UI)
- [ ] 추가 게임 프로필 및 커뮤니티 검증 컨트롤러 모델 확대
- [ ] Steam AppID 자동 인식

## 제작자 및 라이선스

**Mustafa Burak Özcan ([RRechz](https://github.com/RRechz))** 단독 제작 및 소유.  
**[저작자 표시 필수 MIT 라이선스](../LICENSE)**를 따릅니다. 코드를 열람, 복제, 수정하여 별도 저장소에 공유할 수 있으나, **원저작자가 Mustafa Burak Özcan (RRechz)임을 반드시 명시해야 합니다**.
