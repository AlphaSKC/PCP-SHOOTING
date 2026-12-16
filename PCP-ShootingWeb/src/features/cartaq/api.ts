/*
 * CARTAQ V1 (15 dic) · contratos docs/CARTAQ-V1.md y docs/CARTAQ-CONTRATACION.md
 *   GET  /api/cartaq/plan                                           público: cuotas, contratacionHabilitada, soloPruebas
 *   GET  /api/cartaq/cotizacion/{clientePersonaId}                  titular/tutor: Alta (inscripción + anualidad) o Renovación
 *   POST /api/cartaq/contrataciones                                 { idOperacion, clientePersonaId, tipoEsperado, importeEsperado, contratacionAnteriorId }
 *   GET  /api/cartaq/contrataciones[/{id}]                          propias y de mis menores
 *   POST|GET /api/cartaq/{id}/checkout/clip                         ClipCheckout tipo «cartaq» con versionCartaq (solo tras revisión aprobada)
 *   GET  /api/cartaq/beneficiarios/{clientePersonaId}/vigencia      { id, inicioVigencia, finVigenciaExclusivo } o 204
 *   GET  /api/cartaq/recargas · PUT /api/administracion/cartaq/recargas   tarifa base/unidad (Administrador)
 *   Personal: GET|POST /api/administracion/cartaq/cotizacion|contrataciones · /clientes/{persona}/contrataciones
 *             POST /api/administracion/cartaq/contrataciones/{id}/revision { version } (Administrador/Recepción)
 *             POST /api/administracion/cartaq/clientes/{persona}/regularizacion (Administrador)
 * Sin cobros recurrentes. La revisión presencial NO es pago; el pago confirmado activa (estado «Activada»).
 */
import { ApiError, apiGet, apiPost, apiPut, type Page } from '@/lib/api';

export type Plan = { code: string; enrollment: number; annual: number; firstTotal: number; years: number; rechargePct: number; enabled: boolean; testOnly: boolean; activation: string };
export async function getPlan(): Promise<Plan> {
  const d = await apiGet<{ codigo: string; inscripcion: number; anualidad: number; importeAlta: number; duracionAnios: number; porcentajePagoRecarga: number; contratacionHabilitada: boolean; soloPruebas: boolean; activacion: string }>('/api/cartaq/plan');
  return { code: d.codigo, enrollment: Number(d.inscripcion), annual: Number(d.anualidad), firstTotal: Number(d.importeAlta), years: d.duracionAnios, rechargePct: d.porcentajePagoRecarga, enabled: d.contratacionHabilitada, testOnly: d.soloPruebas, activation: d.activacion };
}

export type ContractKind = 'Alta' | 'Renovacion';
export type Quote = { personId: string; number: string; kind: ContractKind; enrollment: number; annual: number; total: number; previousId: string | null };
type QuoteDto = { clientePersonaId: string; numeroCliente: string; tipo: ContractKind; inscripcion: number; anualidad: number; total: number; contratacionAnteriorId: string | null };
const toQuote = (d: QuoteDto): Quote => ({ personId: d.clientePersonaId, number: d.numeroCliente, kind: d.tipo, enrollment: Number(d.inscripcion), annual: Number(d.anualidad), total: Number(d.total), previousId: d.contratacionAnteriorId });

export const getQuote = async (personId: string, staff = false) =>
  toQuote(await apiGet<QuoteDto>(staff ? `/api/administracion/cartaq/cotizacion/${personId}` : `/api/cartaq/cotizacion/${personId}`));

export type ContractState = 'PendientePago' | 'PagadaPendienteActivacion' | 'PagadaPendienteDefinicion' | 'Activada';
export type Contract = {
  id: string;
  personId: string;
  kind: ContractKind;
  state: ContractState;
  enrollment: number;
  annual: number;
  total: number;
  environment: string;
  version: string;
  createdUtc: string;
  paidUtc: string | null;
  from: string | null;
  untilExclusive: string | null;
  pendingReason: string;
  reviewedUtc: string | null;
};
type ContractDto = {
  id: string;
  clientePersonaId: string;
  tipo: ContractKind;
  estado: ContractState;
  inscripcion: number;
  anualidad: number;
  total: number;
  entorno: string;
  version: string;
  creadoEnUtc: string;
  pagoConfirmadoEnUtc: string | null;
  inicioPropuesto: string | null;
  finPropuestoExclusivo: string | null;
  motivoPendiente: string;
  revisionAprobadaEnUtc: string | null;
};
const toContract = (d: ContractDto): Contract => ({
  id: d.id,
  personId: d.clientePersonaId,
  kind: d.tipo,
  state: d.estado,
  enrollment: Number(d.inscripcion),
  annual: Number(d.anualidad),
  total: Number(d.total),
  environment: String(d.entorno),
  version: d.version,
  createdUtc: d.creadoEnUtc,
  paidUtc: d.pagoConfirmadoEnUtc,
  from: d.inicioPropuesto,
  untilExclusive: d.finPropuestoExclusivo,
  pendingReason: d.motivoPendiente ?? '',
  reviewedUtc: d.revisionAprobadaEnUtc ?? null,
});

