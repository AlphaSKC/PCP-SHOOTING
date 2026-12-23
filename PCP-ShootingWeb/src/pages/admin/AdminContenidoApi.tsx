import { useCallback, useEffect, useState } from 'react';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import { Button, ButtonLink, DataTable, EmptyState, FormAlert, ListPager, Photo, SelectField, StatusBadge, Switch, TextareaField, TextField, type BadgeTone, type Column } from '@/components/ui';
import { IconClose, IconEye, IconPencil, IconPlus } from '@/components/icons/icons';
import { Markdown } from '@/features/blog/Markdown';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { usePaged } from '@/lib/usePaged';
import {
  CATEGORY_OPTIONS,
  createBlogCategory,
  listBlogCategories,
  type BlogCategoryOption,
  clubDateTimeToIso,
  emptyPost,
  isoToClubInput,
  listAdminPosts,
  savePost,
  suggestSlug,
  validatePost,
  type PostDraft,
  type PostState,
  COVER_ACCEPT,
  COVER_MAX_BYTES,
  uploadPostCover,
} from '@/features/admin/blogApi';
import { when } from '@/features/admin/format';
import { AdminBody, AdminDrawer, IconAction, RowActions, SegmentedTabs, UploadDrop } from '@/features/admin/ui';
import { RichTextEditor } from '@/features/admin/RichTextEditor';
import { ApiError } from '@/lib/api';
import { AdminAvisosApi } from '@/features/avisos/AdminAvisosApi';
import { AdminMarcasApi } from './AdminMarcasApi';
import { AdminGaleria } from '@/features/galeria/AdminGaleria';
import { AdminTextos } from '@/features/contenido/AdminTextos';
import styles from './AdminShared.module.css';

type Tab = 'blog' | 'marcas' | 'galeria' | 'textos' | 'avisos';
type Msg = { tone: 'error' | 'success'; text: string } | null;
const STATE_TONE: Record<PostState, BadgeTone> = { Borrador: 'neutral', Programado: 'info', Publicado: 'success', Archivado: 'neutral' };
const errorText = (e: unknown, fallback: string) =>
  e instanceof ApiError ? (e.status === 409 && /versi/i.test(e.message) ? 'Alguien más editó este artículo. Recargamos los datos: revisa y vuelve a guardar.' : e.message) : fallback;


