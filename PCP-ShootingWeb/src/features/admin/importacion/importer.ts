/*
 * Importación y exportación masiva de productos de la tienda (formato WooCommerce del cliente) · F30.
 * Contrato: docs/IMPORTACION-PRODUCTOS.md
 *   1. El frontend lee el CSV y arma el lote JSON (productos, opciones/calibres F29, categoría › tipo F28, marca).
 *   2. POST /api/administracion/productos/importacion?soloValidar=true → resultado por fila, sin guardar nada.
 *   3. POST …?soloValidar=false + Idempotency-Key (misma clave en reintentos del MISMO lote) → todo o nada.
 *   4. Fotos por SKU con los `productoId` definitivos (POST /api/productos/{id}/imagen; F23 `agregar=true`).
 * El SKU identifica el producto: volver a importar no duplica. Existencias = saldo objetivo (no se suman).
 */
import { ApiError, apiGetAll, apiPostEnvelope, muteNotices } from '@/lib/api';
import {
  IMAGE_ACCEPT,
  IMAGE_MAX_BYTES,
  MAX_PRODUCT_IMAGES,
  addProductImage,
  listStoreProducts,
  uploadProductImage,
  type ApiAdminProduct,
} from '@/features/admin/productosApi';
import { categoryPath, listAdminCategories, rootsOf, slugify, type AdminStoreCategory } from '@/features/tienda/categoriasApi';
import { listAdminBrands, type BrandDraft } from '@/features/marcas/api';
import { toCsv } from './csv';
import type { WooProduct } from './woo';

export const norm = (s: string) =>
  s
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/\s+/g, ' ')
    .trim();

export type Context = {
  products: ApiAdminProduct[];
  /** SKU (normalizado) → categoría interna de productos que NO son de la tienda (alimentos, consumibles…). */
  otherSkus: Map<string, number>;
  /** null = backend sin F24 (no se asignan categorías ni marcas). */
  categories: AdminStoreCategory[] | null;
  brands: BrandDraft[];
};

export async function loadContext(): Promise<Context> {
  const [products, all, categories, brands] = await Promise.all([
    listStoreProducts(),
    apiGetAll<{ sku: string; categoria: number }>('/api/administracion/productos'),
    listAdminCategories().catch(() => null),
    listAdminBrands().catch(() => [] as BrandDraft[]),
  ]);
  // F30 admite tienda (0), playeras (2) y decorativos (3); alimentos (1) y consumibles (4) van por su propia gestión.
  const otherSkus = new Map(all.filter((p) => p.categoria === 1 || p.categoria === 4).map((p) => [norm(p.sku), p.categoria]));
  return { products, otherSkus, categories, brands };
}

/** Cómo resolver cada nombre del archivo: a una categoría/marca existente (id) o crear una nueva (''). */
export type Mapping = Record<string, string>;

export type PlanItem = {
  line: number;
  sku: string;
  name: string;
  /** Local: lo que se espera. Tras validar con la API, lo que dice el servidor ('error' con su mensaje). */
  action: 'crear' | 'actualizar' | 'omitir' | 'error';
  reason?: string;
  source: WooProduct;
  existing: ApiAdminProduct | null;
  category: string | null;
  /** «Tipo» (segundo nivel, F28): se resuelve dentro de su categoría. */
  type: string | null;
  brand: string | null;
  photos: File[];
};

export type Plan = {
  items: PlanItem[];
  categoryNames: Map<string, string>;
  typeNames: Map<string, { root: string; name: string }>;
  brandNames: Map<string, string>;
  /** Fotos que no coinciden con ningún SKU del archivo. */
  unmatchedPhotos: string[];
};

const ORDER_NUM = /_(\d+)$/;

/** Agrupa las fotos por SKU: «SKU.jpg» = principal; «SKU_2.jpg», «SKU_3.jpg»… = adicionales (en ese orden). */
function photosBySku(files: File[], skus: string[]): { map: Map<string, File[]>; unmatched: string[] } {
  const known = new Map(skus.map((s) => [norm(s), s]));
  const groups = new Map<string, { file: File; n: number }[]>();
  const unmatched: string[] = [];
  for (const f of files) {
    if (!IMAGE_ACCEPT.split(',').includes(f.type)) {
      unmatched.push(`${f.name} (no es JPG, PNG o WebP)`);
      continue;
    }
    if (f.size > IMAGE_MAX_BYTES) {
      unmatched.push(`${f.name} (pesa más de 5 MB)`);
      continue;
    }
    const base = norm(f.name.replace(/\.[^.]+$/, ''));
    const m = base.match(ORDER_NUM);
    const sku = known.has(base) ? base : m && known.has(base.replace(ORDER_NUM, '')) ? base.replace(ORDER_NUM, '') : null;
    if (!sku) {
      unmatched.push(f.name);
      continue;
    }
    const n = known.has(base) ? 1 : Number(m![1]);
    groups.set(sku, [...(groups.get(sku) ?? []), { file: f, n }]);
  }
  const map = new Map([...groups].map(([k, list]) => [k, list.sort((a, b) => a.n - b.n).map((x) => x.file)]));
  return { map, unmatched };
}

