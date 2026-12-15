import { useCallback, useEffect, useMemo, useState } from 'react';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import {
  Button,
  Chip,
  ChipGroup,
  DataTable,
  EmptyState,
  FormAlert,
  KpiCard,
  KpiGrid,
  ListPager,
  SelectField,
  StatusBadge,
  Switch,
  TextField,
  type Column,
} from '@/components/ui';
import { IconDownload, IconEye, IconPencil, IconPlus, IconTrash } from '@/components/icons/icons';
import { deleteProductFlow } from '@/features/admin/DeleteProductButton';
import { usePaged } from '@/lib/usePaged';
import { toast } from '@/lib/toast';
import { useAuth } from '@/features/auth/AuthProvider';
import { when } from '@/features/admin/format';
import {
  CATEGORY_LABEL,
  getOptionStock,
  getSizeStock,
  listMovements,
  listStock,
  movementLabel,
  registerMovement,
  setMinimum,
  type Movement,
  type MovementKind,
  type StockItem,
} from '@/features/admin/inventarioApi';
import { createConsumable } from '@/features/admin/paquetesApi';
import { setProductActive } from '@/features/admin/productosApi';
import { downloadCsv } from '@/features/admin/store';
import { AdminBody, AdminDrawer, IconAction, RowActions, SegmentedTabs } from '@/features/admin/ui';
import { AdminMovimientos } from './AdminMovimientos';
import { ApiError } from '@/lib/api';
import styles from './AdminShared.module.css';

type Filter = 'todos' | 'consumibles' | 'tienda' | 'alimentos';
const FILTERS: { id: Filter; label: string; match: (i: StockItem) => boolean }[] = [
  { id: 'todos', label: 'Todo', match: () => true },
  { id: 'consumibles', label: 'Consumibles', match: (i) => i.category === 4 },
  { id: 'tienda', label: 'Tienda', match: (i) => i.category === 0 || i.category === 2 },
  { id: 'alimentos', label: 'Alimentos y bebidas', match: (i) => i.category === 1 },
];
const MOVES: { value: string; label: string }[] = [
  { value: '0', label: 'Entrada (compra, reposición)' },
  { value: '1', label: 'Salida (merma, uso interno)' },
  { value: '2', label: 'Ajuste (conteo físico, ±)' },
];

type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

function alertBadge(i: StockItem) {
  if (!i.active) return <StatusBadge status="pausado" />;
  if (i.stock === 0) return <StatusBadge status="agotado" />;
  if (i.low) return <StatusBadge status="bajo_minimo" />;
  return <StatusBadge tone="success">En orden</StatusBadge>;
}

