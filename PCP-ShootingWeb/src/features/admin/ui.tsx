import { useEffect, useRef, useState, type ReactNode } from 'react';
import { IconClose, IconUpload } from '@/components/icons/icons';
import { cx } from '@/lib/format';
import styles from './ui.module.css';

/** Contenido de una pantalla del panel (bajo AdminPageHeader). */
export function AdminBody({ children, className }: { children: ReactNode; className?: string }) {
  return <div className={cx(styles.body, className)}>{children}</div>;
}

/**
 * Lista + editor lateral (Productos, Pedidos, Eventos, Contenido…).
 * Escritorio: dos columnas con el editor fijo. Tableta/celular: el editor va debajo.
 */
export function Split({ main, aside, asideWidth = 360 }: { main: ReactNode; aside: ReactNode; asideWidth?: number }) {
  return (
    <div className={styles.split} style={{ ['--aside-w' as string]: `${asideWidth}px` }}>
      <div className={styles.splitMain}>{main}</div>
      <div className={styles.splitAside}>{aside}</div>
    </div>
  );
}

/** Tarjeta de edición con borde superior rojo ("Editar producto", "Reserva seleccionada"). */
export function Panel({ title, children, id, actions }: { title: string; children: ReactNode; id?: string; actions?: ReactNode }) {
  return (
    <section id={id} className={styles.panel} aria-labelledby={id ? `${id}-t` : undefined}>
      <div className={styles.panelHead}>
        <h2 id={id ? `${id}-t` : undefined} className={styles.panelTitle}>
          {title}
        </h2>
        {actions}
      </div>
      {children}
    </section>
  );
}

/** Tarjeta blanca de sección con título y acción opcional. */
export function Section({ title, actions, children, className }: { title?: string; actions?: ReactNode; children: ReactNode; className?: string }) {
  return (
    <section className={cx(styles.section, className)}>
      {(title || actions) && (
        <div className={styles.sectionHead}>
          {title && <h2 className={styles.sectionTitle}>{title}</h2>}
          {actions}
        </div>
      )}
      {children}
    </section>
  );
}

/** Pestañas segmentadas ("Tienda de ropa (7) | Catálogo de armas (3)"). */
export function SegmentedTabs<T extends string>({
  value,
  onChange,
  options,
  label,
}: {
  value: T;
  onChange: (v: T) => void;
  options: { value: T; label: string }[];
  label: string;
}) {
  return (
    <div role="tablist" aria-label={label} className={styles.tabs}>
      {options.map((o) => (
        <button
          key={o.value}
          type="button"
          role="tab"
          aria-selected={value === o.value}
          className={cx(styles.tab, value === o.value && styles.tabActive)}
          onClick={() => onChange(o.value)}
        >
          {o.label}
        </button>
      ))}
    </div>
  );
}

export function ProgressBar({ value, max, label }: { value: number; max: number; label: string }) {
  const pct = max > 0 ? Math.min(100, Math.round((value / max) * 100)) : 0;
  return (
    <div className={styles.progress} role="progressbar" aria-label={label} aria-valuemin={0} aria-valuemax={max} aria-valuenow={value}>
      <span style={{ width: `${pct}%` }} />
    </div>
  );
}

/** Zona para subir archivos (en demo solo muestra el nombre; con Supabase sube a Storage). */
export function UploadDrop({
  title,
  hint = 'Arrastra aquí o haz clic · JPG o PNG',
  accept = 'image/png,image/jpeg',
  multiple,
  onFiles,
}: {
  title: string;
  hint?: string;
  accept?: string;
  multiple?: boolean;
  onFiles?: (files: File[]) => void;
}) {
  const [over, setOver] = useState(false);
  /** Acepta solo los tipos de `accept` (al arrastrar el navegador no filtra). */
  const allowed = (f: File) => accept.split(',').some((t) => t.trim() === f.type || (t.trim().endsWith('/*') && f.type.startsWith(t.trim().slice(0, -1))));
  const emit = (list: FileList | null) => {
    const files = Array.from(list ?? []).filter(allowed);
    if (files.length) onFiles?.(multiple ? files : files.slice(0, 1));
  };
  return (
    <label
      className={cx(styles.drop, over && styles.dropOver)}
      onDragOver={(e) => {
        e.preventDefault();
        setOver(true);
      }}
      onDragLeave={() => setOver(false)}
      onDrop={(e) => {
        e.preventDefault();
        setOver(false);
        emit(e.dataTransfer.files);
      }}
    >
      <input
        type="file"
        accept={accept}
        multiple={multiple}
        className="visually-hidden"
        onChange={(e) => {
          emit(e.target.files);
          // Permite volver a elegir el mismo archivo (p. ej. para reintentar).
          e.target.value = '';
        }}
      />
      <IconUpload size={24} className={styles.dropIcon} />
      <strong>{title}</strong>
      <span>{hint}</span>
    </label>
  );
}

