import { useEffect, useRef, useState, type FormEvent } from 'react';
import { apiGet } from '@/lib/api';
import { Button, ButtonAnchor } from '@/components/ui/Button';
import { threeDsUrl, validThreeDsMessage } from './safety';
import styles from './ClipSandboxPage.module.css';

type Payment = { id: string; importe: number; moneda: string; estado: string; codigo: string; aprobado: boolean; autenticacionUrl: string | null };
const UUID = /^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/i;

export default function ClipPaymentCheck() {
  const [id, setId] = useState('');
  const [payment, setPayment] = useState<Payment | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const iframe = useRef<HTMLIFrameElement>(null);
  const pending = useRef<AbortController | null>(null);
  const url = payment?.autenticacionUrl ? threeDsUrl(payment.autenticacionUrl) : null;

  useEffect(() => () => pending.current?.abort(), []);

  async function consult(paymentId: string) {
    if (pending.current || !UUID.test(paymentId)) return;
    const controller = new AbortController(); pending.current = controller;
    setBusy(true); setError(''); setMessage('');
    try {
      const result = await apiGet<Payment>(`/api/administracion/clip-sandbox/pagos/${paymentId}`, undefined, controller.signal);
      if (controller.signal.aborted) return;
      if (result.id.toLowerCase() !== paymentId.toLowerCase()) throw new Error('El pago devuelto no coincide con el solicitado.');
      setPayment(result);
      setMessage(result.aprobado ? 'Clip confirmó el pago Sandbox. Esta prueba no paga reservas ni pedidos.'
        : `Estado consultado en Clip: ${result.estado} (${result.codigo}). El pago aún no está confirmado como cobrado.`);
    } catch (e) {
      if (!controller.signal.aborted) setError(e instanceof Error ? e.message : 'No se pudo consultar el pago.');
    } finally {
      if (!controller.signal.aborted) { pending.current = null; setBusy(false); }
    }
  }

  useEffect(() => {
    function onMessage(event: MessageEvent) {
      if (payment && validThreeDsMessage(event, iframe.current?.contentWindow, payment.id)) void consult(payment.id);
    }
    window.addEventListener('message', onMessage);
    return () => window.removeEventListener('message', onMessage);
  }, [payment]);

  function submit(event: FormEvent) { event.preventDefault(); void consult(id.trim()); }

  return <section className={styles.panel} aria-labelledby="payment-title">
    <h2 id="payment-title">3. Consultar pago y completar 3DS</h2>
    <p>Después de crear el pago en Postman, pega su <strong>Payment ID</strong> (no el Card Token). La API consulta Clip con sus credenciales privadas.</p>
    <p className={styles.note}>Necesitas una sesión de Administrador iniciada en este mismo Preview. Inicia sesión en esta pestaña y después vuelve a abrir /clip-sandbox en su barra de dirección. No basta con haber entrado en otra dirección de Vercel.</p>
    <ButtonAnchor variant="text" href="/login">Iniciar sesión en este Preview</ButtonAnchor>
    <form onSubmit={submit} className={styles.form}>
      <label htmlFor="clip-payment-id">Payment ID de Sandbox</label>
      <input id="clip-payment-id" className={styles.token} value={id} disabled={busy} autoComplete="off" spellCheck={false} placeholder="xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx"
        onChange={e => { setId(e.target.value); setPayment(null); setMessage(''); setError(''); }} />
      <Button type="submit" loading={busy} disabled={!UUID.test(id.trim())}>Consultar estado en Clip</Button>
    </form>
    {error && <p role="alert" className={styles.notice}>{error}</p>}
    <p role="status" aria-live="polite">{message}</p>
    {payment && <p>{payment.importe.toLocaleString('es-MX', { style: 'currency', currency: 'MXN' })} {payment.moneda}</p>}
    {url && <>
      <p>Completa la validación dentro del formulario de Clip. Al terminar se volverá a consultar el estado; también puedes hacerlo con el botón anterior.</p>
      <iframe key={payment!.id} ref={iframe} title="Autenticación 3DS de Clip Sandbox" src={url} referrerPolicy="no-referrer" className={styles.threeDs} />
    </>}
    <p className={styles.note}>Un mensaje del iframe no acredita el pago. Solo se muestra como aprobado después de consultarlo desde el backend. No se almacenan datos de tarjeta ni se crean cargos desde esta página.</p>
  </section>;
}
