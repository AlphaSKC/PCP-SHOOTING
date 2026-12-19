import { useState } from 'react';
import { useParams } from 'react-router';
import { Button, ButtonLink, EmptyState, StatusBadge } from '@/components/ui';
import { IconCheck, IconClock } from '@/components/icons/icons';
import { useAuth } from '@/features/auth/AuthProvider';
import { ReservationQr } from '@/features/llegadas/ReservationQr';
import { MyReservationWaivers } from '@/features/responsivas/MyReservationWaivers';
import { ReservationSummary } from '@/features/reservas/components/ReservationSummary';
import { shortDay } from '@/features/reservas/format';
import { FREE_REWARD_LABEL, clubTime, getApiReservation, hasPriceBreakdown, laneNumbersOf, releaseReservation } from '@/features/reservas/reservasApi';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { PriceBreakdown } from '@/features/reservas/components/PriceBreakdown';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { LoadingScreen } from '@/pages/LoadingScreen';
import styles from './ConfirmacionPage.module.css';
import ClipCheckout from '@/features/pagos/ClipCheckout';

/**
 * Detalle de una reserva real (GET /api/reservas/{id}). Pendiente de pago → pago con Clip (si está activo en el sitio);
 * si no se paga, vence. Pagada → QR de llegada (R06.1, GET /api/reservas/{id}/qr).
 */
