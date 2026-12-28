/*
 * Reservaciones web · API real (VITE_DATA_SOURCE=api). R03 + R04.1 del backend.
 *   GET  /api/paquetes                                         (público, paquetes visibles)
 *   GET  /api/disponibilidad/ventana                            (público; fechas reservables según la anticipación, F05)
 *   GET  /api/disponibilidad?paqueteId&fecha[&personas]        (público; turnos + estado de las 15 líneas)
 *   POST /api/apartados  { idOperacion, paqueteId, fecha, hora, lineas[] }   (sesión; aparta N líneas N minutos)
 *   POST /api/reservas   { idOperacion, apartadoId, participantes[] }        (sesión; reserva PendientePago)
 *   GET  /api/reservas/{id} · GET /api/reservas                (solo propias)
 * Reglas: una persona por línea; un participante por línea (≥ 9 años; menores de 18 con tutor adulto).
 * La reserva conserva el vencimiento del apartado. Se paga con Clip (`ClipCheckout`); si no se paga a tiempo,
 * vence y libera las líneas. Horas locales del club (America/Cancun).
 */
import { apiGet, apiGetAll, apiPost, apiPut, type Page } from '@/lib/api';
import { toApiPicks, type ApiExtra, type ChosenExtra, type ExtraPick } from './extrasApi';

export const CLUB_TZ = 'America/Cancun';
export const MAX_PEOPLE_API = 15;
export const MIN_AGE = 9;
export const ADULT_AGE = 18;

/* ---------- Paquetes ---------- */

export type ApiPackage = {
  id: string;
  codigo: string;
  nombre: string;
  descripcion: string | null;
  incluyeMarkdown: string;
  requisitosMarkdown: string | null;
  precioPorPersona: number | null;
  precioSocioCartaq: number | null;
  /** F36 (propuesto): extras activos con costo, en orden. undefined = API sin extras. */
  extras?: ApiExtra[];
};

export const getApiPackages = () => apiGetAll<ApiPackage>('/api/paquetes');

/* ---------- Disponibilidad ---------- */

export type LaneState = 'Libre' | 'Bloqueada' | 'Inactiva' | 'Apartada' | 'FueraDeAnticipacion';
export type ApiLane = { id: string; numero: number; nombre: string; disponible: boolean; estado: LaneState };
export type ApiSlot = {
  hora: string;
  inicioUtc: string;
  disponible: boolean;
  lineasLibres: number;
  lineas: ApiLane[];
  /** F36 (propuesto): disponibles por extra en este turno (null = sin tope). */
  extras?: { extraId: string; disponibles: number | null }[];
};

/** F36: disponibles por extra de un turno (null si la API no lo informa). */
export const slotExtraStock = (slot: ApiSlot | undefined) => (slot?.extras ? Object.fromEntries(slot.extras.map((x) => [x.extraId, x.disponibles])) : null);
export type ApiDay = { fecha: string; diaAbierto: boolean; horarios: ApiSlot[] };

