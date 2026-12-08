import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Button, ButtonAnchor } from '@/components/ui/Button';
import { useAuth } from '@/features/auth/AuthProvider';
import { apiGet, apiPostQuiet } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { loadClipSdk, type ClipCard } from '@/features/clipSandbox/sdk';
import { publicKeyError, threeDsUrl, tokenId, validThreeDsMessage, checkoutDocumentAllowsClip } from '@/features/clipSandbox/safety';
import styles from './ClipCheckout.module.css';

type Attempt = { id: string; paymentId: string | null; importe: number; estado: string; codigo: string; autenticacionUrl: string | null; aplicado: boolean; requiereRevision: boolean };
const KEY = import.meta.env.VITE_CLIP_SANDBOX_PUBLIC_KEY ?? '';

/** Checkout de pruebas, excluido de Production. La API calcula el importe y confirma el pago. */
export default function ClipCheckout({ tipo, id, importe, onPaid }: { tipo: 'reservas' | 'pedidos'; id: string; importe: number; onPaid: () => void }) {
  const { user } = useAuth();
  const [attempt, setAttempt] = useState<Attempt | null>(null);
  const [busy, setBusy] = useState(false);
  const [checking, setChecking] = useState(true);
  const [ready, setReady] = useState(false);
  const [accepted, setAccepted] = useState(false);
  const [phone, setPhone] = useState((user?.phone ?? '').replace(/\D/g, '').slice(-10));
  const [error, setError] = useState('');
  const card = useRef<ClipCard | null>(null);
  const frame = useRef<HTMLIFrameElement>(null);
  const host = useRef<HTMLDivElement>(null);
  const locked = useRef(false);
  const alive = useRef(true);
  const callback = useRef(onPaid); callback.current = onPaid;
  const hostId = `clip-checkout-${id}`;
  const path = `/api/${tipo}/${id}/checkout/clip`;
  const navigation = performance.getEntriesByType('navigation')[0] as PerformanceNavigationTiming | undefined;
  const documentAllowsClip = checkoutDocumentAllowsClip(navigation?.name ?? '');
  const active = attempt !== null && attempt.estado !== 'Rechazado';
  const challenge = attempt?.autenticacionUrl ? threeDsUrl(attempt.autenticacionUrl) : null;

  function release() {
    try { card.current?.unmount?.(); } catch { /* No registrar respuestas del SDK. */ }
    card.current = null; host.current?.replaceChildren();
  }
  useEffect(() => {
    alive.current = true;
    return () => { alive.current = false; release(); };
  }, []);

  function receive(value: Attempt | null | undefined) {
    if (!alive.current) return;
    setAttempt(value ?? null);
    if (value?.aplicado) callback.current();
  }
  useEffect(() => {
    if (!documentAllowsClip) return;
    const controller = new AbortController();
    setChecking(true);
    apiGet<Attempt | null>(path, undefined, controller.signal)
      .then(receive).catch(() => { if (!controller.signal.aborted) setError('No pudimos comprobar si tienes un pago en curso. Consulta de nuevo antes de pagar.'); })
      .finally(() => { if (!controller.signal.aborted) setChecking(false); });
    return () => controller.abort();
  }, [path, documentAllowsClip]);

  async function refresh() {
    if (locked.current) return;
    locked.current = true; setBusy(true); setError('');
    try {
      const value = await apiGet<Attempt | null>(path);
      // Si se perdió la respuesta de creación, nunca habilitar otro cargo por un resultado vacío.
      if (value) receive(value);
      else if (attempt) setError('No se encontró aún el intento. Espera y consulta de nuevo; no vuelvas a pagar.');
      setChecking(false);
    } catch { if (alive.current) setError('No pudimos consultar el pago. Puedes volver a consultar sin generar otro cobro.'); }
    finally { locked.current = false; if (alive.current) setBusy(false); }
  }
  useEffect(() => {
    const onMessage = (event: MessageEvent) => {
      if (attempt?.paymentId && validThreeDsMessage(event, frame.current?.contentWindow, attempt.paymentId)) void refresh();
    };
    window.addEventListener('message', onMessage);
    return () => window.removeEventListener('message', onMessage);
  }, [attempt]);

  async function initialize() {
    if (locked.current || active || checking || !accepted) return;
    locked.current = true; setBusy(true); setError(''); release();
    try {
      if (window.location.protocol !== 'https:' || publicKeyError(KEY)) throw new Error();
      await loadClipSdk();
      if (!alive.current) return;
      card.current = new window.ClipSDK!(KEY).element.create('Card', { theme: 'light', locale: 'es' });
      card.current.mount(hostId); setReady(true);
    } catch { if (alive.current) { setReady(false); setError('No se pudo cargar Clip. Revisa HTTPS y la clave pública de Sandbox.'); } }
    finally { locked.current = false; if (alive.current) setBusy(false); }
  }

  async function pay(event: FormEvent) {
    event.preventDefault();
    if (locked.current || active || !card.current || !ready || !accepted || !/^\d{10}$/.test(phone) || !user) return;
    locked.current = true; setBusy(true); setError('');
    let timer: number | undefined; let sent = false;
    try {
      const token = tokenId(await Promise.race([card.current.cardToken(), new Promise<never>((_, reject) => {
        timer = window.setTimeout(() => reject(new Error()), 45_000);
      })]));
      if (!alive.current) return;
      const operation = crypto.randomUUID(); sent = true;
      setAttempt({ id: operation, paymentId: null, importe, estado: 'Creando', codigo: '', autenticacionUrl: null, aplicado: false, requiereRevision: true });
      receive(await apiPostQuiet<Attempt>(path, { idOperacion: operation, cardToken: token, email: user.email, telefono: phone }));
      release(); setReady(false);
    } catch {
      if (alive.current) {
        release(); setReady(false);
        setError(sent ? 'No pudimos confirmar el resultado. Consulta el intento antes de volver a pagar.' : 'No se pudo validar la tarjeta de pruebas. Carga un formulario nuevo para intentarlo de nuevo.');
      }
    } finally { window.clearTimeout(timer); locked.current = false; if (alive.current) setBusy(false); }
  }

  if (!documentAllowsClip) return <section className={styles.panel}>
    <h2>Pagar con Clip · Pruebas</h2>
    <p>Abre la página de pago seguro para continuar con tu tarjeta de Sandbox.</p>
    <ButtonAnchor href={window.location.pathname + window.location.search}>Continuar al pago seguro</ButtonAnchor>
  </section>;

  return <section className={styles.panel} aria-labelledby={`clip-title-${id}`}>
    <h2 id={`clip-title-${id}`}>Pagar con Clip · Pruebas</h2>
    <p>Solo tarjetas de Sandbox. Total: <strong>{formatMXN(importe)}</strong>. Esta prueba actualiza tu {tipo === 'reservas' ? 'reserva' : 'pedido'} de pruebas.</p>
    {checking && <p role="status">Comprobando pagos anteriores…</p>}
    {error && <p className={styles.error} role="alert">{error}</p>}
    {attempt && <p role="status">{attempt.aplicado ? 'Pago confirmado.' : attempt.requiereRevision ? 'Estamos revisando el resultado. No vuelvas a pagar.' : attempt.estado === 'Rechazado' ? 'Clip rechazó el pago. Puedes intentar con otra tarjeta de pruebas.' : 'Pago pendiente. Completa la validación de Clip o consulta su estado.'}</p>}
    <Button variant="secondary" onClick={() => void refresh()} loading={busy}>Consultar estado del pago</Button>
    {!active && !checking && !error && <>
      <label className={styles.label}>Teléfono del comprador
        <input value={phone} onChange={e => setPhone(e.target.value.replace(/\D/g, '').slice(0, 10))} inputMode="tel" autoComplete="tel-national" maxLength={10} disabled={busy} />
      </label>
      <label className={styles.consent}><input type="checkbox" checked={accepted} disabled={busy || ready} onChange={e => setAccepted(e.target.checked)} />
        Usaré una tarjeta de pruebas y acepto que no hay cancelaciones, devoluciones ni reembolsos.</label>
      {!ready && <Button onClick={() => void initialize()} disabled={!accepted || !/^\d{10}$/.test(phone)} loading={busy}>Cargar formulario seguro</Button>}
    </>}
    <form onSubmit={pay}>
      <div ref={host} id={hostId} />
      {ready && !active && <Button type="submit" loading={busy} disabled={!accepted || !/^\d{10}$/.test(phone)}>Pagar {formatMXN(importe)} · Sandbox</Button>}
    </form>
    {challenge && <iframe ref={frame} key={attempt!.paymentId} title="Validación bancaria 3DS de Clip" src={challenge} referrerPolicy="no-referrer" className={styles.challenge} />}
  </section>;
}
