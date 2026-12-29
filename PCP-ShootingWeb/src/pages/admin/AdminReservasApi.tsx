import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import {
  Button,
  ButtonAnchor,
  Checkbox,
  Chip,
  ChipGroup,
  DataTable,
  EmptyState,
  FormAlert,
  KpiCard,
  KpiGrid,
  LineMap,
  SelectField,
  StatusBadge,
  TextField,
  type Column,
  type ShootingLine,
} from '@/components/ui';
import { club } from '@/app/navigation';
import { IconPlus } from '@/components/icons/icons';
import { QrScanner } from '@/features/admin/QrScanner';
import { ATTENDANCE_BADGE, readArrivalQr } from '@/features/llegadas/api';
import { ArrivalPanel } from '@/features/llegadas/ArrivalPanel';
import { AdminReservationWaivers } from '@/features/responsivas/AdminReservationWaivers';
import { AdminOwnGear } from '@/features/cartaq/AdminOwnGear';
import { listTutorMinors, formatNumber, type Person } from '@/features/clientes/api';
import { BeneficiaryPicker, lockedName } from '@/features/reservas/components/BeneficiaryPicker';
import { ExtrasPicker } from '@/features/reservas/components/ExtrasPicker';
import { ClubExtrasForm } from '@/features/reservas/components/ClubExtrasForm';
import { defaultExtras, extraFromApi, extrasCost, normalizeExtras, stockProblem, takenByOthers } from '@/features/reservas/extrasApi';
import { slotExtraStock } from '@/features/reservas/reservasApi';
import { useAuth } from '@/features/auth/AuthProvider';
import { money, when } from '@/features/admin/format';
import { DAY_NAMES, getConfig, todayInClub, type OperatingConfig } from '@/features/admin/operacionApi';
import {
  STATE_VIEW,
  createCounterReservation,
  getDetails,
  getReservationDetail,
  listReservationsByDate,
  type AdminReservation,
  type AdminReservationDetail,
  getCounterAvailability,
  searchCounterClients,
  type CounterClient,
  type CounterClientPage,
} from '@/features/admin/reservasAdminApi';
import { revealEditor } from '@/features/admin/scroll';
import { waLink } from '@/features/admin/store';
import { fillTemplate, useWhatsAppTemplates } from '@/features/admin/avisosConfigApi';
import { AdminBody, Panel, SegmentedTabs, Split } from '@/features/admin/ui';
import {
  ADULT_AGE,
  ageOn,
  allAssigned,
  assignBeneficiaries,
  clubTime,
  getApiPackages,
  DUPLICATE_BENEFICIARY,
  duplicateBeneficiaryIndex,
  numbersTakenByOthers,
  participantProblem,
  qtyOf,
  totalPackages,
  type ApiDay,
  type ApiPackage,
  type Participant,
  FREE_REWARD_LABEL,
  RELEASED_LABEL,
} from '@/features/reservas/reservasApi';
import { ApiError } from '@/lib/api';
import { cx } from '@/lib/format';
import shared from './AdminShared.module.css';
import styles from './AdminReservasApi.module.css';

type StateFilter = 'todas' | 'PendientePago' | 'Pagada' | 'Vencida';
type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);
const minutes = (t: string) => {
  const [h = 0, m = 0] = t.split(':').map(Number);
  return h * 60 + m;
};
const hhmm = (n: number) => `${String(Math.floor(n / 60)).padStart(2, '0')}:${String(n % 60).padStart(2, '0')}`;

/** Turnos del día según la configuración operativa (para el mapa). */
function turnsFor(config: OperatingConfig | null, date: string): string[] {
  if (!config) return [];
  const dow = new Date(`${date}T12:00:00Z`).getUTCDay();
  const h = config.horarios.find((x) => x.diaSemana === dow);
  if (!h || h.cerrado) return [];
  const step = config.duracionActividadMinutos + config.margenMinutos;
  const out: string[] = [];
  for (let t = minutes(h.primerTurno); t <= minutes(h.ultimoTurno) && step > 0; t += step) out.push(hhmm(t));
  return out;
}

/* ---------------- Reserva de mostrador ---------------- */