/** Aviso de que el panel usa datos de demostración. */
export function DemoNote({ children }: { children: ReactNode }) {
  return <p className={styles.demo}>{children}</p>;
}

/**
 * Acciones con íconos dentro de una fila de tabla (la fila completa ya abre la ficha/editor).
 * Cada acción tiene nombre accesible y tooltip; el clic no se propaga a la fila.
 */
export function RowActions({ children }: { children: ReactNode }) {
  return (
    <span className={styles.rowActions} onClick={(e) => e.stopPropagation()}>
      {children}
    </span>
  );
}

type IconActionProps = {
  label: string;
  icon: ReactNode;
  /** Enlace (tel:, WhatsApp, página pública…). Sin `href` es un botón. */
  href?: string;
  external?: boolean;
  onClick?: () => void;
  tone?: 'default' | 'whatsapp' | 'primary' | 'danger';
};

export function IconAction({ label, icon, href, external, onClick, tone = 'default' }: IconActionProps) {
  const cls = cx(styles.iconAction, tone === 'whatsapp' && styles.iconWhatsapp, tone === 'primary' && styles.iconPrimary, tone === 'danger' && styles.iconDanger);
  if (href)
    return (
      <a href={href} className={cls} aria-label={label} title={label} {...(external ? { target: '_blank', rel: 'noreferrer' } : {})}>
        {icon}
      </a>
    );
  return (
    <button type="button" className={cls} aria-label={label} title={label} onClick={onClick}>
      {icon}
    </button>
  );
}

/**
 * Panel lateral para VER o EDITAR un elemento de una lista (Productos, Clientes…).
 * La lista ocupa todo el ancho y el panel solo aparece al pulsar Ver/Editar/Nuevo.
 * Computadora/tableta: se desliza desde la derecha sobre la lista. Celular: pantalla completa.
 * <dialog> nativo: foco atrapado, Esc o clic fuera = `onClose` (que puede pedir confirmación si hay cambios).
 */
export function AdminDrawer({
  open,
  title,
  eyebrow,
  onClose,
  children,
  footer,
  headerActions,
  resetKey,
}: {
  open: boolean;
  title: string;
  /** Texto pequeño sobre el título («Ver producto», «Editar producto»). */
  eyebrow?: string;
  onClose: () => void;
  children: ReactNode;
  /** Botones fijos abajo (Guardar, Editar…). */
  footer?: ReactNode;
  /** Íconos junto a cerrar (ver en tienda, borrar…). */
  headerActions?: ReactNode;
  /** Al cambiar (otro elemento, ver ↔ editar) el contenido vuelve arriba. */
  resetKey?: string;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const d = ref.current;
    if (!d) return;
    if (open && !d.open) d.showModal();
    if (!open && d.open) d.close();
  }, [open]);
  // Al cambiar de elemento, el contenido vuelve arriba.
  const bodyRef = useRef<HTMLDivElement>(null);
  useEffect(() => {
    bodyRef.current?.scrollTo({ top: 0 });
  }, [open, resetKey]);

  return (
    <dialog
      ref={ref}
      className={styles.drawer}
      aria-labelledby="drawer-title"
      onCancel={(e) => {
        e.preventDefault();
        onClose();
      }}
      onClick={(e) => {
        if (e.target === e.currentTarget) onClose();
      }}
    >
      {open && (
        <div className={styles.drawerInner}>
          <header className={styles.drawerHead}>
            <div className={styles.drawerTitles}>
              {eyebrow && <span className={styles.drawerEyebrow}>{eyebrow}</span>}
              {/* El foco inicial va al título (no a un botón), para no marcar una acción como seleccionada. */}
              <h2 id="drawer-title" className={styles.drawerTitle} tabIndex={-1} autoFocus>
                {title}
              </h2>
            </div>
            <div className={styles.drawerHeadActions}>
              {headerActions}
              <button type="button" className={styles.drawerClose} aria-label="Cerrar" title="Cerrar" onClick={onClose}>
                <IconClose size={20} />
              </button>
            </div>
          </header>
          <div ref={bodyRef} className={styles.drawerBody}>
            {children}
          </div>
          {footer && <footer className={styles.drawerFoot}>{footer}</footer>}
        </div>
      )}
    </dialog>
  );
}
