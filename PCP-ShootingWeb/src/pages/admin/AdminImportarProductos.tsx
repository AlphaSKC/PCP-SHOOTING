import { useEffect, useMemo, useRef, useState } from 'react';
import { Button, Chip, ChipGroup, DataTable, EmptyState, FileField, FormAlert, KpiCard, KpiGrid, SelectField, StatusBadge, Switch, type Column } from '@/components/ui';
import { money } from '@/features/admin/format';
import { Section } from '@/features/admin/ui';
import { readTextFile } from '@/features/admin/importacion/csv';
import { parseWooCsv, type WooParse } from '@/features/admin/importacion/woo';
import { templateCsv } from '@/features/admin/importacion/template';
import {
  BATCH_MAX_ENTRIES,
  applyBatch,
  batchEntries,
  buildBatch,
  buildPlan,
  downloadText,
  exportStoreCsv,
  loadContext,
  resultsCsv,
  rootCategories,
  suggestMapping,
  uploadPhotos,
  validateBatch,
  withServerResult,
  type BatchResult,
  type Context,
  type Mapping,
  type PhotoResult,
  type PlanItem,
  type Progress,
} from '@/features/admin/importacion/importer';
import { ApiError } from '@/lib/api';
import { toast } from '@/lib/toast';
import styles from './AdminShared.module.css';
import own from './AdminImportarProductos.module.css';
import { confirmDialog } from '@/lib/confirm';

type Filter = 'todos' | 'crear' | 'actualizar' | 'error' | 'omitir';
const ACTION: Record<PlanItem['action'], { label: string; tone: 'success' | 'info' | 'neutral' | 'danger' }> = {
  crear: { label: 'Nuevo', tone: 'success' },
  actualizar: { label: 'Actualizar', tone: 'info' },
  omitir: { label: 'Se omite', tone: 'neutral' },
  error: { label: 'Error', tone: 'danger' },
};
const PHOTO_TONE: Record<PhotoResult['status'], 'success' | 'neutral' | 'danger'> = { subidas: 'success', omitidas: 'neutral', error: 'danger' };

const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/**
 * Panel → Productos → «Importar / Exportar» (F30): carga masiva desde el CSV de WooCommerce del cliente.
 * 1) CSV (+ fotos por SKU) → 2) validación automática con la API, fila por fila, sin guardar → 3) Importar (todo o nada)
 * → 4) fotos con los ids definitivos → 5) resultado descargable.
 */
