/**
 * F36 · extras con costo por persona al reservar (CONTRATO PROPUESTO a Kevin, 17 dic; ver docs/ROADMAP.md §8 F36).
 *
 *   GET /api/paquetes                                   → cada paquete trae `extras[]` (solo activos, en orden)
 *   GET /api/administracion/paquetes/{id}/extras        → { version, extras[] } (Administrador y Recepción; incluye inactivos)
 *   PUT /api/administracion/paquetes/{id}/extras        ← { version, extras[] } lista COMPLETA (409 = recargar)
 *   GET /api/disponibilidad                             → cada horario trae `extras[{ extraId, disponibles }]` (null = sin tope)
 *   POST /api/reservas y /api/reservas/mostrador        ← participantes[].extras = [{ extraId, cantidad }]
 *   Detalle de reserva (web y panel)                    → participantes[].extras = [{ extraId, nombre, precio, cantidad, enClub }]
 *   POST /api/reservas/administracion/{id}/extras       ← extra agregado en el club y cobrado ahí (Administrador/Recepción)
 *
 * Reglas del cliente (17 dic): los extras van POR PAQUETE: una persona con N paquetes elige cuántos de cada uno (0..N).
 * `grupo` = opciones excluyentes por paquete (p. ej. «Rifle»): las cantidades del grupo suman N y la opción `porDefecto`
 * cubre lo que no se elija. Sin grupo = adicional (0..N). `productoId` = artículo del inventario que limita cuántos se
 * pueden reservar por turno (p. ej. 3 rifles full auto). Sin descuento CARTAQ en extras. Precios con IVA incluido.
 * El SERVIDOR calcula el precio final: aquí solo se estima. Sin la ruta (404) el panel muestra «pendiente» y al
 * reservar no se ofrecen extras.
 */
import { apiGet, apiPost, apiPut } from '@/lib/api';

export type PackageExtra = {
  id: string;
  name: string;
  description: string;
  price: number;
  /** Opciones excluyentes con el mismo grupo; null = adicional suelto. */
  group: string | null;
  /** Dentro de un grupo, la opción que viene elegida. */
  isDefault: boolean;
  order: number;
  active: boolean;
  /** Artículo del inventario que limita cuántos se reservan por turno (null = sin tope). */
  productId: string | null;
};

export type ApiExtra = { id: string; nombre: string; descripcion: string | null; precio: number; grupo: string | null; porDefecto: boolean; orden: number; activo?: boolean; productoId?: string | null };
/** Extra elegido por un participante, tal como lo guarda la reserva (`enClub` = agregado y cobrado en el club). */
export type ChosenExtra = { extraId: string; nombre: string; precio: number; cantidad?: number; enClub?: boolean };
/** Selección de una persona: cuántos de cada extra (por paquete). */
export type ExtraPick = { extraId: string; quantity: number };
/** Disponibles por extra en un turno (null = sin tope). */
export type ExtraStock = Record<string, number | null>;

export const extraFromApi = (e: ApiExtra): PackageExtra => ({
  id: e.id,
  name: e.nombre,
  description: e.descripcion ?? '',
  price: e.precio,
  group: e.grupo?.trim() || null,
  isDefault: e.porDefecto,
  order: e.orden,
  active: e.activo ?? true,
  productId: e.productoId ?? null,
});

const extraToApi = (e: PackageExtra, i: number) => ({
  // Extras nuevos van sin id: la API lo asigna.
  ...(e.id.startsWith('nuevo-') ? {} : { id: e.id }),
  nombre: e.name.trim(),
  descripcion: e.description.trim() || null,
  precio: e.price,
  grupo: e.group?.trim() || null,
  porDefecto: e.isDefault,
  orden: i,
  activo: e.active,
  productoId: e.productId,
});

/* ---------- Panel ---------- */

export type ExtrasDoc = { version: string; extras: PackageExtra[] };
const adminPath = (packageId: string) => `/api/administracion/paquetes/${encodeURIComponent(packageId)}/extras`;

export async function getPackageExtras(packageId: string): Promise<ExtrasDoc> {
  const d = await apiGet<{ version: string; extras: ApiExtra[] }>(adminPath(packageId));
  return { version: d.version, extras: d.extras.map(extraFromApi).sort((a, b) => a.order - b.order) };
}

export async function savePackageExtras(packageId: string, doc: ExtrasDoc): Promise<ExtrasDoc> {
  const d = await apiPut<{ version: string; extras: ApiExtra[] }>(adminPath(packageId), { version: doc.version, extras: doc.extras.map(extraToApi) });
  return { version: d.version, extras: d.extras.map(extraFromApi).sort((a, b) => a.order - b.order) };
}

/** Problema de la lista antes de guardar, o null. */
export function extrasProblem(list: PackageExtra[]): string | null {
  for (const [i, e] of list.entries()) {
    if (!e.name.trim()) return `Extra ${i + 1}: escribe el nombre.`;
    if (!Number.isFinite(e.price) || e.price < 0) return `«${e.name}»: el precio debe ser 0 o más.`;
  }
  for (const [group, items] of groupsOf(list.filter((e) => e.active))) {
    if (items.filter((e) => e.isDefault).length !== 1) return `Grupo «${group}»: marca exactamente una opción como «por defecto».`;
  }
  return null;
}

/* ---------- Al reservar ---------- */

