import { useEffect, useState, type RefObject } from 'react';
import { tr, useLang } from '@/features/idioma/useLang';
import styles from './ScrollHint.module.css';

/**
 * Aviso flotante con flecha hacia abajo (petición del cliente, 28 dic): cuando lo que sigue (p. ej. el mapa de
 * líneas) queda debajo de la pantalla, invita a deslizar. Se oculta en cuanto ese bloque se ve; al tocarlo baja hasta él.
 * En celular se coloca arriba de la barra fija del asistente.
 */
export function ScrollHint({ target, label, active, onSeen }: { target: RefObject<HTMLElement | null>; label: string; active: boolean; onSeen?: () => void }) {
  const [below, setBelow] = useState(false);
  const lang = useLang();

  useEffect(() => {
    const el = target.current;
    if (!active || !el) return setBelow(false);
    // El margen inferior descuenta la barra fija del asistente en celular.
    const io = new IntersectionObserver(
      ([entry]) => {
        setBelow(!entry.isIntersecting && entry.boundingClientRect.top > 0);
        if (entry.isIntersecting) onSeen?.();
      },
      { rootMargin: '0px 0px -140px 0px', threshold: 0 },
    );
    io.observe(el);
    return () => io.disconnect();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [active, target]);

  if (!active || !below) return null;

  const go = () => {
    const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    target.current?.scrollIntoView({ behavior: reduce ? 'auto' : 'smooth', block: 'center' });
  };

  return (
    <button type="button" className={`${styles.hint} notranslate`} translate="no" onClick={go}>
      {tr(label, lang)}
      <svg className={styles.arrow} width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
        <path d="M12 5v14M6 13l6 6 6-6" />
      </svg>
    </button>
  );
}
