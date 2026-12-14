import { useCallback, useEffect, useState } from 'react';
import { Button, DataTable, EmptyState, FormAlert, Photo, SelectField, StatusBadge, Switch, TextareaField, TextField, type Column } from '@/components/ui';
import { IconChevronLeft, IconChevronRight, IconEye, IconPencil, IconPlus, IconTrash } from '@/components/icons/icons';
import { AdminDrawer, IconAction, RowActions, UploadDrop } from '@/features/admin/ui';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import {
  CATEGORY_IMAGE_ACCEPT,
  CATEGORY_IMAGE_MAX_BYTES,
  RESERVED_SLUGS,
  categoryUrl,
  childrenOf,
  rootsOf,
  treeOrder,
  deleteCategory,
  emptyCategory,
  listAdminCategories,
  saveCategory,
  slugify,
  uploadCategoryImage,
  validateCategory,
  type AdminStoreCategory,
} from '@/features/tienda/categoriasApi';
import { CategoryCirclePreview } from '@/features/tienda/components/CategoryCircles';
import { ApiError } from '@/lib/api';
import styles from './AdminShared.module.css';
import own from './AdminMarcasApi.module.css';
import local from './AdminCategoriasTienda.module.css';

type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/**
 * Panel → Productos → Categorías (F24 + F28): categorías principales (Rifles, Munición…) y sus «tipos»
 * (Munición › Pellets, Slugs…), con foto, orden y visibilidad. Los productos van a una principal sin tipos o a un tipo.
 * Las marcas de cada categoría/tipo salen solas de los productos asignados.
 */
