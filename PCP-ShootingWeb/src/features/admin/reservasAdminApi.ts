/*
 * Reservas en el panel · API real (R04.2). Administrador y Recepción.
 *   GET  /api/reservas/administracion?fecha&estado&pagina&tamanoPagina   (resumen con cliente, personas, total, estado)
 *   GET  /api/reservas/administracion/{id}                               (detalle con participantes y número de línea)
 *   POST /api/reservas/mostrador  { idOperacion, clienteId, paqueteId, fecha, hora, participantes[] }
 *        Cliente registrado y activo; sin apartado; permite turnos dentro de la anticipación web
 *        mientras no hayan comenzado. Queda PendientePago hasta que el titular paga con Clip desde su cuenta.
 *   GET  /api/reservas/mostrador/clientes?busqueda&pagina&tamanoPagina   (F18: clientes activos, Admin y Recepción)
 * Pendiente en la API (ver docs/ROADMAP.md §8):
 * R06.1 (2 dic): listados y detalle traen `estadoAsistencia`; las llegadas viven en features/llegadas/api.ts.
 */
import { toApiPicks } from '@/features/reservas/extrasApi';
import { ApiError, apiGet, apiPost, type Page } from '@/lib/api';
import { getAvailability, qtyOf, type ApiDay, type Participant, type ReservationState } from '@/features/reservas/reservasApi';

export type AdminReservation = {
  id: string;
  clientId: string;
  clientName: string;
  clientPhone: string | null;
  /** Correo del cliente: undefined = la API aún no lo envía en la reserva (pedido a Kevin); null = sin correo. */
  clientEmail?: string | null;
  packageName: string;
  date: string;
  time: string;
  startUtc: string;
  total: number;
  state: ReservationState;
  people: number;
  /** R06.1: asistencia (undefined = API anterior). */
  attendance?: 'Pendiente' | 'Utilizada' | 'NoAsistio';
  /** F32.3.5: reserva gratis por canje de premio (total 0, sin pago). */
  freeReward?: boolean;
  /** B07: el cliente la liberó antes de pagar (estado Vencida). */
  released?: boolean;
};

export type AdminReservationDetail = AdminReservation & {
  packageCode: string;
  pricePerPerson: number;
  payDeadlineUtc: string;
  createdUtc: string;
  participants: { laneId: string; lane: number; name: string; birth: string; tutorName: string | null; tutorBirth: string | null; number: string | null; quantity: number; unitPrice: number | null; subtotal: number | null; cartaq: boolean; participantId: string | null; personId: string | null; extras: { name: string; price: number; quantity: number; atClub: boolean }[] }[];
  /** F32.3.2: versión para asignar beneficiarios. */
  beneficiariesVersion: string | null;
  /** F40: quién aceptó el reglamento, cuándo y qué enlace se le mostró (null = sin registro: reservas anteriores y canjes). */
  rulesAcceptedBy: string | null;
  rulesAcceptedUtc: string | null;
  rulesUrl: string | null;
};

type ApiSummary = {
  id: string;
  clienteId: string;
  nombreCliente: string;
  telefonoCliente: string | null;
  /** Solicitado a backend (14 dic): correo de Supabase Auth del cliente. */
  correoCliente?: string | null;
  nombrePaquete: string;
  fecha: string;
  hora: string;
  inicioUtc: string;
  total: number;
  estado: ReservationState;
  cantidadParticipantes: number;
  estadoAsistencia?: 'Pendiente' | 'Utilizada' | 'NoAsistio';
  esCanjePremio?: boolean;
  liberadoEnUtc?: string | null;
};

type ApiDetail = Omit<ApiSummary, 'cantidadParticipantes'> & {
  codigoPaquete: string;
  precioPorPersona: number;
  vencePagoEnUtc: string;
  creadoEnUtc: string;
  participantes: { lineaId: string; numeroLinea: number; nombre: string; nacimiento: string; tutorNombre: string | null; tutorNacimiento: string | null; numeroCliente?: string | null; cantidadPaquetes?: number; precioUnitario?: number | null; subtotal?: number | null; aplicaTarifaCartaq?: boolean | null; participanteId?: string | null; clientePersonaId?: string | null; extras?: { extraId: string; nombre: string; precio: number; cantidad?: number; enClub?: boolean }[] | null }[];
  versionBeneficiarios?: string;
  reglamentoAceptadoPorId?: string | null;
  reglamentoAceptadoEnUtc?: string | null;
  reglamentoUrl?: string | null;
};

const toSummary = (r: ApiSummary): AdminReservation => ({
  id: r.id,
  clientId: r.clienteId,
  clientName: r.nombreCliente,
  clientPhone: r.telefonoCliente,
  clientEmail: r.correoCliente,
  packageName: r.nombrePaquete,
  date: r.fecha,
  time: r.hora.slice(0, 5),
  startUtc: r.inicioUtc,
  total: r.total,
  state: r.estado,
  people: r.cantidadParticipantes,
  attendance: r.estadoAsistencia,
  freeReward: Boolean(r.esCanjePremio),
  released: Boolean(r.liberadoEnUtc),
});

/** Todas las reservas de una fecha local del club (recorre las páginas). */
export async function listReservationsByDate(date: string): Promise<AdminReservation[]> {
  const out: AdminReservation[] = [];
  for (let pagina = 1; pagina <= 20; pagina++) {
    const page = await apiGet<Page<ApiSummary>>('/api/reservas/administracion', { fecha: date, pagina, tamanoPagina: 100 });
    out.push(...page.elementos.map(toSummary));
    if (out.length >= page.total || page.elementos.length === 0) break;
  }
  return out.sort((a, b) => a.time.localeCompare(b.time) || a.clientName.localeCompare(b.clientName, 'es'));
}

