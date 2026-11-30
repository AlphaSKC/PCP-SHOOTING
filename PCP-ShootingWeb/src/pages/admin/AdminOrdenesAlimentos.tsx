import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import {
  Button,
  ButtonLink,
  Chip,
  ChipGroup,
  DataTable,
  EmptyState,
  FormAlert,
  KpiCard,
  KpiGrid,
  QuantityStepper,
  StatusBadge,
  TextareaField,
  TextField,
  type Column,
} from '@/components/ui';
import { IconPlus } from '@/components/icons/icons';
import { money, when } from '@/features/admin/format';
import { searchCounterClients, type CounterClient } from '@/features/admin/reservasAdminApi';
import { revealEditor } from '@/features/admin/scroll';
import { AdminBody, DemoNote, Panel, Split } from '@/features/admin/ui';
import { listFoodProducts, type FoodProduct } from '@/features/alimentos/alimentosApi';
import {
  DISABLED_TEXT,
  MAX_QTY,
  NOTES_MAX,
  PICKUP_MAX,
  REFERENCE_MAX,
  advanceFoodOrder,
  chargeFoodOrder,
  createCounterFoodOrder,
  deliverFoodOrder,
  isDisabledError,
  listFoodOrders,
  listPendingFoodOrders,
  ordersEnabled,
  type ApiFoodOrder,
  type ChargeMethod,
} from '@/features/alimentos/ordenesApi';
import { StatusTracker } from '@/features/alimentos/StatusTracker';
import { useAuth } from '@/features/auth/AuthProvider';
import { ApiError } from '@/lib/api';
import styles from './AdminShared.module.css';

type View = 'pendientes' | 'entregados';
const REFRESH_MS = 20 * 1000;

const errorText = (e: unknown, fallback: string) =>
  isDisabledError(e) ? DISABLED_TEXT : e instanceof ApiError ? (e.status === 409 ? `${e.message.replace(/\.?$/, '.')} Recargamos la orden.` : e.message) : fallback;

/** Qué toca hacer con la orden (para la columna «Siguiente paso»). */
function nextStep(o: ApiFoodOrder): string {
  if (o.status === 'recibido') return 'Preparar';
  if (o.status === 'en_preparacion') return 'Marcar listo';
  if (o.status === 'listo') return o.paid ? 'Entregar' : 'Cobrar';
  return '—';
}