/** Plan local: qué fila es nueva o se actualiza (por SKU), fotos y nombres de categorías/tipos/marcas. La API valida el resto. */
export function buildPlan(source: WooProduct[], ctx: Context, photos: File[]): Plan {
  const bySku = new Map(ctx.products.map((p) => [norm(p.sku), p]));
  const { map: photoMap, unmatched } = photosBySku(photos, source.map((p) => p.sku));
  const categoryNames = new Map<string, string>();
  const typeNames = new Map<string, { root: string; name: string }>();
  const brandNames = new Map<string, string>();

  const items = source.map((p): PlanItem => {
    const key = norm(p.sku);
    const existing = bySku.get(key) ?? null;
    const category = p.categoryPath[0] ?? null;
    const type = p.categoryPath[1] ?? null;
    const base = { line: p.line, sku: p.sku, name: p.name, source: p, existing, category, type, brand: p.brand, photos: photoMap.get(key) ?? [] };
    // Alimentos y consumibles no se importan por aquí (la API lo rechazaría y frenaría todo el lote).
    if (ctx.otherSkus.has(key)) return { ...base, action: 'omitir', reason: 'Ese SKU es de un alimento o consumible: se gestiona en su propia sección.' };
    if (category) categoryNames.set(norm(category), category);
    if (category && type) typeNames.set(`${norm(category)}|${norm(type)}`, { root: category, name: type });
    if (p.brand) brandNames.set(norm(p.brand), p.brand);
    return { ...base, action: existing ? 'actualizar' : 'crear' };
  });
  return { items, categoryNames, typeNames, brandNames, unmatchedPhotos: unmatched };
}

export const rootCategories = (ctx: Context) => rootsOf(ctx.categories ?? []);

/** Propuesta inicial: si ya existe una categoría/marca con el mismo nombre (o dirección web), se usa; si no, se crea. */
export function suggestMapping(names: Map<string, string>, existing: { id: string | null; name: string; slug: string }[]): Mapping {
  const out: Mapping = {};
  for (const [key, name] of names) {
    const hit = existing.find((e) => e.id && (norm(e.name) === key || e.slug === slugify(name)));
    out[key] = hit?.id ?? '';
  }
  return out;
}

export type RunOptions = {
  /** Publicar todos los productos (si no, solo los que traen Published = 1; el resto conserva su estado o entra como borrador). */
  publishAll: boolean;
  /** En productos que ya existen, ajustar sus existencias al valor del archivo. */
  updateStock: boolean;
};

/* ---------- Lote F30 ---------- */

type BatchOption = { sku: string; valor: string; precio: number | null; existencia?: number; activa?: boolean };
export type BatchRow = {
  fila: number;
  sku: string;
  nombre: string;
  descripcion?: string;
  notasMarkdown?: string;
  precio?: number;
  existencia?: number;
  publicado?: boolean;
  categoria?: string;
  subcategoria?: string;
  marca?: string;
  nombreOpcion?: string;
  opciones?: BatchOption[];
};

export const BATCH_MAX_ENTRIES = 2000;

const numOrUndef = (n: number | null) => (n == null || Number.isNaN(n) ? undefined : n);

