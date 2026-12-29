import { useEffect, useRef, useState } from 'react';
import { useParams } from 'react-router';
import { Button, ButtonLink, EmptyState, FormAlert, PageHero, StatusBadge } from '@/components/ui';
import { foodFolio, getMyFoodOrder, type ApiFoodOrder } from '@/features/alimentos/ordenesApi';
import { StatusTracker } from '@/features/alimentos/StatusTracker';
import ClipCheckout from '@/features/pagos/ClipCheckout';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { LoadingScreen } from '@/pages/LoadingScreen';
import styles from './PedidoAlimentosPage.module.css';

/** Segundos que faltan para `iso` (se actualiza cada segundo). */
function useRemaining(iso: string | null) {
  const [ms, setMs] = useState(() => (iso ? new Date(iso).getTime() - Date.now() : 0));
  useEffect(() => {
    if (!iso) return;
    const tick = () => setMs(new Date(iso).getTime() - Date.now());
    tick();
    const t = window.setInterval(tick, 1000);
    return () => window.clearInterval(t);
  }, [iso]);
  return Math.max(0, Math.floor(ms / 1000));
}
const mmss = (s: number) => `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;

/**
 * F44 · pago con tarjeta (Clip) de un pedido de alimentos, ANTES de prepararlo. La orden nace «Pendiente de pago» con
 * plazo; si no se paga a tiempo vence y libera lo apartado. Mientras espera el pago se vuelve a leer cada 5 s: así
 * Clip usa la versión vigente de la orden (cambia con cada intento) y se ve el cambio a «Recibido» o «Vencida».
 */
export default function PedidoAlimentosPage() {
  const { id = '' } = useParams();
  const [reload, setReload] = useState(0);
  const { data: fresh, loading, error } = useAsync(() => getMyFoodOrder(id), [id, reload]);
  // Si una actualización automática falla (red), se sigue mostrando lo último que cargó y se reintenta en la siguiente.
  const last = useRef(fresh);
  if (fresh) last.current = fresh;
  const o = fresh ?? (last.current?.id === id ? last.current : undefined);

  const waiting = o?.status === 'pendiente_pago';
  const refresh = useRef(() => setReload((n) => n + 1));
  useEffect(() => {
    if (!waiting) return;
    const t = window.setInterval(() => refresh.current(), 5000);
    return () => window.clearInterval(t);
  }, [waiting]);

  if (!o) {
    if (loading) return <LoadingScreen />;
    const notFound = error instanceof ApiError && error.status === 404;
    return (
      <div className={`container ${styles.main}`}>
        <EmptyState
          title={notFound ? 'No encontramos este pedido' : 'No pudimos cargar tu pedido'}
          description={notFound ? 'Consulta tus pedidos de alimentos en tu perfil.' : 'Revisa tu conexión e intenta de nuevo.'}
          action={notFound ? <ButtonLink to="/perfil#alimentos">Ir a mi perfil</ButtonLink> : <Button onClick={() => setReload((n) => n + 1)}>Reintentar</Button>}
        />
      </div>
    );
  }

  return (
    <>
      <title>{`Pagar pedido ${foodFolio(o.id)} · PCP Shooting`}</title>
      <PageHero compact eyebrow="Alimentos y bebidas" title={`Pedido ${o.folio}`} lead="Se paga con tarjeta antes de prepararlo. Lo recoges en la barra con tu folio." />
      <div className={`container ${styles.main}`}>
        <Body o={o} onChanged={() => setReload((n) => n + 1)} />
      </div>
    </>
  );
}

function Body({ o, onChanged }: { o: ApiFoodOrder; onChanged: () => void }) {
  const waiting = o.status === 'pendiente_pago';
  const remaining = useRemaining(waiting ? o.paymentDueUtc : null);
  const timeUp = waiting && o.paymentDueUtc != null && remaining === 0;

  return (
    <div className={styles.layout}>
      <section className={styles.card} aria-labelledby="pedido-titulo">
        <div className={styles.cardHead}>
          <h2 id="pedido-titulo" className={styles.title}>
            Tu pedido
          </h2>
          <StatusBadge status={o.status} />
        </div>

        {waiting && !timeUp && o.paymentDueUtc && (
          <p className={styles.timer} role="timer" aria-live="off">
            Paga antes de <strong>{mmss(remaining)}</strong> para que lo preparemos. Si no, el pedido vence y se libera.
          </p>
        )}
        {waiting && timeUp && (
          <FormAlert inline>Se acabó el tiempo para pagar. Estamos confirmando el estado del pedido; si ya pagaste, no vuelvas a pagar.</FormAlert>
        )}
        {o.status === 'vencida' && (
          <FormAlert inline>Este pedido venció porque no se pagó a tiempo. No se te cobró nada: puedes armar uno nuevo en la carta.</FormAlert>
        )}
        {!waiting && o.status !== 'vencida' && (
          <>
            {o.status === 'no_recogido' || o.status === 'cerrada_faltante' ? null : <StatusTracker status={o.status} />}
            <p className={styles.ok}>
              {o.status === 'entregado'
                ? '¡Entregado! Buen provecho.'
                : o.status === 'listo'
                  ? `¡Tu pedido está listo! Recógelo en la barra con tu folio ${o.folio}.`
                  : `Pago confirmado. Ya estamos preparando tu pedido: recógelo en la barra con tu folio ${o.folio} cuando esté listo.`}
            </p>
          </>
        )}

        <dl className={styles.lines}>
          {o.lines.map((l) => (
            <div key={l.id}>
              <dt>
                {l.name} × {l.quantity}
              </dt>
              <dd>{formatMXN(l.unitPrice * l.quantity)}</dd>
            </div>
          ))}
        </dl>
        <div className={styles.total}>
          <span>{o.paid ? 'Pagado' : 'Total a pagar'}</span>
          <strong>{formatMXN(o.total)}</strong>
        </div>
        {o.notes && <p className={styles.muted}>Notas: {o.notes}</p>}
        {o.paymentEnv === 'Sandbox' && <p className={styles.muted}>Pago de prueba (Clip Sandbox): no hubo cobro real.</p>}

        <div className={styles.actions}>
          <ButtonLink to="/alimentos" variant="secondary">
            {o.status === 'vencida' ? 'Hacer un pedido nuevo' : 'Volver a la carta'}
          </ButtonLink>
          <ButtonLink to="/perfil#alimentos" variant="text">
            Mis pedidos
          </ButtonLink>
        </div>
      </section>

      <div className={styles.side}>
        {waiting &&
          (__CLIP_CHECKOUT_ENABLED__ ? (
            // `key` = id: la versión cambia con cada intento y se pasa vigente (se relee cada 5 s), sin reiniciar el pago.
            <ClipCheckout key={o.id} tipo="ordenes-alimentos" id={o.id} importe={o.total} versionReserva={o.version} onPaid={onChanged} />
          ) : (
            <section className={styles.card}>
              <p className={styles.muted}>
                <strong>Ambiente de pruebas:</strong> el pago con Clip está desactivado aquí, así que no se cobra nada. El pedido se vence solo al terminar el
                contador.
              </p>
            </section>
          ))}
      </div>
    </div>
  );
}
