/*
 * Formato de exportación de WooCommerce (el que usa el cliente) → filas del importador.
 * Columnas usadas: Type, SKU, Name, Parent, Published, Short description, Description, Stock, Regular price,
 * Categories, Images y los atributos («Attribute N name / value(s)»). Las demás se ignoran.
 * Tipos: simple (producto), variable (producto con opciones) y variation (cada opción: calibre, color…).
 */
import { parseCsv } from './csv';
import { isHelpOrExample } from './template';

export type WooProduct = {
  line: number;
  type: 'simple' | 'variable';
  sku: string;
  name: string;
  published: boolean;
  shortDescription: string;
  /** Descripción larga ya convertida a Markdown (la ficha del producto usa Markdown). */
  notes: string;
  stock: number | null;
  price: number | null;
  /** Ruta de la categoría sin las de marca, p. ej. ["Munición", "Pellets"]. */
  categoryPath: string[];
  brand: string | null;
  imageUrls: string[];
  /** Solo en «variable»: nombre del atributo (Calibre, Color…) y sus opciones. */
  optionName: string | null;
  variations: WooVariation[];
};

export type WooVariation = { line: number; sku: string; name: string; value: string; stock: number | null; price: number | null; published: boolean };

/** `ignored` = filas de AYUDA y EJEMPLO de la plantilla (no se importan). */
export type WooParse = { products: WooProduct[]; problems: { line: number; message: string }[]; columnsMissing: string[]; ignored: number };

const REQUIRED = ['Type', 'SKU', 'Name', 'Regular price'];

const num = (v: string) => {
  const t = v.trim().replace(/\s/g, '').replace(',', '.');
  if (!t) return null;
  const n = Number(t);
  return Number.isFinite(n) ? n : NaN;
};

/** HTML sencillo de WooCommerce (p, strong, em, h1–h6, ul/ol/li, br, a) → Markdown. Texto sin HTML se deja igual. */
export function htmlToMarkdown(html: string): string {
  const src = html.trim();
  if (!src) return '';
  if (!/<[a-z][\s\S]*>/i.test(src)) return src;
  const doc = new DOMParser().parseFromString(src, 'text/html');
  const inline = (n: Node): string => {
    if (n.nodeType === Node.TEXT_NODE) return (n.textContent ?? '').replace(/\s+/g, ' ');
    if (!(n instanceof HTMLElement)) return '';
    const inner = Array.from(n.childNodes).map(inline).join('');
    switch (n.tagName) {
      case 'STRONG':
      case 'B':
        return inner.trim() ? `**${inner.trim()}**` : '';
      case 'EM':
      case 'I':
        return inner.trim() ? `*${inner.trim()}*` : '';
      case 'BR':
        return '\n';
      case 'A': {
        const href = n.getAttribute('href') ?? '';
        return /^https?:\/\//i.test(href) ? `[${inner.trim()}](${href})` : inner;
      }
      default:
        return inner;
    }
  };
  const blocks: string[] = [];
  const block = (n: Node) => {
    if (n.nodeType === Node.TEXT_NODE) {
      const t = (n.textContent ?? '').trim();
      if (t) blocks.push(t);
      return;
    }
    if (!(n instanceof HTMLElement)) return;
    const tag = n.tagName;
    if (/^H[1-6]$/.test(tag)) blocks.push(`${'#'.repeat(Math.max(3, Number(tag[1])))} ${inline(n).trim()}`);
    else if (tag === 'UL' || tag === 'OL')
      blocks.push(
        Array.from(n.children)
          .filter((li) => li.tagName === 'LI')
          .map((li, i) => `${tag === 'OL' ? `${i + 1}.` : '-'} ${inline(li).trim()}`)
          .join('\n'),
      );
    else if (tag === 'P' || tag === 'DIV' || tag === 'SECTION') {
      const hasBlocks = Array.from(n.children).some((c) => /^(P|UL|OL|H[1-6]|DIV)$/.test(c.tagName));
      if (hasBlocks) Array.from(n.childNodes).forEach(block);
      else {
        const t = inline(n).trim();
        if (t) blocks.push(t);
      }
    } else {
      const t = inline(n).trim();
      if (t) blocks.push(t);
    }
  };
  Array.from(doc.body.childNodes).forEach(block);
  return blocks.join('\n\n').trim();
}

/** "Rifles PCP, Marcas > Halcón Air" → categoría ["Rifles PCP"], marca "Halcón Air". */
function splitCategories(value: string): { path: string[]; brand: string | null } {
  const items = value
    .split(/(?<!\\),/)
    .map((s) => s.replace(/\\,/g, ',').trim())
    .filter(Boolean);
  let brand: string | null = null;
  let path: string[] = [];
  for (const item of items) {
    const parts = item.split('>').map((p) => p.trim()).filter(Boolean);
    if (/^marcas?$/i.test(parts[0] ?? '')) brand = parts[1] ?? brand;
    else if (path.length === 0) path = parts;
  }
  return { path, brand };
}