/** CSV → lote JSON de F30. Categoría/marca: id si se eligió «Usar existente»; si no, el nombre (la API la crea). */
export function buildBatch(plan: Plan, catMap: Mapping, brandMap: Mapping, opts: RunOptions): BatchRow[] {
  return plan.items
    .filter((i) => i.action !== 'omitir')
    .map((i) => {
      const p = i.source;
      const stockAllowed = !i.existing || opts.updateStock;
      const row: BatchRow = { fila: p.line, sku: p.sku, nombre: p.name };
      if (p.shortDescription) row.descripcion = p.shortDescription;
      if (p.notes) row.notasMarkdown = p.notes;
      // Sin «Publicar todos»: un borrador del archivo no despublica un producto que ya está a la venta (se omite el campo).
      if (opts.publishAll || p.published) row.publicado = true;
      if (i.category) row.categoria = catMap[norm(i.category)] || i.category;
      if (i.category && i.type) row.subcategoria = i.type;
      if (i.brand) row.marca = brandMap[norm(i.brand)] || i.brand;
      if (p.type === 'variable') {
        row.nombreOpcion = (p.optionName ?? 'Opción').slice(0, 40);
        row.opciones = p.variations.map((v) => {
          const o: BatchOption = { sku: v.sku, valor: v.value, precio: numOrUndef(v.price) ?? null };
          const stock = numOrUndef(v.stock);
          if (stockAllowed && stock !== undefined) o.existencia = stock;
          if (!v.published) o.activa = false;
          return o;
        });
      } else {
        const price = numOrUndef(p.price);
        if (price !== undefined) row.precio = price;
        const stock = numOrUndef(p.stock);
        if (stockAllowed && stock !== undefined) row.existencia = stock;
      }
      return row;
    });
}

export const batchEntries = (rows: BatchRow[]) => rows.reduce((s, r) => s + 1 + (r.opciones?.length ?? 0), 0);

export type BatchResult = {
  soloValidar: boolean;
  valido: boolean;
  aplicado: boolean;
  total: number;
  idLote: string | null;
  filas: { fila: number; sku: string; resultado: 'creado' | 'actualizado' | 'error'; mensaje: string; productoId: string | null }[];
};

const IMPORT_PATH = '/api/administracion/productos/importacion';

/** Valida el lote completo sin guardar nada. */
export async function validateBatch(rows: BatchRow[]): Promise<BatchResult> {
  return (await apiPostEnvelope<BatchResult>(IMPORT_PATH, rows, { query: { soloValidar: true } })).data;
}

/** Misma clave para el mismo contenido (reintentos seguros); contenido distinto = clave nueva. */
let lastKey: { signature: string; key: string } | null = null;
function idempotencyKeyFor(rows: BatchRow[]) {
  const signature = JSON.stringify(rows);
  if (lastKey?.signature !== signature) lastKey = { signature, key: crypto.randomUUID() };
  return lastKey.key;
}

/** Aplica el lote (todo o nada). Un 422 trae el mismo sobre con los errores por fila. */
export async function applyBatch(rows: BatchRow[]): Promise<BatchResult> {
  const r = await apiPostEnvelope<BatchResult>(IMPORT_PATH, rows, {
    query: { soloValidar: false },
    headers: { 'Idempotency-Key': idempotencyKeyFor(rows) },
    okStatuses: [422],
  });
  return r.data;
}

/** Une el resultado de la API con el plan: cada fila queda como la ve el servidor. */
export function withServerResult(plan: Plan, result: BatchResult): Plan {
  const byFila = new Map(result.filas.map((f) => [f.fila, f]));
  return {
    ...plan,
    items: plan.items.map((i) => {
      const f = byFila.get(i.line);
      if (!f || i.action === 'omitir') return i;
      return { ...i, action: f.resultado === 'error' ? 'error' : f.resultado === 'creado' ? 'crear' : 'actualizar', reason: f.resultado === 'error' ? f.mensaje : undefined };
    }),
  };
}

/* ---------- Fotos (después de aplicar) ---------- */

export type PhotoResult = { sku: string; name: string; status: 'subidas' | 'omitidas' | 'error'; message: string };
export type Progress = { done: number; total: number; current: string };

/** La API puede rechazar por choque de transacciones y pide reintentar con el mismo idOperacion. */
const isTransientConflict = (e: unknown) => e instanceof ApiError && e.status === 409 && /reintenta con el mismo idoperacion/i.test(e.message);
async function withRetry<T>(run: () => Promise<T>, attempts = 4): Promise<T> {
  for (let i = 0; ; i++) {
    try {
      return await run();
    } catch (e) {
      if (!isTransientConflict(e) || i >= attempts - 1) throw e;
      await new Promise((r) => setTimeout(r, 400 * (i + 1) + Math.random() * 300));
    }
  }
}
const errText = (e: unknown) => (e instanceof ApiError ? e.message : e instanceof Error ? e.message : 'Error desconocido');

