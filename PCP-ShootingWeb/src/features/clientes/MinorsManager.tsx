import { useState } from 'react';
import { Button, FormAlert, ListPager, StatusBadge, Switch, TextField } from '@/components/ui';
import { usePaged } from '@/lib/usePaged';
import { ApiError } from '@/lib/api';
import { NAME_MAX, ageToday, birthLabel, formatNumber, minorProblem, todayClub, type MinorInput, type MinorUpdate, type Person } from './api';
import styles from './Clientes.module.css';

type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);
type Draft = { name: string; birth: string; active: boolean; op: string };
const blank = (): Draft => ({ name: '', birth: '', active: true, op: crypto.randomUUID() });

/**
 * Lista y formularios de menores (F32.3.1). Lo usan el perfil (rutas propias) y la ficha del cliente (rutas asistidas).
 * Cada formulario conserva su idOperacion hasta guardar; tras guardar o ante 409 se vuelve a consultar (`reload`).
 */
export function MinorsManager({
  minors,
  canAdd,
  addHint,
  onCreate,
  onUpdate,
  reload,
  readOnly = false,
}: {
  minors: Person[];
  canAdd: boolean;
  /** Por qué no se puede agregar todavía (p. ej., falta la fecha del tutor). */
  addHint?: string;
  onCreate: (m: MinorInput) => Promise<unknown>;
  onUpdate: (id: string, m: MinorUpdate) => Promise<unknown>;
  reload: () => Promise<void>;
  /** Solo consulta (ficha en modo «Ver»): sin Editar ni Agregar. */
  readOnly?: boolean;
}) {
  const [editing, setEditing] = useState<string | 'new' | null>(null);
  const [draft, setDraft] = useState<Draft>(blank);
  const [msg, setMsg] = useState<Msg>(null);
  const [busy, setBusy] = useState(false);
  // 3 por página para no saturar (perfil y ficha del cliente).
  const paged = usePaged(minors, 3);

  function startNew() {
    setDraft(blank());
    setEditing('new');
    setMsg(null);
  }
  function startEdit(p: Person) {
    setDraft({ name: p.name, birth: p.birth ?? '', active: p.active, op: crypto.randomUUID() });
    setEditing(p.id);
    setMsg(null);
  }

  async function onSave() {
    const problem = draft.active || editing === 'new' ? minorProblem(draft.name, draft.birth) : null;
    if (problem) return setMsg({ tone: 'error', text: problem });
    const target = editing === 'new' ? null : minors.find((m) => m.id === editing);
    setBusy(true);
    setMsg(null);
    try {
      if (!target) await onCreate({ operationId: draft.op, name: draft.name, birth: draft.birth });
      else await onUpdate(target.id, { operationId: draft.op, version: target.version, name: draft.name, birth: draft.birth, active: draft.active });
      setEditing(null);
      await reload();
    } catch (e) {
      // Error de la API (no de red): la operación no se aplicó → otra clave para el siguiente intento.
      if (e instanceof ApiError && e.status !== 0) setDraft((d) => ({ ...d, op: crypto.randomUUID() }));
      if (e instanceof ApiError && e.status === 409) await reload();
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos guardar los datos del menor.') });
    } finally {
      setBusy(false);
    }
  }

  const form = (
    <div className={styles.form}>
      {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
      <div className={styles.formRow}>
        <TextField label="Nombre completo" maxLength={NAME_MAX} value={draft.name} onChange={(e) => setDraft({ ...draft, name: e.target.value })} />
        <TextField label="Fecha de nacimiento" type="date" max={todayClub()} value={draft.birth} onChange={(e) => setDraft({ ...draft, birth: e.target.value })} />
      </div>
      {editing !== 'new' && (
        <Switch label="Activo (aparece al reservar)" showLabel checked={draft.active} disabled={busy} onChange={(active) => setDraft({ ...draft, active })} />
      )}
      <div className={styles.actions}>
        <Button variant="secondary" disabled={busy} onClick={() => { setEditing(null); setMsg(null); }}>
          Cancelar
        </Button>
        <Button loading={busy} disabled={busy} onClick={() => void onSave()}>
          {editing === 'new' ? 'Registrar menor' : 'Guardar cambios'}
        </Button>
      </div>
    </div>
  );

  return (
    <div className={styles.minors}>
      {minors.length === 0 && editing !== 'new' && <p className={styles.muted}>Aún no hay menores registrados.</p>}
      {minors.length > 0 && (
        <ul className={styles.list}>
          {paged.rows.map((m) => (
            <li key={m.id} className={styles.item}>
              {editing === m.id ? (
                form
              ) : (
                <>
                  <span className={styles.itemText}>
                    <strong>{m.name}</strong>
                    <span className={styles.muted}>
                      N.º {formatNumber(m.number)}
                      {m.birth ? ` · ${birthLabel(m.birth)} (${ageToday(m.birth)} años)` : ''}
                    </span>
                  </span>
                  <span className={styles.itemEnd}>
                    {!m.active && <StatusBadge status="pausado" />}
                    {!readOnly && (
                      <Button variant="secondary" disabled={busy || editing !== null} onClick={() => startEdit(m)}>
                        Editar
                      </Button>
                    )}
                  </span>
                </>
              )}
            </li>
          ))}
        </ul>
      )}
      <ListPager {...paged} onChange={paged.setPage} label="Páginas de menores" />
      {readOnly ? null : editing === 'new' ? (
        form
      ) : canAdd ? (
        <Button variant="secondary" fullWidth disabled={editing !== null} onClick={startNew}>
          Agregar menor
        </Button>
      ) : (
        addHint && <p className={styles.muted}>{addHint}</p>
      )}
    </div>
  );
}
