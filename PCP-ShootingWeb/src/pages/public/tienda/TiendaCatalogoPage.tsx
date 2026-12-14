import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { Link, Navigate, useLocation, useParams, useSearchParams } from 'react-router';
import { Button, ButtonLink, Checkbox, EmptyState, SelectField, Skeleton, TextField } from '@/components/ui';
import { IconClose, IconSearch } from '@/components/icons/icons';

/** Preferencia del visitante (solo escritorio): filtros ocultos. Se recuerda en este navegador. */
const HIDE_KEY = 'pcp.tienda.ocultarFiltros';
const readHidden = () => {
  try {
    return localStorage.getItem(HIDE_KEY) === '1';
  } catch {
    return false;
  }
};
import { useAsync } from '@/features/reservas/useAsync';
import { canBuy, getProducts, newestFirst } from '@/features/tienda/api';
import { childrenOf, getStoreCategories, rootsOf, type StoreCategory } from '@/features/tienda/categoriasApi';
import { InfiniteTiles } from '@/features/tienda/components/InfiniteTiles';
import { TileGrid } from '@/features/tienda/components/ProductTile';
import type { Product } from '@/features/tienda/types';
import { cx, formatMXN } from '@/lib/format';
import styles from './TiendaCatalogoPage.module.css';

const SORTS = [
  { value: 'destacados', label: 'Destacados' },
  { value: 'nuevos', label: 'Lo más nuevo' },
  { value: 'precio-asc', label: 'Precio: menor a mayor' },
  { value: 'precio-desc', label: 'Precio: mayor a menor' },
  { value: 'nombre', label: 'Nombre (A–Z)' },
];

/** Rangos de precio (solo se muestran los que tienen productos en la vista). */
const PRICES = [
  { id: 'hasta-500', label: `Hasta ${formatMXN(500)}`, test: (n: number) => n <= 500 },
  { id: '500-1500', label: `${formatMXN(500)} a ${formatMXN(1500)}`, test: (n: number) => n > 500 && n <= 1500 },
  { id: '1500-5000', label: `${formatMXN(1500)} a ${formatMXN(5000)}`, test: (n: number) => n > 1500 && n <= 5000 },
  { id: 'mas-5000', label: `Más de ${formatMXN(5000)}`, test: (n: number) => n > 5000 },
];

const normalize = (s: string) => s.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();

function sortProducts(list: Product[], sort: string) {
  if (sort === 'nuevos') return [...list].sort(newestFirst);
  return [...list].sort((a, b) =>
    sort === 'precio-asc' ? a.price - b.price : sort === 'precio-desc' ? b.price - a.price : sort === 'nombre' ? a.name.localeCompare(b.name, 'es') : a.featured - b.featured,
  );
}

/** ¿El producto pertenece a la categoría (principal: ella o sus tipos; tipo: solo él)? Se compara por id. */
function inScope(p: Product, scope: StoreCategory | null) {
  if (!scope) return true;
  const c = p.storeCategory;
  if (!c) return false;
  return scope.parentId ? c.id === scope.id : c.id === scope.id || c.parent?.id === scope.id;
}

/**
 * Catálogo con filtros a la izquierda (estilo tienda deportiva):
 *   /tienda/todo                       todos los productos
 *   /tienda/:categoria[/:sub]          categoría principal o tipo (F28); si `sub` no es tipo, es una marca → ?marca=
 *   /tienda/:categoria/:tipo/:marca    marca dentro del tipo → ?marca=
 * Filtros en la URL (se pueden compartir): q, marca (varias, separadas por coma), precio, disponibles=1, orden.
 * En celular y tableta los filtros se abren en un panel desde abajo.
 */
