/*
 * F32.3.4 · Tarjeta por paquetes pagados (docs/SELLOS-PAQUETES.md, 9 dic).
 *   GET /api/fidelidad/paquetes/yo                                   (titular)
 *   GET /api/fidelidad/paquetes/menores/{clientePersonaId}           (tutor del menor; ajeno → 404)
 *   GET /api/administracion/fidelidad/paquetes/clientes/{clientePersonaId}  (Administrador / Recepción)
 * 1 sello por paquete pagado, para su beneficiario; cada lote vence 6 meses después de obtenerse.
 * Solo «Vigente» cuenta al saldo. La API todavía NO tiene premios ni canje: no se infieren premios del saldo.
 * Ruta no publicada → `null` = «pendiente».
 */
import { ApiError, apiGet, apiPut, type Page } from '@/lib/api';

/** Sellos para el premio (regla del cliente: 10 paquetes → paquete básico 30 gratis; el canje aún no existe en la API). */
export const STAMPS_FOR_REWARD = 10;
export const REWARD_NAME = 'Paquete básico 30 gratis';
/** Aviso «por vencer» cuando faltan estos días o menos. */
export const EXPIRING_DAYS = 30;

export type LotState = 'Vigente' | 'Vencido' | 'Consumido';

export type StampLot = {
  id: string;
  reservationId: string;
  packageName: string;
  quantity: number;
  consumed: number;
  available: number;
  obtainedUtc: string;
  expiresUtc: string;
  state: LotState;
};

export type PackageStamps = {
  personId: string;
  number: string;
  enabled: boolean;
  /** 15 dic: generación y canje de premios activos en el servidor (undefined = API anterior). */
  rewardsEnabled?: boolean;
  redeemEnabled?: boolean;
  /** F35: sellos para el premio y premio vigentes (respaldo: 10 y «Paquete básico 30 gratis» si la API no los manda). */
  required: number;
  rewardName: string;
  total: number;
  valid: number;
  expired: number;
  consumed: number;
  lots: StampLot[];
  lotsTotal: number;
};

type LotDto = {
  id: string;
  reservaId: string;
  pagoReservaId: string;
  paqueteId: string;
  codigoPaquete: string;
  nombrePaquete: string;
  cantidad: number;
  consumidos: number;
  disponibles: number;
  obtenidoEnUtc: string;
  venceEnUtc: string;
  estado: string;
};

type BalanceDto = {
  clientePersonaId: string;
  numeroCliente: string;
  programaHabilitado: boolean;
  premiosHabilitados?: boolean;
  canjesHabilitados?: boolean;
  sellosRequeridos?: number;
  paquetePremioId?: string | null;
  nombrePaquetePremio?: string | null;
  /** F37: nombre del premio escrito por el club (si viene, se muestra tal cual). */
  textoPremio?: string | null;
  totalObtenidos: number;
  vigentes: number;
  vencidos: number;
  consumidos: number;
  historial: Page<LotDto>;
};

const STATES: LotState[] = ['Vigente', 'Vencido', 'Consumido'];

/** Texto del premio: «<paquete> gratis»; null = el club aún no elige paquete; undefined = API anterior a F35. */
export const rewardLabel = (name: string | null | undefined) => (name === undefined ? REWARD_NAME : name ? `${name} gratis` : 'Premio por definir');

const toBalance = (d: BalanceDto): PackageStamps => ({
  personId: d.clientePersonaId,
  number: d.numeroCliente,
  enabled: d.programaHabilitado,
  rewardsEnabled: d.premiosHabilitados,
  redeemEnabled: d.canjesHabilitados,
  required: d.sellosRequeridos && d.sellosRequeridos > 0 ? d.sellosRequeridos : STAMPS_FOR_REWARD,
  rewardName: d.textoPremio?.trim() || rewardLabel(d.nombrePaquetePremio),
  total: Number(d.totalObtenidos) || 0,
  valid: Number(d.vigentes) || 0,
  expired: Number(d.vencidos) || 0,
  consumed: Number(d.consumidos) || 0,
  lots: (d.historial?.elementos ?? []).map((l) => ({
    id: l.id,
    reservationId: l.reservaId,
    packageName: l.nombrePaquete,
    quantity: l.cantidad,
    consumed: l.consumidos,
    available: l.disponibles,
    obtainedUtc: l.obtenidoEnUtc,
    expiresUtc: l.venceEnUtc,
    state: (STATES.includes(l.estado as LotState) ? l.estado : 'Vigente') as LotState,
  })),
  lotsTotal: d.historial?.total ?? 0,
});

