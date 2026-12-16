import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import { Button, FormAlert, TextField } from '@/components/ui';
import { money } from '@/features/admin/format';
import { Section } from '@/features/admin/ui';
import { ApiError } from '@/lib/api';
import { toast } from '@/lib/toast';
import shared from '@/pages/admin/AdminShared.module.css';
import { getPlan, getRecharge, saveRecharge, type Recharge } from './api';

/**
 * Configuración → CARTAQ · recargas (Administrador). Tarifa base y unidad van juntas (ambas o ninguna); el socio paga el 50%.
 * Configurar la tarifa NO genera cargos ni venta en línea.
 */
export function AdminCartaqRecharge() {
  const [r, setR] = useState<Recharge | null>(null);
  const [enabled, setEnabled] = useState<boolean | null>(null);
  const [base, setBase] = useState('');
  const [unit, setUnit] = useState('');
  const [busy, setBusy] = useState(false);
  const [missing, setMissing] = useState(false);

  const load = () =>
    getRecharge().then(
      (x) => {
        setR(x);
        setBase(x.base === null ? '' : String(x.base));
        setUnit(x.unit ?? '');
      },
      (e) => (e instanceof ApiError && e.missingRoute ? setMissing(true) : toast.error('No pudimos cargar las recargas CARTAQ.')),
    );

  useEffect(() => {
    void load();
    void getPlan().then((p) => setEnabled(p.enabled), () => setEnabled(null));
  }, []);

  async function save() {
    if (!r) return;
    const b = base.trim();
    const u = unit.trim();
    if (Boolean(b) !== Boolean(u)) return toast.error('Escribe la tarifa y la unidad juntas, o deja ambas vacías.');
    if (b && !/^\d+([.,]\d{1,2})?$/.test(b)) return toast.error('La tarifa debe ser un importe con máximo dos decimales.');
    const n = b ? Number(b.replace(',', '.')) : null;
    if (n !== null && !(n > 0)) return toast.error('La tarifa debe ser mayor a 0.');
    setBusy(true);
    try {
      setR(await saveRecharge(r.version, n, u || null));
      toast.success(n ? 'Tarifa de recarga guardada.' : 'Tarifa de recarga vaciada.');
    } catch (e) {
      toast.error(e instanceof ApiError ? e.message : 'No pudimos guardar.');
      if (e instanceof ApiError && e.status === 409) void load();
    } finally {
      setBusy(false);
    }
  }

  return (
    <Section title="CARTAQ">
      {missing ? (
        <p className={shared.muted}>Pendiente: la configuración CARTAQ aún no está publicada.</p>
      ) : !r ? (
        <p className={shared.muted}>Cargando…</p>
      ) : (
        <>
          <p className={shared.muted}>
            Contratación en línea: <strong>{enabled === null ? '—' : enabled ? 'activa' : 'apagada en el servidor'}</strong>. Las solicitudes y la revisión de documentos están en{' '}
            <Link to="/admin/socios">Socios CARTAQ</Link>.
          </p>
          <div className={shared.grid2}>
            <TextField label="Tarifa base de recarga (MXN)" inputMode="decimal" placeholder="Sin definir" value={base} onChange={(e) => setBase(e.target.value.replace(/[^\d.,]/g, ''))} />
            <TextField label="Unidad" placeholder="Ej. Por carga" maxLength={100} value={unit} onChange={(e) => setUnit(e.target.value)} />
          </div>
          {r.member !== null && r.unit ? (
            <p className={shared.muted}>
              Socio paga {money(r.member)} {r.unit.toLowerCase()} (50%). Solo informativo: no se cobra en línea.
            </p>
          ) : (
            <FormAlert inline>Sin tarifa de recarga: el sitio solo dice que el socio paga el 50%.</FormAlert>
          )}
          <Button loading={busy} onClick={() => void save()}>
            Guardar recargas
          </Button>
        </>
      )}
    </Section>
  );
}
