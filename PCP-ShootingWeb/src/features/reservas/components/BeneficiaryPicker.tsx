import { useState } from 'react';
import { Button, QuantityStepper, SelectField, TextField } from '@/components/ui';
import { findBeneficiary, formatNumber, type Person } from '@/features/clientes/api';
import { ApiError } from '@/lib/api';
import { MAX_PACKAGES_PER_PERSON, qtyOf, type Participant } from '../reservasApi';
import styles from './BeneficiaryPicker.module.css';

export type SelfPerson = { number: string; name: string; birth: string | null };

/**
 * F32.3.2/F32.3.3 · Para quién es el paquete de esta línea y cuántos paquetes lleva.
 * Al elegir una persona registrada se copian su nombre (y su nacimiento si lo tiene): la API exige que coincidan.
 * «Sin número de cliente» deja los datos libres, pero entonces la reserva no acumula sellos.
 */
export function BeneficiaryPicker({
  p,
  onChange,
  self,
  minors,
  tutor,
  otherLabel = 'Otra persona con número de cliente',
  taken = [],
  selfNote = true,
}: {
  p: Participant;
  onChange: (patch: Partial<Participant>) => void;
  /** Titular (web): su matrícula. null = no disponible. */
  self: SelfPerson | null;
  /** Menores activos del titular. */
  minors: Person[];
  /** Datos del tutor para los menores (se copian a los campos de tutor). */
  tutor: { name: string; birth: string | null };
  otherLabel?: string;
  /** Números de cliente que ya están en otras líneas de la reserva: esa persona no se ofrece otra vez (cliente, 28 dic). */
  taken?: string[];
  /** Mostrar «Tú ya estás en otra línea…» (la página lo muestra solo una vez). */
  selfNote?: boolean;
}) {
  const b = p.beneficiary ?? { mode: 'none' as const, number: null };
  const [query, setQuery] = useState(b.mode === 'other' ? (b.number ?? '') : '');
  const [searching, setSearching] = useState(false);
  const [lookupError, setLookupError] = useState('');

  const value = b.mode === 'minor' ? `minor:${b.personId}` : b.mode;
  // Una persona = una línea: quien ya está en otra línea no aparece (salvo que sea la selección actual).
  const free = (number: string, current: boolean) => current || !taken.includes(number);
  const options = [
    ...(self && free(self.number, value === 'self') ? [{ value: 'self', label: `Yo · ${self.name} (N.º ${formatNumber(self.number)})` }] : []),
    ...minors.filter((m) => free(m.number, value === `minor:${m.id}`)).map((m) => ({ value: `minor:${m.id}`, label: `${m.name} · menor (N.º ${formatNumber(m.number)})` })),
    { value: 'other', label: otherLabel },
    { value: 'none', label: 'Sin número de cliente (no acumula sellos)' },
  ];

  function pick(v: string) {
    setLookupError('');
    if (v === 'self' && self) {
      onChange({ beneficiary: { mode: 'self', number: self.number }, name: self.name, birth: self.birth ?? p.birth, tutorName: '', tutorBirth: '' });
    } else if (v.startsWith('minor:')) {
      const m = minors.find((x) => `minor:${x.id}` === v);
      if (!m) return;
      onChange({
        beneficiary: { mode: 'minor', number: m.number, personId: m.id },
        name: m.name,
        birth: m.birth ?? p.birth,
        tutorName: tutor.name,
        tutorBirth: tutor.birth ?? p.tutorBirth,
      });
    } else if (v === 'other') {
      setQuery('');
      onChange({ beneficiary: { mode: 'other', number: null } });
    } else {
      onChange({ beneficiary: { mode: 'none', number: null } });
    }
  }

  async function lookup() {
    const digits = query.replace(/\D/g, '');
    if (!/^\d{9}$/.test(digits)) return setLookupError('El número de cliente tiene 9 dígitos.');
    setSearching(true);
    setLookupError('');
    try {
      const found = await findBeneficiary(digits);
      if (!found) {
        onChange({ beneficiary: { mode: 'other', number: null } });
        return setLookupError('No encontramos ese número (o es un menor de otra familia).');
      }
      if (taken.includes(found.number)) {
        onChange({ beneficiary: { mode: 'other', number: null } });
        return setLookupError('Esa persona ya está en otra línea de esta reserva. Para llevar varios paquetes, súbelos en «Paquetes» de su línea.');
      }
      onChange({ beneficiary: { mode: 'other', number: found.number, personId: found.id, label: found.name }, name: found.name });
    } catch (e) {
      setLookupError(e instanceof ApiError ? e.message : 'No pudimos buscar el número.');
    } finally {
      setSearching(false);
    }
  }

  return (
    <div className={styles.picker}>
      <div className={styles.row}>
        <SelectField label="Paquetes para" value={value} onChange={(e) => pick(e.target.value)} options={options} />
        <div className={styles.qty}>
          <span className={styles.qtyLabel}>Paquetes</span>
          <QuantityStepper label="paquetes" value={qtyOf(p)} min={1} max={MAX_PACKAGES_PER_PERSON} onChange={(quantity) => onChange({ quantity })} />
        </div>
      </div>
      {selfNote && self && value !== 'self' && taken.includes(self.number) && (
        <p className={styles.note}>Tú ya estás en otra línea. Si quieres más paquetes para ti, súbelos en «Paquetes» de tu línea: una persona usa una sola línea.</p>
      )}
      {b.mode === 'other' && (
        <div className={styles.lookup}>
          <TextField
            label="Número de cliente"
            inputMode="numeric"
            placeholder="9 dígitos"
            maxLength={11}
            value={query}
            error={lookupError || undefined}
            hint={b.number ? `✓ ${b.label ?? 'Encontrado'} (N.º ${formatNumber(b.number)})` : 'Lo encuentra en su perfil, en «Mi número y familia».'}
            onChange={(e) => setQuery(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === 'Enter') {
                e.preventDefault();
                void lookup();
              }
            }}
          />
          <Button variant="secondary" loading={searching} onClick={() => void lookup()}>
            Buscar
          </Button>
        </div>
      )}
      {qtyOf(p) > 1 && <p className={styles.note}>{qtyOf(p)} paquetes para la misma persona en una sola línea (no amplía el tiempo).</p>}
    </div>
  );
}

/** El nombre (y el nacimiento conocido) vienen de la persona registrada: no se editan a mano. */
export const lockedName = (p: Participant) => !!p.beneficiary && p.beneficiary.mode !== 'none' && !!p.beneficiary.number;
