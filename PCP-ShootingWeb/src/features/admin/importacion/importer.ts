/*
 * Importación y exportación masiva de productos de la tienda (formato WooCommerce del cliente).
 * Usa las rutas que ya existen, un producto a la vez (crear/actualizar por SKU, visibilidad, existencias, fotos);
 * los choques transitorios de la API (409 «Reintenta con el mismo IdOperacion») se reintentan solos.
 * Volver a importar el mismo archivo NO duplica: el SKU identifica el producto y las existencias se ajustan al valor del archivo.
 * Pendiente de backend (docs/ROADMAP.md): F28 subcategorías («Tipo»), F29 opciones (calibre/color…) y F30 importación transaccional.
 */
import { ApiError, apiGetAll, muteNotices } from '@/lib/api';
import {
  IMAGE_ACCEPT,
  IMAGE_MAX_BYTES,
  MAX_PRODUCT_IMAGES,
  addProductImage,
  addStock,
  listStoreProducts,
  saveProduct,
  setProductActive,
  uploadProductImage,
  type ApiAdminProduct,
  type ProductDraft,
} from '@/features/admin/productosApi';
import { registerMovement } from '@/features/admin/inventarioApi';
import { emptyCategory, listAdminCategories, saveCategory, slugify, RESERVED_SLUGS, type AdminStoreCategory } from '@/features/tienda/categoriasApi';
import { emptyBrand, listAdminBrands, saveBrand, type BrandDraft } from '@/features/marcas/api';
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
  /** SKU (normalizado) → categoría interna de cualquier producto (alimentos, armas, consumibles…). */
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
  const otherSkus = new Map(all.filter((p) => p.categoria !== 0 && p.categoria !== 2).map((p) => [norm(p.sku), p.categoria]));
  return { products, otherSkus, categories, brands };
}

/** Cómo resolver cada nombre del archivo: a una categoría/marca existente (id) o crear una nueva (''). */
export type Mapping = Record<string, string>;

export type PlanItem = {
  line: number;
  sku: string;
  name: string;
  action: 'crear' | 'actualizar' | 'omitir';
  reason?: string;
  source: WooProduct;
  existing: ApiAdminProduct | null;
  category: string | null;
  /** «Tipo» (segundo nivel). Se guarda cuando exista F28. */
  type: string | null;
  brand: string | null;
  photos: File[];
};

export type Plan = {
  items: PlanItem[];
  /** Nombres de categoría y marca que aparecen en el archivo (clave normalizada → nombre original). */
  categoryNames: Map<string, string>;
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

export function buildPlan(source: WooProduct[], ctx: Context, photos: File[]): Plan {
  const bySku = new Map(ctx.products.map((p) => [norm(p.sku), p]));
  const { map: photoMap, unmatched } = photosBySku(photos, source.map((p) => p.sku));
  const categoryNames = new Map<string, string>();
  const brandNames = new Map<string, string>();

  const items = source.map((p): PlanItem => {
    const key = norm(p.sku);
    const existing = bySku.get(key) ?? null;
    const category = p.categoryPath[0] ?? null;
    const type = p.categoryPath[1] ?? null;
    const base = { line: p.line, sku: p.sku, name: p.name, source: p, existing, category, type, brand: p.brand, photos: photoMap.get(key) ?? [] };
    const skip = (reason: string): PlanItem => ({ ...base, action: 'omitir', reason });

    if (p.type === 'variable')
      return skip(`Tiene ${p.variations.length} opciones de ${p.optionName ?? 'variación'} (${p.variations.map((v) => v.value).join(', ')}): se importa cuando Kevin publique F29.`);
    if (ctx.otherSkus.has(key)) return skip('Ese SKU ya lo usa otro tipo de producto (alimento, arma del catálogo o consumible).');
    if (!p.name) return skip('Sin nombre.');
    if (p.name.length > 200) return skip('El nombre pasa de 200 caracteres.');
    if (p.sku.length > 80) return skip('El SKU pasa de 80 caracteres.');
    if (p.price == null || Number.isNaN(p.price) || p.price <= 0) return skip('Sin precio válido (Regular price).');
    if (p.stock != null && (Number.isNaN(p.stock) || p.stock < 0 || !Number.isInteger(p.stock))) return skip('Existencias inválidas (Stock).');
    if (p.shortDescription.length > 4000) return skip('La descripción corta pasa de 4000 caracteres.');
    if (p.notes.length > 10000) return skip('La descripción larga pasa de 10000 caracteres.');
    if (photoMap.get(key) && photoMap.get(key)!.some((f) => f.size > IMAGE_MAX_BYTES)) return skip('Alguna foto pesa más de 5 MB.');

    if (category) categoryNames.set(norm(category), category);
    if (p.brand) brandNames.set(norm(p.brand), p.brand);
    return { ...base, action: existing ? 'actualizar' : 'crear' };
  });
  return { items, categoryNames, brandNames, unmatchedPhotos: unmatched };
}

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
  /** Publicar todos los productos (si no, se respeta «Published» del archivo: 1 = visible). */
  publishAll: boolean;
  /** En productos existentes, ajustar las existencias al valor del archivo. */
  updateStock: boolean;
};

