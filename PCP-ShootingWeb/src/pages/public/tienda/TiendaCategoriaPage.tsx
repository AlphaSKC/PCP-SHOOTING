import { useMemo, useState } from 'react';
import { Link, useParams } from 'react-router';
import { Button, ButtonLink, CategoryPageSkeleton, EmptyState, ProductCard, ProductGrid, SelectField, TextField } from '@/components/ui';
import { IconArrowLeft, IconSearch } from '@/components/icons/icons';
import { useAsync } from '@/features/reservas/useAsync';
import { addToCart, cardData, getProducts, productPath } from '@/features/tienda/api';
import { useCart } from '@/features/tienda/CartProvider';
import { childrenOf, getStoreCategories } from '@/features/tienda/categoriasApi';
import { BrandTiles, CategoryTiles, type BrandTile } from '@/features/tienda/components/StoreNav';
import type { Product } from '@/features/tienda/types';
import styles from './TiendaCategoriaPage.module.css';

const SORTS = [
  { value: 'destacados', label: 'Destacados' },
  { value: 'precio-asc', label: 'Precio: menor a mayor' },
  { value: 'precio-desc', label: 'Precio: mayor a menor' },
  { value: 'nombre', label: 'Nombre' },
];

const normalize = (s: string) => s.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();

function sortProducts(list: Product[], sort: string) {
  return [...list].sort((a, b) =>
    sort === 'precio-asc' ? a.price - b.price : sort === 'precio-desc' ? b.price - a.price : sort === 'nombre' ? a.name.localeCompare(b.name, 'es') : a.featured - b.featured,
  );
}

/**
 * Tienda por categoría (F24) con tipos (F28):
 *   /tienda/:categoria                 tipos de la categoría (si tiene), marcas y todos sus productos
 *   /tienda/:categoria/:sub            `sub` = un tipo de esa categoría; si no es tipo, se toma como marca
 *   /tienda/:categoria/:tipo/:marca    productos de esa marca dentro del tipo
 * Las marcas salen de los productos a la venta. Las categorías se comparan por id (los slugs de tipo solo son únicos dentro de su principal).
 */
