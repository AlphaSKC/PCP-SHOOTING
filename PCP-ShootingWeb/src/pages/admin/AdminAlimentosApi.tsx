import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import { Link } from 'react-router';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import { Button, ButtonLink, Chip, ChipGroup, DataTable, EmptyState, FormAlert, KpiCard, KpiGrid, ListPager, Photo, StatusBadge, Switch, TextareaField, TextField, type Column } from '@/components/ui';
import { IconEye, IconPencil, IconPlus, IconTrash } from '@/components/icons/icons';
import { deleteProductFlow } from '@/features/admin/DeleteProductButton';
import { useAuth } from '@/features/auth/AuthProvider';
import { money } from '@/features/admin/format';
import { IMAGE_ACCEPT, IMAGE_MAX_BYTES, addStock, setProductActive, suggestSku, uploadProductImage } from '@/features/admin/productosApi';
import { RichTextEditor } from '@/features/admin/RichTextEditor';
import { AdminBody, AdminDrawer, DemoNote, IconAction, RowActions, UploadDrop } from '@/features/admin/ui';
import { MENU_SECTIONS, emptyFood, listFoodProducts, saveFood, toFoodDraft, validateFood, type FoodDraft, type FoodProduct } from '@/features/alimentos/alimentosApi';
import { Markdown } from '@/features/blog/Markdown';
import { ApiError } from '@/lib/api';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { usePaged } from '@/lib/usePaged';
import styles from './AdminShared.module.css';

type Filter = 'todos' | 'carta' | 'agotados' | 'ocultos';
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? (e.status === 409 ? 'Ese SKU ya existe o el producto cambió. Recargamos los datos: revisa y vuelve a guardar.' : e.message) : fallback);

function stateBadge(i: FoodProduct) {
  return !i.active ? <StatusBadge status="pausado" /> : i.stock <= 0 ? <StatusBadge status="agotado" /> : i.low ? <StatusBadge status="bajo_minimo" /> : <StatusBadge tone="success">Disponible</StatusBadge>;
}

/**
 * Carta de alimentos y bebidas (productos categoría 1). docs/ALIMENTOS.md
 * Patrón del panel (14 dic): lista a todo el ancho; fila u ojo = Ver, lápiz = Editar (foto, visibilidad y entradas), bote = Borrar.
 */
