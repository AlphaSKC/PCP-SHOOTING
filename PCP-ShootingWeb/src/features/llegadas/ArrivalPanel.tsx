import { useCallback, useEffect, useState } from 'react';
import { Button, FormAlert, StatusBadge } from '@/components/ui';
import { redeemReward, rewardText } from '@/features/fidelidad/api';
import { clubTime } from '@/features/reservas/reservasApi';
import { ApiError } from '@/lib/api';
import { toast } from '@/lib/toast';
import shared from '@/pages/admin/AdminShared.module.css';
import { ATTENDANCE_BADGE, afterWindow, getArrival, inWindow, markNoShow, registerArrival, type ArrivalCheck } from './api';

type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/**
 * R06 · Llegada de una reserva en el panel (Administrador y Recepción).
 * Con `qr` (escaneado) la llegada cuenta «con QR» y suma sello F32; sin él es manual (visita sin sello).
 * Cada acción conserva su idOperacion para reintentos; 409 = recargar la consulta (versión vieja o requisito pendiente).
 */
export function ArrivalPanel({ reservationId, clientId, qr, onChanged }: { reservationId: string; clientId: string; qr: string | null; onChanged: () => void }) {
  const [check, setCheck] = useState<ArrivalCheck | null>(null);
  const [state, setState] = useState<'loading' | 'ready' | 'pending' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [msg, setMsg] = useState<Msg>(null);
  const [busy, setBusy] = useState<'arrive' | 'noshow' | 'redeem' | null>(null);
  const [ops, setOps] = useState(() => ({ arrive: crypto.randomUUID(), noshow: crypto.randomUUID(), redeem: crypto.randomUUID() }));
  // Resultado de fidelidad de la llegada recién registrada (la consulta normal no lo trae).
  const [loyalty, setLoyalty] = useState<ArrivalCheck['loyalty']>(null);

  const load = useCallback(async () => {
    setState('loading');
    try {
      const c = await getArrival(reservationId);
      if (!c) return setState('pending');
      setCheck(c);
      setState('ready');
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos consultar la llegada.'));
      setState('error');
    }
  }, [reservationId]);

  useEffect(() => {
    setMsg(null);
    setLoyalty(null);
    setOps({ arrive: crypto.randomUUID(), noshow: crypto.randomUUID(), redeem: crypto.randomUUID() });
    void load();
  }, [load]);

  async function act(kind: 'arrive' | 'noshow') {
    if (!check) return;
    setBusy(kind);
    setMsg(null);
    try {
      const fresh =
        kind === 'arrive'
          ? await registerArrival(reservationId, { operationId: ops.arrive, version: check.version, qr })
          : await markNoShow(reservationId, { operationId: ops.noshow, version: check.version });
      setCheck(fresh);
      if (kind === 'arrive') setLoyalty(fresh.loyalty);
      setOps((o) => ({ ...o, [kind]: crypto.randomUUID() }));
      onChanged();
    } catch (e) {
      // 409: versión vieja, fuera de ventana, responsivas pendientes (R06.3) o faltante de inventario → recargar.
      if (e instanceof ApiError && e.status !== 0) {
        setOps((o) => ({ ...o, [kind]: crypto.randomUUID() }));
        if (e.status === 409) await load();
      }
      setMsg({ tone: 'error', text: errorText(e, kind === 'arrive' ? 'No pudimos registrar la llegada.' : 'No pudimos registrar la ausencia.') });
    } finally {
      setBusy(null);
    }
  }

  async function onRedeem() {
    setBusy('redeem');
    try {
      const { card, delivered } = await redeemReward(clientId, ops.redeem);
      setLoyalty((l) => (l ? { ...l, pendingRewards: card.pendingRewards, redeemable: card.redeemable } : l));
      setOps((o) => ({ ...o, redeem: crypto.randomUUID() }));
      toast.success(`Recompensa entregada: ${rewardText(delivered?.description ?? card.reward)}.`);
    } catch (e) {
      if (e instanceof ApiError && e.status !== 0) setOps((o) => ({ ...o, redeem: crypto.randomUUID() }));
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos registrar la entrega de la recompensa.') });
    } finally {
      setBusy(null);
    }
  }

  return (
    <div className={shared.subsection}>
      <h3 className={shared.subTitle}>Llegada</h3>
      {state === 'pending' ? (
        <p className={shared.muted}>
          <strong>Registro de llegada: pendiente.</strong> La API publicada todavía no tiene llegadas con QR (R06).
        </p>
      ) : state === 'error' ? (
        <>
          <FormAlert inline>{loadError}</FormAlert>
          <Button variant="secondary" fullWidth onClick={() => void load()}>
            Reintentar
          </Button>
        </>
      ) : !check ? (
        <p className={shared.muted}>Consultando llegada…</p>
      ) : (
        <>
          {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
          <p>
            <StatusBadge status={ATTENDANCE_BADGE[check.attendance]} />{' '}
            {check.attendance === 'Utilizada' && check.registeredUtc && (
              <span className={shared.muted}>
                {clubTime(check.registeredUtc)} · {check.withQr ? 'con QR' : 'registro manual'}
              </span>
            )}
            {check.attendance === 'NoAsistio' && check.registeredUtc && (
              <span className={shared.muted}>ausencia registrada a las {clubTime(check.registeredUtc)} · el cobro se conserva</span>
            )}
          </p>

          {loyalty && (
            <div className={shared.box}>
              <span>
                {loyalty.stampAdded
                  ? `Sello agregado: ${loyalty.stamps} de ${loyalty.required}`
                  : `Tarjeta: ${loyalty.stamps} de ${loyalty.required} · sin sello ${check.withQr ? '(ya tuvo uno hoy)' : '(registro manual)'}`}
                {loyalty.pendingRewards > 0 ? ` · ${loyalty.pendingRewards} ${loyalty.pendingRewards === 1 ? 'recompensa ganada' : 'recompensas ganadas'}` : ''}
              </span>
            </div>
          )}
          {loyalty && loyalty.redeemable > 0 && (
            <Button fullWidth loading={busy === 'redeem'} disabled={busy !== null} onClick={() => void onRedeem()}>
              Recompensa entregada · {rewardText(loyalty.reward)}
            </Button>
          )}

          {check.attendance === 'Pendiente' && (
            <>
              <ul className={shared.list}>
                <li className={shared.muted}>
                  Ventana de llegada: {clubTime(check.fromUtc)} a {clubTime(check.untilUtc)}
                  {inWindow(check) ? ' · ahora' : afterWindow(check) ? ' · ya pasó' : ''}
                </li>
                <li className={shared.muted}>Pago: {check.paid ? 'confirmado' : 'sin confirmar'}</li>
                <li className={shared.muted}>Cartas responsivas: {check.waiversComplete ? 'completas' : 'pendientes'}</li>
              </ul>
              {check.block && <FormAlert inline>{check.block}</FormAlert>}
              <p className={shared.muted}>
                {qr
                  ? 'Reserva leída con QR: la llegada suma un sello a la tarjeta de fidelidad del cliente.'
                  : 'Registro manual: cuenta como visita, pero no suma sello. Para el sello, escanea el QR del cliente.'}
              </p>
              <Button fullWidth size="lg" loading={busy === 'arrive'} disabled={busy !== null || !check.paid || !!check.block} onClick={() => void act('arrive')}>
                Registrar llegada{qr ? ' (QR)' : ''}
              </Button>
              {check.paid && afterWindow(check) && (
                <Button variant="secondary" fullWidth loading={busy === 'noshow'} disabled={busy !== null} onClick={() => void act('noshow')}>
                  No asistió
                </Button>
              )}
              {!check.paid && <p className={shared.muted}>Solo las reservas pagadas pueden registrar llegada o ausencia.</p>}
            </>
          )}
        </>
      )}
    </div>
  );
}