/** Mismo `operationId` + mismo contenido = misma contratación (reintento seguro). */
export async function createContract(q: Quote, operationId: string, staff = false): Promise<Contract> {
  return toContract(
    await apiPost<ContractDto>(staff ? '/api/administracion/cartaq/contrataciones' : '/api/cartaq/contrataciones', {
      idOperacion: operationId,
      clientePersonaId: q.personId,
      tipoEsperado: q.kind,
      importeEsperado: q.total,
      contratacionAnteriorId: q.previousId,
    }),
  );
}

export const getMyContract = async (id: string) => toContract(await apiGet<ContractDto>(`/api/cartaq/contrataciones/${id}`));
export async function listMyContracts(): Promise<Contract[]> {
  const r = await apiGet<Page<ContractDto>>('/api/cartaq/contrataciones', { pagina: 1, tamanoPagina: 100 });
  return r.elementos.map(toContract);
}
export async function listPersonContracts(personId: string): Promise<Contract[]> {
  const r = await apiGet<Page<ContractDto>>(`/api/administracion/cartaq/clientes/${personId}/contrataciones`, { pagina: 1, tamanoPagina: 100 });
  return r.elementos.map(toContract);
}

/** Revisión presencial de documentos (Administrador/Recepción). Devuelve una versión NUEVA: el pago usa esa. */
export const approveReview = async (id: string, version: string) => toContract(await apiPost<ContractDto>(`/api/administracion/cartaq/contrataciones/${id}/revision`, { version }));

export type Validity = { id: string; from: string; untilExclusive: string };
/** null = sin vigencia hoy (204). */
export async function getValidity(personId: string): Promise<Validity | null> {
  const d = await apiGet<{ id: string; inicioVigencia: string; finVigenciaExclusivo: string } | undefined>(`/api/cartaq/beneficiarios/${personId}/vigencia`);
  return d ? { id: d.id, from: d.inicioVigencia, untilExclusive: d.finVigenciaExclusivo } : null;
}

export async function regularize(personId: string, input: { operationId: string; enrollmentCovered: boolean; reason: string }) {
  return apiPost<unknown>(`/api/administracion/cartaq/clientes/${personId}/regularizacion`, { idOperacion: input.operationId, inscripcionCubierta: input.enrollmentCovered, motivo: input.reason.trim() });
}

export type Recharge = { version: string; base: number | null; unit: string | null; member: number | null };
type RechargeDto = { version: string; tarifaBaseRecarga: number | null; unidadRecarga: string | null; tarifaSocioRecarga: number | null };
const toRecharge = (d: RechargeDto): Recharge => ({ version: d.version, base: d.tarifaBaseRecarga === null ? null : Number(d.tarifaBaseRecarga), unit: d.unidadRecarga, member: d.tarifaSocioRecarga === null ? null : Number(d.tarifaSocioRecarga) });
export const getRecharge = async () => toRecharge(await apiGet<RechargeDto>('/api/cartaq/recargas'));
export const saveRecharge = async (version: string, base: number | null, unit: string | null) =>
  toRecharge(await apiPut<RechargeDto>('/api/administracion/cartaq/recargas', { version, tarifaBaseRecarga: base, unidadRecarga: unit }));

/* ---------- Presentación ---------- */

/** Estado visible de una contratación: la revisión presencial va antes del pago. */
export function contractStatus(c: Contract): { label: string; tone: 'success' | 'warning' | 'danger' | 'neutral' | 'info' } {
  if (c.state === 'Activada') return { label: 'Activada', tone: 'success' };
  if (c.state === 'PagadaPendienteActivacion') return { label: 'Pagada · falta revisión presencial', tone: 'info' };
  if (c.state === 'PagadaPendienteDefinicion') return { label: 'Pagada · en revisión técnica', tone: 'warning' };
  return c.reviewedUtc ? { label: 'Documentos aprobados · por pagar', tone: 'info' } : { label: 'Pendiente de revisión presencial', tone: 'warning' };
}

export const canPay = (c: Contract) => c.state === 'PendientePago' && Boolean(c.reviewedUtc);
export const needsReview = (c: Contract) => !c.reviewedUtc && (c.state === 'PendientePago' || c.state === 'PagadaPendienteActivacion');
export const KIND_LABEL: Record<ContractKind, string> = { Alta: 'Alta (inscripción + anualidad)', Renovacion: 'Renovación anual' };

/** Último día incluido de un periodo con fin exclusivo (AAAA-MM-DD). */
export function lastDayOf(untilExclusive: string): string {
  const d = new Date(`${untilExclusive}T12:00:00Z`);
  d.setUTCDate(d.getUTCDate() - 1);
  return d.toISOString().slice(0, 10);
}

export const isMissing = (e: unknown) => e instanceof ApiError && e.missingRoute;
