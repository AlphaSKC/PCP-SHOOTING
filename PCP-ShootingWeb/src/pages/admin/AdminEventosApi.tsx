import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import { Button, Chip, ChipGroup, DataTable, EmptyState, FormAlert, ListPager, Photo, StatusBadge, TextareaField, TextField, type BadgeTone, type Column } from '@/components/ui';
import { IconClose, IconEye, IconPencil, IconPlus, IconUsers } from '@/components/icons/icons';
import { useAuth } from '@/features/auth/AuthProvider';
import { AdminEventSales } from '@/features/eventos/AdminEventSales';
import { Markdown } from '@/features/blog/Markdown';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { usePaged } from '@/lib/usePaged';
import { when } from '@/features/admin/format';
import { AdminBody, AdminDrawer, DemoNote, IconAction, RowActions, UploadDrop } from '@/features/admin/ui';
import { RichTextEditor } from '@/features/admin/RichTextEditor';
import {
  EVENT_IMAGE_ACCEPT,
  EVENT_IMAGE_MAX_BYTES,
  LIMITS,
  emptyEvent,
  eventWhen,
  fromClubInput,
  listAdminEvents,
  listPublicEvents,
  saveEvent,
  suggestSlug,
  uploadEventImage,
  validateEvent,
  type EventDraft,
  type EventState,
} from '@/features/eventos/eventosApi';
import { ApiError } from '@/lib/api';
import styles from './AdminShared.module.css';

type Msg = { tone: 'error' | 'success'; text: string } | null;
type Filter = 'todos' | 'proximos' | 'pasados' | EventState;
const STATE_TONE: Record<EventState, BadgeTone> = { Borrador: 'neutral', Publicado: 'success', Archivado: 'danger' };
const FILTERS: { id: Filter; label: string }[] = [
  { id: 'todos', label: 'Todos' },
  { id: 'proximos', label: 'Próximos' },
  { id: 'pasados', label: 'Pasados' },
  { id: 'Publicado', label: 'Publicados' },
  { id: 'Borrador', label: 'Borradores' },
  { id: 'Archivado', label: 'Archivados' },
];

const errorText = (e: unknown, fallback: string) =>
  e instanceof ApiError
    ? e.status === 409
      ? 'No se guardó: la dirección (slug) ya la usa otro evento, o alguien más editó este evento. Recargamos los datos: revisa y vuelve a guardar.'
      : e.message
    : fallback;

const MISSING_UPLOAD = 'Subir archivos de eventos aún no está en la API (pendiente, ya se le pidió a Kevin). Mientras tanto pega el enlace https de la imagen.';

const isPast = (d: EventDraft) => !!d.endUtc && new Date(d.endUtc).getTime() <= Date.now();

