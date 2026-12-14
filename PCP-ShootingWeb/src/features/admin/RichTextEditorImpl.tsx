import { useEffect, useId, useState, type ReactNode } from 'react';
import { EditorContent, useEditor, type Editor } from '@tiptap/react';
import StarterKit from '@tiptap/starter-kit';
import Link from '@tiptap/extension-link';
import Placeholder from '@tiptap/extension-placeholder';
import { Markdown } from 'tiptap-markdown';
import { Button } from '@/components/ui';
import { cx } from '@/lib/format';
import styles from './RichTextEditor.module.css';

/**
 * Editor de texto con formato (estilo procesador de textos) para el panel: negritas, cursivas, títulos, listas,
 * cita, enlace y línea. Se ve como quedará (sin símbolos) y GUARDA EN MARKDOWN, el formato que ya usan la API y
 * las páginas públicas (`Markdown.tsx`). Sin HTML: lo pegado se limpia.
 */
export function RichTextEditor({
  label,
  value,
  onChange,
  hint,
  placeholder,
  maxLength,
  disabled,
  minHeight = 160,
}: {
  label: string;
  value: string;
  onChange: (markdown: string) => void;
  hint?: ReactNode;
  placeholder?: string;
  maxLength?: number;
  disabled?: boolean;
  /** Alto mínimo del área de escritura (px). */
  minHeight?: number;
}) {
  const id = useId();
  const [linkOpen, setLinkOpen] = useState(false);
  const [linkUrl, setLinkUrl] = useState('');
  const [linkError, setLinkError] = useState<string | null>(null);

  const editor = useEditor({
    editable: !disabled,
    extensions: [
      // Sin tachado ni código: la página pública no los muestra (Markdown sin GFM).
      StarterKit.configure({ heading: { levels: [2, 3] }, code: false, codeBlock: false, strike: false }),
      Link.configure({ openOnClick: false, autolink: true, defaultProtocol: 'https', HTMLAttributes: { rel: 'noopener noreferrer', target: '_blank' } }),
      Placeholder.configure({ placeholder: placeholder ?? 'Escribe aquí…' }),
      Markdown.configure({ html: false, tightLists: true, bulletListMarker: '-', linkify: true, breaks: false, transformPastedText: true, transformCopiedText: false }),
    ],
    content: value || '',
    editorProps: {
      attributes: {
        class: styles.content,
        'aria-labelledby': `${id}-label`,
        ...(hint ? { 'aria-describedby': `${id}-hint` } : {}),
        role: 'textbox',
        'aria-multiline': 'true',
        style: `min-height:${minHeight}px`,
      },
    },
    onUpdate: ({ editor }) => onChange(toMarkdown(editor)),
  });

  // Si el valor cambia desde fuera (otro producto, recarga), se reemplaza el contenido.
  useEffect(() => {
    if (!editor || editor.isDestroyed) return;
    if ((value || '') !== toMarkdown(editor)) editor.commands.setContent(value || '', false);
  }, [value, editor]);

  useEffect(() => {
    editor?.setEditable(!disabled);
  }, [disabled, editor]);

  const length = (value || '').length;
  const over = maxLength != null && length > maxLength;

  function openLink() {
    if (!editor) return;
    setLinkUrl((editor.getAttributes('link').href as string | undefined) ?? 'https://');
    setLinkError(null);
    setLinkOpen(true);
  }

  function applyLink() {
    if (!editor) return;
    const url = linkUrl.trim();
    if (!url || url === 'https://') {
      editor.chain().focus().extendMarkRange('link').unsetLink().run();
      return setLinkOpen(false);
    }
    if (!/^(https?:\/\/|mailto:|tel:)/i.test(url)) return setLinkError('El enlace debe empezar con https://, mailto: o tel:');
    const chain = editor.chain().focus().extendMarkRange('link');
    // Sin texto seleccionado: se inserta la dirección como texto del enlace.
    if (editor.state.selection.empty && !editor.isActive('link')) chain.insertContent({ type: 'text', text: url, marks: [{ type: 'link', attrs: { href: url } }] }).run();
    else chain.setLink({ href: url }).run();
    setLinkOpen(false);
  }

  return (
    <div className={cx(styles.field, disabled && styles.disabled)}>
      <span id={`${id}-label`} className={styles.label}>
        {label}
      </span>
      <div className={cx(styles.box, over && styles.boxError)}>
        {editor && (
          <div className={styles.toolbar} role="toolbar" aria-label={`Formato de ${label}`}>
            <Tool editor={editor} label="Negritas (Ctrl+B)" active={editor.isActive('bold')} onClick={() => editor.chain().focus().toggleBold().run()}>
              <path d="M7 5h6a3.5 3.5 0 0 1 0 7H7zM7 12h7a3.5 3.5 0 0 1 0 7H7z" strokeWidth={2.4} />
            </Tool>
            <Tool editor={editor} label="Cursivas (Ctrl+I)" active={editor.isActive('italic')} onClick={() => editor.chain().focus().toggleItalic().run()}>
              <path d="M10 5h8M6 19h8M14 5l-4 14" />
            </Tool>
            <span className={styles.sep} aria-hidden="true" />
            <Tool editor={editor} label="Título" active={editor.isActive('heading', { level: 2 })} onClick={() => editor.chain().focus().toggleHeading({ level: 2 }).run()} text="T1" />
            <Tool editor={editor} label="Subtítulo" active={editor.isActive('heading', { level: 3 })} onClick={() => editor.chain().focus().toggleHeading({ level: 3 }).run()} text="T2" />
            <span className={styles.sep} aria-hidden="true" />
            <Tool editor={editor} label="Lista con viñetas" active={editor.isActive('bulletList')} onClick={() => editor.chain().focus().toggleBulletList().run()}>
              <path d="M10 6h10M10 12h10M10 18h10" />
              <circle cx="5" cy="6" r="1.2" fill="currentColor" />
              <circle cx="5" cy="12" r="1.2" fill="currentColor" />
              <circle cx="5" cy="18" r="1.2" fill="currentColor" />
            </Tool>
            <Tool editor={editor} label="Lista numerada" active={editor.isActive('orderedList')} onClick={() => editor.chain().focus().toggleOrderedList().run()}>
              <path d="M10 6h10M10 12h10M10 18h10M4 5l1.5-1V9M3.8 15.5c.3-.9 2.7-1 2.7.4 0 1-2.7 1.8-2.7 3.1h2.8" strokeWidth={1.6} />
            </Tool>
            <Tool editor={editor} label="Cita" active={editor.isActive('blockquote')} onClick={() => editor.chain().focus().toggleBlockquote().run()}>
              <path d="M6 17c-1.5-1-2-2.5-2-4.5C4 9 6 7 9 6.5M15 17c-1.5-1-2-2.5-2-4.5C13 9 15 7 18 6.5M4 12.5h4.5V17H4zM13 12.5h4.5V17H13z" />
            </Tool>
            <Tool editor={editor} label="Enlace" active={editor.isActive('link') || linkOpen} onClick={openLink}>
              <path d="M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1" />
            </Tool>
            <Tool editor={editor} label="Línea separadora" onClick={() => editor.chain().focus().setHorizontalRule().run()}>
              <path d="M4 12h16" strokeWidth={2.2} />
            </Tool>
            <span className={styles.sep} aria-hidden="true" />
            <Tool editor={editor} label="Quitar formato" onClick={() => editor.chain().focus().unsetAllMarks().clearNodes().run()}>
              <path d="M6 5h12M12 5l-3 14M15 13l5 5M20 13l-5 5" />
            </Tool>
            <span className={styles.push} />
            <Tool editor={editor} label="Deshacer (Ctrl+Z)" disabled={!editor.can().undo()} onClick={() => editor.chain().focus().undo().run()}>
              <path d="M9 14 4 9l5-5M4 9h10a6 6 0 0 1 0 12h-3" />
            </Tool>
            <Tool editor={editor} label="Rehacer (Ctrl+Y)" disabled={!editor.can().redo()} onClick={() => editor.chain().focus().redo().run()}>
              <path d="m15 14 5-5-5-5M20 9H10a6 6 0 0 0 0 12h3" />
            </Tool>
          </div>
        )}
        {linkOpen && (
          <div className={styles.linkBar}>
            <input
              className={styles.linkInput}
              aria-label="Dirección del enlace"
              value={linkUrl}
              autoFocus
              onChange={(e) => setLinkUrl(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === 'Enter') {
                  e.preventDefault();
                  applyLink();
                }
                if (e.key === 'Escape') {
                  e.preventDefault();
                  setLinkOpen(false);
                }
              }}
            />
            <Button onClick={applyLink}>Aplicar</Button>
            {editor?.isActive('link') && (
              <Button
                variant="secondary"
                onClick={() => {
                  editor.chain().focus().extendMarkRange('link').unsetLink().run();
                  setLinkOpen(false);
                }}
              >
                Quitar
              </Button>
            )}
            <Button variant="text" onClick={() => setLinkOpen(false)}>
              Cancelar
            </Button>
            {linkError && <p className={styles.linkError}>{linkError}</p>}
          </div>
        )}
        <EditorContent editor={editor} />
      </div>
      <div className={styles.foot}>
        {hint && (
          <span id={`${id}-hint`} className={styles.hint}>
            {hint}
          </span>
        )}
        {maxLength != null && (
          <span className={cx(styles.count, over && styles.countError)} aria-live="polite">
            {length.toLocaleString('es-MX')} / {maxLength.toLocaleString('es-MX')}
          </span>
        )}
      </div>
    </div>
  );
}

const toMarkdown = (editor: Editor): string =>
  ((editor.storage as unknown as { markdown: { getMarkdown: () => string } }).markdown.getMarkdown() ?? '').trim();

function Tool({
  label,
  active,
  disabled,
  onClick,
  children,
  text,
}: {
  editor: Editor;
  label: string;
  active?: boolean;
  disabled?: boolean;
  onClick: () => void;
  children?: ReactNode;
  text?: string;
}) {
  return (
    <button
      type="button"
      className={cx(styles.tool, active && styles.toolActive)}
      aria-label={label}
      title={label}
      aria-pressed={active}
      disabled={disabled}
      // Evita que el editor pierda la selección al pulsar el botón.
      onMouseDown={(e) => e.preventDefault()}
      onClick={onClick}
    >
      {text ? (
        <span className={styles.toolText}>{text}</span>
      ) : (
        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={1.9} strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          {children}
        </svg>
      )}
    </button>
  );
}
