import { Button, StatusBadge } from '@/components/ui';
import { formatMXN } from '@/lib/format';
import type { ApiReservation } from '../reservasApi';
import styles from './PriceBreakdown.module.css';

const money = (n: number) => formatMXN(n).replace(' MXN', '');

/**
 * B01 · desglose por persona: precio por paquete (tarifa CARTAQ si la membresía de esa persona cubre la fecha),
 * paquetes y subtotal. Con `onConfirm` pide confirmar el total antes de abrir el pago (la API exige el importe y
 * la versión que confirmó el comprador; si cambian, Clip responde 409 y hay que recargar).
 */
export function PriceBreakdown({ r, onConfirm, onReload }: { r: ApiReservation; onConfirm?: () => void; onReload?: () => void }) {
  const cartaq = r.participantes.some((p) => p.aplicaTarifaCartaq);
  return (
    <section className={styles.card} aria-labelledby="desglose-titulo">
      <h2 id="desglose-titulo" className={styles.title}>
        {onConfirm ? 'Revisa tu total antes de pagar' : 'Desglose del pago'}
      </h2>
      <ul className={styles.list}>
        {r.participantes.map((p) => {
          const qty = p.cantidadPaquetes ?? 1;
          return (
            <li key={p.lineaId} className={styles.row}>
              <span className={styles.who}>
                <strong>{p.nombre}</strong>
                <span>
                  {qty} {qty === 1 ? 'paquete' : 'paquetes'} × {money(p.precioUnitario ?? 0)}
                </span>
                {/* F36: extras elegidos con el precio guardado en la reserva. */}
                {(p.extras ?? []).map((x) => (
                  <span key={x.extraId}>
                    {(x.cantidad ?? 1) > 1 ? `${x.cantidad} × ` : ''}
                    {x.nombre} · {x.precio > 0 ? `+${money(x.precio * (x.cantidad ?? 1))}` : 'incluido'}
                    {x.enClub ? ' (pagado en el club)' : ''}
                  </span>
                ))}
              </span>
              <span className={styles.amount}>
                <strong>{money(p.subtotal ?? 0)}</strong>
                {p.aplicaTarifaCartaq && <StatusBadge tone="success">Tarifa CARTAQ</StatusBadge>}
              </span>
            </li>
          );
        })}
      </ul>
      <p className={styles.total}>
        <span>Total</span>
        <strong>{money(r.total)}</strong>
      </p>
      {cartaq ? (
        <p className={styles.note}>La tarifa CARTAQ se aplica a cada persona con membresía vigente en la fecha de la actividad.</p>
      ) : (
        <p className={styles.note}>Ninguna persona tiene membresía CARTAQ vigente en esa fecha: se cobra la tarifa general.</p>
      )}
      {onConfirm && (
        <div className={styles.actions}>
          <Button size="lg" onClick={onConfirm}>
            Confirmo el total de {money(r.total)}
          </Button>
          {onReload && (
            <Button size="lg" variant="secondary" onClick={onReload}>
              Actualizar
            </Button>
          )}
        </div>
      )}
    </section>
  );
}
