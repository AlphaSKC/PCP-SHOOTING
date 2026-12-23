import type { InicioFoto as Foto } from '@/data/inicioFotos';
import { cx } from '@/lib/format';
import styles from './InicioFoto.module.css';

/**
 * Foto de la portada. Si aún no hay archivo (`src: null`), pinta un marcador oscuro que reserva el mismo espacio
 * y dice qué foto va ahí, con su tamaño recomendado. El tamaño lo da el contenedor (`className`).
 */
export function InicioFoto({ foto, className, eager = false, decorative = false }: { foto: Foto; className?: string; eager?: boolean; decorative?: boolean }) {
  if (foto.src) {
    return (
      <img
        src={foto.src}
        alt={decorative ? '' : foto.alt}
        width={foto.width}
        height={foto.height}
        loading={eager ? 'eager' : 'lazy'}
        decoding="async"
        className={cx(styles.img, className)}
      />
    );
  }
  return (
    <div role={decorative ? undefined : 'img'} aria-label={decorative ? undefined : `${foto.alt} (foto pendiente)`} aria-hidden={decorative || undefined} className={cx(styles.pending, className)}>
      <span className={styles.tag}>Foto pendiente</span>
      <span className={styles.info} aria-hidden="true">
        <strong>{foto.alt}</strong>
        <span>{foto.need}</span>
        <span className={styles.size}>
          {foto.width} × {foto.height} · {foto.ratio}
        </span>
      </span>
    </div>
  );
}
