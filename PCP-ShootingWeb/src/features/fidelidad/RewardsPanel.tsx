import { useEffect, useMemo, useRef, useState } from 'react';
import { Link } from 'react-router';
import { Button, FormAlert, LineMap, ListPager, StatusBadge, TextField, type ShootingLine } from '@/components/ui';
import { usePaged } from '@/lib/usePaged';
import { IconStar } from '@/components/icons/icons';
import { getCounterAvailability } from '@/features/admin/reservasAdminApi';
import { DayPicker, TimePicker } from '@/features/reservas/components/SlotPickers';
import { clubDate, getBookableDays, getBookingWindow, type ApiDay, type ApiReservation, type LaneState } from '@/features/reservas/reservasApi';
import { useAsync } from '@/features/reservas/useAsync';
import { birthLabel, todayClub } from '@/features/clientes/api';
import { ApiError } from '@/lib/api';
import { redeemReward, type Reward } from './premiosApi';
import { stampDay } from './paquetesApi';
import styles from './RewardsPanel.module.css';

/** Quién recibe el premio. Los nacimientos conocidos se envían tal cual; si faltan, se piden. */
export type RewardHolder = {
  name: string;
  kind: 'Adulto' | 'Menor';
  birth: string | null;
  /** Solo menores: nacimiento del tutor (perfil adulto). */
  tutorBirth?: string | null;
};

const LANE_LABEL: Record<LaneState, string | undefined> = {
  Libre: undefined,
  Inactiva: 'Inactiva',
  Bloqueada: 'Bloqueada',
  Apartada: 'Ocupada',
  FueraDeAnticipacion: 'No disp.',
};

const shortDay = new Intl.DateTimeFormat('es-MX', { weekday: 'short', day: 'numeric', month: 'short', timeZone: 'UTC' });
const dayText = (d: string) => shortDay.format(new Date(`${d}T12:00:00Z`)).replace(/\./g, '');

/**
 * F32.3.5 · Premios del beneficiario: los disponibles con «Canjear» (elige día, hora y una línea → reserva gratis)
 * y los ya canjeados. `staff` = Administrador/Recepción en la ficha (usa la disponibilidad de mostrador).
 */
export function RewardsPanel({
  rewards,
  holder,
  staff,
  onChanged,
  readOnly = false,
  redeemEnabled = true,
}: {
  rewards: Reward[];
  holder: RewardHolder;
  staff?: boolean;
  onChanged: () => void;
  /** Solo consulta: sin «Canjear». */
  readOnly?: boolean;
  /** 15 dic: `canjesHabilitados` del servidor; false = canje pausado (se ocultan los botones). */
  redeemEnabled?: boolean;
}) {
  const [open, setOpen] = useState<string | null>(null);
  const [done, setDone] = useState<ApiReservation | null>(null);
  const pending = rewards.filter((r) => !r.reservationId);
  const used = rewards.filter((r) => r.reservationId);
  // Listas largas: 3 por página.
  const pendingPaged = usePaged(pending, 3);
  const usedPaged = usePaged(used, 3);
  if (rewards.length === 0 && !done) return null;

  return (
    <div className={styles.panel}>
      <h4 className={styles.title}>
        <IconStar size={18} aria-hidden="true" /> {pending.length > 0 ? `Premios disponibles (${pending.length})` : 'Premios'}
      </h4>
      {done && <RedeemDone reservation={done} staff={staff} onClose={() => setDone(null)} />}
      {pending.length > 0 && !redeemEnabled && !readOnly && <p className={styles.muted}>El canje de premios está pausado por el club por ahora. Tus premios se conservan.</p>}
      {pending.length > 0 && (
        <ul className={styles.list}>
          {pendingPaged.rows.map((r) => (
            <li key={r.id} className={styles.reward}>
              <div className={styles.rewardHead}>
                <span className={styles.rewardText}>
                  <strong>{r.packageName} gratis</strong>
                  <span>
                    Ganado el {stampDay(r.generatedUtc)} con {r.required} sellos{r.test ? ' · prueba (Sandbox)' : ''}
                  </span>
                </span>
                {!readOnly && redeemEnabled && open !== r.id && (
                  <Button onClick={() => setOpen(r.id)}>
                    Canjear
                  </Button>
                )}
              </div>
              {open === r.id && (
                <RedeemForm
                  reward={r}
                  holder={holder}
                  staff={staff}
                  onCancel={() => setOpen(null)}
                  onDone={(res) => {
                    setOpen(null);
                    setDone(res);
                    onChanged();
                  }}
                  onStale={onChanged}
                />
              )}
            </li>
          ))}
        </ul>
      )}
      <ListPager {...pendingPaged} onChange={pendingPaged.setPage} label="Páginas de premios disponibles" />
      {used.length > 0 && <h5 className={styles.subTitle}>Canjeados ({used.length})</h5>}
      {used.length > 0 && (
        <ul className={styles.list}>
          {usedPaged.rows.map((r) => (
            <li key={r.id} className={styles.usedRow}>
              <span className={styles.rewardText}>
                <strong>{r.packageName}</strong>
                <span>Canjeado el {r.redeemedUtc ? stampDay(r.redeemedUtc) : '—'}</span>
              </span>
              {!staff && r.reservationId ? (
                <Link to={`/reservar/confirmacion/${r.reservationId}`} className={styles.link}>
                  Ver reserva
                </Link>
              ) : (
                <StatusBadge tone="neutral">Canjeado</StatusBadge>
              )}
            </li>
          ))}
        </ul>
      )}
      <ListPager {...usedPaged} onChange={usedPaged.setPage} label="Páginas de premios canjeados" />
    </div>
  );
}

