import { useEffect, useMemo, useState, type ReactNode } from 'react';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import { Button, Chip, ChipGroup, DataTable, EmptyState, FormAlert, KpiCard, KpiGrid, StatusBadge, TextField, type Column } from '@/components/ui';
import { IconDownload } from '@/components/icons/icons';
import { BarChart } from '@/features/admin/BarChart';
import { STATE_VIEW } from '@/features/admin/reservasAdminApi';
import {
  activeMembershipsCount,
  cartaqReport,
  lastDayOfVigencia,
  CARTAQ_ORIGIN,
  CARTAQ_STATE,
  type CartaqFilters,
  clubDay,
  dailySeries,
  downloadReportCsv,
  eventsReport,
  foodOrdersReport,
  foodReport,
  membershipsReport,
  ordersReport,
  paymentsReport,
  reservationsReport,
  stockReport,
  type FoodOrderDateBase,
  type FoodOrderFilters,
  type FoodOrderRow,
  type AttendanceState,
  type EventReportState,
  type ReservationFilters,
  type ReservationRow,
  type ReportKind,
} from '@/features/admin/reportesApi';
import { money, shortDayYear, when } from '@/features/admin/format';
import { formatNumber } from '@/features/clientes/api';
import { AdminBody, DemoNote, Section } from '@/features/admin/ui';
import { folioOf } from '@/features/tienda/api';
import { ApiError } from '@/lib/api';
import styles from './AdminShared.module.css';

