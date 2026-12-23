import { useCallback, useEffect, useMemo, useState } from 'react';
import { deleteProductFlow } from '@/features/admin/DeleteProductButton';
import { ProductView } from '@/features/admin/ProductView';
import { RichTextEditor } from '@/features/admin/RichTextEditor';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { useSearchParams } from 'react-router';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import {
  Button,
  ButtonLink,
  DataTable,
  EmptyState,
  FormAlert,
  Pagination,
  Photo,
  SelectField,
  StatusBadge,
  Switch,
  TextareaField,
  TextField,
  type Column,
} from '@/components/ui';
import { IconEye, IconPencil, IconPlus, IconTrash } from '@/components/icons/icons';
import { money } from '@/features/admin/format';
import {
  IMAGE_ACCEPT,
  IMAGE_MAX_BYTES,
  SIZES,
  STORE_CATEGORIES,
  addStock,
  categoryLabel,
  listStoreProducts,
  parsePrice,
  saveProduct,
  setProductActive,
  suggestSku,
  uploadProductImage,
  type ApiAdminProduct,
  type ProductDraft,
  type StoreCategory,
} from '@/features/admin/productosApi';
import { AdminBody, AdminDrawer, IconAction, RowActions, SegmentedTabs, UploadDrop } from '@/features/admin/ui';
import { ApiError } from '@/lib/api';
import { AdminArmasApi } from './AdminArmasApi';
import { AdminCategoriasTienda } from './AdminCategoriasTienda';
import { AdminImportarProductos } from './AdminImportarProductos';
import { ProductGalleryEditor } from '@/features/admin/ProductGalleryEditor';
import { ProductOptionsEditor } from '@/features/admin/ProductOptionsEditor';
import { assignableCategories, categoryPath, listAdminCategories, type AdminStoreCategory } from '@/features/tienda/categoriasApi';
import { listAdminBrands, type BrandDraft } from '@/features/marcas/api';
import styles from './AdminShared.module.css';

const LOW = 5;
type Msg = { tone: 'error' | 'success'; text: string } | null;

const emptyDraft = (): ProductDraft => ({
  id: null,
  sku: '',
  name: '',
  description: '',
  category: 2,
  price: '',
  imageUrl: null,
  notes: null,
  specs: null,
  // Las playeras nuevas manejan tallas S/M/L/XL por defecto.
  usesSizes: true,
  storeCategoryId: '',
  brandId: '',
});

const toDraft = (p: ApiAdminProduct): ProductDraft => ({
  id: p.id,
  sku: p.sku,
  name: p.name,
  description: p.description,
  category: (p.category === 2 ? 2 : 0) as StoreCategory,
  price: p.price != null ? String(p.price) : '',
  imageUrl: p.imageUrl,
  notes: p.notes,
  specs: p.specs,
  usesSizes: p.usesSizes,
  storeCategoryId: p.storeCategoryId ?? '',
  brandId: p.brandId ?? '',
});

