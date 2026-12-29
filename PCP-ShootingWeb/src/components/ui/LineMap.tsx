import { cx } from '@/lib/format';
import styles from './LineMap.module.css';

export type ShootingLine = {
  number: number;
  status: 'available' | 'occupied';
  /** Motivo cuando no está disponible ("Inactiva", "Bloqueada"…). Por defecto "Ocupada". */
  label?: string;
};

type Props = {
  lines: ShootingLine[];
  /** Una línea (demo) o varias (API: una persona por línea). */
  selected: number | number[] | null;
  onSelect: (line: number) => void;
  /** Título visible sobre el mapa. */
  title?: string;
};

/**
 * Mapa de las 15 líneas de tiro. El cliente elige sus líneas disponibles
 * (no hay asignación automática; la API valida la disponibilidad).
 * Siempre en UNA fila (petición del cliente, 14 dic): casillas verticales tipo carril; se adaptan al ancho del mapa.
 */
export function LineMap({ lines, selected, onSelect, title = 'Línea de tiro' }: Props) {
  const chosen = Array.isArray(selected) ? selected : selected == null ? [] : [selected];
  const picked = lines.filter((l) => l.status !== 'occupied' && chosen.includes(l.number)).map((l) => l.number).sort((a, b) => a - b);
  return (
    <div className={styles.wrap}>
      <div className={styles.top}>
        {/* El contador (0/1) cambia al elegir: va sin traducir por Google; la página lo da ya en el idioma elegido. */}
        <h3 className={`${styles.title} notranslate`} translate="no">
          {title}
        </h3>
        <ul className={styles.legend} aria-label="Leyenda">
          <li>
            <span className={cx(styles.swatch, styles.swatchFree)} aria-hidden="true" />
            Disponible
          </li>
          <li>
            <span className={cx(styles.swatch, styles.swatchSelected)} aria-hidden="true" />
            Tu línea
          </li>
          <li>
            <span className={cx(styles.swatch, styles.swatchBusy)} aria-hidden="true" />
            No disponible
          </li>
        </ul>
      </div>

      <div className={styles.range}>
        <div className={styles.targets} aria-hidden="true">
          Zona de blancos
        </div>
        <div role="group" aria-label={title} className={styles.grid} style={{ ['--lines' as string]: Math.max(1, lines.length) }}>
          {lines.map(({ number, status, label }) => {
            const busy = status === 'occupied';
            const reason = label ?? 'Ocupada';
            const isSelected = !busy && (Array.isArray(selected) ? selected.includes(number) : number === selected);
            return (
              <button
                key={number}
                type="button"
                disabled={busy}
                aria-pressed={busy ? undefined : isSelected}
                aria-label={`Línea ${number}, ${busy ? reason.toLowerCase() : isSelected ? 'seleccionada' : 'disponible'}`}
                className={cx(styles.line, busy ? styles.busy : isSelected ? styles.selected : styles.free)}
                onClick={() => onSelect(number)}
              >
                <span className={styles.kicker} aria-hidden="true">
                  {busy ? reason : 'Línea'}
                </span>
                <span className={styles.number} aria-hidden="true">
                  {number}
                </span>
              </button>
            );
          })}
        </div>
        <p className={styles.picked} aria-live="polite">
          {picked.length === 0 ? (
            'Toca una línea disponible para elegirla.'
          ) : (
            <>
              {picked.length === 1 ? 'Línea elegida: ' : 'Líneas elegidas: '}
              <strong>{picked.join(', ')}</strong>
            </>
          )}
        </p>
      </div>
    </div>
  );
}
