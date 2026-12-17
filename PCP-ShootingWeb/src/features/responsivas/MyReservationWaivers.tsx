import { useCallback, useEffect, useRef, useState } from 'react';
import { Button, Checkbox, FormAlert, StatusBadge } from '@/components/ui';
import { Markdown } from '@/features/blog/Markdown';
import { formatNumber } from '@/features/clientes/api';
import { ApiError } from '@/lib/api';
import { toast } from '@/lib/toast';
import { WAIVER_LABEL, WAIVER_TONE, downloadSignature, getReservationWaivers, signWaiver, strokesProblem, type ReservationWaivers, type Stroke, type WaiverParticipant } from './api';
import { SignaturePad } from './SignaturePad';
import styles from './Responsivas.module.css';

/**
 * Responsivas de una reserva pagada, del lado del cliente (R06.3). Cada adulto firma desde su cuenta y el tutor firma por sus menores;
 * nadie firma por otro adulto. Un documento de prueba nunca habilita la llegada.
 */
export function MyReservationWaivers({ reservationId }: { reservationId: string }) {
  const [state, setState] = useState<ReservationWaivers | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [missing, setMissing] = useState(false);
  const [signing, setSigning] = useState<string | null>(null);

  const load = useCallback(async () => {
    setError(null);
    try {
      setState(await getReservationWaivers(reservationId));
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) setMissing(true);
      else setError(e instanceof ApiError ? e.message : 'No pudimos cargar tus responsivas.');
    }
  }, [reservationId]);

  useEffect(() => {
    void load();
  }, [load]);

  // Enlace con #responsiva (p. ej. desde el perfil): bajar al bloque cuando ya cargó.
  useEffect(() => {
    if (state && window.location.hash === '#responsiva') document.getElementById('responsiva')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }, [state]);

  const othersSign = state?.participants.some((p) => !p.canSign && (p.state === 'Pendiente' || p.state === 'Rechazada' || p.state === 'DatosCambiados'));
  async function copyLink() {
    const url = `${window.location.origin}/responsivas/${reservationId}`;
    try {
      await navigator.clipboard.writeText(url);
      toast.success('Enlace copiado. Envíalo a los demás adultos del grupo para que firmen desde su cuenta.');
    } catch {
      toast.info(url);
    }
  }

  return (
    <section id="responsiva" className={styles.box} aria-labelledby="responsiva-titulo">
      <div className={styles.head}>
        <h2 id="responsiva-titulo" className={styles.title}>
          Carta responsiva
        </h2>
        {state && (state.complete ? <StatusBadge tone="success">Lista para tu llegada</StatusBadge> : <StatusBadge tone="warning">Pendiente</StatusBadge>)}
      </div>
      {missing ? (
        <p className={styles.muted}>Pendiente: la firma en línea todavía no está disponible. Por ahora se firma en el club.</p>
      ) : error ? (
        <>
          <FormAlert inline>{error}</FormAlert>
          <Button variant="secondary" onClick={() => void load()}>
            Reintentar
          </Button>
        </>
      ) : !state ? (
        <p className={styles.muted}>Cargando tus responsivas…</p>
      ) : !state.doc ? (
        <p className={styles.muted}>El club todavía no publica la carta responsiva en línea. Se firma al llegar.</p>
      ) : (
        <>
          {!state.doc.official && <p className={styles.demo}>Documento de prueba: todavía no es la carta oficial del club y no sustituye la firma en el club.</p>}
          <p className={styles.muted}>
            Cada persona mayor de edad firma desde su propia cuenta. Si vas con menores de tu familia, tú firmas por ellos. Después, Recepción revisa cada firma.
          </p>
          <div className={styles.doc} tabIndex={0} aria-label={`Texto de ${state.doc.title}`}>
            <h3>{state.doc.title}</h3>
            <Markdown>{state.doc.markdown}</Markdown>
          </div>
          <ul className={styles.people} aria-label="Participantes">
            {state.participants.map((p) => (
              <li key={p.participantId} className={styles.person}>
                <div className={styles.personHead}>
                  <span>
                    <strong>{p.name}</strong>
                    {p.number && <small>N.º {formatNumber(p.number)}</small>}
                  </span>
                  <StatusBadge tone={WAIVER_TONE[p.state]}>{WAIVER_LABEL[p.state]}</StatusBadge>
                </div>
                <div className={styles.actions}>
                  {p.canSign && signing !== p.participantId && (
                    <Button onClick={() => setSigning(p.participantId)}>{p.state === 'Pendiente' ? 'Firmar' : 'Firmar de nuevo'}</Button>
                  )}
                  {p.canView && p.signatureId && <DownloadButton id={p.signatureId} name={p.name} />}
                </div>
                {!p.canSign && p.state === 'Pendiente' && <p className={styles.muted}>Esta persona firma desde su propia cuenta.</p>}
                {signing === p.participantId && (
                  <SignForm
                    participant={p}
                    reservationId={reservationId}
                    documentId={state.doc!.id}
                    onCancel={() => setSigning(null)}
                    onDone={() => {
                      setSigning(null);
                      void load();
                    }}
                    onStale={() => void load()}
                  />
                )}
              </li>
            ))}
          </ul>
          {othersSign && (
            <div className={styles.actions}>
              <Button variant="secondary" onClick={() => void copyLink()}>
                Copiar enlace para los demás adultos
              </Button>
            </div>
          )}
          <p className={styles.muted}>{state.complete ? 'Todas las responsivas están firmadas y aprobadas.' : state.blockReason ?? 'Faltan firmas o la revisión de Recepción.'}</p>
        </>
      )}
    </section>
  );
}