/** Eventos informativos (docs/EVENTOS.md). Solo Administrador. Sin inscripciones, cupo ni precio (OQ-04). */
export default function AdminEventosApi() {
  // Recepción (15 dic, Eventos V1): solo próximos publicados, inscritos y asistencia; el Administrador hace todo.
  const { user } = useAuth();
  const isAdmin = user?.role === 'admin';
  const [events, setEvents] = useState<EventDraft[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [filter, setFilter] = useState<Filter>('todos');
  const [q, setQ] = useState('');
  const [ev, setEv] = useState<EventDraft | null>(null);
  const [slugTouched, setSlugTouched] = useState(true);
  const [msg, setMsg] = useState<Msg>(null);
  const [saving, setSaving] = useState<EventState | null>(null);
  /** Panel lateral: «ver» (solo consulta) o «editar». Cerrado = lista a todo el ancho. */
  const [mode, setMode] = useState<'ver' | 'editar' | 'venta' | null>(null);
  const [salesId, setSalesId] = useState<string | null>(null);
  const [viewId, setViewId] = useState<string | null>(null);
  const [baseline, setBaseline] = useState('');
  /** Imagen elegida como archivo: en un evento nuevo se sube justo después de crearlo. */
  const [imgFile, setImgFile] = useState<{ file: File; preview: string; op: string } | null>(null);
  const [imgNote, setImgNote] = useState<string | null>(null);
  const [uploading, setUploading] = useState(false);
  const uploadMissing = useRef(false);

  const load = useCallback(async () => {
    try {
      // La lista administrativa es solo de Administrador; Recepción usa los próximos publicados.
      const list = isAdmin
        ? await listAdminEvents()
        : (await listPublicEvents(true)).map(
            (e): EventDraft => ({ id: e.id, version: null, slug: e.slug, title: e.title, summary: e.summary, markdown: '', location: e.location ?? '', imageUrl: e.imageUrl ?? '', start: '', end: '', state: 'Publicado', updatedUtc: null, startUtc: e.startUtc, endUtc: e.endUtc }),
          );
      setEvents(list);
      setStatus('ready');
      return list;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar los eventos.'));
      setStatus('error');
      return null;
    }
  }, [isAdmin]);
  useEffect(() => void load(), [load]);

  const visible = useMemo(() => {
    const t = q.trim().toLowerCase();
    return events.filter((e) => {
      const byFilter =
        filter === 'todos' ? true : filter === 'proximos' ? !isPast(e) : filter === 'pasados' ? isPast(e) : e.state === filter;
      return byFilter && (!t || `${e.title} ${e.summary}`.toLowerCase().includes(t));
    });
  }, [events, filter, q]);
  const paged = usePaged(visible, 10);
  useEffect(() => {
    paged.setPage(1);
    // Solo al cambiar filtro o búsqueda.
  }, [filter, q]);

  function openSales(e: EventDraft) {
    setSalesId(e.id);
    setViewId(null);
    setMsg(null);
    setMode('venta');
  }

  function view(e: EventDraft) {
    setViewId(e.id);
    setMsg(null);
    setMode('ver');
  }

  function open(e: EventDraft, isNew = false) {
    setEv(e);
    setBaseline(JSON.stringify(e));
    setSlugTouched(!isNew);
    setMsg(null);
    setViewId(null);
    setImgFile(null);
    setImgNote(uploadMissing.current ? MISSING_UPLOAD : null);
    setMode('editar');
  }

  async function closeDrawer() {
    if (mode === 'editar' && ev && JSON.stringify(ev) !== baseline) {
      const ok = await confirmDialog({ title: '¿Descartar los cambios?', message: 'Hay cambios sin guardar en este evento.', confirmLabel: 'Descartar', cancelLabel: 'Seguir editando', tone: 'danger' });
      if (!ok) return;
    }
    setMode(null);
    setViewId(null);
    setEv(null);
    setMsg(null);
    setImgFile(null);
  }

  /** Sube el archivo al evento `id`. Devuelve la nueva imagen/versión, o null si no se pudo (con aviso en pantalla). */
  // Libera la vista previa local de la imagen anterior.
  useEffect(() => {
    const url = imgFile?.preview;
    return () => {
      if (url) URL.revokeObjectURL(url);
    };
  }, [imgFile]);

  async function sendImage(id: string, f: { file: File; op: string }) {
    setUploading(true);
    try {
      const r = await uploadEventImage(id, f.file, f.op);
      setImgFile(null);
      setImgNote(null);
      return r;
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) {
        uploadMissing.current = true;
        setImgNote(MISSING_UPLOAD);
      } else if (e instanceof ApiError && e.status === 503) {
        setImgNote('Subir imágenes todavía no está activo en el servidor (falta configurar el almacenamiento). Mientras tanto pega un enlace https.');
      } else {
        setImgNote(errorText(e, 'No pudimos subir la imagen.'));
      }
      return null;
    } finally {
      setUploading(false);
    }
  }

  function pickImage(files: File[]) {
    const f = files[0];
    if (!f || !ev) return;
    if (!EVENT_IMAGE_ACCEPT.split(',').includes(f.type)) return setImgNote('La imagen debe ser JPG, PNG o WebP.');
    if (f.size > EVENT_IMAGE_MAX_BYTES) return setImgNote('La imagen pesa más de 5 MB.');
    const next = { file: f, preview: URL.createObjectURL(f), op: crypto.randomUUID() };
    setImgFile(next);
    setImgNote(null);
    if (!ev.id) return; // evento nuevo: se sube al guardar
    const id = ev.id;
    void sendImage(id, next).then((r) => {
      if (!r) return;
      // Solo cambian imagen y versión: se conservan los demás cambios sin guardar.
      setEv((x) => (x && x.id === id ? { ...x, imageUrl: r.imageUrl, version: r.version } : x));
      setBaseline((b) => (b ? JSON.stringify({ ...JSON.parse(b), imageUrl: r.imageUrl, version: r.version }) : b));
      setEvents((list) => list.map((x) => (x.id === id ? { ...x, imageUrl: r.imageUrl, version: r.version } : x)));
      toast.success('Imagen subida. Ya está guardada en el evento.');
    });
  }

  /** La API no borra eventos: archivar los quita del sitio (no se borra ni cancela nada). */
  async function archive(e: EventDraft) {
    const ok = await confirmDialog({
      title: `¿Archivar «${e.title}»?`,
      message: 'Dejará de verse en el sitio. No se borra: puedes volver a publicarlo después.',
      confirmLabel: 'Archivar',
      tone: 'danger',
    });
    if (!ok) return;
    try {
      const saved = await saveEvent(e, 'Archivado');
      toast.success(`«${e.title}» se archivó.`);
      await load();
      if (ev?.id === e.id) {
        setEv(saved);
        setBaseline(JSON.stringify(saved));
      }
    } catch (err) {
      toast.error(errorText(err, 'No pudimos archivar el evento.'));
      if (err instanceof ApiError && err.status === 409) void load();
    }
  }

  async function save(state: EventState) {
    if (!ev) return;
    const problem = validateEvent(ev);
    if (problem) return toast.error(problem);
    setSaving(state);
    setMsg(null);
    try {
      const saved = await saveEvent(ev, state);
      // Imagen elegida como archivo que sigue sin subir (evento nuevo o un intento fallido): se sube ya con su id.
      const pending = imgFile ? await sendImage(saved.id!, imgFile) : null;
      await load();
      const done = state === 'Publicado' ? 'Evento publicado. Ya se ve en /eventos.' : 'Borrador guardado (no se ve en el sitio).';
      if (imgFile && !pending) {
        // El evento sí se guardó; la imagen no. Se queda abierto para pegar un enlace.
        const fresh = { ...saved };
        setEv(fresh);
        setBaseline(JSON.stringify(fresh));
        setSlugTouched(true);
        toast.success(`${done} La imagen no se subió: revisa el aviso en el formulario.`);
        return;
      }
      toast.success(done);
      setMode(null);
      setEv(null);
      setImgFile(null);
    } catch (e) {
      if (e instanceof ApiError && e.status === 409 && ev.id) {
        const list = await load();
        const fresh = list?.find((x) => x.id === ev.id);
        if (fresh) setEv(fresh);
      }
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos guardar el evento.') });
    } finally {
      setSaving(null);
    }
  }

  const isPublic = ev?.state === 'Publicado';
  const viewed = viewId ? (events.find((e) => e.id === viewId) ?? null) : null;
  const salesEvent = salesId ? (events.find((e) => e.id === salesId) ?? null) : null;

  const cols: Column<EventDraft>[] = [
    {
      key: 'title',
      header: 'Evento',
      primary: true,
      render: (e) => (
        <span className={styles.prodCell}>
          <span className={styles.thumb}>
            <Photo src={e.imageUrl || undefined} alt={e.title} />
          </span>
          <span className={styles.stack}>
            <strong className={styles.wrapAny}>{e.title}</strong>
            <span>/eventos/{e.slug}</span>
          </span>
        </span>
      ),
    },
    { key: 'when', header: 'Fecha', render: (e) => (e.startUtc && e.endUtc ? `${eventWhen(e.startUtc, e.endUtc)}${isPast(e) ? ' · Finalizado' : ''}` : '—') },
    { key: 'state', header: 'Estado', render: (e) => <StatusBadge tone={STATE_TONE[e.state]}>{e.state}</StatusBadge> },
    {
      key: 'actions',
      header: 'Acciones',
      align: 'end',
      render: (e) => (
        <RowActions>
          {isAdmin && <IconAction label={`Ver ${e.title}`} icon={<IconEye size={18} />} onClick={() => view(e)} />}
          <IconAction label={`Venta e inscritos de ${e.title}`} icon={<IconUsers size={18} />} onClick={() => openSales(e)} />
          {isAdmin && <IconAction label={`Editar ${e.title}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => open(e)} />}
          {isAdmin && e.state !== 'Archivado' && <IconAction label={`Archivar ${e.title}`} tone="danger" icon={<IconClose size={18} />} onClick={() => void archive(e)} />}
        </RowActions>
      ),
    },
  ];

  return (
    <>
      <title>Eventos · Panel PCP</title>
      <AdminPageHeader
        title="Eventos"
        subtitle={isAdmin ? 'Torneos, clínicas y eventos del club: ficha, venta e inscritos' : 'Próximos eventos: inscritos y asistencia'}
        actions={
          isAdmin && (
            <Button iconStart={<IconPlus size={16} />} onClick={() => open(emptyEvent(), true)}>
              Nuevo evento
            </Button>
          )
        }
      />
      <AdminBody>
        <DemoNote>
          Un evento es informativo hasta que le configuras la venta (ícono de personas → «Configurar venta»): precio, cupo, edades, máximo por inscripción, minutos para pagar y líneas que ocupa. Sin reembolsos ni cancelación del comprador; la asistencia con QR no es la admisión de tiro.
        </DemoNote>
        {status === 'error' ? (
          <EmptyState title="No pudimos cargar los eventos" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />
        ) : (
          <>
                <div className={styles.toolbar}>
                  <ChipGroup label="Filtrar eventos">
                    {FILTERS.map((f) => (
                      <Chip key={f.id} selected={filter === f.id} onClick={() => setFilter(f.id)}>
                        {f.label}
                      </Chip>
                    ))}
                  </ChipGroup>
                  <TextField label="Buscar" placeholder="Título o resumen" value={q} onChange={(e) => setQ(e.target.value)} className={styles.search} />
                </div>
            <div className={styles.tableCard}>
              <DataTable
                caption="Eventos"
                columns={cols}
                rows={paged.rows}
                rowKey={(e) => e.id ?? 'nuevo'}
                onRowClick={isAdmin ? view : openSales}
                selectedKey={mode ? (salesId ?? viewId ?? ev?.id ?? undefined) : undefined}
                empty={
                  <p className={styles.empty}>
                    {status === 'loading' ? 'Cargando eventos…' : events.length === 0 ? 'Aún no hay eventos. Crea el primero con «Nuevo evento».' : 'No hay eventos con este filtro.'}
                  </p>
                }
              />
              <div className={styles.pager}>
                <ListPager {...paged} onChange={paged.setPage} label="Páginas de eventos" />
              </div>
            </div>

            <AdminDrawer
              open={mode === 'venta' && Boolean(salesEvent)}
              eyebrow="Venta e inscritos"
              title={salesEvent?.title ?? ''}
              resetKey={`venta-${salesId}`}
              onClose={() => {
                setMode(null);
                setSalesId(null);
              }}
            >
              {salesEvent && <AdminEventSales event={salesEvent} isAdmin={isAdmin} events={events} />}
            </AdminDrawer>

            <AdminDrawer
              open={mode === 'ver' && Boolean(viewed)}
              eyebrow="Ver evento"
              title={viewed?.title ?? ''}
              resetKey={`ver-${viewId}`}
              onClose={() => void closeDrawer()}
              headerActions={
                viewed?.state === 'Publicado' && (
                  <RowActions>
                    <IconAction label="Ver en el sitio" icon={<IconEye size={18} />} href={`/eventos/${viewed.slug}`} external />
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
                    {isPast(viewed) && <StatusBadge tone="neutral">Finalizado</StatusBadge>}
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
                      <dt>Fecha</dt>
                      <dd>{viewed.startUtc && viewed.endUtc ? eventWhen(viewed.startUtc, viewed.endUtc) : '—'}</dd>
                    </div>
                    <div>
                      <dt>Lugar</dt>
                      <dd>{viewed.location || 'En el club'}</dd>
                    </div>
                    <div>
                      <dt>Dirección</dt>
                      <dd>/eventos/{viewed.slug}</dd>
                    </div>
                  </dl>
                  {viewed.summary && <p className={styles.preLine}>{viewed.summary}</p>}
                  <div className={styles.subsection}>
                    <h3 className={styles.subTitle}>Descripción</h3>
                    {viewed.markdown ? <Markdown className={styles.md}>{viewed.markdown}</Markdown> : <p className={styles.muted}>Sin descripción.</p>}
                  </div>
                  {viewed.updatedUtc && <p className={styles.muted}>Última actualización: {when(viewed.updatedUtc)}</p>}
                </>
              )}
            </AdminDrawer>

            <AdminDrawer
              open={mode === 'editar' && Boolean(ev)}
              eyebrow={ev?.id ? 'Editar evento' : 'Nuevo evento'}
              title={ev?.title.trim() || (ev?.id ? 'Evento' : 'Nuevo evento')}
              resetKey={`editar-${ev?.id ?? 'nuevo'}`}
              onClose={() => void closeDrawer()}
              headerActions={
                ev?.id && (
                  <RowActions>
                    {isPublic && <IconAction label="Ver en el sitio" icon={<IconEye size={18} />} href={`/eventos/${ev.slug}`} external />}
                    {ev.state !== 'Archivado' && <IconAction label="Archivar evento" tone="danger" icon={<IconClose size={18} />} onClick={() => void archive(ev)} />}
                  </RowActions>
                )
              }
              footer={
                ev && (
                  <>
                    <Button variant="secondary" loading={saving === 'Borrador'} disabled={saving !== null || uploading} onClick={() => void save('Borrador')}>
                      {isPublic ? 'Despublicar' : 'Guardar borrador'}
                    </Button>
                    <Button loading={saving === 'Publicado'} disabled={saving !== null || uploading} onClick={() => void save('Publicado')}>
                      {isPublic ? 'Guardar cambios' : 'Publicar'}
                    </Button>
                  </>
                )
              }
            >
              {ev && (
                <>
                  {ev.id && (
                    <div className={styles.drawerHeadRow}>
                      <StatusBadge tone={STATE_TONE[ev.state]}>{ev.state}</StatusBadge>
                    </div>
                  )}
                  {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
                  <TextField
                    label="Título"
                    maxLength={LIMITS.title}
                    value={ev.title}
                    onChange={(e) => {
                      const title = e.target.value;
                      setEv({ ...ev, title, slug: slugTouched ? ev.slug : suggestSlug(title) });
                    }}
                  />
                  <TextField
                    label="Dirección (slug)"
                    hint={`Se verá en /eventos/${ev.slug || 'mi-evento'}. Cambiarla rompe enlaces ya compartidos.`}
                    maxLength={LIMITS.slug}
                    value={ev.slug}
                    onChange={(e) => {
                      setSlugTouched(true);
                      setEv({ ...ev, slug: e.target.value.toLowerCase() });
                    }}
                  />
                  <TextareaField label="Resumen" hint="Aparece en la lista de eventos." rows={2} maxLength={LIMITS.summary} value={ev.summary} onChange={(e) => setEv({ ...ev, summary: e.target.value })} />
                  <TextField label="Inicio (hora del club)" type="datetime-local" value={ev.start} max={ev.end || undefined} onChange={(e) => setEv({ ...ev, start: e.target.value })} />
                  <TextField label="Fin (hora del club)" type="datetime-local" value={ev.end} min={ev.start || undefined} onChange={(e) => setEv({ ...ev, end: e.target.value })} />
                  {ev.start && ev.end && ev.end > ev.start && <p className={styles.muted}>{eventWhen(fromClubInput(ev.start), fromClubInput(ev.end))}</p>}
                  <TextField label="Lugar (opcional)" maxLength={LIMITS.location} value={ev.location} onChange={(e) => setEv({ ...ev, location: e.target.value })} />
                  <div className={styles.subsection}>
                    <h3 className={styles.subTitle}>Imagen del evento (opcional)</h3>
                    {(imgFile || ev.imageUrl.startsWith('https://')) && (
                      <div className={styles.photos}>
                        <div className={styles.photo}>
                          <Photo src={imgFile?.preview ?? ev.imageUrl} alt="Imagen del evento" />
                        </div>
                      </div>
                    )}
                    <UploadDrop
                      title={uploading ? 'Subiendo imagen…' : imgFile && !ev.id ? 'Imagen lista: se sube al guardar' : 'Subir imagen desde tu equipo'}
                      hint="Arrastra aquí o haz clic · JPG, PNG o WebP · máx. 5 MB"
                      accept={EVENT_IMAGE_ACCEPT}
                      onFiles={pickImage}
                    />
                    {imgNote && <FormAlert inline>{imgNote}</FormAlert>}
                    <TextField
                      label="O pega el enlace de una imagen (https)"
                      placeholder="https://…"
                      maxLength={LIMITS.image}
                      value={ev.imageUrl}
                      onChange={(e) => {
                        setImgFile(null);
                        setEv({ ...ev, imageUrl: e.target.value });
                      }}
                    />
                  </div>

                  <RichTextEditor
                    label="Descripción del evento"
                    hint="Programa, requisitos, qué incluye…"
                    minHeight={240}
                    maxLength={LIMITS.markdown}
                    value={ev.markdown}
                    onChange={(markdown) => setEv({ ...ev, markdown })}
                  />
                  {ev.updatedUtc && <p className={styles.muted}>Última actualización: {when(ev.updatedUtc)}</p>}
                </>
              )}
            </AdminDrawer>
          </>
        )}
      </AdminBody>
    </>
  );
}
