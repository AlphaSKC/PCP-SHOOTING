/*
 * Reportes · API real (solo Administrador). docs/REPORTES.md
 *   GET /api/reportes/pedidos     ?estado&desdeUtc&hastaUtc        (fecha de creación)
 *   GET /api/reportes/pagos       ?estado&desdeUtc&hastaUtc        (fecha de confirmación)
 *   GET /api/reportes/membresias  ?desde&hasta | vigenteEn          (inicio de vigencia, fechas locales)
 *   GET /api/reportes/inventario  ?categoria&bajoMinimo…           (existencias actuales)
 *   GET /api/reportes/reservas    ?estado&desdeUtc&hastaUtc        (inicio de la ACTIVIDAD; F15)
 *   GET /api/reportes/alimentos   ?desdeUtc&hastaUtc               (partidas de alimentos en pedidos pagados/recogidos; F15)
 *   GET /api/reportes/ordenes-alimentos ?fecha=Creacion|Cobro|Entrega|NoRecogido&estado&desdeUtc&hastaUtc (F27: órdenes A01,
 *       una fila por partida; importeConfirmado/Entregado/Pendiente y merma sobre TODO el filtro). Docs: REPORTES-ALIMENTOS.md
 * Todos: formato=json (paginado, { datos, importeConfirmado }) o formato=csv (hasta 10 000 filas).
 * Rango: "desde" inclusivo, "hasta" exclusivo. Fechas del panel = días locales del club (UTC−5).
 * Filas con `nombreCliente` actual (null si no hay perfil).
 *   R08 (2 dic): reservas + `estadoAsistencia` (Pendiente|Utilizada|NoAsistio), filtro aparte del de pago y `asistencia` global. REPORTES-RESERVAS.md
 *   F31 (2 dic): GET /api/reportes/eventos ?estado&desdeUtc&hastaUtc (inicio del evento); cupo e importe null. REPORTES-EVENTOS.md
 */
import { ApiError, apiDownload, apiGet, type Page, type Query } from '@/lib/api';

type Report<T> = { datos: Page<T>; importeConfirmado: number | null };

export type ReportKind = 'pedidos' | 'pagos' | 'membresias' | 'inventario' | 'reservas' | 'alimentos' | 'ordenes-alimentos' | 'eventos' | 'cartaq';

/** Recorre todas las páginas de un reporte (máx. 5 000 filas en pantalla). */
async function fetchAll<T>(kind: ReportKind, query: Query): Promise<{ rows: T[]; total: number; confirmed: number | null }> {
  const rows: T[] = [];
  let total = 0;
  let confirmed: number | null = null;
  for (let pagina = 1; pagina <= 50; pagina++) {
    const r = await apiGet<Report<T>>(`/api/reportes/${kind}`, { ...query, formato: 'json', pagina, tamanoPagina: 100 });
    rows.push(...r.datos.elementos);
    total = r.datos.total;
    confirmed = r.importeConfirmado;
    if (rows.length >= total || r.datos.elementos.length === 0) break;
  }
  return { rows, total, confirmed };
}

/** Día local del club → instante UTC (inicio del día). */
const dayStartUtc = (date: string) => new Date(`${date}T00:00:00-05:00`).toISOString();
const nextDay = (date: string) => {
  const d = new Date(`${date}T12:00:00Z`);
  d.setUTCDate(d.getUTCDate() + 1);
  return d.toISOString().slice(0, 10);
};
/** Rango inclusivo [desde, hasta] en días locales → [desdeUtc, hastaUtc) que pide la API. */
export const utcRange = (from: string, to: string) => ({ desdeUtc: dayStartUtc(from), hastaUtc: dayStartUtc(nextDay(to)) });
export const dateRange = (from: string, to: string) => ({ desde: from, hasta: nextDay(to) });

/** Día local del club de un instante UTC (YYYY-MM-DD). */
export const clubDay = (isoUtc: string) =>
  new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Cancun', year: 'numeric', month: '2-digit', day: '2-digit' }).format(
    new Date(/Z$|[+-]\d\d:\d\d$/.test(isoUtc) ? isoUtc : `${isoUtc}Z`),
  );

