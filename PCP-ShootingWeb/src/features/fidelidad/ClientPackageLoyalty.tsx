import { useCallback, useEffect, useState } from 'react';
import { Button, FormAlert, ListPager } from '@/components/ui';
import { usePaged } from '@/lib/usePaged';
import { listTutorMinors, type Person } from '@/features/clientes/api';
import { ApiError } from '@/lib/api';
import shared from '@/pages/admin/AdminShared.module.css';
import { toast } from '@/lib/toast';
import { PackageStampsView } from './PackageStampsView';
import { getClientPackageStamps, type PackageStamps } from './paquetesApi';
import { generateClientRewards, listClientRewards, type Reward } from './premiosApi';
import { RewardsPanel } from './RewardsPanel';
import styles from './PackageStampsView.module.css';

type State =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'pending' }
  | { kind: 'ready'; me: PackageStamps; rewards: Reward[] | null; minors: { person: Person; stamps: PackageStamps; rewards: Reward[] | null }[] };

/**
 * Ficha del cliente → tarjeta por paquetes (F32.3.4, Administrador/Recepción), con la de cada menor a su cargo.
 * F32.3.5: premios de cada uno con canje asistido (el titular está en el club) y «Generar premios» (Administrador).
 * Sin la ruta publicada (o sin id de persona) muestra «pendiente».
 */
export function ClientPackageLoyalty({ personId, userId, name, readOnly = false }: { personId: string | null | undefined; userId: string; name: string; readOnly?: boolean }) {
  const [state, setState] = useState<State>({ kind: 'loading' });
  const [generating, setGenerating] = useState(false);
  const minorsPaged = usePaged(state.kind === 'ready' ? state.minors : [], 3);

  const load = useCallback(async (quiet = false) => {
    if (!personId) return setState({ kind: 'pending' });
    if (!quiet) setState({ kind: 'loading' });
    try {
      const me = await getClientPackageStamps(personId);
      if (!me) return setState({ kind: 'pending' });
      const [people, rewards] = await Promise.all([listTutorMinors(userId).catch(() => null), listClientRewards(personId).catch(() => null)]);
      const minors = (
        await Promise.all(
          (people ?? [])
            .filter((m) => m.active)
            .map(async (person) => ({
              person,
              stamps: await getClientPackageStamps(person.id).catch(() => null),
              rewards: await listClientRewards(person.id).catch(() => null),
            })),
        )
      ).filter((x): x is { person: Person; stamps: PackageStamps; rewards: Reward[] | null } => x.stamps !== null);
      setState({ kind: 'ready', me, rewards, minors });
    } catch (e) {
      setState({ kind: 'error', message: e instanceof ApiError ? e.message : 'No pudimos cargar la tarjeta.' });
    }
  }, [personId, userId]);

  useEffect(() => {
    void load();
  }, [load]);

  const reloadQuiet = useCallback(() => void load(true), [load]);

  /** Convierte sellos ya acreditados en premios (del titular y de sus menores). No agrega sellos. */
  async function generate() {
    if (state.kind !== 'ready') return;
    setGenerating(true);
    try {
      const ids = [state.me.personId, ...state.minors.map((m) => m.stamps.personId)];
      let n = 0;
      for (const id of ids) n += await generateClientRewards(id);
      toast.success(n === 0 ? 'No hay sellos suficientes para un premio nuevo.' : n === 1 ? 'Se generó 1 premio.' : `Se generaron ${n} premios.`);
      await load(true);
    } catch (e) {
      toast.error(e instanceof ApiError ? e.message : 'No pudimos generar los premios.');
    } finally {
      setGenerating(false);
    }
  }

  return (
    <div className={shared.subsection}>
      <h3 className={shared.subTitle}>Tarjeta de fidelidad</h3>
      {state.kind === 'pending' ? (
        <p className={shared.muted}>
          <strong>Pendiente.</strong> La API publicada todavía no tiene la tarjeta por paquetes (F32.3.4).
        </p>
      ) : state.kind === 'loading' ? (
        <p className={shared.muted}>Cargando tarjeta…</p>
      ) : state.kind === 'error' ? (
        <>
          <FormAlert inline>{state.message}</FormAlert>
          <Button variant="secondary" fullWidth onClick={() => void load()}>
            Reintentar
          </Button>
        </>
      ) : (
        <>
          {!state.me.enabled && <p className={shared.muted}>El programa por paquetes está apagado en el servidor (lanzamiento pendiente). Los saldos se muestran solo como consulta.</p>}
          <PackageStampsView b={state.me} holder={name} rewards={state.rewards} pageSize={3} />
          {state.rewards === null ? (
            <p className={shared.muted}>
              <strong>Premios: pendiente.</strong> La API publicada todavía no tiene premios ni canje (F32.3.5).
            </p>
          ) : (
            <RewardsPanel rewards={state.rewards} holder={{ name, kind: 'Adulto', birth: null }} staff readOnly={readOnly} redeemEnabled={state.me.redeemEnabled !== false} onChanged={reloadQuiet} />
          )}
          {minorsPaged.rows.map(({ person, stamps, rewards }) => (
            <details key={person.id} className={styles.minorDetails}>
              <summary>
                <strong>{person.name}</strong> · {stamps.valid} {stamps.valid === 1 ? 'sello vigente' : 'sellos vigentes'}
                {rewards && rewards.some((r) => !r.reservationId) ? ' · premio disponible' : ''}
              </summary>
              <PackageStampsView b={stamps} holder={person.name} rewards={rewards} pageSize={3} />
              {rewards && <RewardsPanel rewards={rewards} holder={{ name: person.name, kind: 'Menor', birth: person.birth, tutorBirth: null }} staff readOnly={readOnly} redeemEnabled={stamps.redeemEnabled !== false} onChanged={reloadQuiet} />}
            </details>
          ))}
          <ListPager {...minorsPaged} onChange={minorsPaged.setPage} label="Páginas de tarjetas de menores" />
          {state.rewards !== null && !readOnly && state.me.rewardsEnabled !== false && (
            <div className={styles.generate}>
              <p className={shared.muted}>
                Los premios se generan solos al confirmarse un pago. Si el cliente ya juntó {state.me.required} sellos vigentes antes de activar los premios (o el umbral cambió), puedes generarlos aquí (no agrega sellos).
              </p>
              <Button variant="secondary" loading={generating} onClick={() => void generate()}>
                Generar premios pendientes
              </Button>
            </div>
          )}
        </>
      )}
    </div>
  );
}
