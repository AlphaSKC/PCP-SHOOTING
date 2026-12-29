import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { Button, ButtonLink, Checkbox, ChoiceCard, EmptyState, FormAlert, LineMap, PageHero, QuantityStepper, StepBar, TextField, type ShootingLine } from '@/components/ui';
import { IconFile } from '@/components/icons/icons';
import { useAuth } from '@/features/auth/AuthProvider';
import { BeneficiaryPicker, lockedName, type SelfPerson } from '@/features/reservas/components/BeneficiaryPicker';
import { ReservationSummary } from '@/features/reservas/components/ReservationSummary';
import { ExtrasPicker } from '@/features/reservas/components/ExtrasPicker';
import { defaultExtras, extraFromApi, extrasCost, normalizeExtras, stockProblem, takenByOthers, type ExtraPick, type ExtraStock, type PackageExtra } from '@/features/reservas/extrasApi';
import { getMyPerson, listMyMinors, saveMyBirth, type Person } from '@/features/clientes/api';
import { DayPicker, TimePicker } from '@/features/reservas/components/SlotPickers';
import { WizardActions } from '@/features/reservas/components/WizardActions';
import { ScrollHint } from '@/features/reservas/components/ScrollHint';
import { tr, useLang } from '@/features/idioma/useLang';
import { peopleLabel, shortDay } from '@/features/reservas/format';
import {
  ADULT_AGE,
  MAX_PEOPLE_API,
  ageOn,
  allAssigned,
  assignBeneficiaries,
  clubTime,
  createHold,
  releaseHold,
  releaseReservation,
  createReservation,
  getApiPackages,
  getApiReservation,
  getBookableDays,
  laneNumbersOf,
  markdownItems,
  msUntil,
  DUPLICATE_BENEFICIARY,
  duplicateBeneficiaryIndex,
  numbersTakenByOthers,
  participantFieldErrors,
  participantProblem,
  qtyOf,
  getAvailability,
  slotExtraStock,
  totalPackages,
  type ApiDay,
  type ApiHold,
  type ApiPackage,
  type ApiReservation,
  type ApiSlot,
  type LaneState,
  type Participant,
} from '@/features/reservas/reservasApi';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { confirmDialog } from '@/lib/confirm';
import { club } from '@/app/navigation';
import { getActiveWaiver, type ActiveDoc } from '@/features/responsivas/api';
import { toast } from '@/lib/toast';
import { formatMXN } from '@/lib/format';
import { LoadingScreen } from '@/pages/LoadingScreen';
import styles from './ReservarPage.module.css';

const STEPS = ['Actividad', 'Fecha y líneas', 'Participantes', 'Pago'];
const KEY = 'pcp.reserva.api';

type Draft = {
  step: number;
  packageId: string | null;
  people: number;
  date: string | null;
  time: string | null;
  /** Líneas elegidas: id → número (la API solo devuelve ids en la reserva). */
  lanes: { id: string; numero: number }[];
  holdOp: string | null;
  hold: ApiHold | null;
  participants: Participant[];
  reservationOp: string | null;
  reservation: ApiReservation | null;
  /** F32.3.2: idOperacion de la asignación de beneficiarios (se conserva en reintentos). */
  assignOp?: string | null;
  /** F36 · extras elegidos en el paso 1 (uno por persona, en orden); pasan a cada participante al apartar (cliente, 28 dic). */
  extrasPlan?: ExtraPick[][];
};

const EMPTY: Draft = { step: 0, packageId: null, people: 1, date: null, time: null, lanes: [], holdOp: null, hold: null, participants: [], reservationOp: null, reservation: null };

/**
 * El avance NO se guarda (pedido de Thiago, 15 dic): al recargar o salir de /reservar se empieza de cero.
 * Se borra lo que hubieran guardado versiones anteriores. Un apartado abandonado se libera solo al vencer.
 */
function loadDraft(): Draft {
  try {
    sessionStorage.removeItem(KEY);
  } catch {
    /* sin almacenamiento */
  }
  return EMPTY;
}

const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);
const priceOf = (p?: ApiPackage) => p?.precioPorPersona ?? null;

/** Segundos restantes hasta `iso` (se actualiza cada segundo). */
function useCountdown(iso: string | null) {
  const [ms, setMs] = useState(() => (iso ? msUntil(iso) : 0));
  useEffect(() => {
    if (!iso) return;
    setMs(msUntil(iso));
    const t = window.setInterval(() => setMs(msUntil(iso)), 1000);
    return () => window.clearInterval(t);
  }, [iso]);
  return iso ? Math.max(0, Math.floor(ms / 1000)) : 0;
}

/** Texto de cada línea no disponible según la API (el motivo de un bloqueo es privado: se muestra "Bloqueada"). */
const LANE_LABEL: Record<LaneState, string | undefined> = {
  Libre: undefined,
  Inactiva: 'Inactiva',
  Bloqueada: 'Bloqueada',
  Apartada: 'Ocupada',
  FueraDeAnticipacion: 'No disp.',
};

/**
 * Motivo de un turno no disponible, según el estado de sus líneas (API):
 * fuera de anticipación → "No disponible"; menos líneas libres que personas → "Solo N libres";
 * sin líneas por apartados → "Lleno"; por bloqueo → "Bloqueado".
 */
