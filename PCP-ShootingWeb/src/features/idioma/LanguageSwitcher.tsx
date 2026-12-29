import { useEffect, useRef, useState } from 'react';
import { useLocation } from 'react-router';
import { cx } from '@/lib/format';
import { LANG_LABEL, NO_TRANSLATE_PATH, currentLang, loadTranslator, onLangChange, setLang, type Lang } from './translate';
import styles from './LanguageSwitcher.module.css';

/** Banderas en SVG (los emojis de bandera no se ven en Windows). */
function Flag({ lang }: { lang: Lang }) {
  if (lang === 'es')
    return (
      <svg viewBox="0 0 30 20" className={styles.flag} aria-hidden="true">
        <rect width="10" height="20" fill="#006847" />
        <rect x="10" width="10" height="20" fill="#fff" />
        <rect x="20" width="10" height="20" fill="#ce1126" />
        <circle cx="15" cy="10" r="2.6" fill="#8c6a2e" />
      </svg>
    );
  return (
    <svg viewBox="0 0 30 20" className={styles.flag} aria-hidden="true">
      <rect width="30" height="20" fill="#b22234" />
      {[1, 3, 5, 7, 9, 11].map((i) => (
        <rect key={i} y={(i * 20) / 13} width="30" height={20 / 13} fill="#fff" />
      ))}
      <rect width="13" height={(7 * 20) / 13} fill="#3c3b6e" />
    </svg>
  );
}

/**
 * Botón flotante de idioma (abajo a la izquierda), como el del sitio anterior. Español = original; English = Google
 * Translate. En celular se oculta en pantallas con barra fija propia (reservar, carrito, alimentos): `compactHidden`.
 */
export function LanguageSwitcher({ compactHidden = false }: { compactHidden?: boolean }) {
  const { pathname } = useLocation();
  const [lang, setLangState] = useState<Lang>(currentLang);
  useEffect(() => onLangChange(setLangState), []);
  const [open, setOpen] = useState(false);
  const box = useRef<HTMLDivElement>(null);
  const blocked = NO_TRANSLATE_PATH.test(pathname);

  // Solo se carga Google cuando el visitante eligió inglés (y nunca en las páginas de pago).
  useEffect(() => {
    if (lang === 'en' && !blocked) loadTranslator();
  }, [lang, blocked]);

  useEffect(() => {
    if (!open) return;
    const close = (e: MouseEvent | KeyboardEvent) => {
      if (e instanceof KeyboardEvent ? e.key === 'Escape' : !box.current?.contains(e.target as Node)) setOpen(false);
    };
    document.addEventListener('mousedown', close);
    document.addEventListener('keydown', close);
    return () => {
      document.removeEventListener('mousedown', close);
      document.removeEventListener('keydown', close);
    };
  }, [open]);

  if (blocked) return null;

  return (
    <div ref={box} className={cx(styles.switcher, compactHidden && styles.compactHidden, 'notranslate')} translate="no">
      {open && (
        <ul className={styles.menu} aria-label="Idioma / Language">
          {(['es', 'en'] as const).map((l) => (
            <li key={l}>
              <button
                type="button"
                lang={l}
                className={cx(styles.option, l === lang && styles.optionOn)}
                aria-current={l === lang ? 'true' : undefined}
                onClick={() => {
                  setOpen(false);
                  if (l !== lang) void setLang(l);
                }}
              >
                <Flag lang={l} /> {LANG_LABEL[l]}
              </button>
            </li>
          ))}
        </ul>
      )}
      <button
        type="button"
        className={styles.toggle}
        aria-expanded={open}
        aria-label={`Idioma: ${LANG_LABEL[lang]}. Cambiar idioma / Change language`}
        onClick={() => setOpen((v) => !v)}
      >
        <Flag lang={lang} />
        <span className={styles.code}>{lang.toUpperCase()}</span>
        <svg viewBox="0 0 24 24" width="14" height="14" className={cx(styles.chevron, open && styles.chevronOpen)} aria-hidden="true">
          <path d="m6 15 6-6 6 6" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round" />
        </svg>
      </button>
    </div>
  );
}
