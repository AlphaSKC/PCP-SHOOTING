import { useMemo, useState } from 'react';
import { Button, Chip, ChipGroup, DataTable, EmptyState, FileField, FormAlert, KpiCard, KpiGrid, SelectField, StatusBadge, Switch, type Column } from '@/components/ui';
import { money } from '@/features/admin/format';
import { Section } from '@/features/admin/ui';
import { readTextFile } from '@/features/admin/importacion/csv';
import { parseWooCsv, type WooParse } from '@/features/admin/importacion/woo';
import { templateCsv } from '@/features/admin/importacion/template';
import {
  buildPlan,
  downloadText,
  exportStoreCsv,
  loadContext,
  resultsCsv,
  runImport,
  suggestMapping,
  type Context,
  type ItemResult,
  type Mapping,
  type PlanItem,
  type Progress,
} from '@/features/admin/importacion/importer';
import { ApiError } from '@/lib/api';
import { toast } from '@/lib/toast';
import { cx } from '@/lib/format';
import styles from './AdminShared.module.css';
import own from './AdminImportarProductos.module.css';

type Filter = 'todos' | 'crear' | 'actualizar' | 'omitir';
const ACTION: Record<PlanItem['action'], { label: string; tone: 'success' | 'info' | 'neutral' }> = {
  crear: { label: 'Nuevo', tone: 'success' },
  actualizar: { label: 'Actualizar', tone: 'info' },
  omitir: { label: 'Se omite', tone: 'neutral' },
};
const RESULT_TONE: Record<ItemResult['status'], 'success' | 'info' | 'neutral' | 'danger'> = { creado: 'success', actualizado: 'info', omitido: 'neutral', error: 'danger' };


