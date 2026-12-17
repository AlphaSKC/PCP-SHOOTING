import { useParams } from 'react-router';
import { ButtonLink, PageHero } from '@/components/ui';
import { listMyPendingWaivers } from '@/features/responsivas/api';
import { MyReservationWaivers } from '@/features/responsivas/MyReservationWaivers';
import { shortDay } from '@/features/reservas/format';
import { useAsync } from '@/features/reservas/useAsync';
import styles from './ResponsivaPage.module.css';

/**
 * Firma de responsivas de una reserva (R06.3) para CUALQUIER participante adulto o tutor, no solo para quien la compró:
 * la página de la reserva (`/reservar/confirmacion/:id`) solo la abre el comprador; esta usa únicamente la API de responsivas.
 */
export default function ResponsivaPage() {
  const { id = '' } = useParams();
  const pending = useAsync(listMyPendingWaivers, []);
  const info = pending.data?.find((p) => p.reservationId === id);

  return (
    <>
      <title>Carta responsiva · PCP Shooting</title>
      <PageHero compact eyebrow="Carta responsiva" title={info?.packageName ?? 'Tu reserva'} lead={info ? `${shortDay(info.date)} · ${info.time}` : undefined} />
      <div className={`container ${styles.main}`}>
        <MyReservationWaivers reservationId={id} />
        <ButtonLink to="/perfil#carta" variant="secondary">
          Volver a mi perfil
        </ButtonLink>
      </div>
    </>
  );
}
