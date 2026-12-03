import { EVENT_LABEL, type LoyaltyEvent } from './api';
import styles from './LoyaltyHistory.module.css';

const clubDate = new Intl.DateTimeFormat('es-MX', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'America/Cancun' });
const day = (iso: string) => clubDate.format(new Date(iso)).replace('.', '');

/** Movimientos de la tarjeta (F32), más reciente primero, en fecha del club. */
export function LoyaltyHistory({ events, limit = 10 }: { events: LoyaltyEvent[]; limit?: number }) {
  if (events.length === 0) return <p className={styles.empty}>Todavía no hay movimientos en la tarjeta.</p>;
  return (
    <ul className={styles.list}>
      {events.slice(0, limit).map((e) => (
        <li key={e.id} className={styles.row}>
          <span className={styles.text}>
            <strong>{EVENT_LABEL[e.kind]}</strong>
            <span>
              {day(e.dateUtc)}
              {e.reservationFolio ? ` · Reserva ${e.reservationFolio}` : ''}
              {e.reason ? ` · ${e.reason}` : ''}
            </span>
          </span>
          {e.kind !== 'Canje' && e.kind !== 'Recompensa' && e.change !== 0 && (
            <span className={e.change > 0 ? styles.plus : styles.minus}>
              {e.change > 0 ? '+' : '−'}
              {Math.abs(e.change)}
            </span>
          )}
        </li>
      ))}
    </ul>
  );
}
