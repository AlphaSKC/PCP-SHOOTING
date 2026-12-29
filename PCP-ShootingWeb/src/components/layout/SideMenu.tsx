import { useEffect, useRef, useState } from 'react';
import { Link, useLocation } from 'react-router';
import logoWhite from '@/assets/logo-pcp-blanco.png';
import { sideMenu } from '@/app/navigation';
import { useClub } from '@/features/contenido/ContenidoProvider';
import { IconChevronRight, IconClose, IconUser } from '@/components/icons/icons';
import { useAuth } from '@/features/auth/AuthProvider';
import { initialsOf, isStaff, ROLE_LABEL } from '@/features/auth/types';
import { LANG_LABEL, currentLang, onLangChange, setLang } from '@/features/idioma/translate';
import styles from './SideMenu.module.css';

type Props = {
  open: boolean;
  onClose: () => void;
};

/**
 * Menú lateral (drawer) del sitio público. Usa <dialog> modal:
 * trae el foco atrapado, cierre con Escape y fondo inerte sin código extra.
 */
export function SideMenu({ open, onClose }: Props) {
  const [lang, setLangState] = useState(currentLang);
  useEffect(() => onLangChange(setLangState), []);
  const club = useClub();
  const dialogRef = useRef<HTMLDialogElement>(null);
  const closeRef = useRef<HTMLButtonElement>(null);
  const { user } = useAuth();
  const { pathname } = useLocation();
  // Acordeón: abre la sección de la página actual (si no, la primera). Solo una abierta a la vez (`name`).
  const activeGroup = Math.max(
    0,
    sideMenu.findIndex((g) => g.items.some((i) => i.to !== '/' && (pathname === i.to || pathname.startsWith(`${i.to}/`)))),
  );
  const roleText = user ? (user.role === 'cliente' ? user.membership?.plan : ROLE_LABEL[user.role]) : undefined;

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;
    if (open && !dialog.open) {
      dialog.showModal();
      closeRef.current?.focus();
    }
    if (!open && dialog.open) dialog.close();
  }, [open]);

  return (
    <dialog
      ref={dialogRef}
      className={styles.dialog}
      aria-label="Menú principal"
      onClose={onClose}
      onClick={(event) => {
        // Clic en el fondo oscuro (fuera del panel) cierra el menú.
        if (event.target === dialogRef.current) onClose();
      }}
    >
      <nav className={styles.panel} aria-label="Menú principal">
        <div className={styles.top}>
          <Link to="/" onClick={onClose} aria-label="PCP Shooting, inicio">
            <img src={logoWhite} alt="PCP Shooting" className={styles.logo} width={73} height={40} />
          </Link>
          <button ref={closeRef} type="button" className={styles.close} aria-label="Cerrar menú" onClick={onClose}>
            <IconClose size={20} />
          </button>
        </div>

        {user ? (
          <Link to="/perfil" className={styles.profile} onClick={onClose}>
            <span className={styles.avatar} aria-hidden="true">
              {initialsOf(user.name)}
            </span>
            <span className={styles.profileText}>
              <span className={styles.profileName}>Mi perfil</span>
              {roleText && (
                <span className={user.membership?.gold ? styles.profileGold : styles.profileHint}>{roleText}</span>
              )}
            </span>
          </Link>
        ) : (
          <Link to="/login" className={styles.profile} onClick={onClose}>
            <span className={styles.avatar} aria-hidden="true">
              <IconUser size={20} />
            </span>
            <span className={styles.profileText}>
              <span className={styles.profileName}>Mi cuenta</span>
              <span className={styles.profileHint}>Inicia sesión o regístrate</span>
            </span>
          </Link>
        )}
        {user && isStaff(user.role) && (
          <Link to="/admin" className={styles.adminLink} onClick={onClose}>
            Ir al panel administrativo
            <IconChevronRight size={16} />
          </Link>
        )}

        <div className={styles.list}>
          {sideMenu.map((group, gi) => (
            // `key` con la página actual: al volver a abrir el menú se abre la sección donde estás.
            <details key={`${group.heading}-${pathname}`} name="menu-secciones" className={styles.group} open={gi === activeGroup}>
              <summary className={styles.heading}>
                {group.heading}
                <IconChevronRight size={16} className={styles.groupChevron} aria-hidden="true" />
              </summary>
              <div className={styles.groupItems}>
                {group.items.map((item) => (
                  <Link key={item.label} to={item.to} className={styles.link} onClick={onClose}>
                    {item.label}
                    <IconChevronRight size={16} className={styles.chevron} />
                  </Link>
                ))}
              </div>
            </details>
          ))}
        </div>

        <div className={styles.bottom}>
          <div className={styles.ctaRow}>
            <Link to="/reservar" className={styles.primary} onClick={onClose}>
              Reservar línea de tiro
            </Link>
            {/* WhatsApp: solo su ícono y su color, como lo reconoce la gente. */}
            <a href={club.whatsappHref} className={styles.whatsapp} target="_blank" rel="noreferrer" aria-label={`WhatsApp ${club.phone}`} title={`WhatsApp · ${club.phone}`}>
              <svg viewBox="0 0 24 24" width="26" height="26" aria-hidden="true" fill="currentColor">
                <path d="M17.47 14.38c-.3-.15-1.76-.87-2.03-.97-.27-.1-.47-.15-.67.15-.2.3-.77.97-.94 1.17-.17.2-.35.22-.65.07-.3-.15-1.26-.46-2.4-1.48-.89-.79-1.49-1.77-1.66-2.07-.17-.3-.02-.46.13-.61.13-.13.3-.35.45-.52.15-.17.2-.3.3-.5.1-.2.05-.37-.02-.52-.08-.15-.67-1.62-.92-2.22-.24-.58-.49-.5-.67-.51h-.57c-.2 0-.52.07-.79.37-.27.3-1.04 1.02-1.04 2.48s1.07 2.88 1.21 3.08c.15.2 2.1 3.2 5.08 4.49.71.31 1.26.49 1.69.63.71.23 1.36.2 1.87.12.57-.09 1.76-.72 2.01-1.41.25-.7.25-1.29.17-1.41-.07-.13-.27-.2-.57-.35M12.05 21.5h-.01a9.4 9.4 0 0 1-4.79-1.31l-.34-.2-3.56.93.95-3.47-.22-.36a9.38 9.38 0 0 1-1.44-5.01c0-5.19 4.23-9.42 9.43-9.42 2.52 0 4.88.98 6.66 2.76a9.36 9.36 0 0 1 2.76 6.67c0 5.2-4.23 9.42-9.44 9.42M20.07 3.92A11.27 11.27 0 0 0 12.05.6C5.8.6.72 5.68.72 11.93c0 2 .52 3.95 1.52 5.66L.62 23.4l5.95-1.56a11.3 11.3 0 0 0 5.47 1.4h.01c6.25 0 11.33-5.08 11.33-11.33 0-3.03-1.18-5.87-3.31-8" />
              </svg>
            </a>
          </div>
          {/* Idioma (también en el botón flotante; en celular algunas pantallas lo ocultan por su barra fija). */}
          <div className={`${styles.langs} notranslate`} translate="no" role="group" aria-label="Idioma / Language">
            {(['es', 'en'] as const).map((l) => (
              <button
                key={l}
                type="button"
                lang={l}
                className={styles.lang}
                aria-pressed={lang === l}
                onClick={() => {
                  if (lang === l) return;
                  onClose();
                  void setLang(l);
                }}
              >
                {LANG_LABEL[l]}
              </button>
            ))}
          </div>
        </div>
      </nav>
    </dialog>
  );
}
