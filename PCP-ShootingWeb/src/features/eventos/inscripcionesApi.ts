/*
 * Eventos V1 · venta, inscripciones, pago Clip y asistencia (docs/EVENTOS-V1.md, 15 dic).
 *   Público     GET  /api/eventos/{eventoId}/operacion                      (404 = evento informativo)
 *   Comprador   POST /api/eventos/{eventoId}/inscripciones                  { idOperacion, versionEvento, importeEsperado, numerosCliente[] }
 *               GET  /api/inscripciones-eventos · /{id} · /{id}/qr
 *               POST|GET /api/inscripciones-eventos/{id}/checkout/clip      (ClipCheckout tipo «inscripciones-eventos»)
 *   Personal    GET  /api/administracion/eventos/{eventoId}/operacion · /inscripciones · /api/administracion/inscripciones-eventos/{id}
 *               POST /api/administracion/eventos/{eventoId}/asistencia       { idOperacion, qr }   (Administrador / Recepción)
 *   Admin       PUT  /api/administracion/eventos/{eventoId}/operacion        (versión de OPERACIÓN; Guid vacío al crear)
 *               POST /api/administracion/eventos/{eventoId}/cancelacion | /reprogramacion  { idOperacion, version, motivo[, inicioUtc, finUtc] }
 *               POST /api/administracion/inscripciones-eventos/{id}/traslado { idOperacion, version, eventoDestinoId, versionDestino, motivo }
 * Sin reembolsos ni cancelación del comprador. La presencia del QR NO es admisión de tiro (R06.3), ni consumibles ni sellos.
 */
import { ApiError, apiGet, apiPost, apiPut, type Page } from '@/lib/api';

export const EMPTY_VERSION = '00000000-0000-0000-0000-000000000000';

export type EventOperation = {
  eventId: string;
  title: string;
  startUtc: string;
  endUtc: string;
  version: string;
  capacity: number;
  price: number;
  minAge: number;
  acceptsMinors: boolean;
  groupLimit: number;
  holdMinutes: number;
  open: boolean;
  cancelled: boolean;
  available: number;
};

export type AdminEventOperation = EventOperation & {
  paidPeople: number;
  heldPeople: number;
  attendances: number;
  collected: number;
  laneIds: string[];
};

type OperationDto = {
  eventoId: string;
  titulo: string;
  inicioUtc: string;
  finUtc: string;
  version: string;
  cupo: number;
  precioPorPersona: number;
  edadMinima: number;
  aceptaMenores: boolean;
  limiteGrupo: number;
  apartadoMinutos: number;
  inscripcionesAbiertas: boolean;
  cancelado: boolean;
  disponibles: number;
  personasPagadas?: number;
  personasApartadas?: number;
  asistencias?: number;
  importeCobrado?: number;
  lineasIds?: string[];
};

const toOperation = (d: OperationDto): AdminEventOperation => ({
  eventId: d.eventoId,
  title: d.titulo,
  startUtc: d.inicioUtc,
  endUtc: d.finUtc,
  version: d.version,
  capacity: d.cupo,
  price: Number(d.precioPorPersona),
  minAge: d.edadMinima,
  acceptsMinors: d.aceptaMenores,
  groupLimit: d.limiteGrupo,
  holdMinutes: d.apartadoMinutos,
  open: d.inscripcionesAbiertas,
  cancelled: d.cancelado,
  available: d.disponibles,
  paidPeople: d.personasPagadas ?? 0,
  heldPeople: d.personasApartadas ?? 0,
  attendances: d.asistencias ?? 0,
  collected: Number(d.importeCobrado ?? 0),
  laneIds: d.lineasIds ?? [],
});

/** 404 = el evento sigue siendo informativo (sin venta configurada). */
async function orNull<T>(run: () => Promise<T>): Promise<T | null> {
  try {
    return await run();
  } catch (e) {
    if (e instanceof ApiError && e.status === 404) return null;
    throw e;
  }
}

export const getEventOperation = (eventId: string) => orNull(async () => toOperation(await apiGet<OperationDto>(`/api/eventos/${eventId}/operacion`)) as EventOperation);
export const getAdminEventOperation = (eventId: string) => orNull(async () => toOperation(await apiGet<OperationDto>(`/api/administracion/eventos/${eventId}/operacion`)));

export type OperationInput = {
  version: string | null;
  capacity: number;
  price: number;
  minAge: number;
  acceptsMinors: boolean;
  groupLimit: number;
  holdMinutes: number;
  open: boolean;
  laneIds: string[];
};

export async function saveEventOperation(eventId: string, d: OperationInput): Promise<AdminEventOperation> {
  return toOperation(
    await apiPut<OperationDto>(`/api/administracion/eventos/${eventId}/operacion`, {
      version: d.version ?? EMPTY_VERSION,
      cupo: d.capacity,
      precioPorPersona: d.price,
      edadMinima: d.minAge,
      aceptaMenores: d.acceptsMinors,
      limiteGrupo: d.groupLimit,
      apartadoMinutos: d.holdMinutes,
      inscripcionesAbiertas: d.open,
      lineasIds: d.laneIds,
    }),
  );
}

/* ---------- Inscripciones ---------- */

export type RegistrationState = 'Apartada' | 'PagoEnProceso' | 'Pagada' | 'PagadaEventoCancelado' | 'Vencida';

export type Registration = {
  id: string;
  eventId: string;
  originalEventId: string;
  userId: string;
  version: string;
  total: number;
  quantity: number;
  createdUtc: string;
  expiresUtc: string;
  paidUtc: string | null;
  state: RegistrationState;
  participants: { id: string; number: string; name: string; attendedUtc: string | null }[];
  eventTitle: string;
  startUtc: string;
  endUtc: string;
};

