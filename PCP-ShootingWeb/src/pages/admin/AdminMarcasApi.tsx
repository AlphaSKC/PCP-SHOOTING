import { useCallback, useEffect, useState } from 'react';
import { Button, Chip, ChipGroup, DataTable, EmptyState, FormAlert, ListPager, StatusBadge, Switch, TextField, type Column } from '@/components/ui';
import { IconChevronLeft, IconChevronRight, IconClose, IconEye, IconPencil, IconPlus } from '@/components/icons/icons';
import { AdminDrawer, IconAction, RowActions, UploadDrop } from '@/features/admin/ui';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { usePaged } from '@/lib/usePaged';
import {
  LOGO_ACCEPT,
  LOGO_MAX_BYTES,
  emptyBrand,
  isMissingEndpoint,
  listAdminBrands,
  removeBrandLogo,
  saveBrand,
  uploadBrandLogo,
  validateBrand,
  type BrandDraft,
} from '@/features/marcas/api';
import { ApiError } from '@/lib/api';
import styles from './AdminShared.module.css';
import own from './AdminMarcasApi.module.css';

type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) =>
  e instanceof ApiError ? (e.status === 409 ? 'Alguien más editó esta marca. Recargamos los datos: revisa y vuelve a guardar.' : e.message) : fallback;

/** Vista previa de la tarjeta tal como se ve en la portada. */
function BrandPreview({ name, tagline, logo }: { name: string; tagline: string; logo: string | null }) {
  return (
    <div className={own.preview}>
      {logo ? <img src={logo} alt={name || 'Logo'} className={own.previewLogo} /> : <span className={own.previewWord}>{name || 'Nombre de la marca'}</span>}
      {tagline && <span className={own.previewTag}>{tagline}</span>}
    </div>
  );
}

