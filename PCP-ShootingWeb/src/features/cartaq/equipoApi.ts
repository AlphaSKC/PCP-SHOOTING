/**
 * B02 · equipo propio CARTAQ (docs/EQUIPO-PROPIO-CARTAQ.md). Solo Administrador o Recepción.
 *   GET/POST /api/administracion/cartaq/beneficiarios/{persona}/equipos            equipos registrados del beneficiario
 *   GET/POST /api/reservas/administracion/{reserva}/participantes/{participante}/equipo   historial / declaración de la visita
 *   POST     …/equipo/revision                                                    revisión presencial (coincide + < 140 J)
 * Cada escritura lleva `idOperacion` (mismo UUID y cuerpo al reintentar) y la `version` más reciente; 409 = recargar.
 */
import { apiGet, apiPost } from '@/lib/api';

export type Gear = { id: string; identifier: string; description: string; registeredUtc: string };
export type GearState = 'Pendiente' | 'Aprobada' | 'Rechazada';
export type GearEntry = { version: string; gearId: string; state: GearState; matches: boolean | null; meetsCondition: boolean | null; dateUtc: string };

type GearDto = { id: string; identificador: string; descripcion: string; registradoPorId: string; registradoEnUtc: string };
type EntryDto = { version: string; participanteId: string; equipoId: string; estado: GearState; coincide: boolean | null; cumpleCondicion: boolean | null; actorId: string; fechaUtc: string };

const gearOf = (d: GearDto): Gear => ({ id: d.id, identifier: d.identificador, description: d.descripcion, registeredUtc: d.registradoEnUtc });
const entryOf = (d: EntryDto): GearEntry => ({ version: d.version, gearId: d.equipoId, state: d.estado, matches: d.coincide, meetsCondition: d.cumpleCondicion, dateUtc: d.fechaUtc });

const gearBase = (personId: string) => `/api/administracion/cartaq/beneficiarios/${encodeURIComponent(personId)}/equipos`;
const visitBase = (reservationId: string, participantId: string) =>
  `/api/reservas/administracion/${encodeURIComponent(reservationId)}/participantes/${encodeURIComponent(participantId)}/equipo`;

export const IDENTIFIER_MAX = 80;
export const DESCRIPTION_MAX = 200;

export const listGear = async (personId: string) => (await apiGet<GearDto[]>(gearBase(personId))).map(gearOf);

export const registerGear = async (personId: string, operationId: string, identifier: string, description: string) =>
  gearOf(await apiPost<GearDto>(gearBase(personId), { idOperacion: operationId, identificador: identifier.trim(), descripcion: description.trim() }));

/** Historial de la visita, el más reciente primero. */
export const getVisitGear = async (reservationId: string, participantId: string) => (await apiGet<EntryDto[]>(visitBase(reservationId, participantId))).map(entryOf);

/** Declara (o reemplaza, con la versión más reciente) el equipo que trae el participante en esta visita. */
export const declareGear = async (reservationId: string, participantId: string, operationId: string, gearId: string, version?: string) =>
  entryOf(await apiPost<EntryDto>(visitBase(reservationId, participantId), { idOperacion: operationId, equipoId: gearId, ...(version ? { version } : {}) }));

/** Revisión presencial: si `matches` o `meetsCondition` es falso, queda rechazada. */
export const reviewGear = async (reservationId: string, participantId: string, operationId: string, version: string, matches: boolean, meetsCondition: boolean) =>
  entryOf(await apiPost<EntryDto>(`${visitBase(reservationId, participantId)}/revision`, { idOperacion: operationId, version, coincide: matches, cumpleCondicion: meetsCondition }));

export const GEAR_BADGE: Record<GearState, { label: string; tone: 'warning' | 'success' | 'danger' }> = {
  Pendiente: { label: 'Por revisar', tone: 'warning' },
  Aprobada: { label: 'Aprobado', tone: 'success' },
  Rechazada: { label: 'Rechazado', tone: 'danger' },
};
