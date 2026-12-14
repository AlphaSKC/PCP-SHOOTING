import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router';
import { useClub } from '@/features/contenido/ContenidoProvider';
import { Button, ButtonAnchor, ButtonLink, CtaBanner, EmptyState, PageHero, Photo, RifleListSkeleton } from '@/components/ui';
import { IconArrowRight, IconStar, IconTarget } from '@/components/icons/icons';
import type { Rifle } from '@/data/rifles';
import { AdminDrawer } from '@/features/admin/ui';
import { Markdown } from '@/features/blog/Markdown';
import { getRifles } from '@/features/catalogo/api';
import { getProducts, productPath } from '@/features/tienda/api';
import type { Product } from '@/features/tienda/types';
import { cx, formatMXN } from '@/lib/format';
import styles from './CatalogoPage.module.css';

const quoteHref = (r: Rifle) => `/contacto?motivo=cotizacion&modelo=${encodeURIComponent(r.name)}`;

/** «.22 · .25 · .30» → [".22", ".25", ".30"] (si no hay calibres reconocibles, el texto tal cual). */
const calibersOf = (r: Rifle) => {
  const found = r.calibers.match(/\.\d{2,3}/g);
  return found?.length ? [...new Set(found)] : r.calibers && r.calibers !== 'Consultar' ? [r.calibers] : [];
};

type Filter = { kind: 'todos' } | { kind: 'probar' } | { kind: 'calibre'; value: string } | { kind: 'tipo'; value: string };
const sameFilter = (a: Filter, b: Filter) => a.kind === b.kind && ('value' in a ? a.value : '') === ('value' in b ? b.value : '');

/** Botones de un arma: probarla (si se puede), comprarla en la tienda (si está ligada) o cotizar. */
function RifleActions({ rifle, product, onDetails, size = 'lg' }: { rifle: Rifle; product?: Product; onDetails?: () => void; size?: 'md' | 'lg' }) {
  return (
    <div className={styles.actions}>
      {product ? (
        <ButtonLink to={productPath(product)} size={size} iconEnd={<IconArrowRight size={18} />}>
          Ver en la tienda
        </ButtonLink>
      ) : (
        <ButtonLink to={quoteHref(rifle)} size={size}>
          Solicitar cotización
        </ButtonLink>
      )}
      {rifle.tryable && (
        <ButtonLink to="/reservar" size={size} variant="secondary" iconStart={<IconTarget size={18} />}>
          Probarla en el campo
        </ButtonLink>
      )}
      {onDetails && (
        <Button size={size} variant="text" onClick={onDetails}>
          Ver ficha completa
        </Button>
      )}
    </div>
  );
}

/** Precio que se muestra: el de la tienda si está ligada; si no, el del catálogo o «Por cotizar». */
const priceOf = (r: Rifle, p?: Product) => (p ? formatMXN(p.price) : r.price != null ? formatMXN(r.price) : 'Por cotizar');