/** Orden en mostrador: cliente con cuenta (búsqueda) o visita por nombre; productos de la carta con existencias. */
function CounterOrder({ products, enabled, onDone, onCancel }: { products: FoodProduct[]; enabled: boolean | null; onDone: (o: ApiFoodOrder) => void; onCancel: () => void }) {
  const { user } = useAuth();
  const [who, setWho] = useState<'cuenta' | 'visita'>('visita');
  const [q, setQ] = useState('');
  const [found, setFound] = useState<CounterClient[] | null>(null);
  const [client, setClient] = useState<CounterClient | null>(null);
  const [pickup, setPickup] = useState('');
  const [qty, setQty] = useState<Record<string, number>>({});
  const [notes, setNotes] = useState('');
  const [op, setOp] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const seq = useRef(0);

  useEffect(() => {
    const term = q.trim();
    if (who !== 'cuenta' || client || term.length < 2) return setFound(null);
    const n = ++seq.current;
    const t = window.setTimeout(() => {
      searchCounterClients(term, 1, user?.role === 'admin').then(
        (r) => n === seq.current && setFound(r?.items ?? []),
        () => n === seq.current && setFound([]),
      );
    }, 350);
    return () => window.clearTimeout(t);
  }, [q, who, client, user?.role]);

  const menu = products.filter((p) => p.active && p.price != null && p.stock > 0);
  const lines = menu.flatMap((p) => (qty[p.id] ? [{ p, n: Math.min(qty[p.id]!, p.stock, MAX_QTY) }] : []));
  const total = lines.reduce((s, l) => s + (l.p.price ?? 0) * l.n, 0);
  const touch = () => {
    setOp(null);
    setError(null);
  };

  async function create() {
    if (lines.length === 0) return setError('Agrega al menos un producto.');
    if (who === 'cuenta' && !client) return setError('Elige al cliente o cambia a «Visita sin cuenta».');
    if (who === 'visita' && pickup.trim().length < 2) return setError('Escribe el nombre de quien recoge.');
    setBusy(true);
    setError(null);
    const operationId = op ?? crypto.randomUUID();
    setOp(operationId);
    try {
      const o = await createCounterFoodOrder({
        operationId,
        clientId: who === 'cuenta' ? client!.id : null,
        pickupName: pickup,
        items: lines.map((l) => ({ productId: l.p.id, quantity: l.n })),
        notes,
      });
      onDone(o);
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) setOp(null);
      setError(errorText(e, 'No pudimos crear la orden.'));
    } finally {
      setBusy(false);
    }
  }

  return (
    <Panel title="Nueva orden en mostrador" id="editor">
      <ChipGroup label="¿Para quién?">
        <Chip selected={who === 'visita'} onClick={() => { setWho('visita'); touch(); }}>Visita sin cuenta</Chip>
        <Chip selected={who === 'cuenta'} onClick={() => { setWho('cuenta'); touch(); }}>Cliente con cuenta</Chip>
      </ChipGroup>
      {who === 'visita' ? (
        <TextField label="Nombre de quien recoge" maxLength={PICKUP_MAX} value={pickup} onChange={(e) => { touch(); setPickup(e.target.value); }} />
      ) : client ? (
        <div className={styles.row}>
          <span className={styles.stack}>
            <strong>{client.nombre}</strong>
            <span>{client.telefono ?? 'Sin teléfono'}</span>
          </span>
          <Button variant="text" onClick={() => { touch(); setClient(null); setQ(''); }}>Cambiar</Button>
        </div>
      ) : (
        <>
          <TextField label="Buscar cliente" hint="Al menos 2 letras del nombre o del teléfono." value={q} onChange={(e) => setQ(e.target.value)} />
          {found && found.length === 0 && <p className={styles.muted}>Sin resultados.</p>}
          {found && found.length > 0 && (
            <ul className={styles.list}>
              {found.slice(0, 8).map((c) => (
                <li key={c.id}>
                  <Button variant="secondary" fullWidth onClick={() => { touch(); setClient(c); }}>
                    {c.nombre}{c.telefono ? ` · ${c.telefono}` : ''}
                  </Button>
                </li>
              ))}
            </ul>
          )}
        </>
      )}

      <div className={styles.subsection}>
        <h3 className={styles.subTitle}>Productos</h3>
        {menu.length === 0 ? (
          <p className={styles.muted}>No hay productos visibles con existencias en la carta.</p>
        ) : (
          <ul className={styles.list}>
            {menu.map((p) => (
              <li key={p.id} className={styles.row}>
                <span className={styles.stack}>
                  <strong>{p.name}</strong>
                  <span>{money(p.price ?? 0)} · {p.stock} disp.</span>
                </span>
                {qty[p.id] ? (
                  <QuantityStepper label={p.name} value={qty[p.id]!} min={0} max={Math.min(MAX_QTY, p.stock)} onChange={(v) => { touch(); setQty((c) => { const n = { ...c }; if (v <= 0) delete n[p.id]; else n[p.id] = v; return n; }); }} />
                ) : (
                  <Button variant="secondary" aria-label={`Agregar ${p.name}`} onClick={() => { touch(); setQty((c) => ({ ...c, [p.id]: 1 })); }}>
                    <IconPlus size={16} />
                  </Button>
                )}
              </li>
            ))}
          </ul>
        )}
      </div>

      <TextareaField label="Notas (opcional)" rows={2} maxLength={NOTES_MAX} value={notes} onChange={(e) => { touch(); setNotes(e.target.value); }} />
      <p><strong>Total: {money(total)}</strong> <span className={styles.muted}>· se cobra cuando esté lista</span></p>
      {error && <FormAlert>{error}</FormAlert>}
      <Button size="lg" fullWidth loading={busy} disabled={enabled === false} onClick={() => void create()}>
        Crear orden
      </Button>
      <Button variant="text" onClick={onCancel}>Cancelar</Button>
    </Panel>
  );
}