export type OrderRow = { id: string; usuarioId: string; creadoEnUtc: string; estado: number; total: number; nombreCliente?: string | null; folio?: string; productos?: string[] };
export type PaymentRow = { id: string; pedidoId: string; usuarioId: string; importe: number; referenciaExterna: string | null; estado: number; confirmadoEnUtc: string | null; nombreCliente?: string | null };
export type MembershipRow = { id: string; usuarioId: string; pagoId: string; inicioVigencia: string; finVigenciaExclusivo: string; estadoPago: number; importe: number; nombreCliente?: string | null };
export type ReservationRow = {
  id: string;
  folio: string;
  usuarioId: string;
  nombreCliente: string | null;
  telefonoCliente: string | null;
  nombrePaquete: string;
  fecha: string;
  hora: string;
  inicioUtc: string;
  estado: 'PendientePago' | 'Vencida' | 'Pagada';
  cantidadParticipantes: number;
  total: number;
  pagoConfirmadoEnUtc: string | null;
  /** R08: asistencia, separada del estado de pago (undefined = API anterior a R08). */
  estadoAsistencia?: AttendanceState;
  /** B07: liberada por el titular antes de pagar. */
  liberadoEnUtc?: string | null;
  asistenciaRegistradaEnUtc?: string | null;
  asistenciaRegistradaPorId?: string | null;
  llegadaConQr?: boolean;
};
export type AttendanceState = 'Pendiente' | 'Utilizada' | 'NoAsistio';
/** F42: `fecha` = base del rango (Actividad = día de la actividad; Pago = día del cobro, solo pagadas). */
export type ReservationDateBase = 'Actividad' | 'Pago';
export type ReservationFilters = { estado: '' | ReservationRow['estado']; estadoAsistencia: '' | AttendanceState; fecha?: ReservationDateBase };
export type AttendanceTotals = { pendientes: number; utilizadas: number; noAsistio: number };
type ReservationReport = Report<ReservationRow> & { asistencia?: AttendanceTotals; importeExtrasClub?: number | null };

const reservationQuery = (from: string, to: string, f: ReservationFilters): Query => ({
  ...utcRange(from, to),
  ...(f.fecha === 'Pago' ? { fecha: 'Pago' } : {}),
  ...(f.estado ? { estado: f.estado } : {}),
  ...(f.estadoAsistencia ? { estadoAsistencia: f.estadoAsistencia } : {}),
});

/** R08: filas del filtro (máx. 5 000 en pantalla) + importe y asistencia del conjunto completo (null = API sin R08). */
export async function reservationsReport(from: string, to: string, f: ReservationFilters) {
  const rows: ReservationRow[] = [];
  let last: ReservationReport | null = null;
  for (let pagina = 1; pagina <= 50; pagina++) {
    const r = await apiGet<ReservationReport>('/api/reportes/reservas', { ...reservationQuery(from, to, f), formato: 'json', pagina, tamanoPagina: 100 });
    last = r;
    rows.push(...r.datos.elementos);
    if (rows.length >= r.datos.total || r.datos.elementos.length === 0) break;
  }
  return {
    rows,
    total: last?.datos.total ?? 0,
    confirmed: last?.importeConfirmado ?? null,
    attendance: last?.asistencia ?? null,
    /** F42 (solo fecha=Pago): extras cobrados en el club en el rango, aparte de `confirmed`. */
    extrasClub: last?.importeExtrasClub ?? null,
  };
}

/** F31: un evento por fila (informativo; sin cupo ni ingresos hasta OQ-04). */
export type EventReportRow = { id: string; titulo: string; slug: string; inicioUtc: string; finUtc: string; estado: 'Borrador' | 'Publicado' | 'Archivado'; cupo: number | null };
export type EventReportState = '' | EventReportRow['estado'];
const eventQuery = (from: string, to: string, estado: EventReportState): Query => ({ ...utcRange(from, to), ...(estado ? { estado } : {}) });
export const eventsReport = (from: string, to: string, estado: EventReportState) => fetchAll<EventReportRow>('eventos', eventQuery(from, to, estado));