/** Inventario conectado a la API: existencias, alertas, movimientos, mínimos y consumibles. */
export default function AdminInventarioApi() {
  const { user } = useAuth();
  const isAdmin = user?.role === 'admin';
  const [items, setItems] = useState<StockItem[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [filter, setFilter] = useState<Filter>('todos');
  const [onlyLow, setOnlyLow] = useState(false);
  const [q, setQ] = useState('');
  const [view, setView] = useState<'existencias' | 'historial'>('existencias');

  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [history, setHistory] = useState<Movement[] | null>(null);
  const [move, setMove] = useState({ kind: '0', qty: '', reason: '', size: 'M', op: crypto.randomUUID() });
  const [sizes, setSizes] = useState<{ size: string; stock: number }[] | null>(null);
  // F29: opciones del producto elegido (vacío = sin opciones; null = cargando).
  const [options, setOptions] = useState<{ id: string; value: string; active: boolean; stock: number }[] | null>(null);
  const [optionId, setOptionId] = useState('');
  const [min, setMin] = useState('');
  const [msg, setMsg] = useState<Msg>(null);
  const [busy, setBusy] = useState<'move' | 'min' | 'active' | 'create' | null>(null);
  const [creating, setCreating] = useState<string | null>(null);
  /** Panel lateral: «ver» (existencias e historial), «editar» (movimientos, mínimo, activo) o «nuevo» consumible. */
  const [mode, setMode] = useState<'ver' | 'editar' | 'nuevo' | null>(null);
  // Historial dentro del panel: 8 por página.
  const historyPaged = usePaged(history ?? [], 8);

  const load = useCallback(async () => {
    try {
      const list = await listStock();
      setItems(list);
      setStatus('ready');
      return list;
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar el inventario.'));
      setStatus('error');
      return null;
    }
  }, []);

  const loadHistory = useCallback(async (id: string, usesSizes?: boolean, category?: number) => {
    setHistory(null);
    setSizes(null);
    if (usesSizes) void getSizeStock(id).then(setSizes, () => setSizes(null));
    // Opciones solo en artículos de tienda y playeras (F29); en lo demás no se consulta.
    setOptions(category === 0 || category === 2 ? null : []);
    if (category === 0 || category === 2) void getOptionStock(id).then(setOptions, () => setOptions([]));
    try {
      setHistory(await listMovements(id));
    } catch {
      setHistory([]);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const selected = items.find((i) => i.id === selectedId) ?? null;
  const visible = useMemo(() => {
    const match = FILTERS.find((f) => f.id === filter)!.match;
    const t = q.trim().toLowerCase();
    return items.filter((i) => match(i) && (!onlyLow || (i.active && (i.low || i.stock === 0))) && (!t || `${i.name} ${i.sku}`.toLowerCase().includes(t)));
  }, [items, filter, onlyLow, q]);
  const alerts = items.filter((i) => i.active && (i.low || i.stock === 0));
  // Lista: 25 por página; cualquier filtro o búsqueda regresa a la primera.
  const listPaged = usePaged(visible, 25);
  useEffect(() => {
    listPaged.setPage(1);
    // Solo al cambiar filtros o búsqueda.
  }, [filter, onlyLow, q]);

  /** Abre el artículo en «ver» o «editar». Si es el mismo, solo cambia de modo (sin recargar). */
  function select(i: StockItem, next: 'ver' | 'editar' = 'ver') {
    setMode(next);
    setCreating(null);
    setMsg(null);
    if (i.id === selectedId && history) return;
    setSelectedId(i.id);
    setMin(i.min != null ? String(i.min) : '');
    setMove({ kind: '0', qty: '', reason: '', size: 'M', op: crypto.randomUUID() });
    setOptionId('');
    historyPaged.setPage(1);
    void loadHistory(i.id, i.usesSizes, i.category);
  }

  const close = () => {
    setMode(null);
    setCreating(null);
    setMsg(null);
  };

  /** Solo consumibles (los demás se borran en Productos/Alimentos) y solo sin historial: lo decide la API. */
  async function removeConsumable(i: StockItem) {
    const r = await deleteProductFlow(i.id, i.name, 'desactívalo con el interruptor «Activo»');
    if (r === true) {
      toast.success(`«${i.name}» se borró.`);
      if (selectedId === i.id) close();
      await load();
    } else if (typeof r === 'string') toast.error(r);
  }

  async function act(kind: NonNullable<typeof busy>, action: () => Promise<unknown>, ok: string) {
    setBusy(kind);
    setMsg(null);
    try {
      await action();
      await load();
      if (selectedId) {
        const it = items.find((x) => x.id === selectedId);
        void loadHistory(selectedId, it?.usesSizes, it?.category);
      }
      setMsg({ tone: 'success', text: ok });
      return true;
    } catch (e) {
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos completar la acción.') });
      return false;
    } finally {
      setBusy(null);
    }
  }

  async function onMove() {
    if (!selected) return;
    const kind = Number(move.kind) as MovementKind;
    const qty = Number(move.qty);
    if (!Number.isInteger(qty) || qty === 0 || (kind !== 2 && qty < 0)) return setMsg({ tone: 'error', text: kind === 2 ? 'Escribe la diferencia (ej. 5 o -3).' : 'Escribe una cantidad mayor a 0.' });
    if (!move.reason.trim()) return setMsg({ tone: 'error', text: 'Escribe el motivo (proveedor, merma, conteo…).' });
    // F29: con opciones el movimiento es de una opción (por defecto la primera).
    const option = options?.length ? (options.find((o) => o.id === optionId) ?? options[0]!) : null;
    const ok = await act(
      'move',
      () => registerMovement(selected.id, kind, qty, move.reason, move.op, selected.usesSizes ? move.size : null, option?.id ?? null),
      `${movementLabel(String(kind))} registrada${option ? ` (${option.value})` : selected.usesSizes ? ` (talla ${move.size})` : ''}.`,
    );
    // Un id nuevo solo tras el éxito: si falló, reintentar no duplica el movimiento.
    if (ok) setMove({ kind: move.kind, qty: '', reason: '', size: move.size, op: crypto.randomUUID() });
  }

  const cols: Column<StockItem>[] = [
    {
      key: 'name',
      header: 'Artículo',
      primary: true,
      render: (i) => (
        <span className={styles.stack}>
          <strong>{i.name}</strong>
          <span>
            {CATEGORY_LABEL[i.category]} · {i.sku}
          </span>
        </span>
      ),
    },
    { key: 'stock', header: 'Existencia', strong: true, render: (i) => `${i.stock}` },
    { key: 'min', header: 'Mínimo', render: (i) => (i.min != null ? String(i.min) : '—') },
    { key: 'alert', header: 'Estado', render: alertBadge },
    {
      key: 'actions',
      header: 'Acciones',
      align: 'end',
      render: (i) => (
        <RowActions>
          <IconAction label={`Ver ${i.name}`} icon={<IconEye size={18} />} onClick={() => select(i, 'ver')} />
          <IconAction label={`Registrar movimiento de ${i.name}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => select(i, 'editar')} />
          {isAdmin && i.category === 4 && <IconAction label={`Borrar ${i.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void removeConsumable(i)} />}
        </RowActions>
      ),
    },
  ];

  const movCols: Column<Movement>[] = [
    { key: 'at', header: 'Fecha', render: (m) => when(m.at) },
    {
      key: 'type',
      header: 'Tipo',
      primary: true,
      render: (m) => {
        const label = movementLabel(m.type);
        return <StatusBadge tone={label === 'Entrada' ? 'success' : label === 'Salida' ? 'warning' : 'neutral'}>{label}</StatusBadge>;
      },
    },
    { key: 'qty', header: 'Cantidad', strong: true, render: (m) => (m.qty > 0 ? `+${m.qty}` : String(m.qty)) },
    { key: 'size', header: 'Talla / opción', render: (m) => m.size ?? '—', hideOnMobile: true },
    { key: 'who', header: 'Usuario', hideOnMobile: true, render: (m) => m.actorName ?? '—' },
    { key: 'why', header: 'Motivo', render: (m) => m.reason ?? '—' },
  ];

  return (
    <>
      <title>Inventario · Panel PCP</title>
      <AdminPageHeader
        title="Inventario"
        subtitle="Existencias de tienda, alimentos y consumibles"
        actions={
          <>
            <Button
              variant="secondary"
              iconStart={<IconDownload size={16} />}
              disabled={items.length === 0}
              onClick={() =>
                downloadCsv('inventario.csv', [
                  ['Artículo', 'SKU', 'Categoría', 'Existencia', 'Mínimo', 'Activo'],
                  ...items.map((i) => [i.name, i.sku, CATEGORY_LABEL[i.category], i.stock, i.min ?? '', i.active ? 'Sí' : 'No']),
                ])
              }
            >
              Exportar
            </Button>
            {isAdmin && (
              <Button iconStart={<IconPlus size={16} />} onClick={() => { setCreating(''); setMsg(null); setMode('nuevo'); }}>
                Nuevo consumible
              </Button>
            )}
          </>
        }
      />
      <AdminBody>
        {isAdmin && (
          <SegmentedTabs
            label="Vista de inventario"
            value={view}
            onChange={setView}
            options={[
              { value: 'existencias', label: 'Existencias' },
              { value: 'historial', label: 'Historial general' },
            ]}
          />
        )}
        {view === 'historial' && isAdmin ? (
          <AdminMovimientos />
        ) : status === 'error' ? (
          <EmptyState title="No pudimos cargar el inventario" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />
        ) : (
          <>
            <KpiGrid>
              <KpiCard label="Artículos" value={String(items.length)} hint="Con control de existencias" highlight />
              <KpiCard label="Bajo mínimo" value={String(items.filter((i) => i.active && i.low && i.stock > 0).length)} hint={alerts.slice(0, 2).map((i) => i.name).join(', ') || 'Todo en orden'} />
              <KpiCard label="Agotados" value={String(items.filter((i) => i.active && i.stock === 0).length)} hint="Activos sin existencia" />
              <KpiCard label="Inactivos" value={String(items.filter((i) => !i.active).length)} hint="Ocultos o pausados" />
            </KpiGrid>

                <>
                  <div className={styles.toolbar}>
                    <ChipGroup label="Categoría">
                      {FILTERS.map((f) => (
                        <Chip key={f.id} selected={filter === f.id} onClick={() => setFilter(f.id)}>
                          {f.label}
                        </Chip>
                      ))}
                      <Chip selected={onlyLow} onClick={() => setOnlyLow((v) => !v)}>
                        Solo alertas ({alerts.length})
                      </Chip>
                    </ChipGroup>
                    <TextField label="Buscar" placeholder="Nombre o SKU" value={q} onChange={(e) => setQ(e.target.value)} className={styles.search} />
                  </div>
                  <div className={styles.tableCard}>
                    <DataTable
                      caption="Existencias"
                      columns={cols}
                      rows={listPaged.rows}
                      rowKey={(i) => i.id}
                      onRowClick={(i) => select(i, 'ver')}
                      selectedKey={mode === 'ver' || mode === 'editar' ? selectedId ?? undefined : undefined}
                      empty={<p className={styles.empty}>{status === 'loading' ? 'Cargando inventario…' : 'No hay artículos con este filtro.'}</p>}
                    />
                    <div className={styles.pager}>
                      <ListPager {...listPaged} onChange={(n) => { listPaged.setPage(n); window.scrollTo({ top: 0, behavior: window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' }); }} label="Páginas del inventario" />
                    </div>
                  </div>
                </>

            <AdminDrawer
              open={mode === 'nuevo' && creating !== null}
              eyebrow="Inventario"
              title="Nuevo consumible"
              resetKey="nuevo"
              onClose={close}
              footer={
                <Button variant="secondary" onClick={close}>
                  Cancelar
                </Button>
              }
            >
              {creating !== null && (
                <>
                    <p className={styles.muted}>
                      Material interno que se usa en los paquetes (diábolos, blancos…). No se vende. Para productos de la tienda usa Productos.
                    </p>
                    {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
                    <TextField label="Nombre" maxLength={200} value={creating} onChange={(e) => setCreating(e.target.value)} />
                    <Button
                      size="lg"
                      fullWidth
                      loading={busy === 'create'}
                      disabled={!creating.trim()}
                      onClick={async () => {
                        setBusy('create');
                        setMsg(null);
                        try {
                          const id = await createConsumable(creating);
                          const list = await load();
                          const item = list?.find((i) => i.id === id);
                          setCreating(null);
                          if (item) select(item, 'editar');
                          setMsg({ tone: 'success', text: 'Consumible creado. Registra su entrada inicial.' });
                        } catch (e) {
                          setMsg({ tone: 'error', text: errorText(e, 'No pudimos crear el consumible.') });
                        } finally {
                          setBusy(null);
                        }
                      }}
                    >
                      Crear consumible
                    </Button>
                </>
              )}
            </AdminDrawer>

            <AdminDrawer
              open={(mode === 'ver' || mode === 'editar') && Boolean(selected)}
              eyebrow={mode === 'editar' ? 'Registrar movimiento' : selected ? `${CATEGORY_LABEL[selected.category]} · ${selected.sku}` : ''}
              title={selected?.name ?? ''}
              resetKey={`${mode}-${selectedId}`}
              onClose={close}
              headerActions={
                selected && isAdmin && selected.category === 4 && (
                  <RowActions>
                    <IconAction label={`Borrar ${selected.name}`} tone="danger" icon={<IconTrash size={18} />} onClick={() => void removeConsumable(selected)} />
                  </RowActions>
                )
              }
              footer={
                selected && (
                  <>
                    <Button variant="secondary" onClick={close}>
                      Cerrar
                    </Button>
                    {mode === 'ver' ? (
                      <Button iconStart={<IconPencil size={16} />} onClick={() => select(selected, 'editar')}>
                        Registrar movimiento
                      </Button>
                    ) : (
                      <Button variant="dark" iconStart={<IconEye size={16} />} onClick={() => select(selected, 'ver')}>
                        Ver historial
                      </Button>
                    )}
                  </>
                )
              }
            >
              {selected && (
                <>
                  <div className={styles.drawerHeadRow}>{alertBadge(selected)}</div>
                    <div className={styles.box}>
                      <span>Existencia actual{selected.usesSizes ? ' (todas las tallas)' : options?.length ? ' (todas las opciones)' : ''}</span>
                      <strong>{selected.stock}</strong>
                    </div>
                    {selected.usesSizes && (
                      <div className={styles.sizes}>
                        {(sizes ?? []).map((t) => (
                          <div key={t.size} className={styles.box}>
                            <span>{t.size}</span>
                            <strong>{t.stock}</strong>
                          </div>
                        ))}
                        {!sizes && <span className={styles.muted}>Cargando tallas…</span>}
                      </div>
                    )}
                    {options && options.length > 0 && (
                      <div className={styles.sizes}>
                        {options.map((o) => (
                          <div key={o.id} className={styles.box}>
                            <span>{o.value}{o.active ? '' : ' (inactiva)'}</span>
                            <strong>{o.stock}</strong>
                          </div>
                        ))}
                      </div>
                    )}
                  {mode === 'ver' && (
                    <>
                      <dl className={styles.facts}>
                        <div>
                          <dt>Mínimo (alerta)</dt>
                          <dd>{selected.min != null ? selected.min : 'Sin mínimo'}</dd>
                        </div>
                        <div>
                          <dt>Activo</dt>
                          <dd>{selected.active ? 'Sí' : 'No'}</dd>
                        </div>
                      </dl>
                      <div className={styles.subsection}>
                        <h3 className={styles.subTitle}>Historial de movimientos</h3>
                        <DataTable
                          caption="Movimientos"
                          columns={movCols}
                          rows={historyPaged.rows}
                          rowKey={(m) => m.id}
                          empty={<p className={styles.muted}>{history ? 'Sin movimientos todavía.' : 'Cargando historial…'}</p>}
                        />
                        <ListPager {...historyPaged} onChange={historyPaged.setPage} label="Páginas del historial" />
                      </div>
                    </>
                  )}
                  {mode === 'editar' && (
                    <>
                    {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
                    <SelectField label="Movimiento" value={move.kind} onChange={(e) => setMove({ ...move, kind: e.target.value })} options={MOVES} />
                    {options && options.length > 0 && (
                      <SelectField
                        label="Opción"
                        hint="Las existencias de este producto se llevan por opción."
                        value={optionId || options[0]!.id}
                        onChange={(e) => setOptionId(e.target.value)}
                        options={options.map((o) => ({ value: o.id, label: `${o.value}${o.active ? '' : ' (inactiva)'} · ${o.stock} pzas.` }))}
                      />
                    )}
                    {selected.usesSizes && (
                      <SelectField
                        label="Talla"
                        value={move.size}
                        onChange={(e) => setMove({ ...move, size: e.target.value })}
                        options={['S', 'M', 'L', 'XL'].map((t) => ({ value: t, label: t }))}
                      />
                    )}
                    <TextField
                      label={move.kind === '2' ? 'Diferencia (+/−)' : 'Cantidad'}
                      hint={move.kind === '2' ? 'Ej. 5 si sobran, -3 si faltan.' : undefined}
                      inputMode={move.kind === '2' ? 'text' : 'numeric'}
                      value={move.qty}
                      onChange={(e) => setMove({ ...move, qty: e.target.value.replace(move.kind === '2' ? /[^\d-]/g : /\D/g, '') })}
                    />
                    <TextField label="Motivo" maxLength={500} placeholder="Proveedor, merma, conteo físico…" value={move.reason} onChange={(e) => setMove({ ...move, reason: e.target.value })} />
                    <Button size="lg" fullWidth loading={busy === 'move'} disabled={busy !== null || options === null} onClick={() => void onMove()}>
                      Registrar movimiento
                    </Button>
                    <div className={styles.grid2}>
                      <TextField label="Mínimo (alerta)" inputMode="numeric" value={min} onChange={(e) => setMin(e.target.value.replace(/\D/g, ''))} />
                      <Button
                        variant="secondary"
                        loading={busy === 'min'}
                        disabled={busy !== null || min === '' || Number(min) === selected.min}
                        onClick={() => void act('min', () => setMinimum(selected.id, Number(min)), 'Mínimo actualizado.')}
                      >
                        Guardar mínimo
                      </Button>
                    </div>
                    {isAdmin && (
                      <Switch
                        label={selected.category === 4 ? 'Activo (se puede usar en paquetes)' : 'Activo'}
                        showLabel
                        checked={selected.active}
                        disabled={busy !== null}
                        onChange={(active) => void act('active', () => setProductActive(selected.id, active), active ? 'Artículo activado.' : 'Artículo desactivado.')}
                      />
                    )}
                    <p className={styles.muted}>
                      Las ventas pagadas de la tienda descuentan solas. Los consumibles se descontarán al registrar llegadas (pendiente en backend).
                    </p>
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
