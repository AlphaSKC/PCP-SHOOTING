import { IconChevronLeft, IconChevronRight } from '@/components/icons/icons';
import styles from './Shelf.module.css';

/** Flechas redondas ‹ › de una fila deslizable (se ocultan en celular: ahí se desliza con el dedo). */
export function ShelfArrows({ canPrev, canNext, onPrev, onNext, label }: { canPrev: boolean; canNext: boolean; onPrev: () => void; onNext: () => void; label: string }) {
  if (!canPrev && !canNext) return null;
  return (
    <span className={styles.arrows}>
      <button type="button" className={styles.arrow} disabled={!canPrev} onClick={onPrev} aria-label={`Anteriores de ${label}`}>
        <IconChevronLeft size={20} />
      </button>
      <button type="button" className={styles.arrow} disabled={!canNext} onClick={onNext} aria-label={`Siguientes de ${label}`}>
        <IconChevronRight size={20} />
      </button>
    </span>
  );
}
