import { Link } from 'react-router';
import { formatMXN } from '@/lib/format';
import { canBuy, priceVaries, productPath } from '../api';
import type { Product } from '../types';
import styles from './ProductTile.module.css';

/** Segunda línea gris: marca y tipo/categoría («Hatsan · Rifles»). */
export function tileSubtitle(p: Product) {
  const where = p.storeCategory?.name ?? p.categoryLabel;
  return p.brand ? `${p.brand.name} · ${where}` : where;
}

/**
 * Tarjeta limpia de producto (estilo catálogo): foto cuadrada grande, nombre, línea gris y precio.
 * Toda la tarjeta abre la ficha del producto, donde se elige talla/opción y se agrega al carrito.
 */
export function ProductTile({ product: p, eager }: { product: Product; eager?: boolean }) {
  const soldOut = !canBuy(p);
  return (
    <Link to={productPath(p)} className={styles.tile}>
      <span className={styles.media}>
        {p.imageUrl ? (
          <img src={p.imageUrl} alt="" loading={eager ? 'eager' : 'lazy'} decoding="async" />
        ) : (
          <span className={styles.noPhoto} aria-hidden="true">
            PCP
          </span>
        )}
        {soldOut && <span className={styles.badge}>Agotado</span>}
      </span>
      <span className={styles.name}>{p.name}</span>
      <span className={styles.sub}>{tileSubtitle(p)}</span>
      <span className={styles.price}>
        {priceVaries(p) && <span className={styles.from}>Desde </span>}
        {formatMXN(p.price)}
      </span>
    </Link>
  );
}

/** Rejilla del catálogo: 3 columnas en escritorio (4 con los filtros ocultos), 2 en celular. */
export function TileGrid({ children, wide }: { children: React.ReactNode; wide?: boolean }) {
  return <div className={wide ? `${styles.grid} ${styles.gridWide}` : styles.grid}>{children}</div>;
}
