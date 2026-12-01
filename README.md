# BeamDeck

**Open-source, zero-paywall wireless presentation remote for Windows + Mobile.**  
Scan a QR code from your PC and control PowerPoint, PDFs, Google Slides, or Canva straight from your phone's browser—no App Store download or subscription required.

## Features
- **Instant QR Pairing:** Auto-opens a local QR code on launch with an in-app full-screen live QR scanner.
- **All Features Free & Unlocked:**
  - **Speaker Notes** with `A−` / `A+` font scaling
  - **Slide Previews Drawer** & tap-to-jump to any slide
  - **7 Flexible Layouts** (*Remote*, *Notes*, *Current Slide*, *Current + Notes*, *Next + Notes*, *Current + Next*, *Current + Next + Notes*)
  - **Glowing Red Laser Pointer** on Windows with adjustable **Laser Size**, **Sensitivity**, left-click tap, and right-click hold
  - **Universal Keyboard Fallback** so navigation & laser pointer still work with PDFs, Google Slides, and Canva
  - **Screen Wake Lock**, **Haptic Feedback**, and **Start with Windows** tray option

## 2-Step Quick Start (End Users)
1. Download `BeamDeck-win-x64.exe` from **Releases** and run it (click **Allow Firewall** in the pairing window if your phone can't reach port `5177`).
2. Scan the QR code with your phone on the same Wi-Fi or mobile hotspot (tap **Advanced → Proceed** once for the local self-signed HTTPS certificate), then tap **Add to Home Screen** in Chrome for a full-screen app experience.

## Build from Source
Requirements: **Node.js 20+** and **.NET 11 SDK** on Windows.

```powershell
npm --prefix mobile install
npm run build:all
npm run run:desktop
```

To package a single portable `.exe` into `release/`:
```powershell
npm run publish:desktop
```

## Troubleshooting (Wi-Fi / Hotspot)
- Both your phone and PC must be on the same Wi-Fi network, or connect your PC to your phone's **Mobile Hotspot** (works 100% offline with mobile data turned off).
- If the phone cannot connect, right-click the **BeamDeck** tray icon → **Allow Windows Firewall (Port 5177)**.

## License
[MIT](LICENSE)
