/*
 * Portadas de página (foto de fondo del encabezado negro) · F21 publicado en Azure (docs/ROADMAP.md, sección F21).
 *   GET  /api/portadas                                    (público) páginas ya configuradas: [{ pagina, activa, imagenUrl, posicion, velo }]
 *   GET  /api/administracion/portadas                     (Administrador) una fila por página, con version
 *   PUT  /api/administracion/portadas/{pagina}            { activa, imagenUrl, posicion, velo, version }
 *   POST /api/administracion/portadas/{pagina}/imagen     multipart { archivo, idOperacion } → { imagenUrl, version }
 * F25 (propuesta): `imagenLateralUrl` en las tres respuestas y el PUT + POST …/{pagina}/imagen-lateral
 *   (multipart { archivo, idOperacion } → { imagenLateralUrl, version }) para el recuadro a la derecha del encabezado (hoy solo Tienda).
 * Mientras el backend no publique F21 (404/405): el sitio usa las portadas fijas del código (solo Inicio)
 * y el panel funciona como vista previa sin guardar.
 */
import { useEffect, useState } from 'react';
import { ApiError, DATA_SOURCE, apiGet, apiPut, apiUpload } from '@/lib/api';

export type Veil = 'suave' | 'normal' | 'fuerte';
export type PortadaPage = { key: string; label: string; path: string; fallback?: { image: string; position: string }; side?: string };

/** Páginas públicas con encabezado negro (PageHero oscuro). Blog y Galería usan encabezado claro: no aplican. */
export const PORTADA_PAGES: PortadaPage[] = [
  { key: 'inicio', label: 'Inicio', path: '/', fallback: { image: '/img/hero-tirador.webp', position: '50% 30%' } },
  { key: 'nosotros', label: 'Nosotros', path: '/nosotros' },
  { key: 'reservar', label: 'Reservar línea', path: '/reservar' },
  { key: 'catalogo', label: 'Catálogo de armas', path: '/catalogo' },
  { key: 'tienda', label: 'Tienda', path: '/tienda', side: 'Recuadro a la derecha del título (por ejemplo, las playeras PCP)' },
  { key: 'eventos', label: 'Eventos', path: '/eventos' },
  { key: 'alimentos', label: 'Alimentos y bebidas', path: '/alimentos' },
  { key: 'membresias', label: 'Membresías', path: '/membresias' },
  { key: 'contacto', label: 'Contacto', path: '/contacto' },
];

export type PublicPortada = { page: string; active: boolean; imageUrl: string | null; position: string; veil: Veil; sideImageUrl: string | null };

export type PortadaDraft = {
  page: string;
  active: boolean;
  imageUrl: string | null;
  position: string;
  veil: Veil;
  version: string | null;
  updatedUtc: string | null;
  /** F25: foto del recuadro lateral (null = sin recuadro). */
  sideImageUrl: string | null;
};

type ApiPublic = { pagina: string; activa: boolean; imagenUrl: string | null; posicion: string | null; velo: Veil | null; imagenLateralUrl?: string | null };
type ApiAdmin = { pagina: string; activa: boolean; imagenUrl: string | null; posicion: string | null; velo: Veil | null; version: string; actualizadoEnUtc: string | null; imagenLateralUrl?: string | null };

export const IMAGE_ACCEPT = 'image/jpeg,image/png,image/webp';
export const IMAGE_MAX_BYTES = 8 * 1024 * 1024;
export const DEFAULT_POSITION = '50% 50%';

export const isMissingEndpoint = (e: unknown) => e instanceof ApiError && (e.status === 404 || e.status === 405);

/* ---------- Sitio público ---------- */

let cache: Promise<Map<string, PublicPortada> | null> | null = null;

/** null = el backend aún no tiene portadas (se usan las fijas). */
function loadPublic(): Promise<Map<string, PublicPortada> | null> {
  if (DATA_SOURCE !== 'api') return Promise.resolve(null);
  cache ??= apiGet<ApiPublic[]>('/api/portadas')
    .then(
      (list) =>
        new Map(list.map((p) => [p.pagina, { page: p.pagina, active: p.activa, imageUrl: p.imagenUrl, position: p.posicion || DEFAULT_POSITION, veil: p.velo ?? 'normal', sideImageUrl: p.imagenLateralUrl ?? null }])),
    )
    .catch(() => null);
  return cache;
}

/** Tras guardar en el panel, la siguiente navegación del sitio vuelve a consultar. */
export const refreshPublicPortadas = () => {
  cache = null;
};

const pageForPath = (path: string) => {
  const clean = path !== '/' ? path.replace(/\/$/, '') : '/';
  return PORTADA_PAGES.find((p) => p.path === clean) ?? null;
};

