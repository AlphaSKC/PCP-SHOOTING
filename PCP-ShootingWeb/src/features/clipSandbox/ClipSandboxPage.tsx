import { useEffect, useRef, useState, type FormEvent } from 'react';
import { Button, ButtonAnchor } from '@/components/ui/Button';
import { loadClipSdk, type ClipCard } from './sdk';
import { publicKeyError, tokenError, tokenId } from './safety';
import styles from './ClipSandboxPage.module.css';
import ClipPaymentCheck from './ClipPaymentCheck';

const KEY = import.meta.env.VITE_CLIP_SANDBOX_PUBLIC_KEY ?? '';
const HOST_ID = 'clip-sandbox-checkout';
type Phase = 'idle' | 'loading' | 'ready' | 'error';
type Token = { id: string; generatedAt: string };
class ClipTokenTimeout extends Error {}

export default function ClipSandboxPage() {
  const [phase, setPhase] = useState<Phase>('idle');
  const [confirmed, setConfirmed] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [token, setToken] = useState<Token | null>(null);
  const [copyStatus, setCopyStatus] = useState('');
  const card = useRef<ClipCard | null>(null);
  const host = useRef<HTMLDivElement>(null);
  const generation = useRef(0);
  const submitting = useRef(false);
  const keyError = publicKeyError(KEY);
  const https = window.location.protocol === 'https:';

  function release() {
    generation.current++;
    try { card.current?.unmount?.(); } catch { /* No imprimir respuestas del proveedor. */ }
    card.current = null; host.current?.replaceChildren(); submitting.current = false;
  }
  useEffect(() => () => release(), []);
  useEffect(() => {
    const blocked = (event: SecurityPolicyViolationEvent) => {
      if (event.blockedURI.includes('clip.mx') || event.blockedURI.includes('payclip.com')) {
        setError(`El navegador bloqueó un recurso de Clip (${event.effectiveDirective}). Revisa los permisos CSP de esta página.`);
      }
    };
    document.addEventListener('securitypolicyviolation', blocked);
    return () => document.removeEventListener('securitypolicyviolation', blocked);
  }, []);

  async function initialize() {
    if (!https || keyError || !confirmed || phase === 'loading' || submitting.current) return;
    release(); const attempt = generation.current;
    setToken(null); setCopyStatus(''); setError(''); setPhase('loading');
    try {
      await loadClipSdk();
      if (attempt !== generation.current) return;
      const client = new window.ClipSDK!(KEY);
      card.current = client.element.create('Card', { theme: 'light', locale: 'es' });
      card.current.mount(HOST_ID); setPhase('ready');
    } catch {
      if (attempt !== generation.current) return;
      release(); setPhase('error');
      setError('No se pudo inicializar el formulario de Clip. Revisa la clave pública de Sandbox, HTTPS y la conexión; luego reintenta.');
    }
  }

  async function generate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!card.current || phase !== 'ready' || submitting.current || !confirmed || !https) return;
    submitting.current = true; setBusy(true); setError(''); setToken(null); setCopyStatus('');
    const attempt = generation.current;
    let timeout: number | undefined;
    try {
      const result = await Promise.race([
        card.current.cardToken(),
        new Promise<never>((_, reject) => { timeout = window.setTimeout(() => reject(new ClipTokenTimeout()), 45_000); }),
      ]);
      if (attempt === generation.current) setToken({ id: tokenId(result), generatedAt: new Date().toISOString() });
    } catch (e) {
      if (attempt === generation.current) {
        if (e instanceof ClipTokenTimeout) {
          // El SDK no correlaciona dos peticiones pendientes: nunca reintentar sobre ese iframe.
          release(); setBusy(false); setPhase('error');
          setError('Clip tardó demasiado en responder. Carga un formulario nuevo antes de volver a intentarlo.');
        } else setError(tokenError(e));
      }
    } finally {
      window.clearTimeout(timeout);
      if (attempt === generation.current) { submitting.current = false; setBusy(false); }
    }
  }

  async function copy() {
    if (!token) return;
    try { await navigator.clipboard.writeText(token.id); setCopyStatus('Card Token copiado.'); }
    catch { setCopyStatus('No se pudo copiar. Selecciona el token y cópialo manualmente.'); }
  }

  return (
    <main className={styles.page}>
      <header className={styles.header}><span className={styles.brand}>PCP SHOOTING</span><span className={styles.environment}>Clip · Sandbox</span></header>
      <div className={styles.intro}>
        <p className={styles.kicker}>PRUEBA TÉCNICA TEMPORAL</p>
        <h1>Generar Card Token</h1>
        <p>Comprueba la tokenización con el formulario seguro de Clip. Esta página no realiza cobros.</p>
      </div>
      <div className={styles.columns}>
        <section className={styles.panel} aria-labelledby="form-title">
          <h2 id="form-title">1. Tarjeta de prueba</h2>
          <p className={styles.explanation}>Los datos se capturan dentro del iframe de Clip. Utiliza exclusivamente sus tarjetas de Sandbox.</p>
          <dl className={styles.configuration}>
            <div><dt>Conexión HTTPS</dt><dd>{https ? 'Disponible' : 'Requerida'}</dd></div>
            <div><dt>API Key pública</dt><dd>{keyError ? 'Pendiente o inválida' : 'Configurada'}</dd></div>
          </dl>
          {!https && <p className={styles.notice} role="alert">Abre el Preview de Vercel por HTTPS. Clip bloquea su iframe cuando la página está en HTTP, incluso en localhost.</p>}
          {keyError && <p className={styles.notice} role="alert">{keyError}</p>}
          <label className={styles.confirmation}>
            <input type="checkbox" checked={confirmed} disabled={phase === 'ready' || busy || phase === 'loading'} onChange={e => setConfirmed(e.target.checked)} />
            <span>Confirmo que la clave y las tarjetas que utilizaré son de Sandbox.</span>
          </label>
          {phase !== 'ready' && <Button loading={phase === 'loading'} disabled={!https || Boolean(keyError) || !confirmed} onClick={initialize}>
            {phase === 'error' ? 'Reintentar carga' : 'Cargar formulario de Clip'}
          </Button>}
          <form onSubmit={generate} className={styles.form}>
            <div id={HOST_ID} ref={host} className={styles.checkout} aria-label="Formulario de tarjeta alojado por Clip" />
            {phase === 'ready' && <div className={styles.actions}>
              <Button type="submit" loading={busy}>Generar Card Token</Button>
              <Button variant="secondary" disabled={busy} onClick={() => { release(); setPhase('idle'); setToken(null); setCopyStatus(''); setError(''); }}>Reiniciar formulario</Button>
            </div>}
          </form>
          {phase === 'loading' && <p role="status" className={styles.explanation}>Cargando el SDK oficial de Clip…</p>}
          {error && <p className={styles.notice} role="alert">{error}</p>}
        </section>
        <section className={styles.panel} aria-labelledby="result-title">
          <h2 id="result-title">2. Resultado para Postman</h2>
          <p className={styles.explanation}>Copia el ID generado y úsalo como <code>payment_method.token</code> en tu prueba de pago.</p>
          {token ? <>
            <label className={styles.tokenLabel} htmlFor="card-token">Card Token ID</label>
            <textarea id="card-token" className={styles.token} readOnly value={token.id} rows={3} spellCheck={false} />
            <p className={styles.explanation}>Generado: <time dateTime={token.generatedAt}>{new Date(token.generatedAt).toLocaleString('es-MX')}</time>.</p>
            <div className={styles.actions}>
              <Button onClick={copy}>Copiar Card Token</Button>
              <Button variant="secondary" onClick={() => { setToken(null); setCopyStatus(''); }}>Limpiar resultado</Button>
            </div>
          </> : <p className={styles.empty}>El token aparecerá aquí cuando Clip termine de validar la tarjeta de prueba.</p>}
          <p role="status" aria-live="polite" className={styles.explanation}>{copyStatus}</p>
          <p className={styles.note}>Según Clip, el token dura 15 minutos y es de un solo uso. Genera otro si ya lo utilizaste o caducó.</p>
          <p className={styles.note}>El resultado se mantiene solo en memoria de esta pestaña. La página no recibe Secret Key ni credenciales Basic y no envía solicitudes de cobro.</p>
          <ButtonAnchor variant="text" href="https://developer.clip.mx/reference?page=i-sand" target="_blank" rel="noreferrer">Consultar tarjetas oficiales de Sandbox ↗</ButtonAnchor>
          <p className={styles.note}>Consulta en Clip el vencimiento y CVV de cada tarjeta de prueba; aquí no se asumen valores.</p>
        </section>
      </div>
      <ClipPaymentCheck />
    </main>
  );
}
