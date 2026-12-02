# Manual Testing Checklist

Automated CI tests cover command validation, pairing/token rotation, semantic versioning, and WebSocket hub concurrency/fragmentation. The following scenarios require a real Windows PC, Microsoft PowerPoint, and an Android device:

## Desktop & Installer
- [ ] Run `BeamDeck-Setup.exe` on a clean Windows 10/11 machine (verify `.NET 11 Desktop Runtime` prompt or preinstalled launch).
- [ ] Verify Windows Firewall rule (`BeamDeck Desktop`, Private profile, TCP `5177-5178`) is created on install and removed on uninstall.
- [ ] Launch a second instance of `BeamDeck.Desktop.exe` and verify the existing QR window comes to the front instead of starting a second server.
- [ ] Test **Start with Windows** tray toggle and **Rotate token & disconnect all**.
- [ ] Test **Check for updates** against a newer GitHub Release with `SHA256SUMS.txt`.

## PowerPoint & Universal Keyboard Fallback
- [ ] Open a `.pptx` file, start slideshow, advance/go back, jump via **Slide Previews**, verify **Speaker Notes (`A−`/`A+`)**, and test **End Slideshow**.
- [ ] Switch between two `.pptx` files with the same filename in different folders; verify slide previews refresh cleanly.
- [ ] Close PowerPoint mid-presentation; verify Desktop recovers without crashing and switches to Universal Keyboard Mode.
- [ ] Test Universal Keyboard Mode on a PDF viewer or browser presentation (`Google Slides` / `Canva`), confirming `Start from Current Slide` and `Goto` return clear unsupported messages.

## Mobile & Android APK
- [ ] Scan QR code with live camera (verify no gray play-triangle flash).
- [ ] Test **Disconnect** (verify no `code 1006` error banner) and **Reconnect**.
- [ ] Toggle **Laser Pointer** on, drag across screen, adjust **Laser Size** & **Sensitivity**, then disconnect phone abruptly (Wi-Fi off) and verify the desktop laser overlay turns off.
- [ ] Test hardware **Volume Up / Volume Down** during an active slideshow vs on Connect/Settings screens (normal phone volume should work when not presenting).
- [ ] Switch apps briefly during an active slideshow and return; verify Screen Wake Lock reacquires.
