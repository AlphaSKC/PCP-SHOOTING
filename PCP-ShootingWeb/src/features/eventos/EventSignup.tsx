import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { Link, useNavigate } from 'react-router';
import { Button, Checkbox, FormAlert, TextField } from '@/components/ui';
import { IconClose, IconPlus } from '@/components/icons/icons';
import { useAuth } from '@/features/auth/AuthProvider';
import { findBeneficiary, formatNumber, getMyPerson, listMyMinors, type Person } from '@/features/clientes/api';
import { ageOn } from '@/features/reservas/reservasApi';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { toClubInput } from './eventosApi';
import { createRegistration, getEventOperation, type EventOperation } from './inscripcionesApi';
import styles from './EventSignup.module.css';

type Guest = { number: string; name: string };

/**
 * Eventos V1 · inscripción en la ficha del evento: condiciones, participantes por matrícula y apartado del grupo.
 * Adultos por matrícula (yo + otros); menores solo de mi familia. La API valida edades, cupo y duplicados.
 * Al apartar se va a /eventos/inscripcion/{id} para pagar con Clip antes de que venza el apartado.
 */
export function EventSignup({ eventId, slug, fallback }: { eventId: string; slug: string; /** Lo que se muestra si el evento es solo informativo (sin venta). */ fallback?: ReactNode }) {
  const { user, status } = useAuth();
  const navigate = useNavigate();
  const [reload, setReload] = useState(0);
  const op = useAsync(() => getEventOperation(eventId), [eventId, reload]);
  const logged = Boolean(user);

  if (op.loading && !op.data) return null;
  if (op.error || !op.data) return <>{fallback}</>; // Informativo (404) o error: la ficha sigue mostrando contacto.
  const o = op.data;
  const finished = new Date(o.startUtc).getTime() <= Date.now();

  return (
    <section className={styles.box} aria-labelledby="inscripcion-titulo">
      <div className={styles.head}>
        <h2 id="inscripcion-titulo" className={styles.title}>
          Inscripción
        </h2>
        <span className={styles.price}>
          {formatMXN(o.price)} <small>por persona</small>
        </span>
      </div>
      <dl className={styles.facts}>
        <div>
          <dt>Lugares disponibles</dt>
          <dd>{o.cancelled ? '—' : `${o.available} de ${o.capacity}`}</dd>
        </div>
        <div>
          <dt>Edad mínima</dt>
          <dd>{o.minAge} años</dd>
        </div>
        <div>
          <dt>Menores</dt>
          <dd>{o.acceptsMinors ? 'Sí, con su tutor' : 'Solo mayores de edad'}</dd>
        </div>
        <div>
          <dt>Máximo por inscripción</dt>
          <dd>
            {o.groupLimit} {o.groupLimit === 1 ? 'persona' : 'personas'}
          </dd>
        </div>
      </dl>

      {o.cancelled ? (
        <FormAlert inline>Este evento se canceló. Si ya habías pagado, el club te contactará para trasladar tu lugar a otro evento.</FormAlert>
      ) : finished ? (
        <p className={styles.muted}>Las inscripciones de este evento ya cerraron.</p>
      ) : !o.open ? (
        <p className={styles.muted}>Las inscripciones en línea están cerradas por ahora. Escríbenos para más información.</p>
      ) : o.available <= 0 ? (
        <p className={styles.muted}>
          <strong>Cupo lleno.</strong> Si se libera algún lugar aparecerá aquí.
        </p>
      ) : status === 'loading' ? null : !logged ? (
        <p className={styles.login}>
          Para inscribirte necesitas una cuenta. <Link to={`/login?next=/eventos/${slug}`}>Inicia sesión</Link> o <Link to="/registro">crea tu cuenta</Link>.
        </p>
      ) : (
        <SignupForm o={o} onStale={() => setReload((n) => n + 1)} onDone={(id) => navigate(`/eventos/inscripcion/${id}`)} />
      )}
    </section>
  );
}

