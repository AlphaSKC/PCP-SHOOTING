import { folioOf } from '@/features/tienda/api';
import { ApiError, apiGet, apiPost, apiPut } from '@/lib/api';

/**
 * F32 · Tarjeta de fidelidad (contrato en docs/ROADMAP.md).
 * Un sello por visita autorizada con QR (check-in de R06, lo pone el servidor); al juntar los sellos requeridos
 * queda una recompensa pendiente de canjear y la tarjeta vuelve a 0.
 * Mientras Kevin no publique las rutas, las lecturas devuelven `null` y la pantalla muestra «pendiente».
 * Contrato final de Kevin (2 dic): docs/FIDELIDAD.md y docs/LLEGADAS.md (F32.2).
 *  - La recompensa se entrega en la SIGUIENTE visita registrada con QR: `recompensasPendientes` ≠ `recompensasCanjeables`.
 *  - `llegadasIntegradas=false` mientras falten las responsivas (R06.3): aún no hay sellos automáticos ni canjes reales.
 *  - Un reintento (mismo idOperacion) devuelve la respuesta ORIGINAL: tras ajustar se vuelve a consultar la tarjeta.
 */

export const DEFAULT_REQUIRED = 10;
export const REQUIRED_MIN = 2;
export const REQUIRED_MAX = 30;
export const REWARD_MAX = 200;
export const REASON_MIN = 3;
export const REASON_MAX = 200;
export const ADJUST_MAX = 30;
export const REWARD_FALLBACK = 'Recompensa por definir';

export type LoyaltyEventKind = 'Sello' | 'Canje' | 'Ajuste' | 'Recompensa';

export type LoyaltyEvent = {
  id: string;
  kind: LoyaltyEventKind;
  dateUtc: string;
  reservationId: string | null;
  reservationFolio: string | null;
  change: number;
  reason: string | null;
};

export type LoyaltyCard = {
  active: boolean;
  required: number;
  reward: string;
  stamps: number;
  pendingRewards: number;
  totalVisits: number;
  /** Premios habilitados por una visita QR posterior: solo estos se pueden entregar. */
  redeemable: number;
  /** false mientras el registro de llegadas no pueda admitir (responsivas R06.3). */
  arrivalsReady: boolean;
  history: LoyaltyEvent[];
};

/** Premio entregado: descripción y requisito históricos (los de cuando se ganó). */
export type DeliveredReward = { id: string; description: string; required: number; reservationId: string | null; deliveredUtc: string };

export type LoyaltyConfig = {
  active: boolean;
  required: number;
  reward: string;
  version: number;
  updatedUtc: string | null;
};

type CardDto = {
  activa: boolean;
  visitasRequeridas: number;
  recompensa: string | null;
  sellos: number;
  recompensasPendientes: number;
  totalVisitas: number;
  recompensasCanjeables?: number;
  llegadasIntegradas?: boolean;
  recompensaEntregada?: { id: string; descripcion: string | null; visitasRequeridas: number; reservaId?: string | null; entregadaEnUtc: string } | null;
  historial?: {
    id: string;
    tipo: string;
    fechaUtc: string;
    reservaId?: string | null;
    folioReserva?: string | null;
    cambio: number;
    motivo?: string | null;
  }[];
};

type ConfigDto = { activa: boolean; visitasRequeridas: number; recompensa: string | null; version: number; actualizadoEnUtc?: string | null };

const KINDS: LoyaltyEventKind[] = ['Sello', 'Canje', 'Ajuste', 'Recompensa'];

function toCard(d: CardDto): LoyaltyCard {
  const required = Math.max(1, d.visitasRequeridas || DEFAULT_REQUIRED);
  return {
    active: d.activa,
    required,
    reward: d.recompensa?.trim() ?? '',
    // La API ya reinicia al completar; el tope solo protege el dibujo.
    stamps: Math.min(Math.max(0, d.sellos), required),
    pendingRewards: Math.max(0, d.recompensasPendientes),
    totalVisits: Math.max(0, d.totalVisitas),
    redeemable: Math.max(0, d.recompensasCanjeables ?? 0),
    arrivalsReady: d.llegadasIntegradas ?? false,
    history: (d.historial ?? []).map((h) => ({
      id: h.id,
      kind: (KINDS.includes(h.tipo as LoyaltyEventKind) ? h.tipo : 'Ajuste') as LoyaltyEventKind,
      dateUtc: h.fechaUtc,
      reservationId: h.reservaId ?? null,
      // La API manda folioReserva null: el folio visible se arma con el UUID (PCP- + 8).
      reservationFolio: h.folioReserva ?? (h.reservaId ? folioOf(h.reservaId) : null),
      change: h.cambio,
      reason: h.motivo ?? null,
    })),
  };
}

