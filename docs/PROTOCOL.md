# PPTControl Local Protocol Specification

## Transport
- **HTTP Base:** `http://<PC_LAN_IP>:5177`
- **WebSocket:** `ws://<PC_LAN_IP>:5177/ws?token=<SESSION_TOKEN>`

## HTTP Endpoints
- `GET /` — Serves the Mobile PWA (`wwwroot/index.html`)
- `GET /api/health` — Returns `{ "status": "ok", "machine": "DESKTOP-...", "version": "1.0.0" }`
- `GET /api/slides/{index}.png?token=<SESSION_TOKEN>` — Serves exported PNG thumbnail for slide `index` (1-based)

## WebSocket Messages

### Desktop → Mobile (`state`)
```json
{
  "type": "state",
  "machineName": "DESKTOP-CPDPJE6",
  "app": "powerpoint",
  "fileName": "Presentation.pptx",
  "inSlideshow": false,
  "currentSlide": 1,
  "totalSlides": 15,
  "notes": "Speaker notes for the current slide...",
  "laserActive": false
}
```

### Mobile → Desktop (`command`)
```json
{ "type": "command", "action": "next" }
{ "type": "command", "action": "prev" }
{ "type": "command", "action": "start" }
{ "type": "command", "action": "startCurrent" }
{ "type": "command", "action": "end" }
{ "type": "command", "action": "first" }
{ "type": "command", "action": "blackScreen" }
{ "type": "command", "action": "goto", "slide": 4 }
{ "type": "command", "action": "laserToggle", "active": true }
{ "type": "command", "action": "laserMove", "dx": 10, "dy": -6 }
```