export default function TiendaCatalogoPage() {
  const { categoria, sub, marca: marcaParam } = useParams();
  const location = useLocation();
  const [params, setParams] = useSearchParams();
  const [attempt, setAttempt] = useState(0);
  const cats = useAsync(getStoreCategories, [attempt]);
  const prods = useAsync(getProducts, [attempt]);
  const [sheetOpen, setSheetOpen] = useState(false);
  const [hidden, setHidden] = useState(readHidden);
  const toggleHidden = () =>
    setHidden((h) => {
      try {
        localStorage.setItem(HIDE_KEY, h ? '0' : '1');
      } catch {
        /* sin almacenamiento: solo en esta visita */
      }
      return !h;
    });

  const all = cats.data ?? [];
  const category = categoria ? (all.find((c) => c.slug === categoria && !c.parentId) ?? null) : null;
  const types = category ? childrenOf(all, category.id) : [];
  const type = sub ? (types.find((t) => t.slug === sub) ?? null) : null;
  // Marca en la ruta (enlaces anteriores): se convierte en filtro ?marca=.
  const pathBrand = marcaParam ?? (sub && !type ? sub : undefined);
  const scope = type ?? category;
  const base = category ? (type ? `/tienda/${category.slug}/${type.slug}` : `/tienda/${category.slug}`) : '/tienda/todo';

  const q = params.get('q') ?? '';
  const sort = params.get('orden') ?? 'destacados';
  const brandsSel = useMemo(() => (params.get('marca') ?? '').split(',').filter(Boolean), [params]);
  const price = params.get('precio') ?? '';
  const onlyAvailable = params.get('disponibles') === '1';

  const set = (patch: Record<string, string | null>) => {
    const next = new URLSearchParams(params);
    for (const [k, v] of Object.entries(patch)) {
      if (!v) next.delete(k);
      else next.set(k, v);
    }
    setParams(next, { replace: true, preventScrollReset: true });
  };
  const toggleBrand = (slug: string) => {
    const s = new Set(brandsSel);
    if (s.has(slug)) s.delete(slug);
    else s.add(slug);
    set({ marca: [...s].join(',') || null });
  };

  const inCat = useMemo(() => (prods.data ?? []).filter((p) => inScope(p, scope)), [prods.data, scope]);

  // Marcas disponibles en la vista (antes de filtrar por marca), con su conteo.
  const brands = useMemo(() => {
    const map = new Map<string, { slug: string; name: string; count: number; order: number }>();
    for (const p of inCat) {
      if (!p.brand) continue;
      const b = map.get(p.brand.slug);
      if (b) b.count += 1;
      else map.set(p.brand.slug, { slug: p.brand.slug, name: p.brand.name, count: 1, order: p.brand.order });
    }
    return [...map.values()].sort((a, b) => a.order - b.order || a.name.localeCompare(b.name, 'es'));
  }, [inCat]);

  const visible = useMemo(() => {
    const t = normalize(q.trim());
    const range = PRICES.find((r) => r.id === price);
    const list = inCat.filter(
      (p) =>
        (!brandsSel.length || (p.brand && brandsSel.includes(p.brand.slug))) &&
        (!range || range.test(p.price)) &&
        (!onlyAvailable || canBuy(p)) &&
        (!t || normalize(`${p.name} ${p.description} ${p.brand?.name ?? ''} ${p.storeCategory?.name ?? ''}`).includes(t)),
    );
    return sortProducts(list, sort);
  }, [inCat, brandsSel, price, onlyAvailable, q, sort]);

  const activeCount = brandsSel.length + (price ? 1 : 0) + (onlyAvailable ? 1 : 0) + (q ? 1 : 0);

  // Bloquea el scroll del fondo con el panel de filtros abierto (celular).
  const sheet = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const d = sheet.current;
    if (!d) return;
    if (sheetOpen && !d.open) d.showModal();
    if (!sheetOpen && d.open) d.close();
  }, [sheetOpen]);

  if (pathBrand && category && (!marcaParam || type)) {
    const next = new URLSearchParams(params);
    next.set('marca', pathBrand);
    return <Navigate to={`${base}?${next.toString()}`} replace />;
  }

  const loading = (cats.loading && cats.data === undefined) || (prods.loading && !prods.data);
  if (loading) return <CatalogSkeleton />;

  if (cats.error || prods.error) {
    return (
      <div className={`container-fluid ${styles.page}`}>
        <EmptyState
          title="No pudimos cargar la tienda"
          description={(cats.error ?? prods.error)!.message}
          action={<Button onClick={() => setAttempt((n) => n + 1)}>Reintentar</Button>}
        />
      </div>
    );
  }

  if (categoria && (!category || (sub && marcaParam && !type))) {
    return (
      <div className={`container-fluid ${styles.page}`}>
        <title>Categoría no disponible · PCP Shooting</title>
        <EmptyState
          title={cats.data === null ? 'Las categorías de la tienda estarán disponibles pronto' : 'Categoría no disponible'}
          description={cats.data === null ? 'Mientras tanto puedes ver todos los productos.' : 'Esta categoría ya no existe o el enlace cambió.'}
          action={<ButtonLink to="/tienda/todo">Ver todos los productos</ButtonLink>}
        />
      </div>
    );
  }

  const title = scope ? scope.name : 'Todos los productos';
  // Al cambiar de categoría se conservan orden y disponibilidad (las marcas cambian de una a otra).
  const keep = new URLSearchParams();
  if (sort !== 'destacados') keep.set('orden', sort);
  if (onlyAvailable) keep.set('disponibles', '1');
  const withKeep = (path: string) => (keep.toString() ? `${path}?${keep.toString()}` : path);

  const filters = (
    <Filters>
      <TextField label="Buscar" type="search" placeholder="Rifle, munición, playera…" value={q} onChange={(e) => set({ q: e.target.value || null })} />

      {all.length > 0 && (
        <FilterGroup title="Categorías">
          <ul className={styles.catList}>
            <li>
              <Link to={withKeep('/tienda/todo')} className={cx(styles.catLink, !scope && styles.catOn)} aria-current={!scope ? 'page' : undefined}>
                Todos los productos
              </Link>
            </li>
            {rootsOf(all).map((c) => (
              <li key={c.id}>
                <Link to={withKeep(`/tienda/${c.slug}`)} className={cx(styles.catLink, category?.id === c.id && !type && styles.catOn)} aria-current={category?.id === c.id && !type ? 'page' : undefined}>
                  {c.name}
                </Link>
                {category?.id === c.id && types.length > 0 && (
                  <ul className={styles.typeList}>
                    {types.map((t) => (
                      <li key={t.id}>
                        <Link to={withKeep(`/tienda/${c.slug}/${t.slug}`)} className={cx(styles.catLink, type?.id === t.id && styles.catOn)} aria-current={type?.id === t.id ? 'page' : undefined}>
                          {t.name}
                        </Link>
                      </li>
                    ))}
                  </ul>
                )}
              </li>
            ))}
          </ul>
        </FilterGroup>
      )}

      {brands.length > 0 && (
        <FilterGroup title="Marca">
          {brands.map((b) => (
            <Checkbox key={b.slug} label={`${b.name} (${b.count})`} checked={brandsSel.includes(b.slug)} onChange={() => toggleBrand(b.slug)} />
          ))}
        </FilterGroup>
      )}

      <FilterGroup title="Precio">
        {PRICES.filter((r) => r.id === price || inCat.some((p) => r.test(p.price))).map((r) => (
          <Checkbox key={r.id} label={r.label} checked={price === r.id} onChange={() => set({ precio: price === r.id ? null : r.id })} />
        ))}
      </FilterGroup>

      <FilterGroup title="Disponibilidad">
        <Checkbox label="Solo disponibles" checked={onlyAvailable} onChange={() => set({ disponibles: onlyAvailable ? null : '1' })} />
      </FilterGroup>

      {activeCount > 0 && (
        <Button variant="secondary" fullWidth onClick={() => setParams(sort !== 'destacados' ? { orden: sort } : {}, { replace: true, preventScrollReset: true })}>
          Limpiar filtros
        </Button>
      )}
    </Filters>
  );

  return (
    <div className={`container-fluid ${styles.page}`}>
      <title>{`${title} · Tienda PCP Shooting`}</title>
      <meta name="description" content={scope?.description || `${title} en la tienda oficial de PCP Shooting. Compra en línea y recoge en el club.`} />

      <nav className={styles.crumbs} aria-label="Ruta">
        <Link to="/tienda">Tienda</Link>
        <span aria-hidden="true">/</span>
        {!scope && <span aria-current="page">Todos los productos</span>}
        {category && (type ? <Link to={withKeep(`/tienda/${category.slug}`)}>{category.name}</Link> : <span aria-current="page">{category.name}</span>)}
        {type && (
          <>
            <span aria-hidden="true">/</span>
            <span aria-current="page">{type.name}</span>
          </>
        )}
      </nav>

      <div className={styles.headRow}>
        <h1 className={styles.title}>
          {title} <span className={styles.count}>({visible.length})</span>
        </h1>
        <div className={styles.headTools}>
          <button type="button" className={styles.hideButton} aria-pressed={hidden} onClick={toggleHidden}>
            {hidden ? 'Mostrar filtros' : 'Ocultar filtros'}
            {hidden && activeCount ? ` (${activeCount})` : ''}
          </button>
          <button type="button" className={styles.filterButton} onClick={() => setSheetOpen(true)}>
            Filtros{activeCount ? ` (${activeCount})` : ''}
          </button>
          <SelectField label="Ordenar por" hideLabel value={sort} options={SORTS} onChange={(e) => set({ orden: e.target.value === 'destacados' ? null : e.target.value })} className={styles.sort} />
        </div>
      </div>

      <div className={cx(styles.layout, hidden && styles.layoutWide)}>
        {!hidden && (
          <aside className={styles.sidebar} aria-label="Filtros">
            {filters}
          </aside>
        )}

        <section className={styles.results} aria-label={`Productos: ${title}`}>
          {visible.length === 0 ? (
            <EmptyState
              icon={IconSearch}
              title={activeCount ? 'Sin resultados' : 'Pronto habrá productos aquí'}
              description={activeCount ? 'Prueba quitando algún filtro.' : 'Estamos cargando el catálogo. Mientras tanto, mira el resto de la tienda.'}
              action={activeCount ? <Button variant="secondary" onClick={() => setParams({}, { replace: true })}>Limpiar filtros</Button> : <ButtonLink to="/tienda">Ver la tienda</ButtonLink>}
            />
          ) : (
            // Carga continua: al cambiar categoría, filtros u orden se reinicia desde la primera tanda.
            <InfiniteTiles key={location.pathname + location.search} products={visible} wide={hidden} />
          )}
        </section>
      </div>

      <dialog ref={sheet} className={styles.sheet} aria-label="Filtros" onClose={() => setSheetOpen(false)} key={location.pathname}>
        <div className={styles.sheetHead}>
          <strong>Filtros</strong>
          <button type="button" className={styles.sheetClose} aria-label="Cerrar filtros" onClick={() => setSheetOpen(false)}>
            <IconClose size={20} />
          </button>
        </div>
        <div className={styles.sheetBody}>{filters}</div>
        <div className={styles.sheetFoot}>
          <Button size="lg" fullWidth onClick={() => setSheetOpen(false)}>
            Ver {visible.length} producto{visible.length === 1 ? '' : 's'}
          </Button>
        </div>
      </dialog>
    </div>
  );
}

