/*
 * Órdenes de alimentos (A01 + F44) · API real. Contrato: docs/ORDENES-ALIMENTOS.md
 * F44 (28 dic, pago por adelantado): las órdenes nuevas nacen `PendientePago` con plazo (`vencePagoEnUtc`, 10 min
 * configurables). Web: se pagan con Clip (`POST/GET /api/ordenes-alimentos/{id}/checkout/clip`, `versionOrden` +
 * `importeEsperado`). Mostrador: Recepción/Administración registra la terminal (`/cobro`, solo Tarjeta) ANTES de preparar.
 * Solo el pago confirmado pasa a `Recibido`; si no se paga a tiempo → `Vencida` (terminal, libera inventario).
 * Órdenes anteriores sin plazo conservan el cobro en `Listo`.
 *   Cliente (perfil activo):
 *     POST /api/ordenes-alimentos              { idOperacion, partidas[{ productoId, cantidad }], notas }
 *     GET  /api/ordenes-alimentos[/{id}]       propias (incluye las creadas en mostrador para el cliente)
 *   Personal (Administrador y Recepción):
 *     GET  /api/administracion/ordenes-alimentos[?estado&pagada&pagina&tamanoPagina] · GET …/{id}
 *     POST /api/administracion/ordenes-alimentos          alta en mostrador (clienteId o nombreRecogida)
 *     POST …/{id}/estado   { idOperacion, version, estado: EnPreparacion|Listo }
 *     POST …/{id}/cobro    { idOperacion, version, metodo: Tarjeta|Transferencia, referencia, importe = total }
 *     POST …/{id}/entrega  { idOperacion, version }  (requiere Listo + cobro confirmado; descuenta inventario)
 *     POST …/{id}/no-recogido { idOperacion, version, motivo, partidas[{ detalleId, cantidadMerma, cantidadReintegrada }] } (A03)
 *   GET /api/ordenes-alimentos/estado → { habilitadas, pagoEnLinea } (F26/F44, público): ¿se aceptan pedidos? ¿se pagan en línea?
 * Roles: Administrador y Recepción todo; Barra (A04) prepara, entrega y resuelve no recogidos, sin cobro ni mostrador.
 * Flujo: Recibido → EnPreparacion → Listo → (cobro) → Entregado. Recoger en barra; sin entrega en la línea.
 * Las escrituras devuelven 503 mientras Kevin no active `Alimentos:OrdenesHabilitadas` en Azure (OQ-05).
 * Reintentos: mismo idOperacion + mismo cuerpo. 409 = la orden cambió → recargar.
 */
import { ApiError, apiGet, apiPost, apiPostQuiet, type Page } from '@/lib/api';
import type { FoodOrderStatus } from './api';

type ApiStatus = 'PendientePago' | 'Vencida' | 'Recibido' | 'EnPreparacion' | 'Listo' | 'Entregado' | 'NoRecogido' | 'CerradaPorFaltante';
export type ChargeMethod = 'Tarjeta' | 'Transferencia';

type ApiOrder = {
  id: string;
  clienteId: string | null;
  esMostrador: boolean;
  nombreRecogida: string;
  notas: string | null;
  estado: ApiStatus;
  total: number;
  estadoPago: string;
  importeConfirmado: number;
  metodoCobro: ChargeMethod | null;
  referenciaCobro: string | null;
  creadaEnUtc: string;
  actualizadaEnUtc: string;
  enPreparacionEnUtc: string | null;
  listaEnUtc: string | null;
  pagoConfirmadoEnUtc: string | null;
  entregadaEnUtc: string | null;
  noRecogidoEnUtc?: string | null;
  /** Solo en consultas del personal. */
  motivoNoRecogido?: string | null;
  version: string;
  /** F44: plazo para pagar (null = orden anterior, se cobra en Listo) y entorno del pago Clip. */
  vencePagoEnUtc?: string | null;
  entornoPago?: 'Sandbox' | 'Production' | null;
  partidas: { id: string; productoId: string; sku: string; nombre: string; cantidad: number; precioUnitario: number; cantidadMerma?: number; cantidadReintegrada?: number; cantidadSinExistencia?: number }[];
  /** B06: faltantes (el cliente solo ve el indicador; el personal ve el historial). */
  tieneFaltantesAbiertos?: boolean;
  faltantes?: ApiShortage[] | null;
  cerradaPorFaltanteEnUtc?: string | null;
  motivoCierreFaltante?: string | null;
};
type ApiShortage = {
  id: string;
  detalleId: string;
  cantidad: number;
  reportadoPorId: string;
  reportadoEnUtc: string;
  motivo: string;
  resueltoPorId: string | null;
  resueltoEnUtc: string | null;
  motivoResolucion: string | null;
  cerradoConOrden: boolean;
};

