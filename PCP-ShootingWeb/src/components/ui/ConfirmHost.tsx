import { useEffect, useRef, useState } from 'react';
import { subscribeConfirm, type ConfirmRequest } from '@/lib/confirm';
import { cx } from '@/lib/format';
import { Button } from './Button';
import styles from './ConfirmHost.module.css';

/** Diálogo de confirmación global (ver `confirmDialog` en lib/confirm.ts). Usa <dialog> nativo: foco atrapado y Esc = cancelar. */
export function ConfirmHost() {
  const [req, setReq] = useState<ConfirmRequest | null>(null);
  const ref = useRef<HTMLDialogElement>(null);

  useEffect(() => subscribeConfirm(setReq), []);

  useEffect(() => {
    const d = ref.current;
    if (!d) return;
    if (req && !d.open) d.showModal();
    if (!req && d.open) d.close();
  }, [req]);

  const danger = req?.tone === 'danger';
  return (
    <dialog
      ref={ref}
      className={styles.dialog}
      aria-labelledby="confirm-title"
      aria-describedby={req?.message ? 'confirm-text' : undefined}
      onCancel={(e) => {
        e.preventDefault();
        req?.resolve(false);
      }}
      onClick={(e) => {
        // Clic en el fondo = cancelar.
        if (e.target === e.currentTarget) req?.resolve(false);
      }}
    >
      {req && (
        <div className={styles.body}>
          <span className={cx(styles.icon, danger && styles.iconDanger)} aria-hidden="true">
            !
          </span>
          <h2 id="confirm-title" className={styles.title}>
            {req.title}
          </h2>
          {req.message && (
            <p id="confirm-text" className={styles.text}>
              {req.message}
            </p>
          )}
          <div className={styles.actions}>
            <Button variant="secondary" onClick={() => req.resolve(false)} autoFocus={danger}>
              {req.cancelLabel ?? 'Cancelar'}
            </Button>
            <Button variant={danger ? 'primary' : 'dark'} onClick={() => req.resolve(true)} autoFocus={!danger}>
              {req.confirmLabel ?? 'Aceptar'}
            </Button>
          </div>
        </div>
      )}
    </dialog>
  );
}