/** B04 · historial CARTAQ (membresías anteriores + contrataciones V1). REPORTES-CARTAQ.md */
export type CartaqRow = {
  id: string;
  origen: 'Historica' | 'ContratacionV1';
  usuarioId: string;
  beneficiarioId: string | null;
  nombreBeneficiario: string | null;
  numeroCliente: string | null;
  entorno: 'Production' | 'Sandbox' | null;
  fechaReferenciaUtc: string;
  inicioVigencia: string | null;
  finVigenciaExclusivo: string | null;
  tipoContratacion: 'Alta' | 'Renovacion' | null;
  estadoContratacion: 'PendientePago' | 'PagadaPendienteActivacion' | 'PagadaPendienteDefinicion' | 'Activada' | null;
  totalContratado: number | null;
  pagoId: string | null;
  pedidoId: string | null;
  /** 0 Pendiente · 1 Confirmado · 2 Rechazado · 3 Cancelado. */
  estadoPago: number | null;
  importePago: number | null;
  pagoConfirmadoEnUtc: string | null;
  membresiaAnteriorId: string | null;
  regularizacionId: string | null;
  regularizadaEnProduction: boolean;
  regularizadaEnSandbox: boolean;
};
/** Etiquetas compartidas (reporte y perfil). */
export const CARTAQ_ORIGIN: Record<CartaqRow['origen'], string> = { Historica: 'Membresía anterior', ContratacionV1: 'Contratación en línea' };
export const CARTAQ_STATE: Record<NonNullable<CartaqRow['estadoContratacion']>, string> = {
  PendientePago: 'Pendiente de pago',
  PagadaPendienteActivacion: 'Pagada · por activar',
  PagadaPendienteDefinicion: 'Pagada · en revisión',
  Activada: 'Activa',
};
/** Último día de la vigencia (la API da el fin exclusivo). */
export const lastDayOfVigencia = (finExclusivo: string) => {
  const d = new Date(`${finExclusivo}T12:00:00Z`);
  d.setUTCDate(d.getUTCDate() - 1);
  return d.toISOString().slice(0, 10);
};
export type CartaqFilters = { origen: '' | CartaqRow['origen']; entorno: '' | 'Production' | 'Sandbox' };
const cartaqQuery = (from: string, to: string, f: CartaqFilters): Query => ({ ...utcRange(from, to), ...(f.origen ? { origen: f.origen } : {}), ...(f.entorno ? { entorno: f.entorno } : {}) });
type CartaqReport = { datos: Page<CartaqRow>; importeConfirmadoProduction: number; importeConfirmadoSandbox: number };

/** B04: todas las filas del filtro (máx. 5 000 en pantalla) y los totales V1 confirmados que calcula la API, separados por entorno. */
export async function cartaqReport(from: string, to: string, f: CartaqFilters) {
  const rows: CartaqRow[] = [];
  let last: CartaqReport | null = null;
  for (let pagina = 1; pagina <= 50; pagina++) {
    const r = await apiGet<CartaqReport>('/api/reportes/cartaq', { ...cartaqQuery(from, to, f), formato: 'json', pagina, tamanoPagina: 100 });
    last = r;
    rows.push(...r.datos.elementos);
    if (rows.length >= r.datos.total || r.datos.elementos.length === 0) break;
  }
  return { rows, total: last?.datos.total ?? 0, production: last?.importeConfirmadoProduction ?? 0, sandbox: last?.importeConfirmadoSandbox ?? 0 };
}


