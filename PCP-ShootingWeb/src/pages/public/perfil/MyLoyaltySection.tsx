import { useEffect, useState } from 'react';
import { listMyMinors, type Person } from '@/features/clientes/api';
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
  | { kind: 'packages'; me: PackageStamps; minors: { person: Person; stamps: PackageStamps }[] };

/**
 * «Mi tarjeta PCP». Con la API de F32.3.4: un sello por paquete pagado, con vencimiento de 6 meses por sello,
 * y la tarjeta de cada menor a tu cargo. Si esa ruta no existe, «pendiente».
 */
export function MyLoyaltySection({ holder }: { holder?: string }) {
  const api = DATA_SOURCE === 'api';
  const [state, setState] = useState<Loaded>({ kind: 'loading' });

  useEffect(() => {
    if (!api) return;
    let alive = true;
    (async (): Promise<Loaded> => {
      const me = await getMyPackageStamps();
      if (me) {
        const people = ((await listMyMinors().catch(() => null)) ?? []).filter((m) => m.active);
        const minors = (
          await Promise.all(people.map(async (person) => ({ person, stamps: await getMinorPackageStamps(person.id).catch(() => null) })))
        ).filter((x): x is { person: Person; stamps: PackageStamps } => x.stamps !== null);
        return { kind: 'packages', me, minors };
      }
      return { kind: 'pending' };
    })().then(
      (s) => alive && setState(s),
      () => alive && setState({ kind: 'error' }),
    );
    return () => {
      alive = false;
    };
  }, [api]);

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
        <PackagesBody me={state.me} minors={state.minors} holder={holder} />
      )}
    </ProfileSection>
  );
}

function PackagesBody({ me, minors, holder }: { me: PackageStamps; minors: { person: Person; stamps: PackageStamps }[]; holder?: string }) {
  const anything = me.total > 0 || minors.some((m) => m.stamps.total > 0);
  // Programa apagado y sin historial: no se anuncia la tarjeta (el lanzamiento lo define el club).
  if (!me.enabled && !anything) return <p className={styles.muted}>La tarjeta de fidelidad aún no está activa. Te avisaremos cuando empiece.</p>;
  return (
    <div className={styles.loyaltyStack}>
      <PackageStampsView b={me} holder={holder} />
      {minors.length > 0 && (
        <div className={styles.loyaltyMinors}>
          <h3 className={styles.subTitle}>Tarjetas de mis menores</h3>
          {minors.map(({ person, stamps }) => (
            <details key={person.id} className={styles.minorCard}>
              <summary>
                <strong>{person.name}</strong>
                <span className={styles.muted}>
                  {stamps.valid} {stamps.valid === 1 ? 'sello vigente' : 'sellos vigentes'}
                </span>
              </summary>
              <PackageStampsView b={stamps} holder={person.name} />
            </details>
          ))}
        </div>
      )}
    </div>
  );
}
