/*
 * Responsivas (R06.3 base, 15 dic) · contrato docs/RESPONSIVAS-BASE.md
 *   GET  /api/responsivas/documento-activo                          { version, documento|null }
 *   GET  /api/administracion/responsivas/documentos                 (Administrador) versiones paginadas
 *   POST /api/administracion/responsivas/documentos                 (Administrador) crea versión inmutable (idOperacion)
 *   PUT  /api/administracion/responsivas/documento-activo           (Administrador) { version, documentoId|null } · 409 = recargar
 *   GET  /api/responsivas/pendientes                                participaciones propias/de mis menores (reservas pagadas por llegar)
 *   GET  /api/reservas/{reservaId}/responsivas                      estado por participante, documento, completas, motivoBloqueo
 *   POST /api/reservas/{reservaId}/responsivas/{participanteId}/firmas   { idOperacion, documentoId, acepto, trazos }
 *   GET  /api/reservas/{reservaId}/responsivas/firmas               historial (firmante: las suyas; personal: todas)
 *   GET  /api/responsivas/firmas/{id} · /descarga                   evidencia (JSON) · HTML imprimible (fetch + Blob)
 *   POST /api/administracion/responsivas/firmas/{id}/revision       (Administrador/Recepción) { idOperacion, aprobada, motivo }
 *   POST /api/administracion/responsivas/reservas/{id}/documento-oficial  (Administrador) demo → oficial
 * Un documento de prueba (esOficial=false) NUNCA habilita la llegada. Firma = trazos dibujados en un lienzo lógico 600×200.
 */
import { apiDownload, apiGet, apiPost, apiPut, type Page } from '@/lib/api';

export const CANVAS_W = 600;
export const CANVAS_H = 200;
export const MAX_STROKES = 32;
export const MAX_POINTS_PER_STROKE = 512;
export const MAX_POINTS = 4096;
export const EMPTY_VERSION = '00000000-0000-0000-0000-000000000000';

export type Point = { x: number; y: number };
export type Stroke = Point[];

export type WaiverDoc = { id: string; code: string; title: string; markdown: string; hash: string; official: boolean };
type DocDto = { id: string; codigoVersion: string; titulo: string; textoMarkdown: string; textoHash: string; esOficial: boolean };
const toDoc = (d: DocDto): WaiverDoc => ({ id: d.id, code: d.codigoVersion, title: d.titulo, markdown: d.textoMarkdown, hash: d.textoHash, official: d.esOficial });

export type AdminWaiverDoc = WaiverDoc & { approvalRef: string | null; createdUtc: string; createdBy: string };
type AdminDocDto = { documento: DocDto; referenciaAprobacionCliente: string | null; creadoEnUtc: string; creadoPorId: string };
const toAdminDoc = (d: AdminDocDto): AdminWaiverDoc => ({ ...toDoc(d.documento), approvalRef: d.referenciaAprobacionCliente, createdUtc: d.creadoEnUtc, createdBy: d.creadoPorId });

export type ActiveDoc = { version: string; doc: WaiverDoc | null };

export async function getActiveWaiver(): Promise<ActiveDoc> {
  const r = await apiGet<{ version: string; documento: DocDto | null }>('/api/responsivas/documento-activo');
  return { version: r.version, doc: r.documento ? toDoc(r.documento) : null };
}

export async function listWaiverDocs(pagina = 1, tamanoPagina = 20): Promise<Page<AdminWaiverDoc>> {
  const r = await apiGet<Page<AdminDocDto>>('/api/administracion/responsivas/documentos', { pagina, tamanoPagina });
  return { ...r, elementos: r.elementos.map(toAdminDoc) };
}

export async function createWaiverDoc(input: { operationId: string; code: string; title: string; markdown: string; official: boolean; approvalRef: string | null }): Promise<AdminWaiverDoc> {
  return toAdminDoc(
    await apiPost<AdminDocDto>('/api/administracion/responsivas/documentos', {
      idOperacion: input.operationId,
      codigoVersion: input.code.trim(),
      titulo: input.title.trim(),
      textoMarkdown: input.markdown,
      esOficial: input.official,
      referenciaAprobacionCliente: input.official ? input.approvalRef?.trim() || null : null,
    }),
  );
}

