import { ButtonLink } from '@/components/ui';
import { LegalPage, legalStyles as styles } from '@/features/legal/LegalPage';
import { RULES, RULES_LEGAL, RULES_SLOGAN, RULES_UPDATED, RULES_WARNING } from '@/features/reglamento/contenido';

/** /reglamento: reglamento del campo y uso seguro de rifles PCP (texto en features/reglamento/contenido.ts). */
export default function ReglamentoPage() {
  return (
    <>
      <title>Reglamento del campo · PCP Shooting</title>
      <meta name="description" content="Reglamento del campo de tiro y uso seguro de rifles PCP de PCP Shooting: acceso, seguridad, menores de edad, convivencia y cuidado del equipo." />
      <LegalPage
        eyebrow="Reglamento"
        title="Reglamento del campo"
        lead="Reglas de seguridad y convivencia para disfrutar el tiro con aire comprimido. Al reservar confirmas que las conoces."
        parts={RULES}
        updated={RULES_UPDATED}
      >
        <aside className={styles.warning} role="note">
          <strong>Atención</strong>
          <p>{RULES_WARNING}</p>
          <p className={styles.slogan}>{RULES_SLOGAN}</p>
        </aside>
        <p className={styles.legal}>{RULES_LEGAL}</p>
        <div className={styles.actions}>
          <ButtonLink to="/reservar" size="lg">Reservar línea</ButtonLink>
          <ButtonLink to="/contacto" variant="secondary" size="lg">¿Dudas? Contáctanos</ButtonLink>
        </div>
      </LegalPage>
    </>
  );
}