export default function TiendaCategoriaPage() {
  const { categoria = '', sub, marca: marcaParam } = useParams();
  const [attempt, setAttempt] = useState(0);
  const cats = useAsync(getStoreCategories, [attempt]);
  const prods = useAsync(getProducts, [attempt]);
  const cart = useCart();
  const [q, setQ] = useState('');
  const [sort, setSort] = useState('destacados');

  const category = cats.data?.find((c) => c.slug === categoria && !c.parentId) ?? null;
  const types = useMemo(() => (category && cats.data ? childrenOf(cats.data, category.id) : []), [cats.data, category]);
  const type = sub ? (types.find((t) => t.slug === sub) ?? null) : null;
  // Con 3 partes el segundo debe ser un tipo; con 2, si no es tipo es una marca.
  const marca = marcaParam ?? (type ? undefined : sub);
  const typeMissing = Boolean(marcaParam && !type);
  const basePath = category ? (type ? `/tienda/${category.slug}/${type.slug}` : `/tienda/${category.slug}`) : '/tienda';
  const inCategory = useMemo(
    () =>
      (prods.data ?? []).filter((p) => {
        const c = p.storeCategory;
        if (!c || !category) return false;
        if (type) return c.id === type.id;
        return c.parent ? c.parent.id === category.id : c.id === category.id;
      }),
    [prods.data, category, type],
  );

  const brands = useMemo<BrandTile[]>(() => {
    const map = new Map<string, BrandTile>();
    for (const p of inCategory) {
      if (!p.brand) continue;
      const b = map.get(p.brand.slug);
      if (b) b.count += 1;
      else map.set(p.brand.slug, { ...p.brand, count: 1 });
    }
    return [...map.values()].sort((a, b) => a.order - b.order || a.name.localeCompare(b.name, 'es'));
  }, [inCategory]);
  const brand = marca ? brands.find((b) => b.slug === marca) ?? null : null;

  const visible = useMemo(() => {
    const t = normalize(q.trim());
    const list = inCategory.filter((p) => (!marca || p.brand?.slug === marca) && (!t || normalize(`${p.name} ${p.description} ${p.brand?.name ?? ''}`).includes(t)));
    return sortProducts(list, sort);
  }, [inCategory, marca, q, sort]);

  if ((cats.loading && !cats.data) || (prods.loading && !prods.data)) return <CategoryPageSkeleton />;

  if (cats.error || prods.error) {
    return (
      <div className={`container ${styles.page}`}>
        <EmptyState
          title="No pudimos cargar la tienda"
          description={(cats.error ?? prods.error)!.message}
          action={<Button onClick={() => setAttempt((n) => n + 1)}>Reintentar</Button>}
        />
      </div>
    );
  }

  // Sin F24 en el backend (o categoría/tipo inexistente u oculto).
  if (!category || typeMissing) {
    return (
      <div className={`container ${styles.page}`}>
        <title>Categoría no disponible · PCP Shooting</title>
        <EmptyState
          title={cats.data === null ? 'Las categorías de la tienda estarán disponibles pronto' : 'Categoría no disponible'}
          description={cats.data === null ? 'Mientras tanto puedes ver todos los productos en la tienda.' : 'Esta categoría ya no existe o el enlace cambió.'}
          action={<ButtonLink to="/tienda">Ver la tienda</ButtonLink>}
        />
      </div>
    );
  }

  const scope = type ?? category;
  const title = brand ? `${brand.name} · ${scope.name}` : type ? `${type.name} · ${category.name}` : category.name;

  return (
    <div className={`container ${styles.page}`}>
      <title>{`${title} · Tienda PCP Shooting`}</title>
      <meta name="description" content={scope.description || `${scope.name} en la tienda oficial de PCP Shooting. Compra en línea y recoge en el club.`} />

      <nav className={styles.crumbs} aria-label="Ruta">
        <Link to="/tienda" className={styles.back}>
          <IconArrowLeft size={16} /> Tienda
        </Link>
        <span aria-hidden="true">/</span>
        {brand || type ? <Link to={`/tienda/${category.slug}`}>{category.name}</Link> : <span aria-current="page">{category.name}</span>}
        {type && (
          <>
            <span aria-hidden="true">/</span>
            {brand ? <Link to={basePath}>{type.name}</Link> : <span aria-current="page">{type.name}</span>}
          </>
        )}
        {brand && (
          <>
            <span aria-hidden="true">/</span>
            <span aria-current="page">{brand.name}</span>
          </>
        )}
      </nav>

      <header className={styles.header}>
        {brand?.logoUrl && <img src={brand.logoUrl} alt="" className={styles.headerLogo} />}
        <div>
          <h1 className={styles.title}>{brand ? brand.name : scope.name}</h1>
          <p className={styles.lead}>
            {brand ? `${scope.name} de ${brand.name}` : scope.description || (types.length && !type ? 'Elige un tipo, una marca o mira todos los productos.' : 'Elige una marca o mira todos los productos.')}
          </p>
        </div>
      </header>

      {!type && !brand && types.length > 0 && (
        <section className={styles.section} aria-labelledby="tipos-titulo">
          <h2 id="tipos-titulo" className={styles.sectionTitle}>Tipos</h2>
          <CategoryTiles categories={types} basePath={`/tienda/${category.slug}`} />
        </section>
      )}

      {brands.length > 0 && (
        <section className={styles.section} aria-labelledby="marcas-titulo">
          <h2 id="marcas-titulo" className={styles.sectionTitle}>Marcas</h2>
          <BrandTiles basePath={basePath} brands={brands} active={brand?.slug} total={inCategory.length} />
        </section>
      )}

      <section className={styles.section} aria-labelledby="lista-titulo">
        <div className={styles.toolbar}>
          <div>
            <h2 id="lista-titulo" className={styles.sectionTitle}>{brand ? `Productos ${brand.name}` : `Todos los productos de ${scope.name.toLowerCase()}`}</h2>
            <p className={styles.count}>{visible.length} producto{visible.length === 1 ? '' : 's'}</p>
          </div>
          <div className={styles.filters}>
            <TextField label="Buscar" type="search" placeholder={`Buscar en ${scope.name.toLowerCase()}…`} value={q} onChange={(e) => setQ(e.target.value)} />
            <SelectField label="Ordenar por" value={sort} options={SORTS} onChange={(e) => setSort(e.target.value)} />
          </div>
        </div>

        {marca && !brand ? (
          <EmptyState title="Marca no disponible" description={`No hay productos de esta marca en ${scope.name.toLowerCase()}.`} action={<ButtonLink to={basePath}>Ver todas las marcas</ButtonLink>} />
        ) : visible.length === 0 ? (
          <EmptyState
            icon={IconSearch}
            title={q ? 'Sin resultados' : 'Pronto habrá productos aquí'}
            description={q ? 'No encontramos productos con esa búsqueda.' : 'Estamos cargando el catálogo de esta categoría. Mientras tanto, mira el resto de la tienda.'}
            action={!q ? <ButtonLink to="/tienda">Ver la tienda</ButtonLink> : undefined}
          />
        ) : (
          <ProductGrid>
            {visible.map((p) => (
              <ProductCard key={p.id} product={cardData(p)} href={productPath(p)} added={cart.has(p.id)} onAdd={(size) => addToCart(cart, p, size)} />
            ))}
          </ProductGrid>
        )}
      </section>
    </div>
  );
}