function CounterBooking({ onDone, onCancel, defaultDate }: { onDone: (id: string) => void; onCancel: () => void; defaultDate: string }) {
  const { user } = useAuth();
  const isAdmin = user?.role === 'admin';
  const [packages, setPackages] = useState<ApiPackage[]>([]);
  const [q, setQ] = useState('');
  const [found, setFound] = useState<CounterClientPage | null>(null);
  const [searching, setSearching] = useState(false);
  const [searchError, setSearchError] = useState('');
  /** F18 aún no publicado en el servidor y el usuario es Recepción. */
  const [searchMissing, setSearchMissing] = useState(false);
  const searchSeq = useRef(0);
  const [client, setClient] = useState<CounterClient | null>(null);
  const [pkgId, setPkgId] = useState('');
  const [date, setDate] = useState(defaultDate);
  const [people, setPeople] = useState(1);
  const [day, setDay] = useState<ApiDay | null>(null);
  // F19 publicado: estados reales también en turnos próximos. false = respaldo público (líneas «por confirmar»).
  const [staffView, setStaffView] = useState(true);
  const [dayError, setDayError] = useState('');
  const [time, setTime] = useState('');
  const [lanes, setLanes] = useState<{ id: string; numero: number }[]>([]);
  const [participants, setParticipants] = useState<Participant[]>([]);
  const [op, setOp] = useState<string | null>(null);
  // F32.3.2/F32.3.3: menores del cliente (null = ruta no publicada) y asignación después de crear.
  const [clientMinors, setClientMinors] = useState<Person[] | null>(null);
  const [assignOp, setAssignOp] = useState<string | null>(null);
  const [created, setCreated] = useState<string | null>(null);
  const [msg, setMsg] = useState<Msg>(null);
  const [busy, setBusy] = useState(false);
  // F40: casilla obligatoria (estado de React, no `required`): el cliente conoce y acepta el reglamento.
  const [acceptedRules, setAcceptedRules] = useState(false);

  useEffect(() => {
    void getApiPackages().then((list) => {
      setPackages(list);
      if (list[0]) setPkgId((p) => p || list[0]!.id);
    }, () => setPackages([]));
  }, []);

  // Turnos del día elegido con la disponibilidad para personal (F19).
  const loadDay = useCallback(async () => {
    const r = await getCounterAvailability(pkgId, date, people);
    setStaffView(r.staff);
    setDay(r.day);
  }, [pkgId, date, people]);

  useEffect(() => {
    setDay(null);
    setDayError('');
    setTime('');
    setLanes([]);
    if (!pkgId || !date) return;
    let alive = true;
    getCounterAvailability(pkgId, date, people).then(
      (r) => {
        if (!alive) return;
        setStaffView(r.staff);
        setDay(r.day);
      },
      (e) => {
        if (!alive) return;
        setDayError(errorText(e, 'No pudimos consultar la disponibilidad.'));
        setDay({ fecha: date, diaAbierto: false, horarios: [] });
      },
    );
    return () => {
      alive = false;
    };
  }, [pkgId, date, people]);

  const now = Date.now();
  const utc = (s: string) => new Date(/Z$|[+-]\d\d:\d\d$/.test(s) ? s : `${s}Z`).getTime();
  const slots = (day?.horarios ?? []).filter((h) => utc(h.inicioUtc) > now);
  const slot = slots.find((h) => h.hora.slice(0, 5) === time);
  /** Con F19 solo las libres. Sin F19 (respaldo público), las de turnos próximos se eligen «por confirmar» y la API valida. */
  const laneSelectable = (estado: string) => estado === 'Libre' || (!staffView && estado === 'FueraDeAnticipacion');
  const lineList: ShootingLine[] = (slot?.lineas ?? []).map((l) => ({
    number: l.numero,
    status: laneSelectable(l.estado) ? 'available' : 'occupied',
    label: l.estado === 'Inactiva' ? 'Inactiva' : l.estado === 'Bloqueada' ? 'Bloqueada' : l.estado === 'Apartada' ? 'Ocupada' : undefined,
  }));
  const insideWindow = !staffView && (slot?.lineas.some((l) => l.estado === 'FueraDeAnticipacion') ?? false);

  function toggleLane(numero: number) {
    const lane = slot?.lineas.find((l) => l.numero === numero);
    if (!lane || !laneSelectable(lane.estado)) return;
    if (lanes.some((l) => l.id === lane.id)) {
      setLanes(lanes.filter((l) => l.id !== lane.id));
      return;
    }
    if (lanes.length >= people) return setMsg({ tone: 'error', text: `Ya elegiste ${people} ${people === 1 ? 'línea' : 'líneas'}.` });
    setMsg(null);
    setLanes([...lanes, { id: lane.id, numero: lane.numero }].sort((a, b) => a.numero - b.numero));
  }

  // F36: extras activos del paquete elegido.
  const pkgExtras = useMemo(() => (packages.find((x) => x.id === pkgId)?.extras ?? []).map(extraFromApi).filter((e) => e.active), [packages, pkgId]);

  // Un participante por línea elegida (conserva lo escrito); con extras, empieza con las opciones por defecto.
  useEffect(() => {
    setParticipants((prev) =>
      lanes
        .map((l, i) => prev.find((p) => p.laneId === l.id) ?? prev[i] ?? { laneId: l.id, name: i === 0 && client ? client.nombre : '', birth: '', tutorName: '', tutorBirth: '' })
        .map((p, i) => ({ ...p, laneId: lanes[i]!.id, extras: pkgExtras.length ? (p.extras ? normalizeExtras(pkgExtras, p.extras, qtyOf(p)) : defaultExtras(pkgExtras, qtyOf(p))) : undefined })),
    );
  }, [lanes, client, pkgExtras]);

  /** Busca al escribir (espera breve entre teclas); `page > 1` agrega resultados («Ver más»). */
  const runSearch = useCallback(async (term: string, page: number) => {
    const seq = ++searchSeq.current;
    setSearching(true);
    setSearchError('');
    try {
      const r = await searchCounterClients(term, page, isAdmin);
      if (seq !== searchSeq.current) return;
      if (!r) {
        setSearchMissing(true);
        setFound(null);
        return;
      }
      setFound((prev) => (page > 1 && prev ? { ...r, items: [...prev.items, ...r.items.filter((c) => !prev.items.some((p) => p.id === c.id))] } : r));
    } catch (e) {
      if (seq === searchSeq.current) setSearchError(errorText(e, 'No pudimos buscar clientes.'));
    } finally {
      if (seq === searchSeq.current) setSearching(false);
    }
  }, [isAdmin]);

  useEffect(() => {
    const term = q.trim();
    if (client || term.length < 2) {
      searchSeq.current++;
      setFound(null);
      setSearching(false);
      setSearchError('');
      return;
    }
    const t = setTimeout(() => void runSearch(term, 1), 350);
    return () => clearTimeout(t);
  }, [q, client, runSearch]);

  useEffect(() => {
    setClientMinors(null);
    if (!client) return;
    let alive = true;
    void listTutorMinors(client.id).then(
      (list) => alive && setClientMinors(list ? list.filter((m) => m.active) : null),
      () => alive && setClientMinors([]),
    );
    return () => {
      alive = false;
    };
  }, [client]);

  const pkgPrice = packages.find((x) => x.id === pkgId)?.precioPorPersona ?? null;

  /** Asigna los números (rutas de mostrador) a la reserva ya creada. */
  async function assign(id: string) {
    const opId = assignOp ?? crypto.randomUUID();
    setAssignOp(opId);
    const detail = await getReservationDetail(id);
    if (!detail.beneficiariesVersion) throw new Error('La reserva no trae versión de beneficiarios.');
    await assignBeneficiaries(
      id,
      { operationId: opId, version: detail.beneficiariesVersion, assignments: participants.map((p) => ({ laneId: p.laneId, number: p.beneficiary!.number!, quantity: qtyOf(p) })) },
      true,
    );
  }

  async function retryAssign() {
    if (!created) return;
    setBusy(true);
    setMsg(null);
    try {
      await assign(created);
      onDone(created);
    } catch (e) {
      if (e instanceof ApiError && e.status !== 0) setAssignOp(null);
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos asignar los números de cliente.') });
    } finally {
      setBusy(false);
    }
  }

  async function onSubmit() {
    if (!client) return setMsg({ tone: 'error', text: 'Elige al cliente registrado.' });
    if (!pkgId || !time) return setMsg({ tone: 'error', text: 'Elige paquete, fecha y horario.' });
    if (lanes.length !== people) return setMsg({ tone: 'error', text: `Elige ${people} ${people === 1 ? 'línea' : 'líneas'}.` });
    for (const [i, p] of participants.entries()) {
      const problem = participantProblem(p, date, i);
      if (problem) return setMsg({ tone: 'error', text: problem });
      if (p.beneficiary?.mode === 'other' && !p.beneficiary.number) return setMsg({ tone: 'error', text: `Línea ${lanes[i]?.numero}: busca el número de cliente o elige «Sin número de cliente».` });
    }
    const noStock = stockProblem(pkgExtras, participants.map((p) => p.extras), extraStock);
    if (noStock) return setMsg({ tone: 'error', text: noStock });
    const dup = duplicateBeneficiaryIndex(participants);
    if (dup >= 0) return setMsg({ tone: 'error', text: `Línea ${lanes[dup]?.numero}: ${DUPLICATE_BENEFICIARY}` });
    if (!acceptedRules) return setMsg({ tone: 'error', text: 'Confirma que el cliente conoce y acepta el reglamento del campo.' });
    setBusy(true);
    setMsg(null);
    const operationId = op ?? crypto.randomUUID();
    setOp(operationId);
    let id: string | null = null;
    try {
      const r = await createCounterReservation({ operationId, clientId: client.id, packageId: pkgId, date, time, participants, acceptedRules });
      id = r.id;
      if (clientMinors !== null && allAssigned(participants)) await assign(r.id);
      onDone(r.id);
    } catch (e) {
      if (id) {
        // La reserva quedó creada: no se crea otra. Reintentar la asignación o terminar sin números.
        if (e instanceof ApiError && e.status !== 0) setAssignOp(null);
        setCreated(id);
        setMsg({ tone: 'error', text: errorText(e, 'La reserva quedó creada, pero no pudimos asignar los números de cliente.') });
        return;
      }
      if (e instanceof ApiError && e.status === 409) {
        setOp(null);
        setLanes([]);
        void loadDay().catch(() => undefined);
      }
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos crear la reserva.') });
    } finally {
      setBusy(false);
    }
  }

  // F36: al cambiar los paquetes de una persona, sus extras se ajustan.
  const setP = (i: number, patch: Partial<Participant>) =>
    setParticipants(
      participants.map((p, j) => {
        if (j !== i) return p;
        const next = { ...p, ...patch };
        return pkgExtras.length && patch.quantity !== undefined ? { ...next, extras: normalizeExtras(pkgExtras, next.extras, qtyOf(next)) } : next;
      }),
    );
  const extraStock = slotExtraStock(slot);

  return (
    <Panel title="Reserva de mostrador" id="editor" actions={<Button variant="text" onClick={onCancel}>Cerrar</Button>}>
      <p className={shared.muted}>Para un cliente registrado (si no tiene cuenta, que se registre en el sitio primero). Queda «Pendiente de pago» hasta cobrarse.</p>
      {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}

      <div className={shared.subsection}>
        <h3 className={shared.subTitle}>1. Cliente</h3>
        {client ? (
          <div className={shared.row}>
            <span className={shared.stack}>
              <strong>{client.nombre}</strong>
              <span>{client.telefono ?? 'Sin teléfono'}</span>
            </span>
            <Button variant="text" onClick={() => setClient(null)}>Cambiar</Button>
          </div>
        ) : !searchMissing ? (
          <>
            <TextField
              label="Buscar cliente"
              placeholder="Nombre o teléfono (mínimo 2 letras)"
              value={q}
              onChange={(e) => setQ(e.target.value)}
              hint="Escribe al menos 2 letras del nombre o del teléfono. Solo clientes con cuenta activa; si no tiene cuenta, pídele que se registre en el sitio."
            />
            {searching && !found && <p className={shared.muted} role="status">Buscando…</p>}
            {searchError && <FormAlert inline>{searchError}</FormAlert>}
            {found && (found.items.length === 0 ? (
              <p className={shared.muted}>Sin resultados para «{q.trim()}». Si no tiene cuenta, pídele que se registre en el sitio.</p>
            ) : (
              <>
                <p className={shared.muted}>{found.total === 1 ? '1 cliente encontrado' : `${found.total} clientes encontrados`}</p>
                <ul className={shared.list}>
                  {found.items.map((c) => (
                    <li key={c.id} className={shared.row}>
                      <span className={shared.stack}>
                        <strong>{c.nombre}</strong>
                        <span>{c.telefono ?? 'Sin teléfono'}</span>
                      </span>
                      <Button onClick={() => { setClient(c); setFound(null); }}>Elegir</Button>
                    </li>
                  ))}
                </ul>
                {found.items.length < found.total && (
                  <Button variant="secondary" loading={searching} onClick={() => void runSearch(q.trim(), found.page + 1)}>
                    Ver más clientes
                  </Button>
                )}
              </>
            ))}
          </>
        ) : (
          <FormAlert inline>Recepción todavía no puede buscar clientes. Por ahora, la reserva de mostrador la hace un Administrador.</FormAlert>
        )}
      </div>

      <div className={shared.subsection}>
        <h3 className={shared.subTitle}>2. Actividad, fecha y horario</h3>
        <SelectField
          label="Paquete"
          value={pkgId}
          onChange={(e) => setPkgId(e.target.value)}
          options={packages.map((p) => ({ value: p.id, label: `${p.nombre}${p.precioPorPersona != null ? ` · ${money(p.precioPorPersona)} por persona` : ''}` }))}
          placeholder={packages.length ? undefined : 'No hay paquetes visibles'}
        />
        <div className={shared.grid2}>
          <TextField label="Fecha" type="date" min={todayInClub()} value={date} onChange={(e) => setDate(e.target.value)} />
          <SelectField
            label="Personas"
            value={String(people)}
            onChange={(e) => { setPeople(Number(e.target.value)); setLanes([]); }}
            options={Array.from({ length: 15 }, (_, i) => ({ value: String(i + 1), label: String(i + 1) }))}
          />
        </div>
        {dayError ? (
          <FormAlert inline>{dayError}</FormAlert>
        ) : (
          day &&
          slots.length === 0 && (
            <p className={shared.muted}>
              {day.diaAbierto ? 'No hay turnos disponibles ese día (ya pasaron o la fecha está fuera de la ventana de reservas).' : 'El club está cerrado ese día.'}
            </p>
          )
        )}
        {slots.length > 0 && (
          <SelectField
            label="Horario"
            value={time}
            placeholder="Elige un horario…"
            onChange={(e) => { setTime(e.target.value); setLanes([]); }}
            options={slots.map((h) => ({ value: h.hora.slice(0, 5), label: h.hora.slice(0, 5) }))}
          />
        )}
      </div>

      {slot && (
        <div className={shared.subsection}>
          <h3 className={shared.subTitle}>3. Líneas ({lanes.length}/{people})</h3>
          {insideWindow && (
            <p className={shared.muted}>Turno próximo: para turnos que empiezan en menos de 1 hora no se muestra qué líneas están libres. Elige las líneas; si alguna está ocupada, el sistema te avisa.</p>
          )}
          <LineMap title="Elige las líneas" lines={lineList} selected={lanes.map((l) => l.numero)} onSelect={toggleLane} />
        </div>
      )}

      {lanes.length > 0 && (
        <div className={shared.subsection}>
          <h3 className={shared.subTitle}>4. Participantes</h3>
          <p className={shared.muted}>
            Edad mínima 9 años; menores de {ADULT_AGE} con tutor adulto.
            {clientMinors !== null && ' Para que los paquetes sumen a la tarjeta, todos deben tener número de cliente (el titular lo ve en su perfil).'}
          </p>
          {participants.map((p, i) => {
            const minor = p.birth ? ageOn(p.birth, date) < ADULT_AGE : false;
            return (
              <div key={p.laneId} className={shared.stack}>
                <strong>Línea {lanes[i]?.numero}</strong>
                {clientMinors !== null && client && (
                  <BeneficiaryPicker
                    p={p}
                    onChange={(patch) => setP(i, patch)}
                    self={null}
                    minors={clientMinors}
                    tutor={{ name: client.nombre, birth: null }}
                    taken={numbersTakenByOthers(participants, i)}
                    otherLabel="Cliente con número (incluido el titular)"
                  />
                )}
                <div className={shared.grid2}>
                  <TextField label="Nombre completo" maxLength={150} value={p.name} readOnly={lockedName(p)} onChange={(e) => setP(i, { name: e.target.value })} />
                  <TextField label="Nacimiento" type="date" max={date} value={p.birth} onChange={(e) => setP(i, { birth: e.target.value })} />
                  {minor && (
                    <>
                      <TextField label="Tutor" maxLength={150} value={p.tutorName} onChange={(e) => setP(i, { tutorName: e.target.value })} />
                      <TextField label="Nacimiento del tutor" type="date" max={date} value={p.tutorBirth} onChange={(e) => setP(i, { tutorBirth: e.target.value })} />
                    </>
                  )}
                </div>
                <ExtrasPicker
                  extras={pkgExtras}
                  value={p.extras ?? []}
                  packages={qtyOf(p)}
                  stock={extraStock}
                  taken={takenByOthers(participants.map((x) => x.extras), i)}
                  who={p.name.trim() || `línea ${lanes[i]?.numero}`}
                  onChange={(next) => setP(i, { extras: next })}
                />
              </div>
            );
          })}
        </div>
      )}

      {pkgPrice != null && participants.length > 0 && (
        <div className={shared.box}>
          <span>
            {totalPackages(participants)} {totalPackages(participants) === 1 ? 'paquete' : 'paquetes'} · {money(pkgPrice)} c/u
            {participants.some((p) => extrasCost(pkgExtras, p.extras) > 0) ? ` · extras ${money(participants.reduce((s, p) => s + extrasCost(pkgExtras, p.extras), 0))}` : ''}
          </span>
          <strong>{money(pkgPrice * totalPackages(participants) + participants.reduce((s, p) => s + extrasCost(pkgExtras, p.extras), 0))}</strong>
        </div>
      )}
      {created ? (
        <div className={shared.stack}>
          <Button size="lg" fullWidth loading={busy} onClick={() => void retryAssign()}>
            Reintentar asignación
          </Button>
          <Button variant="secondary" size="lg" fullWidth disabled={busy} onClick={() => onDone(created)}>
            Terminar sin números (sin sellos)
          </Button>
        </div>
      ) : (
        <>
          <Checkbox
            label="El cliente conoce y acepta el reglamento del campo (y, si van menores, sabe que su tutor debe firmar su carta responsiva)"
            checked={acceptedRules}
            onChange={(e) => setAcceptedRules(e.target.checked)}
          />
          <a href={club.rulesHref} target="_blank" rel="noreferrer" className={shared.muted}>
            Ver el reglamento del campo
          </a>
          <Button size="lg" fullWidth loading={busy} disabled={!client || lanes.length !== people || !acceptedRules} onClick={() => void onSubmit()}>
            Crear reserva de mostrador
          </Button>
        </>
      )}
    </Panel>
  );
}