/** Grupos de opciones excluyentes (en orden) → sus extras. */
export function groupsOf(list: PackageExtra[]): Map<string, PackageExtra[]> {
  const out = new Map<string, PackageExtra[]>();
  for (const e of list) if (e.group) out.set(e.group, [...(out.get(e.group) ?? []), e]);
  return out;
}
export const looseOf = (list: PackageExtra[]) => list.filter((e) => !e.group);
const defaultOf = (items: PackageExtra[]) => items.find((e) => e.isDefault) ?? items[0]!;

export const qtyIn = (picks: ExtraPick[] | undefined, id: string) => picks?.find((p) => p.extraId === id)?.quantity ?? 0;
const withQty = (picks: ExtraPick[], id: string, n: number) => [...picks.filter((p) => p.extraId !== id), ...(n > 0 ? [{ extraId: id, quantity: n }] : [])];

/** Selección inicial para N paquetes: todos con la opción por defecto de cada grupo; ningún adicional. */
export const defaultExtras = (list: PackageExtra[], packages = 1): ExtraPick[] => [...groupsOf(list).values()].map((items) => ({ extraId: defaultOf(items).id, quantity: packages }));

/**
 * Cambia cuántos paquetes llevan la opción `id` de un grupo; las demás opciones se ajustan para que el grupo sume N
 * (primero la opción por defecto, luego las demás en orden).
 */
export function setGroupQty(list: PackageExtra[], picks: ExtraPick[], id: string, n: number, packages: number): ExtraPick[] {
  const group = list.find((e) => e.id === id)?.group;
  const items = list.filter((e) => e.group && e.group === group);
  let next = withQty(picks, id, Math.max(0, Math.min(packages, n)));
  const order = [defaultOf(items), ...items.filter((e) => !e.isDefault)].filter((e) => e.id !== id);
  let diff = packages - items.reduce((s, e) => s + qtyIn(next, e.id), 0);
  for (const e of order) {
    if (diff === 0) break;
    const q = qtyIn(next, e.id);
    const nq = Math.max(0, q + diff);
    diff -= nq - q;
    next = withQty(next, e.id, nq);
  }
  return next;
}
export const setLooseQty = (picks: ExtraPick[], id: string, n: number, packages: number) => withQty(picks, id, Math.max(0, Math.min(packages, n)));

/** Ajusta una selección al cambiar los extras del paquete o la cantidad de paquetes de la persona. */
export function normalizeExtras(list: PackageExtra[], picks: ExtraPick[] | undefined, packages: number): ExtraPick[] {
  let next = (picks ?? []).filter((p) => list.some((e) => e.id === p.extraId)).map((p) => ({ ...p, quantity: Math.min(p.quantity, packages) }));
  for (const items of groupsOf(list).values()) {
    const sum = items.reduce((s, e) => s + qtyIn(next, e.id), 0);
    if (sum !== packages) next = setGroupQty(list, next, defaultOf(items).id, qtyIn(next, defaultOf(items).id) + packages - sum, packages);
  }
  return next;
}

/** Estimado de extras de una persona: precio × cantidad (el total real lo calcula el servidor). */
export const extrasCost = (list: PackageExtra[], picks: ExtraPick[] | undefined) =>
  (picks ?? []).reduce((s, p) => s + (list.find((e) => e.id === p.extraId)?.price ?? 0) * p.quantity, 0);

/** Lo que piden las demás personas de la misma reserva (para no pasar el tope del turno). */
export function takenByOthers(all: (ExtraPick[] | undefined)[], self: number): Record<string, number> {
  const out: Record<string, number> = {};
  all.forEach((picks, i) => {
    if (i !== self) for (const p of picks ?? []) out[p.extraId] = (out[p.extraId] ?? 0) + p.quantity;
  });
  return out;
}

/** Problema de la selección contra el tope del turno, o null. */
export function stockProblem(list: PackageExtra[], all: (ExtraPick[] | undefined)[], stock: ExtraStock | null): string | null {
  if (!stock) return null;
  const used = takenByOthers(all, -1);
  for (const e of list) {
    const left = stock[e.id];
    if (left != null && (used[e.id] ?? 0) > left) return left === 0 ? `«${e.name}» está agotado en este horario.` : `De «${e.name}» solo quedan ${left} en este horario.`;
  }
  return null;
}

/** Cuerpo de la reserva: `[{ extraId, cantidad }]`. */
export const toApiPicks = (picks: ExtraPick[]) => picks.filter((p) => p.quantity > 0).map((p) => ({ extraId: p.extraId, cantidad: p.quantity }));

/* ---------- En el club ---------- */

export type ClubCharge = 'Tarjeta' | 'Transferencia';
/**
 * Extra agregado al llegar (Administrador/Recepción): se cobra en el club (sin Clip), como en Alimentos. 409 = versión
 * vieja, agotado o reserva ya cerrada → recargar.
 */
export const addClubExtra = (
  reservationId: string,
  d: { operationId: string; participantId: string; extraId: string; quantity: number; method: ClubCharge; reference: string },
) =>
  apiPost<unknown>(`/api/reservas/administracion/${encodeURIComponent(reservationId)}/extras`, {
    idOperacion: d.operationId,
    participanteId: d.participantId,
    extraId: d.extraId,
    cantidad: d.quantity,
    metodo: d.method,
    referencia: d.reference.trim(),
  });
