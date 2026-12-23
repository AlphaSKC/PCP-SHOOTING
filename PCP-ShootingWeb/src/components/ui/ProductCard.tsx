import { useState, type ReactNode } from 'react';
import { Link } from 'react-router';
import { formatMXN } from '@/lib/format';
import { Photo } from './Photo';
import styles from './ProductCard.module.css';

export type ProductCardData = {
  name: string;
  /** Categoría visible (Playera, Gorra, Taza…). */
  category: string;
  description: string;
  price: number;
  imageUrl?: string | null;
  /** Sin existencias: botón deshabilitado y etiqueta «Agotado». */
  soldOut?: boolean;
  /** Aviso de pocas piezas («Quedan 2»). */
  stockNote?: string;
  /** Tallas u opciones (F29) con su disponibilidad. `key` es lo que se manda al carrito; `price` el de esa opción. */
  sizes?: { key?: string; label: string; out: boolean; price?: number }[];
  /** Más de 4 opciones: se elige en la ficha del producto. */
  chooseOnPage?: boolean;
  /** «talla», «calibre», «color»… */
  variantNoun?: string;
  /** Las opciones tienen precios distintos: «Desde $X» hasta elegir. */
  priceFrom?: boolean;
};

type Props = {
  product: ProductCardData;
  /** Ya está en el carrito: el botón cambia a negro ("Agregado"). */
  added: boolean;
  /** Agrega al carrito con la talla elegida en la tarjeta (obligatoria si el producto usa tallas). */
  onAdd: (size?: string) => void;
  /** Página de vista previa del producto: toda la tarjeta la abre (el botón «Agregar» sigue agregando). */
  href?: string;
};

/** Rejilla de productos: columnas de 280px+ en escritorio/tableta, 2 columnas en celular. */
/** `fill`: pocas tarjetas que se estiran a todo el ancho (portada) en lugar de dejar columnas vacías. */
export function ProductGrid({ children, fill = false }: { children: ReactNode; fill?: boolean }) {
  return <div className={`${styles.grid} ${fill ? styles.gridFill : ''}`}>{children}</div>;
}

/**
 * Tarjeta de producto de la tienda. Se adapta al ANCHO DE LA TARJETA (container query):
 * ancha = versión escritorio (Main); angosta = versión celular de 2 columnas (MTienda).
 */
export function ProductCard({ product, added, onAdd, href }: Props) {
  const { name, category, description, price, imageUrl, soldOut, stockNote, sizes, chooseOnPage, variantNoun = 'talla', priceFrom } = product;
  const [size, setSize] = useState<string | undefined>(undefined);
  const [sizeError, setSizeError] = useState(false);
  const needsSize = Boolean(sizes && sizes.length > 0);
  const chosen = sizes?.find((t) => (t.key ?? t.label) === size);
  const shownPrice = chosen?.price ?? price;
  function add() {
    if (needsSize && !size) return setSizeError(true);
    onAdd(size);
  }
  return (
    <article className={href ? `${styles.card} ${styles.cardLinked}` : styles.card}>
      <div className={styles.inner}>
        <div className={styles.media}>
          <Photo src={imageUrl} alt={`Foto: ${name}`} />
          {soldOut && <span className={styles.soldOut}>Agotado</span>}
        </div>
        <div className={styles.body}>
          <span className={styles.category}>{category}</span>
          <h3 className={styles.name}>{href ? <Link to={href} className={styles.nameLink}>{name}</Link> : name}</h3>
          <p className={styles.description} title={description}>
            {description}
          </p>
          {sizes && sizes.length > 0 && (
            <div className={styles.sizes} role="group" aria-label={`Elige tu ${variantNoun} de ${name}`}>
              {sizes.map((t) => {
                const k = t.key ?? t.label;
                return (
                  <button
                    key={k}
                    type="button"
                    className={t.out ? styles.sizeOut : size === k ? styles.sizeOn : styles.size}
                    aria-pressed={size === k}
                    disabled={t.out}
                    title={`${variantNoun.charAt(0).toUpperCase()}${variantNoun.slice(1)} ${t.label}${t.out ? ' agotada' : ''}`}
                    onClick={() => {
                      setSize(k);
                      setSizeError(false);
                    }}
                  >
                    {t.label}
                  </button>
                );
              })}
            </div>
          )}
          {sizeError && (
            <p className={styles.sizeError} role="alert">
              Elige tu {variantNoun}
            </p>
          )}
          {!soldOut && stockNote && <p className={styles.stockNote}>{stockNote}</p>}
          <div className={styles.footer}>
            <span className={styles.price}>
              {priceFrom && !chosen && <span className={styles.priceFrom}>Desde </span>}
              {formatMXN(shownPrice)}
            </span>
            {soldOut ? (
              <button type="button" className={styles.soldOutButton} disabled aria-label={`${name} agotado`}>
                Agotado
              </button>
            ) : chooseOnPage && href ? (
              <Link to={href} className={styles.addButton}>
                <span className={styles.labelLong}>Elegir {variantNoun}</span>
                <span className={styles.labelShort}>Elegir</span>
              </Link>
            ) : (
              <button
                type="button"
                className={added ? styles.addedButton : styles.addButton}
                onClick={add}
                aria-label={added ? `${name} agregado. Agregar otro` : `Agregar ${name} al carrito`}
              >
                <span className={styles.labelLong}>{added ? 'Agregado · agregar otro' : 'Agregar al carrito'}</span>
                <span className={styles.labelShort}>{added ? 'Agregado ✓' : 'Agregar'}</span>
              </button>
            )}
          </div>
        </div>
      </div>
    </article>
  );
}
