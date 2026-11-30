/*
 * Órdenes de alimentos (A01) · API real. Contrato: docs/ORDENES-ALIMENTOS.md
 *   Cliente (perfil activo):
 *     POST /api/ordenes-alimentos              { idOperacion, partidas[{ productoId, cantidad }], notas }
 *     GET  /api/ordenes-alimentos[/{id}]       propias (incluye las creadas en mostrador para el cliente)
 *   Personal (Administrador y Recepción):
 *     GET  /api/administracion/ordenes-alimentos[?estado&pagada&pagina&tamanoPagina] · GET …/{id}
 *     POST /api/administracion/ordenes-alimentos          alta en mostrador (clienteId o nombreRecogida)
 *     POST …/{id}/estado   { idOperacion, version, estado: EnPreparacion|Listo }
 *     POST …/{id}/cobro    { idOperacion, version, metodo: Tarjeta|Transferencia, referencia, importe = total }
 *     POST …/{id}/entrega  { idOperacion, version }  (requiere Listo + cobro confirmado; descuenta inventario)
 * Flujo: Recibido → EnPreparacion → Listo → (cobro) → Entregado. Recoger en barra; sin entrega en la línea.
 * Las escrituras devuelven 503 mientras Kevin no active `Alimentos:OrdenesHabilitadas` en Azure (OQ-05).
 * Reintentos: mismo idOperacion + mismo cuerpo. 409 = la orden cambió → recargar.
 */
import { ApiError, apiGet, apiPost, apiPostQuiet, type Page } from '@/lib/api';
import type { FoodOrderStatus } from './api';

type ApiStatus = 'Recibido' | 'EnPreparacion' | 'Listo' | 'Entregado';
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
  version: string;
  partidas: { id: string; productoId: string; sku: string; nombre: string; cantidad: number; precioUnitario: number }[];
};

export type FoodOrderLine = { id: string; productId: string; sku: string; name: string; quantity: number; unitPrice: number };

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
  version: string;
  lines: FoodOrderLine[];
};

const STATUS_FROM: Record<ApiStatus, FoodOrderStatus> = {
  Recibido: 'recibido',
  EnPreparacion: 'en_preparacion',
  Listo: 'listo',
  Entregado: 'entregado',
};
const STATUS_TO: Record<FoodOrderStatus, ApiStatus> = { recibido: 'Recibido', en_preparacion: 'EnPreparacion', listo: 'Listo', entregado: 'Entregado' };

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
  version: o.version,
  lines: o.partidas.map((p) => ({ id: p.id, productId: p.productoId, sku: p.sku, name: p.nombre, quantity: p.cantidad, unitPrice: p.precioUnitario })),
});

export const NOTES_MAX = 500;
export const PICKUP_MAX = 150;
export const REFERENCE_MAX = 150;
export const MAX_QTY = 100;

/* ---------- ¿Está activo el módulo? ---------- */

const ZERO = '00000000-0000-0000-0000-000000000000';
let enabledCache: Promise<boolean | null> | null = null;

/**
 * La API no publica la bandera `OrdenesHabilitadas`. Se pregunta sin crear nada: un alta con idOperacion vacío
 * responde 503 si el módulo está apagado y 400 si está activo (la API revisa la bandera antes de validar).
 * null = no se pudo saber (sin sesión, sin permiso, error de red). Requiere sesión.
 * TODO F26: sustituir por GET de estado cuando Kevin lo publique.
 */
export function ordersEnabled(staff = false): Promise<boolean | null> {
  enabledCache ??= apiPostQuiet(staff ? '/api/administracion/ordenes-alimentos' : '/api/ordenes-alimentos', {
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
  return enabledCache;
}

/** Mensaje para el 503 del módulo apagado. */
export const DISABLED_TEXT = 'El pedido de alimentos en línea todavía no está activo en el servidor (falta que Kevin lo habilite).';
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

/** Por atender = Recibido + En preparación + Listo (las más antiguas primero: así se atienden). */
export async function listPendingFoodOrders(): Promise<ApiFoodOrder[]> {
  const parts = await Promise.all((['recibido', 'en_preparacion', 'listo'] as const).map((s) => listFoodOrders(s)));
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