export async function getReservationDetail(id: string): Promise<AdminReservationDetail> {
  const r = await apiGet<ApiDetail>(`/api/reservas/administracion/${id}`);
  return {
    ...toSummary({ ...r, cantidadParticipantes: r.participantes.length }),
    packageCode: r.codigoPaquete,
    pricePerPerson: r.precioPorPersona,
    payDeadlineUtc: r.vencePagoEnUtc,
    createdUtc: r.creadoEnUtc,
    beneficiariesVersion: r.versionBeneficiarios ?? null,
    rulesAcceptedBy: r.reglamentoAceptadoPorId ?? null,
    rulesAcceptedUtc: r.reglamentoAceptadoEnUtc ?? null,
    rulesUrl: r.reglamentoUrl ?? null,
    participants: r.participantes
      .map((p) => ({ laneId: p.lineaId, lane: p.numeroLinea, name: p.nombre, birth: p.nacimiento, tutorName: p.tutorNombre, tutorBirth: p.tutorNacimiento, number: p.numeroCliente ?? null, quantity: p.cantidadPaquetes ?? 1, unitPrice: p.precioUnitario ?? null, subtotal: p.subtotal ?? null, cartaq: p.aplicaTarifaCartaq === true, participantId: p.participanteId ?? null, personId: p.clientePersonaId ?? null, extras: (p.extras ?? []).map((x) => ({ name: x.nombre, price: x.precio, quantity: x.cantidad ?? 1, atClub: Boolean(x.enClub) })) }))
      .sort((a, b) => a.lane - b.lane),
  };
}

/** Detalles de varias reservas (para el mapa de líneas del día), de 6 en 6. */
export async function getDetails(ids: string[]): Promise<AdminReservationDetail[]> {
  const out: AdminReservationDetail[] = [];
  for (let i = 0; i < ids.length; i += 6) {
    const chunk = await Promise.all(ids.slice(i, i + 6).map((id) => getReservationDetail(id).catch(() => null)));
    out.push(...chunk.filter((d): d is AdminReservationDetail => d !== null));
  }
  return out;
}

/** Reserva de mostrador para un cliente registrado. `operationId` se conserva en reintentos. */
export function createCounterReservation(input: {
  operationId: string;
  clientId: string;
  packageId: string;
  date: string;
  time: string;
  participants: Participant[];
  /** F40: el personal confirma que el cliente conoce y acepta el reglamento (sin esto la API responde 400). */
  acceptedRules: boolean;
}) {
  return apiPost<{ id: string; vencePagoEnUtc: string; total: number; estado: ReservationState }>('/api/reservas/mostrador', {
    idOperacion: input.operationId,
    aceptaReglamento: input.acceptedRules,
    clienteId: input.clientId,
    paqueteId: input.packageId,
    fecha: input.date,
    hora: input.time.length === 5 ? `${input.time}:00` : input.time,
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

/** Etiqueta y tono de cada estado en el panel. */
export const STATE_VIEW: Record<ReservationState, { label: string; status: 'pendiente_pago' | 'confirmada' | 'vencida' }> = {
  PendientePago: { label: 'Pendiente de pago', status: 'pendiente_pago' },
  Pagada: { label: 'Pagada', status: 'confirmada' },
  Vencida: { label: 'Vencida', status: 'vencida' },
};

/** Cliente elegible para una reserva de mostrador (F18 devuelve solo estos tres datos). */
export type CounterClient = { id: string; nombre: string; telefono: string | null };
export type CounterClientPage = { items: CounterClient[]; total: number; page: number; pageSize: number };
const CLIENT_PAGE = 20;

/**
 * Busca clientes activos por nombre o teléfono (F18, mínimo 2 caracteres).
 * Mientras Azure no publique F18 (404): el Administrador usa el directorio de perfiles; Recepción recibe `null` (pendiente).
 */
export async function searchCounterClients(q: string, page: number, isAdmin: boolean): Promise<CounterClientPage | null> {
  const busqueda = q.trim();
  const query = { busqueda, pagina: page, tamanoPagina: CLIENT_PAGE };
  try {
    const r = await apiGet<Page<CounterClient>>('/api/reservas/mostrador/clientes', query);
    return { items: r.elementos.map(({ id, nombre, telefono }) => ({ id, nombre, telefono })), total: r.total, page: r.pagina, pageSize: r.tamanoPagina };
  } catch (e) {
    if (!(e instanceof ApiError && e.missingRoute)) throw e;
    if (!isAdmin) return null;
    const r = await apiGet<Page<CounterClient>>('/api/perfiles', { ...query, rol: 'Cliente', activo: true });
    return { items: r.elementos.map(({ id, nombre, telefono }) => ({ id, nombre, telefono })), total: r.total, page: r.pagina, pageSize: r.tamanoPagina };
  }
}

/**
 * F19: disponibilidad para el personal (GET /api/reservas/mostrador/disponibilidad, Recepción y Administrador).
 * Omite solo la anticipación mínima web: los turnos próximos traen el estado real de cada línea.
 * `staff = false` → la ruta no está publicada y se usó la consulta pública (líneas «FueraDeAnticipacion» sin estado real).
 */
export async function getCounterAvailability(packageId: string, date: string, people: number): Promise<{ day: ApiDay; staff: boolean }> {
  try {
    const day = await apiGet<ApiDay>('/api/reservas/mostrador/disponibilidad', { paqueteId: packageId, fecha: date, personas: people });
    return { day, staff: true };
  } catch (e) {
    if (!(e instanceof ApiError && e.missingRoute)) throw e;
    return { day: await getAvailability(packageId, date, people), staff: false };
  }
}
