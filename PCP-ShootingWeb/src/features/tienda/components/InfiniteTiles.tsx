import { useEffect, useRef, useState } from 'react';
import { Button, Skeleton } from '@/components/ui';
import type { Product } from '../types';
import { ProductTile, TileGrid } from './ProductTile';
import styles from './InfiniteTiles.module.css';

/** Productos por tanda: 8 filas de 3 en escritorio (6 de 4 con los filtros ocultos). */
/** Múltiplo de 3, 4, 5 y 6: cada tanda llena filas completas con cualquier número de columnas. */
const BATCH = 60;

/**
 * Catálogo con carga continua (estilo tienda deportiva): primero 60 productos y, al acercarse al final,
 * otros 60 con una entrada suave, hasta mostrarlos todos; al terminar, aviso y «Volver arriba».
 * Los productos ya vienen completos de la API: solo se muestran por tandas para que la página sea ligera.
 * Para reiniciar (cambio de filtros u orden) el padre le cambia la `key`.
 */
export function InfiniteTiles({ products, wide }: { products: Product[]; wide?: boolean }) {
  const [shown, setShown] = useState(BATCH);
  const sentinel = useRef<HTMLDivElement>(null);
  const more = shown < products.length;

  useEffect(() => {
    const el = sentinel.current;
    if (!el || !more) return;
    // Empieza a cargar un poco antes de llegar al final (≈ dos filas).
    const io = new IntersectionObserver((entries) => entries.some((e) => e.isIntersecting) && setShown((n) => n + BATCH), { rootMargin: '600px 0px' });
    io.observe(el);
    return () => io.disconnect();
  }, [more, shown]);

  const list = products.slice(0, shown);
  const total = products.length;

  return (
    <div className={styles.wrap}>
      <TileGrid wide={wide}>
        {list.map((p, i) => (
          // Las tarjetas de cada tanda nueva entran con un desvanecido corto.
          <div key={p.id} className={i >= BATCH ? styles.enter : undefined} style={i >= BATCH ? { animationDelay: `${(i % BATCH) * 25}ms` } : undefined}>
            <ProductTile product={p} eager={i < 6} />
          </div>
        ))}
      </TileGrid>

      <p className="visually-hidden" aria-live="polite">
        Mostrando {list.length} de {total} productos
      </p>

      {more ? (
        <div ref={sentinel} className={styles.loading} aria-hidden="true">
          <TileGrid wide={wide}>
            {[0, 1, 2, 3].slice(0, wide ? 4 : 3).map((i) => (
              <div key={i} className={styles.skeletonTile}>
                <Skeleton className={styles.skeletonMedia} radius={12} />
                <Skeleton width="70%" height={16} />
                <Skeleton width="40%" height={14} />
              </div>
            ))}
          </TileGrid>
        </div>
      ) : (
        total > BATCH && (
          <div className={styles.end}>
            <p>
              Ya viste los {total} productos.
            </p>
            <Button variant="secondary" onClick={() => window.scrollTo({ top: 0, behavior: window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' })}>
              Volver arriba
            </Button>
          </div>
        )
      )}
    </div>
  );
}