/** Fecha local del club (YYYY-MM-DD) desplazada `offset` días desde hoy. */
export function clubDate(offset = 0): string {
  const today = new Intl.DateTimeFormat('en-CA', { timeZone: CLUB_TZ, year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date());
  const d = new Date(`${today}T12:00:00Z`);
  d.setUTCDate(d.getUTCDate() + offset);
  return d.toISOString().slice(0, 10);
}

export const getAvailability = (packageId: string, date: string, people: number) =>
  apiGet<ApiDay>('/api/disponibilidad', { paqueteId: packageId, fecha: date, personas: people }, undefined);

/** Ventana pública de reserva (F05): primera y última fecha local permitidas por la anticipación. */
export type BookingWindow = { primeraFecha: string; ultimaFecha: string; anticipacionMinimaMinutos: number; anticipacionMaximaDias: number };
export const getBookingWindow = () => apiGet<BookingWindow>('/api/disponibilidad/ventana');

const nextDate = (d: string) => {
  const x = new Date(`${d}T12:00:00Z`);
  x.setUTCDate(x.getUTCDate() + 1);
  return x.toISOString().slice(0, 10);
};

/**
 * Días reservables: solo las fechas de la ventana pública (no garantiza turnos ni líneas libres:
 * cada fecha se consulta en /api/disponibilidad y se descartan las cerradas o sin turnos).
 */
export async function getBookableDays(packageId: string, people: number): Promise<ApiDay[]> {
  const w = await getBookingWindow();
  const dates: string[] = [];
  for (let d = w.primeraFecha; d <= w.ultimaFecha && dates.length < 31; d = nextDate(d)) dates.push(d);
  const days = await Promise.all(dates.map((d) => getAvailability(packageId, d, people)));
  return days.filter((d) => d.diaAbierto && d.horarios.length > 0);
}

/* ---------- Apartados ---------- */

export type ApiHold = {
  id: string;
  paqueteId: string;
  fecha: string;
  hora: string;
  venceEnUtc: string;
  estado: 'Vigente' | 'Vencido';
  lineas: string[];
  /** F04: número y nombre de cada línea, ordenados por número. */
  lineasDetalle?: { lineaId: string; numeroLinea: number; nombreLinea: string }[];
};

export function createHold(input: { operationId: string; packageId: string; date: string; time: string; laneIds: string[] }) {
  return apiPost<ApiHold>('/api/apartados', {
    idOperacion: input.operationId,
    paqueteId: input.packageId,
    fecha: input.date,
    hora: input.time.length === 5 ? `${input.time}:00` : input.time,
    lineas: input.laneIds,
  });
}

/**
 * B07 · liberación anticipada: el titular libera su selección antes de cualquier intento de pago.
 * Sin cuerpo. 404 = no es suya o ruta no publicada; 409 = ya venció o ya hay un intento de pago.
 */
export type ReleaseResult = { apartadoId: string | null; reservaId: string | null; liberadoEnUtc: string };
export const releaseHold = (holdId: string) => apiPost<ReleaseResult>(`/api/apartados/${encodeURIComponent(holdId)}/liberar`, {});
export const releaseReservation = (id: string) => apiPost<ReleaseResult>(`/api/reservas/${encodeURIComponent(id)}/liberar`, {});

/* ---------- Reservas ---------- */

/** F32.3.2: para quién es el paquete (matrícula del beneficiario). `none` = sin número (no acumula sellos). */
export type Beneficiary = { mode: 'none' | 'self' | 'minor' | 'other'; number: string | null; personId?: string; label?: string };
export type Participant = {
  laneId: string;
  name: string;
  birth: string;
  tutorName: string;
  tutorBirth: string;
  /** F32.3.3: paquetes de esta persona (una sola línea). undefined = 1 (borradores anteriores). */
  quantity?: number;
  beneficiary?: Beneficiary;
  /** F36: cuántos de cada extra (por paquete; undefined = paquete sin extras). */
  extras?: ExtraPick[];
};
export const MAX_PACKAGES_PER_PERSON = 20;
export const qtyOf = (p: Pick<Participant, 'quantity'>) => Math.max(1, p.quantity ?? 1);
export const totalPackages = (ps: Pick<Participant, 'quantity'>[]) => ps.reduce((s, p) => s + qtyOf(p), 0);
/** Todos los participantes tienen matrícula → se puede enviar la asignación (la API exige el lote completo). */
export const allAssigned = (ps: Participant[]) => ps.length > 0 && ps.every((p) => p.beneficiary && p.beneficiary.mode !== 'none' && /^\d{9}$/.test(p.beneficiary.number ?? ''));

export type ApiReservation = {
  id: string;
  apartadoId: string;
  paqueteId: string;
  codigoPaquete: string;
  nombrePaquete: string;
  descripcionPaquete: string | null;
  incluyeMarkdown: string;
  requisitosMarkdown: string | null;
  fecha: string;
  hora: string;
  inicioUtc: string;
  vencePagoEnUtc: string;
  creadoEnUtc: string;
  precioPorPersona: number;
  precioSocioInformativo: number | null;
  total: number;
  estado: ReservationState;
  /** B07: el titular la liberó antes de pagar (el estado queda `Vencida`). */
  liberadoEnUtc?: string | null;
  /** F32.3.2: versión para asignar beneficiarios (PUT) y confirmar el importe al pagar. */
  versionBeneficiarios?: string;
  /** R06.1: asistencia, separada del pago (undefined = API anterior). */
  estadoAsistencia?: 'Pendiente' | 'Utilizada' | 'NoAsistio';
  /** F32.3.5: reserva gratis por canje de premio (total 0, «Pagada» sin pago). */
  esCanjePremio?: boolean;
  participantes: {
    lineaId: string;
    nombre: string;
    nacimiento: string;
    tutorNombre: string | null;
    tutorNacimiento: string | null;
    /** F04: número y nombre actuales de la línea. */
    numeroLinea?: number;
    nombreLinea?: string;
    /** F32.3.2/F32.3.3: beneficiario y paquetes de este participante. */
    clientePersonaId?: string | null;
    numeroCliente?: string | null;
    cantidadPaquetes?: number;
    /** B01: precio por paquete de esta persona (CARTAQ o general), su subtotal y si se aplicó la tarifa CARTAQ. Null = reserva anterior a B01. */
    precioUnitario?: number | null;
    subtotal?: number | null;
    aplicaTarifaCartaq?: boolean | null;
    /** F36: extras elegidos con el precio guardado en la reserva. */
    extras?: ChosenExtra[] | null;
  }[];
};

/** B01: la reserva trae el desglose por persona (precio unitario y subtotal). */
export const hasPriceBreakdown = (r: Pick<ApiReservation, 'participantes'>) => r.participantes.some((p) => p.precioUnitario != null && p.subtotal != null);

/** Estados de la reserva web. `Pagada` llega cuando el pago se confirma (Clip o registro manual). */
export type ReservationState = 'PendientePago' | 'Vencida' | 'Pagada';

export type ApiReservationSummary = {
  id: string;
  nombrePaquete: string;
  inicioUtc: string;
  vencePagoEnUtc: string;
  total: number;
  estado: ReservationState;
  /** B07: liberada por el titular antes de pagar. */
  liberadoEnUtc?: string | null;
  /** F04: participantes (= líneas) de la reserva. */
  cantidadParticipantes?: number;
  /** R06.1: asistencia (undefined = API anterior). */
  estadoAsistencia?: 'Pendiente' | 'Utilizada' | 'NoAsistio';
  /** F32.3.5: canje de premio. */
  esCanjePremio?: boolean;
};

/** B07: etiqueta de una reserva liberada por el titular antes de pagar (estado `Vencida` + `liberadoEnUtc`). */
export const RELEASED_LABEL = 'Liberada';

/** Etiqueta de las reservas gratis por canje de premio (no son ingreso). */
export const FREE_REWARD_LABEL = 'Canje / Gratis';

/** `acceptedRules`: el titular marcó «Conozco el reglamento…» (F40: la API debe exigirlo y guardar quién y cuándo). */
export function createReservation(input: { operationId: string; holdId: string; participants: Participant[]; acceptedRules: boolean }) {
  return apiPost<ApiReservation>('/api/reservas', {
    idOperacion: input.operationId,
    apartadoId: input.holdId,
    aceptaReglamento: input.acceptedRules,
    participantes: input.participants.map((p) => ({
      lineaId: p.laneId,
      nombre: p.name.trim(),
      nacimiento: p.birth,
      tutorNombre: p.tutorName.trim() || null,
      tutorNacimiento: p.tutorBirth || null,
      cantidadPaquetes: qtyOf(p),
      ...(p.extras ? { extras: toApiPicks(p.extras) } : {}),
    })),
  });
}

/**
 * F32.3.2/F32.3.3: asigna el lote COMPLETO de beneficiarios (una matrícula por línea) y sus paquetes, antes de pagar.
 * `admin` = rutas de mostrador (Administrador/Recepción). Reintentar con el mismo `operationId` devuelve el recibo original;
 * 409 = versión vieja o identidad que no coincide. Tras guardar, recargar la reserva para mostrar el total vigente.
 */
export function assignBeneficiaries(
  reservationId: string,
  input: { operationId: string; version: string; assignments: { laneId: string; number: string; quantity: number }[] },
  admin = false,
) {
  const base = admin ? '/api/reservas/administracion' : '/api/reservas';
  return apiPut<{ reservaId: string; version: string; completos: boolean; total?: number | null }>(`${base}/${encodeURIComponent(reservationId)}/beneficiarios`, {
    idOperacion: input.operationId,
    version: input.version,
    asignaciones: input.assignments.map((a) => ({ lineaId: a.laneId, numeroCliente: a.number, cantidadPaquetes: a.quantity })),
  });
}

export const getApiReservation = (id: string) => apiGet<ApiReservation>(`/api/reservas/${id}`);

export async function listMyReservations(): Promise<ApiReservationSummary[]> {
  const page = await apiGet<Page<ApiReservationSummary>>('/api/reservas', { pagina: 1, tamanoPagina: 20 });
  return page.elementos;
}

/* ---------- Utilidades ---------- */

/** Edad cumplida en la fecha de la actividad. */
export function ageOn(birth: string, onDate: string): number {
  const [by, bm, bd] = birth.split('-').map(Number) as [number, number, number];
  const [y, m, d] = onDate.split('-').map(Number) as [number, number, number];
  return y - by - (m < bm || (m === bm && d < bd) ? 1 : 0);
}

/** Valida participantes como la API (para avisar antes de enviar). */
export function participantProblem(p: Participant, activityDate: string, index: number): string | null {
  const who = `Participante ${index + 1}`;
  if (p.name.trim().length < 2) return `${who}: escribe su nombre completo.`;
  if (!p.birth) return `${who}: escribe su fecha de nacimiento.`;
  const age = ageOn(p.birth, activityDate);
  if (age < MIN_AGE) return `${who}: la edad mínima es de ${MIN_AGE} años.`;
  if (age < ADULT_AGE) {
    if (p.tutorName.trim().length < 2 || !p.tutorBirth) return `${who} es menor de edad: escribe el nombre y nacimiento de su tutor.`;
    if (ageOn(p.tutorBirth, activityDate) < ADULT_AGE) return `${who}: el tutor debe ser mayor de edad.`;
  }
  return null;
}

/** Mensaje cuando una misma persona (número de cliente) aparece en dos líneas. */
export const DUPLICATE_BENEFICIARY = 'Una misma persona no puede ocupar dos líneas. Para llevar varios paquetes, súbelos en «Paquetes» de su participante.';

/** Números de cliente que ya usan los demás participantes (para no repetir a la misma persona en dos líneas). */
export const numbersTakenByOthers = (list: Participant[], index: number) =>
  list.filter((_, j) => j !== index).map((x) => x.beneficiary?.number).filter((n): n is string => Boolean(n));

/** Índice del primer participante cuyo número de cliente ya está en otra línea (-1 = ninguno). */
export function duplicateBeneficiaryIndex(list: Participant[]): number {
  const seen = new Set<string>();
  for (const [i, p] of list.entries()) {
    const n = p.beneficiary?.number;
    if (!n) continue;
    if (seen.has(n)) return i;
    seen.add(n);
  }
  return -1;
}

/** Lo mismo que `participantProblem`, pero por campo (para marcar cada campo en rojo con su mensaje). */
export type ParticipantFieldErrors = Partial<Record<'name' | 'birth' | 'tutorName' | 'tutorBirth', string>>;
export function participantFieldErrors(p: Participant, activityDate: string): ParticipantFieldErrors {
  const out: ParticipantFieldErrors = {};
  if (p.name.trim().length < 2) out.name = 'Escribe su nombre completo.';
  if (!p.birth) out.birth = 'Escribe su fecha de nacimiento.';
  else {
    const age = ageOn(p.birth, activityDate);
    if (age < MIN_AGE) out.birth = `La edad mínima es de ${MIN_AGE} años.`;
    else if (age < ADULT_AGE) {
      if (p.tutorName.trim().length < 2) out.tutorName = 'Escribe el nombre de su tutor.';
      if (!p.tutorBirth) out.tutorBirth = 'Escribe la fecha de nacimiento de su tutor.';
      else if (ageOn(p.tutorBirth, activityDate) < ADULT_AGE) out.tutorBirth = 'El tutor debe ser mayor de edad.';
    }
  }
  return out;
}

const time = new Intl.DateTimeFormat('es-MX', { timeZone: CLUB_TZ, hour: '2-digit', minute: '2-digit', hour12: false });
const utc = (s: string) => new Date(/Z$|[+-]\d\d:\d\d$/.test(s) ? s : `${s}Z`);
/** Hora del club de un instante UTC ("14:35"). */
export const clubTime = (isoUtc: string) => time.format(utc(isoUtc));
export const msUntil = (isoUtc: string) => utc(isoUtc).getTime() - Date.now();

const longDay = new Intl.DateTimeFormat('es-MX', { timeZone: CLUB_TZ, weekday: 'long', day: 'numeric', month: 'long' });
export const clubLongDay = (isoUtc: string) => longDay.format(utc(isoUtc));

/** Convierte el Markdown simple de "qué incluye" en una lista de texto (sin HTML: seguro). */
export function markdownItems(md: string | null): string[] {
  return (md ?? '')
    .split(/\r?\n/)
    .map((l) => l.replace(/^\s*(?:[-*+]|\d+\.)\s+/, '').replace(/[*_`#>]/g, '').trim())
    .filter(Boolean);
}

/** Números de línea de una reserva (desde la API, F04). */
export const laneNumbersOf = (r: Pick<ApiReservation, 'participantes'>) =>
  r.participantes.map((p) => p.numeroLinea).filter((n): n is number => typeof n === 'number').sort((a, b) => a - b);
