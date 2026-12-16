import { useCallback, useEffect, useState } from 'react';
import { getMyPerson, listMyMinors, type Person } from '@/features/clientes/api';
import { RewardsPanel } from '@/features/fidelidad/RewardsPanel';
import { listMinorRewards, listMyRewards, type Reward } from '@/features/fidelidad/premiosApi';
import { PackageStampsView } from '@/features/fidelidad/PackageStampsView';
import { getMinorPackageStamps, getMyPackageStamps, type PackageStamps } from '@/features/fidelidad/paquetesApi';
import { DATA_SOURCE } from '@/lib/api';
import { ProfileSection } from './ProfileSection';
import styles from './PerfilPage.module.css';

type Loaded =
  | { kind: 'loading' }
  | { kind: 'error' }
  | { kind: 'pending' }
  /** F32.3.4: tarjeta por paquetes pagados (la tuya y la de tus menores). */
  | {
      kind: 'packages';
      me: PackageStamps;
      /** F32.3.5: premios (null = ruta no publicada). */
      myRewards: Reward[] | null;
      myBirth: string | null;
      minors: { person: Person; stamps: PackageStamps; rewards: Reward[] | null }[];
    };

/**
 * «Mi tarjeta PCP». Con la API de F32.3.4: un sello por paquete pagado, con vencimiento de 6 meses por sello,
 * y la tarjeta de cada menor a tu cargo. Si esa ruta no existe, «pendiente».
 */
export function MyLoyaltySection({ holder }: { holder?: string }) {
  const api = DATA_SOURCE === 'api';
  const [state, setState] = useState<Loaded>({ kind: 'loading' });
  const [reload, setReload] = useState(0);
  const refresh = useCallback(() => setReload((n) => n + 1), []);

  useEffect(() => {
    if (!api) return;
    let alive = true;
    (async (): Promise<Loaded> => {
      const me = await getMyPackageStamps();
      if (me) {
        const [people, myRewards, person] = await Promise.all([
          listMyMinors().catch(() => null),
          listMyRewards().catch(() => null),
          getMyPerson().catch(() => undefined),
        ]);
        const minors = (
          await Promise.all(
            (people ?? [])
              .filter((m) => m.active)
              .map(async (p) => ({
                person: p,
                stamps: await getMinorPackageStamps(p.id).catch(() => null),
                rewards: await listMinorRewards(p.id).catch(() => null),
              })),
          )
        ).filter((x): x is { person: Person; stamps: PackageStamps; rewards: Reward[] | null } => x.stamps !== null);
        return { kind: 'packages', me, myRewards, myBirth: person?.birth ?? null, minors };
      }
      return { kind: 'pending' };
    })().then(
      (s) => alive && setState(s),
      () => alive && setState((prev) => (prev.kind === 'packages' ? prev : { kind: 'error' })),
    );
    return () => {
      alive = false;
    };
  }, [api, reload]);

  if (!api) return null;

  const summary =
    state.kind === 'packages' && (state.me.enabled || state.me.total > 0) ? `${state.me.valid} ${state.me.valid === 1 ? 'sello' : 'sellos'}` : undefined;

  return (
    <ProfileSection id="fidelidad" title="Mi tarjeta PCP" summary={summary} className={styles.loyalty}>
      {state.kind === 'loading' ? (
        <p className={styles.muted}>Cargando tu tarjeta…</p>
      ) : state.kind === 'error' ? (
        <p className={styles.muted}>No pudimos cargar tu tarjeta. Recarga la página para intentar de nuevo.</p>
      ) : state.kind === 'pending' ? (
        <p className={styles.muted}>
          <strong>Tarjeta de fidelidad: pendiente.</strong> Pronto cada paquete que pagues sumará un sello a tu tarjeta.
        </p>
      ) : (
        <PackagesBody data={state} holder={holder} onChanged={refresh} />
      )}
    </ProfileSection>
  );
}

function PackagesBody({ data, holder, onChanged }: { data: Extract<Loaded, { kind: 'packages' }>; holder?: string; onChanged: () => void }) {
  const { me, minors, myRewards, myBirth } = data;
  const anything = me.total > 0 || minors.some((m) => m.stamps.total > 0) || (myRewards?.length ?? 0) > 0;
  // Programa apagado y sin historial: no se anuncia la tarjeta (el lanzamiento lo define el club).
  if (!me.enabled && !anything) return <p className={styles.muted}>La tarjeta de fidelidad aún no está activa. Te avisaremos cuando empiece.</p>;
  return (
    <div className={styles.loyaltyStack}>
      <PackageStampsView b={me} holder={holder} rewards={myRewards} />
      {myRewards && <RewardsPanel rewards={myRewards} holder={{ name: holder ?? 'Titular', kind: 'Adulto', birth: myBirth }} redeemEnabled={me.redeemEnabled !== false} onChanged={onChanged} />}
      {minors.length > 0 && (
        <div className={styles.loyaltyMinors}>
          <h3 className={styles.subTitle}>Tarjetas de mis menores</h3>
          {minors.map(({ person, stamps, rewards }) => (
            <details key={person.id} className={styles.minorCard}>
              <summary>
                <strong>{person.name}</strong>
                <span className={styles.muted}>
                  {stamps.valid} {stamps.valid === 1 ? 'sello vigente' : 'sellos vigentes'}
                  {rewards && rewards.some((r) => !r.reservationId) ? ' · premio disponible' : ''}
                </span>
              </summary>
              <PackageStampsView b={stamps} holder={person.name} rewards={rewards} />
              {rewards && (
                <RewardsPanel rewards={rewards} holder={{ name: person.name, kind: 'Menor', birth: person.birth, tutorBirth: myBirth }} redeemEnabled={stamps.redeemEnabled !== false} onChanged={onChanged} />
              )}
            </details>
          ))}
        </div>
      )}
    </div>
  );
}
