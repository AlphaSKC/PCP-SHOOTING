import logoWhite from '@/assets/logo-pcp-blanco.png';
import { IconTarget } from '@/components/icons/icons';
import { cx } from '@/lib/format';
import styles from './LoyaltyCard.module.css';

const rewardText = (reward: string) => reward.trim() || 'Recompensa por definir';

type Props = {
  required: number;
  stamps: number;
  reward: string;
  pendingRewards?: number;
  /** Premios ya habilitados por una visita QR posterior (se entregan en recepción). */
  redeemable?: number;
  /** Nombre del titular (perfil y ficha del cliente). */
  holder?: string;
  /** Tarjeta apagada por el club: se ve atenuada. */
  inactive?: boolean;
  /** Etiqueta sobre la tarjeta («Vista previa»). */
  badge?: string;
  /** F32.3.4: «paquetes» = tarjeta por paquetes pagados (al juntar los sellos se gana el premio). Por defecto, visitas con QR. */
  unit?: 'visitas' | 'paquetes';
  /** Texto de estado propio (sustituye al calculado). */
  statusText?: string;
};

function IconGift({ size = 22 }: { size?: number }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <rect x="3" y="8" width="18" height="4" rx="1" />
      <path d="M5 12v8a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1v-8M12 8v13" />
      <path d="M12 8S10.5 3.5 8 4.2C6 4.8 7 8 9 8M12 8s1.5-4.5 4-3.8c2 .6 1 3.8-1 3.8" />
    </svg>
  );
}

/**
 * F32 · Tarjeta de sellos tipo peluquería: una casilla por visita requerida y al final la del regalo.
 * Sello = visita autorizada con QR. Responsiva: casillas en 2 filas (hasta 6 por fila) que se encogen en celular.
 */
export function LoyaltyCard({ required, stamps, reward, pendingRewards = 0, redeemable = 0, holder, inactive, badge, unit = 'visitas', statusText }: Props) {
  const byPackages = unit === 'paquetes';
  const slots = required + 1;
  const cols = Math.min(6, Math.ceil(slots / 2));
  const left = Math.max(0, required - stamps);
  const status =
    redeemable > 0
      ? `${redeemable === 1 ? 'Tu recompensa está lista' : `${redeemable} recompensas están listas`}: pídela en recepción.`
      : pendingRewards > 0
        ? pendingRewards === 1
          ? 'Ganaste una recompensa: se entrega en tu próxima visita, al validar tu QR.'
          : `Ganaste ${pendingRewards} recompensas: se entregan a partir de tu próxima visita, al validar tu QR.`
        : byPackages
          ? left === 0
            ? 'Completaste la tarjeta.'
            : `Te ${left === 1 ? 'falta 1 paquete' : `faltan ${left} paquetes`} para tu premio.`
          : left === 0
            ? 'Tu próxima visita lleva recompensa.'
            : `Te ${left === 1 ? 'falta 1 visita' : `faltan ${left} visitas`} para tu recompensa.`;

  return (
    <div className={cx(styles.card, inactive && styles.inactive)} role="group" aria-label={`Tarjeta de fidelidad: ${stamps} de ${required} sellos`}>
      {badge && <span className={styles.badge}>{badge}</span>}
      <div className={styles.head}>
        <img src={logoWhite} alt="PCP Shooting" className={styles.logo} />
        <div className={styles.titles}>
          <span className={styles.eyebrow}>Tarjeta de fidelidad</span>
          <strong className={styles.count}>
            {stamps}/{required} <span>sellos</span>
          </strong>
        </div>
      </div>

      <ol className={styles.slots} style={{ ['--cols' as string]: cols }}>
        {Array.from({ length: required }, (_, i) => {
          const done = i < stamps;
          return (
            <li key={i} className={cx(styles.slot, done && styles.stamped)} aria-label={`${byPackages ? 'Paquete' : 'Visita'} ${i + 1}${done ? ', sellado' : ''}`}>
              {done ? <IconTarget size={20} /> : <span className={styles.num}>{i + 1}</span>}
            </li>
          );
        })}
        <li className={cx(styles.slot, styles.gift, (pendingRewards > 0 || left === 0) && styles.giftReady)} aria-label={byPackages ? 'Premio' : `Visita ${slots}: recompensa`}>
          <IconGift />
        </li>
      </ol>

      <div className={styles.foot}>
        <p className={styles.reward}>
          <span>{byPackages ? `Premio al juntar ${required}:` : `Recompensa en la visita ${slots}:`}</span> <strong>{rewardText(reward)}</strong>
        </p>
        {inactive ? <p className={styles.status}>{statusText ?? 'El club pausó la tarjeta: tus sellos se conservan.'}</p> : <p className={styles.status}>{statusText ?? status}</p>}
        {holder && <p className={styles.holder}>{holder}</p>}
      </div>
    </div>
  );
}
