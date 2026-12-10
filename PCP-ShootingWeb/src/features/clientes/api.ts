/*
 * F32.3.1 · Matrícula personal y menores (docs/CLIENTES-PERSONAS.md, 3 dic).
 *   Propias (sesión):  GET/PUT /api/clientes/yo · GET/POST /api/clientes/yo/menores · GET/PUT /api/clientes/yo/menores/{id}
 *   Búsqueda mínima:   GET /api/clientes/beneficiarios/{numero}  → { id, numeroCliente, tipo, nombre }
 *   Asistidas (Administrador/Recepción): GET/POST /api/clientes/administracion/tutores/{usuarioId}/menores
 *                                        GET/PUT  /api/clientes/administracion/menores/{id}
 * Matrícula = texto de 9 dígitos, permanente; identifica, NO autoriza. Escrituras con idOperacion (+ version) y recibo:
 * repetir devuelve la respuesta original → tras guardar se vuelve a consultar. 409 = versión vieja → recargar.
 * Rutas no publicadas → `null` = «pendiente».
 */
import { ApiError, apiGet, apiPost, apiPut, type Page } from '@/lib/api';

export type PersonKind = 'Adulto' | 'Menor';

export type Person = {
  id: string;
  number: string;
  kind: PersonKind;
  name: string;
  /** YYYY-MM-DD o null (adultos anteriores sin fecha declarada). */
  birth: string | null;
  active: boolean;
  version: string;
  createdUtc: string;
};

type PersonDto = {
  id: string;
  numeroCliente: string;
  tipo: PersonKind;
  nombre: string;
  nacimiento: string | null;
  activo: boolean;
  version: string;
  creadoEnUtc: string;
};

export type BeneficiaryMatch = { id: string; number: string; kind: PersonKind; name: string };

const toPerson = (d: PersonDto): Person => ({
  id: d.id,
  number: d.numeroCliente,
  kind: d.tipo,
  name: d.nombre,
  birth: d.nacimiento ? d.nacimiento.slice(0, 10) : null,
  active: d.activo,
  version: d.version,
  createdUtc: d.creadoEnUtc,
});

async function orPending<T>(run: () => Promise<T>): Promise<T | null> {
  try {
    return await run();
  } catch (e) {
    if (e instanceof ApiError && e.missingRoute) return null;
    throw e;
  }
}

async function allPages(path: string): Promise<Person[]> {
  const out: Person[] = [];
  for (let pagina = 1; pagina <= 20; pagina++) {
    const page = await apiGet<Page<PersonDto>>(path, { pagina, tamanoPagina: 100 });
    out.push(...page.elementos.map(toPerson));
    if (out.length >= page.total || page.elementos.length === 0) break;
  }
  return out;
}

/* ---------- Propias ---------- */

/** Identidad propia. `undefined` = ruta no publicada; `null` = aún no existe (se crea al guardar el nacimiento). */
export async function getMyPerson(): Promise<Person | null | undefined> {
  try {
    const d = await apiGet<PersonDto>('/api/clientes/yo');
    // Respuesta sin matrícula (forma inesperada): se trata como «sin identidad» en lugar de romper el perfil.
    return d && typeof d.numeroCliente === 'string' ? toPerson(d) : null;
  } catch (e) {
    if (e instanceof ApiError && e.missingRoute) return undefined;
    if (e instanceof ApiError && e.status === 404) return null;
    throw e;
  }
}

/** Completar/corregir la fecha de nacimiento del adulto (requisito para registrar menores). */
export async function saveMyBirth(input: { operationId: string; version: string | null; birth: string }): Promise<Person> {
  return toPerson(await apiPut<PersonDto>('/api/clientes/yo', { idOperacion: input.operationId, version: input.version, nacimiento: input.birth }));
}

export const listMyMinors = () => orPending(() => allPages('/api/clientes/yo/menores'));

export type MinorInput = { operationId: string; name: string; birth: string };
export type MinorUpdate = MinorInput & { version: string; active: boolean };

