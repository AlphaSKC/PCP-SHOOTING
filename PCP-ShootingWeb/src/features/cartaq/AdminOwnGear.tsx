import { useCallback, useEffect, useRef, useState } from 'react';
import { Button, Checkbox, Chip, ChipGroup, FormAlert, StatusBadge, TextField } from '@/components/ui';
import { when } from '@/features/admin/format';
import { ApiError } from '@/lib/api';
import { toast } from '@/lib/toast';
import shared from '@/pages/admin/AdminShared.module.css';
import styles from './AdminOwnGear.module.css';
import {
  DESCRIPTION_MAX,
  GEAR_BADGE,
  IDENTIFIER_MAX,
  declareGear,
  getVisitGear,
  listGear,
  registerGear,
  reviewGear,
  type Gear,
  type GearEntry,
} from './equipoApi';

type Person = { participantId: string; personId: string; name: string; lane: number };
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/**
 * B02 · equipo propio en la ficha de una reserva pagada (Administrador y Recepción). Por participante con matrícula:
 * declarar el equipo que trae (registrado o nuevo) y revisarlo en persona: coincide con el registrado y cumple la
 * condición del club (menos de 140 J). Una declaración pendiente o rechazada bloquea la llegada en el servidor.
 */
export function AdminOwnGear({ reservationId, people, locked, onChanged }: { reservationId: string; people: Person[]; locked: boolean; onChanged: () => void }) {
  if (people.length === 0) return null;
  return (
    <div className={shared.subsection}>
      <h3 className={shared.subTitle}>Equipo propio</h3>
      <p className={shared.muted}>Solo si el participante trae su propio rifle. La revisión es por visita, aunque el equipo ya se haya revisado antes.</p>
      <ul className={shared.list}>
        {people.map((p) => (
          <ParticipantGear key={p.participantId} reservationId={reservationId} person={p} locked={locked} onChanged={onChanged} />
        ))}
      </ul>
    </div>
  );
}

