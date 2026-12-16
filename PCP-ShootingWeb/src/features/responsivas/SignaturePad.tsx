import { useEffect, useRef, useState } from "react";
import { Button } from "@/components/ui";
import {
  CANVAS_H,
  CANVAS_W,
  MAX_POINTS,
  MAX_POINTS_PER_STROKE,
  MAX_STROKES,
  type Stroke,
} from "./api";
import styles from "./Responsivas.module.css";

/** Distancia mínima (en unidades del lienzo lógico) entre puntos guardados: evita trazos con miles de puntos. */
const MIN_STEP = 2;
const round = (n: number) => Math.round(n * 10) / 10;
const clamp = (n: number, max: number) => Math.min(max, Math.max(0, n));

/**
 * Lienzo de firma (R06.3). Guarda solo lo que el usuario DIBUJA, normalizado al lienzo lógico 600×200 que pide la API:
 * hasta 32 trazos, 2–512 puntos por trazo y 4096 en total. Funciona con mouse, dedo y lápiz (Pointer Events).
 */
export function SignaturePad({
  strokes,
  onChange,
  disabled,
}: {
  strokes: Stroke[];
  onChange: (s: Stroke[]) => void;
  disabled?: boolean;
}) {
  const canvas = useRef<HTMLCanvasElement>(null);
  const drawing = useRef<Stroke | null>(null);
  const latest = useRef(strokes);
  latest.current = strokes;
  const [full, setFull] = useState(false);

  // Dibuja todos los trazos al tamaño real del recuadro (nítido en pantallas de alta densidad).
  function paint(list: Stroke[]) {
    const c = canvas.current;
    if (!c) return;
    const rect = c.getBoundingClientRect();
    const dpr = window.devicePixelRatio || 1;
    const w = Math.max(1, Math.round(rect.width * dpr));
    const h = Math.max(1, Math.round(rect.height * dpr));
    if (c.width !== w || c.height !== h) {
      c.width = w;
      c.height = h;
    }
    const ctx = c.getContext("2d");
    if (!ctx) return;
    ctx.setTransform(1, 0, 0, 1, 0, 0);
    ctx.clearRect(0, 0, w, h);
    ctx.setTransform(w / CANVAS_W, 0, 0, h / CANVAS_H, 0, 0);
    ctx.lineWidth = 2.5;
    ctx.lineCap = "round";
    ctx.lineJoin = "round";
    ctx.strokeStyle = "#000";
    for (const s of list) {
      if (s.length === 0) continue;
      ctx.beginPath();
      ctx.moveTo(s[0].x, s[0].y);
      if (s.length === 1) ctx.lineTo(s[0].x + 0.1, s[0].y);
      for (const p of s.slice(1)) ctx.lineTo(p.x, p.y);
      ctx.stroke();
    }
  }

  useEffect(() => {
    paint(strokes);
  }, [strokes]);

  useEffect(() => {
    const c = canvas.current;
    if (!c) return;
    const ro = new ResizeObserver(() => paint(latest.current));
    ro.observe(c);
    return () => ro.disconnect();
  }, []);

  const total = (list: Stroke[]) => list.reduce((n, s) => n + s.length, 0);

  function toPoint(e: React.PointerEvent<HTMLCanvasElement>) {
    const rect = e.currentTarget.getBoundingClientRect();
    return {
      x: round(
        clamp(((e.clientX - rect.left) / rect.width) * CANVAS_W, CANVAS_W),
      ),
      y: round(
        clamp(((e.clientY - rect.top) / rect.height) * CANVAS_H, CANVAS_H),
      ),
    };
  }

  function down(e: React.PointerEvent<HTMLCanvasElement>) {
    if (disabled || e.button > 0) return;
    if (
      latest.current.length >= MAX_STROKES ||
      total(latest.current) >= MAX_POINTS
    )
      return setFull(true);
    e.currentTarget.setPointerCapture(e.pointerId);
    e.preventDefault();
    const s: Stroke = [toPoint(e)];
    drawing.current = s;
    paint([...latest.current, s]);
  }

  function move(e: React.PointerEvent<HTMLCanvasElement>) {
    const s = drawing.current;
    if (!s) return;
    const p = toPoint(e);
    const last = s[s.length - 1];
    if (Math.hypot(p.x - last.x, p.y - last.y) < MIN_STEP) return;
    if (
      s.length >= MAX_POINTS_PER_STROKE ||
      total(latest.current) + s.length >= MAX_POINTS
    )
      return;
    s.push(p);
    paint([...latest.current, s]);
  }

  function up() {
    const s = drawing.current;
    drawing.current = null;
    if (!s) return;
    // Un toque sin movimiento se guarda como un punto mínimo (2 puntos), para que cuente como trazo válido.
    const stroke =
      s.length === 1
        ? [s[0], { x: round(clamp(s[0].x + 1, CANVAS_W)), y: s[0].y }]
        : s;
    onChange([...latest.current, stroke]);
  }

  return (
    <div className={styles.pad}>
      <div className={styles.canvasWrap}>
        <canvas
          ref={canvas}
          className={styles.canvas}
          aria-label="Recuadro para dibujar tu firma con el dedo, lápiz o mouse"
          role="img"
          onPointerDown={down}
          onPointerMove={move}
          onPointerUp={up}
          onPointerCancel={up}
        />
        <span className={styles.baseline} aria-hidden="true">
          Firma aquí
        </span>
      </div>
      <div className={styles.padFoot}>
        <span className={styles.muted}>
          {full
            ? "Llegaste al máximo de trazos: borra y firma de nuevo."
            : "Dibuja tu firma dentro del recuadro."}
        </span>
        <Button
          variant="text"
          disabled={disabled || strokes.length === 0}
          onClick={() => {
            setFull(false);
            onChange([]);
          }}
        >
          Borrar firma
        </Button>
      </div>
    </div>
  );
}

/** Firma guardada (trazos 600×200) como SVG: para revisar en el panel y en el comprobante. */
export function SignatureSvg({
  strokes,
  label,
}: {
  strokes: Stroke[];
  label: string;
}) {
  return (
    <svg
      className={styles.svg}
      viewBox={`0 0 ${CANVAS_W} ${CANVAS_H}`}
      role="img"
      aria-label={label}
    >
      {strokes.map((s, i) => (
        <polyline
          key={i}
          points={s.map((p) => `${p.x},${p.y}`).join(" ")}
          fill="none"
          stroke="#000"
          strokeWidth={2.5}
          strokeLinecap="round"
          strokeLinejoin="round"
        />
      ))}
    </svg>
  );
}
