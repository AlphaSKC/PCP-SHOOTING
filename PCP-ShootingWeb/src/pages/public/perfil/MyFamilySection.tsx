import { useCallback, useEffect, useState } from 'react';
import { Button, FormAlert, TextField } from '@/components/ui';
import {
  adultBirthProblem,
  birthLabel,
  createMyMinor,
  formatNumber,
  getMyPerson,
  listMyMinors,
  saveMyBirth,
  todayClub,
  updateMyMinor,
  type Person,
} from '@/features/clientes/api';
import { MinorsManager } from '@/features/clientes/MinorsManager';
import c from '@/features/clientes/Clientes.module.css';
import { ApiError, DATA_SOURCE } from '@/lib/api';
import { toast } from '@/lib/toast';
import { ProfileSection } from './ProfileSection';
import styles from './PerfilPage.module.css';

type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/**
 * «Mi número y familia» (F32.3.1): matrícula permanente, fecha de nacimiento del adulto y menores a su cargo.
 * La matrícula identifica a quién se asignan los paquetes; no da acceso a la cuenta.
 */
export function MyFamilySection() {
  const api = DATA_SOURCE === 'api';
  const [me, setMe] = useState<Person | null | undefined>(undefined);
  const [minors, setMinors] = useState<Person[] | null>(null);
  const [state, setState] = useState<'loading' | 'ready' | 'pending' | 'error'>('loading');
  const [birth, setBirth] = useState('');
  const [birthOp, setBirthOp] = useState(() => crypto.randomUUID());
  const [editBirth, setEditBirth] = useState(false);
  const [msg, setMsg] = useState<Msg>(null);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    try {
      const [person, list] = await Promise.all([getMyPerson(), listMyMinors()]);
      if (person === undefined) return setState('pending');
      setMe(person);
      setBirth(person?.birth ?? '');
      setMinors(list ?? []);
      setState('ready');
    } catch {
      setState('error');
    }
  }, []);
  useEffect(() => {
    if (api) void load();
  }, [api, load]);

  if (!api) return null;

  async function onSaveBirth() {
    const problem = adultBirthProblem(birth);
    if (problem) return setMsg({ tone: 'error', text: problem });
    setBusy(true);
    setMsg(null);
    try {
      await saveMyBirth({ operationId: birthOp, version: me?.version ?? null, birth });
      setBirthOp(crypto.randomUUID());
      setEditBirth(false);
      await load();
    } catch (e) {
      if (e instanceof ApiError && e.status !== 0) setBirthOp(crypto.randomUUID());
      if (e instanceof ApiError && e.status === 409) await load();
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos guardar tu fecha de nacimiento.') });
    } finally {
      setBusy(false);
    }
  }

  async function copy(n: string) {
    try {
      await navigator.clipboard.writeText(n);
      toast.success('Número copiado.');
    } catch {
      toast.info(`Tu número es ${formatNumber(n)}.`);
    }
  }

  const hasBirth = !!me?.birth;
  return (
    <ProfileSection id="familia" title="Mi número y familia" summary={me ? formatNumber(me.number) : undefined} className={styles.family}>
      {state === 'loading' ? (
        <p className={styles.muted}>Cargando tus datos…</p>
      ) : state === 'pending' ? (
        <p className={styles.muted}>
          <strong>Número de cliente: pendiente.</strong> Pronto verás aquí tu número y podrás registrar a los menores a tu cargo.
        </p>
      ) : state === 'error' ? (
        <p className={styles.muted}>No pudimos cargar tus datos. Recarga la página para intentar de nuevo.</p>
      ) : (
        <div className={styles.familyBody}>
          <div className={c.stack}>
            {me ? (
              <div className={c.numberBox}>
                <span>
                  <span className={c.numberLabel}>Mi número de cliente</span>
                  <span className={c.number}>{formatNumber(me.number)}</span>
                </span>
                <Button variant="secondary" onClick={() => void copy(me.number)}>
                  Copiar
                </Button>
              </div>
            ) : (
              <p className={styles.muted}>Tu número de cliente se asigna al guardar tu fecha de nacimiento.</p>
            )}
            <p className={styles.muted}>
              Con este número te asignan paquetes cuando otra persona reserva por ti. No da acceso a tu cuenta ni a tus datos.
            </p>

            {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
            {hasBirth && !editBirth ? (
              <p className={styles.muted}>
                Fecha de nacimiento: <strong>{birthLabel(me!.birth!)}</strong>{' '}
                <button type="button" className={styles.linkButton} onClick={() => { setEditBirth(true); setMsg(null); }}>
                  Corregir
                </button>
              </p>
            ) : (
              <div className={c.birthRow}>
                <TextField
                  label="Mi fecha de nacimiento"
                  type="date"
                  max={todayClub()}
                  hint={hasBirth ? undefined : 'Necesaria para registrar menores a tu cargo.'}
                  value={birth}
                  onChange={(e) => setBirth(e.target.value)}
                />
                <Button loading={busy} disabled={busy} onClick={() => void onSaveBirth()}>
                  Guardar
                </Button>
                {hasBirth && (
                  <Button variant="secondary" disabled={busy} onClick={() => { setEditBirth(false); setBirth(me!.birth!); setMsg(null); }}>
                    Cancelar
                  </Button>
                )}
              </div>
            )}
          </div>

          <div className={c.stack}>
            <h3 className={styles.subTitle}>Menores a mi cargo</h3>
            <p className={styles.muted}>Cada menor tiene su propio número y su propia tarjeta. No necesita correo ni contraseña: lo administras desde tu cuenta.</p>
            <MinorsManager
              minors={minors ?? []}
              canAdd={hasBirth}
              addHint="Guarda primero tu fecha de nacimiento para registrar menores."
              onCreate={createMyMinor}
              onUpdate={updateMyMinor}
              reload={load}
            />
          </div>
        </div>
      )}
    </ProfileSection>
  );
}