type Cat = ReportKind;
const CATS: { id: Cat; label: string; api: boolean }[] = [
  { id: 'pedidos', label: 'Ventas de tienda', api: true },
  { id: 'pagos', label: 'Ingresos (pagos)', api: true },
  { id: 'membresias', label: 'Membresías', api: true },
  { id: 'inventario', label: 'Inventario', api: true },
  { id: 'reservas', label: 'Reservas', api: true },
  { id: 'ordenes-alimentos', label: 'Pedidos de alimentos', api: true },
  { id: 'alimentos', label: 'Alimentos en pedidos de tienda', api: true },
  { id: 'eventos', label: 'Eventos', api: true },
  { id: 'cartaq', label: 'CARTAQ', api: true },
];
const CARTAQ_ORIGINS: { id: CartaqFilters['origen']; label: string }[] = [
  { id: '', label: 'Todo' },
  { id: 'ContratacionV1', label: 'Contrataciones en línea' },
  { id: 'Historica', label: 'Membresías anteriores' },
];
const CARTAQ_ENVS: { id: CartaqFilters['entorno']; label: string }[] = [
  { id: '', label: 'Todos' },
  { id: 'Production', label: 'Producción (cobros reales)' },
  { id: 'Sandbox', label: 'Pruebas (Sandbox)' },
];
const ORDER_STATE = ['Pendiente de pago', 'Pagado', 'Recogido', 'Cancelado'];
const PAYMENT_STATE = ['Pendiente', 'Confirmado', 'Rechazado', 'Cancelado'];
const CATEGORY = ['Artículo', 'Alimento', 'Playera', 'Catálogo de armas', 'Consumible'];
const FOOD_BASES: { id: FoodOrderDateBase; label: string; hint: string }[] = [
  { id: 'Creacion', label: 'Fecha del pedido', hint: 'pedidos hechos en el periodo' },
  { id: 'Cobro', label: 'Fecha de cobro', hint: 'cobros registrados en el periodo' },
  { id: 'Entrega', label: 'Fecha de entrega', hint: 'entregas en el periodo' },
  { id: 'NoRecogido', label: 'Fecha de cierre (no recogidos)', hint: 'pedidos cerrados como no recogidos en el periodo' },
  { id: 'CierrePorFaltante', label: 'Fecha de cierre (faltante)', hint: 'pedidos cerrados sin cobrar por faltante en el periodo' },
];
const FOOD_STATES: { id: FoodOrderFilters['estado']; label: string }[] = [
  { id: '', label: 'Todos' },
  { id: 'PendientePago', label: 'Pendiente de pago' },
  { id: 'Vencida', label: 'Vencida' },
  { id: 'Recibido', label: 'Recibido' },
  { id: 'EnPreparacion', label: 'En preparación' },
  { id: 'Listo', label: 'Listo' },
  { id: 'Entregado', label: 'Entregado' },
  { id: 'NoRecogido', label: 'No recogido' },
  { id: 'CerradaPorFaltante', label: 'Cerrada por faltante' },
];
const FOOD_BADGE: Record<FoodOrderRow['estado'], 'pendiente_pago' | 'vencida' | 'recibido' | 'en_preparacion' | 'listo' | 'entregado' | 'no_recogido' | 'cerrada_faltante'> = {
  PendientePago: 'pendiente_pago',
  Vencida: 'vencida',
  Recibido: 'recibido',
  EnPreparacion: 'en_preparacion',
  Listo: 'listo',
  Entregado: 'entregado',
  NoRecogido: 'no_recogido',
  CerradaPorFaltante: 'cerrada_faltante',
};
/** R08: filtros de pago y de asistencia, independientes. */
const PAY_STATES: { id: ReservationFilters['estado']; label: string }[] = [
  { id: '', label: 'Todos' },
  { id: 'PendientePago', label: 'Pendiente de pago' },
  { id: 'Pagada', label: 'Pagada' },
  { id: 'Vencida', label: 'Vencida' },
];
const RES_DATE_BASES: { id: NonNullable<ReservationFilters['fecha']>; label: string }[] = [
  { id: 'Actividad', label: 'Día de la actividad' },
  { id: 'Pago', label: 'Día del cobro' },
];
const ATTENDANCE: { id: ReservationFilters['estadoAsistencia']; label: string }[] = [
  { id: '', label: 'Todas' },
  { id: 'Pendiente', label: 'Sin registrar' },
  { id: 'Utilizada', label: 'Asistió' },
  { id: 'NoAsistio', label: 'No asistió' },
];
const ATTENDANCE_BADGE: Record<AttendanceState, 'asistencia_pendiente' | 'asistio' | 'no_asistio'> = {
  Pendiente: 'asistencia_pendiente',
  Utilizada: 'asistio',
  NoAsistio: 'no_asistio',
};
/** Cierre de asistencia: en «No asistió» la fecha es la del registro de la ausencia, no una llegada. */
function attendanceClosed(r: ReservationRow) {
  if (!r.estadoAsistencia || r.estadoAsistencia === 'Pendiente' || !r.asistenciaRegistradaEnUtc) return '—';
  const how = r.estadoAsistencia === 'NoAsistio' ? 'ausencia registrada' : r.llegadaConQr ? 'con QR' : 'manual';
  return `${when(r.asistenciaRegistradaEnUtc)} · ${how}`;
}
/** F31: estados de evento. */
const EVENT_STATES: { id: EventReportState; label: string }[] = [
  { id: '', label: 'Todos' },
  { id: 'Publicado', label: 'Publicado' },
  { id: 'Borrador', label: 'Borrador' },
  { id: 'Archivado', label: 'Archivado' },
];
const EVENT_BADGE = { Publicado: 'publicado', Borrador: 'borrador', Archivado: 'archivado' } as const;

/** Fecha de la fila según la base elegida. */
const foodDate = (r: FoodOrderRow, base: FoodOrderDateBase) =>
  base === 'Cobro' ? r.pagoConfirmadoEnUtc : base === 'Entrega' ? r.entregadaEnUtc : base === 'NoRecogido' ? (r.noRecogidoEnUtc ?? null) : base === 'CierrePorFaltante' ? (r.cerradaPorFaltanteEnUtc ?? null) : r.creadaEnUtc;

const today = () => clubDay(new Date().toISOString());
const daysAgo = (n: number) => {
  const d = new Date(`${today()}T12:00:00Z`);
  d.setUTCDate(d.getUTCDate() - n);
  return d.toISOString().slice(0, 10);
};

type Row = { key: string; cells: ReactNode[] };
type View = { headers: string[]; rows: Row[]; kpis: [string, string, string][]; series: { label: string; value: number }[]; seriesTitle: string };

