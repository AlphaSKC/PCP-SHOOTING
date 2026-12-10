import { Link } from 'react-router';
import { Skeleton } from '@/components/ui';
import type { StoreCategory } from '../categoriasApi';
import { ShelfArrows } from './ShelfArrows';
import { useHScroll } from './useHScroll';
import styles from './Shelf.module.css';

/**
 * «¿Qué estás buscando?»: una fila de círculos con la foto de cada categoría (Panel → Productos → Categorías)
 * y su nombre en mayúsculas; «Ver todo» junto a las flechas lleva al catálogo. Se desliza de lado en celular.
 */
export function CategoryCircles({ categories, title = '¿Qué estás buscando?', allHref = '/tienda/todo' }: { categories: StoreCategory[]; title?: string; allHref?: string }) {
  const { ref, canPrev, canNext, scroll } = useHScroll<HTMLUListElement>();
  return (
    <section className={styles.shelf} aria-labelledby="circulos-titulo">
      <div className={styles.head}>
        <h2 id="circulos-titulo" className={styles.title}>
          {title}
        </h2>
        <div className={styles.tools}>
          <Link to={allHref} className={styles.more}>
            Ver todo
          </Link>
          <ShelfArrows canPrev={canPrev} canNext={canNext} onPrev={() => scroll(-1)} onNext={() => scroll(1)} label="categorías" />
        </div>
      </div>
      <ul ref={ref} className={styles.circles}>
        {categories.map((c) => (
          <li key={c.id}>
            <Link to={`/tienda/${c.slug}`} className={styles.circle}>
              <span className={styles.circleMedia}>
                {c.imageUrl ? <img src={c.imageUrl} alt="" loading="lazy" /> : <span className={styles.circleInitial}>{c.name.charAt(0)}</span>}
              </span>
              <span className={styles.circleName}>{c.name}</span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  );
}

/** Vista previa de un círculo (panel → Categorías): misma forma que en la tienda, sin enlace. */
export function CategoryCirclePreview({ name, imageUrl }: { name: string; imageUrl?: string | null }) {
  return (
    <span className={styles.circle}>
      <span className={styles.circleMedia}>{imageUrl ? <img src={imageUrl} alt="" /> : <span className={styles.circleInitial}>{name.charAt(0)}</span>}</span>
      <span className={styles.circleName}>{name}</span>
    </span>
  );
}

export function CategoryCirclesSkeleton() {
  return (
    <div className={styles.shelf} role="status" aria-live="polite">
      <span className="visually-hidden">Cargando categorías…</span>
      <Skeleton width={260} height={30} />
      <div className={styles.circles} aria-hidden="true">
        {[0, 1, 2, 3, 4].map((i) => (
          <div key={i} className={styles.circle}>
            <Skeleton className={styles.circleMedia} radius="50%" />
            <Skeleton width={80} height={14} />
          </div>
        ))}
      </div>
    </div>
  );
}
