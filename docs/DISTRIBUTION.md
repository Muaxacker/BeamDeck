# Distribution Guide (winget & F-Droid)

Ready-to-submit manifests for **v1.0.6** are located in `packaging/`:

## 1. Microsoft `winget` (`microsoft/winget-pkgs`)
1. Fork `https://github.com/microsoft/winget-pkgs`.
2. Copy the three files from `packaging/winget/` into your fork at:
   `manifests/m/Muaxacker/BeamDeck/1.0.6/`
3. Open a Pull Request to `microsoft/winget-pkgs`. Once merged, Windows users can install with:
   ```powershell
   winget install Muaxacker.BeamDeck
   ```

## 2. F-Droid (`fdroid/fdroiddata` on GitLab)
1. Fork **`https://gitlab.com/fdroid/fdroiddata`** (on GitLab, not GitHub).
2. Copy `packaging/fdroid/com.beamdeck.app.yml` into `metadata/com.beamdeck.app.yml` in your fork.
3. Open a Merge Request on GitLab (`https://gitlab.com/fdroid/fdroiddata/-/merge_requests`).

## 3. Demo Video & Sponsorship Links
- **Demo Video:** Record a 30–60s clip (QR scan → PowerPoint notes → slide previews → laser pointer), upload it to YouTube or a GitHub issue/PR, and replace the placeholder line in `README.md`.
- **Donations (Optional):** Enable **GitHub Sponsors** (or create a **Ko-fi** page), then add your verified link to `README.md` and `docs/SUSTAINABILITY.md`.
