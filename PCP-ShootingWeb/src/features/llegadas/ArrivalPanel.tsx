import { useCallback, useEffect, useState } from 'react';
import { Button, FormAlert, StatusBadge } from '@/components/ui';
import { clubTime } from '@/features/reservas/reservasApi';
import { ApiError } from '@/lib/api';
import shared from '@/pages/admin/AdminShared.module.css';
import { ATTENDANCE_BADGE, afterWindow, getArrival, inWindow, markNoShow, registerArrival, type ArrivalCheck } from './api';

type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/**
 * R06 · Llegada de una reserva en el panel (Administrador y Recepción).
 * Con `qr` (escaneado) la llegada cuenta «con QR»; sin él es manual. (Los sellos ahora se dan por paquete pagado, F32.3.4.)
 * Cada acción conserva su idOperacion para reintentos; 409 = recargar la consulta (versión vieja o requisito pendiente).
 */
export function ArrivalPanel({ reservationId, qr, onChanged }: { reservationId: string; qr: string | null; onChanged: () => void }) {
  const [check, setCheck] = useState<ArrivalCheck | null>(null);
  const [state, setState] = useState<'loading' | 'ready' | 'pending' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [msg, setMsg] = useState<Msg>(null);
  const [busy, setBusy] = useState<'arrive' | 'noshow' | null>(null);
  const [ops, setOps] = useState(() => ({ arrive: crypto.randomUUID(), noshow: crypto.randomUUID() }));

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
    setOps({ arrive: crypto.randomUUID(), noshow: crypto.randomUUID() });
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

          {check.attendance === 'Pendiente' && (
            <>
              <ul className={shared.list}>
                <li className={shared.muted}>
                  Ventana de llegada: {clubTime(check.fromUtc)} a {clubTime(check.untilUtc)}
                  {inWindow(check) ? ' · ahora' : afterWindow(check) ? ' · ya pasó' : ''}
                </li>
                <li className={shared.muted}>Pago: {check.paid ? 'confirmado' : 'sin confirmar'}</li>
                <li className={shared.muted}>Cartas responsivas: {check.waiversComplete ? 'completas' : 'pendientes'}</li>
                {check.ownGearComplete !== undefined && (
                  <li className={shared.muted}>Equipo propio: {check.ownGearComplete ? 'sin pendientes' : 'falta revisión aprobada'}</li>
                )}
              </ul>
              {check.block && <FormAlert inline>{check.block}</FormAlert>}
              {check.ownGearComplete === false && !check.block && (
                <FormAlert inline>Hay equipo propio declarado sin revisión aprobada: revísalo en «Equipo propio» antes de registrar la llegada.</FormAlert>
              )}
              <p className={shared.muted}>
                {qr
                  ? 'Reserva leída con QR.'
                  : 'Registro manual (sin escanear el QR). Cuenta como visita.'}
              </p>
              <Button fullWidth size="lg" loading={busy === 'arrive'} disabled={busy !== null || !check.paid || !!check.block || check.ownGearComplete === false} onClick={() => void act('arrive')}>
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
