import { useEffect, useState } from 'react';

/**
 * Paginación en el cliente para listas cortas (perfil, tarjetas): devuelve la página visible y los datos para `<Pagination>`.
 * Si la lista cambia y la página ya no existe, regresa a la última válida.
 */
export function usePaged<T>(items: T[], size: number) {
  const [page, setPage] = useState(1);
  const totalPages = Math.max(1, Math.ceil(items.length / size));
  useEffect(() => {
    if (page > totalPages) setPage(totalPages);
  }, [page, totalPages]);
  const current = Math.min(page, totalPages);
  return {
    rows: items.slice((current - 1) * size, current * size),
    page: current,
    totalPages,
    setPage,
    /** «3 de 12» para mostrar junto a la paginación. */
    range: items.length ? `${(current - 1) * size + 1}–${Math.min(current * size, items.length)} de ${items.length}` : '',
  };
}
