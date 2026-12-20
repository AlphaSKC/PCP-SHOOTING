import { Link } from 'react-router';
import logoWhite from '@/assets/logo-pcp-blanco.png';
import { useContenidoSitio } from '@/features/contenido/ContenidoProvider';
import { DATA_SOURCE } from '@/lib/api';
import { ButtonAnchor, ButtonLink, PageHero, Photo, SectionHeading, Skeleton } from '@/components/ui';
import { getApiPackages, markdownItems, type ApiPackage } from '@/features/reservas/reservasApi';
import { useAsync } from '@/features/reservas/useAsync';
import { formatMXN } from '@/lib/format';
import { IconPlay, IconQuote } from '@/components/icons/icons';
import { activities, stats, testimonial } from '@/data/club';
import styles from './NosotrosPage.module.css';

export default function NosotrosPage() {
  const { club, contenido } = useContenidoSitio();
  const quote = DATA_SOURCE === 'api' ? contenido?.testimonio : testimonial.quote;
  const author = DATA_SOURCE === 'api' ? contenido?.autorTestimonio : testimonial.author;
  const videoHref = club.social.find(s => s.label === 'YouTube')?.href;
  return (
    <>
      <title>Sobre nosotros · PCP Shooting</title>
      <meta
        name="description"
        content={(contenido?.nosotrosTexto ?? 'PCP Shooting, el primer club de tiro exclusivo para armas de aire comprimido en México.').slice(0, 160)}
      />

      <PageHero
        eyebrow="Sobre nosotros"
        title={contenido?.nosotrosTitulo ?? 'El primer club de tiro exclusivo para armas de aire comprimido en México'}
        lead={contenido?.nosotrosTexto ?? 'En la Ruta de los Cenotes, Quintana Roo, reunimos a entusiastas y principiantes del tiro deportivo y recreativo con rifles PCP, en un entorno seguro y conforme a la normativa aplicable.'}
        aside={<img src={logoWhite} alt="" className={styles.heroLogo} width={320} height={176} />}
        asideFirstOnMobile
        footer={
          <div className={styles.statsBar}>
            <dl className={`container ${styles.stats}`}>
              {stats.map((s) => (
                <div key={s.value} className={styles.stat}>
                  <dt className={styles.statValue}>{s.value}</dt>
                  <dd className={styles.statLabel}>
                    <span className={styles.desktopOnly}>{s.label}</span>
                    <span className={styles.mobileOnly}>{s.short}</span>
                  </dd>
                </div>
              ))}
            </dl>
          </div>
        }
      />

      <div className={`container ${styles.main}`}>
        <section id="modos" className={styles.modes} aria-labelledby="modos-titulo">
          <SectionHeading
            id="modos-titulo"
            eyebrow="Modos y actividades"
            title="¿Cómo quieres disparar hoy?"
            action={
              <ButtonLink to="/reservar" size="lg">
                Reservar línea
              </ButtonLink>
            }
            hideActionOnMobile
          />
          {DATA_SOURCE === 'api' ? (
            <PackageModes />
          ) : (
          <div className={styles.modeGrid}>
            {activities.map((a) => (
              <article key={a.id} className={styles.mode}>
                <div className={styles.modePhoto}>
                  <Photo src={a.imageUrl} alt={`Foto: ${a.name}`} />
                </div>
                <div className={styles.modeBody}>
                  <span className={styles.modeLevel}>{a.level}</span>
                  <h3 className={styles.modeName}>{a.name}</h3>
                  <p className={styles.modeDesc}>
                    <span className={styles.desktopOnly}>{a.description}</span>
                    <span className={styles.mobileOnly}>{a.short}</span>
                  </p>
                  <Link to={`/reservar?actividad=${a.id}`} className={styles.modeLink}>
                    Reservar {a.name} →
                  </Link>
                </div>
              </article>
            ))}
          </div>
          )}
          <ButtonLink to="/reservar" size="lg" fullWidth className={styles.mobileOnlyFlex}>
            Reservar línea
          </ButtonLink>
        </section>

        {(videoHref || quote) && <section className={styles.story} aria-label="Video y testimonios">
          {/* TODO: reemplazar por el video real del club (YouTube/Vimeo) cuando el cliente lo entregue. */}
          {videoHref && <a
            href={videoHref}
            target="_blank"
            rel="noreferrer"
            className={styles.video}
            aria-label="Ver video: Descubre PCP (abre YouTube)"
          >
            <span className={styles.play} aria-hidden="true">
              <IconPlay size={30} />
            </span>
            Video: Descubre PCP
          </a>}
          {quote && author && <figure className={styles.quote}>
            <IconQuote size={36} className={styles.quoteIcon} />
            <blockquote>{quote}</blockquote>
            <figcaption>— {author}</figcaption>
          </figure>}
        </section>}

        <section className={styles.safety} aria-labelledby="seguridad-titulo">
          <div className={styles.safetyText}>
            <span className={styles.eyebrow}>Seguridad primero</span>
            <h2 id="seguridad-titulo" className={styles.safetyTitle}>
              {contenido?.seguridadTitulo ?? 'Un campo seguro para todos'}
            </h2>
            <p>
              {contenido?.seguridadTexto ?? 'Consulta el reglamento del campo y los requisitos de participación antes de realizar tu actividad.'}
            </p>
          </div>
          <div className={styles.safetyActions}>
            <ButtonAnchor href={club.rulesHref} target="_blank" rel="noreferrer" variant="dark" size="lg">
              Leer reglamento
            </ButtonAnchor>
            <ButtonLink to="/galeria" variant="secondary" size="lg" className={styles.desktopOnlyFlex}>
              Ver galería
            </ButtonLink>
          </div>
        </section>
      </div>
    </>
  );
}

