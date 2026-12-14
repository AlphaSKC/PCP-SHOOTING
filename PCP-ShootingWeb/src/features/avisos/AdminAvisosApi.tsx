import { useCallback, useEffect, useMemo, useState } from 'react';
import { Button, Chip, ChipGroup, DataTable, EmptyState, FormAlert, ListPager, StatusBadge, Switch, TextareaField, TextField, type Column } from '@/components/ui';
import { IconClose, IconEye, IconPencil, IconPlus } from '@/components/icons/icons';
import { AdminDrawer, IconAction, RowActions } from '@/features/admin/ui';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { usePaged } from '@/lib/usePaged';
import { ApiError } from '@/lib/api';
import shared from '@/pages/admin/AdminShared.module.css';
import { NoticeStrip } from './NoticeBanner';
import {
  STATE_TONE,
  STATE_LABEL,
  TEXT_MAX,
  TITLE_MAX,
  clubLabel,
  emptyNotice,
  fromClubInput,
  listAdminNotices,
  saveNotice,
  validateNotice,
  type NoticeDraft,
  type NoticeState,
} from './api';
import styles from './Avisos.module.css';

type Msg = { tone: 'error' | 'success'; text: string } | null;
type Filter = 'todos' | NoticeState;
const FILTERS: { id: Filter; label: string }[] = [
  { id: 'todos', label: 'Todos' },
  { id: 'Vigente', label: 'Visibles ahora' },
  { id: 'Programado', label: 'Programados' },
  { id: 'Vencido', label: 'Vencidos' },
  { id: 'Inactivo', label: 'Desactivados' },
];

const errorText = (e: unknown, fallback: string) =>
  e instanceof ApiError ? (e.status === 409 ? 'Alguien más editó este aviso. Recargamos los datos: revisa y vuelve a guardar.' : e.message) : fallback;

/** Cuándo se muestra, en palabras («Desde … hasta …», «Sin fecha de fin»). */
function windowText(d: NoticeDraft): string {
  const s = fromClubInput(d.start);
  const e = fromClubInput(d.end);
  if (!s && !e) return 'Siempre (mientras esté activo)';
  if (s && e) return `Del ${clubLabel(s)} al ${clubLabel(e)}`;
  return s ? `Desde el ${clubLabel(s)} · sin fecha de fin` : `Hasta el ${clubLabel(e!)}`;
}

