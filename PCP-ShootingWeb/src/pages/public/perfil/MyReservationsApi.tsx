import { Link } from 'react-router';
import { Pagination, StatusBadge } from '@/components/ui';
import { usePaged } from '@/lib/usePaged';
import { FREE_REWARD_LABEL, RELEASED_LABEL, clubLongDay, clubTime, listMyReservations } from '@/features/reservas/reservasApi';
import { useAsync } from '@/features/reservas/useAsync';
import { formatMXN } from '@/lib/format';
import styles from './PerfilPage.module.css';

/** "Mis reservas" con la API (GET /api/reservas): pendiente de pago, vencida o pagada (Confirmada). */
export function MyReservationsApi() {
  const { data, loading, error } = useAsync(listMyReservations, []);
  // Se muestran 3 a la vez para no saturar la tarjeta; el resto, por páginas.
  const paged = usePaged(data ?? [], 3);

  if (loading) return <p className={styles.muted}>Cargando tus reservas…</p>;
  if (error) return <p className={styles.muted}>No pudimos cargar tus reservas. Recarga la página para intentar de nuevo.</p>;
  if (!data?.length)
    return (
      <p className={styles.muted}>
        Aún no tienes reservas. <Link to="/reservar">Reserva tu línea de tiro</Link>.
      </p>
    );

  return (
    <>
    <ul className={styles.items}>
      {paged.rows.map((r) => (
        <li key={r.id} className={styles.item}>
          <span className={styles.itemText}>
            <Link to={`/reservar/confirmacion/${r.id}`}>
              <strong>{r.nombrePaquete}</strong>
            </Link>
            {r.estado === 'Pagada' && (r.estadoAsistencia ?? 'Pendiente') === 'Pendiente' && (
              <Link to={`/reservar/confirmacion/${r.id}`} className={styles.muted}>
                Ver mi código QR de llegada
              </Link>
            )}
            <span className={styles.muted}>
              {clubLongDay(r.inicioUtc)} · {clubTime(r.inicioUtc)}
              {r.cantidadParticipantes ? ` · ${r.cantidadParticipantes} ${r.cantidadParticipantes === 1 ? 'persona' : 'personas'}` : ''} · {r.esCanjePremio ? 'Gratis (premio)' : formatMXN(r.total)}
            </span>
          </span>
          {/* R06: si ya se registró la asistencia, se muestra en lugar del estado de pago. */}
          {r.estadoAsistencia === 'Utilizada' ? (
            <StatusBadge status="asistio" />
          ) : r.estadoAsistencia === 'NoAsistio' ? (
            <StatusBadge status="no_asistio" />
          ) : (
            r.esCanjePremio ? (
              <StatusBadge tone="success">{FREE_REWARD_LABEL}</StatusBadge>
            ) : (
              r.liberadoEnUtc ? <StatusBadge tone="neutral">{RELEASED_LABEL}</StatusBadge> : <StatusBadge status={r.estado === 'Pagada' ? 'confirmada' : r.estado === 'Vencida' ? 'vencida' : 'pendiente_pago'} />
            )
          )}
        </li>
      ))}
    </ul>
      {paged.totalPages > 1 && (
        <div className={styles.pager}>
          <span className={styles.muted}>{paged.range}</span>
          <Pagination page={paged.page} totalPages={paged.totalPages} onChange={paged.setPage} label="Páginas de reservas" />
        </div>
      )}
    </>
  );
}
