import { useEffect, useRef, useState } from 'react';
import type { CommandAction } from './types';

interface LaserPointerModalProps {
  onSend: (action: CommandAction, extra?: Record<string, unknown>) => void;
  onBuzz: (ms?: number) => void;
  onClose: () => void;
}

interface TrailPoint {
  x: number;
  y: number;
  t: number;
}

export function LaserPointerModal({ onSend, onBuzz, onClose }: LaserPointerModalProps) {
  const [laserSize, setLaserSize] = useState(() => {
    const saved = Number(localStorage.getItem('beamdeck_laser_size'));
    return saved >= 16 && saved <= 72 ? saved : 36;
  });
  const [sensitivity, setSensitivity] = useState(() => {
    const saved = Number(localStorage.getItem('beamdeck_sensitivity'));
    return saved >= 0.5 && saved <= 4.0 ? saved : 2.0;
  });
  const laserSizeRef = useRef(laserSize);
  const canvasRef = useRef<HTMLCanvasElement | null>(null);
  const trailRef = useRef<TrailPoint[]>([]);
  const lastTouchRef = useRef<{ x: number; y: number } | null>(null);
  const pendingDeltaRef = useRef<{ dx: number; dy: number }>({ dx: 0, dy: 0 });
  const movedRef = useRef(false);
  const holdTimerRef = useRef<number | null>(null);

  useEffect(() => {
    onSend('laserSize', { size: laserSize });
    pendingDeltaRef.current = { dx: 0, dy: 0 };
    lastTouchRef.current = null;
  }, []);

  useEffect(() => {
    let rafId = 0;
    const render = () => {
      // Batch & flush accumulated movement deltas once per animation frame (~60Hz max)
      const pending = pendingDeltaRef.current;
      if (pending.dx !== 0 || pending.dy !== 0) {
        const dx = Math.max(-200, Math.min(200, Math.round(pending.dx)));
        const dy = Math.max(-200, Math.min(200, Math.round(pending.dy)));
        pendingDeltaRef.current = { dx: 0, dy: 0 };
        if (dx !== 0 || dy !== 0) {
          onSend('laserMove', { dx, dy });
        }
      }

      const canvas = canvasRef.current;
      if (canvas) {
        const ctx = canvas.getContext('2d');
        if (ctx) {
          const now = performance.now();
          trailRef.current = trailRef.current.filter((p) => now - p.t < 450);

          ctx.clearRect(0, 0, canvas.width, canvas.height);

          const pts = trailRef.current;
          if (pts.length > 1) {
            for (let i = 1; i < pts.length; i++) {
              const p0 = pts[i - 1];
              const p1 = pts[i];
              const alpha = Math.max(0, 1 - (now - p1.t) / 450);
              ctx.strokeStyle = `rgba(255, 65, 54, ${alpha * 0.85})`;
              ctx.lineWidth = 4 * alpha + 1;
              ctx.lineCap = 'round';
              ctx.beginPath();
              ctx.moveTo(p0.x, p0.y);
              ctx.lineTo(p1.x, p1.y);
              ctx.stroke();
            }
          }

          const head = pts[pts.length - 1];
          if (head) {
            const alpha = Math.max(0, 1 - (now - head.t) / 450);
            const r = Math.max(8, laserSizeRef.current * 0.5);
            const glow = ctx.createRadialGradient(head.x, head.y, 1, head.x, head.y, r);
            glow.addColorStop(0, `rgba(255, 75, 55, ${alpha})`);
            glow.addColorStop(1, 'rgba(255, 75, 55, 0)');
            ctx.fillStyle = glow;
            ctx.beginPath();
            ctx.arc(head.x, head.y, r, 0, Math.PI * 2);
            ctx.fill();

            ctx.fillStyle = `rgba(255, 90, 70, ${alpha})`;
            ctx.beginPath();
            ctx.arc(head.x, head.y, Math.max(3, r * 0.28), 0, Math.PI * 2);
            ctx.fill();
          }
        }
      }
      rafId = requestAnimationFrame(render);
    };

    rafId = requestAnimationFrame(render);
    return () => cancelAnimationFrame(rafId);
  }, []);

  const syncCanvasSize = () => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    const rect = canvas.getBoundingClientRect();
    if (canvas.width !== rect.width || canvas.height !== rect.height) {
      canvas.width = rect.width;
      canvas.height = rect.height;
    }
  };

  const addTrailPoint = (clientX: number, clientY: number) => {
    const canvas = canvasRef.current;
    if (!canvas) return;
    syncCanvasSize();
    const rect = canvas.getBoundingClientRect();
    trailRef.current.push({
      x: clientX - rect.left,
      y: clientY - rect.top,
      t: performance.now()
    });
  };

  const clearHoldTimer = () => {
    if (holdTimerRef.current !== null) {
      window.clearTimeout(holdTimerRef.current);
      holdTimerRef.current = null;
    }
  };

  return (
    <div className="fixed inset-0 bg-black/70 backdrop-blur-sm z-40 flex items-center justify-center p-4">
      <div className="w-full max-w-sm h-[82dvh] rounded-3xl bg-[#1E1010] border border-white/10 p-4 flex flex-col gap-3 shadow-2xl">
        {/* Laser Size & Sensitivity Sliders */}
        <div className="space-y-3 px-1">
          <div className="space-y-1.5">
            <div className="flex items-center justify-between text-xs">
              <label htmlFor="laser-size-range" className="font-medium text-[#E8D8D8]">
                Laser Size
              </label>
              <span className="tabular-nums text-[#A89999]">{laserSize} px</span>
            </div>
            <input
              id="laser-size-range"
              type="range"
              min={16}
              max={72}
              step={2}
              value={laserSize}
              onChange={(e) => {
                const next = parseInt(e.target.value, 10);
                setLaserSize(next);
                laserSizeRef.current = next;
                localStorage.setItem('beamdeck_laser_size', String(next));
                onSend('laserSize', { size: next });
              }}
              className="w-full accent-[#FF5733] h-2 rounded-full bg-[#3A1B19] cursor-pointer"
            />
          </div>

          <div className="space-y-1.5">
            <div className="flex items-center justify-between text-xs">
              <label htmlFor="laser-sens-range" className="font-medium text-[#E8D8D8]">
                Sensitivity
              </label>
              <span className="tabular-nums text-[#A89999]">{sensitivity.toFixed(2)}</span>
            </div>
            <input
              id="laser-sens-range"
              type="range"
              min={0.5}
              max={4.0}
              step={0.1}
              value={sensitivity}
              onChange={(e) => {
                const next = parseFloat(e.target.value);
                setSensitivity(next);
                localStorage.setItem('beamdeck_sensitivity', String(next));
              }}
              className="w-full accent-[#FF5733] h-2 rounded-full bg-[#3A1B19] cursor-pointer"
            />
          </div>
        </div>

        {/* Touchpad Surface */}
        <div
          role="application"
          aria-label="Laser pointer touchpad"
          className="flex-1 rounded-2xl bg-[#2A1515] border border-white/10 relative overflow-hidden touch-none flex flex-col items-center justify-center text-center px-6"
          onTouchStart={(e) => {
            const t = e.touches[0];
            lastTouchRef.current = { x: t.clientX, y: t.clientY };
            movedRef.current = false;
            addTrailPoint(t.clientX, t.clientY);

            clearHoldTimer();
            holdTimerRef.current = window.setTimeout(() => {
              if (!movedRef.current) {
                onBuzz(25);
                onSend('rightClick');
                movedRef.current = true;
              }
            }, 500);
          }}
          onTouchMove={(e) => {
            const t = e.touches[0];
            addTrailPoint(t.clientX, t.clientY);
            if (lastTouchRef.current) {
              const rawDx = t.clientX - lastTouchRef.current.x;
              const rawDy = t.clientY - lastTouchRef.current.y;
              if (Math.abs(rawDx) > 2 || Math.abs(rawDy) > 2) {
                movedRef.current = true;
                clearHoldTimer();
              }
              pendingDeltaRef.current.dx += rawDx * sensitivity;
              pendingDeltaRef.current.dy += rawDy * sensitivity;
            }
            lastTouchRef.current = { x: t.clientX, y: t.clientY };
          }}
          onTouchEnd={() => {
            clearHoldTimer();
            if (!movedRef.current) {
              onBuzz(12);
              onSend('leftClick');
            }
            lastTouchRef.current = null;
          }}
          onTouchCancel={() => {
            clearHoldTimer();
            pendingDeltaRef.current = { dx: 0, dy: 0 };
            lastTouchRef.current = null;
            movedRef.current = true;
          }}
        >
          <canvas ref={canvasRef} className="absolute inset-0 w-full h-full pointer-events-none" />
          <p className="text-xs text-[#B8A5A5] pointer-events-none select-none">
            Drag to move the cursor.
          </p>
          <p className="text-xs text-[#8D7A7A] mt-1 pointer-events-none select-none">
            Tap for left-click. Press and hold for right-click.
          </p>
        </div>

        {/* Done Button */}
        <div className="flex justify-center pt-1">
          <button
            onClick={onClose}
            className="px-8 py-2.5 rounded-full bg-[#FF5733] text-[#120707] font-semibold text-sm active:scale-95 transition"
          >
            Done
          </button>
        </div>
      </div>
    </div>
  );
}