/** Sube las fotos por SKU con el `productoId` definitivo. Si el producto ya tenía fotos, no se tocan. */
export async function uploadPhotos(plan: Plan, result: BatchResult, onProgress: (p: Progress) => void): Promise<PhotoResult[]> {
  const ids = new Map(result.filas.filter((f) => f.productoId).map((f) => [norm(f.sku), f.productoId!]));
  const todo = plan.items.filter((i) => i.photos.length && ids.has(norm(i.sku)));
  const out: PhotoResult[] = [];
  return muteNotices(async () => {
    for (const [n, item] of todo.entries()) {
      onProgress({ done: n, total: todo.length, current: item.name });
      const had = (item.existing?.images?.length ?? 0) > 0 || Boolean(item.existing?.imageUrl);
      if (had) {
        out.push({ sku: item.sku, name: item.name, status: 'omitidas', message: 'Ya tenía fotos: no se cambiaron (edítalas en su ficha).' });
        continue;
      }
      const id = ids.get(norm(item.sku))!;
      const files = item.photos.slice(0, MAX_PRODUCT_IMAGES);
      try {
        const mainOp = crypto.randomUUID();
        await withRetry(() => uploadProductImage(id, files[0]!, mainOp));
        for (const f of files.slice(1)) {
          const op = crypto.randomUUID();
          await withRetry(() => addProductImage(id, f, op));
        }
        out.push({ sku: item.sku, name: item.name, status: 'subidas', message: `${files.length} foto${files.length === 1 ? '' : 's'}` });
      } catch (e) {
        out.push({ sku: item.sku, name: item.name, status: 'error', message: `${errText(e)} Puedes volver a importar solo las fotos o subirlas en su ficha.` });
      }
    }
    onProgress({ done: todo.length, total: todo.length, current: '' });
    return out;
  });
}

/* ---------- Reporte y exportación ---------- */

export function resultsCsv(result: BatchResult, plan: Plan, photos: PhotoResult[]) {
  const names = new Map(plan.items.map((i) => [i.line, i.name]));
  const ph = new Map(photos.map((p) => [norm(p.sku), p]));
  const skipped = plan.items.filter((i) => i.action === 'omitir').map((i) => [i.line, i.sku, i.name, 'omitido', i.reason ?? '', '']);
  return toCsv([
    ['Fila', 'SKU', 'Nombre', 'Resultado', 'Detalle', 'Fotos'],
    ...result.filas.map((f) => [f.fila, f.sku, names.get(f.fila) ?? '', f.resultado, f.mensaje, ph.get(norm(f.sku)) ? `${ph.get(norm(f.sku))!.status}: ${ph.get(norm(f.sku))!.message}` : '']),
    ...skipped,
  ]);
}

/** Exporta la tienda en el mismo formato WooCommerce (con variaciones F29 y «Categoría > Tipo» F28) para editar y volver a importar. */
export async function exportStoreCsv(): Promise<string> {
  const ctx = await loadContext();
  const cats = ctx.categories ?? [];
  const brand = new Map(ctx.brands.filter((b) => b.id).map((b) => [b.id!, b.name]));
  const header = ['Type', 'SKU', 'Name', 'Parent', 'Published', 'Short description', 'Description', 'Stock', 'Regular price', 'Categories', 'Images', 'Attribute 1 name', 'Attribute 1 value(s)', 'Attribute 2 name', 'Attribute 2 value(s)'];
  const rows: (string | number)[][] = [];
  for (const p of ctx.products) {
    const c = categoryPath(cats, p.storeCategoryId, ' > ');
    const b = p.brandId ? brand.get(p.brandId) : undefined;
    const images = p.images?.length ? p.images.map((i) => i.url) : p.imageUrl ? [p.imageUrl] : [];
    const common = [p.active ? 1 : 0, p.description, p.notes ?? ''];
    const categories = [c, b ? `Marcas > ${b}` : null].filter(Boolean).join(', ');
    if (p.options.length) {
      rows.push(['variable', p.sku, p.name, '', ...common, '', '', categories, images.join(', '), b ? 'Marca' : '', b ?? '', p.optionName ?? 'Opción', p.options.map((o) => o.value).join(', ')]);
      for (const o of p.options) rows.push(['variation', o.sku, `${p.name} – ${o.value}`, p.sku, o.active ? 1 : 0, '', '', o.stock, o.price, '', '', '', '', p.optionName ?? 'Opción', o.value]);
    } else {
      rows.push(['simple', p.sku, p.name, '', ...common, p.stock, p.price ?? '', categories, images.join(', '), b ? 'Marca' : '', b ?? '', '', '']);
    }
  }
  return toCsv([header, ...rows]);
}

export function downloadText(name: string, text: string) {
  const url = URL.createObjectURL(new Blob([text], { type: 'text/csv;charset=utf-8' }));
  const a = document.createElement('a');
  a.href = url;
  a.download = name;
  a.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
