import { lazy, Suspense, type ComponentProps } from 'react';
import styles from './RichTextEditor.module.css';

/*
 * Editor con formato (TipTap ≈ 200 KB): se descarga solo cuando aparece un formulario que lo usa,
 * no al abrir la lista del panel ni en el sitio público.
 */
const Impl = lazy(() => import('./RichTextEditorImpl').then((m) => ({ default: m.RichTextEditor })));

export function RichTextEditor(props: ComponentProps<typeof Impl>) {
  return (
    <Suspense
      fallback={
        <div className={styles.field} aria-busy="true">
          <span className={styles.label}>{props.label}</span>
          <div className={styles.box} style={{ minHeight: (props.minHeight ?? 160) + 50 }} />
        </div>
      }
    >
      <Impl {...props} />
    </Suspense>
  );
}