export async function createMyMinor(m: MinorInput): Promise<Person> {
  return toPerson(await apiPost<PersonDto>('/api/clientes/yo/menores', { idOperacion: m.operationId, nombre: m.name.trim(), nacimiento: m.birth }));
}

export async function updateMyMinor(id: string, m: MinorUpdate): Promise<Person> {
  return toPerson(
    await apiPut<PersonDto>(`/api/clientes/yo/menores/${encodeURIComponent(id)}`, {
      idOperacion: m.operationId,
      version: m.version,
      nombre: m.name.trim(),
      nacimiento: m.birth,
      activo: m.active,
    }),
  );
}

/** Confirma un beneficiario por matrícula exacta (adultos activos; menores solo para su tutor o el personal). 404 = no encontrado. */
export async function findBeneficiary(number: string): Promise<BeneficiaryMatch | null> {
  try {
    const d = await apiGet<{ id: string; numeroCliente: string; tipo: PersonKind; nombre: string }>(`/api/clientes/beneficiarios/${encodeURIComponent(number)}`);
    return { id: d.id, number: d.numeroCliente, kind: d.tipo, name: d.nombre };
  } catch (e) {
    if (e instanceof ApiError && e.status === 404 && !e.missingRoute) return null;
    throw e;
  }
}

/* ---------- Asistidas (Administrador / Recepción) ---------- */

export const listTutorMinors = (userId: string) => orPending(() => allPages(`/api/clientes/administracion/tutores/${encodeURIComponent(userId)}/menores`));

export async function createTutorMinor(userId: string, m: MinorInput): Promise<Person> {
  return toPerson(
    await apiPost<PersonDto>(`/api/clientes/administracion/tutores/${encodeURIComponent(userId)}/menores`, { idOperacion: m.operationId, nombre: m.name.trim(), nacimiento: m.birth }),
  );
}

export async function updateMinorAssisted(id: string, m: MinorUpdate): Promise<Person> {
  return toPerson(
    await apiPut<PersonDto>(`/api/clientes/administracion/menores/${encodeURIComponent(id)}`, {
      idOperacion: m.operationId,
      version: m.version,
      nombre: m.name.trim(),
      nacimiento: m.birth,
      activo: m.active,
    }),
  );
}

/* ---------- Utilidades ---------- */

export const NAME_MAX = 150;
export const ADULT_AGE = 18;

/** Hoy en el club (YYYY-MM-DD). */
export const todayClub = () => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Cancun' }).format(new Date());

/** Edad cumplida hoy en el club. */
export function ageToday(birth: string): number {
  const [by, bm, bd] = birth.split('-').map(Number) as [number, number, number];
  const [y, m, d] = todayClub().split('-').map(Number) as [number, number, number];
  return y - by - (m < bm || (m === bm && d < bd) ? 1 : 0);
}

/** Valida como la API: nombre 1–150, nacimiento no futuro y edad < 18 para menores / ≥ 18 para el adulto. */
export function minorProblem(name: string, birth: string): string | null {
  const n = name.trim().length;
  if (n < 1 || n > NAME_MAX) return `Escribe el nombre del menor (hasta ${NAME_MAX} caracteres).`;
  if (!birth) return 'Escribe su fecha de nacimiento.';
  if (birth > todayClub()) return 'La fecha de nacimiento no puede ser futura.';
  if (ageToday(birth) >= ADULT_AGE) return 'Tiene 18 años o más: debe crear su propia cuenta.';
  return null;
}

export function adultBirthProblem(birth: string): string | null {
  if (!birth) return 'Escribe tu fecha de nacimiento.';
  if (birth > todayClub()) return 'La fecha de nacimiento no puede ser futura.';
  if (ageToday(birth) < ADULT_AGE) return 'Debes ser mayor de edad para registrar menores.';
  return null;
}

/** Matrícula legible: 583 194 726. */
export const formatNumber = (n: string | null | undefined) => (n ?? '').replace(/^(\d{3})(\d{3})(\d{3})$/, '$1 $2 $3');

const day = new Intl.DateTimeFormat('es-MX', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' });
export const birthLabel = (birth: string) => day.format(new Date(`${birth}T12:00:00Z`)).replace('.', '');
