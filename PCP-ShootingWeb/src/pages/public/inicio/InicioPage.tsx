import { useState, type CSSProperties } from 'react';
import { Link } from 'react-router';
import { useClub } from '@/features/contenido/ContenidoProvider';
import { JsonLd, businessJsonLd } from '@/app/seo';
import { ButtonAnchor, ButtonLink, Photo, ProductCard, ProductGrid, ProductGridSkeleton } from '@/components/ui';
import { IconArrowRight } from '@/components/icons/icons';
import { postCategoryLabel } from '@/data/blog';
import { INICIO_FOTOS as F } from '@/data/inicioFotos';
import { listPosts } from '@/features/blog/api';
import { getBrands } from '@/features/marcas/api';
import { usePortada } from '@/features/portadas/api';
import { getApiPackages, markdownItems } from '@/features/reservas/reservasApi';
import { useAsync } from '@/features/reservas/useAsync';
import { addToCart, cardData, getProducts, productPath } from '@/features/tienda/api';
import { useCart } from '@/features/tienda/CartProvider';
import { DATA_SOURCE } from '@/lib/api';
import { cx, formatDate, formatMXN } from '@/lib/format';
import { BrandCarousel } from './BrandCarousel';
import { InicioFoto } from './InicioFoto';
import styles from './InicioPage.module.css';

const api = DATA_SOURCE === 'api';
const noFail = <T,>(load: () => Promise<T[]>) => () => load().catch(() => [] as T[]);
const pad2 = (n: number) => String(n).padStart(2, '0');

/** Franja de datos integrada al pie del hero: solo hechos ciertos del club (cotización y operación). */
const STATS = [
  { value: '15', label: 'Líneas de tiro', note: 'Eliges la tuya al reservar' },
  { value: '100 %', label: 'Aire comprimido', note: 'Rifles PCP, sin pólvora' },
  { value: 'Por actividad', label: 'No por tiempo', note: 'Pago en línea al reservar' },
  { value: 'Mar – Dom', label: 'Abierto', note: 'Lunes cerrado' },
];

/** Índice «¿Qué quieres hacer hoy?»: lo mismo del inicio original (reservar, tienda, eventos) + membresía. */
const INDEX = [
  { to: '/reservar', kicker: 'Reservaciones', title: 'Reserva tu línea', text: 'Elige actividad, día, horario y una de las 15 líneas.', foto: F.reservar },
  { to: '/tienda', kicker: 'Tienda oficial', title: 'Lleva el club contigo', text: 'Compra en línea y recoge en el club.', foto: F.tienda },
  { to: '/eventos', kicker: 'Eventos', title: 'Torneos y clínicas', text: 'Compite y aprende con la comunidad del club.', foto: F.eventos },
  { to: '/membresias', kicker: 'Membresía CARTAQ', title: 'Hazte socio', text: 'Pago único por periodo, sin cargos automáticos.', foto: F.membresia },
];

/**
 * Portada · rediseño editorial (23 dic, paleta negro #090909, carbón #191919, rojo #D50000, blanco cálido #F2F1EF).
 * Ritmo: hero fotográfico → manifiesto tipográfico → índice oscuro → instalaciones → paquetes (API) → tienda →
 * marcas → blog → visita. Los bloques con datos de la API se ocultan si no hay datos y se acomodan a 1, 2 o más elementos.
 * Fotos de la portada centralizadas en `src/data/inicioFotos.ts` (las pendientes se ven como marcador).
 */
