import { useCallback, useEffect, useState } from 'react';
import { Button, FormAlert, SelectField, Switch, TextField } from '@/components/ui';
import { listStock } from '@/features/admin/inventarioApi';
import { IconArrowLeft, IconArrowRight, IconPlus, IconTrash } from '@/components/icons/icons';
import { ApiError } from '@/lib/api';
import { toast } from '@/lib/toast';
import shared from '@/pages/admin/AdminShared.module.css';
import { extrasProblem, getPackageExtras, savePackageExtras, type ExtrasDoc, type PackageExtra } from '../extrasApi';
import styles from './PackageExtrasEditor.module.css';

const blank = (group: string | null, isDefault = false): PackageExtra => ({
  id: `nuevo-${crypto.randomUUID()}`,
  name: '',
  description: '',
  price: 0,
  group,
  isDefault,
  order: 0,
  active: true,
  productId: null,
});

/** Artículo del inventario que puede limitar un extra por turno. */
export type StockOption = { id: string; name: string; stock: number };

/** Precio con decimales: guarda el texto mientras se escribe («149.») y lo convierte a número al salir del campo. */
function PriceField({ value, onChange, disabled }: { value: number; onChange: (n: number) => void; disabled: boolean }) {
  const [text, setText] = useState(String(value));
  useEffect(() => {
    if (Number(text.replace(',', '.')) !== value) setText(String(value));
    // Solo cuando cambia el valor guardado desde fuera.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [value]);
  return (
    <TextField
      label="Precio extra"
      hint="0 = sin costo. IVA incluido."
      inputMode="decimal"
      disabled={disabled}
      value={text}
      onChange={(ev) => {
        const t = ev.target.value.replace(/[^\d.,]/g, '');
        setText(t);
        const n = Number(t.replace(',', '.'));
        if (Number.isFinite(n)) onChange(Math.round(n * 100) / 100);
      }}
      onBlur={() => setText(String(value))}
    />
  );
}

/**
 * F36 · editor de extras de un paquete (lista controlada, sin API). Cada extra: nombre, precio, grupo (mismo grupo =
 * el cliente elige UNA opción, una viene por defecto) o adicional suelto (casilla), activo y orden.
 */
export function PackageExtrasEditor({ value, onChange, readOnly = false, products = [] }: { value: PackageExtra[]; onChange: (next: PackageExtra[]) => void; readOnly?: boolean; products?: StockOption[] }) {
  const set = (i: number, patch: Partial<PackageExtra>) => {
    let next = value.map((e, j) => (j === i ? { ...e, ...patch } : e));
    // Solo una opción por defecto en cada grupo.
    const changed = next[i]!;
    if (patch.isDefault && changed.group) next = next.map((e, j) => (j !== i && e.group === changed.group ? { ...e, isDefault: false } : e));
    onChange(next);
  };
  const move = (i: number, d: -1 | 1) => {
    const j = i + d;
    if (j < 0 || j >= value.length) return;
    const next = [...value];
    [next[i], next[j]] = [next[j]!, next[i]!];
    onChange(next);
  };
  const groups = [...new Set(value.map((e) => e.group).filter(Boolean))] as string[];

  return (
    <div className={styles.editor}>
      {value.length === 0 && <p className={shared.muted}>Este paquete no tiene extras: al reservar se cobra solo el precio del paquete.</p>}
      <ol className={styles.list}>
        {value.map((e, i) => (
          <li key={e.id} className={styles.item}>
            <div className={styles.head}>
              <strong>{e.group ? `Grupo «${e.group}»` : 'Adicional'}</strong>
              {!readOnly && (
                <span className={styles.tools}>
                  <Button variant="text" aria-label={`Subir ${e.name || 'extra'}`} disabled={i === 0} onClick={() => move(i, -1)}>
                    <IconArrowLeft size={16} style={{ transform: 'rotate(90deg)' }} />
                  </Button>
                  <Button variant="text" aria-label={`Bajar ${e.name || 'extra'}`} disabled={i === value.length - 1} onClick={() => move(i, 1)}>
                    <IconArrowRight size={16} style={{ transform: 'rotate(90deg)' }} />
                  </Button>
                  <Button variant="text" aria-label={`Quitar ${e.name || 'extra'}`} onClick={() => onChange(value.filter((_, j) => j !== i))}>
                    <IconTrash size={16} />
                  </Button>
                </span>
              )}
            </div>
            <div className={styles.fields}>
              <TextField label="Nombre" placeholder="Rifle semiautomático" maxLength={120} disabled={readOnly} value={e.name} onChange={(ev) => set(i, { name: ev.target.value })} />
              <PriceField disabled={readOnly} value={e.price} onChange={(price) => set(i, { price })} />
              <TextField
                label="Grupo (opcional)"
                hint="Mismo grupo = el cliente elige una. Vacío = adicional (casilla)."
                placeholder="Rifle"
                maxLength={60}
                disabled={readOnly}
                list="grupos-extras"
                value={e.group ?? ''}
                onChange={(ev) => set(i, { group: ev.target.value || null, isDefault: ev.target.value ? e.isDefault : false })}
              />
            </div>
            <SelectField
              label="Limitar por inventario (opcional)"
              hint="Si eliges un artículo, por turno solo se reservan tantos como haya en existencia (p. ej. 3 rifles full auto). No se descuenta: se presta y regresa."
              disabled={readOnly}
              value={e.productId ?? ''}
              onChange={(ev) => set(i, { productId: ev.target.value || null })}
              options={[{ value: '', label: 'Sin tope' }, ...products.map((p) => ({ value: p.id, label: `${p.name} · ${p.stock} en existencia` }))]}
            />
            <div className={styles.switches}>
              {e.group && <Switch label="Viene elegida por defecto" showLabel checked={e.isDefault} disabled={readOnly} onChange={(v) => set(i, { isDefault: v })} />}
              <Switch label="Activo" showLabel checked={e.active} disabled={readOnly} onChange={(v) => set(i, { active: v })} />
            </div>
          </li>
        ))}
      </ol>
      <datalist id="grupos-extras">
        {groups.map((g) => (
          <option key={g} value={g} />
        ))}
      </datalist>
      {!readOnly && (
        <div className={styles.add}>
          <Button
            variant="secondary"
            iconStart={<IconPlus size={16} />}
            onClick={() => {
              const g = groups[0] ?? 'Rifle';
              onChange([...value, blank(g, !value.some((e) => e.group === g))]);
            }}
          >
            Opción de un grupo
          </Button>
          <Button variant="secondary" iconStart={<IconPlus size={16} />} onClick={() => onChange([...value, blank(null)])}>
            Adicional
          </Button>
        </div>
      )}
    </div>
  );
}

/** F36 · sección «Extras» del paquete en el panel: carga y guarda con la API (lista completa + versión). */
export function PackageExtrasSection({
  packageId,
  canEdit,
  onDirtyChange,
  onVersion,
}: {
  packageId: string;
  canEdit: boolean;
  onDirtyChange?: (dirty: boolean) => void;
  /** La versión de los extras es la del paquete: al guardar, el editor del paquete toma la nueva. */
  onVersion?: (version: string) => void;
}) {
  const [doc, setDoc] = useState<ExtrasDoc | null>(null);
  const [saved, setSaved] = useState('');
  const [state, setState] = useState<'loading' | 'ready' | 'pending' | 'error'>('loading');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [products, setProducts] = useState<StockOption[]>([]);
  useEffect(() => {
    // Inventario para el tope por turno (solo Administrador; si falla, se edita sin tope).
    if (canEdit) void listStock().then((l) => setProducts(l.filter((x) => x.active && !x.sellable).map((x) => ({ id: x.id, name: x.name, stock: x.stock }))), () => setProducts([]));
  }, [canEdit]);

  const load = useCallback(async () => {
    setState('loading');
    try {
      const d = await getPackageExtras(packageId);
      setDoc(d);
      setSaved(JSON.stringify(d.extras));
      setState('ready');
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) return setState('pending');
      setError(e instanceof ApiError ? e.message : 'No pudimos cargar los extras.');
      setState('error');
    }
  }, [packageId]);
  useEffect(() => void load(), [load]);
  // Avisa al panel si hay extras sin guardar (para preguntar al cerrar).
  const dirty = Boolean(doc) && JSON.stringify(doc!.extras) !== saved;
  useEffect(() => {
    onDirtyChange?.(dirty);
  }, [dirty, onDirtyChange]);
  useEffect(() => () => onDirtyChange?.(false), [onDirtyChange]);

  async function save() {
    if (!doc) return;
    const problem = extrasProblem(doc.extras);
    if (problem) return toast.error(problem);
    setBusy(true);
    try {
      const d = await savePackageExtras(packageId, doc);
      setDoc(d);
      setSaved(JSON.stringify(d.extras));
      onVersion?.(d.version);
      toast.success('Extras guardados. Ya se ofrecen al reservar este paquete.');
    } catch (e) {
      toast.error(e instanceof ApiError ? e.message : 'No pudimos guardar los extras.');
      if (e instanceof ApiError && e.status === 409) await load();
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className={shared.subsection}>
      <h3 className={shared.subTitle}>Extras con costo</h3>
      <p className={shared.muted}>Lo que el cliente puede elegir al reservar y se suma a su total (p. ej. tipo de rifle o mira telescópica). No son consumibles: los consumibles se descuentan del inventario al llegar y no se cobran.</p>
      {state === 'pending' ? (
        <FormAlert inline>Extras: pendiente. La API publicada todavía no tiene los extras por paquete (solicitud F36 a Kevin).</FormAlert>
      ) : state === 'error' ? (
        <>
          <FormAlert inline>{error}</FormAlert>
          <Button variant="secondary" onClick={() => void load()}>
            Reintentar
          </Button>
        </>
      ) : !doc ? (
        <p className={shared.muted}>Cargando extras…</p>
      ) : (
        <>
          <PackageExtrasEditor value={doc.extras} readOnly={!canEdit} products={products} onChange={(extras) => setDoc({ ...doc, extras })} />
          {canEdit && (
            <Button loading={busy} disabled={JSON.stringify(doc.extras) === saved} onClick={() => void save()}>
              Guardar extras
            </Button>
          )}
        </>
      )}
    </div>
  );
}
