/**
 * Confirmación modal del sitio y el panel (reemplaza `window.confirm`).
 * Uso: `if (!(await confirmDialog({ title: '¿Borrar «X»?', message: '…', confirmLabel: 'Borrar', tone: 'danger' }))) return;`
 * El diálogo vive en `<ConfirmHost />` (montado en main.tsx).
 */
export type ConfirmOptions = {
  title: string;
  message?: string;
  confirmLabel?: string;
  cancelLabel?: string;
  /** danger = botón rojo y ícono de alerta (borrar, descartar cambios). */
  tone?: 'danger' | 'default';
};

export type ConfirmRequest = ConfirmOptions & { id: number; resolve: (ok: boolean) => void };

let current: ConfirmRequest | null = null;
let nextId = 1;
const listeners = new Set<(r: ConfirmRequest | null) => void>();

export function subscribeConfirm(fn: (r: ConfirmRequest | null) => void) {
  listeners.add(fn);
  fn(current);
  return () => {
    listeners.delete(fn);
  };
}

function emit() {
  for (const l of listeners) l(current);
}

export function confirmDialog(options: ConfirmOptions): Promise<boolean> {
  // Si no hay diálogo montado (pruebas), se usa el del navegador.
  if (listeners.size === 0) return Promise.resolve(window.confirm([options.title, options.message].filter(Boolean).join('\n\n')));
  // Uno a la vez: si había otro abierto, se cancela.
  current?.resolve(false);
  return new Promise((resolve) => {
    current = {
      ...options,
      id: nextId++,
      resolve: (ok) => {
        current = null;
        emit();
        resolve(ok);
      },
    };
    emit();
  });
}
