import { useEffect, useState } from 'react';
import { ButtonLink } from '@/components/ui';
import { shortDay } from '@/features/reservas/format';
import { ApiError } from '@/lib/api';
import { listMyPendingWaivers, type PendingWaiver } from './api';
import styles from './Responsivas.module.css';

/**
 * Perfil · cartas responsivas: reservas pagadas por llegar donde tú (o tus menores) participan.
 * La firma se hace en `/responsivas/{reservaId}` (sirve para el comprador y para los demás adultos del grupo).
 */
export function MyPendingWaivers() {
  const [items, setItems] = useState<PendingWaiver[] | null>(null);
  const [state, setState] = useState<'loading' | 'ready' | 'missing' | 'error'>('loading');

  useEffect(() => {
    listMyPendingWaivers().then(
      (list) => {
        setItems(list);
        setState('ready');
      },
      (e) => setState(e instanceof ApiError && e.missingRoute ? 'missing' : 'error'),
    );
  }, []);

  if (state === 'loading') return <p className={styles.muted}>Cargando…</p>;
  if (state === 'missing') return <p className={styles.muted}>Pendiente: por ahora la carta responsiva se firma en el club.</p>;
  if (state === 'error') return <p className={styles.muted}>No pudimos consultar tus responsivas. Intenta más tarde.</p>;

  // Una fila por reserva (la API da una por participante: tú y tus menores).
  const byReservation = [...new Map((items ?? []).map((p) => [p.reservationId, p])).values()];
  if (byReservation.length === 0) return <p className={styles.muted}>No tienes reservas próximas que requieran carta responsiva.</p>;
  return (
    <ul className={styles.people}>
      {byReservation.map((p) => {
        const people = (items ?? []).filter((x) => x.reservationId === p.reservationId).length;
        return (
          <li key={p.reservationId} className={styles.person}>
            <div className={styles.personHead}>
              <span>
                <strong>{p.packageName}</strong>
                <small>
                  {shortDay(p.date)} · {p.time}
                  {people > 1 ? ` · ${people} personas a tu cargo` : ''}
                </small>
              </span>
              <ButtonLink to={`/responsivas/${p.reservationId}`} variant="secondary">
                Ver y firmar
              </ButtonLink>
            </div>
          </li>
        );
      })}
    </ul>
  );
}