type RegistrationDto = {
  id: string;
  eventoId: string;
  eventoOriginalId: string;
  usuarioId: string;
  version: string;
  total: number;
  cantidad: number;
  creadoEnUtc: string;
  venceEnUtc: string;
  pagoConfirmadoEnUtc: string | null;
  estado: string;
  participantes: { id: string; numeroCliente: string; nombre: string; asistenciaEnUtc: string | null }[];
  tituloEvento: string;
  inicioUtc: string;
  finUtc: string;
};

const STATES: RegistrationState[] = ['Apartada', 'PagoEnProceso', 'Pagada', 'PagadaEventoCancelado', 'Vencida'];

const toRegistration = (d: RegistrationDto): Registration => ({
  id: d.id,
  eventId: d.eventoId,
  originalEventId: d.eventoOriginalId,
  userId: d.usuarioId,
  version: d.version,
  total: Number(d.total),
  quantity: d.cantidad,
  createdUtc: d.creadoEnUtc,
  expiresUtc: d.venceEnUtc,
  paidUtc: d.pagoConfirmadoEnUtc,
  state: (STATES.includes(d.estado as RegistrationState) ? d.estado : 'Apartada') as RegistrationState,
  participants: (d.participantes ?? []).map((p) => ({ id: p.id, number: p.numeroCliente, name: p.nombre, attendedUtc: p.asistenciaEnUtc })),
  eventTitle: d.tituloEvento,
  startUtc: d.inicioUtc,
  endUtc: d.finUtc,
});

async function allPages(path: string): Promise<Registration[]> {
  const out: Registration[] = [];
  for (let pagina = 1; pagina <= 20; pagina++) {
    const page = await apiGet<Page<RegistrationDto>>(path, { pagina, tamanoPagina: 100 });
    out.push(...page.elementos.map(toRegistration));
    if (out.length >= page.total || page.elementos.length === 0) break;
  }
  return out;
}

/** Aparta el grupo: mismo `operationId` + mismo contenido = mismo apartado (reintento seguro). */
export async function createRegistration(eventId: string, input: { operationId: string; eventVersion: string; expectedTotal: number; numbers: string[] }): Promise<Registration> {
  return toRegistration(
    await apiPost<RegistrationDto>(`/api/eventos/${eventId}/inscripciones`, {
      idOperacion: input.operationId,
      versionEvento: input.eventVersion,
      importeEsperado: input.expectedTotal,
      numerosCliente: input.numbers,
    }),
  );
}

export const listMyRegistrations = () => allPages('/api/inscripciones-eventos');
export const getMyRegistration = async (id: string) => toRegistration(await apiGet<RegistrationDto>(`/api/inscripciones-eventos/${id}`));
export const getRegistrationQr = (id: string) => apiGet<{ participanteId: string; qr: string }[]>(`/api/inscripciones-eventos/${id}/qr`);

export const listEventRegistrations = (eventId: string) => allPages(`/api/administracion/eventos/${eventId}/inscripciones`);
export const getAdminRegistration = async (id: string) => toRegistration(await apiGet<RegistrationDto>(`/api/administracion/inscripciones-eventos/${id}`));

export async function registerEventAttendance(eventId: string, operationId: string, qr: string): Promise<Registration> {
  return toRegistration(await apiPost<RegistrationDto>(`/api/administracion/eventos/${eventId}/asistencia`, { idOperacion: operationId, qr }));
}

export async function cancelEvent(eventId: string, input: { operationId: string; version: string; reason: string }): Promise<AdminEventOperation> {
  return toOperation(await apiPost<OperationDto>(`/api/administracion/eventos/${eventId}/cancelacion`, { idOperacion: input.operationId, version: input.version, motivo: input.reason.trim() }));
}

export async function rescheduleEvent(eventId: string, input: { operationId: string; version: string; reason: string; startUtc: string; endUtc: string }): Promise<AdminEventOperation> {
  return toOperation(
    await apiPost<OperationDto>(`/api/administracion/eventos/${eventId}/reprogramacion`, {
      idOperacion: input.operationId,
      version: input.version,
      motivo: input.reason.trim(),
      inicioUtc: input.startUtc,
      finUtc: input.endUtc,
    }),
  );
}

export async function transferRegistration(id: string, input: { operationId: string; version: string; targetEventId: string; targetVersion: string; reason: string }): Promise<Registration> {
  return toRegistration(
    await apiPost<RegistrationDto>(`/api/administracion/inscripciones-eventos/${id}/traslado`, {
      idOperacion: input.operationId,
      version: input.version,
      eventoDestinoId: input.targetEventId,
      versionDestino: input.targetVersion,
      motivo: input.reason.trim(),
    }),
  );
}

/* ---------- Presentación ---------- */

export const REGISTRATION_LABEL: Record<RegistrationState, string> = {
  Apartada: 'Apartada · pendiente de pago',
  PagoEnProceso: 'Pago en proceso',
  Pagada: 'Pagada',
  PagadaEventoCancelado: 'Pagada · evento cancelado',
  Vencida: 'Vencida',
};

export const REGISTRATION_TONE: Record<RegistrationState, 'success' | 'warning' | 'danger' | 'neutral' | 'info'> = {
  Apartada: 'warning',
  PagoEnProceso: 'info',
  Pagada: 'success',
  PagadaEventoCancelado: 'danger',
  Vencida: 'neutral',
};

/** ¿Se puede pagar todavía? (apartada y sin vencer, o con un pago en proceso que hay que seguir consultando). */
export const payable = (r: Registration) => r.state === 'PagoEnProceso' || (r.state === 'Apartada' && new Date(r.expiresUtc).getTime() > Date.now());