/** Fotos provisionales de tiro (CC0) que se reparten entre las tarjetas hasta tener la foto de cada paquete. */
const MODE_PHOTOS = activities.map((a) => a.imageUrl ?? null);
const money = (n: number) => formatMXN(n).replace(' MXN', '');

/**
 * «¿Cómo quieres disparar hoy?» con los paquetes reales (`GET /api/paquetes`): precio, qué incluye y enlace que abre
 * Reservar con ese paquete elegido. Sin paquetes publicados la sección lo dice (no se inventan actividades).
 */
function PackageModes() {
  const { data, loading, error } = useAsync(getApiPackages, []);
  if (loading)
    return (
      <div className={styles.modeGrid} aria-busy="true">
        {[0, 1, 2, 3].map((i) => (
          <Skeleton key={i} height={420} radius={16} />
        ))}
      </div>
    );
  if (error || !data?.length)
    return <p className={styles.modeDesc}>{error ? 'No pudimos cargar las actividades. Intenta de nuevo en un momento.' : 'Pronto publicaremos nuestras actividades para reservar en línea.'}</p>;
  return (
    <div className={styles.modeGrid}>
      {data.map((p: ApiPackage, i) => {
        const items = markdownItems(p.incluyeMarkdown);
        const extras = (p.extras ?? []).filter((e) => e.activo !== false && e.precio > 0).length;
        return (
          <article key={p.id} className={`${styles.mode} ${styles.modeLinked}`}>
            <div className={styles.modePhoto}>
              <Photo src={MODE_PHOTOS[i % MODE_PHOTOS.length] ?? undefined} alt="" />
            </div>
            <div className={styles.modeBody}>
              <span className={styles.modeLevel}>
                {p.precioPorPersona != null ? `${money(p.precioPorPersona)} por persona` : 'Precio por confirmar'}
                {p.precioSocioCartaq != null ? ` · socio ${money(p.precioSocioCartaq)}` : ''}
              </span>
              <h3 className={styles.modeName}>{p.nombre}</h3>
              <p className={styles.modeDesc}>{p.descripcion?.trim() || (items.length ? items.join(' · ') : 'Pregunta al club qué incluye.')}</p>
              {p.descripcion?.trim() && items.length > 0 && <p className={styles.modeDesc}>Incluye: {items.join(' · ')}</p>}
              {extras > 0 && <p className={styles.modeDesc}>Extras opcionales al reservar.</p>}
              <Link to={`/reservar?paquete=${encodeURIComponent(p.id)}`} className={`${styles.modeLink} ${styles.cardLink}`}>
                Reservar {p.nombre} →
              </Link>
            </div>
          </article>
        );
      })}
    </div>
  );
}