export default function InicioPage() {
  const club = useClub();
  const cart = useCart();
  const packages = useAsync(api ? noFail(getApiPackages) : null, []);
  const products = useAsync(noFail(getProducts), []);
  const posts = useAsync(noFail(listPosts), []);
  const brands = useAsync(noFail(getBrands), []);

  const pkgs = (packages.data ?? []).slice(0, 5);
  const featured = [...(products.data ?? [])].sort((a, b) => a.featured - b.featured).slice(0, 4);
  const latest = (posts.data ?? []).slice(0, 3);
  const [lead, ...rest] = latest;

  return (
    <div className={styles.page}>
      <title>PCP Shooting · Club de tiro de aire comprimido en Quintana Roo</title>
      <meta
        name="description"
        content="El primer club de tiro exclusivo para armas de aire comprimido en México. Reserva tu línea de tiro, conoce las actividades y visítanos en la Ruta de los Cenotes."
      />
      <JsonLd data={businessJsonLd({ telephone: club.phoneHref.replace(/^tel:/, ''), email: club.email, streetAddress: club.address, sameAs: club.social.map((s) => s.href) })} />

      <Hero address={club.address} />

      {/* Manifiesto: bloque tipográfico asimétrico, sin tarjetas. */}
      <section className={cx(styles.band, styles.warm)} aria-labelledby="club-titulo">
        <div className={cx(styles.wide, styles.manifesto)}>
          <p className={styles.sectionNo} aria-hidden="true">
            01 <span>El club</span>
          </p>
          <h2 id="club-titulo" className={styles.statement}>
            Precisión, <em>sin pólvora.</em> Tiro deportivo y recreativo con aire comprimido.
          </h2>
          <div className={styles.manifestoSide}>
            <p>
              PCP Shooting es el primer club de tiro en México exclusivo para armas de aire comprimido. Reservas tu línea en línea, pagas por actividad y llegas
              a tirar.
            </p>
            <Link to="/nosotros" className={styles.textLink}>
              Conoce el club <IconArrowRight size={16} aria-hidden="true" />
            </Link>
          </div>
        </div>
      </section>

      <IndexSection />

      {/* Instalaciones y entorno: galería asimétrica (fotos pendientes del cliente). */}
      <section className={cx(styles.band, styles.white)} aria-labelledby="instalaciones-titulo">
        <div className={cx(styles.wide, styles.venue)}>
          <div className={styles.venueText}>
            <p className={styles.sectionNo} aria-hidden="true">
              03 <span>Instalaciones</span>
            </p>
            <h2 id="instalaciones-titulo" className={styles.h2}>
              Un campo de tiro en la Ruta de los Cenotes
            </h2>
            <p className={styles.body}>15 líneas de tiro, área de convivencia y el entorno natural de Quintana Roo.</p>
            <Link to="/galeria" className={styles.textLink}>
              Ver galería <IconArrowRight size={16} aria-hidden="true" />
            </Link>
          </div>
          <div className={styles.venueShots}>
          <figure className={cx(styles.shot, styles.shotPano)}>
            <InicioFoto foto={F.panoramica} />
          </figure>
          <figure className={cx(styles.shot, styles.shotExterior)}>
            <InicioFoto foto={F.exterior} />
          </figure>
          <figure className={cx(styles.shot, styles.shotEntorno)}>
            <InicioFoto foto={F.entorno} />
          </figure>
          <figure className={cx(styles.shot, styles.shotConvivencia)}>
            <InicioFoto foto={F.convivencia} />
          </figure>
          </div>
        </div>
      </section>

      {/* Comunidad: foto a todo el ancho con texto encima. */}
      <section className={styles.community} aria-labelledby="comunidad-titulo">
        <InicioFoto foto={F.comunidad} className={styles.communityPhoto} decorative />
        <div className={cx(styles.wide, styles.communityText)}>
          <p className={styles.kickerDark}>Comunidad</p>
          <h2 id="comunidad-titulo" className={styles.h2Light}>
            Compite y aprende con el club
          </h2>
          <ButtonLink to="/eventos" variant="ghost" className={styles.ghostLight}>
            Ver eventos
          </ButtonLink>
        </div>
      </section>

      {api && pkgs.length > 0 && (
        <section className={cx(styles.band, styles.carbon)} aria-labelledby="paquetes-titulo">
          <div className={styles.wide}>
            <header className={styles.headRow}>
              <div>
                <p className={cx(styles.sectionNo, styles.onDark)} aria-hidden="true">
                  04 <span>Actividades</span>
                </p>
                <h2 id="paquetes-titulo" className={styles.h2Light}>
                  Elige tu actividad
                </h2>
              </div>
              <Link to="/reservar" className={cx(styles.textLink, styles.textLinkLight)}>
                Reservar <IconArrowRight size={16} aria-hidden="true" />
              </Link>
            </header>
            <ol className={styles.packages}>
              {pkgs.map((p, i) => {
                const incl = markdownItems(p.incluyeMarkdown).slice(0, 3);
                return (
                  <li key={p.id}>
                    <Link to={`/reservar?paquete=${encodeURIComponent(p.id)}`} className={styles.package}>
                      <span className={styles.packageNo}>{pad2(i + 1)}</span>
                      <span className={styles.packageName}>{p.nombre}</span>
                      <span className={styles.packageIncl}>{incl.length ? incl.join(' · ') : p.descripcion}</span>
                      <span className={styles.packagePrice}>{p.precioPorPersona != null ? `${formatMXN(p.precioPorPersona)} por persona` : 'Precio por confirmar'}</span>
                      <IconArrowRight size={20} className={styles.packageArrow} aria-hidden="true" />
                    </Link>
                  </li>
                );
              })}
            </ol>
          </div>
        </section>
      )}

      {(products.loading || featured.length > 0) && (
        <section className={cx(styles.band, styles.warm)} aria-labelledby="tienda-titulo">
          <div className={cx(styles.wide, styles.shop)}>
            <div className={styles.shopText}>
              <p className={styles.sectionNo} aria-hidden="true">
                {api && pkgs.length > 0 ? '05' : '04'} <span>Tienda</span>
              </p>
              <h2 id="tienda-titulo" className={styles.h2}>
                Lleva el club contigo
              </h2>
              <p className={styles.body}>Ropa y artículos oficiales. Compra en línea y recoge en el club.</p>
              <ButtonLink to="/tienda" variant="dark">
                Ver tienda
              </ButtonLink>
            </div>
            <div
              className={styles.shopGrid}
              style={{ ['--n' as string]: products.loading ? 4 : featured.length } as CSSProperties}
              data-count={products.loading ? 4 : featured.length}
            >
              {products.loading ? (
                <ProductGridSkeleton count={4} />
              ) : (
                <ProductGrid>
                  {featured.map((p) => (
                    <ProductCard key={p.id} product={cardData(p)} href={productPath(p)} added={cart.has(p.id)} onAdd={(size) => addToCart(cart, p, size)} />
                  ))}
                </ProductGrid>
              )}
            </div>
          </div>
        </section>
      )}

      {brands.data && brands.data.length > 0 && <BrandCarousel brands={brands.data} />}

      {lead && (
        <section className={cx(styles.band, styles.white)} aria-labelledby="blog-titulo">
          <div className={styles.wide}>
            <header className={styles.headRow}>
              <h2 id="blog-titulo" className={styles.h2}>
                Guías y noticias
              </h2>
              <Link to="/blog" className={styles.textLink}>
                Ver blog <IconArrowRight size={16} aria-hidden="true" />
              </Link>
            </header>
            <div className={cx(styles.journal, rest.length === 0 && styles.journalSolo)}>
              <Link to={`/blog/${lead.slug}`} className={styles.leadPost}>
                <span className={styles.leadMedia}>
                  <Photo src={lead.imageUrl ?? undefined} alt={lead.title} />
                </span>
                <span className={styles.leadBody}>
                  <span className={styles.meta}>
                    {postCategoryLabel(lead)} · {formatDate(lead.date)}
                  </span>
                  <span className={styles.leadTitle}>{lead.title}</span>
                  {lead.excerpt && <span className={styles.leadExcerpt}>{lead.excerpt}</span>}
                </span>
              </Link>
              {rest.length > 0 && (
                <ul className={styles.postList}>
                  {rest.map((p) => (
                    <li key={p.slug}>
                      <Link to={`/blog/${p.slug}`} className={styles.postRow}>
                        <span className={styles.postThumb}>
                          <Photo src={p.imageUrl ?? undefined} alt={p.title} />
                        </span>
                        <span className={styles.postRowBody}>
                          <span className={styles.meta}>
                            {postCategoryLabel(p)} · {formatDate(p.date)}
                          </span>
                          <span className={styles.postRowTitle}>{p.title}</span>
                        </span>
                      </Link>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </div>
        </section>
      )}

      {/* Visita: foto hasta el borde izquierdo + datos del club. */}
      <section className={styles.visit} aria-labelledby="visita-titulo">
        <div className={styles.visitMedia}>
          <InicioFoto foto={F.visita} />
        </div>
        <div className={styles.visitBody}>
          <p className={styles.sectionNo} aria-hidden="true">
            Visítanos
          </p>
          <h2 id="visita-titulo" className={styles.h2}>
            Te esperamos en el club
          </h2>
          <dl className={styles.facts}>
            <div>
              <dt>Dirección</dt>
              <dd>{club.address}</dd>
            </div>
            <div>
              <dt>Horario</dt>
              <dd>{club.hours}</dd>
            </div>
            <div>
              <dt>Teléfono</dt>
              <dd>
                <a href={club.phoneHref}>{club.phone}</a>
              </dd>
            </div>
            <div>
              <dt>Correo</dt>
              <dd>
                <a href={`mailto:${club.email}`}>{club.email}</a>
              </dd>
            </div>
          </dl>
          <div className={styles.actions}>
            <ButtonLink to="/reservar" size="lg">
              Reservar línea
            </ButtonLink>
            <ButtonAnchor href={club.mapsHref} target="_blank" rel="noreferrer" variant="secondary" size="lg">
              Cómo llegar
            </ButtonAnchor>
          </div>
        </div>
      </section>
    </div>
  );
}

/** Hero de portada: foto a todo el ancho (Panel → Portadas, F21; si no, la fija) y franja de datos integrada. */
function Hero({ address }: { address: string }) {
  const portada = usePortada('/');
  const style = portada
    ? ({ ['--hero-img' as string]: `url("${portada.image.replace(/"/g, '%22')}")`, ['--hero-pos' as string]: portada.position } as CSSProperties)
    : undefined;
  return (
    <section
      className={cx(styles.hero, portada && styles.heroPhoto, portada?.veil === 'suave' && styles.veilSoft, portada?.veil === 'fuerte' && styles.veilStrong)}
      style={style}
      aria-labelledby="inicio-titulo"
    >
      <div className={cx(styles.wide, styles.heroInner)}>
        <p className={styles.heroEyebrow}>
          <span className={styles.heroRule} aria-hidden="true" />
          Club de tiro · Quintana Roo
        </p>
        <h1 id="inicio-titulo" className={styles.heroTitle}>
          El primer club de tiro de <span>aire comprimido</span> en México
        </h1>
        <div className={styles.heroFoot}>
          <p className={styles.heroLead}>Rifles PCP para tiro deportivo y recreativo. Reserva tu línea y paga en línea.</p>
          <div className={styles.actions}>
            <ButtonLink to="/reservar" size="lg">
              Reservar línea
            </ButtonLink>
            <ButtonLink to="/nosotros" size="lg" variant="ghost" className={styles.ghostLight}>
              Conoce el club
            </ButtonLink>
          </div>
        </div>
      </div>
      <p className={styles.heroSide} aria-hidden="true">
        {address}
      </p>
      <ul className={cx(styles.wide, styles.stats)} aria-label="El club en datos">
        {STATS.map((s) => (
          <li key={s.label}>
            <span className={styles.statValue}>{s.value}</span>
            <span className={styles.statLabel}>{s.label}</span>
            <span className={styles.statNote}>{s.note}</span>
          </li>
        ))}
      </ul>
    </section>
  );
}

/** Índice editorial: filas tipográficas grandes; en escritorio la foto de la fila activa ocupa el lado derecho. */
function IndexSection() {
  const [active, setActive] = useState(0);
  return (
    <section className={cx(styles.band, styles.black)} aria-labelledby="accesos-titulo">
      <div className={cx(styles.wide, styles.index)}>
        <div className={styles.indexList}>
          <p className={cx(styles.sectionNo, styles.onDark)} aria-hidden="true">
            02 <span>Empieza aquí</span>
          </p>
          <h2 id="accesos-titulo" className={styles.h2Light}>
            ¿Qué quieres hacer hoy?
          </h2>
          <ol className={styles.rows}>
            {INDEX.map((t, i) => (
              <li key={t.to}>
                <Link
                  to={t.to}
                  className={cx(styles.row, i === active && styles.rowActive)}
                  onMouseEnter={() => setActive(i)}
                  onFocus={() => setActive(i)}
                >
                  <span className={styles.rowNo}>{pad2(i + 1)}</span>
                  <span className={styles.rowMain}>
                    <span className={styles.rowKicker}>{t.kicker}</span>
                    <span className={styles.rowTitle}>{t.title}</span>
                    <span className={styles.rowText}>{t.text}</span>
                  </span>
                  <span className={styles.rowThumb} aria-hidden="true">
                    <InicioFoto foto={t.foto} decorative />
                  </span>
                  <IconArrowRight size={22} className={styles.rowArrow} aria-hidden="true" />
                </Link>
              </li>
            ))}
          </ol>
        </div>
        <div className={styles.indexMedia} aria-hidden="true">
          {INDEX.map((t, i) => (
            <div key={t.to} className={cx(styles.indexFrame, i === active && styles.indexFrameOn)}>
              <InicioFoto foto={t.foto} decorative />
            </div>
          ))}
          <span className={styles.indexCaption}>
            {pad2(active + 1)} / {pad2(INDEX.length)} · {INDEX[active].kicker}
          </span>
        </div>
      </div>
    </section>
  );
}