/** Arma destacada: banda negra a todo el ancho con foto grande. */
function Featured({ list, products, onDetails }: { list: Rifle[]; products: Map<string, Product>; onDetails: (r: Rifle) => void }) {
  const [index, setIndex] = useState(0);
  const r = list[Math.min(index, list.length - 1)]!;
  const product = r.storeSku ? products.get(r.storeSku) : undefined;
  const calibers = calibersOf(r);
  return (
    <section className={styles.featured} aria-labelledby="destacada-titulo">
      <div className={`container ${styles.featuredInner}`}>
        <div className={styles.featuredPhoto}>
          <Photo src={r.imageUrl} alt={`Foto: ${r.name}`} />
        </div>
        <div className={styles.featuredBody}>
          <span className={styles.featuredKicker}>
            <IconStar size={16} /> Destacada del club
          </span>
          <h2 id="destacada-titulo" className={styles.featuredName}>
            {r.name}
          </h2>
          <p className={styles.featuredMeta}>
            {r.type}
            {r.highlight && r.highlight !== '—' ? ` · ${r.highlight}` : ''}
          </p>
          {r.short && <p className={styles.featuredText}>{r.short}</p>}
          {calibers.length > 0 && (
            <ul className={styles.calibersDark} aria-label="Calibres">
              {calibers.map((c) => (
                <li key={c}>{c}</li>
              ))}
            </ul>
          )}
          <dl className={styles.featuredFacts}>
            <div>
              <dt>Modo de disparo</dt>
              <dd>{r.firingMode ?? 'Consultar'}</dd>
            </div>
            <div>
              <dt>{product ? 'En la tienda' : 'Precio'}</dt>
              <dd>{priceOf(r, product)}</dd>
            </div>
            {r.tryable && (
              <div>
                <dt>En el club</dt>
                <dd>Puedes probarla</dd>
              </div>
            )}
          </dl>
          <RifleActions rifle={r} product={product} onDetails={() => onDetails(r)} />
          {list.length > 1 && (
            <div className={styles.featuredDots} role="tablist" aria-label="Armas destacadas">
              {list.map((x, i) => (
                <button key={x.id} type="button" role="tab" aria-selected={i === index} aria-label={x.name} className={cx(styles.dot, i === index && styles.dotOn)} onClick={() => setIndex(i)} />
              ))}
            </div>
          )}
        </div>
      </div>
    </section>
  );
}

function RifleTile({ rifle, product, onOpen }: { rifle: Rifle; product?: Product; onOpen: () => void }) {
  const calibers = calibersOf(rifle);
  return (
    <li className={styles.tile}>
      <button type="button" className={styles.tileButton} onClick={onOpen} aria-label={`Ver ficha de ${rifle.name}`}>
        <span className={styles.tileMedia}>
          <Photo src={rifle.imageUrl} alt="" />
          <span className={styles.tileBadges}>
            {rifle.featured && (
              <span className={cx(styles.badge, styles.badgeGold)}>
                <IconStar size={13} /> Destacada
              </span>
            )}
            {rifle.tryable && (
              <span className={styles.badge}>
                <IconTarget size={13} /> Pruébala en el campo
              </span>
            )}
          </span>
        </span>
        <span className={styles.tileBody}>
          <span className={styles.tileType}>{rifle.type}</span>
          <span className={styles.tileName}>{rifle.name}</span>
          {calibers.length > 0 && (
            <span className={styles.calibers}>
              {calibers.map((c) => (
                <span key={c}>{c}</span>
              ))}
            </span>
          )}
          {rifle.highlight && rifle.highlight !== '—' && <span className={styles.tileHighlight}>Destaca por {rifle.highlight}</span>}
          <span className={styles.tileFoot}>
            <strong>{priceOf(rifle, product)}</strong>
            <span className={styles.tileMore}>
              Ver ficha <IconArrowRight size={16} />
            </span>
          </span>
        </span>
      </button>
    </li>
  );
}

/**
 * Catálogo de armas · «Showroom» (15 dic): banda con la arma destacada, cuadrícula con filtros y ficha lateral.
 * Cada arma puede marcarse en el panel como Destacada, Disponible para probar y ligarse a un producto de la tienda.
 */