/** `documentId=null` detiene nuevos expedientes (nadie puede empezar a firmar). */
export async function setActiveWaiver(version: string, documentId: string | null): Promise<ActiveDoc> {
  const r = await apiPut<{ version: string; documento: DocDto | null }>('/api/administracion/responsivas/documento-activo', { version: version || EMPTY_VERSION, documentoId: documentId });
  return { version: r.version, doc: r.documento ? toDoc(r.documento) : null };
}

/* ---------- Estado por reserva ---------- */

export type WaiverState = 'Pendiente' | 'Firmada' | 'Revisada' | 'Rechazada' | 'DatosCambiados';
export const WAIVER_LABEL: Record<WaiverState, string> = {
  Pendiente: 'Falta firmar',
  Firmada: 'Firmada · por revisar',
  Revisada: 'Aprobada',
  Rechazada: 'Rechazada · firmar de nuevo',
  DatosCambiados: 'Datos cambiaron · firmar de nuevo',
};
export const WAIVER_TONE: Record<WaiverState, 'success' | 'warning' | 'danger' | 'neutral' | 'info'> = {
  Pendiente: 'warning',
  Firmada: 'info',
  Revisada: 'success',
  Rechazada: 'danger',
  DatosCambiados: 'danger',
};
const STATES: WaiverState[] = ['Pendiente', 'Firmada', 'Revisada', 'Rechazada', 'DatosCambiados'];

export type WaiverParticipant = { participantId: string; name: string; number: string | null; state: WaiverState; canSign: boolean; canView: boolean; signatureId: string | null };
export type ReservationWaivers = { reservationId: string; doc: WaiverDoc | null; complete: boolean; blockReason: string | null; participants: WaiverParticipant[] };

type StateDto = {
  reservaId: string;
  documento: DocDto | null;
  completas: boolean;
  motivoBloqueo: string | null;
  participantes: { participanteId: string; nombre: string; numeroCliente: string | null; estado: string; puedeFirmar: boolean; puedeConsultar: boolean; firmaId: string | null }[];
};
const toState = (d: StateDto): ReservationWaivers => ({
  reservationId: d.reservaId,
  doc: d.documento ? toDoc(d.documento) : null,
  complete: d.completas,
  blockReason: d.motivoBloqueo,
  participants: d.participantes.map((p) => ({
    participantId: p.participanteId,
    name: p.nombre,
    number: p.numeroCliente,
    state: (STATES.includes(p.estado as WaiverState) ? p.estado : 'Pendiente') as WaiverState,
    canSign: p.puedeFirmar,
    canView: p.puedeConsultar,
    signatureId: p.firmaId,
  })),
});

export const getReservationWaivers = async (reservationId: string) => toState(await apiGet<StateDto>(`/api/reservas/${reservationId}/responsivas`));

export type PendingWaiver = { reservationId: string; participantId: string; packageName: string; date: string; time: string };
export async function listMyPendingWaivers(): Promise<PendingWaiver[]> {
  const r = await apiGet<Page<{ reservaId: string; participanteId: string; nombrePaquete: string; fecha: string; hora: string }>>('/api/responsivas/pendientes', { pagina: 1, tamanoPagina: 100 });
  return r.elementos.map((p) => ({ reservationId: p.reservaId, participantId: p.participanteId, packageName: p.nombrePaquete, date: p.fecha, time: p.hora.slice(0, 5) }));
}

/* ---------- Firma ---------- */

export type Review = { id: string; approved: boolean; reason: string | null; reviewedUtc: string };
export type Signature = {
  id: string;
  reservationId: string;
  participantId: string;
  sequence: number;
  participantName: string;
  participantAge: number;
  number: string;
  signerName: string;
  isTutor: boolean;
  packageName: string;
  date: string;
  time: string;
  signedUtc: string;
  doc: WaiverDoc;
  strokes: Stroke[];
  signatureHash: string;
  evidenceHash: string;
  review: Review | null;
};
type SignatureDto = {
  id: string;
  reservaId: string;
  participanteId: string;
  secuencia: number;
  nombreParticipante: string;
  edadParticipante: number;
  numeroCliente: string;
  nombreFirmante: string;
  esTutor: boolean;
  nombrePaquete: string;
  fechaReserva: string;
  horaReserva: string;
  firmadoEnUtc: string;
  documento: DocDto;
  trazos: { x: number; y: number }[][] | null;
  firmaHash: string;
  evidenciaHash: string;
  revision: { id: string; aprobada: boolean; motivo: string | null; revisadoEnUtc: string } | null;
};
const toSignature = (d: SignatureDto): Signature => ({
  id: d.id,
  reservationId: d.reservaId,
  participantId: d.participanteId,
  sequence: d.secuencia,
  participantName: d.nombreParticipante,
  participantAge: d.edadParticipante,
  number: d.numeroCliente,
  signerName: d.nombreFirmante,
  isTutor: d.esTutor,
  packageName: d.nombrePaquete,
  date: d.fechaReserva,
  time: d.horaReserva.slice(0, 5),
  signedUtc: d.firmadoEnUtc,
  doc: toDoc(d.documento),
  strokes: (d.trazos ?? []).map((s) => s.map((p) => ({ x: Number(p.x), y: Number(p.y) }))),
  signatureHash: d.firmaHash,
  evidenceHash: d.evidenciaHash,
  review: d.revision ? { id: d.revision.id, approved: d.revision.aprobada, reason: d.revision.motivo, reviewedUtc: d.revision.revisadoEnUtc } : null,
});

