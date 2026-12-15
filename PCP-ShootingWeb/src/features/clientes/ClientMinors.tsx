import { useCallback, useEffect, useState } from 'react';
import { Button, FormAlert } from '@/components/ui';
import { ApiError } from '@/lib/api';
import shared from '@/pages/admin/AdminShared.module.css';
import { createTutorMinor, listTutorMinors, updateMinorAssisted, type Person } from './api';
import { MinorsManager } from './MinorsManager';

/** Ficha del cliente → «Menores a cargo» (F32.3.1, alta/corrección asistida por Administrador o Recepción). */
export function ClientMinors({ userId, readOnly = false }: { userId: string; readOnly?: boolean }) {
  const [minors, setMinors] = useState<Person[] | null>(null);
  const [state, setState] = useState<'loading' | 'ready' | 'pending' | 'error'>('loading');
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    try {
      const list = await listTutorMinors(userId);
      if (!list) return setState('pending');
      setMinors(list);
      setState('ready');
    } catch (e) {
      setError(e instanceof ApiError ? e.message : 'No pudimos cargar los menores.');
      setState('error');
    }
  }, [userId]);

  useEffect(() => {
    setState('loading');
    setMinors(null);
    void load();
  }, [load]);

  return (
    <div className={shared.subsection}>
      <h3 className={shared.subTitle}>{`Menores a cargo${minors ? ` (${minors.length})` : ''}`}</h3>
      {state === 'pending' ? (
        <p className={shared.muted}>
          <strong>Pendiente.</strong> La API publicada todavía no tiene menores (F32.3.1).
        </p>
      ) : state === 'error' ? (
        <>
          <FormAlert inline>{error}</FormAlert>
          <Button variant="secondary" fullWidth onClick={() => void load()}>
            Reintentar
          </Button>
        </>
      ) : state === 'loading' ? (
        <p className={shared.muted}>Cargando menores…</p>
      ) : (
        <>
          {!readOnly && (
            <p className={shared.muted}>
              Para registrar menores, el cliente debe haber guardado su fecha de nacimiento (mayor de edad) en su perfil. El número de cada menor no se puede cambiar.
            </p>
          )}
          {readOnly && (minors ?? []).length === 0 && <p className={shared.muted}>Sin menores registrados.</p>}
          <MinorsManager
            minors={minors ?? []}
            canAdd
            readOnly={readOnly}
            onCreate={(m) => createTutorMinor(userId, m)}
            onUpdate={updateMinorAssisted}
            reload={load}
          />
        </>
      )}
    </div>
  );
}
