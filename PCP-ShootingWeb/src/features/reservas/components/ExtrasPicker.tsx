import { useId } from 'react';
import { Checkbox, QuantityStepper } from '@/components/ui';
import { formatMXN } from '@/lib/format';
import { extrasCost, groupsOf, looseOf, qtyIn, setGroupQty, setLooseQty, type ExtraPick, type ExtraStock, type PackageExtra } from '../extrasApi';
import styles from './ExtrasPicker.module.css';

const money = (n: number) => formatMXN(n).replace(' MXN', '');
const plus = (n: number) => (n > 0 ? `+${money(n)}` : 'incluido');

/**
 * F36 · extras de UN participante, por paquete. Con 1 paquete: una opción por grupo (p. ej. tipo de rifle) y casillas.
 * Con varios: cuántos paquetes llevan cada opción (el grupo suma N) y cuántos de cada adicional (0..N).
 * `stock` = disponibles del turno (null = sin tope); `taken` = lo que ya piden las demás personas de la reserva.
 * El precio es informativo: el servidor calcula el total final.
 */
export function ExtrasPicker({
  extras,
  value,
  onChange,
  who,
  packages = 1,
  stock = null,
  taken = {},
}: {
  extras: PackageExtra[];
  value: ExtraPick[];
  onChange: (next: ExtraPick[]) => void;
  who: string;
  packages?: number;
  stock?: ExtraStock | null;
  taken?: Record<string, number>;
}) {
  // Nombre estable del grupo de radios (dos personas con el mismo nombre no deben compartirlo).
  const uid = useId();
  if (extras.length === 0) return null;
  const n = Math.max(1, packages);
  const groups = [...groupsOf(extras)];
  const loose = looseOf(extras);
  const cost = extrasCost(extras, value);
  /** Máximo que esta persona puede llevar de un extra en el turno. */
  const cap = (e: PackageExtra) => {
    const left = stock?.[e.id];
    return left == null ? n : Math.max(0, Math.min(n, left - (taken[e.id] ?? 0)));
  };
  const stockNote = (e: PackageExtra) => {
    const left = stock?.[e.id];
    if (left == null) return null;
    const free = Math.max(0, left - (taken[e.id] ?? 0));
    return free === 0 && qtyIn(value, e.id) === 0 ? 'Agotado en este horario' : free <= 3 ? `Quedan ${free}` : null;
  };

  return (
    <fieldset className={styles.box}>
      <legend className={styles.legend}>Extras de {who}</legend>
      {n > 1 && <p className={styles.hint}>Van por paquete: elige para cuántos de tus {n} paquetes quieres cada uno.</p>}
      {groups.map(([group, items]) => (
        <div key={group} className={styles.group} role={n === 1 ? 'radiogroup' : 'group'} aria-label={`${group} de ${who}`}>
          <span className={styles.groupName}>{group}</span>
          {items.map((e) => {
            const q = qtyIn(value, e.id);
            const max = cap(e);
            const note = stockNote(e);
            const off = max === 0 && q === 0;
            return n === 1 ? (
              <label key={e.id} className={`${styles.option} ${q > 0 ? styles.on : ''} ${off ? styles.off : ''}`}>
                <input type="radio" name={`${uid}-${group}`} checked={q > 0} disabled={off} onChange={() => onChange(setGroupQty(extras, value, e.id, 1, 1))} />
                <span className={styles.optionName}>
                  {e.name}
                  {note && <small className={styles.note}>{note}</small>}
                </span>
                <span className={styles.optionPrice}>{plus(e.price)}</span>
              </label>
            ) : (
              <div key={e.id} className={`${styles.option} ${q > 0 ? styles.on : ''} ${off ? styles.off : ''}`}>
                <span className={styles.optionName}>
                  {e.name} · {plus(e.price)}
                  {note && <small className={styles.note}>{note}</small>}
                </span>
                <QuantityStepper label={`${e.name} para ${who}`} value={q} min={0} max={Math.max(q, max)} onChange={(v) => onChange(setGroupQty(extras, value, e.id, v, n))} />
              </div>
            );
          })}
        </div>
      ))}
      {loose.map((e) => {
        const q = qtyIn(value, e.id);
        const max = cap(e);
        const note = stockNote(e);
        const label = `${e.name} (${plus(e.price)}${n > 1 && e.price > 0 ? ' c/u' : ''})`;
        return n === 1 ? (
          <div key={e.id} className={styles.loose}>
            <Checkbox label={label} checked={q > 0} disabled={max === 0 && q === 0} onChange={() => onChange(setLooseQty(value, e.id, q > 0 ? 0 : 1, 1))} />
            {note && <small className={styles.note}>{note}</small>}
          </div>
        ) : (
          <div key={e.id} className={`${styles.option} ${q > 0 ? styles.on : ''}`}>
            <span className={styles.optionName}>
              {label}
              {note && <small className={styles.note}>{note}</small>}
            </span>
            <QuantityStepper label={`${e.name} para ${who}`} value={q} min={0} max={Math.max(q, max)} onChange={(v) => onChange(setLooseQty(value, e.id, v, n))} />
          </div>
        );
      })}
      <p className={styles.total}>{cost > 0 ? `Extras: +${money(cost)}` : 'Sin costo extra'}</p>
    </fieldset>
  );
}