const toConfig = (d: ConfigDto): LoyaltyConfig => ({
  active: d.activa,
  required: d.visitasRequeridas || DEFAULT_REQUIRED,
  reward: d.recompensa ?? '',
  version: d.version,
  updatedUtc: d.actualizadoEnUtc ?? null,
});

/** Ruta aún no publicada en la API → `null` (la pantalla muestra «pendiente»). */
async function orPending<T>(run: () => Promise<T>): Promise<T | null> {
  try {
    return await run();
  } catch (e) {
    if (e instanceof ApiError && e.missingRoute) return null;
    throw e;
  }
}

/* ---------- Cliente ---------- */

export const getMyLoyalty = () => orPending(async () => toCard(await apiGet<CardDto>('/api/fidelidad/yo')));

/* ---------- Administración ---------- */

export const getLoyaltyConfig = () => orPending(async () => toConfig(await apiGet<ConfigDto>('/api/administracion/fidelidad')));

export async function saveLoyaltyConfig(c: LoyaltyConfig): Promise<LoyaltyConfig> {
  return toConfig(
    await apiPut<ConfigDto>('/api/administracion/fidelidad', {
      activa: c.active,
      visitasRequeridas: c.required,
      recompensa: c.reward.trim() || null,
      version: c.version,
    }),
  );
}

export function validateLoyaltyConfig(c: Pick<LoyaltyConfig, 'required' | 'reward'>): string | null {
  if (!Number.isInteger(c.required) || c.required < REQUIRED_MIN || c.required > REQUIRED_MAX)
    return `Las visitas requeridas deben ser un número entero entre ${REQUIRED_MIN} y ${REQUIRED_MAX}.`;
  if (c.reward.trim().length > REWARD_MAX) return `La recompensa admite hasta ${REWARD_MAX} caracteres.`;
  return null;
}

const clientPath = (userId: string) => `/api/administracion/fidelidad/clientes/${encodeURIComponent(userId)}`;

export const getClientLoyalty = (userId: string) => orPending(async () => toCard(await apiGet<CardDto>(clientPath(userId))));

/** Ajuste manual (Administrador): visitas anteriores al lanzamiento o correcciones. Motivo obligatorio, queda auditado. */
export async function adjustStamps(userId: string, change: number, reason: string, idOperacion: string): Promise<LoyaltyCard> {
  return toCard(await apiPost<CardDto>(`${clientPath(userId)}/ajustes`, { idOperacion, cambio: change, motivo: reason.trim() }));
}

export function validateAdjust(change: number, reason: string, stamps: number): string | null {
  if (!Number.isInteger(change) || change === 0 || Math.abs(change) > ADJUST_MAX) return `Indica cuántos sellos sumar o quitar (entre −${ADJUST_MAX} y ${ADJUST_MAX}, distinto de 0).`;
  if (stamps + change < 0) return `La tarjeta tiene ${stamps} ${stamps === 1 ? 'sello' : 'sellos'}: no puedes quitar más.`;
  const r = reason.trim().length;
  if (r < REASON_MIN || r > REASON_MAX) return `Escribe el motivo del ajuste (${REASON_MIN} a ${REASON_MAX} caracteres).`;
  return null;
}

/** «Recompensa entregada» (Administrador / Recepción). 409 si no hay recompensas pendientes. */
export async function redeemReward(userId: string, idOperacion: string): Promise<{ card: LoyaltyCard; delivered: DeliveredReward | null }> {
  const d = await apiPost<CardDto>(`${clientPath(userId)}/canjes`, { idOperacion });
  const r = d.recompensaEntregada;
  return {
    card: toCard(d),
    delivered: r ? { id: r.id, description: r.descripcion?.trim() ?? '', required: r.visitasRequeridas, reservationId: r.reservaId ?? null, deliveredUtc: r.entregadaEnUtc } : null,
  };
}

export const rewardText = (reward: string) => reward.trim() || REWARD_FALLBACK;

export const EVENT_LABEL: Record<LoyaltyEventKind, string> = {
  Sello: 'Visita',
  Recompensa: 'Tarjeta completa',
  Canje: 'Recompensa entregada',
  Ajuste: 'Ajuste',
};
