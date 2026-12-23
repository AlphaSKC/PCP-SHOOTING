/**
 * Fotografías de la portada (/) en un solo lugar (rediseño editorial, 23 dic).
 *
 * Cómo sustituir una foto pendiente:
 *   1. Exporta la foto en WebP con el tamaño recomendado y guárdala en `public/img/inicio/` con el nombre de `file`.
 *   2. Cambia `src: null` por `src: '<el mismo valor de file>'`.
 * Mientras `src` sea null se pinta un marcador que reserva el espacio y dice qué foto va ahí.
 *
 * Las 4 fotos de «¿Qué quieres hacer hoy?» son provisionales (Pexels, licencia libre): sustituir por fotos del club
 * reemplazando el archivo con el mismo nombre.
 */
export type InicioFoto = {
  /** Ruta pública final de la foto (WebP). */
  file: string;
  /** null = pendiente (se muestra el marcador). */
  src: string | null;
  /** Texto alternativo / título del marcador. */
  alt: string;
  /** Qué debe mostrar la foto (se ve en el marcador y en el ROADMAP). */
  need: string;
  width: number;
  height: number;
  /** Relación de aspecto recomendada, solo informativa. */
  ratio: string;
  /** Foto provisional (no es del club). */
  provisional?: boolean;
};

const foto = (f: InicioFoto) => f;

export const INICIO_FOTOS = {
  /* ---------- Instalaciones y entorno: fotos del club tomadas de pcpshooting.com (23 dic). `need` = toma ideal si después mandan otra. ---------- */
  panoramica: foto({
    file: '/img/inicio/instalaciones-panoramica.webp',
    src: '/img/inicio/instalaciones-panoramica.webp',
    alt: 'Campo de tiro con blancos y la selva al fondo',
    need: 'Vista amplia de las 15 líneas de tiro desde atrás, con el campo al fondo.',
    width: 1600,
    height: 900,
    ratio: '16:9',
  }),
  exterior: foto({
    file: '/img/inicio/club-exterior.webp',
    src: '/img/inicio/club-exterior.webp',
    alt: 'Tirador apuntando desde su línea bajo el techo del club',
    need: 'Fachada o acceso del club, con el letrero visible.',
    width: 1200,
    height: 1500,
    ratio: '4:5',
  }),
  entorno: foto({
    file: '/img/inicio/entorno-natural.webp',
    src: '/img/inicio/entorno-natural.webp',
    alt: 'Tiradora en su línea con la selva y el cielo de fondo',
    need: 'Vegetación y paisaje alrededor del club (Ruta de los Cenotes).',
    width: 960,
    height: 720,
    ratio: '4:3',
  }),
  convivencia: foto({
    file: '/img/inicio/area-convivencia.webp',
    src: '/img/inicio/area-convivencia.webp',
    alt: 'Línea de tiro con mesas y bancos de madera',
    need: 'Zona de descanso, barra o mesas donde conviven los tiradores.',
    width: 1600,
    height: 1200,
    ratio: '4:3',
  }),
  comunidad: foto({
    file: '/img/inicio/comunidad.webp',
    src: '/img/inicio/comunidad.webp',
    alt: 'Tirador con mira en la línea, frente al campo',
    need: 'Grupo de socios o participantes de un evento, foto horizontal con espacio libre a la izquierda para texto.',
    width: 1600,
    height: 686,
    ratio: '21:9',
  }),
  visita: foto({
    file: '/img/inicio/llegada-club.webp',
    src: '/img/inicio/llegada-club.webp',
    alt: 'Tirador de pie en la línea, con el campo y la selva al fondo',
    need: 'Camino de acceso o estacionamiento del club: ayuda a reconocer el lugar al llegar.',
    width: 1200,
    height: 1500,
    ratio: '4:5',
  }),

  /* ---------- «¿Qué quieres hacer hoy?» (provisionales) ---------- */
  reservar: foto({ file: '/img/inicio-reservar.webp', src: '/img/inicio-reservar.webp', alt: 'Rifle de aire con mira', need: 'Tirador en una línea del club.', width: 1200, height: 900, ratio: '4:3', provisional: true }),
  tienda: foto({ file: '/img/inicio-tienda.webp', src: '/img/inicio-tienda.webp', alt: 'Playeras', need: 'Playeras y artículos oficiales de la tienda.', width: 1200, height: 900, ratio: '4:3', provisional: true }),
  eventos: foto({ file: '/img/inicio-eventos.webp', src: '/img/inicio-eventos.webp', alt: 'Blanco de papel', need: 'Torneo o clínica en el club.', width: 1200, height: 900, ratio: '4:3', provisional: true }),
  membresia: foto({ file: '/img/inicio-membresia.webp', src: '/img/inicio-membresia.webp', alt: 'Vista por la mira', need: 'Socio CARTAQ con su credencial o en la línea.', width: 1200, height: 900, ratio: '4:3', provisional: true }),
} satisfies Record<string, InicioFoto>;
