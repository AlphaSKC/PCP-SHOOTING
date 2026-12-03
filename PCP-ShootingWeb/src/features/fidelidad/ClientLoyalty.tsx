import { useCallback, useEffect, useState } from 'react';
import { Button, FormAlert, TextField } from '@/components/ui';
import { ApiError } from '@/lib/api';
import { toast } from '@/lib/toast';
import { ADJUST_MAX, REASON_MAX, adjustStamps, getClientLoyalty, redeemReward, rewardText, validateAdjust, type LoyaltyCard as Card } from './api';
import { LoyaltyCard } from './LoyaltyCard';
import { LoyaltyHistory } from './LoyaltyHistory';
import shared from '@/pages/admin/AdminShared.module.css';

type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/**
 * F32 · Tarjeta del cliente en su ficha del panel: sellos, «Recompensa entregada» y ajuste manual con motivo.
 * `canAdjust` = Administrador (ajustes); canjear pueden Administrador y Recepción.
 */
export function ClientLoyalty({ userId, name, canAdjust }: { userId: string; name: string; canAdjust: boolean }) {
  const [card, setCard] = useState<Card | null>(null);
  const [state, setState] = useState<'loading' | 'ready' | 'pending' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [msg, setMsg] = useState<Msg>(null);
  const [busy, setBusy] = useState<'redeem' | 'adjust' | null>(null);
  const [adjust, setAdjust] = useState({ open: false, change: '', reason: '', op: crypto.randomUUID() });
  // Un idOperacion por intento de canje: si falla por red se reintenta con el mismo.
  const [redeemOp, setRedeemOp] = useState(() => crypto.randomUUID());

  const load = useCallback(async () => {
    setState('loading');
    try {
      const fresh = await getClientLoyalty(userId);
      if (!fresh) return setState('pending');
      setCard(fresh);
      setState('ready');
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar la tarjeta del cliente.'));
      setState('error');
    }
  }, [userId]);

  useEffect(() => {
    setCard(null);
    setMsg(null);
    setAdjust({ open: false, change: '', reason: '', op: crypto.randomUUID() });
    setRedeemOp(crypto.randomUUID());
    void load();
  }, [load]);

  async function onRedeem() {
    setBusy('redeem');
    setMsg(null);
    try {
      const { card: fresh, delivered } = await redeemReward(userId, redeemOp);
      setCard(fresh);
      setRedeemOp(crypto.randomUUID());
      // El premio entregado es el que ganó (texto histórico), aunque la configuración haya cambiado.
      toast.success(`Recompensa entregada: ${rewardText(delivered?.description ?? fresh.reward)}.`);
    } catch (e) {
      // 409 = sin premio canjeable (falta la siguiente visita con QR, u otra persona ya lo entregó): el mensaje viene del servidor.
      if (e instanceof ApiError && e.status === 409) {
        setRedeemOp(crypto.randomUUID());
        await load();
      }
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos registrar la entrega de la recompensa.') });
    } finally {
      setBusy(null);
    }
  }

  async function onAdjust() {
    if (!card) return;
    const change = Number(adjust.change);
    const problem = validateAdjust(change, adjust.reason, card.stamps);
    if (problem) return setMsg({ tone: 'error', text: problem });
    setBusy('adjust');
    setMsg(null);
    try {
      setCard(await adjustStamps(userId, change, adjust.reason, adjust.op));
      setAdjust({ open: false, change: '', reason: '', op: crypto.randomUUID() });
      // Un reintento devuelve la respuesta original: se vuelve a consultar para ver el estado actual.
      const fresh = await getClientLoyalty(userId).catch(() => null);
      if (fresh) setCard(fresh);
    } catch (e) {
      if (e instanceof ApiError && e.status !== 0) setAdjust((a) => ({ ...a, op: crypto.randomUUID() }));
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos ajustar los sellos.') });
    } finally {
      setBusy(null);
    }
  }

  return (
    <div className={shared.subsection}>
      <h3 className={shared.subTitle}>Tarjeta de fidelidad</h3>
      {state === 'pending' ? (
        <p className={shared.muted}>
          <strong>Pendiente.</strong> La API todavía no publica la tarjeta de fidelidad (F32).
        </p>
      ) : state === 'error' ? (
        <>
          <FormAlert inline>{loadError}</FormAlert>
          <Button variant="secondary" fullWidth onClick={() => void load()}>
            Reintentar
          </Button>
        </>
      ) : !card ? (
        <p className={shared.muted}>Cargando tarjeta…</p>
      ) : (
        <>
          {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
          <LoyaltyCard
            required={card.required}
            stamps={card.stamps}
            reward={card.reward}
            pendingRewards={card.pendingRewards}
            redeemable={card.redeemable}
            holder={name}
            inactive={!card.active}
          />
          <p className={shared.muted}>
            {card.totalVisits} {card.totalVisits === 1 ? 'visita registrada' : 'visitas registradas'} · {card.pendingRewards}{' '}
            {card.pendingRewards === 1 ? 'recompensa ganada' : 'recompensas ganadas'} · {card.redeemable} {card.redeemable === 1 ? 'lista para entregar' : 'listas para entregar'}
          </p>
          {!card.arrivalsReady && (
            <p className={shared.muted}>
              <strong>Aún sin sellos automáticos:</strong> el registro de llegadas con QR espera las cartas responsivas (R06.3). Por ahora solo puedes ajustar sellos a mano; no anuncies la tarjeta a los clientes todavía.
            </p>
          )}
          {card.pendingRewards > 0 &&
            (card.redeemable > 0 ? (
              <Button fullWidth loading={busy === 'redeem'} disabled={busy !== null} onClick={() => void onRedeem()}>
                Recompensa entregada · {rewardText(card.reward)}
              </Button>
            ) : (
              <p className={shared.muted}>
                La recompensa se entrega en la <strong>próxima visita</strong> del cliente, al validar su QR. Los ajustes manuales no la habilitan.
              </p>
            ))}
          {canAdjust && !card.active && <p className={shared.muted}>La tarjeta está apagada en Configuración: para ajustar sellos, actívala primero.</p>}
          {canAdjust && card.active &&
            (adjust.open ? (
              <div className={shared.stack}>
                <TextField
                  label="Sellos a sumar (+) o quitar (−)"
                  type="number"
                  inputMode="numeric"
                  min={-ADJUST_MAX}
                  max={ADJUST_MAX}
                  placeholder="Ej. 3 o -1"
                  value={adjust.change}
                  onChange={(e) => setAdjust({ ...adjust, change: e.target.value })}
                />
                <TextField
                  label="Motivo"
                  maxLength={REASON_MAX}
                  placeholder="Ej. visitas anteriores al lanzamiento"
                  hint="Obligatorio. Queda registrado con tu usuario."
                  value={adjust.reason}
                  onChange={(e) => setAdjust({ ...adjust, reason: e.target.value })}
                />
                <div className={shared.grid2}>
                  <Button variant="secondary" disabled={busy !== null} onClick={() => setAdjust({ open: false, change: '', reason: '', op: crypto.randomUUID() })}>
                    Cancelar
                  </Button>
                  <Button loading={busy === 'adjust'} disabled={busy !== null} onClick={() => void onAdjust()}>
                    Guardar ajuste
                  </Button>
                </div>
              </div>
            ) : (
              <Button variant="secondary" fullWidth disabled={busy !== null} onClick={() => setAdjust({ ...adjust, open: true })}>
                Ajustar sellos
              </Button>
            ))}
          <LoyaltyHistory events={card.history} limit={8} />
        </>
      )}
    </div>
  );
}
