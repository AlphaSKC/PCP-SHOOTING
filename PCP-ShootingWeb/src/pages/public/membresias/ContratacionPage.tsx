import { useEffect, useRef, useState } from 'react';
import { useParams } from 'react-router';
import { Button, ButtonLink, EmptyState, PageHero, StatusBadge } from '@/components/ui';
import { KIND_LABEL, canPay, contractStatus, getMyContract, lastDayOf } from '@/features/cartaq/api';
import { shortDayYear } from '@/features/admin/format';
import ClipCheckout from '@/features/pagos/ClipCheckout';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { LoadingScreen } from '@/pages/LoadingScreen';
import styles from './MembresiasApi.module.css';

const money = (n: number) => formatMXN(n).replace(' MXN', '');
/** Cada cuánto se revisa la solicitud mientras se espera a Recepción (aprobación o activación). */
const WATCH_MS = 20_000;
const day = (ymd: string) => shortDayYear(`${ymd}T12:00:00Z`);

/** Una solicitud CARTAQ: revisión presencial → pago con Clip (con la versión nueva tras aprobar) → activada. */
export default function ContratacionPage() {
  const { id = '' } = useParams();
  const [reload, setReload] = useState(0);
  const { data: fresh, loading, error } = useAsync(() => getMyContract(id), [id, reload]);
  // Si una actualización automática falla (red), se sigue mostrando lo último que cargó y se reintenta en la siguiente.
  const last = useRef(fresh);
  if (fresh) last.current = fresh;
  const c = fresh ?? (last.current?.id === id ? last.current : undefined);

  // Mientras se espera a Recepción (revisión de documentos o activación tras el pago), la página se actualiza sola
  // cada 20 s y al volver a la pestaña: apenas aprueban, aparece el pago sin recargar. No se revisa mientras se puede
  // pagar (no se interrumpe el pago con Clip) ni con la membresía ya activa.
  const waiting = Boolean(c) && c!.state !== 'Activada' && !canPay(c!) && ((c!.state === 'PendientePago' && !c!.reviewedUtc) || Boolean(c!.paidUtc));
  useEffect(() => {
    if (!waiting) return;
    const check = () => document.visibilityState === 'visible' && setReload((n) => n + 1);
    const t = window.setInterval(check, WATCH_MS);
    document.addEventListener('visibilitychange', check);
    return () => {
      window.clearInterval(t);
      document.removeEventListener('visibilitychange', check);
    };
  }, [waiting]);

  if (!c) {
    if (loading) return <LoadingScreen />;
    const notFound = error instanceof ApiError && error.status === 404;
    return (
      <div className={`container ${styles.main}`}>
        <EmptyState
          title={notFound ? 'No encontramos esta solicitud' : 'No pudimos cargar tu solicitud'}
          action={notFound ? <ButtonLink to="/membresias">Ir a membresías</ButtonLink> : <Button onClick={() => setReload((n) => n + 1)}>Reintentar</Button>}
        />
      </div>
    );
  }

  const s = contractStatus(c);
  return (
    <>
      <title>Mi membresía CARTAQ · PCP Shooting</title>
      <PageHero compact eyebrow="Membresía CARTAQ" title={KIND_LABEL[c.kind]} lead={`${money(c.total)} MXN · pago único, sin cargos automáticos`} />
      <div className={`container ${styles.main}`}>
        <div className={styles.layout}>
          <section className={styles.card} aria-labelledby="estado-titulo">
            <div className={styles.request}>
              <h2 id="estado-titulo" className={styles.title}>
                Tu solicitud
              </h2>
              <StatusBadge tone={s.tone}>{s.label}</StatusBadge>
            </div>
            {c.state === 'Activada' && c.from && c.untilExclusive ? (
              <p className={styles.muted}>
                Membresía activa del <strong>{day(c.from)}</strong> al <strong>{day(lastDayOf(c.untilExclusive))}</strong>
                {new Date(`${c.from}T00:00:00-05:00`).getTime() > Date.now() ? ' (empieza al terminar tu periodo actual)' : ''}.
              </p>
            ) : c.state === 'PendientePago' && !c.reviewedUtc ? (
              <p className={styles.notice}>
                Pendiente de revisión presencial: lleva tus documentos al club. Cuando Recepción los apruebe, aquí mismo aparecerá el pago (esta página se
                actualiza sola).
              </p>
            ) : c.state !== 'PendientePago' && !c.reviewedUtc ? (
              <p className={styles.notice}>
                Pago recibido. Falta la revisión presencial: lleva tus documentos al club para que Recepción active tu membresía.
              </p>
            ) : c.state === 'PendientePago' ? (
              <p className={styles.muted}>Tus documentos ya fueron aprobados. Completa el pago para activar la membresía.</p>
            ) : (
              <p className={styles.muted}>{c.pendingReason || 'Pago recibido. El club termina de activar tu membresía.'}</p>
            )}
            <dl className={styles.prices}>
              {c.enrollment > 0 && (
                <div>
                  <dt>Inscripción</dt>
                  <dd>{money(c.enrollment)}</dd>
                </div>
              )}
              <div>
                <dt>Anualidad</dt>
                <dd>{money(c.annual)}</dd>
              </div>
              <div className={styles.total}>
                <dt>{c.paidUtc ? 'Pagado' : 'Total'}</dt>
                <dd>{money(c.total)} MXN</dd>
              </div>
            </dl>
            <ButtonLink to="/membresias" variant="secondary">
              Volver a membresías
            </ButtonLink>
          </section>
          {canPay(c) &&
            (__CLIP_CHECKOUT_ENABLED__ ? (
              <ClipCheckout key={`${c.id}-${c.version}`} tipo="cartaq" id={c.id} importe={c.total} versionReserva={c.version} onPaid={() => setReload((n) => n + 1)} />
            ) : (
              <section className={styles.card}>
                <p className={styles.muted}>
                  <strong>Ambiente de pruebas:</strong> el pago con Clip está desactivado aquí, así que no se cobra nada.
                </p>
              </section>
            ))}
        </div>
      </div>
    </>
  );
}
