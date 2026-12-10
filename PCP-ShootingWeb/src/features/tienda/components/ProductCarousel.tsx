import { Link } from 'react-router';
import { Skeleton } from '@/components/ui';
import type { Product } from '../types';
import { ProductTile } from './ProductTile';
import { ShelfArrows } from './ShelfArrows';
import { useHScroll } from './useHScroll';
import styles from './Shelf.module.css';

/**
 * Carrusel de productos de la portada de la tienda: título a la izquierda, «Ver todo» y flechas a la derecha.
 * En escritorio caben 3 tarjetas; en celular se desliza con el dedo y asoma la siguiente.
 */
export function ProductCarousel({ id, title, products, moreHref, eager }: { id: string; title: string; products: Product[]; moreHref: string; eager?: boolean }) {
  const { ref, canPrev, canNext, scroll } = useHScroll<HTMLUListElement>();
  if (products.length === 0) return null;
  return (
    <section className={styles.shelf} aria-labelledby={`${id}-titulo`}>
      <div className={styles.head}>
        <h2 id={`${id}-titulo`} className={styles.title}>
          {title}
        </h2>
        <div className={styles.tools}>
          <Link to={moreHref} className={styles.more}>
            Ver todo
          </Link>
          <ShelfArrows canPrev={canPrev} canNext={canNext} onPrev={() => scroll(-1)} onNext={() => scroll(1)} label={title} />
        </div>
      </div>
      <ul ref={ref} className={styles.track}>
        {products.map((p, i) => (
          <li key={p.id} className={styles.item}>
            <ProductTile product={p} eager={eager && i < 3} />
          </li>
        ))}
      </ul>
    </section>
  );
}

/** Esqueleto de un carrusel mientras cargan los productos. */
export function ProductCarouselSkeleton() {
  return (
    <div className={styles.shelf} role="status" aria-live="polite">
      <span className="visually-hidden">Cargando productos…</span>
      <div className={styles.head}>
        <Skeleton width={220} height={30} />
      </div>
      <div className={styles.track} aria-hidden="true">
        {[0, 1, 2].map((i) => (
          <div key={i} className={styles.item}>
            <Skeleton className={styles.skeletonMedia} radius={12} />
            <Skeleton width="70%" height={16} />
            <Skeleton width="45%" height={14} />
            <Skeleton width="30%" height={16} />
          </div>
        ))}
      </div>
    </div>
  );
}