function RedeemDone({ reservation: r, staff, onClose }: { reservation: ApiReservation; staff?: boolean; onClose: () => void }) {
  const lane = r.participantes[0]?.numeroLinea;
  return (
    <div className={styles.done} role="status">
      <p>
        <strong>Reserva gratis confirmada.</strong> {r.nombrePaquete} · {dayText(r.fecha)} · {r.hora.slice(0, 5)}
        {lane ? ` · Línea ${lane}` : ''}
      </p>
      <div className={styles.doneActions}>
        {staff ? (
          <Link to={`/admin/reservas?fecha=${r.fecha}&reserva=${r.id}`} className={styles.link}>
            Ver en Reservas
          </Link>
        ) : (
          <Link to={`/reservar/confirmacion/${r.id}`} className={styles.link}>
            Ver mi reserva y código QR
          </Link>
        )}
        <Button variant="text" onClick={onClose}>
          Cerrar
        </Button>
      </div>
    </div>
  );
}

/** Días con turnos: web = ventana pública; personal = desde hoy (mostrador omite la anticipación mínima). */
async function loadDays(packageId: string, staff: boolean): Promise<ApiDay[]> {
  if (!staff) return getBookableDays(packageId, 1);
  const w = await getBookingWindow();
  const dates: string[] = [];
  for (let i = 0; i < 31; i++) {
    const d = clubDate(i);
    if (d > w.ultimaFecha) break;
    dates.push(d);
  }
  const days = await Promise.all(dates.map((d) => getCounterAvailability(packageId, d, 1).then((x) => x.day)));
  return days.filter((d) => d.diaAbierto && d.horarios.length > 0);
}