export type FoodRow = {
  id: string;
  pedidoId: string;
  folioPedido: string;
  usuarioId: string;
  nombreCliente: string | null;
  productoId: string;
  sku: string;
  nombreProducto: string;
  creadoEnUtc: string;
  estado: number;
  cantidad: number;
  precioUnitario: number;
  total: number;
};
/** F27: fila = partida de una orden de alimentos (A01). */
export type FoodOrderRow = {
  id: string;
  ordenId: string;
  folioOrden: string;
  clienteId: string | null;
  nombreRecogida: string;
  esMostrador: boolean;
  productoId: string;
  sku: string;
  nombreProducto: string;
  creadaEnUtc: string;
  /** F44: PendientePago y Vencida (órdenes nuevas con pago por adelantado). */
  estado: 'PendientePago' | 'Vencida' | 'Recibido' | 'EnPreparacion' | 'Listo' | 'Entregado' | 'NoRecogido' | 'CerradaPorFaltante';
  pagada: boolean;
  metodoCobro: 'Tarjeta' | 'Transferencia' | null;
  pagoConfirmadoEnUtc: string | null;
  entregadaEnUtc: string | null;
  noRecogidoEnUtc?: string | null;
  cantidad: number;
  precioUnitario: number;
  total: number;
  cantidadMerma?: number;
  cantidadReintegrada?: number;
  /** B06. */
  cerradaPorFaltanteEnUtc?: string | null;
  cantidadSinExistencia?: number;
};
/** Base de fechas del reporte: filtra y ordena por esa fecha (excluye filas sin ella). */
export type FoodOrderDateBase = 'Creacion' | 'Cobro' | 'Entrega' | 'NoRecogido' | 'CierrePorFaltante';
export type FoodOrderFilters = { base: FoodOrderDateBase; estado: '' | FoodOrderRow['estado'] };
type FoodOrderReport = {
  datos: Page<FoodOrderRow>;
  importeConfirmado: number;
  importeEntregado: number;
  importePendiente: number;
  unidadesMerma?: number;
  unidadesReintegradas?: number;
  valorMermaPrecioVenta?: number;
};
export type FoodOrderTotals = Omit<FoodOrderReport, 'datos'> & { lines: number };

const foodOrderQuery = (from: string, to: string, f: FoodOrderFilters): Query => ({ ...utcRange(from, to), fecha: f.base, ...(f.estado ? { estado: f.estado } : {}) });

/** F27: todas las partidas del filtro (máx. 5 000 en pantalla) y los totales que calcula la API. */
export async function foodOrdersReport(from: string, to: string, f: FoodOrderFilters): Promise<{ rows: FoodOrderRow[]; totals: FoodOrderTotals }> {
  const rows: FoodOrderRow[] = [];
  let last: FoodOrderReport | null = null;
  for (let pagina = 1; pagina <= 50; pagina++) {
    const r = await apiGet<FoodOrderReport>('/api/reportes/ordenes-alimentos', { ...foodOrderQuery(from, to, f), formato: 'json', pagina, tamanoPagina: 100 });
    last = r;
    rows.push(...r.datos.elementos);
    if (rows.length >= r.datos.total || r.datos.elementos.length === 0) break;
  }
  const { datos, ...totals } = last ?? { datos: { total: 0 } as Page<FoodOrderRow>, importeConfirmado: 0, importeEntregado: 0, importePendiente: 0 };
  return { rows, totals: { ...totals, lines: datos.total } };
}

export type StockRow = { productoId: string; sku: string; nombre: string; categoria: number; activo: boolean; esVendible: boolean; existencia: number; stockMinimo: number | null; bajoMinimo: boolean };

export const ordersReport = (from: string, to: string) => fetchAll<OrderRow>('pedidos', utcRange(from, to));
export const paymentsReport = (from: string, to: string) => fetchAll<PaymentRow>('pagos', { ...utcRange(from, to), estado: 1 });
export const membershipsReport = (from: string, to: string) => fetchAll<MembershipRow>('membresias', dateRange(from, to));
export const activeMembershipsCount = async (today: string) =>
  (await apiGet<Report<MembershipRow>>('/api/reportes/membresias', { vigenteEn: today, formato: 'json', pagina: 1, tamanoPagina: 1 })).datos.total;
