# Contributing to BeamDeck

Thanks for your interest in improving **BeamDeck**!

## Project Layout
- `desktop/` — Windows system-tray host, embedded Kestrel HTTPS/WebSocket server, PowerPoint COM bridge, and native laser pointer overlay (`.NET 11`).
- `mobile/` — Mobile-first PWA remote (`React 19 + TypeScript + Vite + Tailwind CSS v4`), built into `desktop/wwwroot/`.
- `docs/PROTOCOL.md` — Local WebSocket and HTTP API contract.

## Local Development
1. Install mobile dependencies:
   ```powershell
   npm --prefix mobile install
   ```
2. Build everything:
   ```powershell
   npm run build:all
   ```
3. Run the Desktop host:
   ```powershell
   npm run run:desktop
   ```

## Pull Requests
- Keep changes focused and test `npm run build:all` before submitting.
- Avoid committing `bin/`, `obj/`, `node_modules/`, or `desktop/wwwroot/`.