function BlogEditor() {
  const [posts, setPosts] = useState<PostDraft[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [post, setPost] = useState<PostDraft | null>(null);
  const [slugTouched, setSlugTouched] = useState(true);
  const [scheduleAt, setScheduleAt] = useState('');
  const [msg, setMsg] = useState<Msg>(null);
  const [saving, setSaving] = useState<PostState | null>(null);
  /** Panel lateral: «ver» (solo consulta) o «editar». Cerrado = lista a todo el ancho. */
  const [mode, setMode] = useState<'ver' | 'editar' | null>(null);
  const [viewId, setViewId] = useState<string | null>(null);
  const [baseline, setBaseline] = useState('');
  const paged = usePaged(posts, 10);
  // Portada en curso: se conserva archivo + operación para reintentar el mismo envío (F16).
  const [cover, setCover] = useState<{ file: File; preview: string; op: string } | null>(null);
  const [uploading, setUploading] = useState(false);
  const [coverMsg, setCoverMsg] = useState<Msg>(null);
  const coverPreview = cover?.preview;
  useEffect(() => () => { if (coverPreview) URL.revokeObjectURL(coverPreview); }, [coverPreview]);
  // F43: categorías administrables (propuesto). Sin la ruta, las 4 fijas y «Nueva categoría» avisa que está pendiente.
  const [categories, setCategories] = useState<{ supported: boolean; options: BlogCategoryOption[]; all: BlogCategoryOption[] }>({ supported: false, options: CATEGORY_OPTIONS.map((c) => ({ ...c, slug: c.value.toLowerCase() })), all: CATEGORY_OPTIONS.map((c) => ({ ...c, slug: c.value.toLowerCase() })) });
  const [newCat, setNewCat] = useState<string | null>(null);
  const [catBusy, setCatBusy] = useState(false);
  const [catMsg, setCatMsg] = useState<string | null>(null);
  useEffect(() => {
    listBlogCategories().then(setCategories, () => undefined);
  }, []);

  async function addCategory() {
    const name = (newCat ?? '').trim();
    if (!name) return setCatMsg('Escribe el nombre de la categoría.');
    if (categories.all.some((c) => c.label.replace(/ \(inactiva\)$/, '').toLowerCase() === name.toLowerCase())) return setCatMsg('Ya existe una categoría con ese nombre.');
    setCatBusy(true);
    setCatMsg(null);
    try {
      const created = await createBlogCategory(name);
      setCategories((c) => ({ supported: true, options: [...c.options, created], all: [...c.all, created] }));
      setPost((p) => p && { ...p, category: created.value });
      setNewCat(null);
      toast.success(`Categoría «${created.label}» creada.`);
    } catch (e) {
      setCatMsg(
        e instanceof ApiError && e.missingRoute
          ? 'Crear categorías todavía no está disponible. Por ahora usa Guías, Técnica, Eventos o Club.'
          : errorText(e, 'No pudimos crear la categoría.'),
      );
    } finally {
      setCatBusy(false);
    }
  }

  const load = useCallback(async () => {
    try {
      const list = await listAdminPosts();
      setPosts(list);
      setStatus('ready');
      return list;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar el blog.'));
      setStatus('error');
      return null;
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  function view(p: PostDraft) {
    setViewId(p.id);
    setMsg(null);
    setMode('ver');
  }

  async function closeDrawer() {
    if (mode === 'editar' && post && (JSON.stringify(post) !== baseline || cover)) {
      const ok = await confirmDialog({ title: '¿Descartar los cambios?', message: 'Hay cambios sin guardar en este artículo.', confirmLabel: 'Descartar', cancelLabel: 'Seguir editando', tone: 'danger' });
      if (!ok) return;
    }
    setMode(null);
    setViewId(null);
    setPost(null);
    setMsg(null);
    setCover(null);
    setCoverMsg(null);
  }

  /** La API no borra artículos: archivar los quita del blog. */
  async function archive(p: PostDraft) {
    const ok = await confirmDialog({
      title: `¿Archivar «${p.title}»?`,
      message: 'Dejará de verse en el blog. No se borra: puedes volver a publicarlo después.',
      confirmLabel: 'Archivar',
      tone: 'danger',
    });
    if (!ok) return;
    try {
      const saved = await savePost(p, 'Archivado', null);
      toast.success(`«${p.title}» se archivó.`);
      await load();
      if (post?.id === p.id) {
        setPost(saved);
        setBaseline(JSON.stringify(saved));
      }
    } catch (e) {
      toast.error(errorText(e, 'No pudimos archivar el artículo.'));
      if (e instanceof ApiError && e.status === 409) void load();
    }
  }

  function open(p: PostDraft, isNew = false) {
    setPost(p);
    setBaseline(JSON.stringify(p));
    setViewId(null);
    setMode('editar');
    setSlugTouched(!isNew);
    setScheduleAt(p.state === 'Programado' && p.publishAt ? isoToClubInput(p.publishAt) : '');
    setMsg(null);
    setCover(null);
    setCoverMsg(null);
  }

  async function save(state: PostState) {
    if (!post) return;
    if (uploading) return setMsg({ tone: 'error', text: 'Espera a que termine de subir la portada y vuelve a guardar.' });
    const problem = validatePost(post);
    if (problem) return setMsg({ tone: 'error', text: problem });
    let publishAt: string | null = null;
    if (state === 'Programado') {
      if (!scheduleAt) return setMsg({ tone: 'error', text: 'Elige la fecha y hora de publicación.' });
      publishAt = clubDateTimeToIso(scheduleAt);
      if (new Date(publishAt).getTime() <= Date.now()) return setMsg({ tone: 'error', text: 'La fecha programada debe ser futura.' });
    }
    setSaving(state);
    setMsg(null);
    try {
      const saved = await savePost(post, state, publishAt);
      await load();
      setPost(saved);
      setBaseline(JSON.stringify(saved));
      setSlugTouched(true);
      setMsg({
        tone: 'success',
        text:
          state === 'Publicado'
            ? 'Artículo publicado. Ya se ve en el blog.'
            : state === 'Programado'
              ? `Programado para el ${when(publishAt!)}.`
              : state === 'Archivado'
                ? 'Artículo archivado.'
                : 'Borrador guardado (no se ve en el sitio).',
      });
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        const list = await load();
        const fresh = list?.find((p) => p.id === post.id);
        if (fresh) setPost(fresh);
        return setMsg({ tone: 'error', text: 'El artículo se actualizó mientras editabas (por ejemplo, al subir la portada). Cargamos la versión actual: revisa y vuelve a guardar.' });
      }
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos guardar el artículo.') });
    } finally {
      setSaving(null);
    }
  }

  function pickCover(files: File[]) {
    if (saving) return setCoverMsg({ tone: 'error', text: 'Espera a que termine de guardar el artículo y vuelve a elegir la imagen.' });
    const f = files[0];
    if (!f) return;
    if (!COVER_ACCEPT.split(',').includes(f.type)) return setCoverMsg({ tone: 'error', text: 'La portada debe ser JPG, PNG o WebP.' });
    if (f.size > COVER_MAX_BYTES) return setCoverMsg({ tone: 'error', text: 'La imagen pesa más de 5 MB.' });
    const next = { file: f, preview: URL.createObjectURL(f), op: crypto.randomUUID() };
    setCover(next);
    void uploadCover(next);
  }

  async function uploadCover(c: { file: File; preview: string; op: string }) {
    if (!post?.id) return;
    const id = post.id;
    setUploading(true);
    setCoverMsg(null);
    try {
      const r = await uploadPostCover(id, c.file, c.op);
      // Solo cambian portada y versión: se conservan los cambios sin guardar del editor.
      setPost((p) => (p && p.id === id ? { ...p, imageUrl: r.imageUrl, version: r.version } : p));
      setBaseline((b) => (b ? JSON.stringify({ ...JSON.parse(b), imageUrl: r.imageUrl, version: r.version }) : b));
      setPosts((list) => list.map((p) => (p.id === id ? { ...p, imageUrl: r.imageUrl, version: r.version } : p)));
      setCover(null);
      setCoverMsg({ tone: 'success', text: 'Portada subida. Ya está guardada en el artículo.' });
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        const list = await load();
        const fresh = list?.find((p) => p.id === id);
        if (fresh) setPost(fresh);
        setCover(null);
        setCoverMsg({ tone: 'error', text: 'El artículo cambió mientras subías la portada. Recargamos los datos: vuelve a elegir la imagen.' });
      } else if (e instanceof ApiError && e.status === 503) {
        setCoverMsg({ tone: 'error', text: 'Subir imágenes todavía no está activo en el servidor (falta configurar el almacenamiento). Mientras tanto puedes pegar una URL https.' });
      } else {
        setCoverMsg({ tone: 'error', text: errorText(e, 'No pudimos subir la portada.') });
      }
    } finally {
      setUploading(false);
    }
  }

  if (status === 'error') return <EmptyState title="No pudimos cargar el blog" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />;

  const isPublic = post?.state === 'Publicado';
  const viewed = viewId ? (posts.find((p) => p.id === viewId) ?? null) : null;
  const categoryOf = (p: PostDraft) => categories.all.find((c) => c.value === p.category)?.label ?? CATEGORY_OPTIONS.find((c) => c.value === p.category)?.label ?? 'Sin categoría';
  const cols: Column<PostDraft>[] = [
    {
      key: 'title',
      header: 'Artículo',
      primary: true,
      render: (p) => (
        <span className={styles.prodCell}>
          <span className={styles.thumb}>
            <Photo src={p.imageUrl || undefined} alt={p.title} />
          </span>
          <span className={styles.stack}>
            <strong className={styles.wrapAny}>{p.title}</strong>
            <span>{categoryOf(p)}</span>
          </span>
        </span>
      ),
    },
    { key: 'date', header: 'Publicación', render: (p) => (p.publishAt ? when(p.publishAt) : 'Sin publicar') },
    { key: 'state', header: 'Estado', render: (p) => <StatusBadge tone={STATE_TONE[p.state]}>{p.state}{p.featured ? ' · Destacado' : ''}</StatusBadge> },
    {
      key: 'actions',
      header: 'Acciones',
      align: 'end',
      render: (p) => (
        <RowActions>
          <IconAction label={`Ver ${p.title}`} icon={<IconEye size={18} />} onClick={() => view(p)} />
          <IconAction label={`Editar ${p.title}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => open(p)} />
          {p.state !== 'Archivado' && <IconAction label={`Archivar ${p.title}`} tone="danger" icon={<IconClose size={18} />} onClick={() => void archive(p)} />}
        </RowActions>
      ),
    },
  ];
  return (
    <>
      <div className={styles.toolbar}>
        <span className={styles.muted}>{posts.length} {posts.length === 1 ? 'artículo' : 'artículos'}</span>
        <Button iconStart={<IconPlus size={16} />} onClick={() => {
          const draft = emptyPost();
          // Con F43 la categoría es un id: por defecto «Club» si existe, si no la primera.
          if (categories.supported && categories.options.length) draft.category = (categories.options.find((c) => c.slug === 'club') ?? categories.options[0]!).value;
          setNewCat(null);
          setCatMsg(null);
          open(draft, true);
        }}>
          Nuevo artículo
        </Button>
      </div>
      <div className={styles.tableCard}>
        <DataTable
          caption="Artículos del blog"
          columns={cols}
          rows={paged.rows}
          rowKey={(p) => p.id ?? 'nuevo'}
          onRowClick={view}
          selectedKey={mode ? (viewId ?? post?.id ?? undefined) : undefined}
          empty={<p className={styles.empty}>{status === 'loading' ? 'Cargando artículos…' : 'Aún no hay artículos. Crea el primero con «Nuevo artículo».'}</p>}
        />
        <div className={styles.pager}>
          <ListPager {...paged} onChange={paged.setPage} label="Páginas del blog" />
        </div>
      </div>

      <AdminDrawer
        open={mode === 'ver' && Boolean(viewed)}
        eyebrow="Ver artículo"
        title={viewed?.title ?? ''}
        resetKey={`ver-${viewId}`}
        onClose={() => void closeDrawer()}
        headerActions={
          viewed?.state === 'Publicado' && (
            <RowActions>
              <IconAction label="Ver en el sitio" icon={<IconEye size={18} />} href={`/blog/${viewed.slug}`} external />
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
              <StatusBadge tone={STATE_TONE[viewed.state]}>{viewed.state}</StatusBadge>
              {viewed.featured && <StatusBadge tone="info">Destacado</StatusBadge>}
            </div>
            {viewed.imageUrl && (
              <div className={styles.photos}>
                <div className={styles.photo}>
                  <Photo src={viewed.imageUrl} alt={viewed.title} />
                </div>
              </div>
            )}
            <dl className={styles.facts}>
              <div>
                <dt>Categoría</dt>
                <dd>{categoryOf(viewed)}</dd>
              </div>
              <div>
                <dt>Publicación</dt>
                <dd>{viewed.publishAt ? when(viewed.publishAt) : 'Sin publicar'}</dd>
              </div>
              <div>
                <dt>Dirección</dt>
                <dd>/blog/{viewed.slug}</dd>
              </div>
            </dl>
            {viewed.summary && <p className={styles.preLine}>{viewed.summary}</p>}
            <div className={styles.subsection}>
              <h3 className={styles.subTitle}>Contenido</h3>
              {viewed.markdown ? <Markdown className={styles.md}>{viewed.markdown}</Markdown> : <p className={styles.muted}>Sin contenido.</p>}
            </div>
          </>
        )}
      </AdminDrawer>

      <AdminDrawer
        open={mode === 'editar' && Boolean(post)}
        eyebrow={post?.id ? 'Editar artículo' : 'Nuevo artículo'}
        title={post?.title.trim() || (post?.id ? 'Artículo' : 'Nuevo artículo')}
        resetKey={`editar-${post?.id ?? 'nuevo'}`}
        onClose={() => void closeDrawer()}
        headerActions={
          post?.id && (
            <RowActions>
              {isPublic && <IconAction label="Ver en el sitio" icon={<IconEye size={18} />} href={`/blog/${post.slug}`} external />}
              {post.state !== 'Archivado' && <IconAction label="Archivar artículo" tone="danger" icon={<IconClose size={18} />} onClick={() => void archive(post)} />}
            </RowActions>
          )
        }
        footer={
          post && (
            <>
              <Button variant="secondary" loading={saving === 'Borrador'} disabled={saving !== null || uploading} onClick={() => void save('Borrador')}>
                {isPublic ? 'Despublicar' : 'Guardar borrador'}
              </Button>
              {scheduleAt ? (
                <Button loading={saving === 'Programado'} disabled={saving !== null || uploading} onClick={() => void save('Programado')}>
                  Programar
                </Button>
              ) : (
                <Button loading={saving === 'Publicado'} disabled={saving !== null || uploading} onClick={() => void save('Publicado')}>
                  {isPublic ? 'Guardar cambios' : 'Publicar ahora'}
                </Button>
              )}
            </>
          )
        }
      >
        {post && (
          <>
            {post.id && (
              <div className={styles.drawerHeadRow}>
                <StatusBadge tone={STATE_TONE[post.state]}>{post.state}</StatusBadge>
              </div>
            )}
            {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
            <TextField
              label="Título"
              maxLength={200}
              value={post.title}
              onChange={(e) => {
                const title = e.target.value;
                setPost((p) => p && { ...p, title, slug: slugTouched ? p.slug : suggestSlug(title) });
              }}
            />
            <TextField
              label="Dirección (slug)"
              hint={`Se verá en /blog/${post.slug || 'mi-articulo'}. Cambiarla rompe enlaces ya compartidos.`}
              maxLength={160}
              value={post.slug}
              onChange={(e) => { setSlugTouched(true); setPost((p) => p && { ...p, slug: e.target.value.toLowerCase() }); }}
            />
            <TextareaField label="Resumen" hint="Aparece en la lista del blog." rows={2} maxLength={600} value={post.summary} onChange={(e) => setPost((p) => p && { ...p, summary: e.target.value })} />
            <div className={styles.categoryField}>
              <SelectField
                label="Categoría"
                value={post.category}
                onChange={(e) => setPost((p) => p && { ...p, category: e.target.value })}
                options={categories.options.some((c) => c.value === post.category) ? categories.options : [...categories.options, { value: post.category, label: categoryOf(post), slug: '' }]}
              />
              {newCat === null ? (
                <Button variant="secondary" iconStart={<IconPlus size={16} />} onClick={() => { setNewCat(''); setCatMsg(null); }}>
                  Nueva categoría
                </Button>
              ) : (
                <div className={styles.newCategory}>
                  <TextField
                    label="Nombre de la nueva categoría"
                    placeholder="Ej. Torneos"
                    maxLength={60}
                    value={newCat}
                    autoFocus
                    onChange={(e) => setNewCat(e.target.value)}
                    onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); void addCategory(); } }}
                  />
                  <div className={styles.newCategoryActions}>
                    <Button loading={catBusy} onClick={() => void addCategory()}>Crear categoría</Button>
                    <Button variant="text" disabled={catBusy} onClick={() => { setNewCat(null); setCatMsg(null); }}>Cancelar</Button>
                  </div>
                </div>
              )}
              {catMsg && <FormAlert inline>{catMsg}</FormAlert>}
            </div>

            <div className={styles.subsection}>
              <h3 className={styles.subTitle}>Portada</h3>
              {(cover || post.imageUrl.startsWith('https://')) && (
                <div className={styles.photos}>
                  <div className={styles.photo}><Photo src={cover?.preview ?? post.imageUrl} alt="Portada" /></div>
                </div>
              )}
              {coverMsg && <FormAlert tone={coverMsg.tone}>{coverMsg.text}</FormAlert>}
              {post.id ? (
                <>
                  <UploadDrop
                    title={uploading ? 'Subiendo portada…' : post.imageUrl ? 'Cambiar portada' : 'Subir portada'}
                    hint="JPG, PNG o WebP · hasta 5 MB. Se guarda al instante, sin publicar el artículo."
                    accept={COVER_ACCEPT}
                    onFiles={pickCover}
                  />
                  {cover && !uploading && coverMsg?.tone === 'error' && (
                    <>
                      <FormAlert inline>Esta portada todavía NO está guardada: es solo una vista previa. Pulsa «Reintentar subida».</FormAlert>
                      <Button variant="secondary" onClick={() => void uploadCover(cover)}>Reintentar subida</Button>
                    </>
                  )}
                </>
              ) : (
                <p className={styles.muted}>Guarda el artículo (borrador está bien) para poder subir una imagen de portada.</p>
              )}
              <TextField label="O pega una URL https" placeholder="https://…" maxLength={2048} value={post.imageUrl} onChange={(e) => setPost((p) => p && { ...p, imageUrl: e.target.value })} />
              {post.imageUrl && (
                <Button variant="text" disabled={uploading} onClick={() => { setPost((p) => p && { ...p, imageUrl: '' }); setCoverMsg({ tone: 'success', text: 'Portada quitada. Guarda el artículo para aplicar el cambio.' }); }}>
                  Quitar portada
                </Button>
              )}
            </div>
            <Switch label="Destacado (arriba del blog)" showLabel checked={post.featured} onChange={(featured) => setPost((p) => p && { ...p, featured })} />

            <RichTextEditor
              label="Contenido del artículo"
              placeholder="Escribe el artículo. Usa la barra para títulos, negritas, listas y enlaces."
              minHeight={320}
              maxLength={100000}
              value={post.markdown}
              onChange={(markdown) => setPost((p) => p && { ...p, markdown })}
            />

            <TextField
              label="Programar publicación (hora del club)"
              hint="Opcional. Déjalo vacío para publicar ahora."
              type="datetime-local"
              value={scheduleAt}
              onChange={(e) => setScheduleAt(e.target.value)}
            />
          </>
        )}
      </AdminDrawer>
    </>
  );
}

/** Contenido con la API: blog, marcas, galería, textos y avisos del sitio. */
export default function AdminContenidoApi() {
  const [tab, setTab] = useState<Tab>('blog');
  return (
    <>
      <title>Contenido · Panel PCP</title>
      <AdminPageHeader title="Contenido" subtitle="Blog, marcas, galería, textos y avisos del sitio" actions={<ButtonLink to="/galeria" variant="secondary">Ver galería</ButtonLink>} />
      <AdminBody>
        <SegmentedTabs
          label="Tipo de contenido"
          value={tab}
          onChange={setTab}
          options={[
            { value: 'blog', label: 'Blog' },
            { value: 'marcas', label: 'Marcas' },
            { value: 'galeria', label: 'Galería' },
            { value: 'textos', label: 'Textos' },
            { value: 'avisos', label: 'Avisos' },
          ]}
        />
        {tab === 'blog' ? <BlogEditor /> : tab === 'marcas' ? <AdminMarcasApi /> : tab === 'galeria' ? <AdminGaleria /> : tab === 'textos' ? <AdminTextos /> : <AdminAvisosApi />}
      </AdminBody>
    </>
  );
}