/** Mismo `operationId` + mismos trazos = misma firma (reintento seguro). */
export async function signWaiver(reservationId: string, participantId: string, input: { operationId: string; documentId: string; strokes: Stroke[] }): Promise<Signature> {
  return toSignature(
    await apiPost<SignatureDto>(`/api/reservas/${reservationId}/responsivas/${participantId}/firmas`, {
      idOperacion: input.operationId,
      documentoId: input.documentId,
      acepto: true,
      trazos: input.strokes,
    }),
  );
}

export const getSignature = async (id: string) => toSignature(await apiGet<SignatureDto>(`/api/responsivas/firmas/${id}`));

export type SignatureHistoryItem = { id: string; participantId: string; sequence: number; code: string; official: boolean; signedUtc: string; approved: boolean | null };
export async function listSignatureHistory(reservationId: string): Promise<SignatureHistoryItem[]> {
  const r = await apiGet<Page<{ id: string; participanteId: string; secuencia: number; codigoVersion: string; esOficial: boolean; firmadoEnUtc: string; revisionAprobada: boolean | null }>>(
    `/api/reservas/${reservationId}/responsivas/firmas`,
    { pagina: 1, tamanoPagina: 100 },
  );
  return r.elementos.map((f) => ({ id: f.id, participantId: f.participanteId, sequence: f.secuencia, code: f.codigoVersion, official: f.esOficial, signedUtc: f.firmadoEnUtc, approved: f.revisionAprobada }));
}

/** Descarga autenticada (HTML imprimible; desde el navegador se guarda como PDF). Sin URL pública. */
export const downloadSignature = (id: string, name: string) =>
  apiDownload(`/api/responsivas/firmas/${id}/descarga`, {}, `responsiva-${name.trim().toLowerCase().replace(/[^a-z0-9]+/gi, '-') || id.slice(0, 8)}.html`);

export async function reviewSignature(id: string, input: { operationId: string; approved: boolean; reason: string }): Promise<Review> {
  const r = await apiPost<{ id: string; aprobada: boolean; motivo: string | null; revisadoEnUtc: string }>(`/api/administracion/responsivas/firmas/${id}/revision`, {
    idOperacion: input.operationId,
    aprobada: input.approved,
    motivo: input.reason.trim() || null,
  });
  return { id: r.id, approved: r.aprobada, reason: r.motivo, reviewedUtc: r.revisadoEnUtc };
}

/** Demo → oficial en una reserva (una sola vez, antes de la llegada). Todos vuelven a firmar. */
export async function switchToOfficial(reservationId: string, input: { operationId: string; documentId: string }): Promise<ReservationWaivers> {
  return toState(await apiPost<StateDto>(`/api/administracion/responsivas/reservas/${reservationId}/documento-oficial`, { idOperacion: input.operationId, documentoId: input.documentId }));
}

/** Cuenta de puntos y validación local antes de enviar (la API vuelve a validar). */
export function strokesProblem(strokes: Stroke[]): string | null {
  const valid = strokes.filter((s) => s.length >= 2);
  if (valid.length === 0) return 'Dibuja tu firma en el recuadro.';
  if (valid.length > MAX_STROKES) return `La firma tiene demasiados trazos (máximo ${MAX_STROKES}). Bórrala y fírmala de nuevo.`;
  const total = valid.reduce((n, s) => n + s.length, 0);
  if (total > MAX_POINTS) return 'La firma es demasiado larga. Bórrala y fírmala de nuevo con menos detalle.';
  return null;
}