function SignForm({ participant, reservationId, documentId, onCancel, onDone, onStale }: { participant: WaiverParticipant; reservationId: string; documentId: string; onCancel: () => void; onDone: () => void; onStale: () => void }) {
  const [accepted, setAccepted] = useState(false);
  const [strokes, setStrokes] = useState<Stroke[]>([]);
  const [busy, setBusy] = useState(false);
  const [msg, setMsg] = useState<string | null>(null);
  /** Mismo id mientras no cambie la firma: un reintento no crea otra. */
  const op = useRef<{ sig: string; id: string } | null>(null);

  async function submit() {
    if (!accepted) return setMsg('Marca que leíste y aceptas el documento.');
    const problem = strokesProblem(strokes);
    if (problem) return setMsg(problem);
    const sig = JSON.stringify(strokes);
    if (op.current?.sig !== sig) op.current = { sig, id: crypto.randomUUID() };
    setBusy(true);
    setMsg(null);
    try {
      await signWaiver(reservationId, participant.participantId, { operationId: op.current.id, documentId, strokes: strokes.filter((s) => s.length >= 2) });
      toast.success(`Firma de ${participant.name} enviada. Recepción la revisará.`);
      onDone();
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) onStale();
      setMsg(e instanceof ApiError ? e.message : 'No pudimos enviar la firma. Revisa tu conexión e intenta de nuevo: no se duplicará.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className={styles.people}>
      <Checkbox
        label={`Leí el documento y lo acepto${participant.state === 'Pendiente' ? '' : ' (nuevo intento)'} en nombre de ${participant.name}`}
        checked={accepted}
        onChange={(e) => {
          setAccepted(e.target.checked);
          setMsg(null);
        }}
      />
      <SignaturePad strokes={strokes} onChange={setStrokes} disabled={busy} />
      {msg && <FormAlert>{msg}</FormAlert>}
      <div className={styles.actions}>
        <Button loading={busy} onClick={() => void submit()}>
          Enviar firma
        </Button>
        <Button variant="secondary" disabled={busy} onClick={onCancel}>
          Cancelar
        </Button>
      </div>
    </div>
  );
}

export function DownloadButton({ id, name }: { id: string; name: string }) {
  const [busy, setBusy] = useState(false);
  return (
    <Button
      variant="secondary"
      loading={busy}
      onClick={async () => {
        setBusy(true);
        try {
          await downloadSignature(id, name);
        } catch (e) {
          toast.error(e instanceof ApiError ? e.message : 'No pudimos descargar la responsiva.');
        } finally {
          setBusy(false);
        }
      }}
    >
      Descargar comprobante
    </Button>
  );
}