export type ItemResult = { line: number; sku: string; name: string; status: 'creado' | 'actualizado' | 'omitido' | 'error'; message: string };

export type Progress = { done: number; total: number; current: string };

/**
 * La API guarda con transacciones SERIALIZABLE: dos escrituras al mismo tiempo pueden chocar y, tras sus propios
 * reintentos, responde 409 «La operación coincidió con otro cambio. Reintenta con el mismo IdOperacion.».
 * Ese caso (y solo ese) se reintenta aquí con espera creciente; el llamador conserva el mismo idOperacion.
 */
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

/** Crea las categorías y marcas que faltan (las marcas del importador NO salen en el carrusel de patrocinadores). */
async function ensureTaxonomy(plan: Plan, ctx: Context, catMap: Mapping, brandMap: Mapping) {
  const catIds = new Map<string, string>();
  const brandIds = new Map<string, string>();
  if (ctx.categories) {
    let order = ctx.categories.length ? Math.max(...ctx.categories.map((c) => c.order)) + 1 : 1;
    for (const [key, name] of plan.categoryNames) {
      if (catMap[key]) {
        catIds.set(key, catMap[key]!);
        continue;
      }
      let slug = slugify(name);
      if (RESERVED_SLUGS.includes(slug)) slug = `${slug}-tienda`;
      const draft = { ...emptyCategory(order++), name: name.slice(0, 60), slug };
      const saved = await withRetry(() => saveCategory(draft));
      catIds.set(key, saved.id);
    }
    let bOrder = ctx.brands.length ? Math.max(...ctx.brands.map((b) => b.order)) + 1 : 1;
    for (const [key, name] of plan.brandNames) {
      if (brandMap[key]) {
        brandIds.set(key, brandMap[key]!);
        continue;
      }
      const draft = { ...emptyBrand(bOrder++, true), name: name.slice(0, 80), slug: slugify(name), carousel: false };
      const saved = await withRetry(() => saveBrand(draft));
      if (saved.id) brandIds.set(key, saved.id);
    }
  }
  return { catIds, brandIds };
}

async function importOne(item: PlanItem, opts: RunOptions, taxonomy: boolean, catId: string, brandId: string): Promise<ItemResult> {
  const p = item.source;
  const ex = item.existing;
  const draft: ProductDraft = {
    id: ex?.id ?? null,
    sku: p.sku,
    name: p.name,
    description: p.shortDescription,
    category: (ex?.category === 2 ? 2 : 0) as ProductDraft['category'],
    price: String(p.price),
    // El PUT reemplaza todo: se conservan foto, especificaciones y tallas actuales.
    imageUrl: ex?.imageUrl ?? null,
    notes: p.notes || null,
    specs: ex?.specs ?? null,
    usesSizes: ex?.usesSizes ?? false,
    storeCategoryId: catId,
    brandId,
  };
  const notes: string[] = [];
  const id = await withRetry(() => saveProduct(draft, taxonomy));

  const visible = opts.publishAll || p.published;
  const wasActive = ex ? ex.active : true;
  if (visible !== wasActive) await withRetry(() => setProductActive(id, visible));

  const target = p.stock ?? 0;
  if (!ex) {
    if (target > 0) {
      const op = crypto.randomUUID();
      await withRetry(() => addStock(id, target, 'Carga inicial (importación)', op));
    }
  } else if (opts.updateStock && !ex.usesSizes) {
    const diff = target - ex.stock;
    if (diff !== 0) {
      const op = crypto.randomUUID();
      await withRetry(() => registerMovement(id, 2, diff, 'Ajuste por importación', op));
    }
  } else if (opts.updateStock && ex.usesSizes) notes.push('existencias por talla sin cambios');

  if (item.photos.length) {
    const has = (ex?.images?.length ?? 0) > 0 || Boolean(ex?.imageUrl);
    if (has) notes.push('ya tenía fotos: no se cambiaron');
    else {
      const files = item.photos.slice(0, MAX_PRODUCT_IMAGES);
      const mainOp = crypto.randomUUID();
      await withRetry(() => uploadProductImage(id, files[0]!, mainOp));
      for (const f of files.slice(1)) {
        const op = crypto.randomUUID();
        await withRetry(() => addProductImage(id, f, op));
      }
      notes.push(`${files.length} foto${files.length === 1 ? '' : 's'}`);
    }
  }
  if (item.type) notes.push(`tipo «${item.type}» pendiente (F28)`);
  return { line: item.line, sku: item.sku, name: item.name, status: ex ? 'actualizado' : 'creado', message: notes.join(' · ') };
}

