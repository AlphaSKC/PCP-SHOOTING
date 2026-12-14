import { useCallback, useEffect, useState } from 'react';
import { deleteProductFlow } from '@/features/admin/DeleteProductButton';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { usePaged } from '@/lib/usePaged';
import { Button, DataTable, EmptyState, FormAlert, ListPager, Photo, SelectField, StatusBadge, Switch, TextareaField, TextField, type Column } from '@/components/ui';
import { IconEye, IconPencil, IconPlus, IconTrash } from '@/components/icons/icons';
import { money } from '@/features/admin/format';
import { IMAGE_ACCEPT, IMAGE_MAX_BYTES, listStoreProducts, setProductActive, suggestSku, uploadProductImage, type ApiAdminProduct } from '@/features/admin/productosApi';
import { AdminDrawer, IconAction, RowActions, UploadDrop } from '@/features/admin/ui';
import { listAdminRifles, parseOptionalPrice, saveRifle, type AdminRifleApi, type RifleDraft } from '@/features/catalogo/api';
import { ApiError } from '@/lib/api';
import styles from './AdminShared.module.css';

type Msg = { tone: 'error' | 'success'; text: string } | null;

const emptyDraft = (): RifleDraft => ({
  id: null,
  sku: '',
  name: '',
  description: '',
  short: '',
  type: '',
  calibers: '.22 · .25 · .30',
  firingMode: '',
  highlight: '',
  sheet: [],
  price: '',
  imageUrl: null,
  notes: null,
  featured: false,
  tryable: true,
  storeSku: '',
  rawSpecs: {},
});

