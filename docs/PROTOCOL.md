# BeamDeck Local Protocol Specification

## Transport
- **Primary HTTP / WebSocket (LAN):** `http://<PC_LAN_IP>:5178` / `ws://<PC_LAN_IP>:5178/ws?token=<SESSION_TOKEN>`
- **Optional HTTPS / WSS (Self-Signed):** `https://<PC_LAN_IP>:5177` / `wss://<PC_LAN_IP>:5177/ws?token=<SESSION_TOKEN>`

## HTTP Endpoints
- `GET /` — Serves the Mobile PWA (`wwwroot/index.html`)
- `GET /api/health` — Returns `{ "status": "ok", "machine": "...", "version": "1.0.5", "connectedClients": 1 }`
- `GET /api/slides/{index}.png?token=<SESSION_TOKEN>` — Serves exported PNG thumbnail for slide `index` (1-based)

## WebSocket Messages (Max 16 KB, UTF-8 JSON)

### Desktop → Mobile (`state`)
```json
{
  "type": "state",
  "machineName": "DESKTOP-CPDPJE6",
  "app": "powerpoint",
  "fileName": "Presentation.pptx",
  "inSlideshow": true,
  "currentSlide": 1,
  "totalSlides": 15,
  "notes": "Speaker notes for the current slide...",
  "laserActive": false
}
```

### Mobile → Desktop (`command`)
```json
{ "type": "command", "commandId": "abc123", "action": "next" }
{ "type": "command", "commandId": "abc124", "action": "goto", "slide": 4 }
{ "type": "command", "commandId": "abc125", "action": "laserToggle", "active": true }
{ "type": "command", "commandId": "abc126", "action": "laserMove", "dx": 10, "dy": -6 }
{ "type": "command", "commandId": "abc127", "action": "laserSize", "size": 36 }
```
Supported `action` values: `next`, `prev`, `start`, `startCurrent`, `end`, `first`, `blackScreen`, `goto`, `laserToggle`, `laserMove`, `laserSize`, `leftClick`, `rightClick`.

### Desktop → Mobile (`command_result`)
```json
{
  "type": "command_result",
  "commandId": "abc124",
  "success": true,
  "message": "Moved to slide 4."
}
```