export default function ConfirmacionApi() {
  const { id = '' } = useParams();
  const { user, status } = useAuth();
  const [reload, setReload] = useState(0);
  /** B01: importe confirmado por el comprador (versión + total); si la API recotiza, se pide de nuevo. */
  const [confirmedQuote, setConfirmedQuote] = useState<string | null>(null);
  /** B07: liberar antes de pagar. `false` = la API ya no lo permite (hay un intento de pago). */
  const [canRelease, setCanRelease] = useState(true);
  const [releasing, setReleasing] = useState(false);
  const { data: r, loading, error } = useAsync(status === 'loading' || !user ? null : () => getApiReservation(id), [id, user, status, reload]);

  if (status === 'loading' || loading) return <LoadingScreen />;

  if (!user) {
    return (
      <div className={`container ${styles.notFound}`}>
        <title>Tu reserva · PCP Shooting</title>
        <EmptyState title="Inicia sesión para ver tu reserva" action={<ButtonLink to={`/login?next=/reservar/confirmacion/${id}`}>Iniciar sesión</ButtonLink>} />
      </div>
    );
  }

  if (error || !r) {
    const notFound = error instanceof ApiError && error.status === 404;
    return (
      <div className={`container ${styles.notFound}`}>
        <title>Reserva · PCP Shooting</title>
        <EmptyState
          title={notFound ? 'No encontramos esta reserva' : 'No pudimos cargar tu reserva'}
          description={notFound ? 'Consulta tus reservas en tu perfil.' : 'Revisa tu conexión e intenta de nuevo.'}
          action={notFound ? <ButtonLink to="/perfil#reservas">Ir a mi perfil</ButtonLink> : <Button onClick={() => setReload((n) => n + 1)}>Reintentar</Button>}
        />
      </div>
    );
  }

  const expired = r.estado === 'Vencida';
  const released = expired && Boolean(r.liberadoEnUtc);
  const paid = r.estado === 'Pagada';
  const free = Boolean(r.esCanjePremio);
  const lanes = laneNumbersOf(r);
  const people = r.participantes.length;
  const time = r.hora.slice(0, 5);
  const breakdown = !free && hasPriceBreakdown(r);
  const quote = `${r.versionBeneficiarios ?? ''}|${r.total}`;
  const pending = !paid && !expired;
  const mustConfirm = __CLIP_CHECKOUT_ENABLED__ && pending && breakdown && confirmedQuote !== quote;

  async function release() {
    const ok = await confirmDialog({
      title: '¿Liberar esta reserva?',
      message: 'Tus líneas quedan disponibles para otras personas. No se ha hecho ningún cobro; para volver a tirar haces una reserva nueva.',
      confirmLabel: 'Liberar reserva',
      cancelLabel: 'Conservarla',
      tone: 'danger',
    });
    if (!ok) return;
    setReleasing(true);
    try {
      await releaseReservation(id);
      toast.success('Liberaste la reserva y sus líneas.');
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) toast.error('Liberar la reserva todavía no está disponible en el servidor (pendiente). Si no la pagas, se libera sola al vencer.');
      else toast.error(e instanceof ApiError ? e.message : 'No pudimos liberar la reserva.');
      // 409: ya hay un intento de pago o ya venció → no se vuelve a ofrecer.
      if (e instanceof ApiError && e.status === 409) setCanRelease(false);
    } finally {
      setReleasing(false);
      setReload((n) => n + 1);
    }
  }

  return (
    <>
      <title>{free ? 'Reserva gratis' : paid ? 'Reserva pagada' : released ? 'Reserva liberada' : expired ? 'Reserva vencida' : 'Reserva pendiente de pago'} · PCP Shooting</title>
      <div className={`container ${styles.layout}`}>
        <div className={styles.main}>
          <section className={styles.card} aria-labelledby="reserva-titulo">
            <div className={styles.cardText}>
              <span className={paid ? styles.bigCheck : styles.bigPending} aria-hidden="true">
                {paid ? <IconCheck size={34} strokeWidth={3} /> : <IconClock size={34} />}
              </span>
              <h1 id="reserva-titulo" className={styles.title}>
                {free ? '¡Reserva gratis confirmada!' : paid ? '¡Reserva pagada!' : released ? 'Reserva liberada' : expired ? 'Reserva vencida' : 'Pendiente de pago'}
              </h1>
              <p className={styles.lead}>
                {free
                  ? 'Canjeaste tu premio de la tarjeta PCP: tu línea queda reservada sin costo.'
                  : paid
                  ? 'Tu pago está confirmado y tus líneas quedan reservadas.'
                  : released
                    ? 'Liberaste esta reserva antes de pagar: las líneas quedaron disponibles y no se cobró nada. Puedes hacer una nueva reserva.'
                  : expired
                    ? 'No se registró el pago a tiempo y las líneas se liberaron. Puedes hacer una nueva reserva.'
                    : __CLIP_CHECKOUT_ENABLED__ ? `Completa el pago o consulta tu intento en curso. Plazo inicial: ${clubTime(r.vencePagoEnUtc)}.`
                    : `El pago en línea aún no está activo. Si no se paga, las líneas se liberan a las ${clubTime(r.vencePagoEnUtc)}.`}
              </p>
            </div>

            <div className={styles.ticket}>
              {paid && <ReservationQr reservationId={r.id} attendance={r.estadoAsistencia} />}
              <dl className={styles.details}>
                <div>
                  <dt>Actividad</dt>
                  <dd>{r.nombrePaquete}</dd>
                </div>
                <div>
                  <dt>Fecha</dt>
                  <dd>
                    {shortDay(r.fecha)} · {time}
                  </dd>
                </div>
                {lanes.length > 0 && (
                  <div>
                    <dt>{lanes.length === 1 ? 'Línea' : 'Líneas'}</dt>
                    <dd>{lanes.join(', ')}</dd>
                  </div>
                )}
                <div>
                  <dt>Participantes</dt>
                  <dd>{r.participantes.map((p) => ((p.cantidadPaquetes ?? 1) > 1 ? `${p.nombre} (${p.cantidadPaquetes} paquetes)` : p.nombre)).join(', ')}</dd>
                </div>
                <div>
                  <dt>{free ? 'Costo' : paid ? 'Pagado' : 'Por pagar'}</dt>
                  <dd>{free ? 'Gratis (premio)' : formatMXN(r.total).replace(' MXN', '')}</dd>
                </div>
                <div>
                  <dt>Estado</dt>
                  <dd>{free ? <StatusBadge tone="success">{FREE_REWARD_LABEL}</StatusBadge> : paid ? <StatusBadge status="confirmada" /> : released ? <StatusBadge tone="neutral">Liberada</StatusBadge> : expired ? <StatusBadge status="vencida" /> : <StatusBadge status="pendiente_pago" />}</dd>
                </div>
              </dl>
            </div>

            <div className={styles.actions}>
              <ButtonLink to="/perfil#reservas" size="lg">
                Ver mis reservas
              </ButtonLink>
              <ButtonLink to="/reservar" size="lg" variant="secondary">
                Hacer otra reserva
              </ButtonLink>
              {pending && !free && canRelease && (
                <Button size="lg" variant="ghost" loading={releasing} onClick={() => void release()}>
                  Liberar reserva
                </Button>
              )}
            </div>
          </section>
          {paid && <MyReservationWaivers reservationId={r.id} />}
          {breakdown && (mustConfirm || !pending || !__CLIP_CHECKOUT_ENABLED__) && (
            <PriceBreakdown r={r} onConfirm={mustConfirm ? () => setConfirmedQuote(quote) : undefined} onReload={mustConfirm ? () => setReload((n) => n + 1) : undefined} />
          )}
          {__CLIP_CHECKOUT_ENABLED__ && pending && !mustConfirm && <ClipCheckout key={quote} tipo="reservas" id={id} importe={r.total} versionReserva={r.versionBeneficiarios} onPaid={() => setReload(n => n + 1)} />}
        </div>
        <aside className={styles.aside}>
          <ReservationSummary data={{ packageName: r.nombrePaquete, people, date: r.fecha, time, lines: lanes, total: r.total }} totalLabel={free ? 'Total (premio)' : paid ? 'Total pagado' : 'Total'} />
        </aside>
      </div>
    </>
  );
}