/**
 * Portada de la página actual.
 * - Con F21 publicado: la que configuró el Administrador (no configurada → la fija del código; apagada → ninguna).
 * - Sin F21 o en demo: la fija del código (hoy solo Inicio).
 */
export function usePortada(pathname: string): { image: string; position: string; veil: Veil } | null {
  const page = pageForPath(pathname);
  const fallback = page?.fallback ? { image: page.fallback.image, position: page.fallback.position, veil: 'normal' as Veil } : null;
  const [state, setState] = useState<{ key: string | null; value: { image: string; position: string; veil: Veil } | null; known: boolean }>({ key: null, value: null, known: false });

  useEffect(() => {
    if (!page) return;
    let alive = true;
    void loadPublic().then((map) => {
      if (!alive) return;
      if (!map) return setState({ key: page.key, value: fallback, known: true });
      const p = map.get(page.key);
      // Sin configurar → la fija del código. Configurada: activa con imagen → esa; apagada → sin foto.
      const value = !p ? fallback : p.active && p.imageUrl ? { image: p.imageUrl, position: p.position, veil: p.veil } : null;
      setState({ key: page.key, value, known: true });
    });
    return () => {
      alive = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page?.key]);

  if (!page) return null;
  // Mientras carga, la fija (evita parpadeo en Inicio); ya cargada, lo que diga la API.
  return state.key === page.key && state.known ? state.value : fallback;
}

/** F25: foto del recuadro lateral de la página (null = sin foto o backend sin F25 → no se muestra el recuadro). */
export function usePortadaSide(key: string): string | null {
  const [url, setUrl] = useState<string | null>(null);
  useEffect(() => {
    let alive = true;
    void loadPublic().then((map) => {
      if (alive) setUrl(map?.get(key)?.sideImageUrl ?? null);
    });
    return () => {
      alive = false;
    };
  }, [key]);
  return url;
}

/* ---------- Panel ---------- */

const toDraft = (a: ApiAdmin): PortadaDraft => ({
  page: a.pagina,
  active: a.activa,
  imageUrl: a.imagenUrl,
  position: a.posicion || DEFAULT_POSITION,
  veil: a.velo ?? 'normal',
  version: a.version,
  updatedUtc: a.actualizadoEnUtc,
  sideImageUrl: a.imagenLateralUrl ?? null,
});

/** Borradores locales (sin guardar) para la vista previa cuando el backend aún no tiene F21. */
export const localDrafts = (): PortadaDraft[] =>
  PORTADA_PAGES.map((p) => ({
    page: p.key,
    active: Boolean(p.fallback),
    imageUrl: p.fallback?.image ?? null,
    position: p.fallback?.position ?? DEFAULT_POSITION,
    veil: 'normal',
    version: null,
    updatedUtc: null,
    sideImageUrl: null,
  }));

/** `sideSupported` = el backend ya devuelve `imagenLateralUrl` (F25). */
export async function listAdminPortadas(): Promise<{ items: PortadaDraft[]; sideSupported: boolean }> {
  const raw = await apiGet<ApiAdmin[]>('/api/administracion/portadas');
  const list = raw.map(toDraft);
  const byKey = new Map(list.map((d) => [d.page, d]));
  // Página aún no configurada en el backend: se muestra con la portada fija del sitio (si tiene) y sin versión.
  return {
    items: PORTADA_PAGES.map((p) => byKey.get(p.key) ?? localDrafts().find((d) => d.page === p.key)!),
    sideSupported: raw.some((r) => 'imagenLateralUrl' in r),
  };
}

export async function savePortada(d: PortadaDraft): Promise<PortadaDraft> {
  return toDraft(
    await apiPut<ApiAdmin>(`/api/administracion/portadas/${d.page}`, {
      activa: d.active,
      imagenUrl: d.imageUrl,
      posicion: d.position,
      velo: d.veil,
      imagenLateralUrl: d.sideImageUrl,
      version: d.version,
    }),
  );
}

export async function uploadPortada(page: string, file: File, operationId: string): Promise<{ imageUrl: string; version: string }> {
  const form = new FormData();
  form.append('archivo', file);
  form.append('idOperacion', operationId);
  const r = await apiUpload<{ imagenUrl: string; version: string }>(`/api/administracion/portadas/${page}/imagen`, form);
  return { imageUrl: r.imagenUrl, version: r.version };
}

/** F25: sube la foto del recuadro lateral. 404/405 = backend sin F25. */
export async function uploadPortadaSide(page: string, file: File, operationId: string): Promise<{ imageUrl: string; version: string }> {
  const form = new FormData();
  form.append('archivo', file);
  form.append('idOperacion', operationId);
  const r = await apiUpload<{ imagenLateralUrl: string; version: string }>(`/api/administracion/portadas/${page}/imagen-lateral`, form);
  return { imageUrl: r.imagenLateralUrl, version: r.version };
}
