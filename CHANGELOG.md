# Changelog

All notable changes to **BeamDeck** are documented here.

## [Unreleased] - Hardening & Open-Source Maturity (`feature/beamdeck-reliability-and-open-source`)
### Added
- Dedicated STA COM dispatcher (`StaDispatcher`) for serialized PowerPoint COM automation.
- Per-client WebSocket `SemaphoreSlim` send synchronization, fragmented message reconstruction, 16 KB message cap, binary frame rejection, and rate limiting.
- Command acknowledgements (`commandId` / `command_result`) with timeout and error toast feedback on Mobile.
- Laser pointer ownership, disconnect cleanup, and 2-minute inactivity timeout.
- Named Windows `Mutex` + `EventWaitHandle` single-instance handling (replacing process termination).
- Token rotation & "Rotate token & disconnect all" tray action (`PairingService`).
- SHA-256 checksum verification (`SHA256SUMS.txt`) for Windows in-place updates and release artifacts.
- Semantic version comparison (`SemanticVersion` on Desktop, `semver.ts` on Mobile).
- Automated xUnit test suite (`desktop.Tests`) and Vitest unit tests (`mobile/src/__tests__`).
- Full security, privacy, architecture, sustainability, and manual testing documentation.

## [v1.0.5] - 2026-12-02
- Removed Android WebView camera play-triangle flash and sped up QR scanning with 720p center-crop.
- Clean WebSocket disconnect (`code 1000`), balanced Connect layout, and **Check for updates** in Settings.

## [v1.0.4] - 2026-12-02
- Fixed Capacitor WebSocket `ws://` protocol resolution and `<video autoPlay>` for live QR scanning.

## [v1.0.3] - 2026-12-02
- Reduced Windows and Android release sizes (`--self-contained false`, R8 `minifyEnabled` + `shrinkResources`).

## [v1.0.2] - 2026-12-02
- Added signed Android Release APK support (`assembleRelease`).

## [v1.0.1] - 2026-12-01
- Added Windows silent in-place auto-updater (`UpdateChecker`), Android update banner, and single-instance port fix.

## [v1.0.0] - 2026-12-01
- Initial open-source release of BeamDeck (Windows Desktop + Mobile PWA + Inno Setup + Capacitor Android).
