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
  REASON_MAX,
  REFERENCE_MAX,
  advanceFoodOrder,
  chargeFoodOrder,
  createCounterFoodOrder,
  deliverFoodOrder,
  isDisabledError,
  listFoodOrders,
  listPendingFoodOrders,
  isOpenOrder,
  ordersEnabled,
  resolveNotCollected,
  closeForShortage,
  reportShortage,
  resolveShortage,
  type ShortageCloseLine,
  type ApiFoodOrder,
  type ChargeMethod,
} from '@/features/alimentos/ordenesApi';
import { StatusTracker } from '@/features/alimentos/StatusTracker';
import { useAuth } from '@/features/auth/AuthProvider';
import { canCharge } from '@/features/auth/types';
import { ApiError } from '@/lib/api';
import styles from './AdminShared.module.css';
import { confirmDialog } from '@/lib/confirm';

type View = 'cobro' | 'pendientes' | 'entregados' | 'no_recogidos' | 'faltantes' | 'vencidas';
const REFRESH_MS = 20 * 1000;

const errorText = (e: unknown, fallback: string) =>
  isDisabledError(e) ? DISABLED_TEXT : e instanceof ApiError ? (e.status === 409 ? `${e.message.replace(/\.?$/, '.')} Recargamos la orden.` : e.message) : fallback;

/** Qué toca hacer con la orden (para la columna «Siguiente paso»). */
function nextStep(o: ApiFoodOrder): string {
  if (o.status === 'no_recogido' || o.status === 'cerrada_faltante') return 'Cerrada';
  // F44: se cobra antes de preparar (web con Clip; mostrador con la terminal).
  if (o.status === 'pendiente_pago') return o.counter ? 'Cobrar con terminal' : 'Esperando pago en línea';
  if (o.status === 'vencida') return 'Vencida (sin pago)';
  if (o.hasOpenShortages) return 'Resolver faltante';
  if (o.status === 'recibido') return 'Preparar';
  if (o.status === 'en_preparacion') return 'Marcar listo';
  if (o.status === 'listo') return o.paid ? 'Entregar' : 'Cobrar';
  return '—';
}

/**
 * A03 · Cerrar como no recogida: por cada producto se decide cuántas unidades se tiran (merma) y cuántas regresan al
 * inventario (si el producto sigue en buen estado). Motivo obligatorio. El pago no cambia.
 */
function NotCollectedForm({ order, busy, disabled, onCancel, onConfirm }: { order: ApiFoodOrder; busy: boolean; disabled: boolean; onCancel: () => void; onConfirm: (reason: string, waste: Record<string, number>) => void }) {
  const [reason, setReason] = useState('');
  const [waste, setWaste] = useState<Record<string, number>>(() => Object.fromEntries(order.lines.map((l) => [l.id, 0])));
  const totalWaste = order.lines.reduce((s, l) => s + (waste[l.id] ?? 0), 0);
  const totalUnits = order.lines.reduce((s, l) => s + l.quantity, 0);
  return (
    <div className={styles.subsection}>
      <h3 className={styles.subTitle}>Cerrar como no recogido</h3>
      <p className={styles.muted}>
        Por cada producto indica cuántas piezas <strong>se tiran (merma)</strong>; el resto <strong>regresa al inventario</strong> (solo si sigue en buen estado, p. ej. refrescos cerrados). El pago no cambia{order.paid ? ' (ya cobrado, no se reembolsa aquí)' : ''}.
      </p>
      <ul className={styles.list}>
        {order.lines.map((l) => {
          const w = waste[l.id] ?? 0;
          return (
            <li key={l.id} className={styles.row}>
              <span className={styles.stack}>
                <strong>{l.name} × {l.quantity}</strong>
                <span>Merma: {w} · Regresan al inventario: {l.quantity - w}</span>
              </span>
              <QuantityStepper label={`Merma de ${l.name}`} value={w} min={0} max={l.quantity} onChange={(v) => setWaste((m) => ({ ...m, [l.id]: v }))} />
            </li>
          );
        })}
      </ul>
      <TextareaField label="Motivo" placeholder="El cliente no regresó por su pedido" rows={2} maxLength={REASON_MAX} value={reason} onChange={(e) => setReason(e.target.value)} />
      <p className={styles.muted}>
        Resumen: <strong>{totalWaste}</strong> pieza{totalWaste === 1 ? '' : 's'} a merma y <strong>{totalUnits - totalWaste}</strong> de regreso al inventario. No se puede deshacer.
      </p>
      <Button size="lg" fullWidth variant="dark" loading={busy} disabled={disabled || !reason.trim()} onClick={() => onConfirm(reason, waste)}>
        Cerrar como no recogido
      </Button>
      <Button variant="text" disabled={busy} onClick={onCancel}>
        Cancelar
      </Button>
    </div>
  );
}