function Filters({ children }: { children: ReactNode }) {
  return <div className={styles.filters}>{children}</div>;
}

function FilterGroup({ title, children }: { title: string; children: ReactNode }) {
  return (
    <fieldset className={styles.group}>
      <legend className={styles.groupTitle}>{title}</legend>
      <div className={styles.groupBody}>{children}</div>
    </fieldset>
  );
}

function CatalogSkeleton() {
  return (
    <div className={`container-fluid ${styles.page}`} role="status" aria-live="polite">
      <span className="visually-hidden">Cargando productos…</span>
      <Skeleton width={180} height={14} />
      <Skeleton width={320} height={34} />
      <div className={styles.layout} aria-hidden="true">
        <div className={styles.sidebar}>
          {[0, 1, 2, 3, 4, 5].map((i) => (
            <Skeleton key={i} width="80%" height={16} />
          ))}
        </div>
        <TileGrid>
          {[0, 1, 2, 3, 4, 5].map((i) => (
            <div key={i} className={styles.skeletonTile}>
              <Skeleton className={styles.skeletonMedia} radius={12} />
              <Skeleton width="70%" height={16} />
              <Skeleton width="45%" height={14} />
              <Skeleton width="30%" height={16} />
            </div>
          ))}
        </TileGrid>
      </div>
    </div>
  );
}