export const stockReport = () => fetchAll<StockRow>('inventario', {});
export const foodReport = (from: string, to: string) => fetchAll<FoodRow>('alimentos', utcRange(from, to));

/** CSV generado por la API (UTF-8, con todas las filas del filtro). */
export function downloadReportCsv(
  kind: ReportKind,
  from: string,
  to: string,
  filters: { food?: FoodOrderFilters; reservations?: ReservationFilters; eventState?: EventReportState; cartaq?: CartaqFilters } = {},
) {
  const query: Query =
    kind === 'ordenes-alimentos'
      ? foodOrderQuery(from, to, filters.food ?? { base: 'Creacion', estado: '' })
      : kind === 'reservas'
        ? reservationQuery(from, to, filters.reservations ?? { estado: '', estadoAsistencia: '' })
        : kind === 'eventos'
          ? eventQuery(from, to, filters.eventState ?? '')
        : kind === 'cartaq'
          ? cartaqQuery(from, to, filters.cartaq ?? { origen: '', entorno: '' })
      : kind === 'pedidos' || kind === 'alimentos'
        ? utcRange(from, to)
        : kind === 'pagos'
          ? { ...utcRange(from, to), estado: 1 }
          : kind === 'membresias'
            ? dateRange(from, to)
            : {};
  const suffix = kind === 'inventario' ? 'actual' : `${from}_a_${to}`;
  return apiDownload(`/api/reportes/${kind}`, { ...query, formato: 'csv' }, `reporte-${kind}-${suffix}.csv`);
}

/** Suma por día local para la gráfica (rellena los días sin movimiento). */
export function dailySeries<T>(rows: T[], from: string, to: string, dayOf: (r: T) => string | null, valueOf: (r: T) => number) {
  const sums = new Map<string, number>();
  for (const r of rows) {
    const d = dayOf(r);
    if (d) sums.set(d, (sums.get(d) ?? 0) + valueOf(r));
  }
  const out: { date: string; value: number }[] = [];
  for (let d = from; d <= to && out.length < 400; d = nextDay(d)) out.push({ date: d, value: sums.get(d) ?? 0 });
  return out;
}

/**
 * Ingresos por reservas COBRADAS un día (fecha de pago, no de la actividad). El reporte de reservas filtra por fecha de
 * la actividad, así que se piden las pagadas cuya actividad cae de ese día en adelante (no se paga un turno pasado) y se
 * cuentan las que tienen `pagoConfirmadoEnUtc` en ese día del club. Pendiente F42: filtro por fecha de pago en la API.
 */
/** Primer día con cobros en la plataforma: «Todo» suma desde aquí. */
export const INCOME_SINCE = '2026-01-01';

const shiftDay = (day: string, days: number) => {
  const d = new Date(`${day}T12:00:00Z`);
  d.setUTCDate(d.getUTCDate() + days);
  return d.toISOString().slice(0, 10);
};

/**
 * Ingresos de reservas por FECHA DE PAGO entre `from` y `to` (días del club, incluidos). Mientras no exista F42
 * (`fecha=Pago`), se piden las reservas pagadas con actividad desde una semana antes hasta `aheadDays` después
 * y se filtran por `pagoConfirmadoEnUtc`.
 */
export async function reservationIncomeBetween(from: string, to: string, aheadDays = 120): Promise<{ amount: number; count: number }> {
  const { rows } = await reservationsReport(shiftDay(from, -7), shiftDay(to, aheadDays), { estado: 'Pagada', estadoAsistencia: '' });
  const paid = rows.filter((r) => {
    if (!r.pagoConfirmadoEnUtc || r.total <= 0) return false;
    const day = clubDay(r.pagoConfirmadoEnUtc);
    return day >= from && day <= to;
  });
  return { amount: paid.reduce((s, r) => s + r.total, 0), count: paid.length };
}

export const reservationIncomeOn = (day: string, aheadDays = 120) => reservationIncomeBetween(day, day, aheadDays);