export default function AdminAlimentosApi({ tabs }: { tabs?: ReactNode }) {
  // Recepción también administra la carta, pero borrar productos es solo del Administrador.
  const { user } = useAuth();
  const canDelete = user?.role === 'admin';
  const [items, setItems] = useState<FoodProduct[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [filter, setFilter] = useState<Filter>('todos');
  const [q, setQ] = useState('');
  const [mode, setMode] = useState<'ver' | 'editar' | null>(null);
  const [viewId, setViewId] = useState<string | null>(null);
  const [draft, setDraft] = useState<FoodDraft | null>(null);
  const [baseline, setBaseline] = useState('');
  const [skuTouched, setSkuTouched] = useState(true);
  const [busy, setBusy] = useState<'save' | 'active' | 'photo' | 'stock' | null>(null);
  const [photo, setPhoto] = useState<{ file: File; preview: string; op: string } | null>(null);
  const [entry, setEntry] = useState({ qty: '', reason: 'Compra / reposición', op: crypto.randomUUID() });

  const load = useCallback(async () => {
    try {
      const list = await listFoodProducts();
      setItems(list);
      setStatus('ready');
      return list;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar la carta.'));
      setStatus('error');
      return null;
    }
  }, []);
  useEffect(() => void load(), [load]);

  const preview = photo?.preview;
  useEffect(() => () => { if (preview) URL.revokeObjectURL(preview); }, [preview]);

  const current = draft?.id ? (items.find((i) => i.id === draft.id) ?? null) : null;
  const viewed = viewId ? (items.find((i) => i.id === viewId) ?? null) : null;

  const visible = useMemo(() => {
    const t = q.trim().toLowerCase();
    return items.filter((i) => {
      const f = filter === 'todos' || (filter === 'carta' ? i.active : filter === 'ocultos' ? !i.active : i.active && i.stock <= 0);
      return f && (!t || `${i.name} ${i.sku}`.toLowerCase().includes(t));
    });
  }, [items, filter, q]);
  const paged = usePaged(visible, 10);
  useEffect(() => {
    paged.setPage(1);
    // Solo al cambiar filtro o búsqueda.
  }, [filter, q]);

  function view(i: FoodProduct) {
    setViewId(i.id);
    setMode('ver');
  }

  function edit(d: FoodDraft, isNew = false) {
    setDraft(d);
    setBaseline(JSON.stringify(d));
    setSkuTouched(!isNew);
    setPhoto(null);
    setEntry({ qty: '', reason: 'Compra / reposición', op: crypto.randomUUID() });
    setViewId(null);
    setMode('editar');
  }

  async function close() {
    if (mode === 'editar' && draft && JSON.stringify(draft) !== baseline) {
      const ok = await confirmDialog({ title: '¿Descartar los cambios?', message: 'Hay cambios sin guardar en este producto.', confirmLabel: 'Descartar', cancelLabel: 'Seguir editando', tone: 'danger' });
      if (!ok) return;
    }
    setMode(null);
    setViewId(null);
    setDraft(null);
    setPhoto(null);
  }

  async function remove(i: FoodProduct) {
    const res = await deleteProductFlow(i.id, i.name, 'apaga «Visible en la carta»');
    if (res === true) {
      toast.success(`«${i.name}» se borró.`);
      if (draft?.id === i.id || viewId === i.id) {
        setMode(null);
        setViewId(null);
        setDraft(null);
      }
      await load();
    } else if (typeof res === 'string') toast.error(res);
  }

  async function onSave() {
    if (!draft) return;
    const problem = validateFood(draft);
    if (problem) return toast.error(problem);
    setBusy('save');
    try {
      const isNew = !draft.id;
      const id = await saveFood(draft);
      const list = await load();
      const fresh = list?.find((i) => i.id === id);
      if (isNew && fresh) {
        // Recién creado: sigue abierto para subir su foto y registrar existencias (necesitan el producto guardado).
        toast.success('Producto creado. Ahora sube su foto y registra existencias para que no salga agotado.');
        const d = toFoodDraft(fresh);
        setDraft(d);
        setBaseline(JSON.stringify(d));
        setSkuTouched(true);
      } else {
        toast.success(`«${draft.name.trim()}» se guardó.`);
        setMode(null);
        setDraft(null);
      }
    } catch (e) {
      if (e instanceof ApiError && e.status === 409 && draft.id) await load();
      toast.error(errorText(e, 'No pudimos guardar el producto.'));
    } finally {
      setBusy(null);
    }
  }

  async function onToggle(active: boolean) {
    if (!current) return;
    setBusy('active');
    try {
      await setProductActive(current.id, active);
      await load();
      toast.success(active ? 'Visible en la carta.' : 'Oculto de la carta.');
    } catch (e) {
      toast.error(errorText(e, 'No pudimos cambiar la visibilidad.'));
    } finally {
      setBusy(null);
    }
  }

  function pickPhoto(files: File[]) {
    if (busy !== null) return toast.error('Espera a que termine la acción en curso y vuelve a elegir la foto.');
    const f = files[0];
    if (!f || !current) return;
    if (!IMAGE_ACCEPT.split(',').includes(f.type)) return toast.error('La foto debe ser JPG, PNG o WebP.');
    if (f.size > IMAGE_MAX_BYTES) return toast.error('La foto pesa más de 5 MB.');
    const next = { file: f, preview: URL.createObjectURL(f), op: crypto.randomUUID() };
    setPhoto(next);
    void uploadPhoto(next);
  }

  async function uploadPhoto(p: { file: File; preview: string; op: string }) {
    if (!current) return;
    setBusy('photo');
    try {
      const url = await uploadProductImage(current.id, p.file, p.op);
      // Solo cambia la foto: se conservan los demás cambios sin guardar.
      setDraft((d) => (d && d.id === current.id ? { ...d, imageUrl: url } : d));
      setBaseline((b) => (b ? JSON.stringify({ ...JSON.parse(b), imageUrl: url }) : b));
      await load();
      setPhoto(null);
      toast.success('Foto subida.');
    } catch (e) {
      toast.error(e instanceof ApiError && e.status === 503 ? 'Subir fotos todavía no está activo en el servidor (falta configurar el almacenamiento). Intenta más tarde.' : errorText(e, 'No pudimos subir la foto.'));
    } finally {
      setBusy(null);
    }
  }

  async function onEntry() {
    if (!current) return;
    const qty = Number(entry.qty);
    if (!Number.isInteger(qty) || qty <= 0) return toast.error('Escribe cuántas piezas entran (número entero).');
    if (!entry.reason.trim()) return toast.error('Escribe el motivo de la entrada.');
    setBusy('stock');
    try {
      await addStock(current.id, qty, entry.reason.trim(), entry.op);
      await load();
      setEntry({ qty: '', reason: entry.reason, op: crypto.randomUUID() });
      toast.success(`Entrada registrada: +${qty}.`);
    } catch (e) {
      toast.error(errorText(e, 'No pudimos registrar la entrada.'));
    } finally {
      setBusy(null);
    }
  }

  const cols: Column<FoodProduct>[] = [
    {
      key: 'name',
      header: 'Producto',
      primary: true,
      render: (i) => (
        <span className={styles.prodCell}>
          <span className={styles.thumb}>
            <Photo src={i.imageUrl || undefined} alt={i.name} />
          </span>
          <span className={styles.stack}>
            <strong className={styles.wrapAny}>{i.name}</strong>
            <span>{i.sku}</span>
          </span>
        </span>
      ),
    },
    { key: 'price', header: 'Precio', strong: true, render: (i) => (i.price == null ? '—' : money(i.price)) },
    { key: 'stock', header: 'Existencia', render: (i) => i.stock },
    { key: 'status', header: 'En carta', render: stateBadge },
    {
      key: 'actions',
      header: 'Acciones',
      align: 'end',
      render: (i) => (
        <RowActions>
          <IconAction label={`Ver ${i.name}`} icon={<IconEye size={18} />} onClick={() => view(i)} />
          <IconAction label={`Editar ${i.name}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => edit(toFoodDraft(i))} />
          {canDelete && <IconAction label={`Borrar ${i.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void remove(i)} />}
        </RowActions>
      ),
    },
  ];

  const inMenu = items.filter((i) => i.active);
  const image = photo?.preview ?? draft?.imageUrl ?? null;

  return (
    <>
      <title>Alimentos · Panel PCP</title>
      <AdminPageHeader
        title="Alimentos y bebidas"
        subtitle="Carta del club: productos, precios, fotos y existencias"
        actions={
          <>
            <ButtonLink to="/alimentos" variant="secondary" target="_blank">
              Ver carta
            </ButtonLink>
            <Button iconStart={<IconPlus size={16} />} onClick={() => edit(emptyFood(items.some((i) => i.section !== undefined)), true)}>
              Nuevo producto
            </Button>
          </>
        }
      />
      <AdminBody>
        {tabs}
        <DemoNote>
          Productos, precios y existencias de la carta. Los pedidos (web y mostrador) se atienden en la pestaña «Pedidos». Pendiente con el cliente (OQ-05): pago en línea, subcategorías y horario de cocina.
        </DemoNote>
        {status === 'error' ? (
          <EmptyState title="No pudimos cargar la carta" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />
        ) : (
          <>
            <KpiGrid>
              <KpiCard label="En carta" value={String(inMenu.length)} hint="Visibles en el sitio" highlight />
              <KpiCard label="Agotados" value={String(inMenu.filter((i) => i.stock <= 0).length)} hint="Se muestran como agotados" />
              <KpiCard label="Ocultos" value={String(items.length - inMenu.length)} hint="No aparecen en la carta" />
            </KpiGrid>
            <div className={styles.toolbar}>
              <ChipGroup label="Filtrar">
                <Chip selected={filter === 'todos'} onClick={() => setFilter('todos')}>Todos ({items.length})</Chip>
                <Chip selected={filter === 'carta'} onClick={() => setFilter('carta')}>En carta</Chip>
                <Chip selected={filter === 'agotados'} onClick={() => setFilter('agotados')}>Agotados</Chip>
                <Chip selected={filter === 'ocultos'} onClick={() => setFilter('ocultos')}>Ocultos</Chip>
              </ChipGroup>
              <TextField label="Buscar" placeholder="Nombre o SKU" value={q} onChange={(e) => setQ(e.target.value)} className={styles.search} />
            </div>
            <div className={styles.tableCard}>
              <DataTable
                caption="Alimentos y bebidas"
                columns={cols}
                rows={paged.rows}
                rowKey={(i) => i.id}
                onRowClick={view}
                selectedKey={mode ? (viewId ?? draft?.id ?? undefined) : undefined}
                empty={<p className={styles.empty}>{status === 'loading' ? 'Cargando carta…' : items.length === 0 ? 'Aún no hay productos. Crea el primero con «Nuevo producto».' : 'No hay productos con este filtro.'}</p>}
              />
              <div className={styles.pager}>
                <ListPager {...paged} onChange={paged.setPage} label="Páginas de la carta" />
              </div>
            </div>

            <AdminDrawer
              open={mode === 'ver' && Boolean(viewed)}
              eyebrow="Ver producto"
              title={viewed?.name ?? ''}
              resetKey={`ver-${viewId}`}
              onClose={() => void close()}
              headerActions={
                viewed &&
                canDelete && (
                  <RowActions>
                    <IconAction label="Borrar producto" tone="danger" icon={<IconTrash size={18} />} onClick={() => void remove(viewed)} />
                  </RowActions>
                )
              }
              footer={
                viewed && (
                  <>
                    <Button variant="secondary" onClick={() => void close()}>
                      Cerrar
                    </Button>
                    <Button iconStart={<IconPencil size={16} />} onClick={() => edit(toFoodDraft(viewed))}>
                      Editar
                    </Button>
                  </>
                )
              }
            >
              {viewed && (
                <>
                  <div className={styles.drawerHeadRow}>{stateBadge(viewed)}</div>
                  {viewed.imageUrl && (
                    <div className={styles.photos}>
                      <div className={styles.photo}>
                        <Photo src={viewed.imageUrl} alt={viewed.name} />
                      </div>
                    </div>
                  )}
                  <dl className={styles.facts}>
                    <div>
                      <dt>Precio</dt>
                      <dd>{viewed.price == null ? 'Sin precio' : money(viewed.price)}</dd>
                    </div>
                    <div>
                      <dt>Existencia</dt>
                      <dd>
                        {viewed.stock} pzas.{viewed.minStock != null ? ` · mínimo ${viewed.minStock}` : ''}
                      </dd>
                    </div>
                    <div>
                      <dt>SKU</dt>
                      <dd>{viewed.sku}</dd>
                    </div>
                  </dl>
                  {viewed.description && <p className={styles.preLine}>{viewed.description}</p>}
                  {viewed.notes && (
                    <div className={styles.subsection}>
                      <h3 className={styles.subTitle}>Notas</h3>
                      <Markdown className={styles.md}>{viewed.notes}</Markdown>
                    </div>
                  )}
                </>
              )}
            </AdminDrawer>

            <AdminDrawer
              open={mode === 'editar' && Boolean(draft)}
              eyebrow={draft?.id ? 'Editar producto' : 'Nuevo producto'}
              title={draft?.name.trim() || (draft?.id ? 'Producto' : 'Nuevo producto')}
              resetKey={`editar-${draft?.id ?? 'nuevo'}`}
              onClose={() => void close()}
              headerActions={
                current &&
                canDelete && (
                  <RowActions>
                    <IconAction label="Borrar producto" tone="danger" icon={<IconTrash size={18} />} onClick={() => void remove(current)} />
                  </RowActions>
                )
              }
              footer={
                draft && (
                  <>
                    <Button variant="secondary" disabled={busy === 'save'} onClick={() => void close()}>
                      {draft.id ? 'Cerrar' : 'Cancelar'}
                    </Button>
                    <Button loading={busy === 'save'} disabled={busy !== null} onClick={() => void onSave()}>
                      {draft.id ? 'Guardar cambios' : 'Crear producto'}
                    </Button>
                  </>
                )
              }
            >
              {draft && (
                <>
                  {current && <div className={styles.drawerHeadRow}>{stateBadge(current)}</div>}
                  <TextField
                    label="Nombre"
                    maxLength={200}
                    value={draft.name}
                    onChange={(e) => {
                      const name = e.target.value;
                      setDraft((d) => d && { ...d, name, sku: skuTouched ? d.sku : suggestSku(`ALI ${name}`) });
                    }}
                  />
                  <TextField
                    label="SKU"
                    hint="Código interno único (ej. ALI-AGUA-500)."
                    maxLength={60}
                    value={draft.sku}
                    onChange={(e) => {
                      setSkuTouched(true);
                      setDraft((d) => d && { ...d, sku: e.target.value.toUpperCase() });
                    }}
                  />
                  <TextareaField label="Descripción (opcional)" rows={2} maxLength={1000} value={draft.description} onChange={(e) => setDraft((d) => d && { ...d, description: e.target.value })} />
                  <TextField label="Precio (MXN)" inputMode="decimal" placeholder="45" value={draft.price} onChange={(e) => setDraft((d) => d && { ...d, price: e.target.value })} />
                  {draft.sectionsSupported && (
                    <>
                      <div className={styles.grid2}>
                        <TextField
                          label="Sección de la carta"
                          hint="Mismo nombre = misma sección. Ej. Cervezas, Snacks, Barbacoa."
                          list="secciones-carta"
                          maxLength={60}
                          value={draft.section ?? ''}
                          onChange={(e) => setDraft((d) => d && { ...d, section: e.target.value || null })}
                        />
                        <TextField
                          label="Orden en la carta (opcional)"
                          hint="Menor = sale primero. Ordena también las secciones."
                          inputMode="numeric"
                          value={draft.order}
                          onChange={(e) => setDraft((d) => d && { ...d, order: e.target.value.replace(/\D/g, '') })}
                        />
                      </div>
                      <datalist id="secciones-carta">
                        {[...new Set([...MENU_SECTIONS, ...items.map((i) => i.section).filter((x): x is string => Boolean(x))])].map((s) => (
                          <option key={s} value={s} />
                        ))}
                      </datalist>
                      <Switch label="Solo mayores de 18 (bebidas con alcohol)" showLabel checked={draft.adultsOnly} onChange={(v) => setDraft((d) => d && { ...d, adultsOnly: v })} />
                    </>
                  )}
                  <RichTextEditor label="Notas (opcional)" hint="Tamaño, ingredientes, alérgenos…" minHeight={110} maxLength={4000} value={draft.notes} onChange={(notes) => setDraft((d) => d && { ...d, notes })} />

                  {current ? (
                    <>
                      <div className={styles.subsection}>
                        <h3 className={styles.subTitle}>Foto</h3>
                        {image && (
                          <div className={styles.photos}>
                            <div className={styles.photo}>
                              <Photo src={image} alt={draft.name} />
                            </div>
                          </div>
                        )}
                        <UploadDrop title={busy === 'photo' ? 'Subiendo foto…' : image ? 'Cambiar foto' : 'Subir foto'} hint="JPG, PNG o WebP · hasta 5 MB. Se guarda al subirla." accept={IMAGE_ACCEPT} onFiles={pickPhoto} />
                        {photo && busy !== 'photo' && (
                          <>
                            <FormAlert inline>Esta foto todavía NO está guardada: es solo una vista previa. No se verá en la carta hasta que la subida funcione.</FormAlert>
                            <Button variant="secondary" onClick={() => void uploadPhoto(photo)}>
                              Reintentar subida
                            </Button>
                          </>
                        )}
                      </div>

                      <Switch label="Visible en la carta" showLabel checked={current.active} disabled={busy !== null} onChange={(a) => void onToggle(a)} />

                      <div className={styles.subsection}>
                        <h3 className={styles.subTitle}>Existencias</h3>
                        <p>
                          <strong>{current.stock} pzas.</strong>
                          {current.minStock != null && <span className={styles.muted}> · mínimo {current.minStock}</span>}
                        </p>
                        <div className={styles.grid2}>
                          <TextField label="Piezas que entran" inputMode="numeric" placeholder="24" value={entry.qty} onChange={(e) => setEntry({ ...entry, qty: e.target.value.replace(/\D/g, '') })} />
                          <TextField label="Motivo" value={entry.reason} onChange={(e) => setEntry({ ...entry, reason: e.target.value })} />
                        </div>
                        <Button variant="secondary" fullWidth loading={busy === 'stock'} disabled={busy !== null} onClick={() => void onEntry()}>
                          Registrar entrada
                        </Button>
                        <p className={styles.muted}>
                          Salidas, mermas, ajustes y mínimo de alerta: en <Link to="/admin/inventario">Inventario</Link>.
                        </p>
                      </div>
                    </>
                  ) : (
                    <p className={styles.muted}>Después de crearlo podrás subir la foto y registrar existencias.</p>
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
