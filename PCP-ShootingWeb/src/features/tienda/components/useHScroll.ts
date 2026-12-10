import { useCallback, useEffect, useRef, useState } from 'react';

/**
 * Fila con desplazamiento horizontal y flechas ‹ › (carruseles y círculos de categorías).
 * Las flechas se desactivan en los extremos; el dedo / trackpad siguen funcionando igual.
 */
export function useHScroll<T extends HTMLElement>() {
  const ref = useRef<T>(null);
  const [state, setState] = useState({ prev: false, next: false });

  const update = useCallback(() => {
    const el = ref.current;
    if (!el) return;
    const max = el.scrollWidth - el.clientWidth;
    setState({ prev: el.scrollLeft > 4, next: el.scrollLeft < max - 4 });
  }, []);

  useEffect(() => {
    const el = ref.current;
    if (!el) return;
    update();
    el.addEventListener('scroll', update, { passive: true });
    const ro = new ResizeObserver(update);
    ro.observe(el);
    return () => {
      el.removeEventListener('scroll', update);
      ro.disconnect();
    };
  }, [update]);

  /** Avanza o retrocede casi una «pantalla» de la fila. */
  const scroll = useCallback((dir: 1 | -1) => {
    const el = ref.current;
    if (!el) return;
    const reduce = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
    el.scrollBy({ left: dir * el.clientWidth * 0.9, behavior: reduce ? 'auto' : 'smooth' });
  }, []);

  return { ref, canPrev: state.prev, canNext: state.next, scroll, update };
}
