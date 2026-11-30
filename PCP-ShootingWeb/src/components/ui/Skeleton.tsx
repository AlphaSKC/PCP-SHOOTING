import type { CSSProperties } from 'react';
import { cx } from '@/lib/format';
import grid from './ProductCard.module.css';
import styles from './Skeleton.module.css';

/**
 * Esqueletos de carga: bloques grises con brillo que imitan la forma del contenido mientras llega de la API
 * (en lugar de un círculo girando). Sin animación si el usuario pidió reducir movimiento.
 */
export function Skeleton({ width, height, radius, className }: { width?: number | string; height?: number | string; radius?: number | string; className?: string }) {
  const style: CSSProperties = { width, height, borderRadius: radius };
  return <span className={cx(styles.block, className)} style={style} aria-hidden="true" />;
}

/** Contenedor accesible: el lector de pantalla oye «Cargando…» una sola vez. */
function Loading({ label, className, children }: { label: string; className?: string; children: React.ReactNode }) {
  return (
    <div className={className} role="status" aria-live="polite">
      <span className="visually-hidden">{label}</span>
      {children}
    </div>
  );
}

/** Misma forma que ProductCard: foto, categoría, nombre, descripción y pie con precio + botón. */
export function ProductCardSkeleton() {
  return (
    <div className={styles.card} aria-hidden="true">
      <Skeleton className={styles.cardMedia} radius={0} />
      <div className={styles.cardBody}>
        <Skeleton width="40%" height={12} />
        <Skeleton width="75%" height={22} />
        <Skeleton width="100%" height={12} />
        <Skeleton width="85%" height={12} />
        <div className={styles.cardFoot}>
          <Skeleton width={84} height={22} />
          <Skeleton width={110} height={44} radius={10} />
        </div>
      </div>
    </div>
  );
}

export function ProductGridSkeleton({ count = 8, label = 'Cargando productos…' }: { count?: number; label?: string }) {
  return (
    <Loading label={label}>
      <div className={grid.grid}>
        {Array.from({ length: count }, (_, i) => (
          <ProductCardSkeleton key={i} />
        ))}
      </div>
    </Loading>
  );
}

/** Botones de categoría de la tienda (4 por fila en escritorio). */
export function CategoryTilesSkeleton({ count = 4 }: { count?: number }) {
  return (
    <Loading label="Cargando categorías…" className={styles.tiles}>
      {Array.from({ length: count }, (_, i) => (
        <Skeleton key={i} className={styles.tile} />
      ))}
    </Loading>
  );
}

/** Página de producto: galería cuadrada + columna de compra. */
export function ProductDetailSkeleton() {
  return (
    <Loading label="Cargando producto…" className={cx('container', styles.detail)}>
      <Skeleton width={180} height={14} />
      <div className={styles.detailLayout}>
        <Skeleton className={styles.detailPhoto} />
        <div className={styles.detailInfo}>
          <Skeleton width="30%" height={12} />
          <Skeleton width="80%" height={34} />
          <Skeleton width={120} height={28} />
          <div className={styles.sizes}>
            {[0, 1, 2, 3].map((i) => (
              <Skeleton key={i} height={48} radius={10} />
            ))}
          </div>
          <Skeleton width="100%" height={52} radius={12} />
          <Skeleton width="100%" height={12} />
          <Skeleton width="90%" height={12} />
          <Skeleton width="70%" height={12} />
        </div>
      </div>
    </Loading>
  );
}

/** Página de categoría: ruta, título, marcas y productos. */
export function CategoryPageSkeleton() {
  return (
    <Loading label="Cargando categoría…" className={cx('container', styles.detail)}>
      <Skeleton width={180} height={14} />
      <Skeleton width="45%" height={36} />
      <Skeleton width="60%" height={14} />
      <div className={styles.chips}>
        {[0, 1, 2, 3, 4].map((i) => (
          <Skeleton key={i} width={96} height={44} radius={999} />
        ))}
      </div>
      <div className={grid.grid}>
        {Array.from({ length: 8 }, (_, i) => (
          <ProductCardSkeleton key={i} />
        ))}
      </div>
    </Loading>
  );
}

/** Carta de alimentos: tarjetas con nombre, descripción, precio y botón. */
export function MenuSkeleton({ count = 6 }: { count?: number }) {
  return (
    <Loading label="Cargando la carta…" className={styles.menu}>
      {Array.from({ length: count }, (_, i) => (
        <div key={i} className={styles.menuItem} aria-hidden="true">
          <Skeleton width="60%" height={20} />
          <Skeleton width="85%" height={12} />
          <div className={styles.cardFoot}>
            <Skeleton width={80} height={20} />
            <Skeleton width={110} height={44} radius={10} />
          </div>
        </div>
      ))}
    </Loading>
  );
}

/** Catálogo de armas: tarjetas anchas con foto y ficha. */
export function RifleListSkeleton({ count = 3 }: { count?: number }) {
  return (
    <Loading label="Cargando catálogo…" className={styles.rifles}>
      {Array.from({ length: count }, (_, i) => (
        <div key={i} className={styles.rifle} aria-hidden="true">
          <Skeleton className={styles.riflePhoto} />
          <div className={styles.detailInfo}>
            <Skeleton width="30%" height={12} />
            <Skeleton width="60%" height={28} />
            <Skeleton width="100%" height={12} />
            <Skeleton width="80%" height={12} />
            <div className={styles.chips}>
              {[0, 1, 2].map((j) => (
                <Skeleton key={j} width={90} height={28} radius={999} />
              ))}
            </div>
            <Skeleton width={160} height={48} radius={10} />
          </div>
        </div>
      ))}
    </Loading>
  );
}
