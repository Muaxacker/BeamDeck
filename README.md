<p align="center">
  <img src="mobile/public/icon.svg" alt="BeamDeck Logo" width="84" />
</p>

<h1 align="center">BeamDeck</h1>

<p align="center">
  <strong>Open-source, zero-paywall wireless presentation remote for Windows + Mobile.</strong><br/>
  Scan a QR code from your PC and control PowerPoint, PDFs, Google Slides, or Canva straight from your phone's browser—no App Store download or subscription required.
</p>

---

## Screenshots

### Desktop Companion & Instant QR Pairing
<p align="center">
  <img src="docs/screenshots/01-desktop-qr.png" alt="BeamDeck Desktop QR Pairing" width="300" />
</p>

### Mobile Remote Experience (All Features Unlocked)

| Connect & Scan QR | Ready to Present | Speaker Notes + Remote |
| :---: | :---: | :---: |
| <img src="docs/screenshots/02-mobile-connect.png" alt="Connect Screen" width="220" /> | <img src="docs/screenshots/03-mobile-ready.png" alt="Ready to Present" width="220" /> | <img src="docs/screenshots/04-mobile-notes.png" alt="Speaker Notes and Remote" width="220" /> |

| 7 Flexible Layouts | Slide Previews Drawer | Glowing Laser Pointer |
| :---: | :---: | :---: |
| <img src="docs/screenshots/05-mobile-layouts.png" alt="Layout Picker" width="220" /> | <img src="docs/screenshots/06-mobile-previews.png" alt="Slide Previews Drawer" width="220" /> | <img src="docs/screenshots/07-mobile-laser.png" alt="Laser Pointer Touchpad" width="220" /> |

---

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
1. **PC:** Download and run **`BeamDeck-Setup.exe`** from **Releases** (automatically configures Windows Firewall so there are no security popups).
2. **Phone (Choose Either Option):**
   - **Zero-Install Browser:** Scan the QR code with your phone camera — opens immediately over `http://` with **zero browser warnings**.
   - **Android App (Recommended):** Install **`BeamDeck.apk`** from **Releases** for an instant live in-app QR scanner and **hardware volume-button slide control**.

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
