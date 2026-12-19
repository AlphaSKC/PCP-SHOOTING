import { useEffect, useRef, useState } from 'react';
import { Button, Chip, ChipGroup, FormAlert, QuantityStepper, SelectField, TextField } from '@/components/ui';
import { ApiError } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { toast } from '@/lib/toast';
import shared from '@/pages/admin/AdminShared.module.css';
import { listPackages } from '@/features/admin/paquetesApi';
import { addClubExtra, getPackageExtras, type ClubCharge, type PackageExtra } from '../extrasApi';

const money = (n: number) => formatMXN(n).replace(' MXN', '');
type Person = { participantId: string; name: string; lane: number };

/**
 * F36 · agregar un extra al llegar (Administrador/Recepción). Se cobra en el club con tarjeta o transferencia (folio o
 * referencia obligatoria; aquí solo se anota, como en Alimentos). Sin la ruta en la API → «pendiente».
 */
export function ClubExtrasForm({ reservationId, packageCode, people, onDone }: { reservationId: string; packageCode: string; people: Person[]; onDone: () => void }) {
  const [extras, setExtras] = useState<PackageExtra[]>([]);
  const [open, setOpen] = useState(false);
  const [who, setWho] = useState(people[0]?.participantId ?? '');
  const [extraId, setExtraId] = useState('');
  const [qty, setQty] = useState(1);
  const [method, setMethod] = useState<ClubCharge>('Tarjeta');
  const [reference, setReference] = useState('');
  const [busy, setBusy] = useState(false);
  const [pending, setPending] = useState(false);
  const ops = useRef(new Map<string, string>());

  useEffect(() => {
    // Desde las rutas del panel (incluye paquetes solo de mostrador u ocultos en la web). Sin la ruta F36 no se muestra.
    let alive = true;
    void (async () => {
      try {
        const pkg = (await listPackages()).find((p) => p.code === packageCode);
        if (!pkg?.id) return;
        const active = (await getPackageExtras(pkg.id)).extras.filter((e) => e.active && e.price > 0);
        if (!alive) return;
        setExtras(active);
        setExtraId(active[0]?.id ?? '');
      } catch {
        if (alive) setExtras([]);
      }
    })();
    return () => {
      alive = false;
    };
  }, [packageCode]);

  if (extras.length === 0 || people.length === 0) return null;
  const extra = extras.find((e) => e.id === extraId);

  async function add() {
    if (!extra || !who) return;
    if (!reference.trim()) return toast.error(method === 'Tarjeta' ? 'Escribe el folio de la terminal.' : 'Escribe la referencia de la transferencia.');
    const key = `${who}-${extraId}-${qty}-${method}-${reference.trim()}`;
    let op = ops.current.get(key);
    if (!op) ops.current.set(key, (op = crypto.randomUUID()));
    setBusy(true);
    try {
      await addClubExtra(reservationId, { operationId: op, participantId: who, extraId, quantity: qty, method, reference });
      ops.current.delete(key);
      toast.success(`${extra.name} agregado y cobrado en el club (${money(extra.price * qty)}).`);
      setOpen(false);
      setReference('');
      setQty(1);
      onDone();
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) setPending(true);
      else toast.error(e instanceof ApiError ? e.message : 'No pudimos agregar el extra.');
      if (e instanceof ApiError && e.status === 409) ops.current.delete(key);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className={shared.subsection}>
      <h3 className={shared.subTitle}>Extras en el club</h3>
      {pending ? (
        <FormAlert inline>Agregar extras en el club: pendiente. La API publicada todavía no tiene esta acción (solicitud F36 a Kevin).</FormAlert>
      ) : !open ? (
        <Button variant="secondary" onClick={() => setOpen(true)}>
          Agregar extra (se cobra aquí)
        </Button>
      ) : (
        <div className={shared.stack}>
          <SelectField label="Participante" value={who} onChange={(e) => setWho(e.target.value)} options={people.map((p) => ({ value: p.participantId, label: `Línea ${p.lane} · ${p.name}` }))} />
          <SelectField label="Extra" value={extraId} onChange={(e) => setExtraId(e.target.value)} options={extras.map((e) => ({ value: e.id, label: `${e.name} · ${money(e.price)}` }))} />
          <div className={shared.row}>
            <span>Cantidad</span>
            <QuantityStepper label="Cantidad del extra" value={qty} min={1} max={20} onChange={setQty} />
          </div>
          <ChipGroup label="Método de cobro">
            {(['Tarjeta', 'Transferencia'] as const).map((m) => (
              <Chip key={m} selected={method === m} onClick={() => setMethod(m)}>
                {m}
              </Chip>
            ))}
          </ChipGroup>
          <TextField
            label={method === 'Tarjeta' ? 'Folio de la terminal' : 'Referencia de la transferencia'}
            hint="Obligatoria. No escribas números de tarjeta ni datos bancarios completos."
            maxLength={150}
            value={reference}
            onChange={(e) => setReference(e.target.value)}
          />
          <Button loading={busy} disabled={!extra} onClick={() => void add()}>
            Registrar cobro de {money((extra?.price ?? 0) * qty)}
          </Button>
          <Button variant="text" disabled={busy} onClick={() => setOpen(false)}>
            Cancelar
          </Button>
        </div>
      )}
    </div>
  );
}
