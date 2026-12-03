import { useEffect, useState } from 'react';
import { Button, FormAlert, Switch, TextField } from '@/components/ui';
import { IconChevronLeft, IconChevronRight, IconPlus } from '@/components/icons/icons';
import { ApiError } from '@/lib/api';
import { money } from './format';
import {
  MAX_OPTIONS,
  optionsDraftOf,
  saveProductOptions,
  suggestOptionSku,
  validateOptions,
  type ApiAdminProduct,
  type OptionsDraft,
} from './productosApi';
import styles from './ProductOptionsEditor.module.css';

const SUGGESTED = ['Calibre', 'Color', 'Diámetro', 'Presentación'];

/**
 * F29 · Opciones del producto (calibre, color, diámetro…): cada una con su SKU, precio y existencias.
 * Se guarda la lista COMPLETA con `version` (409 = alguien la cambió: recargar). El precio del producto pasa a ser
 * el de la opción más barata. Una opción con ventas o movimientos no se borra: se desactiva.
 */
export function ProductOptionsEditor({ product, onChanged }: { product: ApiAdminProduct; onChanged: () => Promise<void> }) {
  const [draft, setDraft] = useState<OptionsDraft>(() => optionsDraftOf(product));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const configured = product.options.length > 0;

  // Producto distinto o versión nueva desde el servidor: se recarga el borrador.
  useEffect(() => {
    setDraft(optionsDraftOf(product));
    setError(null);
  }, [product.id, product.optionsVersion]); // eslint-disable-line react-hooks/exhaustive-deps

  const setRow = (key: string, patch: Partial<OptionsDraft['rows'][number]>) =>
    setDraft((d) => ({ ...d, rows: d.rows.map((r) => (r.key === key ? { ...r, ...patch } : r)) }));
  const move = (i: number, dir: -1 | 1) =>
    setDraft((d) => {
      const rows = [...d.rows];
      const j = i + dir;
      if (j < 0 || j >= rows.length) return d;
      [rows[i], rows[j]] = [rows[j]!, rows[i]!];
      return { ...d, rows };
    });
  const addRow = () =>
    setDraft((d) => ({ ...d, rows: [...d.rows, { key: crypto.randomUUID(), sku: '', value: '', price: d.rows.at(-1)?.price ?? '', active: true }] }));
  const removeRow = (key: string) => setDraft((d) => ({ ...d, rows: d.rows.filter((r) => r.key !== key) }));

  async function save(next: OptionsDraft) {
    const problem = validateOptions(next);
    if (problem) return setError(problem);
    setBusy(true);
    setError(null);
    try {
      await saveProductOptions(product.id, next);
      await onChanged();
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        await onChanged().catch(() => undefined);
        setError(`${e.message.replace(/\.?$/, '.')} Recargamos las opciones: revisa y vuelve a guardar. (Si quitaste una opción con ventas o movimientos, desactívala en lugar de quitarla).`);
      } else setError(e instanceof ApiError ? e.message : 'No pudimos guardar las opciones.');
    } finally {
      setBusy(false);
    }
  }

  const prices = draft.rows.map((r) => Number(r.price.replace(',', '.'))).filter((n) => n > 0);
  const stockOf = (id?: string) => (id ? product.options.find((o) => o.id === id)?.stock : undefined);

  return (
    <div className={styles.root}>
      <div className={styles.head}>
        <strong>Opciones (calibre, color, diámetro…)</strong>
        <span className={styles.hint}>
          {configured
            ? `El precio en la tienda es «desde» la opción activa más barata${prices.length ? ` (${money(Math.min(...prices))})` : ''}. Las existencias se llevan por opción.`
            : 'Úsalas si el mismo producto se vende en varias versiones con su propio precio y existencias (ej. calibre .22 y .25). Para empezar, sus existencias deben estar en 0.'}
        </span>
      </div>

      {draft.rows.length === 0 ? (
        <Button variant="secondary" iconStart={<IconPlus size={16} />} disabled={busy} onClick={addRow}>
          Agregar opciones
        </Button>
      ) : (
        <>
          <TextField
            label="¿Qué elige el cliente?"
            hint={`Ej.: ${SUGGESTED.join(', ')}. Se ve como «Elige tu calibre».`}
            maxLength={40}
            value={draft.name}
            list="opciones-sugeridas"
            onChange={(e) => setDraft((d) => ({ ...d, name: e.target.value }))}
          />
          <datalist id="opciones-sugeridas">
            {SUGGESTED.map((s) => (
              <option key={s} value={s} />
            ))}
          </datalist>

          <ol className={styles.list}>
            {draft.rows.map((r, i) => {
              const stock = stockOf(r.id);
              return (
                <li key={r.key} className={styles.row}>
                  <div className={styles.fields}>
                    <TextField
                      label="Valor"
                      placeholder=".22"
                      maxLength={60}
                      value={r.value}
                      onChange={(e) => setRow(r.key, { value: e.target.value })}
                      onBlur={() => !r.sku.trim() && r.value.trim() && setRow(r.key, { sku: suggestOptionSku(product.sku, r.value) })}
                    />
                    <TextField label="SKU" maxLength={80} value={r.sku} onChange={(e) => setRow(r.key, { sku: e.target.value.replace(/\s/g, '') })} />
                    <TextField label="Precio (MXN)" inputMode="decimal" value={r.price} onChange={(e) => setRow(r.key, { price: e.target.value.replace(/[^\d.,]/g, '') })} />
                  </div>
                  <div className={styles.rowFoot}>
                    <Switch label={`${r.value || 'Opción'} activa`} showLabel checked={r.active} onChange={(active) => setRow(r.key, { active })} />
                    <span className={styles.hint}>{stock !== undefined ? `${stock} pzas.` : 'Nueva'}</span>
                    <span className={styles.tools}>
                      <Button variant="secondary" aria-label={`Subir ${r.value}`} disabled={busy || i === 0} onClick={() => move(i, -1)}>
                        <IconChevronLeft size={14} className={styles.up} />
                      </Button>
                      <Button variant="secondary" aria-label={`Bajar ${r.value}`} disabled={busy || i === draft.rows.length - 1} onClick={() => move(i, 1)}>
                        <IconChevronRight size={14} className={styles.up} />
                      </Button>
                      <Button variant="text" disabled={busy} onClick={() => removeRow(r.key)}>
                        Quitar
                      </Button>
                    </span>
                  </div>
                </li>
              );
            })}
          </ol>

          {draft.rows.length < MAX_OPTIONS && (
            <Button variant="secondary" iconStart={<IconPlus size={16} />} disabled={busy} onClick={addRow}>
              Agregar otra opción
            </Button>
          )}
        </>
      )}

      {error && <FormAlert inline>{error}</FormAlert>}

      {(draft.rows.length > 0 || configured) && (
        <Button size="lg" fullWidth loading={busy} onClick={() => void save(draft)}>
          {draft.rows.length === 0 ? 'Quitar opciones (volver a producto simple)' : 'Guardar opciones'}
        </Button>
      )}
      <p className={styles.hint}>
        Una opción con ventas o movimientos de inventario no se puede quitar: apágala con su interruptor. Las existencias de cada opción se registran abajo, en «Existencias».
      </p>
    </div>
  );
}
