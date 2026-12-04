# Network Security Guide

## How Pairing Works
1. On startup, BeamDeck Desktop generates a random 128-bit pairing token (`PairingService`).
2. Only HTTP/WebSocket requests presenting a matching token (validated in constant time) can connect to `/ws` or fetch `/api/slides/{index}.png`.
3. You can rotate the token and disconnect all connected devices at any time from the Desktop tray menu: **Rotate token & disconnect all**.

## Required Local Network Access
- **TCP Port `5178` (HTTP / WebSocket):** Primary local-network endpoint for mobile browsers and the Android APK.
- **TCP Port `5177` (HTTPS / WSS):** Optional local self-signed HTTPS endpoint.
- Both devices must be on the same subnet (Wi-Fi, Ethernet, Phone Mobile Hotspot, or Bluetooth Tethering).

## Firewall & Public Wi-Fi Risks
- **Prefer Private Networks:** The Windows installer and Desktop **Allow Firewall** button configure Windows Firewall for **Private** network profiles by default.
- **Avoid Untrusted Public Wi-Fi:** Because local `http://`/`ws://` traffic is not encrypted on the wire, avoid pairing on shared public Wi-Fi (airports, cafés). Use your phone's **Mobile Hotspot** (even with mobile data off) or **Bluetooth Tethering** when presenting away from a trusted network.
- **Android Cleartext Traffic:** `usesCleartextTraffic="true"` is enabled in the Android APK solely to allow local LAN `http://`/`ws://` connections to your PC.
