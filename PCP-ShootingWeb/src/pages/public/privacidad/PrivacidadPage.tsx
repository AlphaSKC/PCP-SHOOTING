import { useClub } from '@/features/contenido/ContenidoProvider';
import { LegalPage, legalStyles as styles } from '@/features/legal/LegalPage';
import { PRIVACY, PRIVACY_INTRO, PRIVACY_UPDATED } from '@/features/privacidad/contenido';

/** /privacidad: políticas de privacidad (texto en features/privacidad/contenido.ts). */
export default function PrivacidadPage() {
  const club = useClub();
  return (
    <>
      <title>Políticas de privacidad · PCP Shooting</title>
      <meta name="description" content="Políticas de privacidad de PCP Shooting: qué datos recopilamos, para qué los usamos, cookies, con quién los compartimos y cómo ejercer tus derechos." />
      <LegalPage eyebrow="Privacidad" title="Políticas de privacidad" lead={PRIVACY_INTRO} parts={PRIVACY} updated={PRIVACY_UPDATED}>
        <address className={styles.contact}>
          <strong>Canales oficiales</strong>
          <p>Correo: <a href={`mailto:${club.email}`}>{club.email}</a></p>
          <p>Teléfono y WhatsApp: <a href={club.phoneHref}>{club.phone}</a></p>
          <p>{club.address}</p>
        </address>
      </LegalPage>
    </>
  );
}