function RedeemForm(props: { reward: Reward; holder: RewardHolder; staff?: boolean; onCancel: () => void; onDone: (r: ApiReservation) => void; onStale: () => void }) {
  const { reward, holder, staff = false, onCancel, onDone, onStale } = props;
  const [refresh, setRefresh] = useState(0);
  const days = useAsync(() => loadDays(reward.packageId, staff), [reward.packageId, staff, refresh]);
  const [date, setDate] = useState<string | null>(null);
  const [time, setTime] = useState<string | null>(null);
  const [laneId, setLaneId] = useState<string | null>(null);
  const [birth, setBirth] = useState(holder.birth ?? '');
  const [tutorBirth, setTutorBirth] = useState(holder.tutorBirth ?? '');
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  // Mismo idOperacion mientras los datos no cambien: un reintento tras perder la conexión devuelve el mismo recibo.
  const op = useRef<{ sig: string; id: string } | null>(null);
  const minor = holder.kind === 'Menor';

  const day = days.data?.find((d) => d.fecha === date);
  const slot = day?.horarios.find((h) => h.hora.slice(0, 5) === time);
  const lane = slot?.lineas.find((l) => l.id === laneId && l.disponible);

  useEffect(() => {
    if (laneId && slot && !slot.lineas.some((l) => l.id === laneId && l.disponible)) setLaneId(null);
  }, [slot, laneId]);

  const pickerDays = useMemo(
    () =>
      (days.data ?? []).map((x) => ({
        date: x.fecha,
        slots: x.horarios.map((h) => ({ time: h.hora.slice(0, 5), full: !h.disponible, label: h.disponible ? undefined : 'No disponible' })),
      })),
    [days.data],
  );
  const lines: ShootingLine[] = (slot?.lineas ?? []).map((l) => ({ number: l.numero, status: l.disponible ? 'available' : 'occupied', label: LANE_LABEL[l.estado] }));

  async function submit() {
    if (!date) return setError('Elige un día.');
    if (!time) return setError('Elige un horario.');
    if (!lane) return setError('Elige una línea.');
    if (!birth || birth > todayClub()) return setError(minor ? 'Escribe la fecha de nacimiento del menor.' : 'Escribe la fecha de nacimiento del titular.');
    if (minor && !tutorBirth) return setError('Escribe la fecha de nacimiento del tutor.');
    setError(null);
    const sig = [reward.id, reward.version, lane.id, date, time, birth, minor ? tutorBirth : ''].join('|');
    if (op.current?.sig !== sig) op.current = { sig, id: crypto.randomUUID() };
    setSaving(true);
    try {
      const r = await redeemReward(
        reward.id,
        { operationId: op.current.id, version: reward.version, laneId: lane.id, date, time, birth, tutorBirth: minor ? tutorBirth : null },
        staff,
      );
      onDone(r.reservation);
    } catch (e) {
      const msg = e instanceof ApiError ? e.message : 'No pudimos canjear el premio. Revisa tu conexión e intenta de nuevo: no se duplicará.';
      if (e instanceof ApiError && e.status === 409) {
        // Turno ocupado, premio ya canjeado o canje apagado: se conserva el premio y se recarga todo.
        op.current = null;
        setLaneId(null);
        setRefresh((n) => n + 1);
        onStale();
      }
      setError(msg);
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className={styles.form}>
      <p className={styles.muted}>
        Reserva gratis para <strong>{holder.name}</strong>: 1 persona, 1 línea. Sin pago.
      </p>
      {error && <FormAlert>{error}</FormAlert>}
      {days.loading && !days.data ? (
        <p className={styles.muted}>Buscando horarios…</p>
      ) : days.error ? (
        <FormAlert inline>No pudimos consultar la disponibilidad.</FormAlert>
      ) : pickerDays.length === 0 ? (
        <p className={styles.muted}>No hay horarios disponibles en los próximos días.</p>
      ) : (
        <>
          <div className={styles.group}>
            <span className={styles.label}>Día</span>
            <DayPicker
              days={pickerDays}
              value={date}
              onChange={(d) => {
                setDate(d);
                setTime(null);
                setLaneId(null);
              }}
            />
          </div>
          {day && (
            <div className={styles.group}>
              <span className={styles.label}>Hora</span>
              <TimePicker
                slots={pickerDays.find((x) => x.date === day.fecha)?.slots ?? []}
                value={time}
                onChange={(t) => {
                  setTime(t);
                  setLaneId(null);
                }}
              />
            </div>
          )}
          {slot && (
            <LineMap
              title="Elige 1 línea"
              lines={lines}
              selected={lane?.numero ?? null}
              onSelect={(n) => setLaneId(slot.lineas.find((l) => l.numero === n && l.disponible)?.id ?? null)}
            />
          )}
        </>
      )}

      <div className={styles.births}>
        {holder.birth ? (
          <p className={styles.muted}>Nacimiento {minor ? 'del menor' : 'del titular'}: {birthLabel(holder.birth)}</p>
        ) : (
          <TextField
            label={minor ? 'Fecha de nacimiento del menor' : staff ? 'Fecha de nacimiento del titular' : 'Tu fecha de nacimiento'}
            type="date"
            max={todayClub()}
            value={birth}
            onChange={(e) => setBirth(e.target.value)}
            hint={staff ? 'Pídela al cliente: se compara con su perfil.' : undefined}
          />
        )}
        {minor &&
          (holder.tutorBirth ? (
            <p className={styles.muted}>Nacimiento del tutor: {birthLabel(holder.tutorBirth)}</p>
          ) : (
            <TextField
              label="Fecha de nacimiento del tutor"
              type="date"
              max={todayClub()}
              value={tutorBirth}
              onChange={(e) => setTutorBirth(e.target.value)}
              hint="Debe coincidir con el perfil del tutor."
            />
          ))}
      </div>

      <div className={styles.actions}>
        <Button variant="secondary" onClick={onCancel} disabled={saving}>
          Cancelar
        </Button>
        <Button onClick={() => void submit()} loading={saving} disabled={!lane}>
          Confirmar reserva gratis
        </Button>
      </div>
    </div>
  );
}
