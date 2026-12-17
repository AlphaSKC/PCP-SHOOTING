import { useCallback, useEffect, useRef, useState } from 'react';
import { Button, Checkbox, FormAlert, KpiCard, KpiGrid, ListPager, SelectField, StatusBadge, Switch, TextField, TextareaField } from '@/components/ui';
import { IconQr } from '@/components/icons/icons';
import { money } from '@/features/admin/format';
import { getLanes, type Lane } from '@/features/admin/operacionApi';
import { QrScanner } from '@/features/admin/QrScanner';
import { SegmentedTabs } from '@/features/admin/ui';
import { formatNumber } from '@/features/clientes/api';
import { ApiError } from '@/lib/api';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { usePaged } from '@/lib/usePaged';
import shared from '@/pages/admin/AdminShared.module.css';
import { eventWhen, fromClubInput, toClubInput, type EventDraft } from './eventosApi';
import {
  REGISTRATION_LABEL,
  REGISTRATION_TONE,
  cancelEvent,
  getAdminEventOperation,
  listEventRegistrations,
  registerEventAttendance,
  rescheduleEvent,
  saveEventOperation,
  transferRegistration,
  type AdminEventOperation,
  type OperationInput,
  type Registration,
} from './inscripcionesApi';

type Tab = 'inscritos' | 'venta' | 'cambios';
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/**
 * Eventos V1 · «Venta e inscritos» de un evento en el panel.
 * Recepción: inscritos + asistencia con QR. Administrador: además configurar la venta, cancelar, reprogramar y trasladar.
 * La asistencia del evento NO es admisión de tiro (responsivas), ni consumibles ni sellos.
 */