function SignupForm({ o, onStale, onDone }: { o: EventOperation; onStale: () => void; onDone: (id: string) => void }) {
  const me = useAsync(() => getMyPerson(), []);
  const minorsQ = useAsync(() => (o.acceptsMinors ? listMyMinors() : Promise.resolve([] as Person[])), [o.acceptsMinors]);
  const [includeMe, setIncludeMe] = useState(true);
  const [minorIds, setMinorIds] = useState<string[]>([]);
  const [guests, setGuests] = useState<Guest[]>([]);
  const [guestNumber, setGuestNumber] = useState('');
  const [checking, setChecking] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  // Mismo idOperacion mientras el grupo no cambie: un reintento conserva el mismo apartado.
  const opRef = useRef<{ sig: string; id: string } | null>(null);

  const eventDay = toClubInput(o.startUtc).slice(0, 10);
  const person = me.data ?? null;
  const minors = (minorsQ.data ?? []).filter((m) => m.active);
  const tooYoung = (birth: string | null) => Boolean(birth && ageOn(birth, eventDay) < o.minAge);
  const meBlocked = !person ? 'Para inscribirte, primero guarda tu fecha de nacimiento en tu perfil.' : tooYoung(person.birth) ? `La edad mínima es ${o.minAge} años.` : null;

  const numbers = useMemo(() => {
    const out: string[] = [];
    if (includeMe && person && !meBlocked) out.push(person.number);
    for (const m of minors) if (minorIds.includes(m.id)) out.push(m.number);
    for (const g of guests) out.push(g.number);
    return out;
  }, [includeMe, person, meBlocked, minors, minorIds, guests]);
  const max = Math.min(o.groupLimit, o.available);
  const total = Math.round(o.price * numbers.length * 100) / 100;

  useEffect(() => setError(null), [numbers.length]);

  async function addGuest() {
    const n = guestNumber.replace(/\D/g, '');
    if (!/^\d{9}$/.test(n)) return setError('La matrícula tiene 9 dígitos.');
    if (numbers.includes(n)) return setError('Esa matrícula ya está en el grupo.');
    if (numbers.length >= max) return setError(`Máximo ${max} ${max === 1 ? 'persona' : 'personas'} en esta inscripción.`);
    setChecking(true);
    setError(null);
    try {
      const found = await findBeneficiary(n);
      if (!found) return setError('No encontramos una persona activa con esa matrícula.');
      if (found.kind === 'Menor') return setError('Los menores solo se inscriben desde la cuenta de su tutor.');
      setGuests((g) => [...g, { number: found.number, name: found.name }]);
      setGuestNumber('');
    } catch (e) {
      setError(e instanceof ApiError ? e.message : 'No pudimos buscar la matrícula.');
    } finally {
      setChecking(false);
    }
  }

  async function submit() {
    if (numbers.length === 0) return setError('Elige al menos una persona.');
    if (numbers.length > max) return setError(`Máximo ${max} ${max === 1 ? 'persona' : 'personas'} en esta inscripción.`);
    const sig = [o.version, total, ...numbers].join('|');
    if (opRef.current?.sig !== sig) opRef.current = { sig, id: crypto.randomUUID() };
    setBusy(true);
    setError(null);
    try {
      const r = await createRegistration(o.eventId, { operationId: opRef.current.id, eventVersion: o.version, expectedTotal: total, numbers });
      onDone(r.id);
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        opRef.current = null;
        onStale();
      }
      setError(e instanceof ApiError ? e.message : 'No pudimos apartar tus lugares. Revisa tu conexión e intenta de nuevo: no se duplicará.');
    } finally {
      setBusy(false);
    }
  }

  if (me.loading || minorsQ.loading) return <p className={styles.muted}>Cargando tus datos…</p>;
  if (me.data === undefined && !me.loading && !me.error) {
    return <p className={styles.muted}>Inscripción: pendiente (la API todavía no tiene la matrícula de clientes).</p>;
  }

  return (
    <div className={styles.form}>
      {error && <FormAlert>{error}</FormAlert>}
      <fieldset className={styles.group}>
        <legend>¿Quiénes van?</legend>
        {person ? (
          <Checkbox
            label={`Yo · ${person.name} (N.º ${formatNumber(person.number)})`}
            checked={includeMe && !meBlocked}
            disabled={Boolean(meBlocked)}
            onChange={(e) => setIncludeMe(e.target.checked)}
          />
        ) : null}
        {meBlocked && (
          <p className={styles.hint}>
            {meBlocked} {!person && <Link to="/perfil#familia">Ir a mi perfil</Link>}
          </p>
        )}
        {o.acceptsMinors &&
          minors.map((m) => {
            const young = tooYoung(m.birth);
            return (
              <Checkbox
                key={m.id}
                label={`${m.name} (menor · N.º ${formatNumber(m.number)})${young ? ` · no cumple la edad mínima` : ''}`}
                checked={minorIds.includes(m.id)}
                disabled={young}
                onChange={(e) => setMinorIds((ids) => (e.target.checked ? [...ids, m.id] : ids.filter((x) => x !== m.id)))}
              />
            );
          })}
        {guests.map((g) => (
          <div key={g.number} className={styles.guest}>
            <span>
              {g.name} · N.º {formatNumber(g.number)}
            </span>
            <button type="button" className={styles.remove} aria-label={`Quitar a ${g.name}`} onClick={() => setGuests((list) => list.filter((x) => x.number !== g.number))}>
              <IconClose size={16} />
            </button>
          </div>
        ))}
        <div className={styles.addRow}>
          <TextField
            label="Agregar otro adulto por su matrícula"
            hint="Cada adulto debe tener cuenta en PCP Shooting. Su matrícula está en su perfil."
            inputMode="numeric"
            maxLength={11}
            placeholder="000 000 000"
            value={guestNumber}
            onChange={(e) => setGuestNumber(e.target.value)}
          />
          <Button variant="secondary" iconStart={<IconPlus size={16} />} loading={checking} onClick={() => void addGuest()}>
            Agregar
          </Button>
        </div>
      </fieldset>

      <div className={styles.summary}>
        <span>
          {numbers.length} {numbers.length === 1 ? 'persona' : 'personas'} × {formatMXN(o.price)}
        </span>
        <strong>{formatMXN(total)}</strong>
      </div>
      <Button size="lg" fullWidth loading={busy} disabled={numbers.length === 0} onClick={() => void submit()}>
        Apartar {numbers.length > 1 ? `${numbers.length} lugares` : 'mi lugar'}
      </Button>
      <p className={styles.hint}>
        Apartamos tus lugares {o.holdMinutes} {o.holdMinutes === 1 ? 'minuto' : 'minutos'} para que pagues con tarjeta. Sin cancelaciones ni reembolsos.
      </p>
    </div>
  );
}

/** Enlace corto para la tarjeta de la lista (cuando la venta está abierta). */
export function SignupBadge({ o }: { o: EventOperation }) {
  if (o.cancelled) return <span className={styles.badgeOff}>Cancelado</span>;
  if (!o.open || o.available <= 0) return <span className={styles.badgeOff}>{o.available <= 0 ? 'Cupo lleno' : 'Inscripciones cerradas'}</span>;
  return <span className={styles.badgeOn}>Inscripción abierta · {formatMXN(o.price)}</span>;
}