/** B06 · reportar que falta producto en una partida (Barra, Recepción o Administración). */
function ShortageReportForm({ order, busy, disabled, onCancel, onConfirm }: { order: ApiFoodOrder; busy: boolean; disabled: boolean; onCancel: () => void; onConfirm: (lineId: string, qty: number, reason: string) => void }) {
  const free = order.lines.filter((l) => !order.shortages.some((s) => s.open && s.lineId === l.id));
  const [lineId, setLineId] = useState(free[0]?.id ?? '');
  const line = free.find((l) => l.id === lineId);
  const [qty, setQty] = useState(1);
  const [reason, setReason] = useState('');
  return (
    <div className={styles.subsection}>
      <h3 className={styles.subTitle}>Reportar faltante</h3>
      {free.length === 0 ? (
        <p className={styles.muted}>Todas las partidas ya tienen un faltante abierto.</p>
      ) : (
        <>
          <ChipGroup label="Producto que falta">
            {free.map((l) => (
              <Chip key={l.id} selected={lineId === l.id} onClick={() => { setLineId(l.id); setQty(1); }}>
                {l.name} × {l.quantity}
              </Chip>
            ))}
          </ChipGroup>
          {line && (
            <div className={styles.row}>
              <span>Piezas que faltan</span>
              <QuantityStepper label={`Piezas que faltan de ${line.name}`} value={qty} min={1} max={line.quantity} onChange={setQty} />
            </div>
          )}
          <TextareaField label="Motivo" placeholder="Se terminó el producto en barra" rows={2} maxLength={REASON_MAX} value={reason} onChange={(e) => setReason(e.target.value)} />
          <p className={styles.muted}>Mientras el faltante esté abierto la orden no se puede marcar lista, cobrar ni entregar. El cliente ve que falta un producto.</p>
          <Button size="lg" fullWidth variant="dark" loading={busy} disabled={disabled || !line || !reason.trim()} onClick={() => onConfirm(lineId, qty, reason)}>
            Reportar faltante
          </Button>
        </>
      )}
      <Button variant="text" disabled={busy} onClick={onCancel}>
        Cancelar
      </Button>
    </div>
  );
}

/**
 * B06 · cerrar sin cobrar por faltante (Recepción o Administración, orden sin pago). Cada partida reparte exactamente su
 * cantidad entre merma (se tira), reintegrada (vuelve libre al inventario) y sin existencia (ya no había).
 */
