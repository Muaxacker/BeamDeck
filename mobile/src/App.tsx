import { useEffect, useRef, useState } from 'react';
import {
  Bluetooth,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  Download,
  Monitor,
  MousePointer2,
  Play,
  QrCode,
  Search,
  Settings,
  SkipBack,
  Square,
  Wifi,
  X,
  Check,
  LayoutGrid,
  GalleryVerticalEnd,
  Layers
} from 'lucide-react';
import type { CommandAction, CommandResult, LayoutMode, PresentationState } from './types';
import { LaserPointerModal } from './LaserPointerModal';
import { QrScannerModal } from './QrScannerModal';
import { isNewerVersion } from './utils/semver';
import { buildWsUrl } from './utils/pairing';

declare const __APP_VERSION__: string;
declare global {
  interface Window {
    BeamDeckNative?: {
      setPresentationControlActive?: (active: boolean) => void;
    };
  }
}

const LAYOUT_OPTIONS: { id: LayoutMode; label: string }[] = [
  { id: 'remote', label: 'Remote' },
  { id: 'notes', label: 'Notes' },
  { id: 'current', label: 'Current Slide' },
  { id: 'current_notes', label: 'Current + Notes' },
  { id: 'next_notes', label: 'Next + Notes' },
  { id: 'current_next', label: 'Current + Next' },
  { id: 'current_next_notes', label: 'Current + Next + Notes' }
];

function formatElapsed(seconds: number): string {
  const m = Math.floor(seconds / 60);
  const s = seconds % 60;
  return `${m}:${s.toString().padStart(2, '0')}`;
}