export default function CatalogoPage() {
  const club = useClub();
  const [rifles, setRifles] = useState<Rifle[]>([]);
  const [products, setProducts] = useState<Map<string, Product>>(new Map());
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [attempt, setAttempt] = useState(0);
  const [filter, setFilter] = useState<Filter>({ kind: 'todos' });
  const [openId, setOpenId] = useState<string | null>(null);

  useEffect(() => {
    let alive = true;
    setStatus('loading');
    getRifles()
      .then((list) => {
        if (!alive) return;
        setRifles(list);
        setStatus('ready');
      })
      .catch(() => alive && setStatus('error'));
    // Productos de la tienda para «Ver en la tienda»: si fallan, se ofrece cotizar.
    getProducts()
      .then((list) => alive && setProducts(new Map(list.filter((p) => p.sku).map((p) => [p.sku!, p]))))
      .catch(() => undefined);
    return () => {
      alive = false;
    };
  }, [attempt]);

  const productFor = (r: Rifle) => (r.storeSku ? products.get(r.storeSku) : undefined);
  // Destacadas: las marcadas; si ninguna, la primera que se puede probar o la primera del catálogo.
  const featured = useMemo(() => {
    const marked = rifles.filter((r) => r.featured);
    return marked.length ? marked : rifles.length ? [rifles.find((r) => r.tryable) ?? rifles[0]!] : [];
  }, [rifles]);

  const filters = useMemo(() => {
    const out: { filter: Filter; label: string }[] = [{ filter: { kind: 'todos' }, label: `Todas (${rifles.length})` }];
    const tryable = rifles.filter((r) => r.tryable).length;
    if (tryable && tryable < rifles.length) out.push({ filter: { kind: 'probar' }, label: `Para probar (${tryable})` });
    const cal = [...new Set(rifles.flatMap((r) => calibersOf(r).filter((c) => c.startsWith('.'))))].sort((a, b) => Number(a.slice(1)) - Number(b.slice(1)));
    if (cal.length > 1) cal.forEach((c) => out.push({ filter: { kind: 'calibre', value: c }, label: `Calibre ${c}` }));
    const types = [...new Set(rifles.map((r) => r.type).filter((t) => t && t !== 'Rifle PCP'))].sort((a, b) => a.localeCompare(b, 'es'));
    if (types.length > 1) types.forEach((t) => out.push({ filter: { kind: 'tipo', value: t }, label: t }));
    return out;
  }, [rifles]);

  const visible = useMemo(() => {
    const f = filter;
    return rifles.filter((r) =>
      f.kind === 'todos' ? true : f.kind === 'probar' ? r.tryable : f.kind === 'calibre' ? calibersOf(r).includes(f.value) : r.type === f.value,
    );
  }, [rifles, filter]);

  const opened = openId ? rifles.find((r) => r.id === openId) ?? null : null;
  const openedProduct = opened ? productFor(opened) : undefined;

  return (
    <>
      <title>Catálogo de armas · PCP Shooting</title>
      <meta
        name="description"
        content="Rifles de aire comprimido (PCP) en calibres .22, .25 y .30. Pruébalos en el campo de tiro y cómpralos en la tienda del club."
      />

      <PageHero
        eyebrow="Armería PCP"
        title="Pruébala en el campo, llévatela a casa"
        lead="Rifles de aire comprimido (PCP) para tiro deportivo y recreativo. Elige tu modelo, pruébalo en nuestras líneas de tiro y cómpralo en la tienda del club."
      >
        <ol className={styles.steps} aria-label="Cómo funciona">
          <li>
            <span>1</span> Elige tu modelo
          </li>
          <li>
            <span>2</span> Pruébalo en el campo
          </li>
          <li>
            <span>3</span> Llévatelo de la tienda
          </li>
        </ol>
      </PageHero>

      {status === 'ready' && featured.length > 0 && <Featured list={featured} products={products} onDetails={(r) => setOpenId(r.id)} />}

      <div className={`container ${styles.main}`}>
        {status === 'error' ? (
          <EmptyState
            title="No pudimos cargar el catálogo"
            description="Revisa tu conexión e intenta de nuevo."
            action={<Button onClick={() => setAttempt((n) => n + 1)}>Reintentar</Button>}
          />
        ) : status === 'loading' ? (
          <RifleListSkeleton />
        ) : rifles.length === 0 ? (
          <EmptyState
            title="Estamos actualizando el catálogo"
            description="Escríbenos y te compartimos los modelos disponibles."
            action={<ButtonLink to="/contacto?motivo=cotizacion">Solicitar información</ButtonLink>}
          />
        ) : rifles.length > 1 ? (
          <section className={styles.all} aria-labelledby="modelos-titulo">
            <div className={styles.allHead}>
              <h2 id="modelos-titulo" className={styles.allTitle}>
                Todos los modelos
              </h2>
              {filters.length > 1 && (
                <div className={styles.filters} role="group" aria-label="Filtrar modelos">
                  {filters.map((f) => (
                    <button
                      key={f.label}
                      type="button"
                      aria-pressed={sameFilter(filter, f.filter)}
                      className={cx(styles.filter, sameFilter(filter, f.filter) && styles.filterOn)}
                      onClick={() => setFilter(f.filter)}
                    >
                      {f.label}
                    </button>
                  ))}
                </div>
              )}
            </div>
            {visible.length === 0 ? (
              <p className={styles.muted}>No hay modelos con este filtro.</p>
            ) : (
              <ul className={styles.grid}>
                {visible.map((r) => (
                  <RifleTile key={r.id} rifle={r} product={productFor(r)} onOpen={() => setOpenId(r.id)} />
                ))}
              </ul>
            )}
          </section>
        ) : null}

        <CtaBanner
          title="¿No sabes cuál elegir?"
          text="Reserva una sesión, prueba los modelos en nuestras 15 líneas de tiro y decide con un experto a tu lado."
          textMobile="Pruébalos en nuestras 15 líneas de tiro."
          actions={
            <>
              <ButtonLink to="/reservar" size="lg">
                Reservar sesión
              </ButtonLink>
              <ButtonAnchor href={club.whatsappHref} target="_blank" rel="noreferrer" size="lg" variant="ghost" className={styles.desktopOnlyFlex}>
                Hablar con un asesor
              </ButtonAnchor>
            </>
          }
        />
      </div>

      <AdminDrawer
        open={Boolean(opened)}
        eyebrow={opened?.type ?? ''}
        title={opened?.name ?? ''}
        resetKey={openId ?? ''}
        onClose={() => setOpenId(null)}
        footer={opened && <RifleActions rifle={opened} product={openedProduct} size="md" />}
      >
        {opened && (
          <div className={styles.sheet}>
            <div className={styles.sheetPhoto}>
              <Photo src={opened.imageUrl} alt={`Foto: ${opened.name}`} />
            </div>
            <div className={styles.sheetBadges}>
              {opened.featured && (
                <span className={cx(styles.badge, styles.badgeGold)}>
                  <IconStar size={13} /> Destacada
                </span>
              )}
              {opened.tryable && (
                <span className={styles.badge}>
                  <IconTarget size={13} /> Pruébala en el campo
                </span>
              )}
            </div>
            <dl className={styles.sheetFacts}>
              <div>
                <dt>Calibres</dt>
                <dd>{opened.calibers}</dd>
              </div>
              <div>
                <dt>Modo de disparo</dt>
                <dd>{opened.firingMode ?? 'Consultar'}</dd>
              </div>
              <div>
                <dt>Destaca por</dt>
                <dd>{opened.highlight}</dd>
              </div>
              <div>
                <dt>{openedProduct ? 'En la tienda' : 'Precio'}</dt>
                <dd>{priceOf(opened, openedProduct)}</dd>
              </div>
            </dl>
            {opened.description && <p className={styles.sheetText}>{opened.description}</p>}
            {opened.notes && <Markdown className={styles.sheetText}>{opened.notes}</Markdown>}
            {opened.specs.length > 0 && (
              <div>
                <h3 className={styles.sheetTitle}>Ficha técnica</h3>
                <dl className={styles.sheetFacts}>
                  {opened.specs.map((s) => (
                    <div key={s.label}>
                      <dt>{s.label}</dt>
                      <dd>{s.value}</dd>
                    </div>
                  ))}
                </dl>
              </div>
            )}
            {opened.tryable && (
              <p className={styles.sheetNote}>
                Esta arma está disponible en el club: <Link to="/reservar">reserva una línea</Link> y pruébala con acompañamiento del personal.
              </p>
            )}
          </div>
        )}
      </AdminDrawer>
    </>
  );
}