export function AdminCategoriasTienda() {
  const [list, setList] = useState<AdminStoreCategory[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'missing' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [edit, setEdit] = useState<AdminStoreCategory | null>(null);
  const [slugTouched, setSlugTouched] = useState(true);
  const [file, setFile] = useState<{ file: File; preview: string; op: string } | null>(null);
  const [imageFailed, setImageFailed] = useState(false);
  const [msg, setMsg] = useState<Msg>(null);
  const [busy, setBusy] = useState(false);
  /** Panel lateral: «ver» o «editar». Cerrado = lista a todo el ancho. */
  const [mode, setMode] = useState<'ver' | 'editar' | null>(null);
  const [viewId, setViewId] = useState<string | null>(null);
  const [baseline, setBaseline] = useState('');

  const load = useCallback(async () => {
    try {
      const r = await listAdminCategories();
      if (r === null) {
        setStatus('missing');
        return null;
      }
      setList(r);
      setStatus('ready');
      return r;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar las categorías.'));
      setStatus('error');
      return null;
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const preview = file?.preview;
  useEffect(() => () => { if (preview) URL.revokeObjectURL(preview); }, [preview]);

  function view(c: AdminStoreCategory) {
    setViewId(c.id);
    setMsg(null);
    setMode('ver');
  }

  function open(c: AdminStoreCategory, isNew = false) {
    setEdit(c);
    setBaseline(JSON.stringify(c));
    setSlugTouched(!isNew);
    setFile(null);
    setImageFailed(false);
    setMsg(null);
    setViewId(null);
    setMode('editar');
  }

  async function closeDrawer() {
    if (mode === 'editar' && edit && (JSON.stringify(edit) !== baseline || file)) {
      const ok = await confirmDialog({ title: '¿Descartar los cambios?', message: 'Hay cambios sin guardar en esta categoría.', confirmLabel: 'Descartar', cancelLabel: 'Seguir editando', tone: 'danger' });
      if (!ok) return;
    }
    setMode(null);
    setViewId(null);
    setEdit(null);
    setFile(null);
    setMsg(null);
  }

  function pick(files: File[]) {
    const f = files[0];
    if (!f) return;
    if (!CATEGORY_IMAGE_ACCEPT.split(',').includes(f.type)) return setMsg({ tone: 'error', text: 'La foto debe ser JPG, PNG o WebP.' });
    if (f.size > CATEGORY_IMAGE_MAX_BYTES) return setMsg({ tone: 'error', text: 'La foto pesa más de 5 MB.' });
    setMsg(null);
    setImageFailed(false);
    setFile({ file: f, preview: URL.createObjectURL(f), op: crypto.randomUUID() });
  }

  async function onSave() {
    if (!edit) return;
    const problem = validateCategory(edit, list);
    if (problem) return setMsg({ tone: 'error', text: problem });
    setBusy(true);
    setMsg(null);
    try {
      let saved = await saveCategory(edit);
      setEdit(saved);
      if (file) {
        try {
          const r = await uploadCategoryImage(saved.id, file.file, file.op);
          saved = { ...saved, imageUrl: r.imageUrl, version: r.version };
          setFile(null);
          setImageFailed(false);
        } catch (e) {
          setImageFailed(true);
          throw e;
        }
      }
      const fresh = await load();
      const cur = fresh?.find((c) => c.id === saved.id) ?? saved;
      setEdit(cur);
      setBaseline(JSON.stringify(cur));
      setSlugTouched(true);
      setMsg({ tone: 'success', text: saved.active ? `Categoría «${saved.name}» guardada. Ya aparece en la tienda.` : `Categoría «${saved.name}» guardada (oculta en la tienda).` });
    } catch (e) {
      if (e instanceof ApiError && e.status === 409 && edit.id) {
        const fresh = await load();
        const cur = fresh?.find((c) => c.id === edit.id);
        if (cur) setEdit(cur);
      }
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos guardar la categoría.') });
    } finally {
      setBusy(false);
    }
  }

  /** Solo sin productos ni tipos dentro (la API lo vuelve a validar). */
  async function onDelete(c: AdminStoreCategory) {
    const ok = await confirmDialog({
      title: `¿Borrar la categoría «${c.name}»?`,
      message: 'Desaparece de la tienda. Esta acción no se puede deshacer.',
      confirmLabel: 'Sí, borrar',
      tone: 'danger',
    });
    if (!ok) return;
    setBusy(true);
    try {
      await deleteCategory(c.id);
      toast.success(`Categoría «${c.name}» borrada.`);
      if (edit?.id === c.id || viewId === c.id) {
        setMode(null);
        setViewId(null);
        setEdit(null);
      }
      await load();
    } catch (e) {
      toast.error(e instanceof ApiError && e.status === 409 ? 'Tiene productos asignados: muévelos a otra categoría o desactívala con «Visible en la tienda».' : errorText(e, 'No pudimos borrar la categoría.'));
    } finally {
      setBusy(false);
    }
  }

  /** Intercambia el orden con la vecina del mismo nivel (principales entre sí; tipos dentro de su principal) y guarda ambas. */
  async function move(siblings: AdminStoreCategory[], index: number, dir: -1 | 1) {
    const a = siblings[index];
    const b = siblings[index + dir];
    if (!a || !b) return;
    setBusy(true);
    setMsg(null);
    try {
      const orderA = a.order === b.order ? b.order + dir : b.order;
      await saveCategory({ ...a, order: Math.max(0, orderA) });
      await saveCategory({ ...b, order: a.order });
      await load();
    } catch (e) {
      await load();
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos cambiar el orden.') });
    } finally {
      setBusy(false);
    }
  }

  if (status === 'missing') {
    return (
      <EmptyState
        title="Categorías de la tienda: pendiente de backend (F24)"
        description="Aquí crearás las categorías de la tienda (Rifles, Municiones, Cargadores, Accesorios, Tanques, Compresores, Repuestos, Ropa PCP…) con su foto y orden, y en cada producto elegirás su categoría y marca. La pantalla ya está lista; falta que Kevin publique F24 (prioridad 1 en el roadmap). Mientras tanto la tienda se ve como lista única."
      />
    );
  }
  if (status === 'error') return <EmptyState title="No pudimos cargar las categorías" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />;

  const nextOrder = (parentId: string | null) => {
    const sib = list.filter((c) => (c.parentId ?? null) === parentId);
    return sib.length ? Math.max(...sib.map((c) => c.order)) + 1 : 1;
  };
  const tree = treeOrder(list);
  const siblingsOf = (c: AdminStoreCategory) => tree.filter((x) => (x.parentId ?? null) === (c.parentId ?? null));
  const parentOf = (c: AdminStoreCategory | null) => (c?.parentId ? (list.find((x) => x.id === c.parentId) ?? null) : null);
  const editParent = parentOf(edit);
  const editHasChildren = Boolean(edit?.id && childrenOf(list, edit.id).length);
  const image = file?.preview ?? edit?.imageUrl ?? null;
  const viewed = viewId ? (list.find((c) => c.id === viewId) ?? null) : null;
  const deletable = (c: AdminStoreCategory) => c.count === 0 && childrenOf(list, c.id).length === 0;
  const cols: Column<AdminStoreCategory>[] = [
    {
      key: 'name',
      header: 'Categoría',
      primary: true,
      render: (c) => {
        const parent = parentOf(c);
        const kids = childrenOf(list, c.id).length;
        return (
          <span className={`${styles.prodCell} ${parent ? local.childCell : ''}`}>
            <span className={styles.thumb}>
              <Photo src={c.imageUrl} alt={c.name} />
            </span>
            <span className={styles.stack}>
              <strong>{parent ? `↳ ${c.name}` : c.name}</strong>
              <span>{parent ? `Tipo de ${parent.name}` : kids ? `${kids} tipo${kids === 1 ? '' : 's'}` : 'Categoría principal'}</span>
            </span>
          </span>
        );
      },
    },
    { key: 'url', header: 'Dirección', hideOnMobile: true, render: (c) => categoryUrl(list, c) },
    { key: 'count', header: 'Productos', render: (c) => c.count },
    { key: 'state', header: 'Estado', render: (c) => <StatusBadge status={c.visible ? 'publicado' : 'pausado'} /> },
    {
      key: 'order',
      header: 'Orden',
      render: (c) => {
        const sib = siblingsOf(c);
        const i = sib.findIndex((x) => x.id === c.id);
        return (
          <span className={own.order} onClick={(e) => e.stopPropagation()}>
            <Button variant="secondary" aria-label={`Subir ${c.name}`} disabled={busy || i === 0} onClick={() => void move(sib, i, -1)}>
              <IconChevronLeft size={16} className={own.up} />
            </Button>
            <Button variant="secondary" aria-label={`Bajar ${c.name}`} disabled={busy || i === sib.length - 1} onClick={() => void move(sib, i, 1)}>
              <IconChevronRight size={16} className={own.up} />
            </Button>
          </span>
        );
      },
    },
    {
      key: 'actions',
      header: 'Acciones',
      align: 'end',
      render: (c) => (
        <RowActions>
          <IconAction label={`Ver ${c.name}`} icon={<IconEye size={18} />} onClick={() => view(c)} />
          <IconAction label={`Editar ${c.name}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => open(c)} />
          {!c.parentId && <IconAction label={`Agregar tipo dentro de ${c.name}`} icon={<IconPlus size={18} />} onClick={() => open(emptyCategory(nextOrder(c.id), c.id), true)} />}
          {deletable(c) && <IconAction label={`Borrar ${c.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void onDelete(c)} />}
        </RowActions>
      ),
    },
  ];

  return (
    <>
      <div className={styles.toolbar}>
        <div>
          <p className={styles.muted}>
            Las <strong>categorías principales</strong> son los botones de la tienda, en este orden. Dentro de cada una puedes crear <strong>tipos</strong> (ej. Munición › Pellets, Slugs). Al entrar se ven los tipos, luego las marcas de sus productos. Un producto va en una categoría sin tipos o en un tipo; asígnalo en la pestaña «Tienda».
          </p>
        </div>
        <Button iconStart={<IconPlus size={16} />} onClick={() => open(emptyCategory(nextOrder(null)), true)}>
          Nueva categoría
        </Button>
      </div>
      <div className={styles.tableCard}>
        <DataTable
          caption="Categorías de la tienda"
          columns={cols}
          rows={tree}
          rowKey={(c) => c.id}
          onRowClick={view}
          selectedKey={mode ? (viewId ?? edit?.id ?? undefined) : undefined}
          empty={<p className={styles.empty}>{status === 'loading' ? 'Cargando categorías…' : 'Aún no hay categorías. Crea la primera con «Nueva categoría» (por ejemplo Rifles o Municiones).'}</p>}
        />
      </div>

      <AdminDrawer
        open={mode === 'ver' && Boolean(viewed)}
        eyebrow={viewed?.parentId ? 'Ver tipo' : 'Ver categoría'}
        title={viewed?.name ?? ''}
        resetKey={`ver-${viewId}`}
        onClose={() => void closeDrawer()}
        headerActions={
          viewed && (
            <RowActions>
              <IconAction label="Ver en la tienda" icon={<IconEye size={18} />} href={categoryUrl(list, viewed)} external />
              {deletable(viewed) && <IconAction label={`Borrar ${viewed.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void onDelete(viewed)} />}
            </RowActions>
          )
        }
        footer={
          viewed && (
            <>
              <Button variant="secondary" onClick={() => void closeDrawer()}>
                Cerrar
              </Button>
              <Button iconStart={<IconPencil size={16} />} onClick={() => open(viewed)}>
                Editar
              </Button>
            </>
          )
        }
      >
        {viewed && (
          <>
            <div className={styles.drawerHeadRow}>
              <StatusBadge status={viewed.visible ? 'publicado' : 'pausado'} />
            </div>
            <div className={local.tilePreview} aria-hidden="true">
              <CategoryCirclePreview name={viewed.name} imageUrl={viewed.imageUrl} />
            </div>
            <dl className={styles.facts}>
              <div>
                <dt>Dirección</dt>
                <dd>{categoryUrl(list, viewed)}</dd>
              </div>
              <div>
                <dt>Productos</dt>
                <dd>{viewed.count}</dd>
              </div>
              <div>
                <dt>Pertenece a</dt>
                <dd>{parentOf(viewed)?.name ?? 'Categoría principal'}</dd>
              </div>
              {!viewed.parentId && (
                <div>
                  <dt>Tipos dentro</dt>
                  <dd>{childrenOf(list, viewed.id).map((x) => x.name).join(', ') || 'Ninguno'}</dd>
                </div>
              )}
            </dl>
            {viewed.description && <p className={styles.preLine}>{viewed.description}</p>}
            {!deletable(viewed) && (
              <p className={styles.muted}>
                {childrenOf(list, viewed.id).length ? 'Tiene tipos dentro: para borrarla, primero borra o mueve sus tipos.' : `Tiene ${viewed.count} producto${viewed.count === 1 ? '' : 's'}: para quitarla de la tienda apaga «Visible en la tienda».`}
              </p>
            )}
          </>
        )}
      </AdminDrawer>

      <AdminDrawer
        open={mode === 'editar' && Boolean(edit)}
        eyebrow={edit?.id ? (edit.parentId ? 'Editar tipo' : 'Editar categoría') : edit?.parentId ? `Nuevo tipo en ${editParent?.name ?? ''}` : 'Nueva categoría'}
        title={edit?.name.trim() || (edit?.id ? 'Categoría' : edit?.parentId ? 'Nuevo tipo' : 'Nueva categoría')}
        resetKey={`editar-${edit?.id ?? 'nueva'}-${edit?.parentId ?? ''}`}
        onClose={() => void closeDrawer()}
        headerActions={
          edit?.id && (
            <RowActions>
              <IconAction label="Ver en la tienda" icon={<IconEye size={18} />} href={categoryUrl(list, edit)} external />
              {deletable(edit) && <IconAction label={`Borrar ${edit.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void onDelete(edit)} />}
            </RowActions>
          )
        }
        footer={
          edit && (
            <>
              <Button variant="secondary" onClick={() => void closeDrawer()}>
                Cerrar
              </Button>
              <Button loading={busy} onClick={() => void onSave()}>
                {edit.id ? 'Guardar categoría' : 'Crear categoría'}
              </Button>
            </>
          )
        }
      >
        {edit && (
          <>
            <span className={styles.muted}>Así se verá el círculo en la tienda («¿Qué estás buscando?»). Usa una foto cuadrada; se recorta en círculo.</span>
            <div className={local.tilePreview} aria-hidden="true">
              <CategoryCirclePreview name={edit.name || 'Nombre'} imageUrl={image} />
            </div>
            {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
            <TextField
              label="Nombre"
              placeholder="Municiones"
              maxLength={60}
              value={edit.name}
              onChange={(e) => {
                const name = e.target.value;
                setEdit((d) => d && { ...d, name, slug: slugTouched ? d.slug : slugify(name) });
              }}
            />
            <SelectField
              label="Pertenece a"
              hint={
                editHasChildren
                  ? 'Tiene tipos dentro: solo puede ser categoría principal.'
                  : 'Principal = botón de la tienda. Tipo = subdivisión dentro de una principal (ej. Munición › Pellets).'
              }
              disabled={editHasChildren}
              value={edit.parentId ?? ''}
              onChange={(e) => setEdit((d) => d && { ...d, parentId: e.target.value || null })}
              options={[
                { value: '', label: 'Es una categoría principal' },
                ...rootsOf(list)
                  .filter((r) => r.id !== edit.id)
                  .map((r) => ({ value: r.id, label: `Tipo dentro de: ${r.name}` })),
              ]}
            />
            <TextField
              label="Dirección web"
              hint={`Se verá como /tienda/${editParent ? `${editParent.slug}/` : ''}${edit.slug || '…'} · minúsculas, números y guiones. No uses: ${RESERVED_SLUGS.join(', ')}.`}
              maxLength={60}
              value={edit.slug}
              onChange={(e) => { setSlugTouched(true); setEdit((d) => d && { ...d, slug: e.target.value.toLowerCase() }); }}
            />
            <TextareaField
              label="Descripción (opcional)"
              hint="Aparece arriba en la página de la categoría."
              rows={2}
              maxLength={300}
              value={edit.description}
              onChange={(e) => setEdit((d) => d && { ...d, description: e.target.value })}
            />
            <UploadDrop title={image ? 'Cambiar foto' : 'Subir foto (opcional)'} hint="JPG, PNG o WebP · hasta 5 MB. Sin foto se ve en negro con el nombre." accept={CATEGORY_IMAGE_ACCEPT} onFiles={pick} />
            {file && !imageFailed && <p className={styles.muted}>La foto se sube al guardar.</p>}
            {file && imageFailed && (
              <FormAlert inline>Esta foto todavía NO está guardada: es solo una vista previa. Pulsa «Guardar categoría» para reintentar.</FormAlert>
            )}
            <Switch label="Visible en la tienda" showLabel checked={edit.active} onChange={(active) => setEdit((d) => d && { ...d, active })} />
            {edit.id && !edit.parentId && (
              <Button variant="secondary" fullWidth iconStart={<IconPlus size={16} />} disabled={busy} onClick={() => open(emptyCategory(nextOrder(edit.id), edit.id), true)}>
                Agregar tipo dentro de «{edit.name}»
              </Button>
            )}
          </>
        )}
      </AdminDrawer>
    </>
  );
}
