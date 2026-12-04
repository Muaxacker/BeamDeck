# BeamDeck Architecture

```mermaid
flowchart LR
    subgraph Mobile["Mobile Client (Browser PWA or Capacitor Android APK)"]
        UI["React + Tailwind UI\n(7 Layouts, Notes, Previews, Laser Pad)"]
        WS_C["WebSocket Client + Acks\n+ WakeLock + Volume Bridge"]
        UI <--> WS_C
    end

    subgraph PC["Windows Desktop Host (BeamDeck.Desktop .NET 11)"]
        Tray["System Tray + QR Pairing\n(PairingService, UpdateChecker)"]
        Kestrel["Embedded Kestrel (:5178 HTTP / :5177 HTTPS)\nStatic PWA + /ws + /api/slides + /api/health"]
        Hub["WebSocketHub\n(Per-client SemaphoreSlim, Fragmentation, Rate Limit)"]
        STA["StaDispatcher (Dedicated COM STA Thread)"]
        PPT["PowerPointBridge + Win32 Input\n+ LaserOverlayForm"]

        Tray --> Kestrel
        Kestrel --> Hub
        Hub --> STA
        STA --> PPT
    end

    WS_C <-->|"LAN Wi-Fi / Hotspot\nws://<PC-IP>:5178/ws?token=..."| Kestrel
    UI -->|"HTTP GET /api/slides/{n}.png"| Kestrel
```

## Key Design Decisions
- **Dedicated STA COM Thread (`StaDispatcher`):** PowerPoint COM automation runs sequentially on a single STA thread, preventing cross-thread COM crashes and `RPC_E_CALL_REJECTED` races.
- **Per-Client WebSocket Serialization (`WebSocketHub`):** Each connected client owns a `ClientSession` with a `SemaphoreSlim(1, 1)` send lock, ensuring broadcasts and command acknowledgements never overlap on the same socket.
- **Presentation Identity Cache:** Exported slide PNGs are stored under `%TEMP%\BeamDeck\slides\<sha256(FullName|LastWriteTimeUtc)>` so switching presentations or modifying a file never serves stale slides.
- **Centralized Configuration (`AppConfig`):** Ports, limits, timeouts, and version reporting are defined in one place.
