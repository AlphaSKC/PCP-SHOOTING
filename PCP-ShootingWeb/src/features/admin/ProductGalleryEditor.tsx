import { useEffect, useRef, useState } from 'react';
import { Button, FormAlert, Photo } from '@/components/ui';
import { IconChevronLeft, IconChevronRight } from '@/components/icons/icons';
import { UploadDrop } from '@/features/admin/ui';
import { ApiError } from '@/lib/api';
import { toast } from '@/lib/toast';
import { cx } from '@/lib/format';
import {
  IMAGE_ACCEPT,
  IMAGE_MAX_BYTES,
  MAX_PRODUCT_IMAGES,
  addProductImage,
  removeProductImage,
  reorderProductImages,
  type ProductImage,
} from './productosApi';
import styles from './ProductGalleryEditor.module.css';
import { confirmDialog } from '@/lib/confirm';

type Pending = { key: string; file: File; preview: string; op: string; failed: boolean };

const errorText = (e: unknown, fallback: string) =>
  e instanceof ApiError
    ? e.status === 409
      ? `${e.message.replace(/\.?$/, '.')} Recargamos las fotos: revisa y vuelve a intentar.`
      : e.message
    : fallback;

/**
 * Galería de fotos de un producto ya guardado (F23, docs/PRODUCTOS-GALERIA.md).
 * La primera foto es la principal (portada en la tienda). Hasta 8 fotos.
 * - Agregar: POST …/imagen con agregar=true, una por una; un fallo conserva archivo + idOperacion para reintentar.
 * - Orden / principal: PUT …/imagenes/orden con TODOS los ids.
 * - Quitar: DELETE …/imagenes/{id}; la principal no se puede quitar (primero elige otra).
 * Tras cada cambio se llama `onChanged` para recargar el producto (y su imagenUrl, que el PUT del producto reenvía).
 */
