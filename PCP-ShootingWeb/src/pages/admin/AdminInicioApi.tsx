import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import { ButtonLink, Chip, ChipGroup, KpiCard, KpiGrid, StatusBadge } from '@/components/ui';
import { longDay, money, when } from '@/features/admin/format';
import { listStock, type StockItem } from '@/features/admin/inventarioApi';
import { listOrders, type AdminOrderApi } from '@/features/admin/pedidosApi';
import { clubDay, incomeBetween, type IncomeSummary } from '@/features/admin/reportesApi';
import { STATE_VIEW, listReservationsByDate, type AdminReservation } from '@/features/admin/reservasAdminApi';
import { FREE_REWARD_LABEL } from '@/features/reservas/reservasApi';
import { ATTENDANCE_BADGE } from '@/features/llegadas/api';
import { AdminBody, Section } from '@/features/admin/ui';
import { useAuth } from '@/features/auth/AuthProvider';
import shared from './AdminShared.module.css';

type Data<T> = { value: T | null; error: boolean };
const empty = <T,>(): Data<T> => ({ value: null, error: false });

/** Periodo de «Ingresos» (por fecha de cobro). Por defecto «Todo»: el club quiere ver el acumulado. */
type Period = 'todo' | 'mes' | 'hoy';
const PERIODS: { id: Period; label: string; hint: string }[] = [
  { id: 'todo', label: 'Todo', hint: 'acumulado' },
  { id: 'mes', label: 'Este mes', hint: 'este mes' },
  { id: 'hoy', label: 'Hoy', hint: 'hoy' },
];
/** Primer día del periodo (null = desde el inicio, sin límite). */
const periodFrom = (p: Period, today: string) => (p === 'hoy' ? today : p === 'mes' ? `${today.slice(0, 8)}01` : null);

/** «reservas $X · tienda $Y…» (fuentes sin datos dicen «sin datos»; las de $0 se omiten). Pruebas de Clip aparte. */
function incomeHint(v: IncomeSummary, period: Period) {
  const detail = v.sources.filter((p) => p.amount === null || p.amount > 0).map((p) => `${p.label} ${p.amount !== null ? money(p.amount) : 'sin datos'}`);
  const label = PERIODS.find((x) => x.id === period)!.hint;
  const head = v.count !== null ? `${v.count} ${v.count === 1 ? 'cobro' : 'cobros'} ${label}` : `Cobrado ${label}`;
  const extra = [v.sandbox > 0 && `pruebas (no cuentan) ${money(v.sandbox)}`, v.unclassified > 0 && `sin clasificar ${money(v.unclassified)}`].filter(Boolean);
  return [head, ...detail, ...extra].join(' · ');
}