const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/** Productos de la tienda conectados a la API real. */
export default function AdminProductosApi() {
  const [params, setParams] = useSearchParams();
  const [products, setProducts] = useState<ApiAdminProduct[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [tab, setTab] = useState<'tienda' | 'categorias' | 'importar' | 'armas'>('tienda');
  // F24: categorías de la tienda y marcas para el editor. `null` = backend sin F24 (no se envían al guardar).
  const [storeCats, setStoreCats] = useState<AdminStoreCategory[] | null>(null);
  const [brands, setBrands] = useState<BrandDraft[]>([]);
  const [q, setQ] = useState('');

  const [draft, setDraft] = useState<ProductDraft | null>(null);
  /** Panel lateral: «ver» (solo lectura) o «editar». Cerrado = la lista ocupa todo el ancho. */
  const [mode, setMode] = useState<'ver' | 'editar' | null>(null);
  const [viewId, setViewId] = useState<string | null>(null);
  /** Copia del borrador al abrir/guardar: si cambia, al cerrar se pregunta si se descartan los cambios. */
  const [baseline, setBaseline] = useState('');
  const [skuTouched, setSkuTouched] = useState(false);
  const [msg, setMsg] = useState<Msg>(null);
  const [saving, setSaving] = useState(false);
  const [toggling, setToggling] = useState(false);

  // Foto pendiente (en productos nuevos se sube al guardar). El id de operación se conserva en reintentos.
  const [pendingImage, setPendingImage] = useState<{ file: File; preview: string; op: string } | null>(null);
  const [uploadFailed, setUploadFailed] = useState(false);
  const [uploading, setUploading] = useState(false);

  const [entry, setEntry] = useState({ qty: '', reason: 'Entrada de mercancía', size: 'M', optionId: '', op: crypto.randomUUID() });
  const [entryMsg, setEntryMsg] = useState<Msg>(null);
  const [adding, setAdding] = useState(false);

  const current = draft?.id ? products.find((p) => p.id === draft.id) ?? null : null;

  const load = useCallback(async () => {
    setStatus((s) => (s === 'ready' ? s : 'loading'));
    try {
      const list = await listStoreProducts();
      setProducts(list);
      setStatus('ready');
      return list;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar los productos.'));
      setStatus('error');
      return null;
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  // Categorías y marcas se recargan al volver de la pestaña «Categorías» (pudieron cambiar).
  useEffect(() => {
    if (tab !== 'tienda') return;
    void listAdminCategories().then(setStoreCats, () => setStoreCats(null));
    void listAdminBrands().then(setBrands, () => setBrands([]));
  }, [tab]);
  const taxonomy = storeCats !== null;
  // F28: «Munición › Pellets» si es un tipo.
  const catName = (id: string | null) => (storeCats ? categoryPath(storeCats, id) : undefined);
  const brandName = (id: string | null) => (id ? brands.find((b) => b.id === id)?.name : undefined);

  useEffect(() => {
    if (params.get('nuevo')) {
      setTab('tienda');
      startNew();
      params.delete('nuevo');
      setParams(params, { replace: true });
    }
  }, [params, setParams]);

  // Libera la vista previa local de la foto.
  useEffect(() => () => { if (pendingImage) URL.revokeObjectURL(pendingImage.preview); }, [pendingImage]);

  // Filtros de la lista (tienda): categoría (principal incluye sus tipos), marca y estado; 10 por página.
  const [catFilter, setCatFilter] = useState('');
  const [brandFilter, setBrandFilter] = useState('');
  const [stateFilter, setStateFilter] = useState<'todos' | 'visibles' | 'ocultos' | 'agotados' | 'bajo-minimo'>('todos');
  const [page, setPage] = useState(1);
  const visible = useMemo(() => {
    const t = q.trim().toLowerCase();
    const inCat = (p: ApiAdminProduct) => {
      if (!catFilter) return true;
      if (catFilter === 'sin') return !p.storeCategoryId;
      if (p.storeCategoryId === catFilter) return true;
      return (storeCats ?? []).find((c) => c.id === p.storeCategoryId)?.parentId === catFilter;
    };
    return products.filter(
      (p) =>
        (!t ||
          `${p.name} ${p.sku} ${categoryLabel(p.category)} ${catName(p.storeCategoryId) ?? ''} ${brandName(p.brandId) ?? ''} ${p.options.map((o) => o.sku).join(' ')}`
            .toLowerCase()
            .includes(t)) &&
        inCat(p) &&
        (!brandFilter || (brandFilter === 'sin' ? !p.brandId : p.brandId === brandFilter)) &&
        (stateFilter === 'todos' ||
          (stateFilter === 'visibles' && p.active) ||
          (stateFilter === 'ocultos' && !p.active) ||
          (stateFilter === 'agotados' && p.stock <= 0) ||
          (stateFilter === 'bajo-minimo' && p.lowStock && p.stock > 0)),
    );
  }, [products, q, catFilter, brandFilter, stateFilter, storeCats, catName, brandName]);
  const PAGE_SIZE = 10;
  const totalPages = Math.max(1, Math.ceil(visible.length / PAGE_SIZE));
  const currentPage = Math.min(page, totalPages);
  const pageRows = visible.slice((currentPage - 1) * PAGE_SIZE, currentPage * PAGE_SIZE);
  // Cualquier cambio de búsqueda o filtro regresa a la primera página.
  useEffect(() => setPage(1), [q, catFilter, brandFilter, stateFilter]);
  const filtersOn = Boolean(q || catFilter || brandFilter || stateFilter !== 'todos');
  const clearFilters = () => {
    setQ('');
    setCatFilter('');
    setBrandFilter('');
    setStateFilter('todos');
  };

  function resetSide() {
    setMsg(null);
    setEntryMsg(null);
    setPendingImage(null);
    setEntry({ qty: '', reason: 'Entrada de mercancía', size: entry.size, optionId: '', op: crypto.randomUUID() });
  }

  function view(p: ApiAdminProduct) {
    setViewId(p.id);
    setMode('ver');
  }

  function edit(p: ApiAdminProduct) {
    const d = toDraft(p);
    setDraft(d);
    setBaseline(JSON.stringify(d));
    setSkuTouched(true);
    resetSide();
    setViewId(null);
    setMode('editar');
  }

  function startNew() {
    const d = emptyDraft();
    setDraft(d);
    setBaseline(JSON.stringify(d));
    setSkuTouched(false);
    resetSide();
    setViewId(null);
    setMode('editar');
  }

  /** Cierra el panel; si hay cambios sin guardar, pregunta antes. */
  async function closeDrawer(): Promise<boolean> {
    if (mode === 'editar' && draft && (JSON.stringify(draft) !== baseline || pendingImage)) {
      const ok = await confirmDialog({
        title: '¿Descartar los cambios?',
        message: 'Hay cambios sin guardar en este producto.',
        confirmLabel: 'Descartar',
        cancelLabel: 'Seguir editando',
        tone: 'danger',
      });
      if (!ok) return false;
    }
    setMode(null);
    setViewId(null);
    setDraft(null);
    resetSide();
    return true;
  }

  /** Del editor a «Ver» (pregunta si hay cambios sin guardar). */
  async function switchToView(p: ApiAdminProduct) {
    if (await closeDrawer()) view(p);
  }

  /** Borrar con confirmación (solo productos sin historial; si no, la API explica y se sugiere ocultarlo). */
  async function removeProduct(p: ApiAdminProduct) {
    const r = await deleteProductFlow(p.id, p.name, 'ocúltalo con «Visible en la tienda»');
    if (r === true) {
      toast.success(`«${p.name}» se borró.`);
      if (draft?.id === p.id || viewId === p.id) {
        setMode(null);
        setViewId(null);
        setDraft(null);
      }
      await load();
    } else if (typeof r === 'string') toast.error(r);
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
    if (!draft.name.trim()) return setMsg({ tone: 'error', text: 'Escribe el nombre del producto.' });
    if (!draft.sku.trim()) return setMsg({ tone: 'error', text: 'Escribe el SKU (código interno único).' });
    if (parsePrice(draft.price) == null) return setMsg({ tone: 'error', text: 'Escribe un precio mayor a 0 (ej. 450 o 380.50).' });
    setSaving(true);
    setMsg(null);
    try {
      const id = await saveProduct(draft, taxonomy);
      const imageOk = await uploadPending(id);
      const list = await load();
      const saved = list?.find((p) => p.id === id);
      if (saved) {
        const d = toDraft(saved);
        setDraft(d);
        setBaseline(JSON.stringify(d));
      }
      setSkuTouched(true);
      if (imageOk) setMsg({ tone: 'success', text: draft.id ? 'Cambios guardados.' : 'Producto creado. Ya aparece en la tienda.' });
    } catch (e) {
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos guardar el producto. Intenta de nuevo.') });
    } finally {
      setSaving(false);
    }
  }

  async function onUploadOnly() {
    if (!draft?.id || !pendingImage) return;
    setMsg(null);
    if (await uploadPending(draft.id)) {
      const list = await load();
      const saved = list?.find((p) => p.id === draft.id);
      if (saved) setDraft((d) => (d ? { ...d, imageUrl: saved.imageUrl } : d));
      setMsg({ tone: 'success', text: 'Foto actualizada.' });
    }
  }

  /** F23: tras cambiar la galería se recarga y se actualiza la foto principal del borrador (el PUT del producto la reenvía). */
  async function onGalleryChanged() {
    if (!draft?.id) return;
    const id = draft.id;
    const list = await load();
    const saved = list?.find((p) => p.id === id);
    if (saved) setDraft((d) => (d && d.id === id ? { ...d, imageUrl: saved.imageUrl } : d));
  }

  /** F29: tras guardar opciones se recarga; el precio del borrador pasa a ser el de la opción más barata. */
  async function onOptionsChanged() {
    if (!draft?.id) return;
    const id = draft.id;
    const list = await load();
    const saved = list?.find((p) => p.id === id);
    if (saved) setDraft((d) => (d && d.id === id ? { ...d, price: saved.price == null ? d.price : String(saved.price), usesSizes: saved.usesSizes } : d));
  }

  async function onToggle(active: boolean) {
    if (!current) return;
    setToggling(true);
    setMsg(null);
    try {
      await setProductActive(current.id, active);
      await load();
      setMsg({ tone: 'success', text: active ? 'El producto ya se ve en la tienda.' : 'El producto se ocultó de la tienda.' });
    } catch (e) {
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos cambiar la visibilidad.') });
    } finally {
      setToggling(false);
    }
  }

  async function onAddStock() {
    if (!current) return;
    const qty = Number(entry.qty);
    if (!Number.isInteger(qty) || qty <= 0) return setEntryMsg({ tone: 'error', text: 'Escribe cuántas piezas entran (número entero).' });
    if (!entry.reason.trim()) return setEntryMsg({ tone: 'error', text: 'Escribe el motivo de la entrada.' });
    setAdding(true);
    setEntryMsg(null);
    try {
      // F29: con opciones, la entrada es de una opción (por defecto la primera).
      const option = current.options.length ? (current.options.find((o) => o.id === entry.optionId) ?? current.options[0]!) : null;
      await addStock(current.id, qty, entry.reason.trim(), entry.op, current.usesSizes ? entry.size : null, option?.id ?? null);
      await load();
      setEntry({ qty: '', reason: 'Entrada de mercancía', size: entry.size, optionId: entry.optionId, op: crypto.randomUUID() });
      setEntryMsg({ tone: 'success', text: `Se agregaron ${qty} pzas.${option ? ` en ${current.optionName ?? 'opción'} ${option.value}` : current.usesSizes ? ` en talla ${entry.size}` : ''}` });
    } catch (e) {
      // Se conserva el mismo id de operación: un reintento no duplica la entrada.
      setEntryMsg({ tone: 'error', text: errorText(e, 'No pudimos registrar la entrada.') });
    } finally {
      setAdding(false);
    }
  }

  const cols: Column<ApiAdminProduct>[] = [
    {
      key: 'name',
      header: 'Producto',
      primary: true,
      render: (p) => (
        <span className={styles.prodCell}>
          <span className={styles.thumb}><Photo src={p.imageUrl ?? undefined} alt={p.name} /></span>
          <span className={styles.stack}>
            <strong>{p.name}</strong>
            <span>{p.sku}</span>
          </span>
        </span>
      ),
    },
    {
      key: 'cat',
      header: 'Categoría',
      hideOnMobile: true,
      render: (p) =>
        taxonomy ? (
          <span className={styles.stack}>
            <strong>{catName(p.storeCategoryId) ?? 'Sin categoría'}</strong>
            <span>{brandName(p.brandId) ?? 'Sin marca'}</span>
          </span>
        ) : (
          categoryLabel(p.category)
        ),
    },
    { key: 'price', header: 'Precio', strong: true, render: (p) => (p.price != null ? `${p.options.length ? 'Desde ' : ''}${money(p.price)}` : 'Sin precio') },
    {
      key: 'stock',
      header: 'Existencias',
      render: (p) => (
        <span className={styles.stack}>
          <strong>
            {p.stock} pzas.{' '}
            {p.stock === 0 ? <StatusBadge status="agotado" /> : (p.lowStock || p.stock <= LOW) && <StatusBadge status="pocas_piezas" />}
          </strong>
          {p.sizeStock && <span>{p.sizeStock.map((t) => `${t.size} ${t.stock}`).join(' · ')}</span>}
          {p.options.length > 0 && <span>{p.optionName}: {p.options.map((o) => `${o.value} ${o.stock}${o.active ? '' : ' (off)'}`).join(' · ')}</span>}
        </span>
      ),
    },
    { key: 'status', header: 'Estado', render: (p) => <StatusBadge status={p.active ? 'activo' : 'pausado'} /> },
    {
      key: 'edit',
      header: 'Acciones',
      align: 'end',
      render: (p) => (
        <RowActions>
          <IconAction label={`Ver ${p.name}`} icon={<IconEye size={18} />} onClick={() => view(p)} />
          <IconAction label={`Editar ${p.name}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => edit(p)} />
          <IconAction label={`Borrar ${p.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void removeProduct(p)} />
        </RowActions>
      ),
    },
  ];

  const viewed = viewId ? (products.find((x) => x.id === viewId) ?? null) : null;
  const photo = pendingImage?.preview ?? draft?.imageUrl ?? undefined;
  const busy = saving || uploading;

  return (
    <>
      <title>Productos · Panel PCP</title>
      <AdminPageHeader
        title="Productos"
        subtitle="Tienda, categorías y catálogo de armas"
        actions={
          <>
            <ButtonLink to="/tienda" variant="secondary">Ver sitio</ButtonLink>
            <Button iconStart={<IconPlus size={16} />} onClick={() => { setTab('tienda'); startNew(); }}>
              Nuevo producto
            </Button>
          </>
        }
      />
      <AdminBody>
        <div className={styles.toolbar}>
          <SegmentedTabs
            label="Tipo de producto"
            value={tab}
            onChange={(v) => { setTab(v); setMsg(null); }}
            options={[
              { value: 'tienda', label: `Tienda (${products.length})` },
              { value: 'categorias', label: 'Categorías' },
              { value: 'importar', label: 'Importar / Exportar' },
              { value: 'armas', label: 'Catálogo de armas' },
            ]}
          />
          {tab === 'tienda' && (
            <TextField label="Buscar producto" placeholder="Nombre, SKU, marca o categoría" value={q} onChange={(e) => setQ(e.target.value)} className={styles.search} />
          )}
        </div>

        {tab === 'tienda' && status !== 'error' && (
          <div className={styles.filterBar}>
            {storeCats && storeCats.length > 0 && (
              <SelectField
                label="Categoría"
                value={catFilter}
                onChange={(e) => setCatFilter(e.target.value)}
                options={[
                  { value: '', label: 'Todas' },
                  ...storeCats
                    .filter((c) => !c.parentId)
                    .flatMap((r) => [r, ...storeCats.filter((c) => c.parentId === r.id)])
                    .map((c) => ({ value: c.id, label: c.parentId ? `— ${c.name}` : c.name })),
                  { value: 'sin', label: 'Sin categoría' },
                ]}
              />
            )}
            {brands.some((b) => b.id) && (
              <SelectField
                label="Marca"
                value={brandFilter}
                onChange={(e) => setBrandFilter(e.target.value)}
                options={[
                  { value: '', label: 'Todas' },
                  ...brands.filter((b) => b.id).sort((a, b) => a.name.localeCompare(b.name, 'es')).map((b) => ({ value: b.id!, label: b.name })),
                  { value: 'sin', label: 'Sin marca' },
                ]}
              />
            )}
            <SelectField
              label="Estado"
              value={stateFilter}
              onChange={(e) => setStateFilter(e.target.value as typeof stateFilter)}
              options={[
                { value: 'todos', label: 'Todos' },
                { value: 'visibles', label: 'Visibles en la tienda' },
                { value: 'ocultos', label: 'Ocultos' },
                { value: 'agotados', label: 'Agotados' },
                { value: 'bajo-minimo', label: 'Bajo mínimo' },
              ]}
            />
            <div className={styles.filterInfo}>
              <span>
                {visible.length === 0
                  ? 'Sin productos'
                  : `Mostrando ${(currentPage - 1) * PAGE_SIZE + 1}–${Math.min(currentPage * PAGE_SIZE, visible.length)} de ${visible.length}${filtersOn ? ` (de ${products.length})` : ''}`}
              </span>
              {filtersOn && (
                <Button variant="text" onClick={clearFilters}>
                  Limpiar filtros
                </Button>
              )}
            </div>
          </div>
        )}

        {tab === 'categorias' ? (
          <AdminCategoriasTienda />
        ) : tab === 'importar' ? (
          <AdminImportarProductos />
        ) : tab === 'armas' ? (
          <AdminArmasApi />
        ) : status === 'error' ? (
          <EmptyState
            title="No pudimos cargar los productos"
            description={loadError}
            action={<Button onClick={() => void load()}>Reintentar</Button>}
          />
        ) : (
          <>
              <div className={styles.tableCard}>
                <DataTable
                  caption="Productos de la tienda"
                  columns={cols}
                  rows={pageRows}
                  rowKey={(p) => p.id}
                  onRowClick={view}
                  selectedKey={mode ? (viewId ?? draft?.id ?? undefined) : undefined}
                  empty={
                    <EmptyState
                      title={status === 'loading' ? 'Cargando productos…' : filtersOn ? 'Sin resultados' : 'Aún no hay productos'}
                      description={status === 'loading' ? undefined : filtersOn ? 'Prueba con otra búsqueda o quita algún filtro.' : 'Crea el primero con «Nuevo producto».'}
                    />
                  }
                />
                <div className={styles.pager}>
                  <Pagination
                    page={currentPage}
                    totalPages={totalPages}
                    label="Páginas de productos"
                    onChange={(n) => {
                      setPage(n);
                      window.scrollTo({ top: 0, behavior: window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
                    }}
                  />
                </div>
              </div>
            <AdminDrawer
              open={mode === 'ver' && Boolean(viewed)}
              eyebrow="Ver producto"
              title={viewed?.name ?? ''}
              resetKey={`ver-${viewId}`}
              onClose={() => void closeDrawer()}
              headerActions={
                viewed && (
                  <RowActions>
                    {viewed.active && viewed.sellable && viewed.price != null && (
                      <IconAction label="Ver en la tienda" icon={<IconEye size={18} />} href={`/tienda/producto/${encodeURIComponent(viewed.sku)}`} external />
                    )}
                    <IconAction label={`Borrar ${viewed.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void removeProduct(viewed)} />
                  </RowActions>
                )
              }
              footer={
                viewed && (
                  <>
                    <Button variant="secondary" onClick={() => void closeDrawer()}>
                      Cerrar
                    </Button>
                    <Button iconStart={<IconPencil size={16} />} onClick={() => edit(viewed)}>
                      Editar
                    </Button>
                  </>
                )
              }
            >
              {viewed && <ProductView p={viewed} category={taxonomy ? catName(viewed.storeCategoryId) ?? 'Sin categoría' : undefined} brand={brandName(viewed.brandId)} />}
            </AdminDrawer>

            <AdminDrawer
              open={mode === 'editar' && Boolean(draft)}
              eyebrow={draft?.id ? 'Editar producto' : 'Nuevo producto'}
              title={draft?.id ? current?.name ?? draft.name : draft?.name.trim() || 'Nuevo producto'}
              resetKey={`editar-${draft?.id ?? 'nuevo'}`}
              onClose={() => void closeDrawer()}
              headerActions={
                current && (
                  <RowActions>
                    <IconAction label="Ver sin editar" icon={<IconEye size={18} />} onClick={() => void switchToView(current)} />
                    <IconAction label={`Borrar ${current.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void removeProduct(current)} />
                  </RowActions>
                )
              }
              footer={
                draft && (
                  <>
                    <Button variant="secondary" onClick={() => void closeDrawer()}>
                      Cerrar
                    </Button>
                    <Button loading={busy} onClick={() => void onSave()}>
                      {draft.id ? 'Guardar cambios' : 'Crear producto'}
                    </Button>
                  </>
                )
              }
            >
              {draft && (
                <>
                  {draft.id && current?.images ? (
                    <ProductGalleryEditor productId={draft.id} name={draft.name} images={current.images} onChanged={onGalleryChanged} />
                  ) : (
                  <>
                  <div>
                    <span className={styles.muted}>Foto de portada</span>
                    <div className={styles.photos}>
                      <div className={styles.photo}><Photo src={photo} alt={draft.name || 'Producto'} /></div>
                    </div>
                  </div>
                  <UploadDrop
                    title={photo ? 'Cambiar foto' : 'Agregar foto'}
                    hint="JPG, PNG o WebP · hasta 5 MB"
                    accept={IMAGE_ACCEPT}
                    onFiles={pickImage}
                  />
                  {pendingImage && (
                    <p className={styles.muted}>
                      {draft.id ? 'Foto lista. Súbela o guarda los cambios.' : 'La foto se sube al crear el producto.'}
                    </p>
                  )}
                  {pendingImage && uploadFailed && (
                    <FormAlert inline>Esta foto todavía NO está guardada: es solo una vista previa. No se verá en la tienda hasta que la subida funcione.</FormAlert>
                  )}
                  {pendingImage && draft.id && (
                    <Button variant="secondary" loading={uploading} disabled={saving} onClick={() => void onUploadOnly()}>
                      Subir foto
                    </Button>
                  )}
                  {!draft.id && <p className={styles.muted}>Después de crear el producto podrás agregar más fotos (hasta 8).</p>}
                  </>
                  )}

                  {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}

                  <TextField
                    label="Nombre"
                    value={draft.name}
                    maxLength={200}
                    onChange={(e) => {
                      const name = e.target.value;
                      setDraft({ ...draft, name, sku: skuTouched ? draft.sku : suggestSku(name) });
                    }}
                  />
                  <TextField
                    label="SKU"
                    hint="Código interno único. No se repite entre productos."
                    value={draft.sku}
                    maxLength={80}
                    onChange={(e) => { setSkuTouched(true); setDraft({ ...draft, sku: e.target.value.toUpperCase() }); }}
                  />
                  <TextareaField
                    label="Descripción corta"
                    hint="Una o dos líneas. Aparece en las tarjetas de la tienda y en Google (sin formato)."
                    rows={2}
                    maxLength={4000}
                    value={draft.description}
                    onChange={(e) => setDraft({ ...draft, description: e.target.value })}
                  />
                  <RichTextEditor
                    label="Descripción detallada"
                    hint="Se muestra en la página del producto: características, compatibilidad, qué incluye…"
                    placeholder="Ej. Características, medidas, compatibilidad…"
                    maxLength={20000}
                    value={draft.notes ?? ''}
                    onChange={(notes) => setDraft((d) => d && { ...d, notes: notes || null })}
                  />
                  <div className={styles.grid2}>
                    <TextField
                      label="Precio (MXN)"
                      inputMode="decimal"
                      placeholder="450"
                      // F29: con opciones el precio lo da la opción activa más barata.
                      disabled={Boolean(current?.options.length)}
                      hint={current?.options.length ? 'Se calcula: la opción activa más barata.' : undefined}
                      value={draft.price}
                      onChange={(e) => setDraft({ ...draft, price: e.target.value.replace(/[^\d.,]/g, '') })}
                    />
                    <SelectField
                      label="Tipo de producto"
                      value={String(draft.category)}
                      onChange={(e) => setDraft({ ...draft, category: Number(e.target.value) as StoreCategory })}
                      options={STORE_CATEGORIES.map((c) => ({ value: String(c.value), label: c.label }))}
                    />
                  </div>

                  {taxonomy ? (
                    <div className={styles.grid2}>
                      <SelectField
                        label="Categoría de la tienda"
                        hint={storeCats!.length === 0 ? 'Crea categorías en la pestaña «Categorías».' : undefined}
                        value={draft.storeCategoryId}
                        onChange={(e) => setDraft((d) => d && { ...d, storeCategoryId: e.target.value })}
                        // F28: solo donde puede ir un producto (categoría sin tipos o un tipo). Si el producto ya estaba en una principal que ahora tiene tipos, se muestra para no perderla.
                        options={[
                          { value: '', label: 'Sin categoría' },
                          ...[...assignableCategories(storeCats!), ...storeCats!.filter((c) => c.id === draft.storeCategoryId && !assignableCategories(storeCats!).includes(c))].map((c) => {
                            const label = categoryPath(storeCats!, c.id) ?? c.name;
                            const assignable = assignableCategories(storeCats!).includes(c);
                            return { value: c.id, label: !assignable ? `${label} (tiene tipos: elige uno)` : c.visible ? label : `${label} (oculta)` };
                          }),
                        ]}
                      />
                      <SelectField
                        label="Marca"
                        hint={brands.length === 0 ? 'Agrega marcas en Contenido → Marcas.' : undefined}
                        value={draft.brandId}
                        onChange={(e) => setDraft((d) => d && { ...d, brandId: e.target.value })}
                        options={[{ value: '', label: 'Sin marca' }, ...brands.filter((b) => b.id).map((b) => ({ value: b.id!, label: b.active ? b.name : `${b.name} (oculta)` }))]}
                      />
                    </div>
                  ) : (
                    <p className={styles.muted}>
                      <strong>Categoría de la tienda y marca:</strong> pendiente de backend (F24). Cuando Kevin lo publique, aquí elegirás en qué botón de la tienda aparece el producto (Rifles, Municiones…) y su marca.
                    </p>
                  )}

                  {draft.category === 2 && !current?.options.length && (
                    <div>
                      <Switch
                        label="Maneja tallas (S, M, L, XL)"
                        showLabel
                        checked={draft.usesSizes}
                        onChange={(usesSizes) => setDraft({ ...draft, usesSizes })}
                      />
                      <p className={styles.muted}>
                        {draft.id
                          ? 'Para activar o quitar tallas en una playera existente, sus existencias deben estar en 0 y sin pedidos pendientes.'
                          : 'Cada talla lleva sus propias existencias; el precio es el mismo para todas.'}
                      </p>
                    </div>
                  )}

                  {current && (current.category === 0 || current.category === 2) && (
                    <ProductOptionsEditor product={current} onChanged={onOptionsChanged} />
                  )}

                  {current && (
                    <>
                      <Switch
                        label="Visible en la tienda"
                        showLabel
                        checked={current.active}
                        disabled={toggling}
                        onChange={(active) => void onToggle(active)}
                      />
                      {/* subsection: separa los campos y el botón «Registrar entrada» (antes iban pegados). */}
                      <div className={styles.subsection}>
                        <h3 className={styles.subTitle}>Existencias</h3>
                        <p>
                          <strong>{current.stock} pzas.</strong>
                          {current.minStock != null && <span className={styles.muted}> · mínimo {current.minStock}</span>}
                        </p>
                        {current.sizeStock && (
                          <div className={styles.sizes}>
                            {current.sizeStock.map((t) => (
                              <div key={t.size} className={styles.box}>
                                <span>{t.size}</span>
                                <strong>{t.stock}</strong>
                              </div>
                            ))}
                          </div>
                        )}
                        {current.options.length > 0 && (
                          <div className={styles.sizes}>
                            {current.options.map((o) => (
                              <div key={o.id} className={styles.box}>
                                <span>{o.value}{o.active ? '' : ' (off)'}</span>
                                <strong>{o.stock}</strong>
                              </div>
                            ))}
                          </div>
                        )}
                        {entryMsg && <FormAlert tone={entryMsg.tone}>{entryMsg.text}</FormAlert>}
                        {current.options.length > 0 && (
                          <SelectField
                            label={current.optionName ?? 'Opción'}
                            value={entry.optionId || current.options[0]!.id}
                            onChange={(e) => setEntry({ ...entry, optionId: e.target.value })}
                            options={current.options.map((o) => ({ value: o.id, label: `${o.value}${o.active ? '' : ' (inactiva)'} · ${o.stock} pzas.` }))}
                          />
                        )}
                        {current.usesSizes && !current.options.length && (
                          <SelectField
                            label="Talla"
                            value={entry.size}
                            onChange={(e) => setEntry({ ...entry, size: e.target.value })}
                            options={SIZES.map((t) => ({ value: t, label: t }))}
                          />
                        )}
                        <div className={styles.grid2}>
                          <TextField
                            label="Piezas que entran"
                            inputMode="numeric"
                            placeholder="10"
                            value={entry.qty}
                            onChange={(e) => setEntry({ ...entry, qty: e.target.value.replace(/\D/g, '') })}
                          />
                          <TextField label="Motivo" value={entry.reason} maxLength={500} onChange={(e) => setEntry({ ...entry, reason: e.target.value })} />
                        </div>
                        <Button variant="secondary" fullWidth loading={adding} onClick={() => void onAddStock()}>
                          Registrar entrada
                        </Button>
                        <p className={styles.muted}>
                          {current.options.length ? `Las existencias se llevan por ${(current.optionName ?? 'opción').toLowerCase()}.` : current.usesSizes ? 'Las existencias se llevan por talla.' : 'Las existencias son por producto.'} Salidas y ajustes, en Inventario.
                        </p>
                      </div>
                      <p className={styles.muted}>Un producto con ventas o movimientos no se puede borrar (se conserva en el historial): ocúltalo de la tienda. Solo los creados por error se pueden borrar (ícono del bote arriba).</p>
                    </>
                  )}
                </>
              )}
            </AdminDrawer>
          </>
        )}
      </AdminBody>
    </>
  );
}