/** Marcas que nos acompañan (portada): lista, orden, activar, logo o solo texto. API F17. */
export function AdminMarcasApi() {
  const [brands, setBrands] = useState<BrandDraft[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'missing' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [edit, setEdit] = useState<BrandDraft | null>(null);
  const [file, setFile] = useState<{ file: File; preview: string; op: string; savedVersion?: string | null } | null>(null);
  const [msg, setMsg] = useState<Msg>(null);
  const [logoFailed, setLogoFailed] = useState(false);
  const [busy, setBusy] = useState(false);
  // Patrocinadores (carrusel de la portada) y marcas de los productos de la tienda viven en la misma lista (F24).
  const [view, setView] = useState<'patrocinadores' | 'productos' | 'todas'>('patrocinadores');
  /** Panel lateral: «ver» o «editar». Cerrado = lista a todo el ancho. */
  const [mode, setMode] = useState<'ver' | 'editar' | null>(null);
  const [viewId, setViewId] = useState<string | null>(null);
  const [baseline, setBaseline] = useState('');

  const load = useCallback(async () => {
    try {
      const list = await listAdminBrands();
      setBrands(list);
      setStatus('ready');
      return list;
    } catch (e) {
      if (isMissingEndpoint(e)) setStatus('missing');
      else {
        setLoadError(errorText(e, 'No pudimos cargar las marcas.'));
        setStatus('error');
      }
      return null;
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const previewUrl = file?.preview;
  useEffect(() => () => { if (previewUrl) URL.revokeObjectURL(previewUrl); }, [previewUrl]);

  function viewBrand(b: BrandDraft) {
    setViewId(b.id);
    setMsg(null);
    setMode('ver');
  }

  function open(b: BrandDraft) {
    setEdit(b);
    setBaseline(JSON.stringify(b));
    setFile(null);
    setLogoFailed(false);
    setMsg(null);
    setViewId(null);
    setMode('editar');
  }

  async function closeDrawer() {
    if (mode === 'editar' && edit && (JSON.stringify(edit) !== baseline || file)) {
      const ok = await confirmDialog({ title: '¿Descartar los cambios?', message: 'Hay cambios sin guardar en esta marca.', confirmLabel: 'Descartar', cancelLabel: 'Seguir editando', tone: 'danger' });
      if (!ok) return;
    }
    setMode(null);
    setViewId(null);
    setEdit(null);
    setFile(null);
    setMsg(null);
  }

  /** Las marcas no se borran (las usan los productos): se ocultan. */
  async function hide(b: BrandDraft) {
    const ok = await confirmDialog({
      title: `¿Ocultar «${b.name}»?`,
      message: 'Dejará de verse en la tienda y en la portada. Los productos conservan la marca y puedes volver a activarla.',
      confirmLabel: 'Ocultar',
      tone: 'danger',
    });
    if (!ok) return;
    try {
      const saved = await saveBrand({ ...b, active: false });
      toast.success(`«${b.name}» se ocultó.`);
      await load();
      if (edit?.id === b.id) {
        setEdit(saved);
        setBaseline(JSON.stringify(saved));
      }
    } catch (e) {
      toast.error(errorText(e, 'No pudimos ocultar la marca.'));
      if (e instanceof ApiError && e.status === 409) void load();
    }
  }

  function pick(files: File[]) {
    const f = files[0];
    if (!f) return;
    if (!LOGO_ACCEPT.split(',').includes(f.type)) return setMsg({ tone: 'error', text: 'El logo debe ser PNG, JPG o WebP.' });
    if (f.size > LOGO_MAX_BYTES) return setMsg({ tone: 'error', text: 'El logo pesa más de 2 MB.' });
    setMsg(null);
    setFile({ file: f, preview: URL.createObjectURL(f), op: crypto.randomUUID() });
    setLogoFailed(false);
  }

  async function onSave() {
    if (!edit) return;
    const problem = validateBrand(edit);
    if (problem) return setMsg({ tone: 'error', text: problem });
    setBusy(true);
    setMsg(null);
    try {
      const current = brands.find((b) => b.id === edit.id);
      const sameFields = current && current.version === edit.version
        && current.name === edit.name && current.tagline === edit.tagline && current.url === edit.url
        && current.active === edit.active && current.order === edit.order
        && current.slug === edit.slug && current.carousel === edit.carousel;
      let saved = sameFields ? { ...edit } : await saveBrand(edit);
      setEdit(saved);
      setBrands((list) => [...list.filter((b) => b.id !== saved.id), saved].sort((a, b) => a.order - b.order));
      if (file && saved.id) {
        const op = file.savedVersion && file.savedVersion !== saved.version ? crypto.randomUUID() : file.op;
        setFile({ ...file, op, savedVersion: saved.version });
        saved = { ...saved, logoUrl: await uploadBrandLogo(saved.id, file.file, op) };
        setFile(null);
        setLogoFailed(false);
      }
      const list = await load();
      const fresh = list?.find((b) => b.id === saved.id) ?? saved;
      setEdit(fresh);
      setBaseline(JSON.stringify(fresh));
      setMsg({ tone: 'success', text: saved.active ? 'Marca guardada. Ya aparece en la portada.' : 'Marca guardada (oculta en la portada).' });
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        const list = await load();
        const fresh = list?.find((b) => b.id === edit.id);
        if (fresh) setEdit(fresh);
        setFile((f) => f ? { ...f, op: crypto.randomUUID(), savedVersion: null } : null);
      }
      if (file) setLogoFailed(true);
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos guardar la marca.') });
    } finally {
      setBusy(false);
    }
  }

  async function onRemoveLogo() {
    if (!edit?.id) return;
    if (!(await confirmDialog({ title: '¿Quitar el logo?', message: 'La marca se mostrará solo con su nombre.', confirmLabel: 'Quitar logo', tone: 'danger' }))) return;
    setBusy(true);
    setMsg(null);
    try {
      await removeBrandLogo(edit.id);
      const list = await load();
      const fresh = list?.find((b) => b.id === edit.id);
      if (fresh) {
        setEdit(fresh);
        setBaseline(JSON.stringify(fresh));
      }
      setMsg({ tone: 'success', text: 'Logo quitado: se muestra el nombre.' });
    } catch (e) {
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos quitar el logo.') });
    } finally {
      setBusy(false);
    }
  }

  /** Mueve una marca una posición (intercambia `orden` con la vecina y guarda ambas). */
  async function move(list: BrandDraft[], index: number, dir: -1 | 1) {
    const a = list[index];
    const b = list[index + dir];
    if (!a || !b) return;
    setBusy(true);
    setMsg(null);
    try {
      await saveBrand({ ...a, order: b.order });
      await saveBrand({ ...b, order: a.order });
      await load();
    } catch (e) {
      await load();
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos cambiar el orden.') });
    } finally {
      setBusy(false);
    }
  }

  const taxonomyEarly = brands.some((b) => b.taxonomy);
  const shownList = !taxonomyEarly || view === 'todas' ? brands : brands.filter((b) => (view === 'patrocinadores' ? b.carousel : !b.carousel));
  const paged = usePaged(shownList, 10);

  if (status === 'missing') {
    return (
      <EmptyState
        title="Marcas: pendiente de API"
        description="El backend aún no guarda las marcas (solicitud F17 en el roadmap). Mientras tanto la portada muestra la lista fija del sitio. En cuanto Kevin publique los endpoints, aquí podrás agregar, ordenar, ocultar y subir el logo de cada marca."
      />
    );
  }
  if (status === 'error') return <EmptyState title="No pudimos cargar las marcas" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />;

  const nextOrder = brands.length ? Math.max(...brands.map((b) => b.order)) + 1 : 1;
  // F24: el backend ya devuelve `slug` (tienda por marcas).
  const taxonomy = brands.some((b) => b.taxonomy);
  const logo = file?.preview ?? edit?.logoUrl ?? null;
  const shown = shownList;
  const viewed = viewId ? (brands.find((b) => b.id === viewId) ?? null) : null;
  const cols: Column<BrandDraft>[] = [
    {
      key: 'name',
      header: 'Marca',
      primary: true,
      render: (b) => (
        <span className={own.rowMain}>
          <BrandPreview name={b.name} tagline="" logo={b.logoUrl} />
          <span className={styles.stack}>
            <strong>{b.name}</strong>
            <span>
              {b.logoUrl ? 'Con logo' : 'Solo texto'}
              {b.tagline ? ` · ${b.tagline}` : ''}
            </span>
          </span>
        </span>
      ),
    },
    { key: 'state', header: 'Estado', render: (b) => <StatusBadge status={b.active ? 'publicado' : 'pausado'} /> },
    {
      key: 'order',
      header: 'Orden',
      render: (b) => {
        const i = shown.findIndex((x) => x.id === b.id);
        return (
          <span className={own.order} onClick={(e) => e.stopPropagation()}>
            <Button variant="secondary" aria-label={`Subir ${b.name}`} disabled={busy || i === 0} onClick={() => void move(shown, i, -1)}>
              <IconChevronLeft size={16} className={own.up} />
            </Button>
            <Button variant="secondary" aria-label={`Bajar ${b.name}`} disabled={busy || i === shown.length - 1} onClick={() => void move(shown, i, 1)}>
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
      render: (b) => (
        <RowActions>
          <IconAction label={`Ver ${b.name}`} icon={<IconEye size={18} />} onClick={() => viewBrand(b)} />
          <IconAction label={`Editar ${b.name}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => open(b)} />
          {b.active && <IconAction label={`Ocultar ${b.name}`} tone="danger" icon={<IconClose size={18} />} onClick={() => void hide(b)} />}
        </RowActions>
      ),
    },
  ];

  return (
    <>
      <div className={styles.toolbar}>
        <div>
          {taxonomy && (
            <ChipGroup label="Ver">
              <Chip selected={view === 'patrocinadores'} onClick={() => setView('patrocinadores')}>
                Patrocinadores ({brands.filter((b) => b.carousel).length})
              </Chip>
              <Chip selected={view === 'productos'} onClick={() => setView('productos')}>
                Marcas de productos ({brands.filter((b) => !b.carousel).length})
              </Chip>
              <Chip selected={view === 'todas'} onClick={() => setView('todas')}>
                Todas ({brands.length})
              </Chip>
            </ChipGroup>
          )}
          <p className={styles.muted}>
            {taxonomy
              ? view === 'productos'
                ? 'Marcas de los productos de la tienda (botones de marca dentro de cada categoría). No salen en el carrusel de la portada. El importador de productos las crea solas.'
                : 'Patrocinadores = marcas con «Mostrar también en el carrusel de la portada», en este orden. Una marca puede ser patrocinador y también marca de productos.'
              : 'Aparecen en la portada, en este orden, dentro del carrusel. Cada marca puede llevar logo o solo su nombre.'}
          </p>
        </div>
            <Button iconStart={<IconPlus size={16} />} onClick={() => open({ ...emptyBrand(nextOrder, taxonomy), carousel: view !== 'productos' })}>
              {view === 'productos' ? 'Nueva marca de producto' : view === 'patrocinadores' && taxonomy ? 'Nuevo patrocinador' : 'Nueva marca'}
            </Button>
      </div>
      <div className={styles.tableCard}>
        <DataTable
          caption={taxonomy ? 'Patrocinadores y marcas' : 'Marcas que nos acompañan'}
          columns={cols}
          rows={paged.rows}
          rowKey={(b) => b.id ?? 'nueva'}
          onRowClick={viewBrand}
          selectedKey={mode ? (viewId ?? edit?.id ?? undefined) : undefined}
          empty={<p className={styles.empty}>{status === 'loading' ? 'Cargando marcas…' : brands.length === 0 ? 'Aún no hay marcas. Agrega la primera con «Nueva marca».' : 'No hay marcas en esta vista.'}</p>}
        />
        <div className={styles.pager}>
          <ListPager {...paged} onChange={paged.setPage} label="Páginas de marcas" />
        </div>
      </div>

      <AdminDrawer
        open={mode === 'ver' && Boolean(viewed)}
        eyebrow="Ver marca"
        title={viewed?.name ?? ''}
        resetKey={`ver-${viewId}`}
        onClose={() => void closeDrawer()}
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
              <StatusBadge status={viewed.active ? 'publicado' : 'pausado'} />
              {taxonomy && viewed.carousel && <StatusBadge tone="info">En el carrusel</StatusBadge>}
            </div>
            <span className={styles.muted}>Así se ve en la portada</span>
            <BrandPreview name={viewed.name} tagline={viewed.tagline} logo={viewed.logoUrl} />
            <dl className={styles.facts}>
              <div>
                <dt>Sitio de la marca</dt>
                <dd>{viewed.url ? <a href={viewed.url} target="_blank" rel="noreferrer">{viewed.url}</a> : 'Sin sitio'}</dd>
              </div>
              {taxonomy && (
                <div>
                  <dt>Dirección en la tienda</dt>
                  <dd>{viewed.slug || 'Se genera del nombre'}</dd>
                </div>
              )}
              <div>
                <dt>Orden</dt>
                <dd>{viewed.order}</dd>
              </div>
            </dl>
          </>
        )}
      </AdminDrawer>

      <AdminDrawer
        open={mode === 'editar' && Boolean(edit)}
        eyebrow={edit?.id ? 'Editar marca' : 'Nueva marca'}
        title={edit?.name.trim() || (edit?.id ? 'Marca' : 'Nueva marca')}
        resetKey={`editar-${edit?.id ?? 'nueva'}`}
        onClose={() => void closeDrawer()}
        footer={
          edit && (
            <>
              <Button variant="secondary" onClick={() => void closeDrawer()}>
                Cerrar
              </Button>
              <Button loading={busy} onClick={() => void onSave()}>
                {edit.id ? 'Guardar marca' : 'Agregar marca'}
              </Button>
            </>
          )
        }
      >
        {edit && (
          <>
            <span className={styles.muted}>Así se verá en la portada</span>
            <BrandPreview name={edit.name} tagline={edit.tagline} logo={logo} />
            {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
            <TextField label="Nombre de la marca" maxLength={80} value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} />
            <TextField label="Texto corto (opcional)" placeholder="Rifles PCP, proyectiles…" maxLength={60} value={edit.tagline} onChange={(e) => setEdit({ ...edit, tagline: e.target.value })} />
            <TextField label="Sitio de la marca (opcional)" placeholder="https://…" maxLength={2048} value={edit.url} onChange={(e) => setEdit({ ...edit, url: e.target.value })} />
            <UploadDrop
              title={logo ? 'Cambiar logo' : 'Subir logo (opcional)'}
              hint="PNG o WebP con fondo transparente, o JPG · hasta 2 MB. Sin logo se muestra el nombre."
              accept={LOGO_ACCEPT}
              onFiles={pick}
            />
            {file && !logoFailed && <p className={styles.muted}>El logo se sube al guardar.</p>}
            {file && logoFailed && (
              <FormAlert inline>Este logo todavía NO está guardado: es solo una vista previa. Pulsa «Guardar marca» para reintentar.</FormAlert>
            )}
            {edit.id && edit.logoUrl && !file && (
              <Button variant="text" disabled={busy} onClick={() => void onRemoveLogo()}>
                Quitar logo (mostrar solo el nombre)
              </Button>
            )}
            {taxonomy ? (
              <>
                <TextField
                  label="Dirección web en la tienda (opcional)"
                  hint={`Se verá como /tienda/municiones/${edit.slug || 'nombre-de-la-marca'}. Vacío = se genera del nombre.`}
                  maxLength={80}
                  value={edit.slug}
                  onChange={(e) => setEdit({ ...edit, slug: e.target.value.toLowerCase() })}
                />
                <Switch label="Activa (se ve en la tienda)" showLabel checked={edit.active} onChange={(active) => setEdit({ ...edit, active })} />
                <Switch label="Mostrar también en el carrusel de la portada" showLabel checked={edit.carousel} onChange={(carousel) => setEdit({ ...edit, carousel })} />
              </>
            ) : (
              <Switch label="Visible en la portada" showLabel checked={edit.active} onChange={(active) => setEdit({ ...edit, active })} />
            )}
          </>
        )}
      </AdminDrawer>
    </>
  );
}