export function AdminEventSales({ event, isAdmin, events }: { event: EventDraft; isAdmin: boolean; events: EventDraft[] }) {
  const [op, setOp] = useState<AdminEventOperation | null | undefined>(undefined);
  const [regs, setRegs] = useState<Registration[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [tab, setTab] = useState<Tab>('inscritos');

  const load = useCallback(async () => {
    if (!event.id) return;
    setError(null);
    try {
      const o = await getAdminEventOperation(event.id);
      setOp(o);
      setRegs(o ? await listEventRegistrations(event.id) : []);
      if (!o && isAdmin) setTab('venta');
    } catch (e) {
      setError(errorText(e, 'No pudimos cargar la venta del evento.'));
    }
  }, [event.id, isAdmin]);

  useEffect(() => {
    setOp(undefined);
    setRegs(null);
    setTab('inscritos');
    void load();
  }, [load]);

  if (error) {
    return (
      <>
        <FormAlert inline>{error}</FormAlert>
        <Button variant="secondary" onClick={() => void load()}>
          Reintentar
        </Button>
      </>
    );
  }
  if (op === undefined) return <p className={shared.muted}>Cargando venta e inscritos…</p>;

  const tabs = [
    { value: 'inscritos' as const, label: `Inscritos${regs ? ` (${regs.length})` : ''}` },
    ...(isAdmin ? [{ value: 'venta' as const, label: 'Configurar venta' }] : []),
    ...(isAdmin && op ? [{ value: 'cambios' as const, label: 'Cancelar o reprogramar' }] : []),
  ];

  return (
    <>
      {op ? (
        <>
          <div className={shared.drawerHeadRow}>
            {op.cancelled ? (
              <StatusBadge tone="danger">Evento cancelado</StatusBadge>
            ) : op.open ? (
              <StatusBadge tone="success">Venta abierta</StatusBadge>
            ) : (
              <StatusBadge tone="neutral">Venta cerrada</StatusBadge>
            )}
            <StatusBadge tone="info">{money(op.price)} por persona</StatusBadge>
          </div>
          <KpiGrid>
            <KpiCard label="Disponibles" value={`${op.available}`} hint={`de ${op.capacity} lugares`} highlight />
            <KpiCard label="Pagadas" value={String(op.paidPeople)} hint={`${op.heldPeople} apartadas sin pagar`} />
            <KpiCard label="Asistencias" value={String(op.attendances)} hint="Pases QR registrados" />
            <KpiCard label="Cobrado" value={money(op.collected)} hint="En este evento" />
          </KpiGrid>
        </>
      ) : (
        <p className={shared.muted}>
          <strong>Evento informativo:</strong> todavía no tiene venta en línea.{' '}
          {isAdmin ? 'Configúrala en «Configurar venta».' : 'Un Administrador puede configurarla.'}
        </p>
      )}

      {tabs.length > 1 && <SegmentedTabs label="Secciones de la venta" value={tab} onChange={setTab} options={tabs} />}

      {tab === 'inscritos' && <Registrations event={event} op={op} regs={regs ?? []} isAdmin={isAdmin} events={events} onChanged={() => void load()} />}
      {tab === 'venta' && isAdmin && <OperationForm event={event} op={op} onSaved={(o) => { setOp(o); setTab('inscritos'); void load(); }} onStale={() => void load()} />}
      {tab === 'cambios' && isAdmin && op && <EventChanges event={event} op={op} onChanged={() => void load()} />}
    </>
  );
}

/* ---------- Inscritos y asistencia ---------- */

function Registrations({ event, op, regs, isAdmin, events, onChanged }: { event: EventDraft; op: AdminEventOperation | null; regs: Registration[]; isAdmin: boolean; events: EventDraft[]; onChanged: () => void }) {
  const [scanning, setScanning] = useState(false);
  const [transferId, setTransferId] = useState<string | null>(null);
  const busy = useRef(false);
  const list = [...regs].sort((a, b) => b.createdUtc.localeCompare(a.createdUtc));
  const paged = usePaged(list, 8);

  async function onCode(qr: string) {
    if (busy.current || !event.id) return;
    busy.current = true;
    setScanning(false);
    try {
      const r = await registerEventAttendance(event.id, crypto.randomUUID(), qr);
      const names = r.participants.filter((p) => p.attendedUtc).map((p) => p.name);
      toast.success(`Asistencia registrada · ${r.eventTitle}${names.length ? ` · ${names.join(', ')}` : ''}`);
      onChanged();
    } catch (e) {
      toast.error(errorText(e, 'No pudimos registrar la asistencia.'));
    } finally {
      busy.current = false;
    }
  }

  return (
    <div className={shared.subsection}>
      {op && !op.cancelled && (
        <Button iconStart={<IconQr size={18} />} onClick={() => setScanning(true)}>
          Registrar asistencia con QR
        </Button>
      )}
      <p className={shared.muted}>La asistencia del evento no registra una visita de tiro, no descuenta consumibles ni da sellos.</p>
      {list.length === 0 ? (
        <p className={shared.muted}>{op ? 'Aún no hay inscripciones.' : 'Sin venta configurada.'}</p>
      ) : (
        <ul className={shared.list}>
          {paged.rows.map((r) => (
            <li key={r.id} className={shared.box}>
              <span className={shared.stack}>
                <strong>
                  {r.quantity} {r.quantity === 1 ? 'persona' : 'personas'} · {money(r.total)}
                </strong>
                {r.participants.map((p) => (
                  <span key={p.id}>
                    {p.name} · N.º {formatNumber(p.number)}
                    {p.attendedUtc ? ' · ✓ asistió' : ''}
                  </span>
                ))}
                {r.originalEventId !== r.eventId && <span>Trasladada desde otro evento</span>}
                {isAdmin && r.state === 'PagadaEventoCancelado' && (
                  <Button variant="secondary" onClick={() => setTransferId(transferId === r.id ? null : r.id)}>
                    Trasladar a otro evento
                  </Button>
                )}
                {transferId === r.id && <TransferForm r={r} events={events.filter((e) => e.id && e.id !== event.id)} onDone={() => { setTransferId(null); onChanged(); }} />}
              </span>
              <StatusBadge tone={REGISTRATION_TONE[r.state]}>{REGISTRATION_LABEL[r.state]}</StatusBadge>
            </li>
          ))}
        </ul>
      )}
      <ListPager {...paged} onChange={paged.setPage} label="Páginas de inscritos" />
      <QrScanner open={scanning} onClose={() => setScanning(false)} onCode={(c) => void onCode(c)} fallback="El pase del evento solo se lee con la cámara (no se puede teclear)." />
    </div>
  );
}

function TransferForm({ r, events, onDone }: { r: Registration; events: EventDraft[]; onDone: () => void }) {
  const [target, setTarget] = useState('');
  const [targetOp, setTargetOp] = useState<AdminEventOperation | null>(null);
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [msg, setMsg] = useState<string | null>(null);
  const opId = useRef(crypto.randomUUID());
  const future = events.filter((e) => e.state === 'Publicado' && e.startUtc && new Date(e.startUtc).getTime() > Date.now());

  useEffect(() => {
    setTargetOp(null);
    setMsg(null);
    if (!target) return;
    void getAdminEventOperation(target).then(
      (o) => {
        setTargetOp(o);
        if (!o) setMsg('Ese evento no tiene venta configurada.');
      },
      (e) => setMsg(errorText(e, 'No pudimos consultar el evento destino.')),
    );
  }, [target]);

  async function submit() {
    if (!targetOp) return setMsg('Elige un evento destino con venta configurada.');
    if (reason.trim().length < 3) return setMsg('Escribe el motivo del traslado.');
    const ok = await confirmDialog({
      title: '¿Trasladar esta inscripción?',
      message: `${r.quantity} ${r.quantity === 1 ? 'persona pasa' : 'personas pasan'} a «${targetOp.title}». No se cobra de nuevo ni se reembolsa nada.`,
      confirmLabel: 'Trasladar',
    });
    if (!ok) return;
    setBusy(true);
    setMsg(null);
    try {
      await transferRegistration(r.id, { operationId: opId.current, version: r.version, targetEventId: targetOp.eventId, targetVersion: targetOp.version, reason });
      toast.success(`Inscripción trasladada a «${targetOp.title}».`);
      onDone();
    } catch (e) {
      setMsg(errorText(e, 'No pudimos trasladar la inscripción.'));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className={shared.subsection}>
      {msg && <FormAlert inline>{msg}</FormAlert>}
      <SelectField
        label="Evento destino"
        hint="Solo eventos publicados y futuros. Debe tener el mismo precio por persona, cupo suficiente y condiciones compatibles."
        value={target}
        placeholder="Elige un evento…"
        onChange={(e) => setTarget(e.target.value)}
        options={future.map((e) => ({ value: e.id!, label: `${e.title} · ${eventWhen(e.startUtc!, e.endUtc!)}` }))}
      />
      {targetOp && (
        <p className={shared.muted}>
          {money(targetOp.price)} por persona · {targetOp.available} lugares disponibles{targetOp.price !== r.total / r.quantity ? ' · ⚠ el precio no coincide: la API lo rechazará' : ''}
        </p>
      )}
      <TextareaField label="Motivo" rows={2} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} placeholder="Destino acordado con el comprador tras la cancelación" />
      <Button loading={busy} disabled={!targetOp} onClick={() => void submit()}>
        Confirmar traslado
      </Button>
    </div>
  );
}

/* ---------- Configurar venta ---------- */

function OperationForm({ event, op, onSaved, onStale }: { event: EventDraft; op: AdminEventOperation | null; onSaved: (o: AdminEventOperation) => void; onStale: () => void }) {
  const [lanes, setLanes] = useState<Lane[] | null>(null);
  const [d, setD] = useState(() => ({
    capacity: String(op?.capacity ?? 20),
    price: op ? String(op.price) : '',
    minAge: String(op?.minAge ?? 18),
    acceptsMinors: op?.acceptsMinors ?? false,
    groupLimit: String(op?.groupLimit ?? 5),
    holdMinutes: String(op?.holdMinutes ?? 5),
    open: op?.open ?? false,
    laneIds: op?.laneIds ?? [],
  }));
  const [busy, setBusy] = useState(false);
  const [msg, setMsg] = useState<string | null>(null);
  const committed = Boolean(op && (op.paidPeople > 0 || op.heldPeople > 0));

  useEffect(() => {
    void getLanes().then(
      (l) => setLanes([...l].sort((a, b) => a.numero - b.numero)),
      () => setLanes([]),
    );
  }, []);

  const int = (v: string) => (/^\d+$/.test(v.trim()) ? Number(v) : NaN);

  const started = Boolean(event.startUtc && new Date(event.startUtc).getTime() <= Date.now());
  /** Errores de validación: alerta visible aunque el formulario sea largo (el botón queda abajo). */
  const invalid = (text: string) => {
    setMsg(null);
    toast.error(text);
  };

  async function save() {
    if (!event.id) return;
    if (started) return invalid('El evento ya empezó o terminó: la API no permite configurar su venta.');
    const capacity = int(d.capacity);
    const price = Number(d.price.replace(',', '.'));
    const minAge = int(d.minAge);
    const groupLimit = int(d.groupLimit);
    const holdMinutes = int(d.holdMinutes);
    if (!(capacity >= 1 && capacity <= 100000)) return invalid('El cupo va de 1 a 100,000 personas.');
    if (!(price > 0) || !/^\d+([.,]\d{1,2})?$/.test(d.price.trim())) return invalid('Escribe un precio por persona mayor a 0 (no hay eventos gratuitos).');
    if (!(minAge >= 0 && minAge <= 120)) return invalid('La edad mínima va de 0 a 120.');
    if (!(groupLimit >= 1 && groupLimit <= 100)) return invalid('El máximo por inscripción va de 1 a 100.');
    if (groupLimit > capacity) return invalid('El máximo por inscripción no puede ser mayor que el cupo.');
    if (!(holdMinutes >= 1 && holdMinutes <= 9)) return invalid('El apartado para pagar va de 1 a 9 minutos.');
    if (!d.acceptsMinors && minAge < 18) return invalid('Si no se aceptan menores, la edad mínima debe ser 18 o más.');
    setBusy(true);
    setMsg(null);
    const input: OperationInput = { version: op?.version ?? null, capacity, price, minAge, acceptsMinors: d.acceptsMinors, groupLimit, holdMinutes, open: d.open, laneIds: d.laneIds };
    try {
      const saved = await saveEventOperation(event.id, input);
      toast.success(saved.open ? 'Venta guardada: las inscripciones están abiertas.' : 'Venta guardada (inscripciones cerradas).');
      onSaved(saved);
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) onStale();
      setMsg(errorText(e, 'No pudimos guardar la venta.'));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className={shared.subsection}>
      {started && <FormAlert inline>Este evento ya empezó o terminó: su venta ya no se puede configurar.</FormAlert>}
      {committed && <p className={shared.muted}>Ya hay lugares apartados o pagados: precio, cupo y condiciones quedan protegidos por la API. Sí puedes abrir o cerrar la venta.</p>}
      <div className={shared.grid2}>
        <TextField label="Precio por persona (MXN)" inputMode="decimal" placeholder="350" value={d.price} onChange={(e) => setD({ ...d, price: e.target.value.replace(/[^\d.,]/g, '') })} />
        <TextField label="Cupo (personas)" inputMode="numeric" value={d.capacity} onChange={(e) => setD({ ...d, capacity: e.target.value.replace(/\D/g, '') })} />
      </div>
      <div className={shared.grid2}>
        <TextField label="Edad mínima" inputMode="numeric" value={d.minAge} onChange={(e) => setD({ ...d, minAge: e.target.value.replace(/\D/g, '') })} />
        <TextField label="Máximo por inscripción" hint="Personas por compra." inputMode="numeric" value={d.groupLimit} onChange={(e) => setD({ ...d, groupLimit: e.target.value.replace(/\D/g, '') })} />
      </div>
      <TextField
        label="Minutos para pagar"
        hint="De 1 a 9. Tiempo que se apartan los lugares mientras el cliente paga."
        inputMode="numeric"
        value={d.holdMinutes}
        onChange={(e) => setD({ ...d, holdMinutes: e.target.value.replace(/\D/g, '').slice(0, 1) })}
      />
      <Switch label="Acepta menores (inscritos por su tutor)" showLabel checked={d.acceptsMinors} onChange={(acceptsMinors) => setD({ ...d, acceptsMinors })} />
      <Switch label="Inscripciones abiertas" showLabel checked={d.open} onChange={(open) => setD({ ...d, open })} />
      <fieldset className={shared.fieldset}>
        <legend className={shared.subTitle}>Líneas de tiro que ocupa</legend>
        <p className={shared.muted}>Se bloquean durante todo el evento para las reservas normales. Déjalas vacías si el evento no usa líneas.</p>
        {lanes === null ? (
          <p className={shared.muted}>Cargando líneas…</p>
        ) : (
          <div className={shared.grid2}>
            {lanes.map((l) => (
              <Checkbox
                key={l.id}
                label={`${l.nombre || `Línea ${l.numero}`}${l.activa ? '' : ' (inactiva)'}`}
                checked={d.laneIds.includes(l.id)}
                disabled={!l.activa && !d.laneIds.includes(l.id)}
                onChange={(e) => setD({ ...d, laneIds: e.target.checked ? [...d.laneIds, l.id] : d.laneIds.filter((x) => x !== l.id) })}
              />
            ))}
          </div>
        )}
      </fieldset>
      {msg && <FormAlert>{msg}</FormAlert>}
      <Button size="lg" loading={busy} disabled={started} onClick={() => void save()}>
        {op ? 'Guardar venta' : 'Activar venta del evento'}
      </Button>
    </div>
  );
}

/* ---------- Cancelar o reprogramar ---------- */

function EventChanges({ event, op, onChanged }: { event: EventDraft; op: AdminEventOperation; onChanged: () => void }) {
  const [reason, setReason] = useState('');
  const [start, setStart] = useState(event.startUtc ? toClubInput(event.startUtc) : '');
  const [end, setEnd] = useState(event.endUtc ? toClubInput(event.endUtc) : '');
  const [busy, setBusy] = useState<'cancel' | 'move' | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const cancelOp = useRef(crypto.randomUUID());
  const moveOp = useRef(crypto.randomUUID());

  if (op.cancelled) return <p className={shared.muted}>Este evento ya está cancelado. Las inscripciones pagadas se trasladan desde la pestaña «Inscritos».</p>;

  async function doCancel() {
    if (!event.id) return;
    if (reason.trim().length < 3) return setMsg('Escribe el motivo (mínimo 3 caracteres).');
    const ok = await confirmDialog({
      title: `¿Cancelar «${op.title}»?`,
      message: 'Se cierran las ventas y se liberan sus líneas. Los pagos se conservan (no hay reembolso automático): las inscripciones pagadas quedan para traslado.',
      confirmLabel: 'Cancelar evento',
      cancelLabel: 'No',
      tone: 'danger',
    });
    if (!ok) return;
    setBusy('cancel');
    setMsg(null);
    try {
      await cancelEvent(event.id, { operationId: cancelOp.current, version: op.version, reason });
      toast.success('Evento cancelado.');
      onChanged();
    } catch (e) {
      setMsg(errorText(e, 'No pudimos cancelar el evento.'));
    } finally {
      setBusy(null);
    }
  }

  async function doMove() {
    if (!event.id) return;
    if (!start || !end || end <= start) return setMsg('Elige el nuevo inicio y un fin posterior.');
    if (new Date(fromClubInput(start)).getTime() <= Date.now()) return setMsg('La nueva fecha debe ser futura.');
    if (reason.trim().length < 3) return setMsg('Escribe el motivo (mínimo 3 caracteres).');
    const ok = await confirmDialog({
      title: '¿Reprogramar el evento?',
      message: `Nueva fecha: ${eventWhen(new Date(fromClubInput(start)).toISOString(), new Date(fromClubInput(end)).toISOString())}. Se conservan inscripciones y pagos, y se mueven los bloqueos de líneas.`,
      confirmLabel: 'Reprogramar',
    });
    if (!ok) return;
    setBusy('move');
    setMsg(null);
    try {
      await rescheduleEvent(event.id, { operationId: moveOp.current, version: op.version, reason, startUtc: new Date(fromClubInput(start)).toISOString(), endUtc: new Date(fromClubInput(end)).toISOString() });
      toast.success('Evento reprogramado.');
      moveOp.current = crypto.randomUUID();
      onChanged();
    } catch (e) {
      setMsg(errorText(e, 'No pudimos reprogramar el evento.'));
    } finally {
      setBusy(null);
    }
  }

  return (
    <div className={shared.subsection}>
      {msg && <FormAlert>{msg}</FormAlert>}
      <TextareaField label="Motivo del cambio" rows={2} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} placeholder="Ej. Clima, falta de instructor…" />
      <h3 className={shared.subTitle}>Reprogramar</h3>
      <div className={shared.grid2}>
        <TextField label="Nuevo inicio (hora del club)" type="datetime-local" value={start} onChange={(e) => setStart(e.target.value)} />
        <TextField label="Nuevo fin (hora del club)" type="datetime-local" value={end} min={start || undefined} onChange={(e) => setEnd(e.target.value)} />
      </div>
      <Button variant="secondary" loading={busy === 'move'} disabled={busy !== null} onClick={() => void doMove()}>
        Reprogramar evento
      </Button>
      <h3 className={shared.subTitle}>Cancelar</h3>
      <p className={shared.muted}>Solo antes del inicio y sin pagos en verificación. Las inscripciones pagadas se trasladan después a otro evento con el mismo precio.</p>
      <Button variant="secondary" loading={busy === 'cancel'} disabled={busy !== null} onClick={() => void doCancel()}>
        Cancelar evento
      </Button>
    </div>
  );
}
