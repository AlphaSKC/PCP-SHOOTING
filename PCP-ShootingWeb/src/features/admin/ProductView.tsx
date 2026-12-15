import { useState } from 'react';
import { Photo, StatusBadge } from '@/components/ui';
import { money } from '@/features/admin/format';
import { Markdown } from '@/features/blog/Markdown';
import { cx } from '@/lib/format';
import { categoryLabel, type ApiAdminProduct } from './productosApi';
import styles from './ProductView.module.css';

/** «Ver» un producto en el panel: la misma información que el editor, sin poder cambiar nada. */
export function ProductView({ p, category, brand }: { p: ApiAdminProduct; category?: string; brand?: string }) {
  const photos = p.images?.length ? p.images.map((i) => i.url) : p.imageUrl ? [p.imageUrl] : [];
  const [shown, setShown] = useState(0);
  const main = photos[Math.min(shown, photos.length - 1)];

  return (
    <div className={styles.view}>
      <div className={styles.gallery}>
        <div className={styles.main}>
          <Photo src={main} alt={p.name} />
        </div>
        {photos.length > 1 && (
          <div className={styles.thumbs} role="list" aria-label="Fotos">
            {photos.map((src, i) => (
              <button key={src} type="button" role="listitem" className={cx(styles.thumb, i === shown && styles.thumbOn)} aria-label={`Foto ${i + 1}`} aria-current={i === shown} onClick={() => setShown(i)}>
                <Photo src={src} alt="" />
              </button>
            ))}
          </div>
        )}
      </div>

      <div className={styles.badges}>
        <StatusBadge status={p.active ? 'activo' : 'pausado'} />
        {p.stock === 0 ? <StatusBadge status="agotado" /> : p.lowStock && <StatusBadge status="pocas_piezas" />}
      </div>

      <dl className={styles.facts}>
        <div>
          <dt>SKU</dt>
          <dd>{p.sku}</dd>
        </div>
        <div>
          <dt>Precio</dt>
          <dd>{p.price != null ? `${p.options.length ? 'Desde ' : ''}${money(p.price)}` : 'Sin precio'}</dd>
        </div>
        <div>
          <dt>Categoría</dt>
          <dd>{category ?? categoryLabel(p.category)}</dd>
        </div>
        <div>
          <dt>Marca</dt>
          <dd>{brand ?? 'Sin marca'}</dd>
        </div>
        <div>
          <dt>Existencias</dt>
          <dd>
            {p.stock} pzas.{p.minStock != null ? ` · mínimo ${p.minStock}` : ''}
          </dd>
        </div>
        <div>
          <dt>Visible en la tienda</dt>
          <dd>{p.active ? 'Sí' : 'No (oculto)'}</dd>
        </div>
      </dl>

      {(p.sizeStock?.length || p.options.length > 0) && (
        <div className={styles.block}>
          <h3 className={styles.h}>{p.options.length ? p.optionName ?? 'Opciones' : 'Tallas'}</h3>
          <ul className={styles.chips}>
            {p.options.length
              ? p.options.map((o) => (
                  <li key={o.id} className={cx(!o.active && styles.off)}>
                    <strong>{o.value}</strong> {money(o.price)} · {o.stock} pzas.{o.active ? '' : ' · inactiva'}
                  </li>
                ))
              : p.sizeStock!.map((t) => (
                  <li key={t.size}>
                    <strong>{t.size}</strong> {t.stock} pzas.
                  </li>
                ))}
          </ul>
        </div>
      )}

      <div className={styles.block}>
        <h3 className={styles.h}>Descripción corta</h3>
        <p className={styles.text}>{p.description || <span className={styles.muted}>Sin descripción.</span>}</p>
      </div>
      <div className={styles.block}>
        <h3 className={styles.h}>Descripción detallada</h3>
        {p.notes ? <Markdown className={styles.md}>{p.notes}</Markdown> : <p className={styles.muted}>Sin descripción detallada.</p>}
      </div>
    </div>
  );
}
