import { useEffect, useRef, useState } from 'react';
import { Link, useParams } from 'react-router';
import { QRCodeSVG } from 'qrcode.react';
import { Button, ButtonLink, EmptyState, FormAlert, PageHero, StatusBadge } from '@/components/ui';
import { IconCalendar } from '@/components/icons/icons';
import { formatNumber } from '@/features/clientes/api';
import { eventWhen } from '@/features/eventos/eventosApi';
import { REGISTRATION_LABEL, REGISTRATION_TONE, getMyRegistration, getRegistrationQr, payable, type Registration } from '@/features/eventos/inscripcionesApi';
import ClipCheckout from '@/features/pagos/ClipCheckout';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { LoadingScreen } from '@/pages/LoadingScreen';
import styles from './InscripcionPage.module.css';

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

/** Eventos V1 · una inscripción propia: apartado con contador → pago Clip → pases QR por participante. */
export default function InscripcionPage() {
  const { id = '' } = useParams();
  const [reload, setReload] = useState(0);
  const { data: r, loading, error } = useAsync(() => getMyRegistration(id), [id, reload]);

  if (loading && !r) return <LoadingScreen />;
  if (error || !r) {
    const notFound = error instanceof ApiError && error.status === 404;
    return (
      <div className={`container ${styles.main}`}>
        <EmptyState
          title={notFound ? 'No encontramos esta inscripción' : 'No pudimos cargar tu inscripción'}
          description={notFound ? 'Consulta tus inscripciones en tu perfil.' : 'Revisa tu conexión e intenta de nuevo.'}
          action={notFound ? <ButtonLink to="/perfil#eventos">Ir a mi perfil</ButtonLink> : <Button onClick={() => setReload((n) => n + 1)}>Reintentar</Button>}
        />
      </div>
    );
  }

  return (
    <>
      <title>{`Inscripción · ${r.eventTitle} · PCP Shooting`}</title>
      <PageHero compact eyebrow="Inscripción a evento" title={r.eventTitle} lead={eventWhen(r.startUtc, r.endUtc)} />
      <div className={`container ${styles.main}`}>
        <Body r={r} onChanged={() => setReload((n) => n + 1)} />
      </div>
    </>
  );
}

function Body({ r, onChanged }: { r: Registration; onChanged: () => void }) {
  const remaining = useRemaining(r.state === 'Apartada' ? r.expiresUtc : null);
  // Al vencer el contador se consulta el estado real cada 5 s (la API decide si quedó vencida),
  // por si el reloj del navegador va adelantado respecto al servidor.
  const expired = r.state === 'Apartada' && remaining === 0;
  const refresh = useRef(onChanged);
  refresh.current = onChanged;
  useEffect(() => {
    if (!expired) return;
    const t = window.setInterval(() => refresh.current(), 5000);
    return () => window.clearInterval(t);
  }, [expired]);
  const canPay = payable(r);

  return (
    <div className={styles.layout}>
      <section className={styles.card} aria-labelledby="estado-titulo">
        <div className={styles.cardHead}>
          <h2 id="estado-titulo" className={styles.title}>
            Tu inscripción
          </h2>
          <StatusBadge tone={REGISTRATION_TONE[r.state]}>{REGISTRATION_LABEL[r.state]}</StatusBadge>
        </div>
        <p className={styles.when}>
          <IconCalendar size={18} /> {eventWhen(r.startUtc, r.endUtc)} (hora de Quintana Roo)
        </p>

        {r.state === 'Apartada' && remaining > 0 && (
          <p className={styles.timer} role="timer" aria-live="off">
            Tus lugares están apartados. Paga antes de <strong>{mmss(remaining)}</strong> o se liberarán.
          </p>
        )}
        {r.state === 'Vencida' && (
          <FormAlert inline>El apartado venció sin pago y los lugares se liberaron. Puedes inscribirte de nuevo si todavía hay cupo.</FormAlert>
        )}
        {r.state === 'PagadaEventoCancelado' && (
          <FormAlert inline>El club canceló este evento. Tu pago se conserva: te contactaremos para trasladar tu inscripción a otro evento equivalente.</FormAlert>
        )}

        <ul className={styles.people} aria-label="Participantes">
          {r.participants.map((p) => (
            <li key={p.id}>
              <span>
                <strong>{p.name}</strong>
                <small>N.º {formatNumber(p.number)}</small>
              </span>
              {p.attendedUtc && <StatusBadge tone="success">Asistió</StatusBadge>}
            </li>
          ))}
        </ul>
        <div className={styles.total}>
          <span>
            {r.quantity} {r.quantity === 1 ? 'persona' : 'personas'}
          </span>
          <strong>{formatMXN(r.total)}</strong>
        </div>
        <div className={styles.actions}>
          <ButtonLink to="/perfil#eventos" variant="secondary">
            Mis eventos
          </ButtonLink>
          <ButtonLink to="/eventos" variant="text">
            Ver más eventos
          </ButtonLink>
        </div>
      </section>

      <div className={styles.side}>
        {r.state === 'Pagada' ? (
          <Passes r={r} />
        ) : canPay ? (
          __CLIP_CHECKOUT_ENABLED__ ? (
            <ClipCheckout key={r.id} tipo="inscripciones-eventos" id={r.id} importe={r.total} versionReserva={r.version} onPaid={onChanged} />
          ) : (
            <section className={styles.card}>
              <p className={styles.muted}><strong>Ambiente de pruebas:</strong> el pago con Clip está desactivado aquí, así que no se cobra nada. Los lugares quedan apartados y se liberan solos al terminar el contador.</p>
            </section>
          )
        ) : null}
      </div>
    </div>
  );
}

/** Un pase QR por participante (lo lee Recepción para registrar la presencia). */
function Passes({ r }: { r: Registration }) {
  const { data, loading, error } = useAsync(() => getRegistrationQr(r.id), [r.id]);
  return (
    <section className={styles.card} aria-labelledby="pases-titulo">
      <h2 id="pases-titulo" className={styles.title}>
        Pases de entrada
      </h2>
      <p className={styles.muted}>Muestra el pase de cada persona en recepción el día del evento.</p>
      {loading ? (
        <p className={styles.muted}>Cargando pases…</p>
      ) : error || !data ? (
        <p className={styles.muted}>No pudimos cargar los pases. Recarga la página para intentar de nuevo.</p>
      ) : (
        <ul className={styles.passes}>
          {data.map((q) => {
            const p = r.participants.find((x) => x.id === q.participanteId);
            return (
              <li key={q.participanteId} className={styles.pass}>
                <QRCodeSVG value={q.qr} size={168} level="M" marginSize={2} title={`Pase de ${p?.name ?? 'participante'}`} />
                <strong>{p?.name ?? 'Participante'}</strong>
                {p?.attendedUtc && <StatusBadge tone="success">Asistencia registrada</StatusBadge>}
              </li>
            );
          })}
        </ul>
      )}
      <p className={styles.muted}>
        ¿Dudas? <Link to="/contacto">Escríbenos</Link>.
      </p>
    </section>
  );
}