/** Ejecuta el plan, un producto a la vez (en paralelo la API puede rechazar por choque de transacciones). Sin alertas por producto: la pantalla muestra el resumen. */
export async function runImport(plan: Plan, ctx: Context, catMap: Mapping, brandMap: Mapping, opts: RunOptions, onProgress: (p: Progress) => void): Promise<ItemResult[]> {
  return muteNotices(async () => {
    const results: ItemResult[] = plan.items
      .filter((i) => i.action === 'omitir')
      .map((i) => ({ line: i.line, sku: i.sku, name: i.name, status: 'omitido' as const, message: i.reason ?? '' }));
    const todo = plan.items.filter((i) => i.action !== 'omitir');
    onProgress({ done: 0, total: todo.length, current: 'Preparando categorías y marcas…' });
    const taxonomy = ctx.categories !== null;
    const { catIds, brandIds } = await ensureTaxonomy(plan, ctx, catMap, brandMap);

    let next = 0;
    let done = 0;
    const worker = async () => {
      while (next < todo.length) {
        const item = todo[next++]!;
        try {
          const catId = item.category ? (catIds.get(norm(item.category)) ?? '') : '';
          const brandId = item.brand ? (brandIds.get(norm(item.brand)) ?? '') : '';
          results.push(await importOne(item, opts, taxonomy, catId, brandId));
        } catch (e) {
          results.push({ line: item.line, sku: item.sku, name: item.name, status: 'error', message: errText(e) });
        }
        done += 1;
        onProgress({ done, total: todo.length, current: item.name });
      }
    };
    await worker();
    return results.sort((a, b) => a.line - b.line);
  });
}

export const resultsCsv = (results: ItemResult[]) =>
  toCsv([['Fila', 'SKU', 'Nombre', 'Resultado', 'Detalle'], ...results.map((r) => [r.line, r.sku, r.name, r.status, r.message])]);

/** Exporta la tienda en el mismo formato WooCommerce (para editar en Excel y volver a importar). */
export async function exportStoreCsv(): Promise<string> {
  const ctx = await loadContext();
  const cat = new Map((ctx.categories ?? []).map((c) => [c.id, c.name]));
  const brand = new Map(ctx.brands.filter((b) => b.id).map((b) => [b.id!, b.name]));
  const header = ['Type', 'SKU', 'Name', 'Published', 'Short description', 'Description', 'Stock', 'Regular price', 'Categories', 'Images', 'Attribute 1 name', 'Attribute 1 value(s)'];
  const rows = ctx.products.map((p) => {
    const c = p.storeCategoryId ? cat.get(p.storeCategoryId) : undefined;
    const b = p.brandId ? brand.get(p.brandId) : undefined;
    const images = p.images?.length ? p.images.map((i) => i.url) : p.imageUrl ? [p.imageUrl] : [];
    return [
      'simple',
      p.sku,
      p.name,
      p.active ? 1 : 0,
      p.description,
      p.notes ?? '',
      p.stock,
      p.price ?? '',
      [c, b ? `Marcas > ${b}` : null].filter(Boolean).join(', '),
      images.join(', '),
      b ? 'Marca' : '',
      b ?? '',
    ];
  });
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