function slotReason(h: ApiSlot, people: number): string {
  const states = h.lineas.map((l) => l.estado);
  if (states.length > 0 && states.every((e) => e === 'FueraDeAnticipacion' || e === 'Inactiva')) return 'No disponible';
  if (h.lineasLibres > 0 && h.lineasLibres < people) return `Solo ${h.lineasLibres} ${h.lineasLibres === 1 ? 'libre' : 'libres'}`;
  if (states.includes('Apartada')) return 'Lleno';
  if (states.includes('Bloqueada')) return 'Bloqueado';
  return 'No disponible';
}

const mmss = (s: number) => `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;

/** Reservación conectada a la API (paquetes, disponibilidad, apartado y reserva con participantes). */
export default function ReservarApiPage() {
  const navigate = useNavigate();
  const { user, status: authStatus } = useAuth();
  const [d, setD] = useState<Draft>(loadDraft);
  const packages = useAsync(getApiPackages, []);
  // Enlace desde Nosotros/Inicio (`/reservar?paquete=<id>`): llega con ese paquete elegido en el paso 1.
  const [params] = useSearchParams();
  const wanted = params.get('paquete');
  useEffect(() => {
    if (!wanted || !packages.data?.some((p) => p.id === wanted)) return;
    setD((s) => (s.step === 0 && !s.packageId ? { ...s, packageId: wanted } : s));
  }, [wanted, packages.data]);

  const update = useCallback((c: Partial<Draft>) => setD((s) => ({ ...s, ...c })), []);
  const goTo = useCallback((step: number) => {
    setD((s) => ({ ...s, step }));
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }, []);
  const restart = useCallback(() => {
    setD((s) => ({ ...EMPTY, packageId: s.packageId, people: s.people }));
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }, []);

  const pkg = packages.data?.find((p) => p.id === d.packageId);
  const price = priceOf(pkg);
  // F32.3.3: desde el paso de participantes el total cuenta paquetes (una persona puede llevar varios).
  const units = d.step >= 2 && d.participants.length ? totalPackages(d.participants) : d.people;
  // F36: extras activos del paquete (vacío = sin extras). Estimado: una vez por persona; el total real lo da la API.
  const extras: PackageExtra[] = useMemo(() => (pkg?.extras ?? []).map(extraFromApi).filter((e) => e.active), [pkg]);
  // Extras del paso 1 (uno por persona); desde el paso 3 mandan los de cada participante.
  const planFor = useCallback((i: number) => d.extrasPlan?.[i] ?? defaultExtras(extras, 1), [d.extrasPlan, extras]);
  const extrasTotal =
    d.step >= 2 && d.participants.length
      ? d.participants.reduce((s, p) => s + extrasCost(extras, p.extras), 0)
      : Array.from({ length: d.people }, (_, i) => extrasCost(extras, planFor(i))).reduce((a, b) => a + b, 0);
  const total = (price ?? 0) * units + extrasTotal;
  const laneNumbers = d.lanes.map((l) => l.numero);

  const summary = [pkg?.nombre, peopleLabel(d.people, true), units !== d.people && `${units} paquetes`, d.date && shortDay(d.date), d.time].filter(Boolean).join(' · ');
  const summaryData = { packageName: pkg?.nombre, people: d.people, date: d.date, time: d.time, lines: laneNumbers, total, totalText: price == null && pkg ? 'Pendiente' : undefined };

  let body;
  if (packages.loading && !packages.data) body = <LoadingScreen />;
  else if (packages.error)
    body = <EmptyState title="No pudimos cargar las actividades" description="Revisa tu conexión e intenta de nuevo." action={<Button onClick={() => window.location.reload()}>Reintentar</Button>} />;
  else if (!packages.data?.length)
    body = <EmptyState title="Aún no hay actividades disponibles" description="Pronto podrás reservar en línea. Mientras tanto, contáctanos por WhatsApp." action={<ButtonLink to="/contacto">Contactar</ButtonLink>} />;
  else if (d.step === 0) body = <StepActivity packages={packages.data} d={d} update={update} onNext={() => goTo(1)} summary={summary} total={total} extras={extras} planFor={planFor} />;
  else if (d.step === 1)
    body = (
      <StepSchedule
        d={d}
        update={update}
        summary={summary}
        total={total}
        loggedIn={Boolean(user)}
        authLoading={authStatus === 'loading'}
        onBack={() => goTo(0)}
        onLogin={() => navigate('/login?next=/reservar')}
        onHeld={(hold) => {
          const prev = d.participants;
          // F04: la API confirma número y nombre de cada línea apartada.
          const lanes = hold.lineasDetalle?.length
            ? hold.lineasDetalle.map((l) => ({ id: l.lineaId, numero: l.numeroLinea }))
            : d.lanes;
          const base = lanes.map((l, i) => prev[i] ? { ...prev[i]!, laneId: l.id } : { laneId: l.id, name: i === 0 ? user?.name ?? '' : '', birth: '', tutorName: '', tutorBirth: '' });
          // F36: cada persona empieza con la opción por defecto de cada grupo (p. ej. rifle de cerrojo).
          // Si aún no tenían extras, se usan los elegidos en el paso 1 para esa persona.
          const participants = base.map((p, i) =>
            extras.length ? { ...p, extras: normalizeExtras(extras, p.extras ?? d.extrasPlan?.[i] ?? defaultExtras(extras, qtyOf(p)), qtyOf(p)) } : { ...p, extras: undefined },
          );
          update({ hold, lanes, participants, reservationOp: null, reservation: null, step: 2 });
          window.scrollTo({ top: 0, behavior: 'smooth' });
        }}
      />
    );
  else if (d.step === 2 && d.hold)
    body = (
      <StepParticipants
        d={d}
        update={update}
        summary={summary}
        total={total}
        extras={extras}
        onExpired={restart}
        onBack={() => goTo(1)}
        onReleased={() => {
          // B07: líneas liberadas → de vuelta a elegir horario y líneas (se conservan paquete, personas y fecha).
          update({ hold: null, holdOp: null, lanes: [], time: null, participants: [], reservation: null, reservationOp: null, assignOp: null, step: 1 });
          window.scrollTo({ top: 0, behavior: 'smooth' });
        }}
        onReserved={(reservation) => {
          if (__CLIP_CHECKOUT_ENABLED__) {
            try { sessionStorage.removeItem(KEY); } catch { /* Continuar aunque el almacenamiento esté bloqueado. */ }
            window.location.replace(`/reservar/confirmacion/${reservation.id}`);
            return;
          }
          update({ reservation, step: 3 });
          window.scrollTo({ top: 0, behavior: 'smooth' });
        }}
      />
    );
  else if (d.step === 3 && d.reservation)
    body = (
      <StepPayment
        reservation={d.reservation}
        laneNumbers={laneNumbersOf(d.reservation).length ? laneNumbersOf(d.reservation) : laneNumbers}
        onDone={() => {
          const id = d.reservation!.id;
          setD(EMPTY);
          navigate(`/reservar/confirmacion/${id}`, { replace: true });
        }}
      />
    );
  else body = <StepActivity packages={packages.data} d={{ ...d, step: 0 }} update={update} onNext={() => goTo(1)} summary={summary} total={total} extras={extras} planFor={planFor} />;

  return (
    <>
      <title>Reservar línea de tiro · PCP Shooting</title>
      <meta name="description" content="Reserva tu línea de tiro en PCP Shooting: elige actividad, fecha, horario y tus líneas de tiro." />
      <PageHero
        compact
        eyebrow="Reservas en línea"
        title="Reserva tu línea de tiro"
        lead="15 líneas de tiro · una persona por línea · Martes a domingo"
        hideLeadOnMobile
        aside={<StepBar steps={STEPS} current={Math.min(d.step, 3)} />}
      />
      <div className={`container ${styles.layout}`}>
        <div className={styles.main}>{body}</div>
        <aside className={styles.aside}>
          <ReservationSummary data={summaryData} showMemberNote={!user?.membership} />
        </aside>
      </div>
    </>
  );
}

/* ---------------- Paso 1: actividad y personas ---------------- */

function StepActivity({
  packages,
  d,
  update,
  onNext,
  summary,
  total,
  extras,
  planFor,
}: {
  packages: ApiPackage[];
  d: Draft;
  update: (c: Partial<Draft>) => void;
  onNext: () => void;
  summary: string;
  total: number;
  extras: PackageExtra[];
  planFor: (i: number) => ExtraPick[];
}) {
  const lang = useLang();
  const [error, setError] = useState<string | null>(null);
  const selected = packages.find((p) => p.id === d.packageId);
  // Personas y extras quedan debajo de la lista de paquetes: en celular se avisa con una flecha y, si no los vio,
  // el primer «Continuar» baja hasta ellos en lugar de avanzar (cliente, 28 dic).
  const optionsRef = useRef<HTMLDivElement>(null);
  const extrasRef = useRef<HTMLDivElement>(null);
  const [seenOptions, setSeenOptions] = useState(false);
  const hasExtras = Boolean(selected) && extras.length > 0;

  const next = () => {
    if (!selected) return setError('Elige una actividad para continuar.');
    setError(null);
    if (hasExtras && !seenOptions) {
      setSeenOptions(true);
      const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
      optionsRef.current?.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth', block: 'start' });
      return;
    }
    onNext();
  };

  return (
    <section className={styles.step} aria-labelledby="paso-1">
      <div className={styles.stepHead}>
        <h2 id="paso-1" className={styles.stepTitle}>
          1. Elige tu actividad
        </h2>
        <p className={styles.stepLead}>Se paga por persona. Cada persona usa su propia línea de tiro.</p>
      </div>
      {error && <FormAlert>{error}</FormAlert>}
      <div role="radiogroup" aria-labelledby="paso-1" className={styles.packages}>
        {packages.map((p) => {
          const items = markdownItems(p.incluyeMarkdown);
          return (
            <ChoiceCard
              key={p.id}
              selected={p.id === d.packageId}
              onSelect={() => update({ packageId: p.id, date: null, time: null, lanes: [], hold: null, holdOp: null, extrasPlan: [], participants: [] })}
              title={p.nombre}
              description={p.descripcion ?? undefined}
              meta={`${items.slice(0, 3).join(' · ')}${items.length ? ' · ' : ''}${p.precioPorPersona != null ? `${formatMXN(p.precioPorPersona).replace(' MXN', '')} por persona` : 'Precio pendiente'}`}
            />
          );
        })}
      </div>
      <div ref={optionsRef} className={styles.options}>
        <div className={styles.people}>
          <span className={styles.legend}>Personas</span>
          <QuantityStepper
            label="personas"
            value={d.people}
            min={1}
            max={MAX_PEOPLE_API}
            onChange={(people) => update({ people, lanes: [], time: null, hold: null, holdOp: null, extrasPlan: (d.extrasPlan ?? []).slice(0, people), participants: [] })}
          />
        </div>
      </div>
      {/* F36: extras junto al paquete para que el total los sume desde el principio (cliente, 28 dic). */}
      {selected && extras.length > 0 && (
        <div ref={extrasRef} className={styles.options}>
          {Array.from({ length: d.people }, (_, i) => (
            <ExtrasPicker
              key={i}
              extras={extras}
              value={planFor(i)}
              who={d.people === 1 ? 'tu actividad' : `la persona ${i + 1}`}
              onChange={(next) => {
                const plan = Array.from({ length: d.people }, (_, j) => (j === i ? next : planFor(j)));
                // Si ya había participantes (se regresó desde el paso 3), su persona toma el cambio.
                update({ extrasPlan: plan, participants: d.participants.map((x, j) => (j === i ? { ...x, extras: normalizeExtras(extras, next, qtyOf(x)) } : x)) });
              }}
            />
          ))}
        </div>
      )}
      <ScrollHint target={extrasRef} active={hasExtras && !seenOptions} label="Desliza para ver personas y extras" onSeen={() => setSeenOptions(true)} />
      <WizardActions summary={summary} total={total} primary={<Button size="lg" onClick={next} className="notranslate" translate="no">{tr('Continuar: fecha y líneas', lang)}</Button>} />
    </section>
  );
}

/* ---------------- Paso 2: fecha, hora y líneas → apartado ---------------- */

function StepSchedule(props: {
  d: Draft;
  update: (c: Partial<Draft>) => void;
  summary: string;
  total: number;
  loggedIn: boolean;
  authLoading: boolean;
  onBack: () => void;
  onLogin: () => void;
  onHeld: (hold: ApiHold) => void;
}) {
  const { d, update, summary, total, loggedIn, authLoading, onBack, onLogin, onHeld } = props;
  const lang = useLang();
  const [error, setError] = useState<string | null>(null);
  const [holding, setHolding] = useState(false);
  const [refresh, setRefresh] = useState(0);
  const days = useAsync(d.packageId ? () => getBookableDays(d.packageId!, d.people) : null, [d.packageId, d.people, refresh]);

  const day: ApiDay | undefined = days.data?.find((x) => x.fecha === d.date);
  const slot = day?.horarios.find((h) => h.hora.slice(0, 5) === d.time);
  const linesRef = useRef<HTMLDivElement>(null);

  // Si el día u horario guardado ya no existe, se descarta.
  useEffect(() => {
    if (!days.data) return;
    if (d.date && !day) update({ date: null, time: null, lanes: [] });
    else if (day && d.time && !slot) update({ time: null, lanes: [] });
  }, [days.data, day, slot, d.date, d.time, update]);

  const pickerDays = useMemo(
    () =>
      (days.data ?? []).map((x) => ({
        date: x.fecha,
        slots: x.horarios.map((h) => ({ time: h.hora.slice(0, 5), full: !h.disponible, label: h.disponible ? undefined : slotReason(h, d.people) })),
      })),
    [days.data, d.people],
  );

  const lineList: ShootingLine[] = (slot?.lineas ?? []).map((l) => ({
    number: l.numero,
    status: l.disponible ? 'available' : 'occupied',
    label: LANE_LABEL[l.estado],
  }));
  const chosen = d.lanes.filter((l) => slot?.lineas.some((x) => x.id === l.id && x.disponible));

  function toggleLane(numero: number) {
    const lane = slot?.lineas.find((l) => l.numero === numero);
    if (!lane || !lane.disponible) return;
    if (chosen.some((l) => l.id === lane.id)) return update({ lanes: chosen.filter((l) => l.id !== lane.id) });
    if (chosen.length >= d.people) return setError(`Ya elegiste ${d.people} ${d.people === 1 ? 'línea' : 'líneas'}. Quita una para cambiarla.`);
    setError(null);
    update({ lanes: [...chosen, { id: lane.id, numero: lane.numero }] });
  }

  async function next() {
    if (!d.date) return setError('Elige un día.');
    if (!d.time) return setError('Elige un horario.');
    if (chosen.length !== d.people) return setError(`Elige ${d.people} ${d.people === 1 ? 'línea' : 'líneas'} (una por persona).`);
    if (!loggedIn) return onLogin();
    setError(null);
    setHolding(true);
    // Mismo id de operación mientras la selección no cambie: un reintento no duplica el apartado.
    const signature = `${d.packageId}|${d.date}|${d.time}|${chosen.map((l) => l.id).sort().join(',')}`;
    const op = d.holdOp && d.holdOp.startsWith(signature + '#') ? d.holdOp.split('#')[1]! : crypto.randomUUID();
    update({ holdOp: `${signature}#${op}` });
    try {
      const hold = await createHold({ operationId: op, packageId: d.packageId!, date: d.date, time: d.time, laneIds: chosen.map((l) => l.id) });
      if (hold.estado !== 'Vigente' || msUntil(hold.venceEnUtc) <= 0) {
        update({ holdOp: null, lanes: [] });
        setRefresh((n) => n + 1);
        return setError('Ese apartado ya venció. Elige de nuevo tus líneas.');
      }
      onHeld(hold);
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        update({ holdOp: null, lanes: [] });
        setRefresh((n) => n + 1);
      }
      setError(errorText(e, 'No pudimos apartar tus líneas. Intenta de nuevo.'));
    } finally {
      setHolding(false);
    }
  }

  if (days.loading && !days.data) return <LoadingScreen />;

  return (
    <section className={styles.step} aria-labelledby="paso-2">
      <h2 id="paso-2" className={styles.stepTitle}>
        2. Fecha, hora y líneas
      </h2>
      {error && <FormAlert>{error}</FormAlert>}
      {days.error && <FormAlert inline>No pudimos consultar la disponibilidad. Intenta de nuevo.</FormAlert>}
      {days.data && pickerDays.length === 0 && (
        <EmptyState title="No hay horarios disponibles" description="Por ahora no hay turnos en los próximos días para esta actividad. Prueba con otra o contáctanos." />
      )}

      {pickerDays.length > 0 && (
        <div className={styles.group}>
          <h3 className={styles.groupTitle}>Día</h3>
          <DayPicker days={pickerDays} value={d.date} onChange={(date) => update({ date, time: null, lanes: [] })} />
        </div>
      )}

      {day && (
        <div className={styles.group}>
          <h3 className={styles.groupTitle}>Hora</h3>
          <TimePicker slots={pickerDays.find((x) => x.date === day.fecha)?.slots ?? []} value={d.time} onChange={(time) => update({ time, lanes: [] })} />
        </div>
      )}

      {slot && (
        <div ref={linesRef} className={styles.group} aria-busy={days.loading}>
          <LineMap
            title={
              lang === 'en'
                ? `Choose ${d.people} ${d.people === 1 ? 'line' : 'lines'} (${chosen.length}/${d.people})`
                : `Elige ${d.people} ${d.people === 1 ? 'línea' : 'líneas'} (${chosen.length}/${d.people})`
            }
            lines={lineList}
            selected={chosen.map((l) => l.numero)}
            onSelect={toggleLane}
          />
        </div>
      )}

      {!loggedIn && !authLoading && slot && (
        <p className={styles.stepLead}>
          Para apartar tus líneas necesitas una cuenta. <Link to="/login?next=/reservar">Inicia sesión</Link> o <Link to="/registro">crea tu cuenta</Link>; al volver eliges de nuevo tu horario.
        </p>
      )}

      <ScrollHint target={linesRef} active={Boolean(slot) && chosen.length < d.people} label={d.people === 1 ? 'Desliza para elegir tu línea' : 'Desliza para elegir tus líneas'} />

      <WizardActions
        summary={summary}
        total={total}
        onBack={onBack}
        primary={
          <Button size="lg" loading={holding} onClick={() => void next()}>
            <span className="notranslate" translate="no">
              {tr(loggedIn ? 'Apartar y continuar' : 'Iniciar sesión para apartar', lang)}
            </span>
          </Button>
        }
      />
    </section>
  );
}

