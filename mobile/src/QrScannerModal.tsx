import { useEffect, useRef, useState } from 'react';
import jsQR from 'jsqr';
import { ArrowLeft, Camera, Loader2, Monitor } from 'lucide-react';

interface QrScannerModalProps {
  onDecoded: (host: string, token: string) => void;
  onClose: () => void;
}

export function QrScannerModal({ onDecoded, onClose }: QrScannerModalProps) {
  const videoRef = useRef<HTMLVideoElement | null>(null);
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const [liveSupported, setLiveSupported] = useState(true);
  const [cameraReady, setCameraReady] = useState(false);
  const [statusMsg, setStatusMsg] = useState<string | null>(null);

  const handlePayload = (raw: string): boolean => {
    try {
      const url = new URL(raw);
      const token = url.searchParams.get('token');
      if (token) {
        onDecoded(url.host, token);
        return true;
      }
    } catch {
      // Not a valid BeamDeck URL
    }
    setStatusMsg('Invalid QR Code — scan the pairing QR code shown in BeamDeck Desktop.');
    return false;
  };

  useEffect(() => {
    let stream: MediaStream | null = null;
    let rafId = 0;
    let cancelled = false;

    const startLive = async () => {
      if (!navigator.mediaDevices?.getUserMedia) {
        setLiveSupported(false);
        return;
      }

      try {
        stream = await navigator.mediaDevices.getUserMedia({
          video: {
            facingMode: { ideal: 'environment' },
            width: { ideal: 1280 },
            height: { ideal: 720 }
          }
        });
        if (cancelled) {
          stream.getTracks().forEach((t) => t.stop());
          return;
        }
        if (videoRef.current) {
          videoRef.current.srcObject = stream;
          await videoRef.current.play();
        }

        const scanFrame = () => {
          if (cancelled) return;
          const video = videoRef.current;
          const canvas = canvasRef.current;
          if (video && canvas && video.readyState >= video.HAVE_CURRENT_DATA && video.videoWidth > 0) {
            // Downscale / center-crop to max 480px for fast jsQR decoding
            const size = Math.min(video.videoWidth, video.videoHeight);
            const sx = Math.floor((video.videoWidth - size) / 2);
            const sy = Math.floor((video.videoHeight - size) / 2);
            const target = Math.min(480, size);

            if (canvas.width !== target || canvas.height !== target) {
              canvas.width = target;
              canvas.height = target;
            }
            const ctx = canvas.getContext('2d', { willReadFrequently: true });
            if (ctx) {
              ctx.drawImage(video, sx, sy, size, size, 0, 0, target, target);
              const imgData = ctx.getImageData(0, 0, target, target);
              const code = jsQR(imgData.data, target, target, { inversionAttempts: 'dontInvert' });
              if (code && handlePayload(code.data)) {
                return;
              }
            }
          }
          rafId = requestAnimationFrame(scanFrame);
        };
        rafId = requestAnimationFrame(scanFrame);
      } catch {
        setLiveSupported(false);
      }
    };

    startLive();

    return () => {
      cancelled = true;
      cancelAnimationFrame(rafId);
      stream?.getTracks().forEach((t) => t.stop());
    };
  }, []);

  const handleFileCapture = (file?: File) => {
    if (!file) return;
    setStatusMsg(null);
    const img = new Image();
    const url = URL.createObjectURL(file);
    img.onload = () => {
      const canvas = document.createElement('canvas');
      const scale = Math.min(1, 1024 / Math.max(img.width, img.height));
      canvas.width = Math.round(img.width * scale);
      canvas.height = Math.round(img.height * scale);
      const ctx = canvas.getContext('2d');
      if (ctx) {
        ctx.drawImage(img, 0, 0, canvas.width, canvas.height);
        const imgData = ctx.getImageData(0, 0, canvas.width, canvas.height);
        const code = jsQR(imgData.data, imgData.width, imgData.height);
        if (code && handlePayload(code.data)) {
          URL.revokeObjectURL(url);
          return;
        }
      }
      URL.revokeObjectURL(url);
      setStatusMsg('Could not detect QR code. Move closer and try again.');
    };
    img.src = url;
  };

  return (
    <div className="fixed inset-0 bg-black z-50 flex flex-col">
      {/* Top Bar */}
      <div className="flex items-center gap-3 px-4 py-3 bg-[#120707]/90 border-b border-white/10">
        <button onClick={onClose} className="p-1.5 rounded-full hover:bg-white/10">
          <ArrowLeft className="w-6 h-6 text-white" />
        </button>
        <h2 className="text-lg font-semibold text-white">Scan QR Code</h2>
      </div>

      {/* Live Viewfinder (Capacitor / HTTPS) OR Instant Camera Capture (HTTP Browser) */}
      {liveSupported ? (
        <div className="flex-1 relative overflow-hidden bg-black flex items-center justify-center">
          <video
            ref={videoRef}
            autoPlay
            playsInline
            muted
            onPlaying={() => setCameraReady(true)}
            className={`absolute inset-0 w-full h-full object-cover transition-opacity duration-200 ${
              cameraReady ? 'opacity-100' : 'opacity-0'
            }`}
          />
          <canvas ref={canvasRef} className="hidden" />

          {!cameraReady && (
            <div className="flex flex-col items-center gap-2 text-[#A89999] z-10">
              <Loader2 className="w-8 h-8 animate-spin text-[#FF5733]" />
              <span className="text-xs">Starting camera...</span>
            </div>
          )}

          <div className="relative w-64 h-64 rounded-3xl border-2 border-white/90 shadow-[0_0_0_9999px_rgba(0,0,0,0.45)] pointer-events-none" />

          <div className="absolute inset-x-4 bottom-6 flex flex-col items-center gap-2 pointer-events-none">
            {statusMsg && (
              <div className="w-full max-w-sm rounded-2xl bg-[#1E1010]/95 border border-[#FF5733]/40 px-4 py-2.5 text-xs text-white text-center">
                {statusMsg}
              </div>
            )}
            <div className="w-full max-w-sm rounded-2xl bg-white/95 text-[#120707] px-4 py-3 flex items-center gap-3 shadow-xl">
              <Monitor className="w-5 h-5 text-[#FF5733] shrink-0" />
              <span className="text-xs font-medium">
                Scan the pairing QR code shown in BeamDeck Desktop on your computer.
              </span>
            </div>
          </div>
        </div>
      ) : (
        <div className="flex-1 bg-[#120707] flex flex-col items-center justify-center p-6 text-center gap-5">
          <div className="w-20 h-20 rounded-3xl bg-[#2A1515] border border-[#FF5733]/40 flex items-center justify-center">
            <Camera className="w-10 h-10 text-[#FF5733]" />
          </div>
          <div className="space-y-1.5 max-w-xs">
            <p className="font-semibold text-base">Tap to Scan Pairing QR</p>
            <p className="text-xs text-[#A89999]">
              Browser live camera is disabled over local HTTP. Take a quick photo of the QR code or use the BeamDeck Android app.
            </p>
          </div>
          <label className="inline-flex items-center justify-center gap-2 px-6 py-3 rounded-full bg-[#FF5733] text-[#120707] font-semibold text-sm cursor-pointer active:scale-95 transition">
            <Camera className="w-4 h-4" />
            Open Camera
            <input
              type="file"
              accept="image/*"
              capture="environment"
              className="hidden"
              onChange={(e) => handleFileCapture(e.target.files?.[0])}
            />
          </label>
          {statusMsg && <p className="text-xs text-[#FF5733]">{statusMsg}</p>}
        </div>
      )}
    </div>
  );
}
