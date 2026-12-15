import { useState } from 'react';
import { Button, FormAlert } from '@/components/ui';
import { ApiError } from '@/lib/api';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { deleteProduct } from './productosApi';

/**
 * Borrar un producto (F22) con confirmación. La API solo borra productos SIN historial (pedidos, movimientos de
 * inventario, paquetes); si lo tiene responde 409 con el motivo y se sugiere ocultarlo.
 * Devuelve `true` si se borró (o ya no existía), `false` si se canceló, o el texto del error.
 */
export async function deleteProductFlow(id: string, name: string, hideHint = 'ocúltalo con el interruptor de visibilidad'): Promise<true | false | string> {
  const ok = await confirmDialog({
    title: `¿Borrar «${name}»?`,
    message: 'Solo se puede si nunca se vendió ni tuvo movimientos de inventario. Esta acción no se puede deshacer.',
    confirmLabel: 'Sí, borrar',
    tone: 'danger',
  });
  if (!ok) return false;
  try {
    await deleteProduct(id);
    return true;
  } catch (e) {
    if (e instanceof ApiError && e.missingRoute) return 'Borrar productos todavía no está disponible en el servidor (pendiente de backend, F22). Mientras tanto, ' + hideHint + '.';
    // Ya lo borró otra persona: se recarga la lista.
    if (e instanceof ApiError && e.status === 404) return true;
    if (e instanceof ApiError && e.status === 409) {
      const reason = e.message || 'No se puede borrar porque ya tiene historial (ventas, inventario o paquetes).';
      return `${reason.replace(/\.?$/, '.')} Para que no se vea, ${hideHint}.`;
    }
    return e instanceof ApiError ? e.message : 'No pudimos borrar el producto.';
  }
}

/** Botón «Eliminar producto» dentro de un editor (Alimentos, Armas). */
export function DeleteProductButton({ id, name, onDeleted, hideHint = 'ocúltalo con el interruptor de visibilidad' }: { id: string; name: string; onDeleted: () => void; hideHint?: string }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function onDelete() {
    setBusy(true);
    setError(null);
    const r = await deleteProductFlow(id, name, hideHint);
    setBusy(false);
    if (r === true) {
      toast.success(`«${name}» se borró.`);
      onDeleted();
    } else if (typeof r === 'string') setError(r);
  }

  return (
    <>
      {error && <FormAlert>{error}</FormAlert>}
      <Button variant="text" loading={busy} onClick={() => void onDelete()}>
        Eliminar producto
      </Button>
    </>
  );
}