/** B06: faltante reportado en una partida. Abierto = sin resolver y sin cierre de la orden. */
export type FoodShortage = { id: string; lineId: string; quantity: number; reason: string; reportedUtc: string; resolvedUtc: string | null; resolution: string | null; closedWithOrder: boolean; open: boolean };

export type FoodOrderLine = { id: string; productId: string; sku: string; name: string; quantity: number; unitPrice: number; waste: number; returned: number; noStock: number };

export type ApiFoodOrder = {
  id: string;
  /** Folio corto para barra y cliente: ALI- + 8 primeros del UUID. */
  folio: string;
  clientId: string | null;
  counter: boolean;
  pickupName: string;
  notes: string | null;
  status: FoodOrderStatus;
  total: number;
  paid: boolean;
  chargeMethod: ChargeMethod | null;
  chargeReference: string | null;
  createdUtc: string;
  readyUtc: string | null;
  paidUtc: string | null;
  deliveredUtc: string | null;
  notCollectedUtc: string | null;
  notCollectedReason: string | null;
  /** B06. */
  hasOpenShortages: boolean;
  shortages: FoodShortage[];
  closedShortageUtc: string | null;
  closedShortageReason: string | null;
  version: string;
  /** F44: plazo para pagar; null en órdenes anteriores (se cobraban en Listo). */
  paymentDueUtc: string | null;
  /** F44: pago de prueba (Clip Sandbox) o real; null si se cobró en terminal o es histórica. */
  paymentEnv: 'Sandbox' | 'Production' | null;
  lines: FoodOrderLine[];
};

const STATUS_FROM: Record<ApiStatus, FoodOrderStatus> = {
  PendientePago: 'pendiente_pago',
  Vencida: 'vencida',
  Recibido: 'recibido',
  EnPreparacion: 'en_preparacion',
  Listo: 'listo',
  Entregado: 'entregado',
  NoRecogido: 'no_recogido',
  CerradaPorFaltante: 'cerrada_faltante',
};
const STATUS_TO: Record<FoodOrderStatus, ApiStatus> = { pendiente_pago: 'PendientePago', vencida: 'Vencida', recibido: 'Recibido', en_preparacion: 'EnPreparacion', listo: 'Listo', entregado: 'Entregado', no_recogido: 'NoRecogido', cerrada_faltante: 'CerradaPorFaltante' };

export const foodFolio = (id: string) => `ALI-${id.slice(0, 8).toUpperCase()}`;

const fromApi = (o: ApiOrder): ApiFoodOrder => ({
  id: o.id,
  folio: foodFolio(o.id),
  clientId: o.clienteId,
  counter: o.esMostrador,
  pickupName: o.nombreRecogida,
  notes: o.notas,
  status: STATUS_FROM[o.estado] ?? 'recibido',
  total: o.total,
  paid: o.pagoConfirmadoEnUtc != null && o.importeConfirmado >= o.total,
  chargeMethod: o.metodoCobro,
  chargeReference: o.referenciaCobro,
  createdUtc: o.creadaEnUtc,
  readyUtc: o.listaEnUtc,
  paidUtc: o.pagoConfirmadoEnUtc,
  deliveredUtc: o.entregadaEnUtc,
  notCollectedUtc: o.noRecogidoEnUtc ?? null,
  notCollectedReason: o.motivoNoRecogido ?? null,
  hasOpenShortages: Boolean(o.tieneFaltantesAbiertos),
  shortages: (o.faltantes ?? []).map((f) => ({
    id: f.id,
    lineId: f.detalleId,
    quantity: f.cantidad,
    reason: f.motivo,
    reportedUtc: f.reportadoEnUtc,
    resolvedUtc: f.resueltoEnUtc,
    resolution: f.motivoResolucion,
    closedWithOrder: f.cerradoConOrden,
    open: !f.resueltoEnUtc && !f.cerradoConOrden,
  })),
  closedShortageUtc: o.cerradaPorFaltanteEnUtc ?? null,
  closedShortageReason: o.motivoCierreFaltante ?? null,
  version: o.version,
  paymentDueUtc: o.vencePagoEnUtc ?? null,
  paymentEnv: o.entornoPago ?? null,
  lines: o.partidas.map((p) => ({
    id: p.id,
    productId: p.productoId,
    sku: p.sku,
    name: p.nombre,
    quantity: p.cantidad,
    unitPrice: p.precioUnitario,
    waste: p.cantidadMerma ?? 0,
    returned: p.cantidadReintegrada ?? 0,
    noStock: p.cantidadSinExistencia ?? 0,
  })),
});

export const NOTES_MAX = 500;
export const PICKUP_MAX = 150;
export const REFERENCE_MAX = 150;
export const REASON_MAX = 500;

