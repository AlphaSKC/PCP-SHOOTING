import type { CSSProperties } from 'react';
import type { Brand } from '@/data/brands';
import styles from './BrandCarousel.module.css';

/** Segundos por marca: con pocas o muchas marcas la velocidad se siente igual. */
const SECONDS_PER_BRAND = 4;
/** Mínimo de piezas por vuelta para que la franja nunca quede corta en pantallas anchas. */
const MIN_PER_LOOP = 10;

/**
 * Franja de marcas (propuesta 2, 23 dic): delgada, en gris y en movimiento continuo con CSS.
 * - Dos copias idénticas que se desplazan -50 %: el bucle no tiene saltos.
 * - Pausa al pasar el cursor o al enfocar con teclado; el color aparece al pasar el cursor.
 * - Con «reducir movimiento» no se anima: se desliza con el dedo o la rueda.
 * - Solo la primera copia la leen los lectores de pantalla.
 */
export function BrandCarousel({ brands }: { brands: Brand[] }) {
  if (brands.length === 0) return null;
  const repeat = Math.max(1, Math.ceil(MIN_PER_LOOP / brands.length));
  const loop = Array.from({ length: repeat }, () => brands).flat();
  const style = { ['--duration' as string]: `${loop.length * SECONDS_PER_BRAND}s` } as CSSProperties;

  const render = (copy: number) =>
    loop.map((b, i) => {
      const hidden = copy > 0 || i >= brands.length;
      const content = b.logo ? (
        <img src={b.logo} alt={hidden ? '' : b.name} className={styles.logo} loading="lazy" decoding="async" />
      ) : (
        <span className={styles.wordmark}>{b.name}</span>
      );
      return (
        <li key={`${copy}-${i}`} className={styles.item} aria-hidden={hidden || undefined}>
          {b.url ? (
            <a href={b.url} target="_blank" rel="noopener noreferrer" className={styles.link} tabIndex={hidden ? -1 : undefined} aria-label={hidden ? undefined : `${b.name} (abre su sitio)`} title={b.tagline ?? b.name}>
              {content}
            </a>
          ) : (
            <span className={styles.link} title={b.tagline ?? b.name}>
              {content}
            </span>
          )}
        </li>
      );
    });

  return (
    <section className={styles.band} aria-labelledby="marcas-titulo">
      <div className={styles.inner}>
        <h2 id="marcas-titulo" className={styles.label}>
          Marcas que nos acompañan
        </h2>
        <div className={styles.viewport} style={style}>
          <ul className={styles.track} aria-label="Marcas aliadas">
            {render(0)}
            {render(1)}
          </ul>
        </div>
      </div>
    </section>
  );
}
