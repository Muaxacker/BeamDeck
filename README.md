<p align="center">
  <img src="mobile/public/icon.svg" alt="BeamDeck Logo" width="84" />
</p>

<h1 align="center">BeamDeck</h1>

<p align="center">
  <strong>BeamDeck is a free, open-source, browser-first presentation remote that lets you control Windows presentations from your phone over a local network—with no mobile app installation, account, or cloud dependency.</strong>
</p>

---

## Main Features
- **Instant QR Pairing:** Auto-opens a local QR code on launch; scan with any phone camera or the optional Android APK.
- **All Essential Features Free & Unlocked:**
  - **Speaker Notes** with `A−` / `A+` font scaling
  - **Slide Previews Drawer** & tap-to-jump to any slide
  - **7 Flexible Layouts** (*Remote*, *Notes*, *Current Slide*, *Current + Notes*, *Next + Notes*, *Current + Next*, *Current + Next + Notes*)
  - **Glowing Red Laser Pointer** on Windows with adjustable **Laser Size**, **Sensitivity**, left-click tap, and right-click hold
  - **Universal Keyboard Fallback** for PDFs, Google Slides, and Canva (`Left`/`Right`/`F5`/`Esc`/`Home`)
  - **Android Volume Button Navigation** (active only during slideshows when enabled)
  - **Screen Wake Lock**, **Haptic Feedback**, and **Start with Windows** tray option

---

## Screenshots

> *Demo Video: Coming soon — watch this space for a walkthrough video.*

### Desktop Companion & Instant QR Pairing
<p align="center">
  <img src="docs/screenshots/01-desktop-qr.png" alt="BeamDeck Desktop QR Pairing" width="300" />
</p>

### Mobile Remote Experience

| Connect & Scan QR | Ready to Present | Speaker Notes + Remote |
| :---: | :---: | :---: |
| <img src="docs/screenshots/02-mobile-connect.png" alt="Connect Screen" width="220" /> | <img src="docs/screenshots/03-mobile-ready.png" alt="Ready to Present" width="220" /> | <img src="docs/screenshots/04-mobile-notes.png" alt="Speaker Notes and Remote" width="220" /> |

| 7 Flexible Layouts | Slide Previews Drawer | Glowing Laser Pointer |
| :---: | :---: | :---: |
| <img src="docs/screenshots/05-mobile-layouts.png" alt="Layout Picker" width="220" /> | <img src="docs/screenshots/06-mobile-previews.png" alt="Slide Previews Drawer" width="220" /> | <img src="docs/screenshots/07-mobile-laser.png" alt="Laser Pointer Touchpad" width="220" /> |

---

## Architecture

```mermaid
flowchart LR
    Phone["Mobile Phone\n(Browser PWA or Android APK)"] <-->|"LAN Wi-Fi / Hotspot\nws://<PC-IP>:5178/ws?token=..."| Kestrel["Embedded Kestrel (:5178)\nWebSocketHub + Static PWA"]
    Kestrel --> STA["Dedicated STA COM Thread"]
    STA --> PPT["PowerPoint COM + Win32 Input\n+ LaserOverlayForm"]
```

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) and [docs/PROTOCOL.md](docs/PROTOCOL.md) for full details.

---

## Installation & Quick Start

### Prerequisites (Windows)
- **Windows 10 / 11 (x64)** — **No `.NET` or external runtime installation required** (self-contained installer).

### 2-Step Quick Start
1. **PC:** Download and run **`BeamDeck-Setup.exe`** from [Releases](https://github.com/Muaxacker/BeamDeck/releases) (automatically configures the Private Windows Firewall rule for TCP ports `5177–5178`).
2. **Phone (Choose Either Option):**
   - **Browser (Zero Install):** Scan the QR code with your phone camera — opens immediately over `http://` with **zero browser warnings**.
   - **Android APK (Optional):** Install **`BeamDeck.apk`** from [Releases](https://github.com/Muaxacker/BeamDeck/releases) for an instant live in-app QR scanner and **hardware volume-button slide control**.

---

## Compatibility Matrix

| Component | Support Level | Notes |
| :--- | :--- | :--- |
| **Windows 10 / 11 (x64)** | Full | Self-contained (`BeamDeck-Setup.exe`); no prerequisites |
| **Microsoft PowerPoint (Desktop)** | Full Integration | Slide previews, speaker notes, goto slide, laser pointer |
| **PDF / Google Slides / Canva** | Keyboard Fallback | Next/Prev/Start/End/Blank Screen/Laser; no notes or previews |
| **Android 9+ (APK or Chrome)** | Full | Volume-button navigation requires the Android APK |
| **iOS Safari / Chrome** | Browser PWA | Works over `http://` QR scan; Wake Lock depends on iOS version |
| **Local Network** | Required | Same Wi-Fi, Phone Hotspot, or Bluetooth Tethering |

---

## Privacy & Security
- **100% Local Control:** No cloud servers, no accounts, and no telemetry.
- **Pairing Tokens:** Each session generates a 128-bit random token validated in constant time. You can rotate the token and disconnect all devices anytime from the tray menu (**Rotate token & disconnect all**).
- **Network Safety:** Local HTTP/WS (`5178`) is unencrypted on the LAN; avoid untrusted public Wi-Fi and use a personal hotspot instead. See [SECURITY.md](SECURITY.md), [docs/PRIVACY.md](docs/PRIVACY.md), and [docs/NETWORK_SECURITY.md](docs/NETWORK_SECURITY.md).

---

## Troubleshooting
- **Phone can't connect:** Ensure both devices are on the same Wi-Fi, or connect your PC to your phone's **Mobile Hotspot** (works offline with mobile data off). Right-click the **BeamDeck** tray icon → **Allow Private Firewall (Port 5178)**.
- **Check logs:** Diagnostic logs (without tokens or notes) are saved at `%LocalAppData%\BeamDeck\logs\beamdeck.log`.

---

## Contributing & Sustainability
- Contributions are welcome! See [CONTRIBUTING.md](CONTRIBUTING.md), [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md), [docs/DEVELOPMENT_SETUP.md](docs/DEVELOPMENT_SETUP.md), and [docs/MANUAL_TESTING.md](docs/MANUAL_TESTING.md).
- BeamDeck is 100% free and open source. If it helps your presentations or classroom, voluntary support is welcome via [GitHub Sponsors](https://github.com/sponsors/Muaxacker). See [docs/SUSTAINABILITY.md](docs/SUSTAINABILITY.md) for transparency details.

## License
[MIT](LICENSE)
