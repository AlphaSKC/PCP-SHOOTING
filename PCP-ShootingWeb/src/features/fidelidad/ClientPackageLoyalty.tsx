import { useCallback, useEffect, useState } from 'react';
import { Button, FormAlert } from '@/components/ui';
import { listTutorMinors, type Person } from '@/features/clientes/api';
import { ApiError } from '@/lib/api';
import shared from '@/pages/admin/AdminShared.module.css';
import { PackageStampsView } from './PackageStampsView';
import { getClientPackageStamps, type PackageStamps } from './paquetesApi';
import styles from './PackageStampsView.module.css';

type State =
  | { kind: 'loading' }
  | { kind: 'error'; message: string }
  | { kind: 'pending' }
  | { kind: 'ready'; me: PackageStamps; minors: { person: Person; stamps: PackageStamps }[] };

/**
 * Ficha del cliente → tarjeta por paquetes (F32.3.4, Administrador/Recepción), con la de cada menor a su cargo.
 * Sin la ruta publicada (o sin id de persona) muestra «pendiente».
 */
export function ClientPackageLoyalty({ personId, userId, name }: { personId: string | null | undefined; userId: string; name: string }) {
  const [state, setState] = useState<State>({ kind: 'loading' });

  const load = useCallback(async () => {
    if (!personId) return setState({ kind: 'pending' });
    setState({ kind: 'loading' });
    try {
      const me = await getClientPackageStamps(personId);
      if (!me) return setState({ kind: 'pending' });
      const people = ((await listTutorMinors(userId).catch(() => null)) ?? []).filter((m) => m.active);
      const minors = (await Promise.all(people.map(async (person) => ({ person, stamps: await getClientPackageStamps(person.id).catch(() => null) })))).filter(
        (x): x is { person: Person; stamps: PackageStamps } => x.stamps !== null,
      );
      setState({ kind: 'ready', me, minors });
    } catch (e) {
      setState({ kind: 'error', message: e instanceof ApiError ? e.message : 'No pudimos cargar la tarjeta.' });
    }
  }, [personId, userId]);

  useEffect(() => {
    void load();
  }, [load]);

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
          <PackageStampsView b={state.me} holder={name} />
          <p className={shared.muted}>El canje del premio (paquete básico 30) todavía no está disponible en la API.</p>
          {state.minors.map(({ person, stamps }) => (
            <details key={person.id} className={styles.minorDetails}>
              <summary>
                <strong>{person.name}</strong> · {stamps.valid} {stamps.valid === 1 ? 'sello vigente' : 'sellos vigentes'}
              </summary>
              <PackageStampsView b={stamps} holder={person.name} />
            </details>
          ))}
        </>
      )}
    </div>
  );
}
