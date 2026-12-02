# Development Setup

## Prerequisites
- **Windows 10 / 11** (for Desktop host & PowerPoint COM automation)
- **.NET 11 SDK** (`dotnet --version`)
- **Node.js 24+** (`node --version`)
- **Optional (for local Android APK builds):** Java 21 + Android SDK

## 1. Install Mobile Dependencies
```powershell
npm --prefix mobile install
```

## 2. Run Automated Tests
```powershell
# Mobile unit tests (Vitest)
npm --prefix mobile test

# Desktop unit & integration tests (xUnit)
dotnet test desktop.Tests/BeamDeck.Desktop.Tests.csproj -c Release
```

## 3. Build & Run Locally
```powershell
# Build Mobile PWA into desktop/wwwroot and compile Desktop
npm run build:all

# Launch BeamDeck Desktop (system tray + server)
npm run run:desktop
```

## 4. Sync Capacitor Android Project
```powershell
cd mobile
npm run build
npx cap sync android
```
