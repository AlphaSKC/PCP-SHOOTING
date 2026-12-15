/*
 * F32.3.5 · Premios «paquete básico 30» y canje con reserva gratuita (docs/PREMIOS-PAQUETES.md, 10 dic).
 *   GET  /api/fidelidad/paquetes/premios/yo                                          (titular adulto)
 *   GET  /api/fidelidad/paquetes/premios/menores/{clientePersonaId}                  (tutor)
 *   GET  /api/administracion/fidelidad/paquetes/clientes/{clientePersonaId}/premios  (Administrador / Recepción)
 *   POST /api/administracion/fidelidad/paquetes/clientes/{clientePersonaId}/premios/generacion  (Administrador; sin body → cantidad)
 *   POST /api/fidelidad/paquetes/premios/{premioId}/canje                             (titular / tutor)
 *   POST /api/administracion/fidelidad/paquetes/premios/{premioId}/canje              (Administrador / Recepción)
 * 10 sellos vigentes → 1 premio personal (no transferible). El canje crea una reserva de 1 persona y 1 línea,
 * total 0, estado «Pagada», `esCanjePremio=true`; no hay apartado ni pago. Banderas en el servidor: si el canje está
 * apagado la API responde 409 con su mensaje (el frontend no infiere disponibilidad por los sellos).
 * Reintento tras error de conexión: mismo `idOperacion` + mismos datos → devuelve el recibo original.
 * Ruta no publicada → `null` = «pendiente».
 */
import { ApiError, apiGet, apiPost, type Page } from '@/lib/api';
import type { ApiReservation } from '@/features/reservas/reservasApi';

export type Reward = {
  id: string;
  personId: string;
  packageId: string;
  packageCode: string;
  packageName: string;
  required: number;
  /** Premio generado con sellos de pagos Sandbox (solo pruebas). */
  test: boolean;
  generatedUtc: string;
  version: string;
  /** null = sin canjear. */
  reservationId: string | null;
  redeemedUtc: string | null;
};

type RewardDto = {
  id: string;
  clientePersonaId: string;
  paqueteId: string;
  codigoPaquete: string;
  nombrePaquete: string;
  sellosRequeridos: number;
  esPrueba: boolean;
  generadoEnUtc: string;
  version: string;
  reservaId: string | null;
  canjeadoEnUtc: string | null;
};

const toReward = (d: RewardDto): Reward => ({
  id: d.id,
  personId: d.clientePersonaId,
  packageId: d.paqueteId,
  packageCode: d.codigoPaquete,
  packageName: d.nombrePaquete,
  required: d.sellosRequeridos,
  test: d.esPrueba,
  generatedUtc: d.generadoEnUtc,
  version: d.version,
  reservationId: d.reservaId,
  redeemedUtc: d.canjeadoEnUtc,
});

async function list(path: string): Promise<Reward[] | null> {
  try {
    const out: Reward[] = [];
    for (let pagina = 1; pagina <= 5; pagina++) {
      const page = await apiGet<Page<RewardDto>>(path, { pagina, tamanoPagina: 100 });
      out.push(...page.elementos.map(toReward));
      if (out.length >= page.total || page.elementos.length === 0) break;
    }
    return out;
  } catch (e) {
    if (e instanceof ApiError && e.missingRoute) return null;
    throw e;
  }
}

export const listMyRewards = () => list('/api/fidelidad/paquetes/premios/yo');
export const listMinorRewards = (personId: string) => list(`/api/fidelidad/paquetes/premios/menores/${encodeURIComponent(personId)}`);
export const listClientRewards = (personId: string) => list(`/api/administracion/fidelidad/paquetes/clientes/${encodeURIComponent(personId)}/premios`);

/** Administrador: convierte sellos ya acreditados en premios (no agrega sellos). Devuelve cuántos se generaron. */
export async function generateClientRewards(personId: string): Promise<number> {
  const n = await apiPost<number>(`/api/administracion/fidelidad/paquetes/clientes/${encodeURIComponent(personId)}/premios/generacion`, undefined);
  return Number(n) || 0;
}

export type RedeemInput = {
  operationId: string;
  version: string;
  laneId: string;
  /** YYYY-MM-DD */
  date: string;
  /** HH:mm */
  time: string;
  /** Nacimiento del beneficiario (se compara con su perfil si ya está registrado). */
  birth: string;
  /** Solo menores: nacimiento del tutor (debe coincidir con su perfil adulto). */
  tutorBirth: string | null;
};

export async function redeemReward(rewardId: string, input: RedeemInput, staff: boolean): Promise<{ rewardId: string; reservation: ApiReservation }> {
  const path = staff
    ? `/api/administracion/fidelidad/paquetes/premios/${encodeURIComponent(rewardId)}/canje`
    : `/api/fidelidad/paquetes/premios/${encodeURIComponent(rewardId)}/canje`;
  const r = await apiPost<{ premioId: string; reserva: ApiReservation }>(path, {
    idOperacion: input.operationId,
    version: input.version,
    lineaId: input.laneId,
    fecha: input.date,
    hora: `${input.time.slice(0, 5)}:00`,
    nacimiento: input.birth,
    tutorNacimiento: input.tutorBirth,
  });
  return { rewardId: r.premioId, reservation: r.reserva };
}

export const available = (list: Reward[]) => list.filter((r) => !r.reservationId);
