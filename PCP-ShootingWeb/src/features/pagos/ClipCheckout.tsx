import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Button } from '@/components/ui/Button';
import { Checkbox } from '@/components/ui/Field';
import { useAuth } from '@/features/auth/AuthProvider';
import { apiGet, apiPostQuiet, ApiError } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { loadClipSdk, type ClipCard } from '@/features/clipSandbox/sdk';
import { publicKeyError, threeDsUrl, tokenId, validThreeDsMessage, checkoutDocumentAllowsClip, shouldPollPayment } from '@/features/clipSandbox/safety';
import styles from './ClipCheckout.module.css';

type Attempt = { id: string; paymentId: string | null; importe: number; estado: string; codigo: string; autenticacionUrl: string | null; aplicado: boolean; requiereRevision: boolean };
const ENVIRONMENT = __CLIP_ENVIRONMENT__;
const KEY = import.meta.env.VITE_CLIP_PUBLIC_KEY || (ENVIRONMENT === 'sandbox' ? import.meta.env.VITE_CLIP_SANDBOX_PUBLIC_KEY : '') || '';

/** `versionReserva`: versión de la reserva (`versionReserva`), de la inscripción a evento (`versionInscripcion`), de la contratación CARTAQ (`versionCartaq`) o de la orden de alimentos (`versionOrden`, F44) que confirma el importe. */
export default function ClipCheckout({ tipo, id, importe, versionReserva, onPaid }: { tipo: 'reservas' | 'pedidos' | 'inscripciones-eventos' | 'cartaq' | 'ordenes-alimentos'; id: string; importe: number; versionReserva?: string; onPaid: () => void }) {
  const { user } = useAuth();
  const [attempt, setAttempt] = useState<Attempt | null>(null);
  const [busy, setBusy] = useState(false);
  const [checked, setChecked] = useState(false);
  const [uncertain, setUncertain] = useState(false);
  const [ready, setReady] = useState(false);
  const [accepted, setAccepted] = useState(false);
  const [formVersion, setFormVersion] = useState(0);
  const [phone, setPhone] = useState((user?.phone ?? '').replace(/\D/g, '').slice(-10));
  const [needsPhone] = useState(!/^\d{10}$/.test(phone));
  const [cardError, setCardError] = useState('');
  const [requiresReload, setRequiresReload] = useState(false);
  const [queryError, setQueryError] = useState('');
  const card = useRef<ClipCard | null>(null);
  const frame = useRef<HTMLIFrameElement>(null);
  const host = useRef<HTMLDivElement>(null);
  const locked = useRef(false);
  const querying = useRef(false);
  const sent = useRef(false);
  const alive = useRef(true);
  const queryController = useRef<AbortController | null>(null);
  const queryDelay = useRef(4000);
  const callback = useRef(onPaid); callback.current = onPaid;
  const hostId = `clip-checkout-${id}`;
  const path = `/api/${tipo}/${id}/checkout/clip`;
  const navigation = performance.getEntriesByType('navigation')[0] as PerformanceNavigationTiming | undefined;
  const documentAllowsClip = checkoutDocumentAllowsClip(navigation?.name ?? '');
  const active = attempt !== null && attempt.estado !== 'Rechazado';
  const challenge = attempt?.autenticacionUrl ? threeDsUrl(attempt.autenticacionUrl) : null;
  const poll = shouldPollPayment(attempt, uncertain);

  useEffect(() => {
    alive.current = true;
    if (!documentAllowsClip) window.location.replace(window.location.href);
    return () => { alive.current = false; queryController.current?.abort(); queryController.current = null; querying.current = false; };
  }, [documentAllowsClip]);

  function receive(value: Attempt | null | undefined) {
    if (!alive.current) return;
    if (value) {
      setAttempt(value); setUncertain(false);
      if (value.estado === 'Rechazado') sent.current = false;
      if (value.estado === 'Rechazado' && value.importe !== importe) {
        setRequiresReload(true); setReady(false); setCardError('El importe cambió. Actualiza el total antes de volver a pagar.');
      }
      if (value.aplicado) callback.current();
    } else if (!sent.current) { setAttempt(null); setUncertain(false); }
    else setUncertain(true);
    setChecked(true); setQueryError(''); queryDelay.current = 4000;
  }

  async function refresh() {
    if (querying.current || locked.current || !alive.current) return;
    const controller = new AbortController(); queryController.current = controller; querying.current = true;
    const timeout = window.setTimeout(() => controller.abort(), 25_000);
    try {
      const value = await apiGet<Attempt | null>(path, undefined, controller.signal);
      if (queryController.current === controller) receive(value);
    }
    catch {
      if (alive.current && queryController.current === controller) {
        setUncertain(true); queryDelay.current = Math.min(queryDelay.current * 2, 30_000);
        setQueryError('Estamos intentando recuperar la conexión para verificar tu pago. No necesitas pagarlo otra vez.');
      }
    } finally {
      window.clearTimeout(timeout);
      if (queryController.current === controller) { queryController.current = null; querying.current = false; }
    }
  }

  useEffect(() => { if (documentAllowsClip) void refresh(); }, [path, documentAllowsClip]);
  useEffect(() => {
    if (!documentAllowsClip || !poll) return;
    let cancelled = false; let timer: number;
    const schedule = () => {
      timer = window.setTimeout(async () => {
        await refresh();
        if (!cancelled) schedule();
      }, document.hidden ? 60_000 : attempt?.requiereRevision ? 30_000 : queryDelay.current);
    };
    schedule();
    return () => { cancelled = true; window.clearTimeout(timer); };
  }, [poll, path, documentAllowsClip, attempt?.requiereRevision]);

  useEffect(() => {
    const onMessage = (event: MessageEvent) => {
      if (attempt?.paymentId && validThreeDsMessage(event, frame.current?.contentWindow, attempt.paymentId)) void refresh();
    };
    window.addEventListener('message', onMessage);
    return () => window.removeEventListener('message', onMessage);
  }, [attempt?.paymentId]);

  useEffect(() => {
    if (!documentAllowsClip || !checked || active || uncertain || requiresReload) return;
    let cancelled = false; let instance: ClipCard | null = null;
    setReady(false); setCardError('');
    void (async () => {
      try {
        if (window.location.protocol !== 'https:' || publicKeyError(KEY, ENVIRONMENT)) throw new Error();
        await loadClipSdk(); if (cancelled) return;
        instance = new window.ClipSDK!(KEY).element.create('Card', { theme: 'light', locale: 'es' });
        card.current = instance; instance.mount(hostId); setReady(true);
      } catch { if (!cancelled) setCardError('No pudimos cargar el formulario seguro. Intenta cargarlo nuevamente.'); }
    })();
    return () => {
      cancelled = true;
      try { instance?.unmount?.(); } catch { /* No registrar respuestas del SDK. */ }
      if (card.current === instance) card.current = null;
      host.current?.replaceChildren();
    };
  }, [checked, active, uncertain, formVersion, documentAllowsClip, hostId, requiresReload]);

  async function pay(event: FormEvent) {
    event.preventDefault();
    if (locked.current || active || uncertain || requiresReload || !card.current || !ready || !accepted || !/^\d{10}$/.test(phone) || !user) return;
    locked.current = true; setBusy(true); setCardError('');
    let timer: number | undefined;
    try {
      const token = tokenId(await Promise.race([card.current.cardToken(), new Promise<never>((_, reject) => {
        timer = window.setTimeout(() => reject(new Error()), 45_000);
      })]));
      if (!alive.current) return;
      const operation = crypto.randomUUID(); sent.current = true;
      setAttempt({ id: operation, paymentId: null, importe, estado: 'Creando', codigo: '', autenticacionUrl: null, aplicado: false, requiereRevision: true });
      window.clearTimeout(timer);
      const controller = new AbortController(); timer = window.setTimeout(() => controller.abort(), 75_000);
      receive(await apiPostQuiet<Attempt>(path, { idOperacion: operation, cardToken: token, email: user.email, telefono: phone,
        entorno: ENVIRONMENT === 'production' ? 'Production' : 'Sandbox', importeEsperado: importe,
        versionReserva: tipo === 'reservas' ? versionReserva : undefined,
        versionInscripcion: tipo === 'inscripciones-eventos' ? versionReserva : undefined,
        versionCartaq: tipo === 'cartaq' ? versionReserva : undefined,
        versionOrden: tipo === 'ordenes-alimentos' ? versionReserva : undefined }, controller.signal));
    } catch (e) {
      if (alive.current) {
        if (sent.current && e instanceof ApiError && e.status === 409) {
          try {
            const controller = new AbortController(); window.clearTimeout(timer); timer = window.setTimeout(() => controller.abort(), 25_000);
            const existing = await apiGet<Attempt | null>(path, undefined, controller.signal);
            if (!alive.current) return;
            if (existing) { receive(existing); return; }
            // Solo un 204 de la API confirma que no se creó intento: no inferirlo de un timeout o un 409 aislado.
            sent.current = false; setAttempt(null); setUncertain(false); setReady(false); setRequiresReload(true); setCardError(e.message); return;
          } catch { /* Resultado ambiguo: mantener bloqueado otro cargo y seguir conciliando. */ }
        }
        if (sent.current) { setUncertain(true); setQueryError('Estamos verificando el resultado de tu pago. No vuelvas a pagarlo.'); }
        else {
          try { card.current?.unmount?.(); } catch { /* Sin logs de tarjeta. */ }
          card.current = null; host.current?.replaceChildren(); setReady(false);
          setCardError('No se pudo validar la tarjeta. Carga el formulario nuevamente para corregir los datos e intentarlo otra vez.');
        }
      }
    } finally { window.clearTimeout(timer); locked.current = false; if (alive.current) setBusy(false); }
  }

  return <section className={styles.panel} aria-labelledby={`clip-title-${id}`}>
    <h2 id={`clip-title-${id}`}>Pago seguro</h2>
    {ENVIRONMENT === 'sandbox' && <p className={styles.environment} role="note"><strong>Pago de prueba (Sandbox).</strong> No se realiza un cobro real. Usa únicamente tarjetas de prueba.</p>}
    <p>Total a pagar: <strong>{formatMXN(attempt?.importe ?? importe)}</strong></p>
    {!checked && !queryError && <p role="status">Preparando tu pago…</p>}
    {queryError && <p className={styles.error} role="status">{queryError}</p>}
    {attempt && <p role="status">{attempt.aplicado ? 'Pago confirmado.' : attempt.requiereRevision ? 'Estamos verificando tu pago. Puedes volver a esta página para ver su confirmación.' : attempt.estado === 'Rechazado' ? 'El pago fue rechazado. Puedes corregir los datos o usar otra tarjeta.' : challenge ? 'Completa la validación de tu banco. Confirmaremos el resultado automáticamente.' : 'Procesando tu pago…'}</p>}
    <form onSubmit={pay} className={styles.form}>
      {checked && !active && !uncertain && <>
        {needsPhone && <label className={styles.label}>Teléfono de contacto
          <input value={phone} onChange={e => setPhone(e.target.value.replace(/\D/g, '').slice(0, 10))} inputMode="tel" autoComplete="tel-national" maxLength={10} disabled={busy} />
        </label>}
        {!ready && !cardError && <p role="status">Cargando formulario seguro…</p>}
      </>}
      <div ref={host} id={hostId} />
      {cardError && <div role="alert"><p className={styles.error}>{cardError}</p><Button variant="secondary" onClick={() => requiresReload ? window.location.reload() : setFormVersion(n => n + 1)}>{requiresReload ? 'Actualizar total' : 'Reintentar'}</Button></div>}
      {ready && !active && !uncertain && !requiresReload && <>
        <Checkbox label="Acepto las condiciones de compra: no hay cancelaciones, devoluciones ni reembolsos." checked={accepted} disabled={busy} onChange={e => setAccepted(e.target.checked)} />
        <Button type="submit" loading={busy} disabled={!accepted || !/^\d{10}$/.test(phone)}>Pagar {formatMXN(importe)}</Button>
      </>}
    </form>
    {challenge && <iframe ref={frame} key={attempt!.paymentId} title="Validación bancaria" src={challenge} referrerPolicy="no-referrer" className={styles.challenge} />}
  </section>;
}