/**
 * Panel → Productos → «Importar / Exportar»: carga masiva de la tienda desde el CSV de WooCommerce del cliente.
 * 1) Elegir CSV (y fotos nombradas por SKU) → 2) Vista previa y equivalencias de categorías/marcas → 3) Importar → 4) Resultado descargable.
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
  const [progress, setProgress] = useState<Progress | null>(null);
  const [results, setResults] = useState<ItemResult[] | null>(null);
  const [exporting, setExporting] = useState(false);

  const plan = useMemo(() => (parsed && ctx ? buildPlan(parsed.products, ctx, photos) : null), [parsed, ctx, photos]);
  const running = progress !== null && results === null;

  async function onFile(file: File | undefined) {
    if (!file) return;
    setError(null);
    setResults(null);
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
      setCtx(context);
      setParsed(p);
      const pl = buildPlan(p.products, context, photos);
      setCatMap(suggestMapping(pl.categoryNames, (context.categories ?? []).map((c) => ({ id: c.id, name: c.name, slug: c.slug }))));
      setBrandMap(suggestMapping(pl.brandNames, context.brands.map((b) => ({ id: b.id, name: b.name, slug: b.slug }))));
    } catch (e) {
      setError(e instanceof ApiError ? e.message : 'No pudimos leer el archivo.');
    } finally {
      setLoading(false);
    }
  }

  async function onImport() {
    if (!plan || !ctx) return;
    const todo = plan.items.filter((i) => i.action !== 'omitir').length;
    if (!window.confirm(`¿Importar ${todo} producto${todo === 1 ? '' : 's'}? Los que ya existen (mismo SKU) se actualizan.`)) return;
    setResults(null);
    setProgress({ done: 0, total: todo, current: '' });
    try {
      const r = await runImport(plan, ctx, catMap, brandMap, { publishAll, updateStock }, setProgress);
      setResults(r);
      const ok = r.filter((x) => x.status === 'creado' || x.status === 'actualizado').length;
      const bad = r.filter((x) => x.status === 'error').length;
      if (bad) toast.error(`Importación terminada con ${bad} error${bad === 1 ? '' : 'es'}. ${ok} producto${ok === 1 ? '' : 's'} guardado${ok === 1 ? '' : 's'}.`);
      else toast.success(`Importación terminada: ${ok} producto${ok === 1 ? '' : 's'} guardado${ok === 1 ? '' : 's'}.`);
      // Contexto fresco: si se vuelve a importar, lo recién creado cuenta como «actualizar».
      setCtx(await loadContext());
    } catch (e) {
      setProgress(null);
      setError(e instanceof ApiError ? e.message : 'La importación se detuvo. Puedes volver a intentarlo: no duplica productos.');
    }
  }

  async function onExport() {
    setExporting(true);
    try {
      downloadText(`tienda-pcp-${new Date().toISOString().slice(0, 10)}.csv`, await exportStoreCsv());
      toast.success('Exportación descargada.');
    } catch (e) {
      toast.error(e instanceof ApiError ? e.message : 'No pudimos exportar la tienda.');
    } finally {
      setExporting(false);
    }
  }

  const counts = plan
    ? {
        crear: plan.items.filter((i) => i.action === 'crear').length,
        actualizar: plan.items.filter((i) => i.action === 'actualizar').length,
        omitir: plan.items.filter((i) => i.action === 'omitir').length,
        f29: plan.items.filter((i) => i.source.type === 'variable').length,
        hidden: plan.items.filter((i) => i.action !== 'omitir' && !i.source.published).length,
        photos: plan.items.reduce((s, i) => s + (i.action !== 'omitir' ? i.photos.length : 0), 0),
      }
    : null;

  const rows = (plan?.items ?? []).filter((i) => filter === 'todos' || i.action === filter);
  const columns: Column<PlanItem>[] = [
    { key: 'line', header: 'Fila', hideOnMobile: true, render: (i) => i.line },
    {
      key: 'name',
      header: 'Producto',
      render: (i) => (
        <span className={styles.stack}>
          <strong>{i.name || '—'}</strong>
          <span>{i.sku}</span>
        </span>
      ),
    },
    {
      key: 'tax',
      header: 'Categoría · tipo · marca',
      hideOnMobile: true,
      render: (i) => [i.category, i.type, i.brand].filter(Boolean).join(' › ') || '—',
    },
    { key: 'price', header: 'Precio', hideOnMobile: true, render: (i) => (i.source.price && i.source.price > 0 ? money(i.source.price) : '—') },
    { key: 'stock', header: 'Exist.', hideOnMobile: true, render: (i) => i.source.stock ?? 0 },
    {
      key: 'action',
      header: 'Qué pasará',
      render: (i) => (
        <span className={styles.stack}>
          <StatusBadge tone={ACTION[i.action].tone}>{ACTION[i.action].label}</StatusBadge>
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
          Usa el formato de WooCommerce (el mismo de la tienda anterior). Cada fila es un producto; el <strong>SKU</strong> lo identifica: si ya existe se actualiza, si no se crea. Volver a importar el mismo archivo no duplica nada.
        </p>
        <ol className={own.steps}>
          <li>
            Descarga la plantilla: la segunda fila (<strong>AYUDA</strong>) explica qué va en cada columna y las filas <strong>EJEMPLO-</strong> muestran un producto normal y uno con calibres. <strong>Bórralas</strong> y escribe tus productos debajo del encabezado (si se te olvida, el importador las ignora).
          </li>
          <li>En Excel: <strong>Archivo → Guardar como → CSV UTF-8 (delimitado por comas)</strong>.</li>
          <li>Fotos (opcional): nómbralas con el SKU — <code>HLA-VNT600.jpg</code> es la principal y <code>HLA-VNT600_2.jpg</code>, <code>HLA-VNT600_3.jpg</code>… las demás (JPG, PNG o WebP, hasta 5 MB).</li>
          <li>Revisa la vista previa y pulsa «Importar».</li>
        </ol>
        <div className={own.inputs}>
          <FileField label="Archivo CSV" accept=".csv,text/csv" fileName={fileName} disabled={running} onChange={(e) => void onFile(e.target.files?.[0])} />
          <FileField
            label="Fotos (opcional, puedes elegir varias)"
            accept="image/jpeg,image/png,image/webp"
            multiple
            disabled={running}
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
            <KpiCard label="Productos nuevos" value={String(counts.crear)} highlight={counts.crear > 0} />
            <KpiCard label="Se actualizan" value={String(counts.actualizar)} />
            <KpiCard label="Se omiten" value={String(counts.omitir)} hint={counts.f29 ? `${counts.f29} con opciones (F29)` : undefined} />
            <KpiCard label="Fotos" value={String(counts.photos)} hint={plan.unmatchedPhotos.length ? `${plan.unmatchedPhotos.length} sin SKU` : undefined} />
          </KpiGrid>

          {parsed.ignored > 0 && (
            <p className={styles.muted}>
              Se ignoraron {parsed.ignored} fila{parsed.ignored === 1 ? '' : 's'} de ayuda o ejemplo de la plantilla (no se importan).
            </p>
          )}
          {counts.f29 > 0 && (
            <FormAlert inline>
              {counts.f29 === 1 ? '1 producto tiene' : `${counts.f29} productos tienen`} opciones (calibre, color o diámetro) con precio y existencias por opción. Se importarán cuando Kevin publique las opciones por producto (F29); por ahora se omiten para no crear tarjetas repetidas.
            </FormAlert>
          )}
          {parsed.problems.length > 0 && (
            <FormAlert inline>
              {parsed.problems.length} fila{parsed.problems.length === 1 ? '' : 's'} con problemas en el archivo:{' '}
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

          {ctx.categories === null ? (
            <FormAlert inline>Categorías y marcas de la tienda: pendiente de backend (F24). Los productos se importarán sin categoría ni marca.</FormAlert>
          ) : (
            <div className={own.maps}>
              <Section title="Categorías del archivo">
                <p className={styles.muted}>Elige si cada una se crea o equivale a una que ya tienes. El «Tipo» (p. ej. Munición › Pellets) se asignará cuando exista F28.</p>
                {plan.categoryNames.size === 0 && <p className={styles.muted}>El archivo no trae categorías.</p>}
                {[...plan.categoryNames].map(([key, name]) => (
                  <SelectField
                    key={key}
                    label={name}
                    value={catMap[key] ?? ''}
                    disabled={running}
                    onChange={(e) => setCatMap((m) => ({ ...m, [key]: e.target.value }))}
                    options={mapOptions(ctx.categories ?? [], name)}
                  />
                ))}
              </Section>
              <Section title="Marcas de los productos">
                <p className={styles.muted}>Las marcas nuevas se crean ocultas del carrusel de patrocinadores de la portada (son marcas de producto).</p>
                {plan.brandNames.size === 0 && <p className={styles.muted}>El archivo no trae marcas.</p>}
                {[...plan.brandNames].map(([key, name]) => (
                  <SelectField
                    key={key}
                    label={name}
                    value={brandMap[key] ?? ''}
                    disabled={running}
                    onChange={(e) => setBrandMap((m) => ({ ...m, [key]: e.target.value }))}
                    options={mapOptions(ctx.brands, name)}
                  />
                ))}
              </Section>
            </div>
          )}

          <Section title="Opciones">
            <Switch
              label={`Publicar todos al importar${counts.hidden ? ` (${counts.hidden} vienen como borrador en el archivo)` : ''}`}
              showLabel
              checked={publishAll}
              disabled={running}
              onChange={setPublishAll}
            />
            <Switch label="En productos que ya existen, ajustar las existencias al valor del archivo" showLabel checked={updateStock} disabled={running} onChange={setUpdateStock} />
            <p className={styles.muted}>
              Sin «Publicar todos», solo se ven en la tienda los que traen <code>Published = 1</code>; los demás quedan ocultos y se publican desde la lista de productos.
            </p>
          </Section>

          {progress && (
            <div className={own.progress} role="status" aria-live="polite">
              <div className={own.bar}>
                <span style={{ width: `${progress.total ? Math.round((progress.done / progress.total) * 100) : 0}%` }} />
              </div>
              <span className={styles.muted}>
                {results ? 'Terminado' : `Importando ${progress.done} de ${progress.total}…`} {!results && progress.current ? `· ${progress.current}` : ''}
              </span>
            </div>
          )}

          {results ? (
            <Section
              title="Resultado"
              actions={
                <Button variant="secondary" onClick={() => downloadText('resultado-importacion.csv', resultsCsv(results))}>
                  Descargar resultado
                </Button>
              }
            >
              <KpiGrid>
                <KpiCard label="Creados" value={String(results.filter((r) => r.status === 'creado').length)} />
                <KpiCard label="Actualizados" value={String(results.filter((r) => r.status === 'actualizado').length)} />
                <KpiCard label="Omitidos" value={String(results.filter((r) => r.status === 'omitido').length)} />
                <KpiCard label="Con error" value={String(results.filter((r) => r.status === 'error').length)} highlight={results.some((r) => r.status === 'error')} />
              </KpiGrid>
              <DataTable
                caption="Resultado de la importación"
                rows={results.filter((r) => r.status !== 'omitido')}
                rowKey={(r) => `${r.line}-${r.sku}`}
                empty="No se guardó ningún producto."
                columns={[
                  { key: 'p', header: 'Producto', render: (r) => <span className={styles.stack}><strong>{r.name}</strong><span>{r.sku}</span></span> },
                  { key: 's', header: 'Resultado', render: (r) => <StatusBadge tone={RESULT_TONE[r.status]}>{r.status}</StatusBadge> },
                  { key: 'm', header: 'Detalle', render: (r) => r.message || '—' },
                ]}
              />
              <Button variant="text" onClick={() => { setResults(null); setProgress(null); }}>
                Volver a la vista previa
              </Button>
            </Section>
          ) : (
            <Button size="lg" fullWidth loading={running} disabled={counts.crear + counts.actualizar === 0} onClick={() => void onImport()}>
              Importar {counts.crear + counts.actualizar} producto{counts.crear + counts.actualizar === 1 ? '' : 's'}
            </Button>
          )}

          <Section title="Vista previa">
            <ChipGroup label="Filtrar">
              {(
                [
                  ['todos', `Todos (${plan.items.length})`],
                  ['crear', `Nuevos (${counts.crear})`],
                  ['actualizar', `Actualizar (${counts.actualizar})`],
                  ['omitir', `Se omiten (${counts.omitir})`],
                ] as [Filter, string][]
              ).map(([f, label]) => (
                <Chip key={f} selected={filter === f} onClick={() => setFilter(f)}>
                  {label}
                </Chip>
              ))}
            </ChipGroup>
            <div className={cx(own.table)}>
              <DataTable caption="Vista previa de la importación" columns={columns} rows={rows} rowKey={(i) => `${i.line}-${i.sku}`} empty="Nada en este filtro." />
            </div>
          </Section>
        </>
      )}

      {!plan && !loading && !error && (
        <EmptyState title="Elige el archivo CSV para ver la vista previa" description="Nada se guarda hasta que pulses «Importar»." />
      )}
    </div>
  );
}