export type IncomePart = { amount: number; count: number } | null;
/** Desglose de ingresos de producción por fuente (`amount` null = esa fuente no respondió). */
export type IncomeSource = { label: string; amount: number | null };
export type IncomeSummary = {
  /** Ingresos de producción (cobros reales). */
  amount: number;
  /** Cobros contados (solo con el cálculo provisional; la API F42 no da conteos). */
  count: number | null;
  sources: IncomeSource[];
  /** F42: cobros de prueba (Clip Sandbox) y sin clasificar; nunca se suman a `amount`. */
  sandbox: number;
  unclassified: number;
};

type ApiIncome = {
  importeConfirmado: number;
  importeSandbox: number;
  importeSinClasificar: number;
  fuentes: { fuente: string; produccion: number; sandbox: number; sinClasificar: number }[];
};
const SOURCE_LABEL: Record<string, string> = {
  Tienda: 'tienda',
  Reservas: 'reservas',
  ExtrasClub: 'extras en el club',
  Eventos: 'eventos',
  CARTAQ: 'CARTAQ',
  Alimentos: 'alimentos',
};

/**
 * F42 · GET /api/reportes/ingresos: ingresos por FECHA DE COBRO de todas las fuentes, separados por entorno.
 * `from` null = desde el inicio (sin límite). Días del club → [desdeUtc, hastaUtc).
 */
async function incomeReport(from: string | null, to: string): Promise<IncomeSummary> {
  const r = await apiGet<ApiIncome>('/api/reportes/ingresos', from ? utcRange(from, to) : { hastaUtc: utcRange(to, to).hastaUtc });
  return {
    amount: r.importeConfirmado,
    count: null,
    sources: r.fuentes.map((f) => ({ label: SOURCE_LABEL[f.fuente] ?? f.fuente, amount: f.produccion })),
    sandbox: r.importeSandbox,
    unclassified: r.importeSinClasificar,
  };
}

/**
 * Cálculo provisional (antes de F42): suma tienda, reservas, alimentos y CARTAQ (Production) con los reportes
 * individuales. Cada fuente es independiente: si una falla queda en null. Error solo si fallan todas.
 */
async function incomeFromReports(from: string, to: string): Promise<IncomeSummary> {
  const [store, reservations, food, cartaq] = await Promise.all([
    paymentsReport(from, to).then((r) => ({ amount: r.confirmed ?? r.rows.reduce((s, p) => s + p.importe, 0), count: r.total }), () => null),
    reservationIncomeBetween(from, to).catch(() => null),
    foodOrdersReport(from, to, { base: 'Cobro', estado: '' }).then((r) => ({ amount: r.totals.importeConfirmado, count: new Set(r.rows.map((x) => x.ordenId)).size }), () => null),
    cartaqReport(from, to, { origen: '', entorno: 'Production' }).then((r) => ({ amount: r.production, count: r.total }), () => null),
  ]);
  const parts: [string, IncomePart][] = [['reservas', reservations], ['tienda', store], ['alimentos', food], ['CARTAQ', cartaq]];
  if (parts.every(([, p]) => p === null)) throw new Error('Sin datos de ingresos');
  return {
    amount: parts.reduce((s, [, p]) => s + (p?.amount ?? 0), 0),
    count: parts.reduce((s, [, p]) => s + (p?.count ?? 0), 0),
    sources: parts.map(([label, p]) => ({ label, amount: p?.amount ?? null })),
    sandbox: 0,
    unclassified: 0,
  };
}

/** Ingresos cobrados entre `from` (null = desde el inicio) y `to`. Usa F42; si la ruta no está publicada, el cálculo provisional. */
export async function incomeBetween(from: string | null, to: string): Promise<IncomeSummary> {
  try {
    return await incomeReport(from, to);
  } catch (e) {
    if (e instanceof ApiError && e.missingRoute) return incomeFromReports(from ?? INCOME_SINCE, to);
    throw e;
  }
}