function ParticipantGear({ reservationId, person, locked, onChanged }: { reservationId: string; person: Person; locked: boolean; onChanged: () => void }) {
  const [history, setHistory] = useState<GearEntry[] | null>(null);
  const [gear, setGear] = useState<Gear[]>([]);
  const [state, setState] = useState<'loading' | 'ready' | 'pending' | 'error'>('loading');
  const [mode, setMode] = useState<'declare' | 'review' | null>(null);
  const [pick, setPick] = useState<string | 'nuevo'>('');
  const [identifier, setIdentifier] = useState('');
  const [description, setDescription] = useState('');
  const [matches, setMatches] = useState(false);
  const [meets, setMeets] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  // Reintento seguro: misma acción y contenido = mismo idOperacion.
  const ops = useRef(new Map<string, string>());
  const opFor = (key: string) => {
    let id = ops.current.get(key);
    if (!id) ops.current.set(key, (id = crypto.randomUUID()));
    return id;
  };

  const load = useCallback(async () => {
    try {
      const [h, g] = await Promise.all([getVisitGear(reservationId, person.participantId), listGear(person.personId)]);
      setHistory(h);
      setGear(g);
      setState('ready');
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) return setState('pending');
      setError(errorText(e, 'No pudimos consultar el equipo.'));
      setState('error');
    }
  }, [reservationId, person.participantId, person.personId]);

  useEffect(() => {
    void load();
  }, [load]);

  const latest = history?.[0] ?? null;
  const gearName = (id: string) => {
    const g = gear.find((x) => x.id === id);
    return g ? `${g.identifier} · ${g.description}` : 'Equipo registrado';
  };

  async function run(key: string, task: (op: string) => Promise<unknown>, success: string) {
    setBusy(true);
    setError(null);
    try {
      await task(opFor(key));
      ops.current.delete(key);
      toast.success(success);
      setMode(null);
      setMatches(false);
      setMeets(false);
      setIdentifier('');
      setDescription('');
      await load();
      onChanged();
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        ops.current.delete(key);
        await load();
      }
      setError(errorText(e, 'No pudimos guardar.'));
    } finally {
      setBusy(false);
    }
  }

  function declare() {
    if (pick === 'nuevo') {
      if (!identifier.trim() || !description.trim()) return setError('Escribe el identificador (número de serie) y una descripción breve.');
      // El alta del equipo tiene su propia operación (sin versión): si luego falla la declaración, al reintentar no se
      // registra otra vez; el equipo nuevo queda elegido y solo se repite la declaración.
      const regKey = `registro-${identifier.trim().toUpperCase()}-${description.trim()}`;
      return void run(
        `nuevo-${regKey}-${latest?.version ?? ''}`,
        async (op) => {
          const g = await registerGear(person.personId, opFor(regKey), identifier, description);
          setGear((list) => (list.some((x) => x.id === g.id) ? list : [...list, g]));
          setPick(g.id);
          await declareGear(reservationId, person.participantId, op, g.id, latest?.version);
        },
        'Equipo registrado y declarado para esta visita.',
      );
    }
    if (!pick) return setError('Elige el equipo que trae.');
    void run(`declara-${pick}-${latest?.version ?? ''}`, (op) => declareGear(reservationId, person.participantId, op, pick, latest?.version), 'Equipo declarado: falta la revisión presencial.');
  }

  function review(approve: boolean) {
    if (!latest) return;
    const m = approve ? true : matches;
    const c = approve ? true : meets;
    void run(`revision-${latest.version}-${m}-${c}`, (op) => reviewGear(reservationId, person.participantId, op, latest.version, m, c), approve ? 'Equipo aprobado.' : 'Equipo rechazado: la llegada queda bloqueada.');
  }

  return (
    <li className={styles.person}>
      <strong>
        Línea {person.lane} · {person.name}
      </strong>
      {state === 'pending' ? (
        <span className={styles.note}>Pendiente: la API publicada todavía no tiene el registro de equipo propio.</span>
      ) : state === 'loading' ? (
        <span className={styles.note}>Consultando…</span>
      ) : state === 'error' ? (
        <>
          <FormAlert inline>{error}</FormAlert>
          <Button variant="secondary" onClick={() => void load()}>
            Reintentar
          </Button>
        </>
      ) : (
        <>
          {latest ? (
            <span className={styles.note}>
              <StatusBadge tone={GEAR_BADGE[latest.state].tone}>{GEAR_BADGE[latest.state].label}</StatusBadge> {gearName(latest.gearId)} · {when(latest.dateUtc)}
              {latest.state === 'Rechazada' && ` · ${latest.matches === false ? 'no coincide con el registrado' : 'no cumple la condición del club'}`}
            </span>
          ) : (
            <span className={styles.note}>Sin equipo propio declarado.</span>
          )}
          {error && <FormAlert>{error}</FormAlert>}

          {!locked && mode === null && (
            <div className={styles.actions}>
              <Button variant="secondary" onClick={() => { setMode('declare'); setPick(gear[0]?.id ?? 'nuevo'); setError(null); }}>
                {latest ? 'Cambiar equipo' : 'Declarar equipo'}
              </Button>
              {latest?.state === 'Pendiente' && (
                <Button onClick={() => { setMode('review'); setError(null); }}>Revisar</Button>
              )}
            </div>
          )}

          {mode === 'declare' && (
            <div className={styles.form}>
              <ChipGroup label="Equipo que trae">
                {gear.map((g) => (
                  <Chip key={g.id} selected={pick === g.id} onClick={() => setPick(g.id)}>
                    {g.identifier}
                  </Chip>
                ))}
                <Chip selected={pick === 'nuevo'} onClick={() => setPick('nuevo')}>
                  Registrar otro
                </Chip>
              </ChipGroup>
              {pick === 'nuevo' ? (
                <>
                  <TextField label="Identificador" hint="Número de serie o marca visible. Se guarda en mayúsculas." maxLength={IDENTIFIER_MAX} value={identifier} onChange={(e) => setIdentifier(e.target.value)} />
                  <TextField label="Descripción" placeholder="Rifle PCP calibre .22, culata negra" maxLength={DESCRIPTION_MAX} value={description} onChange={(e) => setDescription(e.target.value)} />
                </>
              ) : (
                pick && <span className={styles.note}>{gearName(pick)}</span>
              )}
              <div className={styles.actions}>
                <Button loading={busy} onClick={declare}>
                  Declarar para esta visita
                </Button>
                <Button variant="text" disabled={busy} onClick={() => setMode(null)}>
                  Cancelar
                </Button>
              </div>
            </div>
          )}

          {mode === 'review' && latest && (
            <div className={styles.form}>
              <span className={styles.note}>Revisa el equipo en persona: {gearName(latest.gearId)}.</span>
              <Checkbox label="Coincide con el equipo registrado" checked={matches} onChange={(e) => setMatches(e.target.checked)} />
              <Checkbox label="Cumple la condición del club: menos de 140 julios" checked={meets} onChange={(e) => setMeets(e.target.checked)} />
              <div className={styles.actions}>
                <Button loading={busy} disabled={!matches || !meets} onClick={() => review(true)}>
                  Aprobar
                </Button>
                <Button variant="secondary" loading={busy} disabled={matches && meets} onClick={() => review(false)}>
                  Rechazar
                </Button>
                <Button variant="text" disabled={busy} onClick={() => setMode(null)}>
                  Cancelar
                </Button>
              </div>
            </div>
          )}
        </>
      )}
    </li>
  );
}
