# Privacy Policy

**BeamDeck** is a local-network tool with **no cloud backend, no accounts, and no telemetry**.

## What Stays Strictly Local
- Presentation filenames, slide counts, speaker notes, and exported slide preview PNGs stay on your Windows PC and are served only to paired devices on your local network.
- Exported slide preview PNGs are stored temporarily in `%TEMP%\BeamDeck\slides\` and cleaned up when switching presentations.
- Diagnostic logs are stored locally in `%LocalAppData%\BeamDeck\logs\beamdeck.log` and **never** record pairing tokens or speaker notes.
- Mobile preferences (last host, layout, font size, laser size/sensitivity, haptics, wake lock) are stored only in local browser/WebView `localStorage`.

## External Network Requests
BeamDeck makes external HTTPS requests **only** for:
1. **Update Checks:** Querying `https://api.github.com/repos/Muaxacker/BeamDeck/releases/latest` (and downloading release installers/APKs from GitHub when you choose to update).