function ShortageCloseForm({ order, busy, disabled, onCancel, onConfirm }: { order: ApiFoodOrder; busy: boolean; disabled: boolean; onCancel: () => void; onConfirm: (reason: string, lines: ShortageCloseLine[]) => void }) {
  const missing = (lineId: string) => order.shortages.filter((s) => s.open && s.lineId === lineId).reduce((n, s) => n + s.quantity, 0);
  const [split, setSplit] = useState<Record<string, { waste: number; noStock: number }>>(() =>
    Object.fromEntries(order.lines.map((l) => [l.id, { waste: 0, noStock: Math.min(missing(l.id), l.quantity) }])),
  );
  const [reason, setReason] = useState('');
  const lines: ShortageCloseLine[] = order.lines.map((l) => {
    const s = split[l.id] ?? { waste: 0, noStock: 0 };
    return { detailId: l.id, waste: s.waste, noStock: s.noStock, returned: l.quantity - s.waste - s.noStock };
  });
  const invalid = lines.some((l) => l.returned < 0);
  const reported = lines.filter((l) => missing(l.detailId) > 0);
  const nothing = !reported.some((l) => l.waste + l.noStock > 0);
  const set = (id: string, patch: Partial<{ waste: number; noStock: number }>) => setSplit((m) => ({ ...m, [id]: { ...(m[id] ?? { waste: 0, noStock: 0 }), ...patch } }));
  return (
    <div className={styles.subsection}>
      <h3 className={styles.subTitle}>Cerrar sin cobrar por faltante</h3>
      <p className={styles.muted}>
        Reparte cada producto: <strong>sin existencia</strong> (ya no había en inventario), <strong>merma</strong> (se tira) y el resto <strong>regresa libre al inventario</strong>. La orden se cierra sin cobro. No se puede deshacer.
      </p>
      <ul className={styles.list}>
        {order.lines.map((l, i) => {
          const s = split[l.id] ?? { waste: 0, noStock: 0 };
          const left = lines[i]!.returned;
          return (
            <li key={l.id} className={styles.stack}>
              <strong>
                {l.name} × {l.quantity}
                {missing(l.id) > 0 ? ` · faltan ${missing(l.id)}` : ''}
              </strong>
              <div className={styles.row}>
                <span>Sin existencia</span>
                <QuantityStepper label={`Sin existencia de ${l.name}`} value={s.noStock} min={0} max={l.quantity - s.waste} onChange={(v) => set(l.id, { noStock: v })} />
              </div>
              <div className={styles.row}>
                <span>Merma</span>
                <QuantityStepper label={`Merma de ${l.name}`} value={s.waste} min={0} max={l.quantity - s.noStock} onChange={(v) => set(l.id, { waste: v })} />
              </div>
              <span>Regresan al inventario: {left}</span>
            </li>
          );
        })}
      </ul>
      <TextareaField label="Motivo" placeholder="No hubo forma de reponer el producto" rows={2} maxLength={REASON_MAX} value={reason} onChange={(e) => setReason(e.target.value)} />
      {nothing && <p className={styles.muted}>Indica merma o piezas sin existencia en al menos un producto con faltante.</p>}
      <Button size="lg" fullWidth variant="dark" loading={busy} disabled={disabled || invalid || nothing || !reason.trim()} onClick={() => onConfirm(reason, lines)}>
        Cerrar sin cobrar
      </Button>
      <Button variant="text" disabled={busy} onClick={onCancel}>
        Cancelar
      </Button>
    </div>
  );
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
                  <strong>{p.name}{p.adultsOnly ? " · +18" : ""}</strong>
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
      {lines.some((l) => l.p.adultsOnly) && (
        <FormAlert inline>Incluye productos +18: verifica la identificación oficial de quien compra antes de entregar (el sistema no lo registra).</FormAlert>
      )}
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
 * Panel → Alimentos → Pedidos (A01 + F44, docs/ORDENES-ALIMENTOS.md): bandeja de órdenes web y de mostrador.
 * F44 (28 dic): Pendiente de pago → (cobro con tarjeta: web con Clip, mostrador con la terminal) → Recibido → En preparación
 * → Listo → Entregado (descuenta inventario). Si no se paga a tiempo → Vencida. Cola «Por cobrar» separada de la de cocina;
 * Barra no ve las pendientes de pago. Órdenes anteriores sin plazo: se cobran en Listo, como antes.
 */
export function AdminOrdenesAlimentos({ tabs }: { tabs: ReactNode }) {
  // Barra (A04): prepara, entrega y cierra no recogidos; no cobra ni crea órdenes de mostrador.
  const { user } = useAuth();
  const charge = canCharge(user?.role);
  const [view, setView] = useState<View>('pendientes');
  /** F44: órdenes esperando pago (para el indicador «Por cobrar»). */
  const [toCollect, setToCollect] = useState(0);
  const [closing, setClosing] = useState(false);
  // B06: formulario abierto (reportar faltante o cerrar por faltante) y motivo de la reposición.
  const [shortageMode, setShortageMode] = useState<'report' | 'close' | null>(null);
  const [restockReason, setRestockReason] = useState<Record<string, string>>({});
  const [orders, setOrders] = useState<ApiFoodOrder[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [creating, setCreating] = useState(false);
  const [enabled, setEnabled] = useState<boolean | null>(null);
  const [products, setProducts] = useState<FoodProduct[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  // Solo tarjeta (decisión del cliente, 28 dic).
  const method: ChargeMethod = 'Tarjeta';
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
      // F44: la cola de cobro (pendientes de pago) va aparte de la de cocina; se atienden las más antiguas primero.
      const oldestFirst = (l: ApiFoodOrder[]) => [...l].sort((a, b) => a.createdUtc.localeCompare(b.createdUtc));
      const list =
        view === 'pendientes'
          ? await listPendingFoodOrders(false)
          : view === 'cobro'
            ? oldestFirst((await listFoodOrders('pendiente_pago')).items)
            : (await listFoodOrders(view === 'entregados' ? 'entregado' : view === 'faltantes' ? 'cerrada_faltante' : view === 'vencidas' ? 'vencida' : 'no_recogido')).items;
      setOrders(list);
      if (charge) void listFoodOrders('pendiente_pago').then((r) => setToCollect(r.total), () => undefined);
      setStatus('ready');
      return list;
    } catch (e) {
      setLoadError(e instanceof ApiError ? e.message : 'No pudimos cargar los pedidos.');
      setStatus('error');
      return null;
    }
  }, [view, charge]);

  useEffect(() => {
    setStatus('loading');
    void load();
  }, [load]);
  // La bandeja se actualiza sola (llegan pedidos web).
  useEffect(() => {
    if (view !== 'pendientes' && view !== 'cobro') return;
    const t = window.setInterval(() => void load(), REFRESH_MS);
    return () => window.clearInterval(t);
  }, [view, load]);
  useEffect(() => {
    void ordersEnabled(charge).then(setEnabled);
    // La carta con existencias solo se usa para la orden de mostrador (Barra no tiene acceso a productos).
    if (charge) void listFoodProducts().then(setProducts, () => setProducts([]));
  }, [charge]);

  const selected = orders.find((o) => o.id === selectedId) ?? null;
  useEffect(() => {
    setError(null);
    setReference('');
    setClosing(false);
    setShortageMode(null);
    setRestockReason({});
  }, [selectedId]);

  const kpis = useMemo(
    () => ({
      recibido: orders.filter((o) => o.status === 'recibido').length,
      prep: orders.filter((o) => o.status === 'en_preparacion').length,
      // Órdenes anteriores (sin plazo) que se cobran en Listo.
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
      if (!isOpenOrder(updated)) setClosing(false);
      setShortageMode(null);
      if (action.startsWith('repuesto')) setRestockReason({});
      if (!isOpenOrder(updated) && view === 'pendientes') {
        setOrders((list) => list.filter((x) => x.id !== updated.id));
        setSelectedId(null);
      }
      // F44: cobrada en la cola de cobro → pasa a cocina (se abre ahí para empezar a prepararla).
      if (view === 'cobro' && updated.status !== 'pendiente_pago') {
        setView('pendientes');
        setSelectedId(updated.id);
      }
      if (action === 'cobro') setReference('');
      if (charge) void listFoodProducts().then(setProducts, () => undefined);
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
          {o.status === 'pendiente_pago' && o.paymentDueUtc && <span>Vence {when(o.paymentDueUtc)}</span>}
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
          {o.hasOpenShortages && <StatusBadge tone="warning">Faltante</StatusBadge>}
          {o.status !== 'entregado' && o.status !== 'cerrada_faltante' && o.status !== 'pendiente_pago' && o.status !== 'vencida' && (o.paid ? <StatusBadge tone="info">Pagado</StatusBadge> : <StatusBadge tone="danger">Sin pagar</StatusBadge>)}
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
        subtitle="Pedidos de la carta: cobrar, preparar y entregar"
        actions={
          <>
            <ButtonLink to="/alimentos" variant="secondary" target="_blank">Ver carta</ButtonLink>
            {charge && (
              <Button iconStart={<IconPlus size={16} />} onClick={() => { setSelectedId(null); setCreating(true); revealEditor(); }}>
                Orden en mostrador
              </Button>
            )}
          </>
        }
      />
      <AdminBody>
        {tabs}
        {off && (
          <DemoNote>
            {DISABLED_TEXT} Puedes ver las órdenes, pero crear, preparar, cobrar y entregar responde «no habilitado» hasta que se active el módulo.
          </DemoNote>
        )}
        <KpiGrid>
          {charge ? (
            <KpiCard label="Por cobrar" value={String(toCollect)} hint="Esperando pago con tarjeta" highlight={toCollect > 0} />
          ) : (
            <KpiCard label="Listos por cobrar" value={String(kpis.cobrar)} />
          )}
          <KpiCard label="Recibidos" value={String(kpis.recibido)} highlight={kpis.recibido > 0} />
          <KpiCard label="En preparación" value={String(kpis.prep)} />
          <KpiCard label="Listos por entregar" value={String(kpis.entregar)} />
        </KpiGrid>
        <Split
          main={
            <div className={styles.subsection}>
              <ChipGroup label="Ver">
                {charge && (
                  <Chip selected={view === 'cobro'} onClick={() => setView('cobro')}>
                    Por cobrar{toCollect ? ` (${toCollect})` : ''}
                  </Chip>
                )}
                <Chip selected={view === 'pendientes'} onClick={() => setView('pendientes')}>En cocina</Chip>
                <Chip selected={view === 'entregados'} onClick={() => setView('entregados')}>Entregados</Chip>
                <Chip selected={view === 'no_recogidos'} onClick={() => setView('no_recogidos')}>No recogidos</Chip>
                <Chip selected={view === 'faltantes'} onClick={() => setView('faltantes')}>Cerradas por faltante</Chip>
                {charge && <Chip selected={view === 'vencidas'} onClick={() => setView('vencidas')}>Vencidas</Chip>}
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
                  empty={view === 'cobro' ? 'No hay pedidos esperando pago. Se actualiza solo cada 20 segundos.' : view === 'vencidas' ? 'No hay pedidos vencidos.' : view === 'pendientes' ? 'No hay pedidos en cocina. Se actualiza solo cada 20 segundos.' : view === 'entregados' ? 'Aún no hay pedidos entregados.' : view === 'faltantes' ? 'No hay pedidos cerrados por faltante.' : 'No hay pedidos cerrados como no recogidos.'}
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
                  // F44: la orden de mostrador nace esperando el cobro con la terminal.
                  setView(o.status === 'pendiente_pago' ? 'cobro' : 'pendientes');
                  setOrders((list) => [...list.filter((x) => x.id !== o.id), o]);
                  setSelectedId(o.id);
                  void load();
                }}
              />
            ) : selected ? (
              <Panel title={`Orden ${selected.folio}`} id="editor" actions={<StatusBadge status={selected.status} />}>
                {selected.status === 'no_recogido' || selected.status === 'cerrada_faltante' || selected.status === 'pendiente_pago' || selected.status === 'vencida' ? null : (
                  <StatusTracker status={selected.status} />
                )}
                <p className={styles.muted}>
                  {selected.pickupName} · {selected.counter ? 'mostrador' : 'web'} · recibida {when(selected.createdUtc)}
                </p>
                <ul className={styles.list}>
                  {selected.lines.map((l) => (
                    <li key={l.id} className={styles.row}>
                      <span className={styles.stack}>
                        <span>{l.name} × {l.quantity}</span>
                        {selected.status === 'no_recogido' && (
                          <span>Merma: {l.waste} · Regresaron al inventario: {l.returned}</span>
                        )}
                        {selected.status === 'cerrada_faltante' && (
                          <span>Sin existencia: {l.noStock} · Merma: {l.waste} · Regresaron: {l.returned}</span>
                        )}
                      </span>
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

                {selected.shortages.length > 0 && (
                  <div className={styles.subsection}>
                    <h3 className={styles.subTitle}>Faltantes</h3>
                    <ul className={styles.list}>
                      {selected.shortages.map((s) => (
                        <li key={s.id} className={styles.stack}>
                          <strong>
                            {selected.lines.find((l) => l.id === s.lineId)?.name ?? 'Producto'} · faltan {s.quantity}
                          </strong>
                          <span>
                            {when(s.reportedUtc)} · {s.reason}
                          </span>
                          {s.open ? (
                            <StatusBadge tone="warning">Abierto</StatusBadge>
                          ) : (
                            <span>{s.closedWithOrder ? 'Cerrado con la orden' : `Repuesto ${s.resolvedUtc ? when(s.resolvedUtc) : ''}${s.resolution ? ` · ${s.resolution}` : ''}`}</span>
                          )}
                          {s.open && charge && isOpenOrder(selected) && !shortageMode && (
                            <div className={styles.stack}>
                              <TextField label="¿Cómo se repuso?" placeholder="Llegó producto del almacén" maxLength={REASON_MAX} value={restockReason[s.id] ?? ''} onChange={(e) => setRestockReason((m) => ({ ...m, [s.id]: e.target.value }))} />
                              <Button
                                variant="secondary"
                                loading={busy}
                                disabled={off || !(restockReason[s.id] ?? '').trim()}
                                onClick={() => void act(selected, `repuesto-${s.id}-${(restockReason[s.id] ?? '').trim()}`, (op) => resolveShortage(selected, op, s.id, restockReason[s.id] ?? ''))}
                              >
                                Marcar como repuesto
                              </Button>
                            </div>
                          )}
                        </li>
                      ))}
                    </ul>
                    {selected.hasOpenShortages && isOpenOrder(selected) && (
                      <FormAlert inline>
                        Falta producto: no se puede marcar lista, cobrar ni entregar hasta reponerlo{charge ? (selected.paid ? '. Ya está pagada: el cobro se conserva al reponer.' : ' o cerrarla sin cobrar.') : '. Avisa a Recepción para reponerlo o cerrarla.'}
                      </FormAlert>
                    )}
                  </div>
                )}
                {selected.status === 'cerrada_faltante' && (
                  <p className={styles.muted}>
                    Cerrada sin cobrar por faltante {selected.closedShortageUtc ? when(selected.closedShortageUtc) : ''}
                    {selected.closedShortageReason ? ` · Motivo: ${selected.closedShortageReason}` : ''}.
                  </p>
                )}
                {shortageMode === 'report' && (
                  <ShortageReportForm
                    order={selected}
                    busy={busy}
                    disabled={off}
                    onCancel={() => setShortageMode(null)}
                    onConfirm={(lineId, qty, reason) => void act(selected, `faltante-${lineId}-${qty}-${reason.trim()}`, (op) => reportShortage(selected, op, lineId, qty, reason))}
                  />
                )}
                {shortageMode === 'close' && (
                  <ShortageCloseForm
                    order={selected}
                    busy={busy}
                    disabled={off}
                    onCancel={() => setShortageMode(null)}
                    onConfirm={(reason, lines) => {
                      const key = `cierre-faltante-${reason.trim()}-${lines.map((l) => `${l.detailId}:${l.waste}:${l.noStock}`).join(',')}`;
                      void act(selected, key, (op) => closeForShortage(selected, op, reason, lines));
                    }}
                  />
                )}

                {selected.status === 'recibido' && !closing && !shortageMode && (
                  <Button size="lg" fullWidth loading={busy} disabled={off} onClick={() => void act(selected, 'prep', (op) => advanceFoodOrder(selected, op, 'en_preparacion'))}>
                    Empezar preparación
                  </Button>
                )}
                {selected.status === 'en_preparacion' && !closing && !shortageMode && !selected.hasOpenShortages && (
                  <Button size="lg" fullWidth loading={busy} disabled={off} onClick={() => void act(selected, 'listo', (op) => advanceFoodOrder(selected, op, 'listo'))}>
                    Marcar como listo
                  </Button>
                )}
                {selected.status === 'listo' && !selected.paid && !selected.paymentDueUtc && !charge && !selected.hasOpenShortages && (
                  <FormAlert inline>Falta registrar el cobro: lo hace Recepción o Administración. Después podrás entregarla.</FormAlert>
                )}
                {/* F44: pendiente de pago. Web = la paga el cliente con Clip (no se cobra a mano); mostrador = terminal antes de preparar. */}
                {selected.status === 'pendiente_pago' && !selected.counter && (
                  <FormAlert inline>
                    Esperando que el cliente pague en línea con tarjeta{selected.paymentDueUtc ? ` (vence ${when(selected.paymentDueUtc)})` : ''}. Pasa sola a «Recibido» al
                    confirmarse el pago; una orden web no se cobra en mostrador.
                  </FormAlert>
                )}
                {selected.status === 'pendiente_pago' && selected.counter && !charge && (
                  <FormAlert inline>Falta cobrarla con la terminal: lo hace Recepción o Administración antes de prepararla.</FormAlert>
                )}
                {selected.status === 'vencida' && (
                  <p className={styles.muted}>
                    Venció sin pago{selected.paymentDueUtc ? ` (plazo: ${when(selected.paymentDueUtc)})` : ''}. Se liberó lo apartado y no hay cobro.
                  </p>
                )}
                {((selected.status === 'pendiente_pago' && selected.counter) || (selected.status === 'listo' && !selected.paid && !selected.paymentDueUtc)) &&
                  charge && !closing && !shortageMode && !selected.hasOpenShortages && (
                  <div className={styles.subsection}>
                    <h3 className={styles.subTitle}>{selected.status === 'pendiente_pago' ? 'Cobrar antes de preparar' : 'Registrar cobro'}</h3>
                    {selected.status === 'pendiente_pago' && selected.paymentDueUtc && (
                      <p className={styles.muted}>Cóbrala con la terminal antes de {when(selected.paymentDueUtc)}; si no, la orden vence y se libera.</p>
                    )}
                    <TextField
                      label="Folio de la terminal (pago con tarjeta)"
                      hint="Obligatoria. No escribas números de tarjeta ni datos bancarios completos."
                      maxLength={REFERENCE_MAX}
                      value={reference}
                      onChange={(e) => setReference(e.target.value)}
                    />
                    <p className={styles.muted}>Confirma el cobro en la terminal antes de registrarlo: aquí solo se anota. Importe exacto: {money(selected.total)}.</p>
                    <Button
                      size="lg"
                      fullWidth
                      loading={busy}
                      disabled={off || !reference.trim()}
                      onClick={() => void act(selected, `cobro-${method}-${reference.trim()}`, (op) => chargeFoodOrder(selected, op, method, reference))}
                    >
                      {selected.status === 'pendiente_pago' ? `Registrar cobro de ${money(selected.total)} y enviar a cocina` : `Registrar cobro de ${money(selected.total)}`}
                    </Button>
                  </div>
                )}
                {selected.status === 'listo' && selected.paid && !closing && !shortageMode && !selected.hasOpenShortages && (
                  <>
                    <p className={styles.muted}>
                      Cobrado con {selected.chargeMethod?.toLowerCase()}
                      {selected.chargeReference ? ` · ref. ${selected.chargeReference}` : ''} · {selected.paidUtc ? when(selected.paidUtc) : ''}
                    </p>
                    <Button
                      size="lg"
                      fullWidth
                      loading={busy}
                      disabled={off}
                      onClick={async () => {
                        const ok = await confirmDialog({ title: `¿Entregar la orden ${selected.folio}?`, message: 'Se descuenta del inventario.', confirmLabel: 'Entregar' });
                        if (ok) void act(selected, 'entrega', (op) => deliverFoodOrder(selected, op));
                      }}
                    >
                      Entregar
                    </Button>
                  </>
                )}
                {selected.status === 'entregado' && (
                  <p className={styles.muted}>
                    Entregada {selected.deliveredUtc ? when(selected.deliveredUtc) : ''} · cobrada con {selected.chargeMethod?.toLowerCase()}
                    {selected.chargeReference ? ` (ref. ${selected.chargeReference})` : ''}.
                  </p>
                )}
                {selected.status === 'no_recogido' && (
                  <p className={styles.muted}>
                    Cerrada como no recogida {selected.notCollectedUtc ? when(selected.notCollectedUtc) : ''}
                    {selected.notCollectedReason ? ` · Motivo: ${selected.notCollectedReason}` : ''}
                    {selected.paid ? ' · El cobro se conserva.' : ' · Sin cobro.'}
                  </p>
                )}
                {isOpenOrder(selected) &&
                  (closing ? (
                    <NotCollectedForm
                      order={selected}
                      busy={busy}
                      disabled={off}
                      onCancel={() => setClosing(false)}
                      onConfirm={(reason, waste) => {
                        const lines = selected.lines.map((l) => ({ detailId: l.id, waste: waste[l.id] ?? 0, returned: l.quantity - (waste[l.id] ?? 0) }));
                        // Misma decisión = misma operación (reintento seguro); otra decisión = operación nueva.
                        const key = `nc-${reason.trim()}-${lines.map((l) => `${l.detailId}:${l.waste}`).join(',')}`;
                        void act(selected, key, (op) => resolveNotCollected(selected, op, reason, lines));
                      }}
                    />
                  ) : shortageMode ? null : (
                    <div className={styles.stack}>
                      <Button variant="text" disabled={busy || off} onClick={() => setShortageMode('report')}>
                        Reportar faltante…
                      </Button>
                      {charge && selected.hasOpenShortages && !selected.paid && (
                        <Button variant="text" disabled={busy || off} onClick={() => setShortageMode('close')}>
                          Cerrar sin cobrar por faltante…
                        </Button>
                      )}
                      {!selected.hasOpenShortages && (
                        <Button variant="text" disabled={busy || off} onClick={() => setClosing(true)}>
                          Marcar como no recogido…
                        </Button>
                      )}
                    </div>
                  ))}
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
