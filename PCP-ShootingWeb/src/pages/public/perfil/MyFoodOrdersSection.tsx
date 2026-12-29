import { Link } from 'react-router';
import { Pagination, StatusBadge } from '@/components/ui';
import { usePaged } from '@/lib/usePaged';
import { foodPayPath, listMyFoodOrders } from '@/features/alimentos/ordenesApi';
import { useAsync } from '@/features/reservas/useAsync';
import { DATA_SOURCE } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { ProfileSection } from './ProfileSection';
import styles from './PerfilPage.module.css';

/** Fecha y hora del pedido en la hora del club (Cancún). */
const clubDateTime = new Intl.DateTimeFormat('es-MX', { day: 'numeric', month: 'short', year: 'numeric', hour: 'numeric', minute: '2-digit', timeZone: 'America/Cancun' });
const when = (iso: string) => clubDateTime.format(new Date(iso)).replace('.', '');

/**
 * «Pedidos de alimentos» del perfil (A01): GET /api/ordenes-alimentos (propios, incluidos los de mostrador a tu nombre).
 * Muestra todos los estados, también Entregado y No recogido, que ya no salen en «en curso» de /alimentos.
 */
export function MyFoodOrdersSection() {
  const api = DATA_SOURCE === 'api';
  const { data, loading, error } = useAsync(api ? listMyFoodOrders : null, [api]);
  const orders = data ?? [];
  const paged = usePaged(orders, 4);
  if (!api) return null;

  return (
    <ProfileSection id="alimentos" title="Pedidos de alimentos" summary={orders[0] && <StatusBadge status={orders[0].status} />} className={styles.food}>
      {loading ? (
        <p className={styles.muted}>Cargando tus pedidos de alimentos…</p>
      ) : error ? (
        <p className={styles.muted}>No pudimos cargar tus pedidos de alimentos. Recarga la página para intentar de nuevo.</p>
      ) : orders.length === 0 ? (
        <p className={styles.muted}>Aún no tienes pedidos de alimentos.</p>
      ) : (
        <ul className={styles.items}>
          {paged.rows.map((o) => (
            <li key={o.id} className={styles.item}>
              <span className={styles.itemText}>
                <strong>Pedido {o.folio}</strong>
                <span className={styles.muted}>
                  {when(o.createdUtc)} · {o.lines.map((l) => `${l.name} × ${l.quantity}`).join(', ')} · {formatMXN(o.total)}
                  {o.status === 'no_recogido' ? ' · Se cerró porque no se recogió' : ''}
                  {o.status === 'vencida' ? ' · Venció sin pago (no se cobró)' : ''}
                  {o.status === 'cerrada_faltante' ? ' · Se cerró sin cobro porque faltó producto' : o.hasOpenShortages ? ' · Falta un producto: pregunta en la barra' : ''}
                </span>
              </span>
              {o.status === 'pendiente_pago' ? (
                // F44: documento completo (la seguridad de Clip se aplica al cargar la página de pago).
                <a href={foodPayPath(o.id)} className={styles.cardLink}>
                  Pagar ahora
                </a>
              ) : (
                <StatusBadge status={o.status} />
              )}
            </li>
          ))}
        </ul>
      )}
      {paged.totalPages > 1 && (
        <div className={styles.pager}>
          <span className={styles.muted}>{paged.range}</span>
          <Pagination page={paged.page} totalPages={paged.totalPages} onChange={paged.setPage} label="Páginas de pedidos de alimentos" />
        </div>
      )}
      <Link to="/alimentos" className={styles.cardLink}>
        Ir a la carta
      </Link>
    </ProfileSection>
  );
}