/* ---------------- Paso 3: participantes ---------------- */

function HoldTimer({ iso, onExpired }: { iso: string; onExpired?: () => void }) {
  const left = useCountdown(iso);
  useEffect(() => {
    if (left === 0) onExpired?.();
  }, [left, onExpired]);
  return (
    <FormAlert tone={left > 60 ? 'success' : 'error'} inline>
      {left > 0 ? (
        <>
          Tus líneas están apartadas <strong>{mmss(left)}</strong> min (hasta las {clubTime(iso)}).
        </>
      ) : (
        'El apartado venció y las líneas se liberaron.'
      )}
    </FormAlert>
  );
}

function StepParticipants(props: {
  d: Draft;
  update: (c: Partial<Draft>) => void;
  summary: string;
  total: number;
  extras: PackageExtra[];
  onExpired: () => void;
  onBack: () => void;
  onReleased: () => void;
  onReserved: (r: ApiReservation) => void;
}) {
  const { d, update, summary, total, extras, onExpired, onBack, onReleased, onReserved } = props;
  const { user } = useAuth();
  const lang = useLang();
  const [error, setError] = useState<string | null>(null);
  const [tried, setTried] = useState(false);
  const [accepted, setAccepted] = useState(false);
  // F38: cartas activas (adultos / menores) para explicar qué se firmará después del pago.
  const [waiverDocs, setWaiverDocs] = useState<ActiveDoc | null>(null);
  useEffect(() => {
    void getActiveWaiver().then(setWaiverDocs, () => setWaiverDocs(null));
  }, []);
  const [sending, setSending] = useState(false);
  // F32.3.2: la reserva ya existe pero la asignación de números falló → reintentar o continuar sin asignar.
  const [assignFailed, setAssignFailed] = useState<ApiReservation | null>(null);
  const hold = d.hold!;
  const expired = useCountdown(hold.venceEnUtc) === 0;

  // Matrícula propia y menores (F32.3.1). Si la API no los tiene, no se ofrece elegir beneficiario.
  const [me, setMe] = useState<Person | null | undefined>(undefined);
  const [minors, setMinors] = useState<Person[]>([]);
  useEffect(() => {
    let alive = true;
    void Promise.all([getMyPerson().catch(() => undefined), listMyMinors().catch(() => null)]).then(([person, list]) => {
      if (!alive) return;
      setMe(person ?? null);
      setMinors((list ?? []).filter((m) => m.active));
      // El primer participante suele ser el titular: se preselecciona «Yo» si aún no eligió.
      const first = d.participants[0];
      if (person && first && !first.beneficiary) {
        update({
          participants: d.participants.map((p, j) =>
            j === 0 ? { ...p, beneficiary: { mode: 'self', number: person.number }, name: user?.name ?? person.name, birth: person.birth ?? p.birth } : p,
          ),
        });
      }
    });
    return () => {
      alive = false;
    };
    // Solo al entrar al paso.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);
  const pickerOn = me !== undefined && me !== null;
  const self: SelfPerson | null = me ? { number: me.number, name: user?.name ?? me.name, birth: me.birth } : null;

  // F36: al cambiar los paquetes de una persona, sus extras se ajustan (el grupo suma N, nada pasa de N).
  const setP = (i: number, patch: Partial<Participant>) =>
    update({
      participants: d.participants.map((p, j) => {
        if (j !== i) return p;
        const next = { ...p, ...patch };
        return extras.length && patch.quantity !== undefined ? { ...next, extras: normalizeExtras(extras, next.extras, qtyOf(next)) } : next;
      }),
    });

  // F36: disponibles por extra en el turno apartado (null = la API no informa tope).
  const [stock, setStock] = useState<ExtraStock | null>(null);
  useEffect(() => {
    if (!extras.length || !d.packageId) return;
    let alive = true;
    getAvailability(d.packageId, hold.fecha, d.people).then(
      (day) => alive && setStock(slotExtraStock(day.horarios.find((h) => h.hora.slice(0, 5) === hold.hora.slice(0, 5)))),
      () => undefined,
    );
    return () => {
      alive = false;
    };
  }, [extras.length, d.packageId, d.people, hold.fecha, hold.hora]);
  const laneOf = (laneId: string) => d.lanes.find((l) => l.id === laneId)?.numero;

  /** Asigna los números (lote completo) y devuelve la reserva recargada con el total vigente. */
  async function assign(r: ApiReservation): Promise<ApiReservation> {
    const op = d.assignOp ?? crypto.randomUUID();
    update({ assignOp: op });
    const version = r.versionBeneficiarios ?? (await getApiReservation(r.id)).versionBeneficiarios;
    if (!version) throw new Error('La reserva no trae versión de beneficiarios.');
    await assignBeneficiaries(r.id, {
      operationId: op,
      version,
      assignments: d.participants.map((p) => ({ laneId: p.laneId, number: p.beneficiary!.number!, quantity: qtyOf(p) })),
    });
    return getApiReservation(r.id);
  }

  async function retryAssign(r: ApiReservation) {
    setSending(true);
    setError(null);
    try {
      const fresh = await assign(r);
      setAssignFailed(null);
      onReserved(fresh);
    } catch (e) {
      if (e instanceof ApiError && e.status !== 0) update({ assignOp: null });
      setError(errorText(e, 'No pudimos asignar los números de cliente.'));
    } finally {
      setSending(false);
    }
  }

  /** B07: libera las líneas antes de pagar (si la reserva ya se creó, se libera la reserva y su apartado). */
  const [releasing, setReleasing] = useState(false);
  async function release() {
    const ok = await confirmDialog({
      title: '¿Liberar tus líneas?',
      message: 'Las líneas quedan disponibles para otras personas y vuelves a elegir horario. No se ha hecho ningún cobro.',
      confirmLabel: 'Liberar líneas',
      cancelLabel: 'Conservarlas',
      tone: 'danger',
    });
    if (!ok) return;
    setReleasing(true);
    try {
      if (assignFailed) await releaseReservation(assignFailed.id);
      else await releaseHold(hold.id);
      toast.success('Liberaste tus líneas. Elige otro horario cuando quieras.');
      onReleased();
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) toast.error('Liberar líneas todavía no está disponible en el servidor (pendiente). Las líneas se liberan solas al terminar el contador.');
      else if (e instanceof ApiError && e.status === 409) {
        toast.error(errorText(e, 'Tu apartado ya no estaba vigente.'));
        onReleased();
      } else toast.error(errorText(e, 'No pudimos liberar tus líneas.'));
    } finally {
      setReleasing(false);
    }
  }

  /** Aviso visible aunque el usuario esté abajo: alerta + baja al bloque con el problema y enfoca el primer campo en rojo. */
  function showProblem(message: string, targetId: string) {
    setError(null);
    toast.error(message);
    const el = document.getElementById(targetId);
    if (!el) return;
    const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    el.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth', block: 'center' });
    window.setTimeout(() => (el.querySelector<HTMLElement>('[aria-invalid="true"]') ?? el.querySelector<HTMLElement>('input, button'))?.focus({ preventScroll: true }), reduce ? 0 : 400);
  }

  async function submit() {
    setTried(true);
    const incomplete = d.participants.map((p, i) => participantProblem(p, hold.fecha, i)).filter((x): x is string => Boolean(x));
    if (incomplete.length) {
      const first = d.participants.findIndex((p, i) => participantProblem(p, hold.fecha, i));
      return showProblem(
        incomplete.length === 1 ? incomplete[0]! : `Faltan datos de ${incomplete.length} participantes. Completa los campos marcados en rojo para continuar al pago.`,
        `participante-${first}`,
      );
    }
    const dup = duplicateBeneficiaryIndex(d.participants);
    if (dup >= 0) return showProblem(`Participante ${dup + 1}: ${DUPLICATE_BENEFICIARY}`, `participante-${dup}`);
    for (const [i, p] of d.participants.entries()) {
      if (p.beneficiary?.mode === 'other' && !p.beneficiary.number) return showProblem(`Participante ${i + 1}: busca su número de cliente o elige «Sin número de cliente».`, `participante-${i}`);
    }
    const noStock = stockProblem(extras, d.participants.map((p) => p.extras), stock);
    if (noStock) return showProblem(noStock, 'participante-0');
    if (!accepted) return showProblem('Confirma que conoces el reglamento del campo.', 'reglamento-casilla');
    setError(null);
    setSending(true);
    const op = d.reservationOp ?? crypto.randomUUID();
    update({ reservationOp: op });
    let created: ApiReservation | null = null;
    try {
      created = await createReservation({ operationId: op, holdId: hold.id, participants: d.participants, acceptedRules: accepted });
      if (created.estado !== 'PendientePago') return setError('El apartado ya venció. Vuelve a elegir tus líneas.');
      // El titular reservó para sí sin fecha en su perfil: se guarda para no volver a pedirla (sin frenar la reserva).
      const mine = d.participants.find((x) => x.beneficiary?.mode === 'self' && x.birth);
      if (me && !me.birth && mine) {
        try {
          setMe(await saveMyBirth({ operationId: crypto.randomUUID(), version: me.version, birth: mine.birth }));
        } catch {
          /* No es requisito de la reserva: si falla, se vuelve a pedir la próxima vez. */
        }
      }
      // F32.3.2: con todos los números, se asignan ANTES de ir al pago (después ya no se puede).
      onReserved(pickerOn && allAssigned(d.participants) ? await assign(created) : created);
    } catch (e) {
      if (created) {
        // La reserva quedó creada: no se crea otra. Reintentar la asignación o continuar sin números.
        if (e instanceof ApiError && e.status !== 0) update({ assignOp: null });
        setAssignFailed(created);
        setError(errorText(e, 'Tu reserva quedó registrada, pero no pudimos asignar los números de cliente.'));
      } else {
        if (e instanceof ApiError && e.status === 409) update({ reservationOp: null });
        setError(errorText(e, 'No pudimos registrar tu reserva. Intenta de nuevo.'));
      }
    } finally {
      setSending(false);
    }
  }

  return (
    <section className={styles.step} aria-labelledby="paso-3">
      <h2 id="paso-3" className={styles.stepTitle}>
        3. Participantes
      </h2>
      <HoldTimer iso={hold.venceEnUtc} />
      {expired ? (
        <div>
          <Button size="lg" onClick={onExpired}>
            Elegir de nuevo
          </Button>
        </div>
      ) : (
        <>
          <p className={styles.stepLead}>
            Una persona por línea. Edad mínima 9 años; los menores de {ADULT_AGE} necesitan los datos de su tutor (adulto).
            {pickerOn && ' Elige para quién es cada paquete: cada uno suma a la tarjeta de esa persona. Una persona puede llevar varios paquetes en su línea.'}
          </p>
          {pickerOn && !allAssigned(d.participants) && d.participants.some((p) => p.beneficiary && p.beneficiary.mode !== 'none') && (
            <p className={styles.stepLead}>
              Para registrar los paquetes en las tarjetas, <strong>todos</strong> los participantes deben tener número de cliente. Si alguno queda «Sin número», la reserva se hace sin asignar.
            </p>
          )}
          {error && <FormAlert>{error}</FormAlert>}
          <div className={styles.inlineActions}>
            <Button variant="secondary" loading={releasing} disabled={sending} onClick={() => void release()}>
              Liberar mis líneas
            </Button>
          </div>
          {assignFailed && (
            <div className={styles.inlineActions}>
              <Button loading={sending} onClick={() => void retryAssign(assignFailed)}>
                Reintentar asignación
              </Button>
              <Button variant="secondary" disabled={sending} onClick={() => onReserved(assignFailed)}>
                Continuar sin números (sin sellos)
              </Button>
            </div>
          )}
          {d.participants.map((p, i) => {
            const minor = p.birth ? ageOn(p.birth, hold.fecha) < ADULT_AGE : false;
            // Tras el primer intento de pagar, cada campo que falta se marca en rojo con su mensaje.
            const fe = tried ? participantFieldErrors(p, hold.fecha) : {};
            return (
              <fieldset key={p.laneId} id={`participante-${i}`} className={styles.fieldset}>
                <legend className={styles.legend}>
                  Participante {i + 1} · Línea {laneOf(p.laneId) ?? '—'}
                </legend>
                {pickerOn && (
                  <BeneficiaryPicker p={p} onChange={(patch) => setP(i, patch)} self={self} minors={minors} taken={numbersTakenByOthers(d.participants, i)} selfNote={i === d.participants.findIndex((x) => x.beneficiary?.mode !== 'self')} tutor={{ name: user?.name ?? '', birth: me?.birth ?? null }} />
                )}
                <div className={styles.contactGrid}>
                  <TextField
                    label="Nombre completo"
                    maxLength={150}
                    value={p.name}
                    readOnly={lockedName(p)}
                    hint={lockedName(p) ? 'Tomado de su número de cliente.' : undefined}
                    error={fe.name}
                    onChange={(e) => setP(i, { name: e.target.value })}
                  />
                  <TextField
                    label="Fecha de nacimiento"
                    type="date"
                    max={hold.fecha}
                    value={p.birth}
                    // El titular («Yo») usa la fecha de su perfil; si aún no la tiene, se guarda al reservar.
                    readOnly={p.beneficiary?.mode === 'self' && Boolean(me?.birth)}
                    hint={p.beneficiary?.mode === 'self' ? (me?.birth ? 'Tomada de tu perfil.' : 'Se guardará en tu perfil para tus próximas reservas.') : undefined}
                    error={fe.birth}
                    onChange={(e) => setP(i, { birth: e.target.value })}
                  />
                  {minor && (
                    <>
                      <TextField label="Nombre del tutor" maxLength={150} value={p.tutorName} error={fe.tutorName} onChange={(e) => setP(i, { tutorName: e.target.value })} />
                      <TextField label="Nacimiento del tutor" type="date" max={hold.fecha} value={p.tutorBirth} error={fe.tutorBirth} onChange={(e) => setP(i, { tutorBirth: e.target.value })} />
                    </>
                  )}
                </div>
                <ExtrasPicker
                  extras={extras}
                  value={p.extras ?? []}
                  packages={qtyOf(p)}
                  stock={stock}
                  taken={takenByOthers(d.participants.map((x) => x.extras), i)}
                  who={p.name.trim() || `participante ${i + 1}`}
                  onChange={(next) => setP(i, { extras: next })}
                />
              </fieldset>
            );
          })}

          <div id="reglamento-casilla" className={styles.waiver}>
            <div className={styles.waiverHead}>
              <IconFile size={22} className={styles.waiverIcon} />
              <h3 className={styles.waiverTitle}>Reglamento y carta responsiva</h3>
            </div>
            {/* R06.3/F38: la carta se firma en línea DESPUÉS de pagar (cada participante su documento); aquí solo se avisa. */}
            <div tabIndex={0} className={styles.waiverText} aria-label="Cómo se firma la carta responsiva">
              {/* Decisión del cliente (22 dic): solo los menores firman carta responsiva (la firma su madre, padre o tutor). */}
              Los adultos no firman carta responsiva. Si van menores de edad, después de pagar su madre, padre o tutor firma en línea la carta de cada
              menor{waiverDocs?.minors ? ' (pide alergias o medicamentos, identificación del tutor y un contacto de emergencia)' : ''} y Recepción la revisa
              antes de su llegada: sin carta firmada y aprobada el menor no puede tirar.{' '}
              Durante la actividad se siguen las indicaciones del personal y es obligatorio el equipo de protección.{' '}
              <a href={club.rulesHref} target="_blank" rel="noreferrer">
                Ver el reglamento del campo
              </a>
              .
            </div>
            <Checkbox
              label="Conozco el reglamento y entiendo que los menores necesitan su carta responsiva firmada por su tutor antes de tirar"
              checked={accepted}
              onChange={(e) => setAccepted(e.target.checked)}
            />
            {!accepted && (
              <p id="reglamento-requerido" className={styles.stepLead}>
                Marca esta casilla para continuar al pago.
              </p>
            )}
          </div>
        </>
      )}

      <WizardActions
        summary={summary}
        total={total}
        onBack={onBack}
        primary={
          // La casilla del reglamento es obligatoria: el botón depende del estado de React (no de un atributo HTML que se
          // pueda quitar desde el inspector) y la API recibe la aceptación para validarla y guardarla (F40).
          <Button size="lg" loading={sending} disabled={expired || !!assignFailed || !accepted} aria-describedby={accepted ? undefined : 'reglamento-requerido'} onClick={() => void submit()}>
            <span className="notranslate" translate="no">
              {tr('Continuar: pago', lang)}
            </span>
          </Button>
        }
      />
    </section>
  );
}

/* ---------------- Paso 4: continuar al pago ---------------- */

function StepPayment({ reservation, laneNumbers, onDone }: { reservation: ApiReservation; laneNumbers: number[]; onDone: () => void }) {
  return (
    <section className={styles.step} aria-labelledby="paso-4">
      <h2 id="paso-4" className={styles.stepTitle}>
        4. Pago
      </h2>
      <HoldTimer iso={reservation.vencePagoEnUtc} />
      {__CLIP_CHECKOUT_ENABLED__ ? <p>
        Tu reserva de {formatMXN(reservation.total)} está pendiente de pago. Continúa para pagar con tarjeta.
        El plazo inicial termina a las {clubTime(reservation.vencePagoEnUtc)}; la reserva se confirma cuando la API verifica el cobro.
      </p> : <FormAlert tone="error">
        El pago en línea todavía no está activo en este sitio. Tu reserva de {formatMXN(reservation.total)} quedó registrada como
        «Pendiente de pago»; si no se paga, las líneas {laneNumbers.join(', ')} se liberan a las {clubTime(reservation.vencePagoEnUtc)}.
      </FormAlert>}
      <div>
        <Button size="lg" onClick={onDone}>
          {__CLIP_CHECKOUT_ENABLED__ ? 'Continuar al pago' : 'Ver mi reserva'}
        </Button>
      </div>
    </section>
  );
}