/** Inicio del panel con datos reales: reservas del día, pedidos, ingresos del día e inventario. */
export default function AdminInicioApi() {
  const { user } = useAuth();
  const isAdmin = user?.role === 'admin';
  const today = clubDay(new Date().toISOString());
  const [orders, setOrders] = useState<Data<AdminOrderApi[]>>(empty);
  // Ingresos por FECHA DE COBRO (una reserva pagada hoy para tirar en enero cuenta hoy): tienda, reservas, alimentos y CARTAQ.
  const [period, setPeriod] = useState<Period>('todo');
  const [income, setIncome] = useState<Data<IncomeSummary>>(empty);
  const [stock, setStock] = useState<Data<StockItem[]>>(empty);
  const [reservations, setReservations] = useState<Data<AdminReservation[]>>(empty);

  useEffect(() => {
    // Cada bloque carga por separado: si uno falla (o no hay permiso), los demás se muestran.
    listOrders().then((v) => setOrders({ value: v, error: false }), () => setOrders({ value: null, error: true }));
    // F02: reservas del día del club (Administrador y Recepción).
    listReservationsByDate(today).then((v) => setReservations({ value: v, error: false }), () => setReservations({ value: null, error: true }));
    if (isAdmin) {
      listStock().then((v) => setStock({ value: v, error: false }), () => setStock({ value: null, error: true }));
    }
  }, [isAdmin, today]);

  useEffect(() => {
    if (!isAdmin) return;
    let live = true;
    setIncome(empty);
    incomeBetween(periodFrom(period, today), today).then(
      (v) => live && setIncome({ value: v, error: false }),
      () => live && setIncome({ value: null, error: true }),
    );
    return () => void (live = false);
  }, [isAdmin, period, today]);

  const toCollect = orders.value?.filter((o) => o.status === 'pendiente_pago') ?? [];
  const toDeliver = orders.value?.filter((o) => o.status === 'pagado') ?? [];
  const alerts = stock.value?.filter((i) => i.active && (i.low || i.stock === 0)) ?? [];
  const todays = (reservations.value ?? []).filter((r) => r.state !== 'Vencida');
  const people = todays.reduce((n, r) => n + r.people, 0);
  const nameOf = (o: AdminOrderApi) => o.customerName || `Cliente ${o.customerId.slice(0, 8)}`;
  const show = <T,>(d: Data<T>, render: (v: T) => string) => (d.error ? 'Sin datos' : d.value == null ? '…' : render(d.value));

  return (
    <>
      <title>Inicio · Panel PCP</title>
      <AdminPageHeader
        title="Inicio"
        subtitle={`${longDay(today)} · resumen del día`}
        actions={
          <ButtonLink to="/" variant="secondary">
            Ver sitio
          </ButtonLink>
        }
      />
      <AdminBody>
        {isAdmin && (
          <ChipGroup label="Periodo de ingresos" className={shared.periodChips}>
            {PERIODS.map((p) => (
              <Chip key={p.id} selected={period === p.id} onClick={() => setPeriod(p.id)}>
                {p.label}
              </Chip>
            ))}
          </ChipGroup>
        )}
        <KpiGrid>
          {isAdmin && <KpiCard label={period === 'todo' ? 'Ingresos totales' : period === 'mes' ? 'Ingresos del mes' : 'Ingresos de hoy'} value={show(income, (v) => money(v.amount))} hint={show(income, (v) => incomeHint(v, period))} highlight />}
          <KpiCard label="Reservas de hoy" value={show(reservations, () => String(todays.length))} hint={show(reservations, () => `${people} ${people === 1 ? 'persona' : 'personas'} · sin vencidas`)} highlight={!isAdmin} />
          <KpiCard label="Pedidos por cobrar" value={show(orders, () => String(toCollect.length))} hint="Pendientes de pago" />
          {/* Administrador: 4 indicadores (los pedidos por entregar tienen su sección abajo). */}
          {!isAdmin && <KpiCard label="Pedidos por entregar" value={show(orders, () => String(toDeliver.length))} hint="Pagados, por recoger" />}
          {isAdmin && <KpiCard label="Alertas de inventario" value={show(stock, () => String(alerts.length))} hint={alerts.slice(0, 2).map((i) => i.name).join(', ') || 'Todo en orden'} />}
        </KpiGrid>

        <div className={shared.grid2}>
          <Section title="Pedidos por entregar" actions={<Link to="/admin/pedidos">Ver pedidos</Link>}>
            {orders.error ? (
              <p className={shared.muted}>No pudimos cargar los pedidos.</p>
            ) : toDeliver.length === 0 ? (
              <p className={shared.muted}>{orders.value ? 'No hay pedidos pagados pendientes de entrega.' : 'Cargando…'}</p>
            ) : (
              <ul className={shared.list}>
                {toDeliver.slice(0, 6).map((o) => (
                  <li key={o.id} className={shared.row}>
                    <span className={shared.stack}>
                      <strong>#{o.folio}</strong>
                      <span>
                        {nameOf(o)} · {when(o.createdAt)}
                      </span>
                    </span>
                    <strong>{money(o.total)}</strong>
                  </li>
                ))}
              </ul>
            )}
          </Section>

          {isAdmin ? (
            <Section title="Inventario por reponer" actions={<Link to="/admin/inventario">Ver inventario</Link>}>
              {stock.error ? (
                <p className={shared.muted}>No pudimos cargar el inventario.</p>
              ) : alerts.length === 0 ? (
                <p className={shared.muted}>{stock.value ? 'Todo en orden.' : 'Cargando…'}</p>
              ) : (
                <ul className={shared.list}>
                  {alerts.slice(0, 6).map((i) => (
                    <li key={i.id} className={shared.row}>
                      <span>{i.name}</span>
                      <strong>
                        {i.stock}
                        {i.min != null ? ` / mín. ${i.min}` : ''}
                      </strong>
                    </li>
                  ))}
                </ul>
              )}
            </Section>
          ) : (
            <Section title="Pedidos por cobrar">
              <p className={shared.muted}>{toCollect.length} pedidos esperan pago. Confírmalos en Pedidos al recibir el pago.</p>
            </Section>
          )}
        </div>

        <Section title="Reservas de hoy" actions={<Link to={`/admin/reservas?fecha=${today}`}>Ver reservas</Link>}>
          {reservations.error ? (
            <p className={shared.muted}>No pudimos cargar las reservas de hoy.</p>
          ) : !reservations.value ? (
            <p className={shared.muted}>Cargando…</p>
          ) : todays.length === 0 ? (
            <p className={shared.muted}>No hay reservas para hoy.</p>
          ) : (
            <>
              <ul className={shared.list}>
                {todays.slice(0, 8).map((r) => (
                  <li key={r.id} className={shared.row}>
                    <span className={shared.stack}>
                      <Link to={`/admin/reservas?fecha=${today}&reserva=${r.id}`}>
                        <strong>
                          {r.time} · {r.clientName}
                        </strong>
                      </Link>
                      <span>
                        {r.packageName} · {r.people} {r.people === 1 ? 'persona' : 'personas'}
                      </span>
                    </span>
                    <span className={shared.badges}>
                      {r.freeReward ? <StatusBadge tone="success">{FREE_REWARD_LABEL}</StatusBadge> : <StatusBadge status={STATE_VIEW[r.state].status} />}
                      {r.attendance && r.attendance !== 'Pendiente' && <StatusBadge status={ATTENDANCE_BADGE[r.attendance]} />}
                    </span>
                  </li>
                ))}
              </ul>
              {todays.length > 8 && (
                <p className={shared.muted}>
                  Y {todays.length - 8} más. <Link to={`/admin/reservas?fecha=${today}`}>Ver todas</Link>
                </p>
              )}
            </>
          )}
        </Section>
      </AdminBody>
    </>
  );
}