const toDraft = (r: AdminRifleApi): RifleDraft => ({ ...r, price: r.price != null ? String(r.price) : '' });
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/** Catálogo de armas en el panel, conectado a la API (categoría 3, no vendible). */
export function AdminArmasApi() {
  const [items, setItems] = useState<AdminRifleApi[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [draft, setDraft] = useState<RifleDraft | null>(null);
  const [skuTouched, setSkuTouched] = useState(false);
  const [msg, setMsg] = useState<Msg>(null);
  const [saving, setSaving] = useState(false);
  const [toggling, setToggling] = useState(false);
  const [pendingImage, setPendingImage] = useState<{ file: File; preview: string; op: string } | null>(null);
  const [uploadFailed, setUploadFailed] = useState(false);
  const [uploading, setUploading] = useState(false);
  /** Panel lateral: «ver» o «editar». Cerrado = lista a todo el ancho. */
  const [mode, setMode] = useState<'ver' | 'editar' | null>(null);
  const [viewId, setViewId] = useState<string | null>(null);
  const [baseline, setBaseline] = useState('');
  const paged = usePaged(items, 10);
  // Productos de la tienda para «Ver en la tienda» (solo los que se venden).
  const [storeProducts, setStoreProducts] = useState<ApiAdminProduct[]>([]);
  useEffect(() => {
    void listStoreProducts().then((l) => setStoreProducts(l.filter((p) => p.sellable)), () => setStoreProducts([]));
  }, []);
  const storeName = (sku: string) => storeProducts.find((p) => p.sku === sku)?.name;

  const current = draft?.id ? items.find((r) => r.id === draft.id) ?? null : null;

  const load = useCallback(async () => {
    try {
      const list = await listAdminRifles();
      setItems(list);
      setStatus('ready');
      return list;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar el catálogo.'));
      setStatus('error');
      return null;
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  useEffect(() => () => { if (pendingImage) URL.revokeObjectURL(pendingImage.preview); }, [pendingImage]);

  function view(r: AdminRifleApi) {
    setViewId(r.id);
    setMsg(null);
    setMode('ver');
  }

  function open(next: RifleDraft, touched: boolean) {
    setDraft(next);
    setBaseline(JSON.stringify(next));
    setSkuTouched(touched);
    setMsg(null);
    setPendingImage(null);
    setViewId(null);
    setMode('editar');
  }

  async function closeDrawer() {
    if (mode === 'editar' && draft && (JSON.stringify(draft) !== baseline || pendingImage)) {
      const ok = await confirmDialog({ title: '¿Descartar los cambios?', message: 'Hay cambios sin guardar en este modelo.', confirmLabel: 'Descartar', cancelLabel: 'Seguir editando', tone: 'danger' });
      if (!ok) return;
    }
    setMode(null);
    setViewId(null);
    setDraft(null);
    setMsg(null);
    setPendingImage(null);
  }

  /** Borrar con confirmación: solo modelos sin historial (la API explica si no se puede). */
  async function remove(r: AdminRifleApi) {
    const res = await deleteProductFlow(r.id, r.name, 'ocúltalo con «Visible en el catálogo»');
    if (res === true) {
      toast.success(`«${r.name}» se borró.`);
      if (draft?.id === r.id || viewId === r.id) {
        setMode(null);
        setViewId(null);
        setDraft(null);
      }
      await load();
    } else if (typeof res === 'string') toast.error(res);
  }

  function pickImage(files: File[]) {
    const file = files[0];
    if (!file) return;
    if (!IMAGE_ACCEPT.split(',').includes(file.type)) return setMsg({ tone: 'error', text: 'La foto debe ser JPG, PNG o WebP.' });
    if (file.size > IMAGE_MAX_BYTES) return setMsg({ tone: 'error', text: 'La foto pesa más de 5 MB. Redúcela e intenta de nuevo.' });
    setMsg(null);
    setPendingImage({ file, preview: URL.createObjectURL(file), op: crypto.randomUUID() });
    setUploadFailed(false);
  }

  async function uploadPending(id: string) {
    if (!pendingImage) return true;
    setUploading(true);
    try {
      await uploadProductImage(id, pendingImage.file, pendingImage.op);
      setPendingImage(null);
      setUploadFailed(false);
      return true;
    } catch (e) {
      setUploadFailed(true);
      setMsg({ tone: 'error', text: `${errorText(e, 'No pudimos subir la foto.')} Puedes reintentar con «Subir foto».` });
      return false;
    } finally {
      setUploading(false);
    }
  }

  async function onSave() {
    if (!draft) return;
    if (!draft.name.trim()) return setMsg({ tone: 'error', text: 'Escribe el nombre del modelo.' });
    if (!draft.sku.trim()) return setMsg({ tone: 'error', text: 'Escribe el SKU (código interno único).' });
    if (parseOptionalPrice(draft.price) === undefined)
      return setMsg({ tone: 'error', text: 'El precio debe ser un número (ej. 18500) o quedar vacío para «Por cotizar».' });
    setSaving(true);
    setMsg(null);
    try {
      const id = await saveRifle(draft);
      const imageOk = await uploadPending(id);
      const list = await load();
      const saved = list?.find((r) => r.id === id);
      if (saved) {
        const d = toDraft(saved);
        setDraft(d);
        setBaseline(JSON.stringify(d));
      }
      setSkuTouched(true);
      if (imageOk) setMsg({ tone: 'success', text: draft.id ? 'Modelo guardado.' : 'Modelo creado. Ya aparece en el catálogo.' });
    } catch (e) {
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos guardar el modelo. Intenta de nuevo.') });
    } finally {
      setSaving(false);
    }
  }

  async function onUploadOnly() {
    if (!draft?.id || !pendingImage) return;
    setMsg(null);
    if (await uploadPending(draft.id)) {
      const list = await load();
      const saved = list?.find((r) => r.id === draft.id);
      if (saved) setDraft((d) => (d ? { ...d, imageUrl: saved.imageUrl } : d));
      setMsg({ tone: 'success', text: 'Foto actualizada.' });
    }
  }

  async function onToggle(active: boolean) {
    if (!current) return;
    setToggling(true);
    setMsg(null);
    try {
      await setProductActive(current.id, active);
      await load();
      setMsg({ tone: 'success', text: active ? 'El modelo ya se ve en el catálogo.' : 'El modelo se ocultó del catálogo.' });
    } catch (e) {
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos cambiar la visibilidad.') });
    } finally {
      setToggling(false);
    }
  }

  const setSheet = (i: number, patch: Partial<{ label: string; value: string }>) =>
    draft && setDraft({ ...draft, sheet: draft.sheet.map((f, j) => (j === i ? { ...f, ...patch } : f)) });

  const cols: Column<AdminRifleApi>[] = [
    {
      key: 'name',
      header: 'Modelo',
      primary: true,
      render: (r) => (
        <span className={styles.prodCell}>
          <span className={styles.thumb}><Photo src={r.imageUrl ?? undefined} alt={r.name} /></span>
          <span className={styles.stack}>
            <strong>{r.name}</strong>
            <span>{r.sku}</span>
          </span>
        </span>
      ),
    },
    { key: 'type', header: 'Tipo', render: (r) => r.type || '—', hideOnMobile: true },
    { key: 'price', header: 'Precio', render: (r) => (r.price != null ? money(r.price) : 'Por cotizar') },
    {
      key: 'vis',
      header: 'Estado',
      render: (r) => (
        <span className={styles.badgeRow}>
          <StatusBadge status={r.active ? 'publicado' : 'borrador'} />
          {r.featured && <StatusBadge tone="warning">Destacada</StatusBadge>}
          {r.tryable && <StatusBadge tone="info">Para probar</StatusBadge>}
        </span>
      ),
    },
    {
      key: 'edit',
      header: 'Acciones',
      align: 'end',
      render: (r) => (
        <RowActions>
          <IconAction label={`Ver ${r.name}`} icon={<IconEye size={18} />} onClick={() => view(r)} />
          <IconAction label={`Editar ${r.name}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => open(toDraft(r), true)} />
          <IconAction label={`Borrar ${r.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void remove(r)} />
        </RowActions>
      ),
    },
  ];

  if (status === 'error') {
    return <EmptyState title="No pudimos cargar el catálogo" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />;
  }

  const photo = pendingImage?.preview ?? draft?.imageUrl ?? undefined;
  const viewed = viewId ? (items.find((r) => r.id === viewId) ?? null) : null;

  return (
    <>
        <div className={styles.tableCard}>
          <div className={`${styles.row} ${styles.tableHead}`}>
            <span className={styles.muted}>{items.length} modelos · informativo, los clientes solicitan cotización</span>
            <Button variant="secondary" iconStart={<IconPlus size={16} />} onClick={() => open(emptyDraft(), false)}>
              Nuevo modelo
            </Button>
          </div>
          <DataTable
            caption="Catálogo de armas"
            columns={cols}
            rows={paged.rows}
            rowKey={(r) => r.id}
            onRowClick={view}
            selectedKey={mode ? (viewId ?? draft?.id ?? undefined) : undefined}
            empty={
              <EmptyState
                title={status === 'loading' ? 'Cargando catálogo…' : 'Aún no hay modelos'}
                description={status === 'loading' ? undefined : 'Agrega el primero con «Nuevo modelo».'}
              />
            }
          />
          <div className={styles.pager}>
            <ListPager {...paged} onChange={paged.setPage} label="Páginas del catálogo de armas" />
          </div>
        </div>

      <AdminDrawer
        open={mode === 'ver' && Boolean(viewed)}
        eyebrow="Ver modelo"
        title={viewed?.name ?? ''}
        resetKey={`ver-${viewId}`}
        onClose={() => void closeDrawer()}
        headerActions={
          viewed && (
            <RowActions>
              {viewed.active && <IconAction label="Ver en el catálogo" icon={<IconEye size={18} />} href="/catalogo" external />}
              <IconAction label={`Borrar ${viewed.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void remove(viewed)} />
            </RowActions>
          )
        }
        footer={
          viewed && (
            <>
              <Button variant="secondary" onClick={() => void closeDrawer()}>
                Cerrar
              </Button>
              <Button iconStart={<IconPencil size={16} />} onClick={() => open(toDraft(viewed), true)}>
                Editar
              </Button>
            </>
          )
        }
      >
        {viewed && (
          <>
            <div className={styles.drawerHeadRow}>
              <StatusBadge status={viewed.active ? 'publicado' : 'borrador'} />
            </div>
            <div className={styles.photos}>
              <div className={styles.photo}>
                <Photo src={viewed.imageUrl ?? undefined} alt={viewed.name} />
              </div>
            </div>
            <dl className={styles.facts}>
              <div>
                <dt>SKU</dt>
                <dd>{viewed.sku}</dd>
              </div>
              <div>
                <dt>Precio</dt>
                <dd>{viewed.price != null ? money(viewed.price) : 'Por cotizar'}</dd>
              </div>
              <div>
                <dt>Tipo</dt>
                <dd>{viewed.type || '—'}</dd>
              </div>
              <div>
                <dt>Calibres</dt>
                <dd>{viewed.calibers || '—'}</dd>
              </div>
              <div>
                <dt>Modo de disparo</dt>
                <dd>{viewed.firingMode || 'Consultar'}</dd>
              </div>
              <div>
                <dt>Destaca por</dt>
                <dd>{viewed.highlight || '—'}</dd>
              </div>
            </dl>
            <dl className={styles.facts}>
              <div>
                <dt>Destacada</dt>
                <dd>{viewed.featured ? 'Sí (arriba del catálogo)' : 'No'}</dd>
              </div>
              <div>
                <dt>Se puede probar</dt>
                <dd>{viewed.tryable ? 'Sí' : 'No'}</dd>
              </div>
              <div>
                <dt>En la tienda</dt>
                <dd>{viewed.storeSku ? (storeName(viewed.storeSku) ?? `${viewed.storeSku} (no está a la venta)`) : 'Solo cotización'}</dd>
              </div>
            </dl>
            {viewed.description && <p className={styles.preLine}>{viewed.description}</p>}
            {viewed.short && <p className={styles.muted}>Resumen para celular: {viewed.short}</p>}
            {viewed.sheet.length > 0 && (
              <div className={styles.subsection}>
                <h3 className={styles.subTitle}>Ficha técnica</h3>
                <dl className={styles.facts}>
                  {viewed.sheet.map((f, i) => (
                    <div key={i}>
                      <dt>{f.label}</dt>
                      <dd>{f.value}</dd>
                    </div>
                  ))}
                </dl>
              </div>
            )}
          </>
        )}
      </AdminDrawer>

      <AdminDrawer
        open={mode === 'editar' && Boolean(draft)}
        eyebrow={draft?.id ? 'Editar modelo' : 'Nuevo modelo'}
        title={draft?.name.trim() || (draft?.id ? 'Modelo' : 'Nuevo modelo')}
        resetKey={`editar-${draft?.id ?? 'nuevo'}`}
        onClose={() => void closeDrawer()}
        headerActions={
          current && (
            <RowActions>
              <IconAction label={`Borrar ${current.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void remove(current)} />
            </RowActions>
          )
        }
        footer={
          draft && (
            <>
              <Button variant="secondary" onClick={() => void closeDrawer()}>
                Cerrar
              </Button>
              <Button loading={saving || uploading} onClick={() => void onSave()}>
                {draft.id ? 'Guardar cambios' : 'Crear modelo'}
              </Button>
            </>
          )
        }
      >
        {draft && (
          <>
            <div>
              <span className={styles.muted}>Foto del modelo</span>
              <div className={styles.photos}>
                <div className={styles.photo}><Photo src={photo} alt={draft.name || 'Modelo'} /></div>
              </div>
            </div>
            <UploadDrop title={photo ? 'Cambiar foto' : 'Agregar foto'} hint="JPG, PNG o WebP · hasta 5 MB" accept={IMAGE_ACCEPT} onFiles={pickImage} />
            {pendingImage && (
              <p className={styles.muted}>{draft.id ? 'Foto lista. Súbela o guarda los cambios.' : 'La foto se sube al crear el modelo.'}</p>
            )}
            {pendingImage && uploadFailed && (
              <FormAlert inline>Esta foto todavía NO está guardada: es solo una vista previa. No se verá en el catálogo hasta que la subida funcione.</FormAlert>
            )}
            {pendingImage && draft.id && (
              <Button variant="secondary" loading={uploading} disabled={saving} onClick={() => void onUploadOnly()}>
                Subir foto
              </Button>
            )}

            {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}

            <TextField
              label="Modelo"
              value={draft.name}
              maxLength={200}
              onChange={(e) => {
                const name = e.target.value;
                setDraft({ ...draft, name, sku: skuTouched ? draft.sku : suggestSku(`ARMA ${name}`) });
              }}
            />
            <TextField
              label="SKU"
              hint="Código interno único."
              value={draft.sku}
              maxLength={80}
              onChange={(e) => { setSkuTouched(true); setDraft({ ...draft, sku: e.target.value.toUpperCase() }); }}
            />
            <div className={styles.grid2}>
              <TextField label="Tipo" placeholder="Compacto, Bullpup…" value={draft.type} onChange={(e) => setDraft({ ...draft, type: e.target.value })} />
              <TextField label="Calibres" placeholder=".22 · .25 · .30" value={draft.calibers} onChange={(e) => setDraft({ ...draft, calibers: e.target.value })} />
            </div>
            <div className={styles.grid2}>
              <TextField
                label="Modo de disparo"
                hint="Vacío = «Consultar»."
                value={draft.firingMode}
                onChange={(e) => setDraft({ ...draft, firingMode: e.target.value })}
              />
              <TextField label="Destaca por" placeholder="Formato compacto" value={draft.highlight} onChange={(e) => setDraft({ ...draft, highlight: e.target.value })} />
            </div>
            <TextareaField
              label="Descripción"
              rows={3}
              maxLength={4000}
              value={draft.description}
              onChange={(e) => setDraft({ ...draft, description: e.target.value })}
            />
            <TextField
              label="Resumen para celular"
              hint="Una línea. Si lo dejas vacío se usa la descripción."
              maxLength={160}
              value={draft.short}
              onChange={(e) => setDraft({ ...draft, short: e.target.value })}
            />

            <div>
              <span className={styles.muted}>Ficha técnica (opcional)</span>
              {draft.sheet.map((f, i) => (
                <div key={i} className={styles.grid2}>
                  <TextField label={`Dato ${i + 1}`} placeholder="Formato" value={f.label} onChange={(e) => setSheet(i, { label: e.target.value })} />
                  <TextField
                    label="Valor"
                    placeholder="Compacto"
                    value={f.value}
                    onChange={(e) => setSheet(i, { value: e.target.value })}
                  />
                </div>
              ))}
              <div className={styles.actions}>
                <Button variant="text" onClick={() => setDraft({ ...draft, sheet: [...draft.sheet, { label: '', value: '' }] })}>
                  Agregar dato
                </Button>
                {draft.sheet.length > 0 && (
                  <Button variant="text" onClick={() => setDraft({ ...draft, sheet: draft.sheet.slice(0, -1) })}>
                    Quitar último
                  </Button>
                )}
              </div>
            </div>

            <div className={styles.subsection}>
              <h3 className={styles.subTitle}>En el catálogo</h3>
              <Switch label="Destacada (en grande arriba del catálogo)" showLabel checked={draft.featured} onChange={(featured) => setDraft({ ...draft, featured })} />
              <Switch label="Disponible para probar en el campo" showLabel checked={draft.tryable} onChange={(tryable) => setDraft({ ...draft, tryable })} />
              <SelectField
                label="Producto de la tienda"
                hint="El botón «Ver en la tienda» lleva a este producto para comprarlo. Sin producto se muestra «Solicitar cotización»."
                value={draft.storeSku}
                onChange={(e) => setDraft({ ...draft, storeSku: e.target.value })}
                options={[
                  { value: '', label: 'Ninguno (solo cotización)' },
                  ...(draft.storeSku && !storeProducts.some((p) => p.sku === draft.storeSku) ? [{ value: draft.storeSku, label: `${draft.storeSku} (no está a la venta)` }] : []),
                  ...storeProducts
                    .slice()
                    .sort((a, b) => a.name.localeCompare(b.name, 'es'))
                    .map((p) => ({ value: p.sku, label: `${p.name}${p.active ? '' : ' (oculto)'}` })),
                ]}
              />
            </div>
            <TextField
              label="Precio (MXN)"
              hint="Déjalo vacío para mostrar «Por cotizar»."
              inputMode="decimal"
              value={draft.price}
              onChange={(e) => setDraft({ ...draft, price: e.target.value.replace(/[^\d.,]/g, '') })}
            />
            {current && (
              <>
                <Switch label="Visible en el catálogo" showLabel checked={current.active} disabled={toggling} onChange={(a) => void onToggle(a)} />
                <p className={styles.muted}>Para que no se vea, ocúltalo del catálogo. Solo los modelos creados por error (sin historial) se pueden borrar (ícono del bote arriba).</p>
              </>
            )}
          </>
        )}
      </AdminDrawer>
    </>
  );
}
