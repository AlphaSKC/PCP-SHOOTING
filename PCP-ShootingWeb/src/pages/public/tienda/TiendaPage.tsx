import { useMemo, useState } from 'react';
import { Button, ButtonLink, CtaBanner, EmptyState, PageHero } from '@/components/ui';
import { IconArrowRight, IconBadge, IconLock, IconPin } from '@/components/icons/icons';
import { ONLINE_PAYMENT, getProducts, newestFirst } from '@/features/tienda/api';
import { getStoreCategories, rootsOf } from '@/features/tienda/categoriasApi';
import { usePortadaSide } from '@/features/portadas/api';
import { CategoryCircles, CategoryCirclesSkeleton } from '@/features/tienda/components/CategoryCircles';
import { ProductCarousel, ProductCarouselSkeleton } from '@/features/tienda/components/ProductCarousel';
import { useCart } from '@/features/tienda/CartProvider';
import { useAsync } from '@/features/reservas/useAsync';
import styles from './TiendaPage.module.css';

/** «Novedades»: 10 productos de todo un poco. «Ver todo» lleva al catálogo completo con filtros. */
const LATEST = 10;

const PERKS = [
  ONLINE_PAYMENT || __CLIP_CHECKOUT_ENABLED__
    ? { icon: IconLock, title: 'Pago seguro en línea', text: 'Con tarjeta de crédito o débito' }
    : { icon: IconLock, title: 'Aparta en línea', text: 'Pagas al recoger en el club' },
  { icon: IconPin, title: 'Recoge en el club', text: 'Km 23 Ruta de los Cenotes' },
  { icon: IconBadge, title: 'Diseño oficial', text: 'Colores y logo de la marca' },
];

/**
 * Portada de la tienda (rediseño 9 dic, estilo tienda deportiva sin perder la marca PCP):
 * encabezado negro → ventajas → «¿Qué estás buscando?» (círculos por categoría) → «Novedades» (10 productos de todo un poco).
 * Todo el catálogo con filtros está en /tienda/todo y en cada /tienda/{categoría}.
 */
export default function TiendaPage() {
  const [attempt, setAttempt] = useState(0);
  const { data: products, loading, error } = useAsync(getProducts, [attempt]);
  const { data: allCategories, loading: catsLoading } = useAsync(getStoreCategories, [attempt]);
  const cart = useCart();
  // Recuadro a la derecha del título: solo si el club subió foto (Panel → Portadas → Tienda, F25).
  const sideImage = usePortadaSide('tienda');

  // F28: en la portada solo las categorías principales.
  const roots = useMemo(() => (allCategories ? rootsOf(allCategories) : []), [allCategories]);

  // «Novedades»: 10 productos mezclando categorías (uno de cada una por turno), los más recientes primero (F33 `creadoEnUtc`).
  // Cada categoría entra con su alta más reciente; la que tenga el producto más nuevo va primero. Sin fecha → al final.
  const latest = useMemo(() => {
    const list = [...(products ?? [])].sort(newestFirst);
    const groups = new Map<string, typeof list>();
    for (const p of list) {
      const key = p.storeCategory?.parent?.id ?? p.storeCategory?.id ?? 'sin-categoria';
      groups.set(key, [...(groups.get(key) ?? []), p]);
    }
    const queues = [...groups.values()];
    const out: typeof list = [];
    while (out.length < LATEST && queues.some((q) => q.length)) {
      for (const q of queues) {
        const next = q.shift();
        if (next && out.length < LATEST) out.push(next);
      }
    }
    return out;
  }, [products]);

  const loadingProducts = loading && !products;

  return (
    <>
      <title>Tienda oficial · PCP Shooting</title>
      <meta name="description" content="Rifles, municiones, accesorios y ropa oficial de PCP Shooting. Compra en línea y recoge en el club." />

      <PageHero
        eyebrow="Tienda oficial"
        title="Todo para tu tiro"
        lead="Rifles, municiones, accesorios y ropa oficial PCP. Compra en línea y recoge en el club."
        hideAsideOnMobile
        hideChildrenOnMobile
        fluid
        aside={
          sideImage ? (
            <div className={styles.heroPhoto}>
              <img src={sideImage} alt="Productos de la tienda PCP Shooting" className={styles.heroImg} />
            </div>
          ) : undefined
        }
      >
        <div className={styles.heroActions}>
          <ButtonLink to="/tienda/todo" size="lg">
            Ver todos los productos
          </ButtonLink>
          <ButtonLink to="/reservar" size="lg" variant="ghost">
            Reservar línea de tiro
          </ButtonLink>
        </div>
      </PageHero>

      <ul className={styles.perks} aria-label="Ventajas">
        {PERKS.map(({ icon: Icon, title, text }) => (
          <li key={title} className={styles.perk}>
            <span className={styles.perkIcon} aria-hidden="true">
              <Icon size={20} />
            </span>
            <span>
              <strong>{title}</strong>
              <span>{text}</span>
            </span>
          </li>
        ))}
      </ul>

      <div className={`container-fluid ${styles.main}`}>
        {catsLoading && allCategories === undefined ? <CategoryCirclesSkeleton /> : roots.length > 0 && <CategoryCircles categories={roots} />}

        {loadingProducts ? (
          <ProductCarouselSkeleton />
        ) : error ? (
          <EmptyState title="No pudimos cargar la tienda" description={error.message} action={<Button onClick={() => setAttempt((n) => n + 1)}>Reintentar</Button>} />
        ) : latest.length === 0 ? (
          <EmptyState title="Pronto habrá productos aquí" description="Estamos preparando el catálogo de la tienda." action={<ButtonLink to="/reservar">Reservar línea de tiro</ButtonLink>} />
        ) : (
          <ProductCarousel id="novedades" title="Novedades" products={latest} moreHref="/tienda/todo" eager />
        )}

        {cart.count > 0 && (
          <ButtonLink to="/tienda/carrito" variant="dark" size="lg" fullWidth className={styles.mobileCart}>
            Ver carrito ({cart.count})
          </ButtonLink>
        )}

        <CtaBanner
          eyebrow="¿Es tu primera vez?"
          title="Renta un rifle y vive la experiencia"
          text="15 puestos de tiro y tres disciplinas: Bench Rest, Plinking e IPSC. Reserva tu horario y paga en línea."
          textMobile="15 líneas de tiro y tres disciplinas. Reserva y paga en línea."
          extra={
            <ul className={styles.pills}>
              <li>Rifle PCP incluido</li>
              <li>Diábolos incluidos</li>
              <li>Área de tiro</li>
            </ul>
          }
          actions={
            <div className={styles.ctaAction}>
              <ButtonLink to="/reservar?actividad=recreativo" size="lg" iconEnd={<IconArrowRight size={18} />}>
                Quiero vivir la experiencia
              </ButtonLink>
              <span>Martes a domingo · 8:00 a 18:00</span>
            </div>
          }
        />
      </div>
    </>
  );
}
