/*
 * R06.1/R06.2 · Llegadas con QR y asistencia (docs/LLEGADAS.md, 2 dic). Administrador y Recepción (Barra no).
 *   GET  /api/reservas/{id}/qr                                   (titular; pago confirmado; impaga → 409)
 *   POST /api/reservas/administracion/leer-qr { qr }             (localiza la reserva; leer NO registra)
 *   GET  /api/reservas/administracion/{id}/llegada               (consulta manual por UUID)
 *   POST /api/reservas/administracion/{id}/llegada { idOperacion, version, qr? }        (utilizada; consume inventario; sello F32 solo con QR)
 *   POST /api/reservas/administracion/{id}/llegada/no-asistio { idOperacion, version }  (tras la tolerancia; conserva el cobro)
 * Admisión real bloqueada por R06.3 (responsivas): registrar llegada responde 409 mientras tanto.
 * Asistencia (Pendiente | Utilizada | NoAsistio) es independiente del estado de pago.
 * Rutas no publicadas → `null` = «pendiente».
 */
import { ApiError, apiGet, apiPost } from '@/lib/api';

export type AttendanceState = 'Pendiente' | 'Utilizada' | 'NoAsistio';

/** Tarjeta de fidelidad devuelta al registrar la llegada (null en lectura, ausencia o sin cuenta). */
export type ArrivalLoyalty = {
  stampAdded: boolean;
  stamps: number;
  required: number;
  pendingRewards: number;
  redeemable: number;
  reward: string;
};

export type ArrivalCheck = {
  reservationId: string;
  version: string;
  attendance: AttendanceState;
  paid: boolean;
  startUtc: string;
  fromUtc: string;
  untilUtc: string;
  waiversComplete: boolean;
  /** Motivo por el que hoy no se puede registrar (texto del servidor), o null. */
  block: string | null;
  registeredUtc: string | null;
  withQr: boolean;
  loyalty: ArrivalLoyalty | null;
};

type LoyaltyDto = {
  selloAgregado?: boolean;
  sellos: number;
  visitasRequeridas: number;
  recompensasPendientes: number;
  recompensasCanjeables?: number;
  recompensa?: string | null;
};

type CheckDto = {
  reservaId: string;
  version: string;
  estadoAsistencia: AttendanceState;
  pagada: boolean;
  inicioUtc: string;
  desdeLlegadaUtc: string;
  hastaLlegadaUtc: string;
  responsivasCompletas: boolean;
  bloqueo: unknown;
  registradaEnUtc: string | null;
  llegadaConQr: boolean;
  fidelidad: LoyaltyDto | null;
};

/** `bloqueo` puede llegar como texto o como objeto con mensaje/código: se muestra el texto que dé el servidor. */
function blockText(b: unknown): string | null {
  if (b === null || b === undefined || b === false || b === '') return null;
  if (typeof b === 'string') return b;
  if (typeof b === 'object') {
    const o = b as Record<string, unknown>;
    const t = o.mensaje ?? o.detalle ?? o.descripcion ?? o.motivo ?? o.codigo;
    if (typeof t === 'string' && t) return t;
  }
  return 'La llegada no se puede registrar por ahora.';
}

const toCheck = (d: CheckDto): ArrivalCheck => ({
  reservationId: d.reservaId,
  version: d.version,
  attendance: d.estadoAsistencia,
  paid: d.pagada,
  startUtc: d.inicioUtc,
  fromUtc: d.desdeLlegadaUtc,
  untilUtc: d.hastaLlegadaUtc,
  waiversComplete: d.responsivasCompletas,
  block: blockText(d.bloqueo),
  registeredUtc: d.registradaEnUtc,
  withQr: d.llegadaConQr,
  loyalty: d.fidelidad
    ? {
        stampAdded: d.fidelidad.selloAgregado ?? false,
        stamps: d.fidelidad.sellos,
        required: d.fidelidad.visitasRequeridas,
        pendingRewards: d.fidelidad.recompensasPendientes,
        redeemable: d.fidelidad.recompensasCanjeables ?? 0,
        reward: d.fidelidad.recompensa?.trim() ?? '',
      }
    : null,
});

async function orPending<T>(run: () => Promise<T>): Promise<T | null> {
  try {
    return await run();
  } catch (e) {
    if (e instanceof ApiError && e.missingRoute) return null;
    throw e;
  }
}

const adminPath = (id: string) => `/api/reservas/administracion/${encodeURIComponent(id)}/llegada`;

/* ---------- Cliente ---------- */

/** Contenido del QR de llegada (el frontend lo dibuja). null = ruta no publicada. 409 = reserva sin pago confirmado. */
export const getReservationQr = (id: string) =>
  orPending(async () => (await apiGet<{ reservaId: string; contenido: string }>(`/api/reservas/${encodeURIComponent(id)}/qr`)).contenido);

/* ---------- Personal ---------- */

/** Lee un QR escaneado: devuelve la consulta de llegada (no registra nada). null = ruta no publicada. */
export const readArrivalQr = (qr: string) => orPending(async () => toCheck(await apiPost<CheckDto>('/api/reservas/administracion/leer-qr', { qr })));

/** Consulta manual de llegada por UUID de la reserva. null = ruta no publicada. */
export const getArrival = (id: string) => orPending(async () => toCheck(await apiGet<CheckDto>(adminPath(id))));

/** Registra la llegada. Con `qr` cuenta como llegada con QR (suma sello F32); sin él es manual (visita sin sello). */
export async function registerArrival(id: string, input: { operationId: string; version: string; qr?: string | null }): Promise<ArrivalCheck> {
  return toCheck(await apiPost<CheckDto>(adminPath(id), { idOperacion: input.operationId, version: input.version, ...(input.qr ? { qr: input.qr } : {}) }));
}

/** Cierra como «No asistió» (solo después de la tolerancia, con pago confirmado; conserva el cobro). */
export async function markNoShow(id: string, input: { operationId: string; version: string }): Promise<ArrivalCheck> {
  return toCheck(await apiPost<CheckDto>(`${adminPath(id)}/no-asistio`, { idOperacion: input.operationId, version: input.version }));
}

/** Etiqueta (StatusBadge) de cada estado de asistencia. */
export const ATTENDANCE_BADGE: Record<AttendanceState, 'asistencia_pendiente' | 'asistio' | 'no_asistio'> = {
  Pendiente: 'asistencia_pendiente',
  Utilizada: 'asistio',
  NoAsistio: 'no_asistio',
};

/** ¿Ya pasó el final de la ventana de llegada? (para habilitar «No asistió»). */
export const afterWindow = (c: Pick<ArrivalCheck, 'untilUtc'>) => Date.now() > new Date(c.untilUtc).getTime();
/** ¿Estamos dentro de la ventana de llegada? */
export const inWindow = (c: Pick<ArrivalCheck, 'fromUtc' | 'untilUtc'>) => {
  const now = Date.now();
  return now >= new Date(c.fromUtc).getTime() && now <= new Date(c.untilUtc).getTime();
};
