import { cx } from '@/lib/format';
import styles from './Pagination.module.css';

type Props = {
  page: number;
  totalPages: number;
  onChange: (page: number) => void;
  label?: string;
};

/** Paginación numerada con "Anterior" / "Siguiente". No se muestra si hay una sola página. */
export function Pagination({ page, totalPages, onChange, label = 'Paginación' }: Props) {
  if (totalPages <= 1) return null;
  // Con muchas páginas: primera, última, la actual ±1 y «…» entre medias.
  const pages: (number | 'gap')[] = [];
  for (let p = 1; p <= totalPages; p++) {
    if (totalPages <= 7 || p === 1 || p === totalPages || Math.abs(p - page) <= 1) pages.push(p);
    else if (pages[pages.length - 1] !== 'gap') pages.push('gap');
  }

  return (
    <nav aria-label={label} className={styles.nav}>
      {page > 1 && (
        <button type="button" className={cx(styles.item, styles.wide)} onClick={() => onChange(page - 1)}>
          Anterior
        </button>
      )}
      {pages.map((p, i) =>
        p === 'gap' ? (
          <span key={`gap-${i}`} className={styles.gap} aria-hidden="true">
            …
          </span>
        ) : (
        <button
          key={p}
          type="button"
          className={cx(styles.item, p === page && styles.current)}
          aria-current={p === page ? 'page' : undefined}
          aria-label={`Página ${p}`}
          onClick={() => onChange(p)}
        >
          {p}
        </button>
        ),
      )}
      {page < totalPages && (
        <button type="button" className={cx(styles.item, styles.wide)} onClick={() => onChange(page + 1)}>
          Siguiente
        </button>
      )}
    </nav>
  );
}

/**
 * Pie de una lista paginada en el cliente: «1–3 de 12» a la izquierda y las páginas a la derecha.
 * Se usa con `usePaged` (ficha del cliente, perfil, tarjetas). No se muestra si cabe en una página.
 */
export function ListPager({ page, totalPages, onChange, range, label }: Props & { range: string }) {
  if (totalPages <= 1) return null;
  return (
    <div className={styles.footer}>
      <span className={styles.range}>{range}</span>
      <Pagination page={page} totalPages={totalPages} onChange={onChange} label={label} />
    </div>
  );
}
