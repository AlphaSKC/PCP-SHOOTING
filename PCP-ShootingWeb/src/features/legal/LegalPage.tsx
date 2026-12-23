import type { ReactNode } from 'react';
import { PageHero } from '@/components/ui';
import { IconCheck, IconClose } from '@/components/icons/icons';
import styles from './LegalPage.module.css';

/** Sección de un documento legal (reglamento, privacidad). */
export interface LegalSection {
  id: string;
  title: string;
  /** Párrafo de entrada. */
  intro?: string;
  /** Lista principal (lo que se debe hacer, datos, fines…). */
  items?: string[];
  /** Lista de prohibiciones («No está permitido»). */
  forbidden?: string[];
  /** Frase destacada. */
  highlight?: string;
  /** Párrafo después de las listas. */
  outro?: string;
}

export interface LegalPart {
  id: string;
  eyebrow?: string;
  title: string;
  sections: LegalSection[];
}

function SectionCard({ s, n }: { s: LegalSection; n: number }) {
  return (
    <section id={s.id} className={styles.rule} aria-labelledby={`${s.id}-t`}>
      <span className={styles.num} aria-hidden="true">{String(n).padStart(2, '0')}</span>
      <div className={styles.ruleBody}>
        <h3 id={`${s.id}-t`} className={styles.ruleTitle}>{s.title}</h3>
        {s.highlight && <p className={styles.highlight}>{s.highlight}</p>}
        {s.intro && <p className={styles.intro}>{s.intro}</p>}
        {s.items && (
          <ul className={styles.list}>
            {s.items.map((t) => (
              <li key={t}><IconCheck className={styles.ok} aria-hidden="true" />{t}</li>
            ))}
          </ul>
        )}
        {s.forbidden && (
          <>
            <p className={styles.noTitle}>No está permitido:</p>
            <ul className={styles.list}>
              {s.forbidden.map((t) => (
                <li key={t}><IconClose className={styles.no} aria-hidden="true" />{t}</li>
              ))}
            </ul>
          </>
        )}
        {s.outro && <p className={styles.intro}>{s.outro}</p>}
      </div>
    </section>
  );
}

interface Props {
  eyebrow: string;
  title: string;
  lead: string;
  parts: LegalPart[];
  updated: string;
  /** Contenido después de las secciones (avisos, botones). */
  children?: ReactNode;
}

/** Página de documento legal: hero + índice fijo + secciones numeradas. Usada por /reglamento y /privacidad. */
export function LegalPage({ eyebrow, title, lead, parts, updated, children }: Props) {
  const single = parts.length === 1;
  return (
    <>
      <PageHero eyebrow={eyebrow} title={title} lead={lead} />

      <div className={`container ${styles.layout}`}>
        <nav className={styles.toc} aria-label={`Contenido: ${title}`}>
          {parts.map((p) => (
            <div key={p.id}>
              <a href={`#${p.id}`} className={styles.tocPart}>{p.title}</a>
              <ol className={styles.tocList}>
                {p.sections.map((s) => (
                  <li key={s.id}><a href={`#${s.id}`}>{s.title}</a></li>
                ))}
              </ol>
            </div>
          ))}
        </nav>

        <div className={styles.content}>
          {parts.map((p) => (
            <section key={p.id} id={p.id} className={styles.part} aria-labelledby={`${p.id}-t`}>
              {p.eyebrow && <p className={styles.eyebrow}>{p.eyebrow}</p>}
              <h2 id={`${p.id}-t`} className={single ? styles.srOnly : styles.partTitle}>{p.title}</h2>
              {p.sections.map((s, i) => <SectionCard key={s.id} s={s} n={i + 1} />)}
            </section>
          ))}
          {children}
          <p className={styles.updated}>Última actualización: {updated}</p>
        </div>
      </div>
    </>
  );
}

export { styles as legalStyles };
