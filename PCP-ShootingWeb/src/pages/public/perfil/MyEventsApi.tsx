import { Link } from 'react-router';
import { ListPager, StatusBadge } from '@/components/ui';
import { eventWhen } from '@/features/eventos/eventosApi';
import { REGISTRATION_LABEL, REGISTRATION_TONE, listMyRegistrations, payable } from '@/features/eventos/inscripcionesApi';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { usePaged } from '@/lib/usePaged';
import styles from './PerfilPage.module.css';

/** «Mis eventos» con la API (Eventos V1): inscripciones propias, 3 por página; cada una abre su página (pago y pases QR). */
export function MyEventsApi() {
  const { data, loading, error } = useAsync(async () => {
    try {
      return await listMyRegistrations();
    } catch (e) {
      // Ruta no publicada: «pendiente».
      if (e instanceof ApiError && e.missingRoute) return null;
      throw e;
    }
  }, []);
  // Más recientes primero.
  const list = [...(data ?? [])].sort((a, b) => b.createdUtc.localeCompare(a.createdUtc));
  const paged = usePaged(list, 3);

  if (loading) return <p className={styles.muted}>Cargando tus eventos…</p>;
  if (error) return <p className={styles.muted}>No pudimos cargar tus eventos. Recarga la página para intentar de nuevo.</p>;
  if (data === null) return <p className={styles.muted}>Pendiente: las inscripciones a eventos en línea llegarán pronto.</p>;
  if (!list.length)
    return (
      <p className={styles.muted}>
        Aún no te has inscrito a ningún evento. <Link to="/eventos">Ver próximos eventos</Link>.
      </p>
    );

  return (
    <>
      <ul className={styles.items}>
        {paged.rows.map((r) => (
          <li key={r.id} className={styles.item}>
            <span className={styles.itemText}>
              <Link to={`/eventos/inscripcion/${r.id}`}>
                <strong>{r.eventTitle}</strong>
              </Link>
              <span className={styles.muted}>
                {eventWhen(r.startUtc, r.endUtc)} · {r.quantity} {r.quantity === 1 ? 'persona' : 'personas'} · {formatMXN(r.total)}
              </span>
              {r.state === 'Pagada' && (
                <Link to={`/eventos/inscripcion/${r.id}`} className={styles.muted}>
                  Ver mis pases QR
                </Link>
              )}
              {payable(r) && r.state === 'Apartada' && (
                <Link to={`/eventos/inscripcion/${r.id}`} className={styles.muted}>
                  Completar el pago
                </Link>
              )}
            </span>
            <StatusBadge tone={REGISTRATION_TONE[r.state]}>{REGISTRATION_LABEL[r.state]}</StatusBadge>
          </li>
        ))}
      </ul>
      <ListPager {...paged} onChange={paged.setPage} label="Páginas de mis eventos" />
    </>
  );
}