export function parseWooCsv(text: string): WooParse {
  const rows = parseCsv(text);
  const problems: WooParse['problems'] = [];
  if (rows.length < 2) return { products: [], problems: [{ line: 1, message: 'El archivo no tiene productos.' }], columnsMissing: [], ignored: 0 };
  const header = rows[0]!.map((h) => h.trim());
  const col = (name: string) => header.findIndex((h) => h.toLowerCase() === name.toLowerCase());
  const columnsMissing = REQUIRED.filter((c) => col(c) < 0);
  if (columnsMissing.length) return { products: [], problems: [], columnsMissing, ignored: 0 };

  const idx = {
    type: col('Type'),
    sku: col('SKU'),
    name: col('Name'),
    parent: col('Parent'),
    published: col('Published'),
    short: col('Short description'),
    desc: col('Description'),
    stock: col('Stock'),
    price: col('Regular price'),
    cats: col('Categories'),
    images: col('Images'),
  };
  // Atributos: «Attribute 1 name», «Attribute 1 value(s)», …
  const attrs: { name: number; value: number }[] = [];
  for (let n = 1; n <= 10; n++) {
    const a = col(`Attribute ${n} name`);
    const v = col(`Attribute ${n} value(s)`);
    if (a >= 0 && v >= 0) attrs.push({ name: a, value: v });
  }
  const get = (r: string[], i: number) => (i >= 0 ? (r[i] ?? '').trim() : '');
  const attrOf = (r: string[]) =>
    attrs.map((a) => ({ name: get(r, a.name), value: get(r, a.value) })).filter((a) => a.name);

  const products: WooProduct[] = [];
  const bySku = new Map<string, WooProduct>();
  const pendingVariations: { line: number; row: string[] }[] = [];
  let ignored = 0;

  rows.slice(1).forEach((r, i) => {
    const line = i + 2;
    const type = get(r, idx.type).toLowerCase();
    if (isHelpOrExample(get(r, idx.type), get(r, idx.sku), get(r, idx.parent))) {
      ignored += 1;
      return;
    }
    if (type === 'variation') return pendingVariations.push({ line, row: r });
    if (type !== 'simple' && type !== 'variable') {
      problems.push({ line, message: `Tipo «${get(r, idx.type) || 'vacío'}» no soportado (solo simple, variable y variation).` });
      return;
    }
    const sku = get(r, idx.sku);
    if (!sku) return problems.push({ line, message: 'Fila sin SKU.' });
    if (bySku.has(sku.toLowerCase())) return problems.push({ line, message: `SKU repetido: ${sku}.` });
    const cats = splitCategories(get(r, idx.cats));
    const attributes = attrOf(r);
    const brandAttr = attributes.find((a) => /^marca$/i.test(a.name))?.value || null;
    const option = attributes.find((a) => !/^marca$/i.test(a.name));
    const p: WooProduct = {
      line,
      type: type as 'simple' | 'variable',
      sku,
      name: get(r, idx.name),
      published: get(r, idx.published) === '1',
      shortDescription: get(r, idx.short),
      notes: htmlToMarkdown(get(r, idx.desc)),
      stock: num(get(r, idx.stock)),
      price: num(get(r, idx.price)),
      categoryPath: cats.path,
      brand: brandAttr ?? cats.brand,
      imageUrls: get(r, idx.images)
        .split(',')
        .map((s) => s.trim())
        .filter((s) => /^https?:\/\//i.test(s)),
      optionName: type === 'variable' ? (option?.name ?? null) : null,
      variations: [],
    };
    products.push(p);
    bySku.set(sku.toLowerCase(), p);
  });

  for (const { line, row } of pendingVariations) {
    const parent = bySku.get(get(row, idx.parent).toLowerCase());
    if (!parent || parent.type !== 'variable') {
      problems.push({ line, message: `Variación sin producto «variable» padre (Parent = ${get(row, idx.parent) || 'vacío'}).` });
      continue;
    }
    const option = attrOf(row).find((a) => !/^marca$/i.test(a.name));
    parent.variations.push({
      line,
      sku: get(row, idx.sku),
      name: get(row, idx.name),
      value: option?.value ?? '',
      stock: num(get(row, idx.stock)),
      price: num(get(row, idx.price)),
      published: get(row, idx.published) !== '0',
    });
  }
  return { products, problems, columnsMissing, ignored };
}