/**
 * Panel → Alimentos → Pedidos (A01, docs/ORDENES-ALIMENTOS.md): bandeja de órdenes web y de mostrador.
 * Recibido → En preparación → Listo → cobro (tarjeta o transferencia, registro manual) → Entregado (descuenta inventario).
 */
export function AdminOrdenesAlimentos({ tabs }: { tabs: ReactNode }) {
  const [view, setView] = useState<View>('pendientes');
  const [orders, setOrders] = useState<ApiFoodOrder[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [creating, setCreating] = useState(false);
  const [enabled, setEnabled] = useState<boolean | null>(null);
  const [products, setProducts] = useState<FoodProduct[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [method, setMethod] = useState<ChargeMethod>('Tarjeta');
  const [reference, setReference] = useState('');
  // Reintentos: misma operación (y versión) = mismo idOperacion.
  const ops = useRef(new Map<string, string>());
  const opFor = (key: string) => {
    let id = ops.current.get(key);
    if (!id) ops.current.set(key, (id = crypto.randomUUID()));
    return id;
  };

  const load = useCallback(async () => {
    try {
      const list = view === 'pendientes' ? await listPendingFoodOrders() : (await listFoodOrders('entregado')).items;
      setOrders(list);
      setStatus('ready');
      return list;
    } catch (e) {
      setLoadError(e instanceof ApiError ? e.message : 'No pudimos cargar los pedidos.');
      setStatus('error');
      return null;
    }
  }, [view]);

  useEffect(() => {
    setStatus('loading');
    void load();
  }, [load]);
  // La bandeja se actualiza sola (llegan pedidos web).
  useEffect(() => {
    if (view !== 'pendientes') return;
    const t = window.setInterval(() => void load(), REFRESH_MS);
    return () => window.clearInterval(t);
  }, [view, load]);
  useEffect(() => {
    void ordersEnabled(true).then(setEnabled);
    void listFoodProducts().then(setProducts, () => setProducts([]));
  }, []);

  const selected = orders.find((o) => o.id === selectedId) ?? null;
  useEffect(() => {
    setError(null);
    setReference('');
  }, [selectedId]);

  const kpis = useMemo(
    () => ({
      recibido: orders.filter((o) => o.status === 'recibido').length,
      prep: orders.filter((o) => o.status === 'en_preparacion').length,
      cobrar: orders.filter((o) => o.status === 'listo' && !o.paid).length,
      entregar: orders.filter((o) => o.status === 'listo' && o.paid).length,
    }),
    [orders],
  );

  async function act(o: ApiFoodOrder, action: string, run: (op: string) => Promise<ApiFoodOrder>) {
    const key = `${o.id}:${action}:${o.version}`;
    setBusy(true);
    setError(null);
    try {
      const updated = await run(opFor(key));
      ops.current.delete(key);
      setOrders((list) => list.map((x) => (x.id === updated.id ? updated : x)));
      if (updated.status === 'entregado' && view === 'pendientes') {
        setOrders((list) => list.filter((x) => x.id !== updated.id));
        setSelectedId(null);
      }
      if (action === 'cobro') setReference('');
      void listFoodProducts().then(setProducts, () => undefined);
    } catch (e) {
      if (isDisabledError(e)) setEnabled(false);
      if (e instanceof ApiError && e.status === 409) {
        ops.current.delete(key);
        await load();
      }
      setError(errorText(e, 'No pudimos actualizar la orden.'));
    } finally {
      setBusy(false);
    }
  }

  function open(o: ApiFoodOrder) {
    setCreating(false);
    setSelectedId(o.id);
    revealEditor();
  }

  const columns: Column<ApiFoodOrder>[] = [
    {
      key: 'folio',
      header: 'Orden',
      render: (o) => (
        <span className={styles.stack}>
          <strong>{o.folio}</strong>
          <span>{o.pickupName}{o.counter ? ' · mostrador' : ' · web'}</span>
        </span>
      ),
    },
    { key: 'hora', header: 'Recibida', hideOnMobile: true, render: (o) => when(o.createdUtc) },
    { key: 'total', header: 'Total', render: (o) => money(o.total) },
    {
      key: 'estado',
      header: 'Estado',
      render: (o) => (
        <span className={styles.stack}>
          <StatusBadge status={o.status} />
          {o.status !== 'entregado' && (o.paid ? <StatusBadge tone="info">Pagado</StatusBadge> : <StatusBadge tone="danger">Sin pagar</StatusBadge>)}
        </span>
      ),
    },
    { key: 'next', header: 'Siguiente paso', hideOnMobile: true, render: (o) => nextStep(o) },
  ];

  const off = enabled === false;

  return (
    <>
      <title>Alimentos · Panel PCP</title>
      <AdminPageHeader
        title="Alimentos y bebidas"
        subtitle="Pedidos de la carta: preparar, cobrar y entregar"
        actions={
          <>
            <ButtonLink to="/alimentos" variant="secondary" target="_blank">Ver carta</ButtonLink>
            <Button iconStart={<IconPlus size={16} />} onClick={() => { setSelectedId(null); setCreating(true); revealEditor(); }}>
              Orden en mostrador
            </Button>
          </>
        }
      />
      <AdminBody>
        {tabs}
        {off && (
          <DemoNote>
            {DISABLED_TEXT} Puedes ver las órdenes, pero crear, preparar, cobrar y entregar responde «no habilitado» hasta que se active <code>Alimentos:OrdenesHabilitadas</code> en Azure (OQ-05).
          </DemoNote>
        )}
        <KpiGrid>
          <KpiCard label="Recibidos" value={String(kpis.recibido)} highlight={kpis.recibido > 0} />
          <KpiCard label="En preparación" value={String(kpis.prep)} />
          <KpiCard label="Listos por cobrar" value={String(kpis.cobrar)} />
          <KpiCard label="Listos por entregar" value={String(kpis.entregar)} />
        </KpiGrid>
        <Split
          main={
            <div className={styles.subsection}>
              <ChipGroup label="Ver">
                <Chip selected={view === 'pendientes'} onClick={() => setView('pendientes')}>Por atender</Chip>
                <Chip selected={view === 'entregados'} onClick={() => setView('entregados')}>Entregados</Chip>
              </ChipGroup>
              {status === 'error' ? (
                <EmptyState title="No pudimos cargar los pedidos" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />
              ) : status === 'loading' ? (
                <p className={styles.muted}>Cargando pedidos…</p>
              ) : (
                <DataTable
                  caption="Pedidos de alimentos"
                  columns={columns}
                  rows={orders}
                  rowKey={(o) => o.id}
                  onRowClick={open}
                  selectedKey={selectedId}
                  empty={view === 'pendientes' ? 'No hay pedidos por atender. Se actualiza solo cada 20 segundos.' : 'Aún no hay pedidos entregados.'}
                />
              )}
            </div>
          }
          aside={
            creating ? (
              <CounterOrder
                products={products}
                enabled={enabled}
                onCancel={() => setCreating(false)}
                onDone={(o) => {
                  setCreating(false);
                  setView('pendientes');
                  setOrders((list) => [...list.filter((x) => x.id !== o.id), o]);
                  setSelectedId(o.id);
                  void load();
                }}
              />
            ) : selected ? (
              <Panel title={`Orden ${selected.folio}`} id="editor" actions={<StatusBadge status={selected.status} />}>
                <StatusTracker status={selected.status} />
                <p className={styles.muted}>
                  {selected.pickupName} · {selected.counter ? 'mostrador' : 'web'} · recibida {when(selected.createdUtc)}
                </p>
                <ul className={styles.list}>
                  {selected.lines.map((l) => (
                    <li key={l.id} className={styles.row}>
                      <span>{l.name} × {l.quantity}</span>
                      <strong>{money(l.unitPrice * l.quantity)}</strong>
                    </li>
                  ))}
                  <li className={styles.row}>
                    <strong>Total</strong>
                    <strong>{money(selected.total)}</strong>
                  </li>
                </ul>
                {selected.notes && (
                  <p>
                    <strong>Notas:</strong> {selected.notes}
                  </p>
                )}
                {error && <FormAlert>{error}</FormAlert>}

                {selected.status === 'recibido' && (
                  <Button size="lg" fullWidth loading={busy} disabled={off} onClick={() => void act(selected, 'prep', (op) => advanceFoodOrder(selected, op, 'en_preparacion'))}>
                    Empezar preparación
                  </Button>
                )}
                {selected.status === 'en_preparacion' && (
                  <Button size="lg" fullWidth loading={busy} disabled={off} onClick={() => void act(selected, 'listo', (op) => advanceFoodOrder(selected, op, 'listo'))}>
                    Marcar como listo
                  </Button>
                )}
                {selected.status === 'listo' && !selected.paid && (
                  <div className={styles.subsection}>
                    <h3 className={styles.subTitle}>Registrar cobro</h3>
                    <ChipGroup label="Método de cobro">
                      {(['Tarjeta', 'Transferencia'] as const).map((m) => (
                        <Chip key={m} selected={method === m} onClick={() => setMethod(m)}>{m}</Chip>
                      ))}
                    </ChipGroup>
                    <TextField
                      label={method === 'Tarjeta' ? 'Folio de la terminal' : 'Referencia de la transferencia'}
                      hint="Obligatoria. No escribas números de tarjeta ni datos bancarios completos."
                      maxLength={REFERENCE_MAX}
                      value={reference}
                      onChange={(e) => setReference(e.target.value)}
                    />
                    <p className={styles.muted}>Confirma el cobro en la terminal o en el banco antes de registrarlo: aquí solo se anota. Importe exacto: {money(selected.total)}.</p>
                    <Button
                      size="lg"
                      fullWidth
                      loading={busy}
                      disabled={off || !reference.trim()}
                      onClick={() => void act(selected, `cobro-${method}-${reference.trim()}`, (op) => chargeFoodOrder(selected, op, method, reference))}
                    >
                      Registrar cobro de {money(selected.total)}
                    </Button>
                  </div>
                )}
                {selected.status === 'listo' && selected.paid && (
                  <>
                    <p className={styles.muted}>
                      Cobrado con {selected.chargeMethod?.toLowerCase()} · ref. {selected.chargeReference} · {selected.paidUtc ? when(selected.paidUtc) : ''}
                    </p>
                    <Button
                      size="lg"
                      fullWidth
                      loading={busy}
                      disabled={off}
                      onClick={() => window.confirm(`¿Entregar la orden ${selected.folio}? Se descuenta del inventario.`) && void act(selected, 'entrega', (op) => deliverFoodOrder(selected, op))}
                    >
                      Entregar
                    </Button>
                  </>
                )}
                {selected.status === 'entregado' && (
                  <p className={styles.muted}>
                    Entregada {selected.deliveredUtc ? when(selected.deliveredUtc) : ''} · cobrada con {selected.chargeMethod?.toLowerCase()} (ref. {selected.chargeReference}).
                  </p>
                )}
              </Panel>
            ) : (
              <Panel title="Pedido" id="editor">
                <p className={styles.muted}>Elige un pedido de la lista o crea una orden en mostrador.</p>
              </Panel>
            )
          }
        />
      </AdminBody>
    </>
  );
}