export default function App() {
  const params = new URLSearchParams(window.location.search);
  const demoView = params.get('demo');
  const initialToken = params.get('token') ?? localStorage.getItem('ppt_token') ?? '';

  const [token, setToken] = useState(initialToken);
  const [host, setHost] = useState(
    () =>
      (window.location.host && !window.location.host.startsWith('localhost')
        ? window.location.host
        : localStorage.getItem('beamdeck_host')) || '192.168.1.10:5178'
  );
  const [connectAttempt, setConnectAttempt] = useState(0);
  const [connected, setConnected] = useState(() => Boolean(demoView && demoView !== 'connect'));
  const [connStatus, setConnStatus] = useState<'idle' | 'connecting' | 'error'>('idle');
  const [connError, setConnError] = useState<string | null>(null);
  const [tab, setTab] = useState<'connect' | 'settings'>('connect');
  const [state, setState] = useState<PresentationState | null>(() => {
    if (!demoView || demoView === 'connect') return null;
    return {
      type: 'state',
      machineName: 'DESKTOP-STAGE01',
      app: 'powerpoint',
      fileName: 'Product_Launch_2026.pptx',
      inSlideshow: demoView !== 'ready',
      currentSlide: 3,
      totalSlides: 12,
      notes:
        'Welcome everyone! Today we are unveiling BeamDeck — an open-source wireless presenter built for speed, clarity, and zero paywalls.\n\n• Emphasize instant QR pairing\n• Highlight live speaker notes & laser pointer',
      laserActive: demoView === 'laser'
    };
  });

  // Remote UI state (persisted)
  const [layout, setLayout] = useState<LayoutMode>(
    () => (localStorage.getItem('beamdeck_layout') as LayoutMode) || 'notes'
  );
  const [showSlideButtons, setShowSlideButtons] = useState(true);
  const [showLayoutMenu, setShowLayoutMenu] = useState(() => demoView === 'layouts');
  const [showPreviews, setShowPreviews] = useState(() => demoView === 'previews');
  const [notesFontSize, setNotesFontSize] = useState(
    () => Number(localStorage.getItem('beamdeck_notes_size')) || 18
  );
  const [hapticsEnabled, setHapticsEnabled] = useState(
    () => localStorage.getItem('beamdeck_haptics') !== 'false'
  );
  const [wakeLockEnabled, setWakeLockEnabled] = useState(
    () => localStorage.getItem('beamdeck_wakelock') !== 'false'
  );
  const [volumeNavEnabled, setVolumeNavEnabled] = useState(
    () => localStorage.getItem('beamdeck_volume_nav') !== 'false'
  );
  const [showManual, setShowManual] = useState(false);
  const [laserPadOpen, setLaserPadOpen] = useState(() => demoView === 'laser');
  const [showQrScanner, setShowQrScanner] = useState(false);
  const [elapsedSeconds, setElapsedSeconds] = useState(0);
  const [updateInfo, setUpdateInfo] = useState<{ version: string; apkUrl: string } | null>(null);
  const [checkingUpdate, setCheckingUpdate] = useState(false);
  const [updateStatusMsg, setUpdateStatusMsg] = useState<string | null>(null);
  const [commandToast, setCommandToast] = useState<string | null>(null);

  const wsRef = useRef<WebSocket | null>(null);
  const manualDisconnectRef = useRef(false);
  const pendingCommandsRef = useRef<Map<string, number>>(new Map());
  const toastTimerRef = useRef<number | null>(null);

  const showCommandToast = (msg: string) => {
    setCommandToast(msg);
    if (toastTimerRef.current !== null) window.clearTimeout(toastTimerRef.current);
    toastTimerRef.current = window.setTimeout(() => setCommandToast(null), 2600);
  };

  const buzz = (ms = 15) => {
    if (hapticsEnabled && 'vibrate' in navigator) {
      navigator.vibrate(ms);
    }
  };

  useEffect(() => {
    if (initialToken) {
      localStorage.setItem('ppt_token', initialToken);
    }
    if (params.has('token')) {
      window.history.replaceState({}, '', window.location.pathname);
    }
  }, [initialToken]);

  const checkForUpdates = async (manual = false) => {
    if (demoView) return;
    if (manual) {
      setCheckingUpdate(true);
      setUpdateStatusMsg(null);
    }
    try {
      const r = await fetch('https://api.github.com/repos/Muaxacker/BeamDeck/releases/latest');
      if (!r.ok) throw new Error('Network error');
      const data = await r.json();
      const latest = String(data?.tag_name ?? '').replace(/^v/i, '');
      const apk = data?.assets?.find((a: { name?: string }) => a.name === 'BeamDeck.apk');
      if (latest && isNewerVersion(latest, __APP_VERSION__) && apk?.browser_download_url) {
        setUpdateInfo({ version: latest, apkUrl: apk.browser_download_url });
        if (manual) setUpdateStatusMsg(`Update v${latest} available!`);
      } else if (manual) {
        setUpdateStatusMsg(`You're on the latest version (v${__APP_VERSION__}).`);
      }
    } catch {
      if (manual) setUpdateStatusMsg('Could not check for updates. Check internet.');
    } finally {
      if (manual) setCheckingUpdate(false);
    }
  };

  // Check GitHub Releases for newer BeamDeck Android APK
  useEffect(() => {
    void checkForUpdates(false);
  }, []);

  useEffect(() => {
    if (!token || demoView) return;
    setConnStatus('connecting');
    setConnError(null);

    const wsUrl = buildWsUrl(host, token, window.location.protocol, window.location.hostname);
    const ws = new WebSocket(wsUrl);
    wsRef.current = ws;

    const timeout = window.setTimeout(() => {
      if (ws.readyState !== WebSocket.OPEN) {
        ws.close();
        setConnStatus('error');
        setConnError(`Timed out reaching ${host}. Check Wi-Fi/hotspot and Allow Firewall on your PC.`);
      }
    }, 5000);

    ws.onopen = () => {
      window.clearTimeout(timeout);
      setConnected(true);
      setConnStatus('idle');
      setConnError(null);
    };
    ws.onclose = (ev) => {
      window.clearTimeout(timeout);
      setConnected(false);
      if (manualDisconnectRef.current || ev.code === 1000) {
        manualDisconnectRef.current = false;
        setConnStatus('idle');
        setConnError(null);
      } else {
        setConnStatus('error');
        setConnError((prev) => prev ?? `Disconnected from ${host} (code ${ev.code}).`);
      }
    };
    ws.onerror = () => {
      window.clearTimeout(timeout);
      setConnected(false);
      setConnStatus('error');
      setConnError(`Could not reach ${host}. Check Wi-Fi/hotspot and click Allow Firewall on your PC.`);
    };
    ws.onmessage = (ev) => {
      try {
        const msg = JSON.parse(ev.data) as PresentationState | CommandResult;
        if (msg.type === 'state') {
          setState(msg);
        } else if (msg.type === 'command_result') {
          if (msg.commandId) {
            const tid = pendingCommandsRef.current.get(msg.commandId);
            if (tid !== undefined) {
              window.clearTimeout(tid);
              pendingCommandsRef.current.delete(msg.commandId);
            }
          }
          if (!msg.success && msg.message) {
            showCommandToast(msg.message);
          }
        }
      } catch {
        // Ignore malformed packets
      }
    };

    return () => {
      window.clearTimeout(timeout);
      for (const tid of pendingCommandsRef.current.values()) {
        window.clearTimeout(tid);
      }
      pendingCommandsRef.current.clear();
      ws.close(1000);
    };
  }, [host, token, connectAttempt]);

  // Presentation timer & Screen Wake Lock (with visibility reacquisition) while slideshow is active
  useEffect(() => {
    const active = Boolean(state?.inSlideshow);
    window.BeamDeckNative?.setPresentationControlActive?.(Boolean(active && volumeNavEnabled));

    if (!active) {
      setElapsedSeconds(0);
      return;
    }
    const id = window.setInterval(() => setElapsedSeconds((t) => t + 1), 1000);

    let sentinel: WakeLockSentinel | null = null;
    const acquireWakeLock = () => {
      if (wakeLockEnabled && 'wakeLock' in navigator && document.visibilityState === 'visible') {
        navigator.wakeLock.request('screen').then((s) => {
          sentinel = s;
        }).catch(() => {});
      }
    };

    acquireWakeLock();
    const onVisibility = () => {
      if (document.visibilityState === 'visible') acquireWakeLock();
    };
    document.addEventListener('visibilitychange', onVisibility);

    return () => {
      window.clearInterval(id);
      document.removeEventListener('visibilitychange', onVisibility);
      sentinel?.release().catch(() => {});
      window.BeamDeckNative?.setPresentationControlActive?.(false);
    };
  }, [state?.inSlideshow, wakeLockEnabled, volumeNavEnabled]);

  const sendCommand = (action: CommandAction, extra?: Record<string, unknown>) => {
    if (wsRef.current?.readyState !== WebSocket.OPEN) {
      if (!demoView) showCommandToast('Not connected to BeamDeck Desktop.');
      return;
    }
    const commandId =
      typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function'
        ? crypto.randomUUID().slice(0, 12)
        : `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`;

    if (action !== 'laserMove') {
      const tid = window.setTimeout(() => {
        pendingCommandsRef.current.delete(commandId);
        showCommandToast(`Command '${action}' timed out.`);
      }, 3000);
      pendingCommandsRef.current.set(commandId, tid);
    }

    wsRef.current.send(JSON.stringify({ type: 'command', commandId, action, ...extra }));
  };

  // Hardware volume button slide navigation (Capacitor Android APK)
  useEffect(() => {
    const onVolume = (e: Event) => {
      if (!volumeNavEnabled || !state?.inSlideshow) return;
      const dir = (e as CustomEvent<'next' | 'prev'>).detail;
      if (dir === 'next' || dir === 'prev') {
        buzz();
        sendCommand(dir);
      }
    };
    window.addEventListener('beamdeck-volume', onVolume);
    return () => window.removeEventListener('beamdeck-volume', onVolume);
  }, [volumeNavEnabled, state?.inSlideshow, hapticsEnabled]);

  const slideImgUrl = (index: number) => {
    if (demoView) {
      const svg = `<svg xmlns='http://www.w3.org/2000/svg' width='640' height='360' viewBox='0 0 640 360'><defs><linearGradient id='g' x1='0' y1='0' x2='1' y2='1'><stop offset='0%' stop-color='%232B0B0B'/><stop offset='100%' stop-color='%23160909'/></linearGradient></defs><rect width='640' height='360' fill='url(%23g)'/><rect x='36' y='32' width='120' height='10' rx='5' fill='%23FF5733'/><text x='36' y='96' fill='%23F5F5F5' font-family='Segoe UI, sans-serif' font-size='30' font-weight='700'>Slide ${index}: BeamDeck Demo</text><rect x='36' y='132' width='260' height='150' rx='16' fill='%232A1515' stroke='%23FF5733' stroke-opacity='0.35'/><rect x='324' y='132' width='280' height='150' rx='16' fill='%232A1515' stroke='%23FFFFFF' stroke-opacity='0.12'/><text x='56' y='215' fill='%23E8D8D8' font-family='Segoe UI, sans-serif' font-size='18'>Wireless Presenter</text><text x='346' y='215' fill='%23A89999' font-family='Segoe UI, sans-serif' font-size='18'>Zero Paywalls • MIT</text></svg>`;
      return `data:image/svg+xml;utf8,${svg}`;
    }
    const isRemoteHttpsPage =
      window.location.protocol === 'https:' &&
      window.location.hostname !== 'localhost' &&
      window.location.hostname !== '127.0.0.1';
    const base = isRemoteHttpsPage ? `https://${host}` : `http://${host}`;
    return `${base}/api/slides/${index}.png?token=${encodeURIComponent(token)}`;
  };

  // 1. Disconnected / Pairing Screen
  if (!connected || !state) {
    return (
      <div className="flex flex-col h-dvh justify-between p-5 pt-[max(1.25rem,env(safe-area-inset-top))] pb-[max(1.25rem,env(safe-area-inset-bottom))] max-w-md mx-auto overflow-y-auto">
        {tab === 'connect' ? (
          <div className="space-y-5">
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-2.5">
                <img src="/icon.svg" alt="BeamDeck" className="w-8 h-8 rounded-lg" />
                <h1 className="text-2xl font-bold tracking-tight">BeamDeck</h1>
              </div>
              <span className="text-xs px-2.5 py-1 rounded-full bg-[#2A1515] text-[#FF5733] font-medium">
                Ready
              </span>
            </div>

            {/* Hero Scan QR Action */}
            <button
              onClick={() => setShowQrScanner(true)}
              className="w-full rounded-3xl bg-[#1E1010] border border-[#FF5733]/35 p-6 flex flex-col items-center text-center gap-3 active:scale-[0.98] transition shadow-[0_0_40px_rgba(255,87,51,0.12)]"
            >
              <div className="w-16 h-16 rounded-2xl bg-[#FF5733] text-[#120707] flex items-center justify-center">
                <QrCode className="w-9 h-9" />
              </div>
              <div>
                <p className="font-semibold text-lg">Scan QR Code</p>
                <p className="text-xs text-[#A89999] mt-1">
                  Point your camera at the QR code in BeamDeck Desktop on your PC
                </p>
              </div>
            </button>

            {host && token && (
              <button
                onClick={() => setConnectAttempt((n) => n + 1)}
                disabled={connStatus === 'connecting'}
                className="w-full py-3 rounded-2xl bg-[#2A1515] border border-white/10 text-sm font-semibold active:scale-95 transition flex items-center justify-center gap-2 disabled:opacity-60"
              >
                <Monitor className="w-4 h-4 text-[#FF5733]" />
                {connStatus === 'connecting' ? `Connecting to ${host}...` : `Reconnect to ${host}`}
              </button>
            )}

            {connError && (
              <div className="rounded-2xl bg-[#3A1412] border border-[#FF5733]/40 px-4 py-3 text-xs text-[#FFD6CE]">
                {connError}
              </div>
            )}

            {updateInfo && (
              <a
                href={updateInfo.apkUrl}
                target="_blank"
                rel="noreferrer"
                className="block w-full rounded-2xl bg-[#2A1515] border border-[#FF5733]/40 px-4 py-3 text-xs text-center text-[#FFD6CE]"
              >
                Update available: <span className="font-semibold text-[#FF5733]">v{updateInfo.version}</span> — Tap to download APK
              </a>
            )}

            {/* Collapsible Advanced / Manual Connect */}
            <div className="rounded-2xl bg-[#1E1010] border border-white/10 overflow-hidden">
              <button
                onClick={() => setShowManual((m) => !m)}
                className="w-full flex items-center justify-between px-4 py-3 text-xs text-[#A89999]"
              >
                <span>Advanced / Manual Connect</span>
                <ChevronDown className={`w-4 h-4 transition-transform ${showManual ? 'rotate-180' : ''}`} />
              </button>
              {showManual && (
                <div className="px-4 pb-4 space-y-2.5 border-t border-white/10 pt-3">
                  <input
                    value={host}
                    onChange={(e) => setHost(e.target.value)}
                    placeholder="192.168.1.10:5178"
                    className="w-full rounded-xl bg-[#2A1515] px-3 py-2.5 text-sm outline-none border border-white/10 focus:border-[#FF5733]"
                  />
                  <input
                    value={token}
                    onChange={(e) => {
                      setToken(e.target.value);
                      localStorage.setItem('ppt_token', e.target.value);
                    }}
                    placeholder="Paste pairing token"
                    className="w-full rounded-xl bg-[#2A1515] px-3 py-2.5 text-sm outline-none border border-white/10 focus:border-[#FF5733]"
                  />
                </div>
              )}
            </div>

            {/* Quick Connection Guide (fills layout cleanly) */}
            <div className="rounded-2xl bg-[#1A0D0D] border border-white/5 p-4 space-y-2.5">
              <p className="text-xs font-semibold text-[#E8D8D8]">Quick Start</p>
              <div className="flex items-center gap-2.5 text-xs text-[#A89999]">
                <Wifi className="w-4 h-4 text-[#FF5733] shrink-0" />
                <span>Connect PC &amp; phone to the same Wi-Fi or mobile hotspot</span>
              </div>
              <div className="flex items-center gap-2.5 text-xs text-[#A89999]">
                <Bluetooth className="w-4 h-4 text-[#FF5733] shrink-0" />
                <span>No Wi-Fi? Enable Bluetooth Tethering in phone settings</span>
              </div>
            </div>
          </div>
        ) : (
          <div className="space-y-4">
            <h1 className="text-2xl font-bold">Settings</h1>
            <div className="rounded-2xl bg-[#1E1010] border border-white/10 divide-y divide-white/10">
              <label className="flex items-center justify-between p-4">
                <span>Keep screen awake</span>
                <input
                  type="checkbox"
                  checked={wakeLockEnabled}
                  onChange={(e) => {
                    setWakeLockEnabled(e.target.checked);
                    localStorage.setItem('beamdeck_wakelock', String(e.target.checked));
                  }}
                  className="accent-[#FF5733] w-5 h-5"
                />
              </label>
              <label className="flex items-center justify-between p-4">
                <span>Haptic feedback</span>
                <input
                  type="checkbox"
                  checked={hapticsEnabled}
                  onChange={(e) => {
                    setHapticsEnabled(e.target.checked);
                    localStorage.setItem('beamdeck_haptics', String(e.target.checked));
                  }}
                  className="accent-[#FF5733] w-5 h-5"
                />
              </label>
              <label className="flex items-center justify-between p-4">
                <span>Volume buttons change slides (APK)</span>
                <input
                  type="checkbox"
                  checked={volumeNavEnabled}
                  onChange={(e) => {
                    setVolumeNavEnabled(e.target.checked);
                    localStorage.setItem('beamdeck_volume_nav', String(e.target.checked));
                  }}
                  className="accent-[#FF5733] w-5 h-5"
                />
              </label>
              <button
                onClick={() => void checkForUpdates(true)}
                disabled={checkingUpdate}
                className="w-full flex items-center justify-between p-4 text-left active:bg-white/5 disabled:opacity-60"
              >
                <span className="flex items-center gap-2">
                  <Download className="w-4 h-4 text-[#FF5733]" />
                  <span>{checkingUpdate ? 'Checking for updates...' : 'Check for updates'}</span>
                </span>
                <span className="text-xs text-[#A89999]">v{__APP_VERSION__}</span>
              </button>
            </div>
            {updateStatusMsg && (
              <div className="rounded-2xl bg-[#1E1010] border border-white/10 px-4 py-3 text-xs text-[#E8D8D8]">
                {updateStatusMsg}
              </div>
            )}
            {updateInfo && (
              <a
                href={updateInfo.apkUrl}
                target="_blank"
                rel="noreferrer"
                className="block w-full rounded-2xl bg-[#FF5733] text-[#120707] font-semibold px-4 py-3 text-xs text-center active:scale-95 transition"
              >
                Download Update v{updateInfo.version} (APK)
              </a>
            )}
          </div>
        )}

        <nav className="grid grid-cols-2 gap-2 pt-3 border-t border-white/10">
          <button
            onClick={() => setTab('connect')}
            className={`flex flex-col items-center py-2 rounded-2xl text-xs font-medium ${
              tab === 'connect' ? 'bg-[#2A1515] text-[#FF5733]' : 'text-[#A89999]'
            }`}
          >
            <Search className="w-5 h-5 mb-1" />
            Connect
          </button>
          <button
            onClick={() => setTab('settings')}
            className={`flex flex-col items-center py-2 rounded-2xl text-xs font-medium ${
              tab === 'settings' ? 'bg-[#2A1515] text-[#FF5733]' : 'text-[#A89999]'
            }`}
          >
            <Settings className="w-5 h-5 mb-1" />
            Settings
          </button>
        </nav>

        {showQrScanner && (
          <QrScannerModal
            onDecoded={(newHost, newToken) => {
              setHost(newHost);
              setToken(newToken);
              localStorage.setItem('beamdeck_host', newHost);
              localStorage.setItem('ppt_token', newToken);
              setConnectAttempt((n) => n + 1);
              setShowQrScanner(false);
            }}
            onClose={() => setShowQrScanner(false)}
          />
        )}
      </div>
    );
  }

  // 2. Connected, Ready to Start Slideshow
  if (!state.inSlideshow) {
    return (
      <div className="flex flex-col h-dvh justify-between p-5 pt-[max(1.25rem,env(safe-area-inset-top))] pb-[max(1.25rem,env(safe-area-inset-bottom))] max-w-md mx-auto overflow-y-auto">
        <div className="flex items-center justify-between">
          <button
            onClick={() => {
              manualDisconnectRef.current = true;
              wsRef.current?.close(1000);
            }}
            className="flex items-center gap-2 px-4 py-2 rounded-full bg-[#5C1814] text-sm font-medium"
          >
            <X className="w-4 h-4" />
            Disconnect
          </button>
          <span className="text-xs text-[#A89999]">{state.machineName}</span>
        </div>

        <div className="flex flex-col items-center text-center gap-8 my-auto">
          <div className="w-full rounded-2xl bg-[#1E1010] border border-white/10 p-5">
            <Layers className="w-7 h-7 text-[#FF5733] mx-auto mb-2" />
            <p className="font-semibold text-lg truncate">{state.fileName}</p>
            <p className="text-sm text-[#A89999] mt-1">
              {state.totalSlides > 0
                ? `${state.totalSlides} slides • Ready to start`
                : 'Works with PDF, Google Slides, Canva & PowerPoint'}
            </p>
          </div>

          <button
            onClick={() => {
              buzz(25);
              sendCommand('start');
            }}
            className="w-36 h-36 rounded-full bg-[#FF5733] active:scale-95 transition flex items-center justify-center shadow-[0_0_50px_rgba(255,87,51,0.35)]"
          >
            <Play className="w-14 h-14 text-[#120707] fill-[#120707] ml-1.5" />
          </button>

          <button
            onClick={() => {
              buzz(20);
              sendCommand('startCurrent');
            }}
            className="px-6 py-3 rounded-full border border-white/20 bg-[#1E1010] text-sm font-medium active:scale-95 transition"
          >
            Start from Current Slide
          </button>
        </div>

        <div className="h-4" />
      </div>
    );
  }

  // 3. Active Slideshow Remote
  const showCurrent =
    layout === 'current' ||
    layout === 'current_notes' ||
    layout === 'current_next' ||
    layout === 'current_next_notes';
  const showNext =
    layout === 'next_notes' || layout === 'current_next' || layout === 'current_next_notes';
  const showNotes =
    layout === 'notes' ||
    layout === 'current_notes' ||
    layout === 'next_notes' ||
    layout === 'current_next_notes';

  return (
    <div className="flex flex-col h-dvh p-4 pt-[max(1rem,env(safe-area-inset-top))] pb-[max(1rem,env(safe-area-inset-bottom))] gap-3 max-w-md mx-auto relative">
      {/* Top Status & Action Bar */}
      <div className="flex items-center justify-between text-xs text-[#A89999]">
        <span className="truncate max-w-[72%]">{state.fileName}</span>
        <span className="tabular-nums font-medium">{formatElapsed(elapsedSeconds)}</span>
      </div>

      <div className="flex items-center justify-between">
        <button
          onClick={() => {
            buzz(25);
            sendCommand('end');
          }}
          className="flex items-center gap-2 px-4 py-2 rounded-full bg-[#5C1814] text-sm font-medium active:scale-95 transition"
        >
          <Square className="w-3.5 h-3.5 fill-current" />
          End Slideshow
        </button>

        <div className="flex items-center rounded-full bg-[#1E1010] border border-white/10 p-1">
          <button
            onClick={() => setShowLayoutMenu(true)}
            aria-label="Choose slide layout"
            className="p-2 rounded-full hover:bg-white/10"
            title="Layout"
          >
            <LayoutGrid className="w-5 h-5" />
          </button>
          <button
            onClick={() => setShowPreviews(true)}
            aria-label="Open slide previews"
            className="p-2 rounded-full hover:bg-white/10"
            title="Slide Previews"
          >
            <GalleryVerticalEnd className="w-5 h-5" />
          </button>
        </div>
      </div>

      {/* Main Content Area */}
      <div className="flex-1 min-h-0 flex flex-col gap-2.5 overflow-hidden">
        {(showCurrent || showNext) && (
          <div className={`grid gap-2 ${showCurrent && showNext ? 'grid-cols-2' : 'grid-cols-1'}`}>
            {showCurrent && (
              <div className="rounded-2xl bg-[#1E1010] border border-white/10 overflow-hidden aspect-video relative">
                <img
                  src={slideImgUrl(state.currentSlide)}
                  alt={`Slide ${state.currentSlide}`}
                  className="w-full h-full object-cover"
                />
                <span className="absolute bottom-1.5 left-2 text-[11px] bg-black/70 px-2 py-0.5 rounded-full">
                  Current • {state.currentSlide}
                </span>
              </div>
            )}
            {showNext && state.currentSlide < state.totalSlides && (
              <div className="rounded-2xl bg-[#1E1010] border border-white/10 overflow-hidden aspect-video relative opacity-85">
                <img
                  src={slideImgUrl(state.currentSlide + 1)}
                  alt={`Slide ${state.currentSlide + 1}`}
                  className="w-full h-full object-cover"
                />
                <span className="absolute bottom-1.5 left-2 text-[11px] bg-black/70 px-2 py-0.5 rounded-full">
                  Next • {state.currentSlide + 1}
                </span>
              </div>
            )}
          </div>
        )}

        {showNotes && (
          <div className="flex-1 min-h-0 rounded-2xl bg-[#1E1010] border border-white/10 p-4 flex flex-col justify-between">
            <div
              className="overflow-y-auto leading-relaxed whitespace-pre-wrap"
              style={{ fontSize: `${notesFontSize}px` }}
            >
              {state.notes?.trim() ? (
                state.notes
              ) : (
                <span className="text-[#A89999] italic">No speaker notes for this slide.</span>
              )}
            </div>
            <div className="flex items-center justify-between pt-2 border-t border-white/10 mt-2">
              <span className="text-xs text-[#A89999] tabular-nums">
                {state.currentSlide}/{state.totalSlides}
              </span>
              <div className="flex items-center rounded-full bg-[#2A1515] overflow-hidden text-xs">
                <button
                  onClick={() => setNotesFontSize((s) => {
                    const next = Math.max(12, s - 2);
                    localStorage.setItem('beamdeck_notes_size', String(next));
                    return next;
                  })}
                  className="px-3 py-1 hover:bg-white/10"
                >
                  A−
                </button>
                <button
                  onClick={() => setNotesFontSize((s) => {
                    const next = Math.min(30, s + 2);
                    localStorage.setItem('beamdeck_notes_size', String(next));
                    return next;
                  })}
                  className="px-3 py-1 hover:bg-white/10 border-l border-white/10"
                >
                  A+
                </button>
              </div>
            </div>
          </div>
        )}
      </div>

      {/* Large < and > Navigation Pads */}
      {showSlideButtons && (
        <div className="grid grid-cols-2 gap-3 h-44 shrink-0">
          <button
            onClick={() => {
              buzz();
              sendCommand('prev');
            }}
            className="rounded-3xl bg-[#4B1411] active:bg-[#6A1D19] active:scale-[0.98] transition flex items-center justify-center"
          >
            <ChevronLeft className="w-14 h-14 text-[#F3C6BE]" />
          </button>
          <button
            onClick={() => {
              buzz();
              sendCommand('next');
            }}
            className="rounded-3xl bg-[#4B1411] active:bg-[#6A1D19] active:scale-[0.98] transition flex items-center justify-center"
          >
            <ChevronRight className="w-14 h-14 text-[#F3C6BE]" />
          </button>
        </div>
      )}

      {/* Bottom Utility Dock */}
      <div className="flex items-center justify-between pt-1">
        <div className="flex items-center gap-2">
          <button
            onClick={() => {
              buzz();
              sendCommand('first');
            }}
            className="w-11 h-11 rounded-full bg-[#1E1010] border border-white/10 flex items-center justify-center active:scale-95"
            title="First slide"
          >
            <SkipBack className="w-4 h-4" />
          </button>
          <button
            onClick={() => {
              buzz();
              sendCommand('blackScreen');
            }}
            className="px-4 h-11 rounded-full bg-[#1E1010] border border-white/10 text-xs font-medium active:scale-95"
          >
            Blank Screen
          </button>
        </div>

        <button
          onClick={() => {
            buzz(20);
            const next = !laserPadOpen;
            setLaserPadOpen(next);
            sendCommand('laserToggle', { active: next });
          }}
          className={`w-12 h-12 rounded-full flex items-center justify-center transition ${
            laserPadOpen ? 'bg-[#FF5733] text-[#120707]' : 'bg-[#4B1411] text-[#F3C6BE]'
          }`}
          title="Laser Pointer Touchpad"
        >
          <MousePointer2 className="w-5 h-5" />
        </button>
      </div>

      {/* Command Feedback Toast */}
      {commandToast && (
        <div
          role="status"
          className="fixed top-16 inset-x-4 max-w-sm mx-auto z-50 rounded-2xl bg-[#3A1412] border border-[#FF5733]/50 px-4 py-2.5 text-xs text-[#FFD6CE] text-center shadow-xl"
        >
          {commandToast}
        </div>
      )}

      {/* Laser Pointer Touchpad Modal */}
      {laserPadOpen && (
        <LaserPointerModal
          onSend={sendCommand}
          onBuzz={buzz}
          onClose={() => {
            setLaserPadOpen(false);
            sendCommand('laserToggle', { active: false });
          }}
        />
      )}

      {/* Layout Picker Modal */}
      {showLayoutMenu && (
        <div className="fixed inset-0 bg-black/70 z-40 flex items-center justify-center p-5">
          <div className="w-full max-w-sm rounded-3xl bg-[#1E1010] border border-white/10 p-4 space-y-2">
            <div className="flex items-center justify-between pb-2">
              <span className="font-semibold">Layout</span>
              <button onClick={() => setShowLayoutMenu(false)}>
                <X className="w-5 h-5" />
              </button>
            </div>
            {LAYOUT_OPTIONS.map((opt) => (
              <button
                key={opt.id}
                onClick={() => {
                  setLayout(opt.id);
                  localStorage.setItem('beamdeck_layout', opt.id);
                  setShowLayoutMenu(false);
                }}
                className={`w-full flex items-center justify-between px-3.5 py-2.5 rounded-xl text-sm ${
                  layout === opt.id ? 'bg-[#4B1411] text-white' : 'hover:bg-white/5 text-[#D8C8C8]'
                }`}
              >
                <span>{opt.label}</span>
                {layout === opt.id && <Check className="w-4 h-4 text-[#FF5733]" />}
              </button>
            ))}
            <label className="flex items-center justify-between pt-3 border-t border-white/10 px-2 text-sm">
              <span>Show slide buttons</span>
              <input
                type="checkbox"
                checked={showSlideButtons}
                onChange={(e) => setShowSlideButtons(e.target.checked)}
                className="accent-[#FF5733] w-5 h-5"
              />
            </label>
          </div>
        </div>
      )}

      {/* Slide Previews Drawer */}
      {showPreviews && (
        <div className="fixed inset-0 bg-black/70 z-40 flex justify-end">
          <div className="w-4/5 max-w-xs h-full bg-[#1A0C0C] border-l border-white/10 p-4 flex flex-col">
            <div className="flex items-center justify-between pb-3 border-b border-white/10">
              <div>
                <h2 className="font-semibold">Slide Previews</h2>
                <p className="text-xs text-[#A89999]">
                  {state.currentSlide}/{state.totalSlides}
                </p>
              </div>
              <button onClick={() => setShowPreviews(false)}>
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="flex-1 overflow-y-auto space-y-3 py-3">
              {Array.from({ length: state.totalSlides }, (_, i) => i + 1).map((idx) => (
                <button
                  key={idx}
                  onClick={() => {
                    buzz();
                    sendCommand('goto', { slide: idx });
                    setShowPreviews(false);
                  }}
                  className={`w-full rounded-2xl overflow-hidden border text-left transition ${
                    idx === state.currentSlide
                      ? 'border-[#FF5733] bg-[#4B1411]/40'
                      : 'border-white/10 bg-[#1E1010]'
                  }`}
                >
                  <img
                    src={slideImgUrl(idx)}
                    alt={`Slide ${idx}`}
                    className="w-full aspect-video object-cover bg-black/40"
                    loading="lazy"
                  />
                  <div className="flex items-center justify-between px-3 py-2 text-xs">
                    <span>Slide {idx}</span>
                    {idx === state.currentSlide && <Check className="w-4 h-4 text-[#FF5733]" />}
                  </div>
                </button>
              ))}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