/** Avisos públicos del sitio (franja superior). Solo Administrador. docs/AVISOS-PUBLICOS.md */
export function AdminAvisosApi() {
  const [notices, setNotices] = useState<NoticeDraft[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [filter, setFilter] = useState<Filter>('todos');
  const [edit, setEdit] = useState<NoticeDraft | null>(null);
  const [msg, setMsg] = useState<Msg>(null);
  const [busy, setBusy] = useState(false);
  /** Panel lateral: «ver» (vista previa) o «editar». Cerrado = lista a todo el ancho. */
  const [mode, setMode] = useState<'ver' | 'editar' | null>(null);
  const [viewId, setViewId] = useState<string | null>(null);
  const [baseline, setBaseline] = useState('');

  const load = useCallback(async () => {
    try {
      const list = await listAdminNotices();
      setNotices(list);
      setStatus('ready');
      return list;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar los avisos.'));
      setStatus('error');
      return null;
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const visible = useMemo(() => notices.filter((n) => filter === 'todos' || n.state === filter), [notices, filter]);
  const paged = usePaged(visible, 10);
  useEffect(() => {
    paged.setPage(1);
    // Solo al cambiar el filtro.
  }, [filter]);
  const count = (s: NoticeState) => notices.filter((n) => n.state === s).length;
  const nextOrder = notices.length ? Math.max(...notices.map((n) => n.order)) + 1 : 0;

  function view(n: NoticeDraft) {
    setViewId(n.id);
    setMsg(null);
    setMode('ver');
  }

  function open(n: NoticeDraft) {
    setEdit(n);
    setBaseline(JSON.stringify(n));
    setMsg(null);
    setViewId(null);
    setMode('editar');
  }

  async function closeDrawer() {
    if (mode === 'editar' && edit && JSON.stringify(edit) !== baseline) {
      const ok = await confirmDialog({ title: '¿Descartar los cambios?', message: 'Hay cambios sin guardar en este aviso.', confirmLabel: 'Descartar', cancelLabel: 'Seguir editando', tone: 'danger' });
      if (!ok) return;
    }
    setMode(null);
    setViewId(null);
    setEdit(null);
    setMsg(null);
  }

  /** Los avisos no se borran: se desactivan (se conserva el historial). */
  async function deactivate(n: NoticeDraft) {
    const ok = await confirmDialog({
      title: `¿Desactivar «${n.title || 'este aviso'}»?`,
      message: 'Dejará de mostrarse en el sitio. No se borra: puedes volver a activarlo.',
      confirmLabel: 'Desactivar',
      tone: 'danger',
    });
    if (!ok) return;
    try {
      const saved = await saveNotice({ ...n, active: false });
      toast.success('Aviso desactivado.');
      await load();
      if (edit?.id === n.id) {
        setEdit(saved);
        setBaseline(JSON.stringify(saved));
      }
    } catch (e) {
      toast.error(errorText(e, 'No pudimos desactivar el aviso.'));
      if (e instanceof ApiError && e.status === 409) void load();
    }
  }

  async function onSave() {
    if (!edit) return;
    const problem = validateNotice(edit);
    if (problem) return setMsg({ tone: 'error', text: problem });
    setBusy(true);
    setMsg(null);
    try {
      const saved = await saveNotice(edit);
      setEdit(saved);
      setBaseline(JSON.stringify(saved));
      await load();
      const where =
        saved.state === 'Vigente' ? 'Ya se ve en el sitio.' : saved.state === 'Programado' ? 'Se mostrará cuando llegue la fecha de inicio.' : saved.state === 'Vencido' ? 'Ya venció: no se muestra.' : 'Está desactivado: no se muestra.';
      setMsg({ tone: 'success', text: `Aviso guardado. ${where}` });
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) {
        const list = await load();
        const fresh = list?.find((n) => n.id === edit.id);
        if (fresh) setEdit(fresh);
      }
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos guardar el aviso.') });
    } finally {
      setBusy(false);
    }
  }

  const viewed = viewId ? (notices.find((n) => n.id === viewId) ?? null) : null;
  const cols: Column<NoticeDraft>[] = [
    {
      key: 'title',
      header: 'Aviso',
      primary: true,
      render: (n) => (
        <span className={shared.stack}>
          <strong className={shared.wrapAny}>{n.title || 'Sin título'}</strong>
          <span className={styles.itemText}>{n.text}</span>
        </span>
      ),
    },
    { key: 'when', header: 'Cuándo se muestra', render: (n) => windowText(n) },
    { key: 'order', header: 'Orden', hideOnMobile: true, render: (n) => n.order },
    { key: 'state', header: 'Estado', render: (n) => (n.state ? <StatusBadge tone={STATE_TONE[n.state]}>{STATE_LABEL[n.state]}</StatusBadge> : '—') },
    {
      key: 'actions',
      header: 'Acciones',
      align: 'end',
      render: (n) => (
        <RowActions>
          <IconAction label={`Ver ${n.title || 'aviso'}`} icon={<IconEye size={18} />} onClick={() => view(n)} />
          <IconAction label={`Editar ${n.title || 'aviso'}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => open(n)} />
          {n.active && <IconAction label={`Desactivar ${n.title || 'aviso'}`} tone="danger" icon={<IconClose size={18} />} onClick={() => void deactivate(n)} />}
        </RowActions>
      ),
    },
  ];

  if (status === 'error') return <EmptyState title="No pudimos cargar los avisos" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />;

  return (
    <>
      <div className={shared.toolbar}>
        <div>
          <p className={shared.muted}>
            Mensajes cortos que aparecen en una franja arriba de todas las páginas públicas (cierres, horarios especiales, promociones). Se muestran solo si están activos y dentro de sus fechas.
          </p>
          <ChipGroup label="Estado del aviso">
            {FILTERS.map((f) => (
              <Chip key={f.id} selected={filter === f.id} onClick={() => setFilter(f.id)}>
                {f.label}
                {f.id !== 'todos' && ` (${count(f.id)})`}
              </Chip>
            ))}
          </ChipGroup>
        </div>
        <Button iconStart={<IconPlus size={16} />} onClick={() => open(emptyNotice(nextOrder))}>
          Nuevo aviso
        </Button>
      </div>
      <div className={shared.tableCard}>
        <DataTable
          caption="Avisos del sitio"
          columns={cols}
          rows={paged.rows}
          rowKey={(n) => n.id ?? 'nuevo'}
          onRowClick={view}
          selectedKey={mode ? (viewId ?? edit?.id ?? undefined) : undefined}
          empty={<p className={shared.empty}>{status === 'loading' ? 'Cargando avisos…' : notices.length === 0 ? 'Aún no hay avisos. Crea el primero con «Nuevo aviso».' : 'No hay avisos con este filtro.'}</p>}
        />
        <div className={shared.pager}>
          <ListPager {...paged} onChange={paged.setPage} label="Páginas de avisos" />
        </div>
      </div>

      <AdminDrawer
        open={mode === 'ver' && Boolean(viewed)}
        eyebrow="Ver aviso"
        title={viewed?.title || 'Aviso'}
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
            {viewed.state && (
              <div className={shared.drawerHeadRow}>
                <StatusBadge tone={STATE_TONE[viewed.state]}>{STATE_LABEL[viewed.state]}</StatusBadge>
              </div>
            )}
            <span className={shared.muted}>Así se ve en el sitio</span>
            <NoticeStrip notices={[{ id: 'preview', title: viewed.title.trim(), text: viewed.text.trim() }]} />
            <dl className={shared.facts}>
              <div>
                <dt>Cuándo se muestra</dt>
                <dd>{windowText(viewed)}</dd>
              </div>
              <div>
                <dt>Orden</dt>
                <dd>{viewed.order}</dd>
              </div>
              <div>
                <dt>Activo</dt>
                <dd>{viewed.active ? 'Sí' : 'No'}</dd>
              </div>
            </dl>
          </>
        )}
      </AdminDrawer>

      <AdminDrawer
        open={mode === 'editar' && Boolean(edit)}
        eyebrow={edit?.id ? 'Editar aviso' : 'Nuevo aviso'}
        title={edit?.title.trim() || (edit?.id ? 'Aviso' : 'Nuevo aviso')}
        resetKey={`editar-${edit?.id ?? 'nuevo'}`}
        onClose={() => void closeDrawer()}
        footer={
          edit && (
            <>
              <Button variant="secondary" onClick={() => void closeDrawer()}>
                Cerrar
              </Button>
              <Button loading={busy} onClick={() => void onSave()}>
                {edit.id ? 'Guardar aviso' : 'Crear aviso'}
              </Button>
            </>
          )
        }
      >
        {edit && (
          <>
            <span className={shared.muted}>Así se verá en el sitio</span>
            <NoticeStrip notices={[{ id: 'preview', title: edit.title.trim(), text: edit.text.trim() || 'Escribe el texto del aviso…' }]} />
            {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
            <TextField label="Título (opcional)" placeholder="Horario especial" maxLength={TITLE_MAX} value={edit.title} onChange={(e) => setEdit({ ...edit, title: e.target.value })} />
            <TextareaField
              label="Texto del aviso"
              rows={4}
              maxLength={TEXT_MAX}
              hint={`${edit.text.length}/${TEXT_MAX} · texto simple, sin formato`}
              value={edit.text}
              onChange={(e) => setEdit({ ...edit, text: e.target.value })}
            />
            <TextField label="Mostrar desde (opcional)" type="datetime-local" value={edit.start} max={edit.end || undefined} onChange={(e) => setEdit({ ...edit, start: e.target.value })} />
            <TextField label="Mostrar hasta (opcional)" type="datetime-local" value={edit.end} min={edit.start || undefined} onChange={(e) => setEdit({ ...edit, end: e.target.value })} />
            <p className={shared.muted}>Hora del club (Quintana Roo). Sin «desde» se muestra de inmediato; sin «hasta» no vence. Al llegar «hasta» deja de mostrarse solo.</p>
            <TextField
              label="Orden"
              type="number"
              min={0}
              step={1}
              hint="0 aparece primero."
              value={String(edit.order)}
              onChange={(e) => setEdit({ ...edit, order: e.target.value === '' ? 0 : Math.trunc(Number(e.target.value)) })}
            />
            <Switch label="Activo" showLabel checked={edit.active} onChange={(active) => setEdit({ ...edit, active })} />
            <p className={shared.muted}>Los avisos no se borran: desactívalos para ocultarlos (se conserva el historial).</p>
          </>
        )}
      </AdminDrawer>
    </>
  );
}