export function ProductGalleryEditor({ productId, name, images, onChanged }: { productId: string; name: string; images: ProductImage[]; onChanged: () => Promise<void> }) {
  const [pending, setPending] = useState<Pending[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const pendingRef = useRef(pending);
  useEffect(() => {
    pendingRef.current = pending;
  }, [pending]);

  // Cambiar de producto descarta lo pendiente; al desmontar se liberan las vistas previas.
  useEffect(() => {
    setPending([]);
    setError(null);
  }, [productId]);
  useEffect(() => () => pendingRef.current.forEach((p) => URL.revokeObjectURL(p.preview)), []);

  const free = MAX_PRODUCT_IMAGES - images.length - pending.length;

  function pick(files: File[]) {
    setError(null);
    const valid: Pending[] = [];
    for (const file of files) {
      if (!IMAGE_ACCEPT.split(',').includes(file.type)) {
        setError(`«${file.name}» no es JPG, PNG o WebP.`);
        continue;
      }
      if (file.size > IMAGE_MAX_BYTES) {
        setError(`«${file.name}» pesa más de 5 MB.`);
        continue;
      }
      valid.push({ key: crypto.randomUUID(), file, preview: URL.createObjectURL(file), op: crypto.randomUUID(), failed: false });
    }
    const room = Math.max(0, free);
    if (valid.length > room) {
      valid.slice(room).forEach((p) => URL.revokeObjectURL(p.preview));
      setError(`Máximo ${MAX_PRODUCT_IMAGES} fotos por producto: se agregarán solo ${room}.`);
    }
    const take = valid.slice(0, room);
    if (take.length === 0) return;
    const next = [...pending, ...take];
    setPending(next);
    void upload(next);
  }

  /** Sube en orden las pendientes; las que fallan quedan marcadas para reintentar con el mismo idOperacion. */
  async function upload(list: Pending[]) {
    setBusy(true);
    let ok = 0;
    let lastError: unknown = null;
    for (const p of list) {
      try {
        await addProductImage(productId, p.file, p.op);
        ok += 1;
        URL.revokeObjectURL(p.preview);
        setPending((cur) => cur.filter((x) => x.key !== p.key));
      } catch (e) {
        lastError = e;
        setPending((cur) => cur.map((x) => (x.key === p.key ? { ...x, failed: true } : x)));
      }
    }
    await onChanged().catch(() => undefined);
    setBusy(false);
    if (lastError) setError(`${errorText(lastError, 'No pudimos subir una foto.')} Las fotos marcadas NO están guardadas: pulsa «Reintentar».`);
    else if (ok > 0) toast.success(ok === 1 ? 'Foto agregada.' : `${ok} fotos agregadas.`);
  }

  function discard(key: string) {
    setPending((cur) => {
      const p = cur.find((x) => x.key === key);
      if (p) URL.revokeObjectURL(p.preview);
      return cur.filter((x) => x.key !== key);
    });
  }

  async function run(action: () => Promise<unknown>, fallback: string) {
    setBusy(true);
    setError(null);
    try {
      await action();
    } catch (e) {
      setError(errorText(e, fallback));
    } finally {
      await onChanged().catch(() => undefined);
      setBusy(false);
    }
  }

  const ids = images.map((i) => i.id);
  const reorder = (next: string[]) => run(() => reorderProductImages(productId, next), 'No pudimos cambiar el orden.');
  const makeMain = (id: string) => reorder([id, ...ids.filter((x) => x !== id)]);
  const move = (i: number, dir: -1 | 1) => {
    const next = [...ids];
    const j = i + dir;
    if (j < 0 || j >= next.length) return;
    [next[i], next[j]] = [next[j]!, next[i]!];
    void reorder(next);
  };
  const remove = async (img: ProductImage) => {
    const ok = await confirmDialog({ title: '¿Quitar esta foto?', message: 'Deja de verse en la tienda. Puedes volver a subirla después.', confirmLabel: 'Quitar foto', tone: 'danger' });
    if (!ok) return;
    void run(() => removeProductImage(productId, img.id), 'No pudimos quitar la foto.');
  };

  return (
    <div className={styles.root}>
      <div className={styles.head}>
        <span className={styles.title}>Fotos ({images.length}/{MAX_PRODUCT_IMAGES})</span>
        <span className={styles.hint}>La primera es la principal: la que se ve en la tienda y el carrito.</span>
      </div>

      {images.length === 0 && pending.length === 0 ? (
        <p className={styles.hint}>Este producto aún no tiene fotos.</p>
      ) : (
        <ul className={styles.grid}>
          {images.map((img, i) => (
            <li key={img.id} className={cx(styles.item, i === 0 && styles.main)}>
              <div className={styles.thumb}>
                <Photo src={img.url} alt={`${name} · foto ${i + 1}`} />
                {i === 0 && <span className={styles.badge}>Principal</span>}
              </div>
              <div className={styles.actions}>
                <Button variant="secondary" aria-label="Mover a la izquierda" disabled={busy || i === 0} onClick={() => move(i, -1)}>
                  <IconChevronLeft size={14} />
                </Button>
                <Button variant="secondary" aria-label="Mover a la derecha" disabled={busy || i === images.length - 1} onClick={() => move(i, 1)}>
                  <IconChevronRight size={14} />
                </Button>
              </div>
              {i > 0 && (
                <div className={styles.textActions}>
                  <Button variant="text" disabled={busy} onClick={() => void makeMain(img.id)}>
                    Hacer principal
                  </Button>
                  <Button variant="text" disabled={busy} onClick={() => remove(img)}>
                    Quitar
                  </Button>
                </div>
              )}
            </li>
          ))}
          {pending.map((p) => (
            <li key={p.key} className={cx(styles.item, styles.pendingItem)}>
              <div className={styles.thumb}>
                <img src={p.preview} alt="" />
                <span className={cx(styles.badge, p.failed && styles.badgeError)}>{p.failed ? 'No guardada' : 'Subiendo…'}</span>
              </div>
              {p.failed && !busy && (
                <div className={styles.textActions}>
                  <Button variant="text" onClick={() => void upload([p])}>
                    Reintentar
                  </Button>
                  <Button variant="text" onClick={() => discard(p.key)}>
                    Descartar
                  </Button>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}

      {images.length === 1 && <p className={styles.hint}>La única foto no se puede quitar; súbele otra para cambiarla.</p>}
      {images.length > 1 && <p className={styles.hint}>Para quitar la principal, primero elige otra con «Hacer principal».</p>}

      {error && <FormAlert inline>{error}</FormAlert>}

      {free > 0 ? (
        <UploadDrop
          title={busy ? 'Guardando…' : 'Agregar fotos'}
          hint={`JPG, PNG o WebP · hasta 5 MB cada una · puedes elegir varias (quedan ${free})`}
          accept={IMAGE_ACCEPT}
          multiple
          onFiles={(files) => !busy && pick(files)}
        />
      ) : (
        <p className={styles.hint}>Llegaste al máximo de {MAX_PRODUCT_IMAGES} fotos. Quita una para agregar otra.</p>
      )}
    </div>
  );
}