/* ---------------- Página ---------------- */

/** Reservas del día conectadas a la API (lista, mapa de líneas, detalle y mostrador). */
/** «sábado 30 de noviembre» a partir de AAAA-MM-DD. */
const longDate = (iso: string) =>
  new Intl.DateTimeFormat('es-MX', { weekday: 'long', day: 'numeric', month: 'long', timeZone: 'UTC' }).format(new Date(`${iso}T12:00:00Z`));

export default function AdminReservasApi() {
  // Recordatorio por WhatsApp (F10/F20): plantilla guardada en Configuración, legible por Recepción y Administrador.
  const { user: staff } = useAuth();
  const reminder = useWhatsAppTemplates(staff?.role === 'admin').reminder;
  /** Al revisar una responsiva se vuelve a consultar la llegada (R06.3 decide si ya puede llegar). */
  const [waiverTick, setWaiverTick] = useState(0);
  // Enlace desde la ficha del cliente: ?fecha=AAAA-MM-DD&reserva=<id>
  const [params] = useSearchParams();
  const linkedDate = params.get('fecha');
  const linkedId = params.get('reserva');
  const [date, setDate] = useState(linkedDate && /^\d{4}-\d{2}-\d{2}$/.test(linkedDate) ? linkedDate : todayInClub());
  const [filter, setFilter] = useState<StateFilter>('todas');
  const [view, setView] = useState<'lista' | 'mapa'>('lista');
  const [list, setList] = useState<AdminReservation[]>([]);
  const [details, setDetails] = useState<AdminReservationDetail[] | null>(null);
  const [config, setConfig] = useState<OperatingConfig | null>(null);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [selected, setSelected] = useState<AdminReservationDetail | null>(null);
  const [counter, setCounter] = useState(false);
  const [flash, setFlash] = useState<string | null>(null);
  // R06: escáner de QR y contenido leído (se reenvía al registrar para que cuente «con QR»).
  const [scanning, setScanning] = useState(false);
  const [scannedQr, setScannedQr] = useState<{ id: string; qr: string } | null>(null);
  const [scanError, setScanError] = useState<string | null>(null);

  useEffect(() => {
    void getConfig().then(setConfig, () => setConfig(null));
  }, []);

  const load = useCallback(async () => {
    setStatus('loading');
    setDetails(null);
    try {
      const l = await listReservationsByDate(date);
      setList(l);
      setStatus('ready');
      return l;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar las reservas.'));
      setStatus('error');
      return null;
    }
  }, [date]);

  useEffect(() => {
    void load();
  }, [load]);

  // Abre una sola vez la reserva enlazada.
  const [linkedOpened, setLinkedOpened] = useState(false);
  useEffect(() => {
    if (!linkedId || linkedOpened || status !== 'ready') return;
    setLinkedOpened(true);
    void open(linkedId);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [linkedId, linkedOpened, status]);

  // El mapa necesita las líneas de cada reserva (detalle).
  useEffect(() => {
    if (view !== 'mapa' || status !== 'ready' || details) return;
    void getDetails(list.filter((r) => r.state !== 'Vencida').map((r) => r.id)).then(setDetails);
  }, [view, status, list, details]);

  const visible = useMemo(() => list.filter((r) => filter === 'todas' || r.state === filter), [list, filter]);
  const active = list.filter((r) => r.state !== 'Vencida');

  // Correo del titular: `correoCliente` de la reserva (15 dic; Administrador y Recepción). null = sin correo.
  const emailOf = (r: AdminReservation): string | null | undefined => r.clientEmail;

  async function open(id: string) {
    setCounter(false);
    setFlash(null);
    setScanError(null);
    try {
      const d = await getReservationDetail(id);
      setSelected(d);
      if (d.date !== date) setDate(d.date);
      revealEditor();
    } catch (e) {
      setFlash(errorText(e, 'No pudimos abrir la reserva.'));
    }
  }

  // R06: el QR solo localiza la reserva; registrar sigue siendo un clic del personal.
  const onScan = useCallback(async (qr: string) => {
    setScanning(false);
    setScanError(null);
    try {
      const c = await readArrivalQr(qr);
      if (!c) return setScanError('La lectura de QR todavía no está disponible.');
      setScannedQr({ id: c.reservationId, qr });
      await open(c.reservationId);
    } catch (e) {
      setScanError(errorText(e, 'No pudimos leer el código QR.'));
    }
    // `open` se toma tal cual: el callback debe ser estable para no reiniciar la cámara del escáner.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const cols: Column<AdminReservation>[] = [
    { key: 'time', header: 'Hora', strong: true, primary: true, render: (r) => r.time },
    {
      key: 'client',
      header: 'Cliente',
      render: (r) => (
        <span className={shared.stack}>
          <strong>{r.clientName}</strong>
          {emailOf(r) && (
            <span className={shared.emailCut} title={emailOf(r) ?? undefined}>
              {emailOf(r)}
            </span>
          )}
          <span>{r.packageName}</span>
        </span>
      ),
    },
    { key: 'people', header: 'Personas', render: (r) => r.people },
    { key: 'total', header: 'Total', hideOnMobile: true, render: (r) => (r.freeReward ? 'Gratis' : money(r.total)) },
    {
      key: 'state',
      header: 'Pago',
      render: (r) => (r.freeReward ? <StatusBadge tone="success">{FREE_REWARD_LABEL}</StatusBadge> : r.released ? <StatusBadge tone="neutral">{RELEASED_LABEL}</StatusBadge> : <StatusBadge status={STATE_VIEW[r.state].status} />),
    },
    { key: 'attendance', header: 'Asistencia', render: (r) => (r.attendance ? <StatusBadge status={ATTENDANCE_BADGE[r.attendance]} /> : '—') },
  ];

  const turns = turnsFor(config, date);
  const cellOf = (time: string, lane: number) =>
    (details ?? []).find((d) => d.time === time && d.participants.some((p) => p.lane === lane));
  const dow = DAY_NAMES[new Date(`${date}T12:00:00Z`).getUTCDay()];

  return (
    <>
      <title>Reservas · Panel PCP</title>
      <AdminPageHeader
        title="Reservas"
        subtitle={`${dow} · reservas del día y mostrador`}
        actions={
          <>
            <Button variant="dark" onClick={() => setScanning(true)}>
              Escanear QR
            </Button>
            <Button iconStart={<IconPlus size={16} />} onClick={() => { setSelected(null); setCounter(true); revealEditor(); }}>
              Reserva de mostrador
            </Button>
          </>
        }
      />
      <AdminBody>
        <div className={shared.toolbar}>
          <ChipGroup label="Estado">
            {(['todas', 'PendientePago', 'Pagada', 'Vencida'] as StateFilter[]).map((s) => (
              <Chip key={s} selected={filter === s} onClick={() => setFilter(s)}>
                {s === 'todas' ? `Todas (${list.length})` : `${STATE_VIEW[s].label} (${list.filter((r) => r.state === s).length})`}
              </Chip>
            ))}
          </ChipGroup>
          <div className={styles.viewBar}>
            <TextField label="Fecha" type="date" value={date} onChange={(e) => e.target.value && setDate(e.target.value)} />
            <SegmentedTabs label="Vista" value={view} onChange={setView} options={[{ value: 'lista', label: 'Lista' }, { value: 'mapa', label: 'Mapa de líneas' }]} />
          </div>
        </div>

        <KpiGrid>
          <KpiCard label="Reservas" value={String(active.length)} hint="Sin contar vencidas" highlight />
          <KpiCard label="Personas" value={String(active.reduce((s, r) => s + r.people, 0))} hint="Líneas ocupadas en el día" />
          <KpiCard label="Pagadas" value={String(list.filter((r) => r.state === 'Pagada').length)} hint={`${money(list.filter((r) => r.state === 'Pagada').reduce((s, r) => s + r.total, 0))} · turnos de este día (los ingresos por fecha de pago están en Inicio)`} />
          <KpiCard label="Por cobrar" value={String(list.filter((r) => r.state === 'PendientePago').length)} hint="Pendientes de pago" />
        </KpiGrid>

        {flash && <FormAlert tone="success">{flash}</FormAlert>}
        {scanError && <FormAlert inline>{scanError}</FormAlert>}
        <QrScanner open={scanning} onClose={() => setScanning(false)} onCode={onScan} fallback="Busca la reserva en la lista del día y regístrala a mano (sin sello de fidelidad)." />

        {status === 'error' ? (
          <EmptyState title="No pudimos cargar las reservas" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />
        ) : (
          <Split
            asideWidth={440}
            main={
              view === 'lista' ? (
                <div className={shared.tableCard}>
                  <DataTable
                    caption="Reservas del día"
                    columns={cols}
                    rows={visible}
                    rowKey={(r) => r.id}
                    onRowClick={(r) => void open(r.id)}
                    selectedKey={selected?.id}
                    empty={<p className={shared.empty}>{status === 'loading' ? 'Cargando reservas…' : 'No hay reservas con ese filtro en esta fecha.'}</p>}
                  />
                </div>
              ) : turns.length === 0 ? (
                <EmptyState title="Sin turnos este día" description="El club está cerrado o la configuración no tiene turnos." />
              ) : (
                <div className={styles.mapWrap}>
                  {!details && <p className={shared.muted}>Cargando líneas…</p>}
                  <table className={styles.map}>
                    <caption className="visually-hidden">Mapa de líneas por horario</caption>
                    <thead>
                      <tr>
                        <th scope="col">Hora</th>
                        {Array.from({ length: 15 }, (_, i) => (
                          <th key={i} scope="col">{i + 1}</th>
                        ))}
                      </tr>
                    </thead>
                    <tbody>
                      {turns.map((t) => (
                        <tr key={t}>
                          <th scope="row">{t}</th>
                          {Array.from({ length: 15 }, (_, i) => {
                            const r = cellOf(t, i + 1);
                            return (
                              <td key={i}>
                                {r ? (
                                  <button
                                    type="button"
                                    className={cx(styles.cell, r.state === 'Pagada' ? styles.paid : styles.pending)}
                                    title={`${r.clientName} · ${STATE_VIEW[r.state].label}`}
                                    onClick={() => void open(r.id)}
                                  >
                                    {r.clientName.split(' ')[0]?.slice(0, 6)}
                                  </button>
                                ) : (
                                  <span className={styles.free} aria-label="Libre" />
                                )}
                              </td>
                            );
                          })}
                        </tr>
                      ))}
                    </tbody>
                  </table>
                  <p className={shared.muted}>
                    <span className={cx(styles.legend, styles.paid)} /> Pagada · <span className={cx(styles.legend, styles.pending)} /> Pendiente de pago. Los bloqueos se ven en Configuración.
                  </p>
                </div>
              )
            }
            aside={
              counter ? (
                <CounterBooking
                  defaultDate={date}
                  onCancel={() => setCounter(false)}
                  onDone={(id) => {
                    setCounter(false);
                    void load().then(() => open(id));
                    setFlash('Reserva de mostrador creada. Queda pendiente de pago hasta cobrarla.');
                  }}
                />
              ) : selected ? (
                <Panel title={`${selected.time} · ${selected.packageName}`} id="editor" actions={selected.freeReward ? <StatusBadge tone="success">{FREE_REWARD_LABEL}</StatusBadge> : selected.released ? <StatusBadge tone="neutral">{RELEASED_LABEL}</StatusBadge> : <StatusBadge status={STATE_VIEW[selected.state].status} />}>
                  <div>
                    <p className={shared.big}>{selected.clientName}</p>
                    <p className={shared.muted}>{selected.clientPhone ?? 'Sin teléfono'}</p>
                    {emailOf(selected) ? (
                      <p className={shared.muted}>
                        <a href={`mailto:${emailOf(selected)}`} className={shared.email}>
                          {emailOf(selected)}
                        </a>
                      </p>
                    ) : emailOf(selected) === null ? (
                      <p className={shared.muted}>Sin correo registrado</p>
                    ) : null}
                  </div>
                  <div className={shared.box}>
                    <span>
                      {selected.people} {selected.people === 1 ? 'persona' : 'personas'}
                      {selected.participants.some((p) => p.quantity > 1) ? ` · ${selected.participants.reduce((s, p) => s + p.quantity, 0)} paquetes` : ''} · {selected.participants.some((p) => p.cartaq) ? `general ${money(selected.pricePerPerson)} c/u` : `${money(selected.pricePerPerson)} c/u`}
                    </span>
                    <strong>{selected.freeReward ? 'Gratis · premio' : money(selected.total)}</strong>
                  </div>
                  <ul className={shared.list}>
                    {selected.participants.map((p) => (
                      <li key={p.laneId} className={shared.row}>
                        <span className={shared.stack}>
                          <strong>Línea {p.lane} · {p.name}</strong>
                          <span>
                            {ageOn(p.birth, selected.date)} años{p.tutorName ? ` · tutor: ${p.tutorName}` : ''}
                            {p.quantity > 1 ? ` · ${p.quantity} paquetes` : ''}
                            {p.number ? ` · N.º ${formatNumber(p.number)}` : ''}
                          </span>
                          {p.extras.length > 0 && (
                            <span>
                              Extras: {p.extras.map((x) => `${x.quantity > 1 ? `${x.quantity} × ` : ''}${x.name}${x.price > 0 ? ` +${money(x.price * x.quantity)}` : ''}${x.atClub ? ' (en el club)' : ''}`).join(' · ')}
                            </span>
                          )}
                        </span>
                        {/* B01: precio que paga esta persona (tarifa CARTAQ si su membresía cubre la fecha). */}
                        {!selected.freeReward && p.subtotal != null && (
                          <span className={shared.stack}>
                            <strong>{money(p.subtotal)}</strong>
                            {p.cartaq ? <StatusBadge tone="success">Tarifa CARTAQ</StatusBadge> : p.quantity > 1 && p.unitPrice != null ? <span>{money(p.unitPrice)} c/u</span> : null}
                          </span>
                        )}
                      </li>
                    ))}
                  </ul>
                  {selected.state === 'PendientePago' && (
                    <FormAlert inline>Pendiente de pago: vence a las {clubTime(selected.payDeadlineUtc)}. El cliente la paga con tarjeta (Clip) desde «Mis reservas» en su cuenta; el personal no captura tarjetas.</FormAlert>
                  )}
                  <p className={shared.muted}>Creada {when(selected.createdUtc)}.</p>
                  {/* F40: evidencia de la aceptación del reglamento (web = el titular; mostrador = el personal confirmó). */}
                  <p className={shared.muted}>
                    Reglamento:{' '}
                    {selected.rulesAcceptedUtc ? (
                      <>
                        aceptado {when(selected.rulesAcceptedUtc)} · {selected.rulesAcceptedBy && selected.rulesAcceptedBy === selected.clientId ? 'por el cliente en línea' : 'confirmado en mostrador'}
                        {selected.rulesUrl && (
                          <>
                            {' '}·{' '}
                            <a href={selected.rulesUrl} target="_blank" rel="noreferrer">
                              ver el reglamento aceptado
                            </a>
                          </>
                        )}
                      </>
                    ) : (
                      'Sin registro'
                    )}
                  </p>
                  {selected.state === 'Pagada' && (
                    <AdminReservationWaivers reservationId={selected.id} isAdmin={staff?.role === 'admin'} onChanged={() => setWaiverTick((n) => n + 1)} />
                  )}
                  {selected.state === 'Pagada' && (selected.attendance === undefined || selected.attendance !== 'NoAsistio') && (
                    <ClubExtrasForm
                      key={`extras-${selected.id}`}
                      reservationId={selected.id}
                      packageCode={selected.packageCode}
                      people={selected.participants.flatMap((p) => (p.participantId ? [{ participantId: p.participantId, name: p.name, lane: p.lane }] : []))}
                      onDone={() => void load().then(() => open(selected.id))}
                    />
                  )}
                  {selected.state === 'Pagada' && (
                    <AdminOwnGear
                      key={selected.id}
                      reservationId={selected.id}
                      locked={selected.attendance !== undefined && selected.attendance !== 'Pendiente'}
                      people={selected.participants.flatMap((p) => (p.participantId && p.personId ? [{ participantId: p.participantId, personId: p.personId, name: p.name, lane: p.lane }] : []))}
                      onChanged={() => setWaiverTick((n) => n + 1)}
                    />
                  )}
                  <ArrivalPanel
                    key={`${selected.id}-${waiverTick}`}
                    reservationId={selected.id}
                    qr={scannedQr?.id === selected.id ? scannedQr.qr : null}
                    onChanged={() => void load()}
                  />
                  {selected.clientPhone && (
                    <ButtonAnchor
                      href={waLink(
                        selected.clientPhone,
                        fillTemplate(reminder, {
                          nombre: selected.clientName.split(' ')[0] ?? '',
                          fecha: longDate(selected.date),
                          hora: selected.time,
                          línea: selected.participants.map((p) => p.lane).sort((a, b) => a - b).join(', '),
                          paquete: selected.packageName,
                        }),
                      )}
                      target="_blank"
                      rel="noreferrer"
                      variant="dark"
                      fullWidth
                    >
                      Escribir por WhatsApp
                    </ButtonAnchor>
                  )}
                </Panel>
              ) : (
                <Panel title="Reserva" id="editor">
                  <p className={shared.muted}>Elige una reserva de la lista o del mapa, o crea una de mostrador.</p>
                </Panel>
              )
            }
          />
        )}
      </AdminBody>
    </>
  );
}
