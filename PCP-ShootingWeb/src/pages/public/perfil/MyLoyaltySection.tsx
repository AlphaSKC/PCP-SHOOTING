import { getMyLoyalty } from '@/features/fidelidad/api';
import { LoyaltyCard } from '@/features/fidelidad/LoyaltyCard';
import { LoyaltyHistory } from '@/features/fidelidad/LoyaltyHistory';
import { useAsync } from '@/features/reservas/useAsync';
import { DATA_SOURCE } from '@/lib/api';
import { ProfileSection } from './ProfileSection';
import styles from './PerfilPage.module.css';

/**
 * «Mi tarjeta PCP» (F32): sellos por visita autorizada con QR. GET /api/fidelidad/yo.
 * Sin la ruta publicada muestra «pendiente» (sin datos de ejemplo).
 */
export function MyLoyaltySection({ holder }: { holder?: string }) {
  const api = DATA_SOURCE === 'api';
  const { data, loading, error } = useAsync(api ? getMyLoyalty : null, [api]);
  if (!api) return null;

  const card = data ?? null;
  const summary = card ? `${card.stamps}/${card.required}` : undefined;
  return (
    <ProfileSection id="fidelidad" title="Mi tarjeta PCP" summary={summary} className={styles.loyalty}>
      {loading ? (
        <p className={styles.muted}>Cargando tu tarjeta…</p>
      ) : error ? (
        <p className={styles.muted}>No pudimos cargar tu tarjeta. Recarga la página para intentar de nuevo.</p>
      ) : !card ? (
        <p className={styles.muted}>
          <strong>Tarjeta de fidelidad: pendiente.</strong> Pronto cada visita que registres con el QR de tu reserva sumará un sello y, al completar la tarjeta, te llevarás una recompensa.
        </p>
      ) : !card.active && card.stamps === 0 && card.pendingRewards === 0 ? (
        <p className={styles.muted}>La tarjeta de fidelidad no está activa por ahora.</p>
      ) : (
        <div className={styles.loyaltyBody}>
          <LoyaltyCard required={card.required} stamps={card.stamps} reward={card.reward} pendingRewards={card.pendingRewards} redeemable={card.redeemable} holder={holder} inactive={!card.active} />
          <div className={styles.loyaltyInfo}>
            <p className={styles.muted}>
              Cada visita con tu cuenta suma un sello cuando el personal valida el QR de tu reserva (máximo uno por día). Llevas <strong>{card.totalVisits}</strong>{' '}
              {card.totalVisits === 1 ? 'visita' : 'visitas'} en total. Los sellos no vencen.
            </p>
            <LoyaltyHistory events={card.history} limit={5} />
          </div>
        </div>
      )}
    </ProfileSection>
  );
}