export function AdminImportarProductos() {
  const [fileName, setFileName] = useState('');
  const [parsed, setParsed] = useState<WooParse | null>(null);
  const [photos, setPhotos] = useState<File[]>([]);
  const [ctx, setCtx] = useState<Context | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [catMap, setCatMap] = useState<Mapping>({});
  const [brandMap, setBrandMap] = useState<Mapping>({});
  const [publishAll, setPublishAll] = useState(false);
  const [updateStock, setUpdateStock] = useState(true);
  const [filter, setFilter] = useState<Filter>('todos');
  // Validación con la API (F30, soloValidar=true).
  const [validation, setValidation] = useState<BatchResult | null>(null);
  const [validating, setValidating] = useState(false);
  const [validationError, setValidationError] = useState<string | null>(null);
  // Aplicación y fotos.
  const [stage, setStage] = useState<'preview' | 'aplicando' | 'fotos' | 'hecho'>('preview');
  const [applied, setApplied] = useState<BatchResult | null>(null);
  const [photoResults, setPhotoResults] = useState<PhotoResult[]>([]);
  const [progress, setProgress] = useState<Progress | null>(null);
  const [exporting, setExporting] = useState(false);
  const seq = useRef(0);

  const localPlan = useMemo(() => (parsed && ctx ? buildPlan(parsed.products, ctx, photos) : null), [parsed, ctx, photos]);
  const batch = useMemo(() => (localPlan ? buildBatch(localPlan, catMap, brandMap, { publishAll, updateStock }) : null), [localPlan, catMap, brandMap, publishAll, updateStock]);
  const entries = batch ? batchEntries(batch) : 0;
  const tooBig = entries > BATCH_MAX_ENTRIES;
  const busy = stage === 'aplicando' || stage === 'fotos';

  // Cada cambio del lote (archivo, equivalencias, opciones) se vuelve a validar con la API, sin guardar nada.
  useEffect(() => {
    setValidation(null);
    setValidationError(null);
    if (!batch || batch.length === 0 || tooBig || stage !== 'preview') return;
    const n = ++seq.current;
    setValidating(true);
    const t = window.setTimeout(() => {
      validateBatch(batch).then(
        (r) => n === seq.current && setValidation(r),
        (e) => n === seq.current && setValidationError(errorText(e, 'No pudimos validar el lote con el servidor.')),
      ).finally(() => n === seq.current && setValidating(false));
    }, 500);
    return () => window.clearTimeout(t);
  }, [batch, tooBig, stage]);

  const plan = localPlan && (applied ?? validation) ? withServerResult(localPlan, (applied ?? validation)!) : localPlan;

  async function onFile(file: File | undefined) {
    if (!file) return;
    setError(null);
    setStage('preview');
    setApplied(null);
    setPhotoResults([]);
    setProgress(null);
    setFileName(file.name);
    if (!/\.csv$/i.test(file.name)) {
      setParsed(null);
      return setError('Elige un archivo .csv. En Excel: Archivo → Guardar como → «CSV UTF-8 (delimitado por comas)».');
    }
    setLoading(true);
    try {
      const [text, context] = await Promise.all([readTextFile(file), loadContext()]);
      const p = parseWooCsv(text);
      if (p.columnsMissing.length) {
        setParsed(null);
        return setError(`Al archivo le faltan columnas: ${p.columnsMissing.join(', ')}. Usa la plantilla o la exportación de WooCommerce.`);
      }
      const pl = buildPlan(p.products, context, photos);
      setCatMap(suggestMapping(pl.categoryNames, rootCategories(context).map((c) => ({ id: c.id, name: c.name, slug: c.slug }))));
      setBrandMap(suggestMapping(pl.brandNames, context.brands.map((b) => ({ id: b.id, name: b.name, slug: b.slug }))));
      setCtx(context);
      setParsed(p);
    } catch (e) {
      setError(errorText(e, 'No pudimos leer el archivo.'));
    } finally {
      setLoading(false);
    }
  }

  async function onImport() {
    if (!batch || !localPlan || !validation?.valido) return;
    const n = batch.length;
    const ok = await confirmDialog({
      title: `¿Importar ${n} producto${n === 1 ? '' : 's'}?`,
      message: 'Se guardan todos o ninguno. Los que ya existen (mismo SKU) se actualizan.',
      confirmLabel: 'Importar',
    });
    if (!ok) return;
    setStage('aplicando');
    setError(null);
    try {
      const r = await applyBatch(batch);
      if (!r.aplicado) {
        // 422: el catálogo cambió desde la validación. No se guardó nada; se muestran los errores.
        setValidation(r);
        setStage('preview');
        toast.error('No se importó nada: hay filas con error. Revísalas en la vista previa.');
        return;
      }
      setApplied(r);
      setStage('fotos');
      const ph = await uploadPhotos(localPlan, r, setProgress);
      setPhotoResults(ph);
      setStage('hecho');
      const created = r.filas.filter((f) => f.resultado === 'creado').length;
      const updated = r.filas.filter((f) => f.resultado === 'actualizado').length;
      const photoErrors = ph.filter((x) => x.status === 'error').length;
      const msg = `Importación terminada: ${created} nuevo${created === 1 ? '' : 's'} y ${updated} actualizado${updated === 1 ? '' : 's'}.`;
      if (photoErrors) toast.error(`${msg} ${photoErrors} producto${photoErrors === 1 ? '' : 's'} con fotos sin subir.`);
      else toast.success(msg);
    } catch (e) {
      setStage('preview');
      setError(`${errorText(e, 'La importación se detuvo.')} No se guardó nada del lote; puedes volver a intentarlo (no duplica).`);
    }
  }

  function backToPreview() {
    setStage('preview');
    setApplied(null);
    setPhotoResults([]);
    setProgress(null);
    // Contexto fresco: lo recién importado ahora cuenta como «Actualizar».
    void loadContext().then(setCtx, () => undefined);
  }

  async function onExport() {
    setExporting(true);
    try {
      downloadText(`tienda-pcp-${new Date().toISOString().slice(0, 10)}.csv`, await exportStoreCsv());
      toast.success('Exportación descargada.');
    } catch (e) {
      toast.error(errorText(e, 'No pudimos exportar la tienda.'));
    } finally {
      setExporting(false);
    }
  }

  const counts = plan
    ? {
        crear: plan.items.filter((i) => i.action === 'crear').length,
        actualizar: plan.items.filter((i) => i.action === 'actualizar').length,
        error: plan.items.filter((i) => i.action === 'error').length,
        omitir: plan.items.filter((i) => i.action === 'omitir').length,
        options: plan.items.filter((i) => i.source.type === 'variable' && i.action !== 'omitir').length,
        hidden: plan.items.filter((i) => i.action !== 'omitir' && !i.source.published).length,
        photos: plan.items.reduce((s, i) => s + (i.action !== 'omitir' ? i.photos.length : 0), 0),
      }
    : null;

  const rows = (plan?.items ?? []).filter((i) => filter === 'todos' || i.action === filter);
  const priceText = (i: PlanItem) => {
    const v = i.source.variations;
    if (i.source.type === 'variable') {
      const prices = v.map((x) => x.price).filter((n): n is number => n != null && !Number.isNaN(n));
      return prices.length ? `Desde ${money(Math.min(...prices))}` : '—';
    }
    return i.source.price && i.source.price > 0 ? money(i.source.price) : '—';
  };
  const stockText = (i: PlanItem) =>
    i.source.type === 'variable' ? String(i.source.variations.reduce((s, x) => s + (x.stock && !Number.isNaN(x.stock) ? x.stock : 0), 0)) : String(i.source.stock ?? 0);
  const columns: Column<PlanItem>[] = [
    { key: 'line', header: 'Fila', hideOnMobile: true, render: (i) => i.line },
    {
      key: 'name',
      header: 'Producto',
      render: (i) => (
        <span className={styles.stack}>
          <strong>{i.name || '—'}</strong>
          <span>
            {i.sku}
            {i.source.type === 'variable' ? ` · ${i.source.optionName ?? 'Opción'}: ${i.source.variations.map((v) => v.value).join(', ')}` : ''}
          </span>
        </span>
      ),
    },
    { key: 'tax', header: 'Categoría · tipo · marca', hideOnMobile: true, render: (i) => [i.category, i.type, i.brand].filter(Boolean).join(' › ') || '—' },
    { key: 'price', header: 'Precio', hideOnMobile: true, render: priceText },
    { key: 'stock', header: 'Exist.', hideOnMobile: true, render: stockText },
    {
      key: 'action',
      header: stage === 'hecho' ? 'Resultado' : 'Qué pasará',
      render: (i) => (
        <span className={styles.stack}>
          <StatusBadge tone={ACTION[i.action].tone}>{stage === 'hecho' && i.action === 'crear' ? 'Creado' : stage === 'hecho' && i.action === 'actualizar' ? 'Actualizado' : ACTION[i.action].label}</StatusBadge>
          {i.reason && <span>{i.reason}</span>}
          {i.action !== 'omitir' && i.photos.length > 0 && <span>{i.photos.length} foto{i.photos.length === 1 ? '' : 's'}</span>}
        </span>
      ),
    },
  ];

  const mapOptions = (list: { id: string | null; name: string }[], name: string) => [
    { value: '', label: `Crear nueva: «${name}»` },
    ...list.filter((x) => x.id).map((x) => ({ value: x.id!, label: `Usar existente: ${x.name}` })),
  ];
  const canImport = Boolean(validation?.valido) && !validating && !tooBig && stage === 'preview' && (batch?.length ?? 0) > 0;

  return (
    <div className={own.wrap}>
      <Section
        title="Importar productos desde Excel (CSV)"
        actions={
          <span className={own.actions}>
            <Button variant="secondary" onClick={() => downloadText('plantilla-productos-pcp.csv', templateCsv())}>
              Descargar plantilla
            </Button>
            <Button variant="secondary" loading={exporting} onClick={() => void onExport()}>
              Exportar tienda actual
            </Button>
          </span>
        }
      >
        <p className={styles.muted}>
          Usa el formato de WooCommerce (el mismo de la tienda anterior). El <strong>SKU</strong> identifica cada producto: si ya existe se actualiza, si no se crea. Los productos con calibres, colores o diámetros (filas <code>variable</code> + <code>variation</code>) entran como un producto con sus opciones. Se guarda <strong>todo o nada</strong>, y volver a importar no duplica.
        </p>
        <ol className={own.steps}>
          <li>
            Descarga la plantilla: la segunda fila (<strong>AYUDA</strong>) explica qué va en cada columna y las filas <strong>EJEMPLO-</strong> muestran un producto normal y uno con calibres. <strong>Bórralas</strong> y escribe tus productos debajo del encabezado (si se te olvida, el importador las ignora).
          </li>
          <li>En Excel: <strong>Archivo → Guardar como → CSV UTF-8 (delimitado por comas)</strong>.</li>
          <li>Fotos (opcional): nómbralas con el SKU del producto — <code>HLA-VNT600.jpg</code> es la principal y <code>HLA-VNT600_2.jpg</code>, <code>HLA-VNT600_3.jpg</code>… las demás (JPG, PNG o WebP, hasta 5 MB).</li>
          <li>El servidor revisa el archivo solo (sin guardar). Corrige lo que marque en rojo y pulsa «Importar».</li>
        </ol>
        <div className={own.inputs}>
          <FileField label="Archivo CSV" accept=".csv,text/csv" fileName={fileName} disabled={busy} onChange={(e) => void onFile(e.target.files?.[0])} />
          <FileField
            label="Fotos (opcional, puedes elegir varias)"
            accept="image/jpeg,image/png,image/webp"
            multiple
            disabled={busy}
            fileName={photos.length ? `${photos.length} foto${photos.length === 1 ? '' : 's'}` : ''}
            onChange={(e) => setPhotos(Array.from(e.target.files ?? []))}
          />
        </div>
        {loading && <p className={styles.muted}>Leyendo el archivo y la tienda actual…</p>}
        {error && <FormAlert inline>{error}</FormAlert>}
      </Section>

      {plan && counts && parsed && ctx && (
        <>
          <KpiGrid>
            <KpiCard label={stage === 'hecho' ? 'Creados' : 'Productos nuevos'} value={String(counts.crear)} highlight={counts.crear > 0} hint={counts.options ? `${counts.options} con opciones` : undefined} />
            <KpiCard label={stage === 'hecho' ? 'Actualizados' : 'Se actualizan'} value={String(counts.actualizar)} />
            <KpiCard label="Con error" value={String(counts.error)} highlight={counts.error > 0} hint={counts.omitir ? `${counts.omitir} se omiten` : undefined} />
            <KpiCard label="Fotos" value={String(counts.photos)} hint={plan.unmatchedPhotos.length ? `${plan.unmatchedPhotos.length} sin SKU` : undefined} />
          </KpiGrid>

          {parsed.ignored > 0 && (
            <p className={styles.muted}>
              Se ignoraron {parsed.ignored} fila{parsed.ignored === 1 ? '' : 's'} de ayuda o ejemplo de la plantilla (no se importan).
            </p>
          )}
          {parsed.problems.length > 0 && (
            <FormAlert inline>
              {parsed.problems.length} fila{parsed.problems.length === 1 ? '' : 's'} del archivo no se pudieron leer:{' '}
              {parsed.problems
                .slice(0, 5)
                .map((p) => `fila ${p.line}: ${p.message}`)
                .join(' · ')}
              {parsed.problems.length > 5 ? ' …' : ''}
            </FormAlert>
          )}
          {plan.unmatchedPhotos.length > 0 && (
            <FormAlert inline>
              Fotos que no coinciden con ningún SKU del archivo: {plan.unmatchedPhotos.slice(0, 8).join(', ')}
              {plan.unmatchedPhotos.length > 8 ? ' …' : ''}
            </FormAlert>
          )}
          {tooBig && (
            <FormAlert inline>
              El archivo tiene {entries} registros (productos + opciones) y el máximo por importación es {BATCH_MAX_ENTRIES}. Divídelo en dos archivos.
            </FormAlert>
          )}

          {stage === 'preview' && (
            <>
              {ctx.categories === null ? (
                <FormAlert inline>Categorías y marcas de la tienda todavía no están disponibles. Los productos se importarán sin categoría ni marca.</FormAlert>
              ) : (
                <div className={own.maps}>
                  <Section title="Categorías del archivo">
                    <p className={styles.muted}>
                      Elige si cada categoría principal se crea o equivale a una que ya tienes. Sus tipos (p. ej. Munición › Pellets) se crean dentro de ella si no existen.
                      {plan.typeNames.size ? ` Tipos en el archivo: ${[...plan.typeNames.values()].map((t) => `${t.root} › ${t.name}`).join(', ')}.` : ''}
                    </p>
                    {plan.categoryNames.size === 0 && <p className={styles.muted}>El archivo no trae categorías.</p>}
                    {[...plan.categoryNames].map(([key, name]) => (
                      <SelectField key={key} label={name} value={catMap[key] ?? ''} onChange={(e) => setCatMap((m) => ({ ...m, [key]: e.target.value }))} options={mapOptions(rootCategories(ctx), name)} />
                    ))}
                  </Section>
                  <Section title="Marcas de los productos">
                    <p className={styles.muted}>Las marcas nuevas se crean ocultas del carrusel de patrocinadores de la portada (son marcas de producto).</p>
                    {plan.brandNames.size === 0 && <p className={styles.muted}>El archivo no trae marcas.</p>}
                    {[...plan.brandNames].map(([key, name]) => (
                      <SelectField key={key} label={name} value={brandMap[key] ?? ''} onChange={(e) => setBrandMap((m) => ({ ...m, [key]: e.target.value }))} options={mapOptions(ctx.brands, name)} />
                    ))}
                  </Section>
                </div>
              )}

              <Section title="Opciones">
                <Switch
                  label={`Publicar todos al importar${counts.hidden ? ` (${counts.hidden} vienen como borrador en el archivo)` : ''}`}
                  showLabel
                  checked={publishAll}
                  onChange={setPublishAll}
                />
                <Switch label="En productos que ya existen, ajustar las existencias al valor del archivo" showLabel checked={updateStock} onChange={setUpdateStock} />
                <p className={styles.muted}>
                  Sin «Publicar todos», solo se publican los que traen <code>Published = 1</code>; los nuevos que no, entran ocultos y los que ya existen conservan su estado. Las existencias del archivo son el <strong>saldo final</strong> (no se suman).
                </p>
              </Section>

              <div className={own.validation} role="status" aria-live="polite">
                {validating ? (
                  <p className={styles.muted}>Revisando el archivo con el servidor…</p>
                ) : validationError ? (
                  <FormAlert inline>{validationError}</FormAlert>
                ) : validation ? (
                  validation.valido ? (
                    <p className={own.ok}>✓ El servidor revisó el archivo: todo listo para importar. Aún no se ha guardado nada.</p>
                  ) : (
                    <FormAlert inline>
                      El servidor encontró {counts.error} fila{counts.error === 1 ? '' : 's'} con error (filtra «Con error» abajo). Corrígelas en el archivo y vuelve a elegirlo: no se importa nada hasta que todo esté bien.
                    </FormAlert>
                  )
                ) : null}
              </div>

              <Button size="lg" fullWidth disabled={!canImport} onClick={() => void onImport()}>
                Importar {batch?.length ?? 0} producto{batch?.length === 1 ? '' : 's'}
              </Button>
            </>
          )}

          {busy && (
            <div className={own.progress} role="status" aria-live="polite">
              <div className={own.bar}>
                <span style={{ width: stage === 'aplicando' ? '35%' : `${progress?.total ? 35 + Math.round((progress.done / progress.total) * 65) : 100}%` }} />
              </div>
              <span className={styles.muted}>
                {stage === 'aplicando' ? 'Guardando el lote en el servidor (todo o nada)…' : `Subiendo fotos ${progress?.done ?? 0} de ${progress?.total ?? 0}…${progress?.current ? ` · ${progress.current}` : ''}`}
              </span>
            </div>
          )}

          {stage === 'hecho' && applied && (
            <Section
              title="Resultado"
              actions={
                <Button variant="secondary" onClick={() => downloadText('resultado-importacion.csv', resultsCsv(applied, plan, photoResults))}>
                  Descargar resultado
                </Button>
              }
            >
              <p className={own.ok}>✓ Lote guardado completo. Clave del lote: {applied.idLote}</p>
              {photoResults.length > 0 && (
                <DataTable
                  caption="Fotos"
                  rows={photoResults}
                  rowKey={(r) => r.sku}
                  empty=""
                  columns={[
                    { key: 'p', header: 'Producto', render: (r) => <span className={styles.stack}><strong>{r.name}</strong><span>{r.sku}</span></span> },
                    { key: 's', header: 'Fotos', render: (r) => <StatusBadge tone={PHOTO_TONE[r.status]}>{r.status}</StatusBadge> },
                    { key: 'm', header: 'Detalle', render: (r) => r.message },
                  ]}
                />
              )}
              <Button variant="text" onClick={backToPreview}>
                Volver a la vista previa
              </Button>
            </Section>
          )}

          <Section title={stage === 'hecho' ? 'Detalle por producto' : 'Vista previa'}>
            <ChipGroup label="Filtrar">
              {(
                [
                  ['todos', `Todos (${plan.items.length})`],
                  ['crear', `${stage === 'hecho' ? 'Creados' : 'Nuevos'} (${counts.crear})`],
                  ['actualizar', `${stage === 'hecho' ? 'Actualizados' : 'Actualizar'} (${counts.actualizar})`],
                  ['error', `Con error (${counts.error})`],
                  ['omitir', `Se omiten (${counts.omitir})`],
                ] as [Filter, string][]
              ).map(([f, label]) => (
                <Chip key={f} selected={filter === f} onClick={() => setFilter(f)}>
                  {label}
                </Chip>
              ))}
            </ChipGroup>
            <div className={own.table}>
              <DataTable caption="Vista previa de la importación" columns={columns} rows={rows} rowKey={(i) => `${i.line}-${i.sku}`} empty="Nada en este filtro." />
            </div>
          </Section>
        </>
      )}

      {!plan && !loading && !error && <EmptyState title="Elige el archivo CSV para ver la vista previa" description="Nada se guarda hasta que pulses «Importar»." />}
    </div>
  );
}
