export type ProductCategory = 'playeras' | 'gorras' | 'accesorios';

export type Product = {
  id: string;
  /** Código del producto (API). Forma la URL de su página: /tienda/producto/{sku}. En demo se usa el id. */
  sku?: string;
  category: ProductCategory;
  /** Etiqueta visible ("Playera", "Taza"…). */
  categoryLabel: string;
  name: string;
  description: string;
  price: number;
  imageUrl?: string | null;
  /**
   * Fotos del producto en orden (la primera es la principal). Hoy la API solo da `imagenUrl`;
   * cuando publique varias fotos (F23) se llenará con todas.
   */
  images?: string[];
  /** Categoría de la tienda (F24): Rifles, Municiones… `null` = sin asignar. */
  /** Categoría final (hoja) con su principal si es un «tipo» (F28). */
  storeCategory?: { id: string; name: string; slug: string; parent?: { id: string; name: string; slug: string } | null } | null;
  /** Marca (F24, reutiliza las marcas del panel). */
  brand?: ProductBrand | null;
  /** Notas en Markdown (materiales, cuidados…). */
  notes?: string | null;
  /** Tallas disponibles (solo ropa). */
  sizes?: string[];
  /** Existencia total (API). null/undefined = sin control de existencias (demo). */
  stock?: number | null;
  /** Agotado (API): sin piezas en ninguna talla. */
  soldOut?: boolean;
  /** Existencia por talla (API, playeras con tallas): { S: 2, M: 0, … }. */
  sizeStock?: Record<string, number>;
  /** F29: nombre de la opción («Calibre», «Color», «Diámetro»…). Solo si el producto tiene opciones. */
  optionName?: string;
  /** F29: opciones activas en orden, cada una con su SKU, precio y existencias. `price` del producto = la más barata. */
  options?: ProductOption[];
  /** Orden de "Destacados". */
  featured: number;
  /** F33: fecha de alta (UTC, ISO). null = histórico sin fecha; undefined = demo. */
  createdUtc?: string | null;
};

export type ProductOption = { id: string; sku: string; value: string; price: number; stock: number; soldOut: boolean };

export type ProductBrand = { id: string; name: string; slug: string; logoUrl: string | null; order: number };

/** Renglón del carrito: un producto + talla, o + opción (F29: en `size` va el id de la opción). */
export type CartItem = {
  productId: string;
  /** Talla («M») o, si el producto tiene opciones, el id de la opción elegida. */
  size?: string;
  quantity: number;
};

export type OrderContact = { nombre: string; email: string; telefono: string };

/**
 * Estados del pedido. API: PendientePago → Pagado → Recogido (= entregado) · Cancelado (= cancelada).
 * 'preparando' y 'listo_para_recoger' solo existen en el diseño/demo (la API aún no los tiene).
 */
export type OrderStatus = 'pendiente_pago' | 'pagado' | 'preparando' | 'listo_para_recoger' | 'entregado' | 'cancelada';

/** `variant` = texto para mostrar («Talla M», «Calibre .22»). */
export type OrderLine = { productId: string; name: string; size?: string; variant?: string; quantity: number; price: number;
  /** Foto y ficha del producto (del catálogo cargado; null si ya no se vende). */
  image?: string | null; href?: string };

export type Order = {
  id: string;
  /** Folio visible: "PCP-0142". */
  folio: string;
  status: OrderStatus;
  lines: OrderLine[];
  total: number;
  /** Datos de contacto (en la API salen del perfil del cliente). */
  contact?: OrderContact;
  /** Solo recolección en el club (no hay envíos). */
  delivery: 'recoger_en_club';
  createdAt: string;
  pickedUpAt?: string | null;
};

/** Pedido en la lista "Mis pedidos" (la API no devuelve partidas ni total en la lista). */
export type OrderSummary = { id: string; folio: string; status: OrderStatus; createdAt: string; pickedUpAt: string | null };
