import { Pagination, StatusBadge } from '@/components/ui';
import { usePaged } from '@/lib/usePaged';
import { LoyaltyCard } from './LoyaltyCard';
import { EXPIRING_DAYS, REWARD_NAME, STAMPS_FOR_REWARD, expiringSoon, stampDay, type PackageStamps } from './paquetesApi';
import styles from './PackageStampsView.module.css';

/**
 * F32.3.4 · Tarjeta por paquetes pagados: casillas con los sellos vigentes, conteos y compras con su vencimiento.
 * Sin premios todavía en la API: con 10 o más sellos solo se avisa que el canje llega pronto (no se inventa un premio disponible).
 */
export function PackageStampsView({ b, holder, compact }: { b: PackageStamps; holder?: string; compact?: boolean }) {
  const soon = expiringSoon(b);
  const paged = usePaged(b.lots, 4);
  const full = b.valid >= STAMPS_FOR_REWARD;
  const status = !b.enabled
    ? 'La tarjeta aún no está activa. Los sellos registrados se conservan.'
    : full
      ? `Tienes ${b.valid} sellos vigentes. El canje del premio llega muy pronto: te avisaremos.`
      : undefined;

  return (
    <div className={styles.view}>
      <LoyaltyCard
        unit="paquetes"
        required={STAMPS_FOR_REWARD}
        stamps={Math.min(b.valid, STAMPS_FOR_REWARD)}
        reward={REWARD_NAME}
        holder={holder}
        inactive={!b.enabled}
        statusText={status}
      />
      <dl className={styles.counts}>
        <div>
          <dt>Vigentes</dt>
          <dd>{b.valid}</dd>
        </div>
        <div>
          <dt>Vencidos</dt>
          <dd>{b.expired}</dd>
        </div>
        <div>
          <dt>Usados</dt>
          <dd>{b.consumed}</dd>
        </div>
      </dl>
      {soon.count > 0 && soon.firstUtc && (
        <p className={styles.warn}>
          {soon.count === 1 ? '1 sello vence' : `${soon.count} sellos vencen`} pronto (el primero, el {stampDay(soon.firstUtc)}).
        </p>
      )}
      {!compact && (
        <>
          <p className={styles.muted}>Cada paquete pagado suma un sello a quien lo usa. Cada sello vence a los 6 meses de obtenerlo.</p>
          {b.lots.length === 0 ? (
            <p className={styles.muted}>Aún no hay paquetes registrados en esta tarjeta.</p>
          ) : (
            <ul className={styles.lots}>
              {paged.rows.map((l) => (
                <li key={l.id} className={styles.lot}>
                  <span className={styles.lotText}>
                    <strong>
                      {l.packageName} · {l.quantity} {l.quantity === 1 ? 'sello' : 'sellos'}
                    </strong>
                    <span>
                      Obtenido el {stampDay(l.obtainedUtc)} · {l.state === 'Vencido' ? 'venció' : 'vence'} el {stampDay(l.expiresUtc)}
                      {l.consumed > 0 ? ` · ${l.consumed} usados` : ''}
                    </span>
                  </span>
                  {l.state === 'Vigente' ? (
                    new Date(l.expiresUtc).getTime() <= Date.now() + EXPIRING_DAYS * 86_400_000 ? (
                      <StatusBadge tone="warning">Por vencer</StatusBadge>
                    ) : (
                      <StatusBadge tone="success">Vigente</StatusBadge>
                    )
                  ) : l.state === 'Vencido' ? (
                    <StatusBadge tone="danger">Vencido</StatusBadge>
                  ) : (
                    <StatusBadge tone="neutral">Usado</StatusBadge>
                  )}
                </li>
              ))}
            </ul>
          )}
          {paged.totalPages > 1 && (
            <div className={styles.pager}>
              <span className={styles.muted}>{paged.range}</span>
              <Pagination page={paged.page} totalPages={paged.totalPages} onChange={paged.setPage} label="Páginas de compras de la tarjeta" />
            </div>
          )}
          {b.lotsTotal > b.lots.length && <p className={styles.muted}>Se muestran las {b.lots.length} compras más recientes de {b.lotsTotal}.</p>}
        </>
      )}
    </div>
  );
}
