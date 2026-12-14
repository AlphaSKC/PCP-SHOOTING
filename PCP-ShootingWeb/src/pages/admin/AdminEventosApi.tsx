import { useCallback, useEffect, useMemo, useState } from 'react';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import { Button, Chip, ChipGroup, DataTable, EmptyState, FormAlert, ListPager, Photo, StatusBadge, TextareaField, TextField, type BadgeTone, type Column } from '@/components/ui';
import { IconClose, IconEye, IconPencil, IconPlus } from '@/components/icons/icons';
import { Markdown } from '@/features/blog/Markdown';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { usePaged } from '@/lib/usePaged';
import { when } from '@/features/admin/format';
import { AdminBody, AdminDrawer, DemoNote, IconAction, RowActions } from '@/features/admin/ui';
import { RichTextEditor } from '@/features/admin/RichTextEditor';
import {
  LIMITS,
  emptyEvent,
  eventWhen,
  fromClubInput,
  listAdminEvents,
  saveEvent,
  suggestSlug,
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

const isPast = (d: EventDraft) => !!d.endUtc && new Date(d.endUtc).getTime() <= Date.now();

/** Eventos informativos (docs/EVENTOS.md). Solo Administrador. Sin inscripciones, cupo ni precio (OQ-04). */
export default function AdminEventosApi() {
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
  const [mode, setMode] = useState<'ver' | 'editar' | null>(null);
  const [viewId, setViewId] = useState<string | null>(null);
  const [baseline, setBaseline] = useState('');

  const load = useCallback(async () => {
    try {
      const list = await listAdminEvents();
      setEvents(list);
      setStatus('ready');
      return list;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar los eventos.'));
      setStatus('error');
      return null;
    }
  }, []);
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
    if (problem) return setMsg({ tone: 'error', text: problem });
    setSaving(state);
    setMsg(null);
    try {
      const saved = await saveEvent(ev, state);
      await load();
      setEv(saved);
      setBaseline(JSON.stringify(saved));
      setSlugTouched(true);
      setMsg({
        tone: 'success',
        text: state === 'Publicado' ? 'Evento publicado. Ya se ve en /eventos.' : state === 'Archivado' ? 'Evento archivado (ya no se ve en el sitio).' : 'Borrador guardado (no se ve en el sitio).',
      });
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
          <IconAction label={`Ver ${e.title}`} icon={<IconEye size={18} />} onClick={() => view(e)} />
          <IconAction label={`Editar ${e.title}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => open(e)} />
          {e.state !== 'Archivado' && <IconAction label={`Archivar ${e.title}`} tone="danger" icon={<IconClose size={18} />} onClick={() => void archive(e)} />}
        </RowActions>
      ),
    },
  ];

  return (
    <>
      <title>Eventos · Panel PCP</title>
      <AdminPageHeader
        title="Eventos"
        subtitle="Torneos, clínicas y eventos del club (informativos)"
        actions={
          <Button iconStart={<IconPlus size={16} />} onClick={() => open(emptyEvent(), true)}>
            Nuevo evento
          </Button>
        }
      />
      <AdminBody>
        <DemoNote>
          Por ahora los eventos son informativos: fecha, lugar y descripción. Inscripciones, cupo, precio y pago siguen pendientes de definir con el cliente (OQ-04). Los eventos no apartan líneas de tiro: para eso usa los bloqueos en Configuración.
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
                onRowClick={view}
                selectedKey={mode ? (viewId ?? ev?.id ?? undefined) : undefined}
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
                    <Button variant="secondary" loading={saving === 'Borrador'} disabled={saving !== null} onClick={() => void save('Borrador')}>
                      {isPublic ? 'Despublicar' : 'Guardar borrador'}
                    </Button>
                    <Button loading={saving === 'Publicado'} disabled={saving !== null} onClick={() => void save('Publicado')}>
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
                  <TextField
                    label="Imagen (URL https, opcional)"
                    placeholder="https://…"
                    hint="La API de eventos aún no sube archivos: pega el enlace de una imagen publicada."
                    maxLength={LIMITS.image}
                    value={ev.imageUrl}
                    onChange={(e) => setEv({ ...ev, imageUrl: e.target.value })}
                  />
                  {ev.imageUrl.startsWith('https://') && (
                    <div className={styles.photos}>
                      <div className={styles.photo}>
                        <Photo src={ev.imageUrl} alt="Imagen del evento" />
                      </div>
                    </div>
                  )}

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
