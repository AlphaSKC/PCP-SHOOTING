import { useCallback, useEffect, useRef, useState } from 'react';
import { Button, Checkbox, FormAlert, StatusBadge, TextareaField, TextField } from '@/components/ui';
import { Markdown } from '@/features/blog/Markdown';
import { formatNumber } from '@/features/clientes/api';
import { ApiError } from '@/lib/api';
import { toast } from '@/lib/toast';
import { AUDIENCE_LABEL, KNOWN_FIELDS, getActiveWaiver, isAdultParticipant, WAIVER_LABEL, WAIVER_TONE, downloadSignature, getReservationWaivers, signWaiver, strokesProblem, type ReservationWaivers, type Stroke, type WaiverData, type WaiverDoc, type WaiverParticipant } from './api';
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
  // Para distinguir adultos (no firman) de menores sin carta configurada.
  const [minorsActive, setMinorsActive] = useState(false);
  useEffect(() => {
    void getActiveWaiver().then((a) => setMinorsActive(Boolean(a.minors)), () => undefined);
  }, []);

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

  const adult = (p: WaiverParticipant) => isAdultParticipant(p, minorsActive);
  const minors = state?.participants.filter((p) => !adult(p)) ?? [];
  const othersSign = minors.some((p) => !p.canSign && (p.state === 'Pendiente' || p.state === 'Rechazada' || p.state === 'DatosCambiados'));
  async function copyLink() {
    const url = `${window.location.origin}/responsivas/${reservationId}`;
    try {
      await navigator.clipboard.writeText(url);
      toast.success('Enlace copiado. Envíalo al tutor del menor para que firme desde su cuenta.');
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
        {state &&
          (minors.length === 0 ? (
            <StatusBadge tone="neutral">No requiere</StatusBadge>
          ) : state.complete ? (
            <StatusBadge tone="success">Lista para tu llegada</StatusBadge>
          ) : (
            <StatusBadge tone="warning">Pendiente</StatusBadge>
          ))}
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
      ) : minors.length === 0 && state.participants.length > 0 ? (
        <p className={styles.muted}>En esta reserva no hay menores de edad: los adultos no firman carta responsiva.</p>
      ) : docsOf(state).length === 0 ? (
        <p className={styles.muted}>El club todavía no publica la carta responsiva en línea. Se firma al llegar.</p>
      ) : (
        <>
          {docsOf(state).some((d) => !d.official) && <p className={styles.demo}>Documento de prueba: todavía no es la carta oficial del club y no sustituye la firma en el club.</p>}
          <p className={styles.muted}>
            Solo los menores de edad firman carta responsiva: la firma su madre, padre o tutor desde su cuenta. Los adultos no firman. Después, Recepción revisa cada firma.
          </p>
          {/* F38: adultos y menores pueden tener documentos distintos; se muestra cada uno una vez. */}
          {docsOf(state).map((d) => (
            <div key={d.id} className={styles.doc} tabIndex={0} aria-label={`Texto de ${d.title}`}>
              {docsOf(state).length > 1 && <small>{d.audience === 'General' ? 'Para todos' : `Para ${AUDIENCE_LABEL[d.audience].toLowerCase()}`}</small>}
              <h3>{d.title}</h3>
              {d.place && <p>Lugar: {d.place}</p>}
              <Markdown>{d.markdown}</Markdown>
            </div>
          ))}
          <ul className={styles.people} aria-label="Participantes">
            {state.participants.map((p) => (
              <li key={p.participantId} className={styles.person}>
                <div className={styles.personHead}>
                  <span>
                    <strong>{p.name}</strong>
                    {p.number && <small>N.º {formatNumber(p.number)}</small>}
                  </span>
                  {adult(p) ? <StatusBadge tone="neutral">No requiere</StatusBadge> : <StatusBadge tone={WAIVER_TONE[p.state]}>{WAIVER_LABEL[p.state]}</StatusBadge>}
                </div>
                <div className={styles.actions}>
                  {p.canSign && !adult(p) && signing !== p.participantId && (
                    <Button onClick={() => setSigning(p.participantId)}>{p.state === 'Pendiente' ? 'Firmar' : 'Firmar de nuevo'}</Button>
                  )}
                  {p.canView && p.signatureId && <DownloadButton id={p.signatureId} name={p.name} />}
                </div>
                {adult(p) ? (
                  <p className={styles.muted}>Mayor de edad: no firma carta responsiva.</p>
                ) : (
                  <>
                    {docsOf(state).length > 1 && p.doc && <p className={styles.muted}>Firma: {p.doc.title}</p>}
                    {!p.doc && <p className={styles.muted}>El club todavía no publica la carta para menores. Se firma al llegar.</p>}
                    {!p.canSign && p.state === 'Pendiente' && p.doc && <p className={styles.muted}>La firma su tutor desde su propia cuenta.</p>}
                  </>
                )}
                {signing === p.participantId && p.doc && !adult(p) && (
                  <SignForm
                    participant={p}
                    reservationId={reservationId}
                    documentId={p.doc.id}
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
                Copiar enlace para el tutor de otro menor
              </Button>
            </div>
          )}
          <p className={styles.muted}>{state.complete ? 'Todas las responsivas están firmadas y aprobadas.' : state.blockReason ?? 'Faltan firmas o la revisión de Recepción.'}</p>
        </>
      )}
    </section>
  );
}

/** Documentos distintos de la reserva (uno por tipo de participante). */
function docsOf(state: ReservationWaivers): WaiverDoc[] {
  const all = [...state.participants.map((p) => p.doc), state.doc].filter((d): d is WaiverDoc => Boolean(d) && d!.audience !== 'Adultos');
  return all.filter((d, i) => all.findIndex((x) => x.id === d.id) === i);
}

/** Campos largos van en área de texto. */
const LONG_FIELDS = new Set(['alergiasMedicamentos']);

function SignForm({ participant, reservationId, documentId, onCancel, onDone, onStale }: { participant: WaiverParticipant; reservationId: string; documentId: string; onCancel: () => void; onDone: () => void; onStale: () => void }) {
  const [accepted, setAccepted] = useState(false);
  const [strokes, setStrokes] = useState<Stroke[]>([]);
  // F38: datos que pide la carta (solo en memoria; no se guardan en el navegador).
  const [data, setData] = useState<WaiverData>({});
  const unknown = participant.fields.filter((f) => !KNOWN_FIELDS.includes(f.key));
  const [busy, setBusy] = useState(false);
  const [msg, setMsg] = useState<string | null>(null);
  /** Mismo id mientras no cambie la firma: un reintento no crea otra. */
  const op = useRef<{ sig: string; id: string } | null>(null);

  async function submit() {
    const missingField = participant.fields.find((f) => f.required && !(data[f.key] ?? '').trim());
    if (missingField) return setMsg(`Completa «${missingField.label}».`);
    if (!accepted) return setMsg('Marca que leíste y aceptas el documento.');
    const problem = strokesProblem(strokes);
    if (problem) return setMsg(problem);
    const sent = Object.fromEntries(participant.fields.map((f) => [f.key, (data[f.key] ?? '').trim()]).filter(([, v]) => v));
    const sig = JSON.stringify([strokes, sent]);
    if (op.current?.sig !== sig) op.current = { sig, id: crypto.randomUUID() };
    setBusy(true);
    setMsg(null);
    try {
      await signWaiver(reservationId, participant.participantId, { operationId: op.current.id, documentId, strokes: strokes.filter((s) => s.length >= 2), data: sent });
      toast.success(`Firma de ${participant.name} enviada. Recepción la revisará.`);
      onDone();
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) onStale();
      setMsg(e instanceof ApiError ? e.message : 'No pudimos enviar la firma. Revisa tu conexión e intenta de nuevo: no se duplicará.');
    } finally {
      setBusy(false);
    }
  }

  if (unknown.length > 0)
    return (
      <FormAlert inline>
        Esta carta pide datos que el sitio todavía no sabe capturar ({unknown.map((f) => f.label).join(', ')}). Firma en el club o avisa al equipo del sitio.
      </FormAlert>
    );

  return (
    <div className={styles.people}>
      {participant.fields.length > 0 && (
        <fieldset className={styles.fields}>
          <legend>Datos que pide la carta</legend>
          {participant.fields.map((f) =>
            LONG_FIELDS.has(f.key) ? (
              <TextareaField
                key={f.key}
                label={f.label}
                hint="Si no tiene, escribe «Ninguna»."
                rows={2}
                maxLength={f.maxLength}
                value={data[f.key] ?? ''}
                onChange={(e) => setData((d) => ({ ...d, [f.key]: e.target.value }))}
              />
            ) : (
              <TextField
                key={f.key}
                label={f.label}
                maxLength={f.maxLength}
                inputMode={/telefono/i.test(f.key) ? 'tel' : undefined}
                autoComplete="off"
                value={data[f.key] ?? ''}
                onChange={(e) => setData((d) => ({ ...d, [f.key]: e.target.value }))}
              />
            ),
          )}
        </fieldset>
      )}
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