/** Abierta = todavía se puede preparar, cobrar, entregar o cerrar como no recogida. */
export const isOpenOrder = (o: ApiFoodOrder) => o.status === 'recibido' || o.status === 'en_preparacion' || o.status === 'listo';
/** F44: esperando el pago (no se prepara todavía). */
export const awaitingPayment = (o: ApiFoodOrder) => o.status === 'pendiente_pago';
/** Pedido terminado o cerrado (ya no se sigue). */
export const isFinished = (o: ApiFoodOrder) => o.status === 'entregado' || o.status === 'no_recogido' || o.status === 'cerrada_faltante' || o.status === 'vencida';
/** F44: página de pago con Clip de una orden web. */
export const foodPayPath = (id: string) => `/alimentos/pedido/${id}`;
export const MAX_QTY = 100;

/* ---------- ¿Está activo el módulo? ---------- */

const ZERO = '00000000-0000-0000-0000-000000000000';
let enabledCache: Promise<boolean | null> | null = null;
let onlinePay: boolean | null = null;

/** F44: ¿las órdenes web se pagan en línea con Clip? (se lee junto con `ordersEnabled`; null = aún no se sabe). */
export const onlineFoodPayment = () => onlinePay;

/**
 * F26: `GET /api/ordenes-alimentos/estado` (público) → { habilitadas }. No requiere sesión.
 * Si la ruta no existiera (backend anterior), se pregunta sin crear nada: un alta con idOperacion vacío responde
 * 503 con el módulo apagado y 400 si está activo. null = no se pudo saber.
 */
export function ordersEnabled(staff = false): Promise<boolean | null> {
  enabledCache ??= apiGet<{ habilitadas: boolean; pagoEnLinea?: boolean }>('/api/ordenes-alimentos/estado').then(
    (r) => {
      onlinePay = r.pagoEnLinea === true;
      return r.habilitadas;
    },
    (e) => {
      if (!(e instanceof ApiError && e.missingRoute)) {
        enabledCache = null;
        return null;
      }
      return probeEnabled(staff);
    },
  );
  return enabledCache;
}

function probeEnabled(staff: boolean): Promise<boolean | null> {
  return apiPostQuiet(staff ? '/api/administracion/ordenes-alimentos' : '/api/ordenes-alimentos', {
    idOperacion: ZERO,
    partidas: [{ productoId: ZERO, cantidad: 1 }],
    ...(staff ? { nombreRecogida: 'consulta' } : {}),
  }).then(
    () => true,
    (e) => {
      enabledCache = null;
      if (e instanceof ApiError && e.status === 503) return false;
      if (e instanceof ApiError && (e.status === 400 || e.status === 404 || e.status === 409)) return true;
      return null;
    },
  );
}

/** Mensaje para el 503 del módulo apagado. */
export const DISABLED_TEXT = 'El pedido de alimentos en línea todavía no está activo.';
export const isDisabledError = (e: unknown) => e instanceof ApiError && e.status === 503;

/* ---------- Cliente ---------- */

export type OrderItem = { productId: string; quantity: number };

export async function createMyFoodOrder(operationId: string, items: OrderItem[], notes: string): Promise<ApiFoodOrder> {
  return fromApi(
    await apiPost<ApiOrder>('/api/ordenes-alimentos', {
      idOperacion: operationId,
      partidas: items.map((i) => ({ productoId: i.productId, cantidad: i.quantity })),
      notas: notes.trim() || null,
    }),
  );
}

export const getMyFoodOrder = async (id: string) => fromApi(await apiGet<ApiOrder>(`/api/ordenes-alimentos/${id}`));

export async function listMyFoodOrders(): Promise<ApiFoodOrder[]> {
  const r = await apiGet<Page<ApiOrder>>('/api/ordenes-alimentos', { pagina: 1, tamanoPagina: 20 });
  return r.elementos.map(fromApi);
}

/* ---------- Personal ---------- */

const ADMIN = '/api/administracion/ordenes-alimentos';

/** Bandeja: `status` filtra por estado; sin él, las 100 más recientes. */
export async function listFoodOrders(status?: FoodOrderStatus): Promise<{ items: ApiFoodOrder[]; total: number }> {
  const r = await apiGet<Page<ApiOrder>>(ADMIN, { pagina: 1, tamanoPagina: 100, ...(status ? { estado: STATUS_TO[status] } : {}) });
  return { items: r.elementos.map(fromApi), total: r.total };
}

/**
 * Por atender = (F44) Pendientes de pago + Recibido + En preparación + Listo (las más antiguas primero).
 * `withPayment=false` para Barra: no ve las que esperan pago (la API tampoco se las da).
 */