/** Reportes con datos reales de la API (solo Administrador). */
export default function AdminReportesApi() {
  const [cat, setCat] = useState<Cat>('pedidos');
  const [from, setFrom] = useState(daysAgo(29));
  const [to, setTo] = useState(today());
  const [view, setView] = useState<View | null>(null);
  // 'pending' = la API publicada todavía no tiene este reporte (404/405).
  const [status, setStatus] = useState<'loading' | 'ready' | 'error' | 'pending'>('loading');
  const [error, setError] = useState('');
  const [reload, setReload] = useState(0);
  const [downloading, setDownloading] = useState(false);
  const [csvError, setCsvError] = useState<string | null>(null);
  // F27: base de fechas y estado del reporte de pedidos de alimentos.
  const [food, setFood] = useState<FoodOrderFilters>({ base: 'Creacion', estado: '' });
  // R08 y F31.
  const [resv, setResv] = useState<ReservationFilters>({ estado: '', estadoAsistencia: '', fecha: 'Actividad' });
  const [eventState, setEventState] = useState<EventReportState>('');
  // B04: origen y entorno del reporte CARTAQ.
  const [cq, setCq] = useState<CartaqFilters>({ origen: '', entorno: '' });

  const meta = CATS.find((c) => c.id === cat)!;
  /** Nombre actual del perfil que manda la API (null si el perfil ya no existe). */
  const nameOf = (name: string | null | undefined) => name ?? 'Sin perfil';

  useEffect(() => {
    if (!meta.api) return;
    let alive = true;
    setStatus('loading');
    setCsvError(null);
    (async (): Promise<View> => {
      const chart = (s: { date: string; value: number }[]) => s.map((p) => ({ label: shortDayYear(p.date), value: p.value }));
      if (cat === 'pedidos') {
        const { rows, total } = await ordersReport(from, to);
        const sold = rows.filter((o) => o.estado === 1 || o.estado === 2);
        const amount = sold.reduce((s, o) => s + o.total, 0);
        return {
          headers: ['Pedido', 'Fecha', 'Cliente', 'Productos', 'Estado', 'Total'],
          rows: rows.map((o) => ({
            key: o.id,
            cells: [<strong key="f">#{o.folio ?? folioOf(o.id)}</strong>, when(o.creadoEnUtc), nameOf(o.nombreCliente), o.productos?.length ? o.productos.join(', ') : '—', ORDER_STATE[o.estado] ?? o.estado, money(o.total)],
          })),
          kpis: [
            ['Vendido', money(amount), `${sold.length} pedidos pagados o recogidos`],
            ['Pedidos', String(total), 'Creados en el periodo'],
            ['Pendientes de pago', String(rows.filter((o) => o.estado === 0).length), `${rows.filter((o) => o.estado === 3).length} cancelados`],
          ],
          series: chart(dailySeries(sold, from, to, (o) => clubDay(o.creadoEnUtc), (o) => o.total)),
          seriesTitle: 'Ventas por día (pedidos pagados)',
        };
      }
      if (cat === 'pagos') {
        const { rows, total, confirmed } = await paymentsReport(from, to);
        const amount = confirmed ?? rows.reduce((s, p) => s + p.importe, 0);
        return {
          headers: ['Fecha', 'Cliente', 'Referencia', 'Estado', 'Importe'],
          rows: rows.map((p) => ({ key: p.id, cells: [p.confirmadoEnUtc ? when(p.confirmadoEnUtc) : '—', nameOf(p.nombreCliente), p.referenciaExterna ?? '—', PAYMENT_STATE[p.estado] ?? p.estado, money(p.importe)] })),
          kpis: [
            ['Ingresos confirmados', money(amount), 'Pagos confirmados en el periodo'],
            ['Pagos', String(total), 'Confirmados'],
            ['Ticket promedio', money(total ? Math.round((amount / total) * 100) / 100 : 0), 'Por pago'],
          ],
          series: chart(dailySeries(rows, from, to, (p) => (p.confirmadoEnUtc ? clubDay(p.confirmadoEnUtc) : null), (p) => p.importe)),
          seriesTitle: 'Ingresos por día',
        };
      }
      if (cat === 'membresias') {
        const [{ rows, total, confirmed }, active] = await Promise.all([membershipsReport(from, to), activeMembershipsCount(today())]);
        return {
          headers: ['Cliente', 'Inicio', 'Vence (último día)', 'Pago', 'Importe'],
          rows: rows.map((m) => {
            const end = new Date(`${m.finVigenciaExclusivo}T12:00:00Z`);
            end.setUTCDate(end.getUTCDate() - 1);
            return { key: m.id, cells: [nameOf(m.nombreCliente), shortDayYear(m.inicioVigencia), shortDayYear(end.toISOString().slice(0, 10)), PAYMENT_STATE[m.estadoPago] ?? m.estadoPago, money(m.importe)] };
          }),
          kpis: [
            ['Ingresos', money(confirmed ?? 0), 'Membresías iniciadas en el periodo'],
            ['Membresías', String(total), 'Iniciadas en el periodo'],
            ['Socios vigentes hoy', String(active), 'Con membresía activa'],
          ],
          series: chart(dailySeries(rows, from, to, (m) => m.inicioVigencia, (m) => m.importe)),
          seriesTitle: 'Ingresos por membresías (por fecha de inicio)',
        };
      }
      if (cat === 'reservas') {
        const byPay = resv.fecha === 'Pago';
        const { rows, total, confirmed, attendance, extrasClub } = await reservationsReport(from, to, resv);
        const live = rows.filter((r) => r.estado !== 'Vencida');
        const paid = rows.filter((r) => r.estado === 'Pagada');
        const hasAttendance = attendance !== null;
        return {
          headers: ['Folio', 'Actividad', 'Cliente', 'Paquete', 'Personas', 'Pago', 'Asistencia', 'Cierre de asistencia', 'Total'],
          rows: rows.map((r) => ({
            key: r.id,
            cells: [
              <strong key="f">#{r.folio}</strong>,
              `${shortDayYear(r.fecha)} · ${r.hora.slice(0, 5)}`,
              nameOf(r.nombreCliente),
              r.nombrePaquete,
              r.cantidadParticipantes,
              r.liberadoEnUtc ? <StatusBadge key="s" tone="neutral">Liberada</StatusBadge> : <StatusBadge key="s" status={STATE_VIEW[r.estado]?.status ?? 'pendiente_pago'} />,
              r.estadoAsistencia ? <StatusBadge key="a" status={ATTENDANCE_BADGE[r.estadoAsistencia]} /> : '—',
              attendanceClosed(r),
              money(r.total),
            ],
          })),
          kpis: [
            [byPay ? 'Cobrado en el periodo' : 'Reservas pagadas', money(confirmed ?? 0), `${paid.length} ${paid.length === 1 ? 'reserva' : 'reservas'} con pago confirmado${byPay && extrasClub ? ` · extras cobrados en el club ${money(extrasClub)} aparte` : ''}`],
            ['Reservas', String(total), `${live.reduce((s, r) => s + r.cantidadParticipantes, 0)} personas (sin vencidas)`],
            ['Pendientes de pago', String(rows.filter((r) => r.estado === 'PendientePago').length), `${rows.filter((r) => r.estado === 'Vencida').length} vencidas`],
            hasAttendance
              ? ['Asistieron', String(attendance.utilizadas), `${attendance.noAsistio} no asistieron · ${attendance.pendientes} sin registrar (incluye impagas y vencidas)`]
              : ['Asistencia', 'Pendiente', 'Todavía no disponible'],
          ],
          series: chart(dailySeries(paid, from, to, (r) => (byPay ? (r.pagoConfirmadoEnUtc ? clubDay(r.pagoConfirmadoEnUtc) : null) : r.fecha), (r) => r.total)),
          seriesTitle: byPay ? 'Reservas cobradas por día de pago' : 'Reservas pagadas por día de actividad',
        };
      }
      if (cat === 'cartaq') {
        const { rows, total, production, sandbox } = await cartaqReport(from, to, cq);
        const paid = rows.filter((r) => r.estadoPago === 1);
        return {
          headers: ['Fecha', 'Beneficiario', 'Origen', 'Tipo / estado', 'Vigencia', 'Entorno', 'Pago', 'Importe'],
          rows: rows.map((r) => ({
            key: `${r.origen}-${r.id}`,
            cells: [
              when(r.fechaReferenciaUtc),
              <span key="b" className={styles.stack}>
                <strong>{r.nombreBeneficiario ?? 'Sin perfil'}</strong>
                {r.numeroCliente && <span>N.º {formatNumber(r.numeroCliente)}</span>}
              </span>,
              CARTAQ_ORIGIN[r.origen],
              r.origen === 'ContratacionV1'
                ? `${r.tipoContratacion === 'Renovacion' ? 'Renovación' : 'Alta'} · ${r.estadoContratacion ? CARTAQ_STATE[r.estadoContratacion] : '—'}`
                : [r.regularizadaEnProduction && 'regularizada', r.regularizadaEnSandbox && 'regularizada (pruebas)'].filter(Boolean).join(' · ') || '—',
              r.inicioVigencia && r.finVigenciaExclusivo ? `${shortDayYear(r.inicioVigencia)} – ${shortDayYear(lastDayOfVigencia(r.finVigenciaExclusivo))}` : '—',
              r.entorno === 'Production' ? 'Producción' : r.entorno === 'Sandbox' ? 'Pruebas' : '—',
              r.estadoPago == null ? 'Sin pago' : (PAYMENT_STATE[r.estadoPago] ?? r.estadoPago),
              money(r.importePago ?? r.totalContratado ?? 0),
            ],
          })),
          kpis: [
            ['Cobrado (producción)', money(production), 'Contrataciones en línea con pago real confirmado'],
            ['Cobrado (pruebas)', money(sandbox), 'Pagos de Sandbox: no son ingreso'],
            ['Registros', String(total), `${rows.filter((r) => r.origen === 'ContratacionV1').length} en línea · ${rows.filter((r) => r.origen === 'Historica').length} anteriores`],
          ],
          series: chart(dailySeries(paid.filter((r) => r.origen === 'ContratacionV1' && r.entorno === 'Production'), from, to, (r) => (r.pagoConfirmadoEnUtc ? clubDay(r.pagoConfirmadoEnUtc) : null), (r) => r.importePago ?? 0)),
          seriesTitle: 'Cobros CARTAQ en producción por día',
        };
      }
      if (cat === 'eventos') {
        const { rows, total } = await eventsReport(from, to, eventState);
        const count = (e: string) => rows.filter((r) => r.estado === e).length;
        return {
          headers: ['Evento', 'Inicio', 'Fin', 'Estado', 'Cupo'],
          rows: rows.map((r) => ({
            key: r.id,
            cells: [
              <span key="t" className={styles.stack}>
                <strong>{r.titulo}</strong>
                <span className={styles.muted}>/{r.slug}</span>
              </span>,
              when(r.inicioUtc),
              when(r.finUtc),
              <StatusBadge key="s" status={EVENT_BADGE[r.estado]} />,
              r.cupo === null ? 'No definido' : r.cupo,
            ],
          })),
          kpis: [
            ['Eventos', String(total), 'Que inician en el periodo'],
            ['Publicados', String(count('Publicado')), 'Visibles en el sitio'],
            ['Borradores y archivados', String(count('Borrador') + count('Archivado')), `${count('Borrador')} borradores · ${count('Archivado')} archivados`],
          ],
          series: [],
          seriesTitle: '',
        };
      }
      if (cat === 'ordenes-alimentos') {
        const { rows, totals } = await foodOrdersReport(from, to, food);
        const base = FOOD_BASES.find((b) => b.id === food.base)!;
        const orders = new Set(rows.map((r) => r.ordenId)).size;
        const waste = totals.unidadesMerma ?? rows.reduce((s, r) => s + (r.cantidadMerma ?? 0), 0);
        return {
          headers: ['Pedido', base.label, 'Cliente', 'Producto', 'Cantidad', 'Estado', 'Cobro', 'Total'],
          rows: rows.map((r) => {
            const d = foodDate(r, food.base);
            return {
              key: r.id,
              cells: [
                <strong key="f">{r.folioOrden}</strong>,
                d ? when(d) : '—',
                `${r.nombreRecogida}${r.esMostrador ? ' · mostrador' : ''}`,
                r.nombreProducto,
                r.estado === 'NoRecogido' && (r.cantidadMerma || r.cantidadReintegrada)
                  ? `${r.cantidad} (merma ${r.cantidadMerma ?? 0})`
                  : r.estado === 'CerradaPorFaltante'
                    ? `${r.cantidad} (sin existencia ${r.cantidadSinExistencia ?? 0} · merma ${r.cantidadMerma ?? 0})`
                    : r.cantidad,
                <StatusBadge key="s" status={FOOD_BADGE[r.estado]} />,
                r.pagada ? (r.metodoCobro ?? 'Cobrado') : 'Sin cobrar',
                money(r.total),
              ],
            };
          }),
          kpis: [
            ['Cobrado', money(totals.importeConfirmado), `${orders} pedido${orders === 1 ? '' : 's'} · ${base.hint}`],
            ['Entregado', money(totals.importeEntregado), 'Valor de lo entregado (ya incluido en «Cobrado»)'],
            ['Pendiente de cobro', money(totals.importePendiente), 'Pedidos abiertos sin cobro registrado'],
            ['Merma', money(totals.valorMermaPrecioVenta ?? 0), `${waste} pieza${waste === 1 ? '' : 's'} a precio de venta · ${totals.unidadesReintegradas ?? 0} regresaron`],
          ],
          series: chart(dailySeries(rows.filter((r) => r.pagada), from, to, (r) => { const d = foodDate(r, food.base); return d ? clubDay(d) : null; }, (r) => r.total)),
          seriesTitle: `Cobrado por día (${base.label.toLowerCase()})`,
        };
      }
      if (cat === 'alimentos') {
        const { rows, confirmed } = await foodReport(from, to);
        const orders = new Set(rows.map((r) => r.pedidoId)).size;
        return {
          headers: ['Producto', 'Pedido', 'Fecha', 'Cliente', 'Cantidad', 'Precio', 'Total'],
          rows: rows.map((r) => ({
            key: r.id,
            cells: [<strong key="n">{r.nombreProducto}</strong>, `#${r.folioPedido}`, when(r.creadoEnUtc), nameOf(r.nombreCliente), r.cantidad, money(r.precioUnitario), money(r.total)],
          })),
          kpis: [
            ['Vendido', money(confirmed ?? rows.reduce((s, r) => s + r.total, 0)), 'Alimentos y bebidas pagados o recogidos'],
            ['Piezas', String(rows.reduce((s, r) => s + r.cantidad, 0)), `${rows.length} partidas`],
            ['Pedidos', String(orders), 'Con al menos un alimento'],
          ],
          series: chart(dailySeries(rows, from, to, (r) => clubDay(r.creadoEnUtc), (r) => r.total)),
          seriesTitle: 'Ventas de alimentos por día',
        };
      }
      const { rows } = await stockReport();
      const items = rows.filter((r) => r.categoria !== 3);
      return {
        headers: ['Artículo', 'Categoría', 'Existencia', 'Mínimo', 'Estado'],
        rows: items.map((r) => ({
          key: r.productoId,
          cells: [
            <strong key="n">{r.nombre}</strong>,
            CATEGORY[r.categoria] ?? r.categoria,
            r.existencia,
            r.stockMinimo ?? '—',
            !r.activo ? <StatusBadge key="s" status="pausado" /> : r.existencia === 0 ? <StatusBadge key="s" status="agotado" /> : r.bajoMinimo ? <StatusBadge key="s" status="bajo_minimo" /> : <StatusBadge key="s" tone="success">En orden</StatusBadge>,
          ],
        })),
        kpis: [
          ['Artículos', String(items.length), 'Con control de existencias'],
          ['Bajo mínimo', String(items.filter((r) => r.activo && r.bajoMinimo && r.existencia > 0).length), 'Requieren compra'],
          ['Agotados', String(items.filter((r) => r.activo && r.existencia === 0).length), 'Activos sin existencia'],
        ],
        series: [],
        seriesTitle: '',
      };
    })()
      .then((v) => {
        if (!alive) return;
        setView(v);
        setStatus('ready');
      })
      .catch((e: unknown) => {
        if (!alive) return;
        if (e instanceof ApiError && e.missingRoute) return setStatus('pending');
        setError(e instanceof ApiError ? e.message : 'No pudimos generar el reporte.');
        setStatus('error');
      });
    return () => {
      alive = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [cat, from, to, reload, meta.api, food, resv, eventState, cq]);

  const cols: Column<Row>[] = useMemo(
    () => (view?.headers ?? []).map((h, i) => ({ key: h, header: h, primary: i === 0, render: (r: Row) => r.cells[i] })),
    [view],
  );

  async function onCsv() {
    if (!meta.api) return;
    setDownloading(true);
    setCsvError(null);
    try {
      await downloadReportCsv(cat, from, to, { food, reservations: resv, eventState, cartaq: cq });
    } catch (e) {
      setCsvError(e instanceof ApiError ? e.message : 'No pudimos descargar el CSV.');
    } finally {
      setDownloading(false);
    }
  }

  const usesDates = cat !== 'inventario';

  return (
    <>
      <title>Reportes · Panel PCP</title>
      <AdminPageHeader
        title="Reportes"
        subtitle="Ventas, ingresos, reservas, alimentos, membresías, inventario y eventos con datos reales"
        actions={
          <Button variant="secondary" iconStart={<IconDownload size={16} />} loading={downloading} disabled={!meta.api || status === 'pending'} onClick={() => void onCsv()}>
            Exportar CSV
          </Button>
        }
      />
      <AdminBody>
        <div className={styles.toolbar}>
          <ChipGroup label="Categoría del reporte">
            {CATS.map((c) => (
              <Chip
                key={c.id}
                selected={cat === c.id}
                onClick={() => {
                  // F31: los eventos suelen ser futuros; si el rango termina hoy, se extiende 60 días.
                  if (c.id === 'eventos' && to === today()) setTo(daysAgo(-60));
                  setCat(c.id);
                }}
              >
                {c.label}
                {!c.api && ' · pendiente'}
              </Chip>
            ))}
          </ChipGroup>
          {usesDates && meta.api && (
            <div className={styles.row}>
              {/* Cualquier fecha (pasada o futura). Si «Desde» queda después de «Hasta», se intercambian. */}
              <TextField
                label="Desde"
                type="date"
                value={from}
                onChange={(e) => {
                  const v = e.target.value;
                  if (!v) return;
                  if (v > to) {
                    setFrom(to);
                    setTo(v);
                  } else setFrom(v);
                }}
              />
              <TextField
                label="Hasta"
                type="date"
                value={to}
                onChange={(e) => {
                  const v = e.target.value;
                  if (!v) return;
                  if (v < from) {
                    setTo(from);
                    setFrom(v);
                  } else setTo(v);
                }}
              />
            </div>
          )}
        </div>

        {cat === 'ordenes-alimentos' && (
          <div className={styles.toolbar}>
            <span className={styles.muted}>Fechas según</span>
            <ChipGroup label="Fechas según">
              {FOOD_BASES.map((b) => (
                <Chip key={b.id} selected={food.base === b.id} onClick={() => setFood((f) => ({ ...f, base: b.id }))}>
                  {b.label}
                </Chip>
              ))}
            </ChipGroup>
            <span className={styles.muted}>Estado</span>
            <ChipGroup label="Estado">
              {FOOD_STATES.map((st) => (
                <Chip key={st.id || 'todos'} selected={food.estado === st.id} onClick={() => setFood((f) => ({ ...f, estado: st.id }))}>
                  {st.label}
                </Chip>
              ))}
            </ChipGroup>
          </div>
        )}

        {cat === 'reservas' && (
          <div className={styles.toolbar}>
            <span className={styles.muted}>Fechas por</span>
            <ChipGroup label="Las fechas filtran por">
              {RES_DATE_BASES.map((b) => (
                <Chip key={b.id} selected={(resv.fecha ?? 'Actividad') === b.id} onClick={() => setResv((f) => ({ ...f, fecha: b.id, ...(b.id === 'Pago' ? { estado: '' } : {}) }))}>
                  {b.label}
                </Chip>
              ))}
            </ChipGroup>
            {resv.fecha !== 'Pago' && <span className={styles.muted}>Pago</span>}
            {resv.fecha !== 'Pago' && <ChipGroup label="Estado de pago">
              {PAY_STATES.map((st) => (
                <Chip key={st.id || 'todos'} selected={resv.estado === st.id} onClick={() => setResv((f) => ({ ...f, estado: st.id }))}>
                  {st.label}
                </Chip>
              ))}
            </ChipGroup>}
            <span className={styles.muted}>Asistencia</span>
            <ChipGroup label="Asistencia">
              {ATTENDANCE.map((st) => (
                <Chip key={st.id || 'todas'} selected={resv.estadoAsistencia === st.id} onClick={() => setResv((f) => ({ ...f, estadoAsistencia: st.id }))}>
                  {st.label}
                </Chip>
              ))}
            </ChipGroup>
          </div>
        )}

        {cat === 'eventos' && (
          <div className={styles.toolbar}>
            <span className={styles.muted}>Estado</span>
            <ChipGroup label="Estado del evento">
              {EVENT_STATES.map((st) => (
                <Chip key={st.id || 'todos'} selected={eventState === st.id} onClick={() => setEventState(st.id)}>
                  {st.label}
                </Chip>
              ))}
            </ChipGroup>
          </div>
        )}

        {cat === 'cartaq' && (
          <div className={styles.toolbar}>
            <span className={styles.muted}>Origen</span>
            <ChipGroup label="Origen">
              {CARTAQ_ORIGINS.map((o) => (
                <Chip key={o.id || 'todo'} selected={cq.origen === o.id} onClick={() => setCq((f) => ({ ...f, origen: o.id }))}>
                  {o.label}
                </Chip>
              ))}
            </ChipGroup>
            <span className={styles.muted}>Entorno de pago</span>
            <ChipGroup label="Entorno de pago">
              {CARTAQ_ENVS.map((o) => (
                <Chip key={o.id || 'todos'} selected={cq.entorno === o.id} onClick={() => setCq((f) => ({ ...f, entorno: o.id }))}>
                  {o.label}
                </Chip>
              ))}
            </ChipGroup>
          </div>
        )}

        {csvError && <FormAlert>{csvError}</FormAlert>}

        {!meta.api || status === 'pending' ? (
          <EmptyState
            title={`Reporte de ${meta.label.toLowerCase()}: pendiente`}
            description="Este reporte todavía no está disponible."
          />
        ) : status === 'error' ? (
          <EmptyState title="No pudimos generar el reporte" description={error} action={<Button onClick={() => setReload((n) => n + 1)}>Reintentar</Button>} />
        ) : !view || status === 'loading' ? (
          <p className={styles.muted}>Generando reporte…</p>
        ) : (
          <>
            <KpiGrid>
              {view.kpis.map(([l, v, h], i) => (
                <KpiCard key={l} label={l} value={v} hint={h} highlight={i === 0} />
              ))}
            </KpiGrid>
            {view.series.length > 0 && view.series.some((p) => p.value > 0) && (
              <Section title={view.seriesTitle}>
                <BarChart data={view.series} format={money} title={view.seriesTitle} />
              </Section>
            )}
            <Section title={`Detalle · ${meta.label}`}>
              <DataTable caption={`Detalle de ${meta.label}`} columns={cols} rows={view.rows} rowKey={(r) => r.key} empty={<p className={styles.muted}>Sin datos en el periodo.</p>} />
              {cat === 'inventario' && <p className={styles.muted}>Existencias actuales (no depende de las fechas).</p>}
              {cat === 'reservas' && (
                <p className={styles.muted}>
                  {resv.fecha === 'Pago' ? (
                    <>Las fechas filtran el <strong>día del cobro</strong> (solo reservas pagadas); los extras cobrados después en el club se cuentan aparte, por su propia fecha.</>
                  ) : (
                    <>Las fechas filtran el <strong>día de la actividad</strong>, no el de la compra.</>
                  )}{' '}
                  Pago y asistencia son independientes: «No asistió» conserva el cobro (no hay reembolso) y «Sin registrar» incluye reservas impagas, vencidas o cuyo turno pasó sin cerrar. Los indicadores cuentan reservas (no personas) de todo el filtro. El CSV incluye además quién registró la asistencia.
                </p>
              )}
              {cat === 'eventos' && (
                <p className={styles.muted}>
                  Reporte informativo: eventos que <strong>inician</strong> en el periodo, con su estado actual. «No definido» en el cupo no significa cero lugares.
                </p>
              )}
              {cat === 'alimentos' && (
                <p className={styles.muted}>Alimentos vendidos dentro de los pedidos de la <strong>tienda</strong> (flujo anterior). Los pedidos de la carta están en «Pedidos de alimentos». Una fila por producto; solo pedidos pagados o recogidos.</p>
              )}
              {cat === 'ordenes-alimentos' && (
                <p className={styles.muted}>
                  Una fila por producto de cada pedido de la carta (web y mostrador). «Entregado» ya está dentro de «Cobrado»: no los sumes. Los no recogidos cobrados siguen en «Cobrado» (no hay reembolso automático); la merma se valora a precio de venta, no a costo.
                </p>
              )}
            </Section>
          </>
        )}
        <DemoNote>
          No sumes reportes entre sí: pueden repetir importes («Ingresos (pagos)» y «Membresías» comparten pagos; «Alimentos en pedidos de tienda» ya está dentro de «Ventas de tienda»). «Pedidos de alimentos» es otro flujo y no está en «Ingresos (pagos)».
        </DemoNote>
      </AdminBody>
    </>
  );
}
