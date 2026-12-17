import { useEffect, useRef, useState } from 'react';
import { dismissToast, subscribeToasts, type ToastItem } from '@/lib/toast';
import styles from './Toaster.module.css';

const ICON: Record<ToastItem['tone'], string> = { success: '✓', error: '!', info: 'i' };

/** Contenedor de alertas emergentes. Se monta una sola vez en `main.tsx`. */
export function Toaster() {
  const [list, setList] = useState<ToastItem[]>([]);
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => subscribeToasts(setList), []);
  // Las alertas van en la «capa superior» (popover) para verse ENCIMA de los paneles laterales y diálogos
  // (`<dialog>` modal), que de otro modo las taparían. Se vuelven a mostrar para quedar sobre el último abierto.
  const count = list.length;
  const lastId = list.at(-1)?.id;
  useEffect(() => {
    const el = ref.current;
    if (!el || typeof el.showPopover !== 'function') return;
    try {
      if (el.matches(':popover-open')) el.hidePopover();
      if (count > 0) el.showPopover();
    } catch {
      /* Navegadores sin popover: se queda como capa fija normal. */
    }
  }, [count, lastId]);
  return (
    <div ref={ref} popover="manual" className={styles.region} aria-live="polite" aria-relevant="additions">
      {list.map((t) => (
        <div key={t.id} role={t.tone === 'error' ? 'alert' : 'status'} className={`${styles.toast} ${styles[t.tone]}`}>
          <span className={styles.icon} aria-hidden="true">{ICON[t.tone]}</span>
          <p className={styles.message}>{t.message}</p>
          <button type="button" className={styles.close} aria-label="Cerrar aviso" onClick={() => dismissToast(t.id)}>
            ×
          </button>
        </div>
      ))}
    </div>
  );
}