async function orPending(path: string, pageSize: number): Promise<PackageStamps | null> {
  try {
    return toBalance(await apiGet<BalanceDto>(path, { pagina: 1, tamanoPagina: pageSize }));
  } catch (e) {
    if (e instanceof ApiError && e.missingRoute) return null;
    throw e;
  }
}

export const getMyPackageStamps = (pageSize = 20) => orPending('/api/fidelidad/paquetes/yo', pageSize);
export const getMinorPackageStamps = (personId: string, pageSize = 20) =>
  orPending(`/api/fidelidad/paquetes/menores/${encodeURIComponent(personId)}`, pageSize);
export const getClientPackageStamps = (personId: string, pageSize = 20) =>
  orPending(`/api/administracion/fidelidad/paquetes/clientes/${encodeURIComponent(personId)}`, pageSize);

/** Sellos vigentes que vencen en los próximos `EXPIRING_DAYS` días (lotes vigentes con saldo). */
export function expiringSoon(b: PackageStamps): { count: number; firstUtc: string | null } {
  const limit = Date.now() + EXPIRING_DAYS * 86_400_000;
  const soon = b.lots.filter((l) => l.state === 'Vigente' && l.available > 0 && new Date(l.expiresUtc).getTime() <= limit);
  const first = soon.map((l) => l.expiresUtc).sort()[0] ?? null;
  return { count: soon.reduce((s, l) => s + l.available, 0), firstUtc: first };
}

const clubDay = new Intl.DateTimeFormat('es-MX', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'America/Cancun' });
export const stampDay = (iso: string) => clubDay.format(new Date(iso)).replace('.', '');

/* ---------- F35 · configuración del premio (solo Administrador) ---------- */

export type LoyaltyConfig = {
  required: number;
  rewardPackageId: string | null;
  rewardPackageName: string | null;
  /** F37: nombre libre del premio (1–120); vacío = «<paquete> gratis». */
  rewardText: string;
  rewardsEnabled: boolean;
  redeemEnabled: boolean;
  version: string;
};
type LoyaltyConfigDto = {
  sellosRequeridos: number;
  paquetePremioId: string | null;
  nombrePaquetePremio: string | null;
  textoPremio?: string | null;
  premiosHabilitados: boolean;
  canjesHabilitados: boolean;
  version: string;
};
const CONFIG_PATH = '/api/administracion/fidelidad/configuracion';
const toConfig = (d: LoyaltyConfigDto): LoyaltyConfig => ({
  required: d.sellosRequeridos,
  rewardPackageId: d.paquetePremioId,
  rewardPackageName: d.nombrePaquetePremio,
  rewardText: d.textoPremio ?? '',
  rewardsEnabled: d.premiosHabilitados,
  redeemEnabled: d.canjesHabilitados,
  version: d.version,
});

/** null = la ruta no está publicada. */
export async function getLoyaltyConfig(): Promise<LoyaltyConfig | null> {
  try {
    return toConfig(await apiGet<LoyaltyConfigDto>(CONFIG_PATH));
  } catch (e) {
    if (e instanceof ApiError && e.missingRoute) return null;
    throw e;
  }
}

/** Cambia la configuración para los premios nuevos (los ya generados conservan la suya). 409 = recargar; 400 = datos inválidos. */
export const saveLoyaltyConfig = async (c: LoyaltyConfig) =>
  toConfig(
    await apiPut<LoyaltyConfigDto>(CONFIG_PATH, {
      sellosRequeridos: c.required,
      paquetePremioId: c.rewardPackageId,
      textoPremio: c.rewardText.trim() || null,
      premiosHabilitados: c.rewardsEnabled,
      canjesHabilitados: c.redeemEnabled,
      version: c.version,
    }),
  );