export async function listPendingFoodOrders(withPayment = true): Promise<ApiFoodOrder[]> {
  const states = withPayment ? (['pendiente_pago', 'recibido', 'en_preparacion', 'listo'] as const) : (['recibido', 'en_preparacion', 'listo'] as const);
  // La cola de cobro no debe tumbar la de cocina si falla (p. ej. permisos): solo esa se trata como vacía.
  const parts = await Promise.all(states.map((s) => (s === 'pendiente_pago' ? listFoodOrders(s).catch(() => ({ items: [] as ApiFoodOrder[], total: 0 })) : listFoodOrders(s))));
  return parts.flatMap((p) => p.items).sort((a, b) => a.createdUtc.localeCompare(b.createdUtc));
}

export const getFoodOrder = async (id: string) => fromApi(await apiGet<ApiOrder>(`${ADMIN}/${id}`));

export async function createCounterFoodOrder(d: { operationId: string; clientId: string | null; pickupName: string; items: OrderItem[]; notes: string }): Promise<ApiFoodOrder> {
  return fromApi(
    await apiPost<ApiOrder>(ADMIN, {
      idOperacion: d.operationId,
      ...(d.clientId ? { clienteId: d.clientId } : { nombreRecogida: d.pickupName.trim() }),
      partidas: d.items.map((i) => ({ productoId: i.productId, cantidad: i.quantity })),
      notas: d.notes.trim() || null,
    }),
  );
}

export const advanceFoodOrder = async (o: ApiFoodOrder, operationId: string, to: 'en_preparacion' | 'listo') =>
  fromApi(await apiPost<ApiOrder>(`${ADMIN}/${o.id}/estado`, { idOperacion: operationId, version: o.version, estado: STATUS_TO[to] }));

export const chargeFoodOrder = async (o: ApiFoodOrder, operationId: string, method: ChargeMethod, reference: string) =>
  fromApi(
    await apiPost<ApiOrder>(`${ADMIN}/${o.id}/cobro`, { idOperacion: operationId, version: o.version, metodo: method, referencia: reference.trim(), importe: o.total }),
  );

export const deliverFoodOrder = async (o: ApiFoodOrder, operationId: string) =>
  fromApi(await apiPost<ApiOrder>(`${ADMIN}/${o.id}/entrega`, { idOperacion: operationId, version: o.version }));

export type NotCollectedLine = { detailId: string; waste: number; returned: number };

/** A03: cierra una orden abierta como no recogida; cada unidad va a merma (se tira) o regresa al inventario. */
export const resolveNotCollected = async (o: ApiFoodOrder, operationId: string, reason: string, lines: NotCollectedLine[]) =>
  fromApi(
    await apiPost<ApiOrder>(`${ADMIN}/${o.id}/no-recogido`, {
      idOperacion: operationId,
      version: o.version,
      motivo: reason.trim(),
      partidas: lines.map((l) => ({ detalleId: l.detailId, cantidadMerma: l.waste, cantidadReintegrada: l.returned })),
    }),
  );

/* ---------- B06 · faltantes (docs/FALTANTES-ALIMENTOS.md) ---------- */

/** Barra, Recepción o Administración: reporta que falta producto en una partida (uno abierto por partida). */
export const reportShortage = async (o: ApiFoodOrder, operationId: string, lineId: string, quantity: number, reason: string) =>
  fromApi(await apiPost<ApiOrder>(`${ADMIN}/${o.id}/faltantes`, { idOperacion: operationId, version: o.version, detalleId: lineId, cantidad: quantity, motivo: reason.trim() }));

/** Recepción o Administración: el producto se repuso (el inventario debe alcanzar para toda la partida). */
export const resolveShortage = async (o: ApiFoodOrder, operationId: string, shortageId: string, reason: string) =>
  fromApi(await apiPost<ApiOrder>(`${ADMIN}/${o.id}/faltantes/${shortageId}/resolver`, { idOperacion: operationId, version: o.version, motivo: reason.trim() }));

/** Cada partida reparte exactamente su cantidad: merma (se tira) + reintegrada (vuelve libre) + sin existencia (ya faltaba). */
export type ShortageCloseLine = { detailId: string; waste: number; returned: number; noStock: number };

/** Recepción o Administración: cierra sin cobrar una orden abierta y no pagada con faltante abierto → `cerrada_faltante`. */
export const closeForShortage = async (o: ApiFoodOrder, operationId: string, reason: string, lines: ShortageCloseLine[]) =>
  fromApi(
    await apiPost<ApiOrder>(`${ADMIN}/${o.id}/cierre-por-faltante`, {
      idOperacion: operationId,
      version: o.version,
      motivo: reason.trim(),
      partidas: lines.map((l) => ({ detalleId: l.detailId, cantidadMerma: l.waste, cantidadReintegrada: l.returned, cantidadSinExistencia: l.noStock })),
    }),
  );
