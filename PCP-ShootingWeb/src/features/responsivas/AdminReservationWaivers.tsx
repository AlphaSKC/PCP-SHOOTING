import { useCallback, useEffect, useRef, useState } from 'react';
import { Button, FormAlert, StatusBadge, TextareaField } from '@/components/ui';
import { when } from '@/features/admin/format';
import { formatNumber } from '@/features/clientes/api';
import { ApiError } from '@/lib/api';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import shared from '@/pages/admin/AdminShared.module.css';
import {
  WAIVER_LABEL,
  WAIVER_TONE,
  getActiveWaiver,
  getReservationWaivers,
  getSignature,
  reviewSignature,
  switchToOfficial,
  type ActiveDoc,
  type ReservationWaivers,
  type Signature,
  type WaiverParticipant,
} from './api';
import { DownloadButton } from './MyReservationWaivers';
import { SignatureSvg } from './SignaturePad';
import styles from './Responsivas.module.css';

/**
 * Responsivas en la ficha de una reserva (/admin/reservas). Administrador y Recepción revisan cada firma (aprobar o rechazar con motivo);
 * el personal NO firma por los clientes. Administrador puede pasar un expediente de prueba al documento oficial activo.
 */
export function AdminReservationWaivers({ reservationId, isAdmin, onChanged }: { reservationId: string; isAdmin: boolean; onChanged?: () => void }) {
  const [state, setState] = useState<ReservationWaivers | null>(null);
  const [active, setActive] = useState<ActiveDoc | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [missing, setMissing] = useState(false);
  const [open, setOpen] = useState<string | null>(null);
  const switchOp = useRef(crypto.randomUUID());

  const load = useCallback(async () => {
    setError(null);
    try {
      const [s, a] = await Promise.all([getReservationWaivers(reservationId), isAdmin ? getActiveWaiver() : Promise.resolve(null)]);
      setState(s);
      setActive(a);
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) setMissing(true);
      else setError(e instanceof ApiError ? e.message : 'No pudimos cargar las responsivas.');
    }
  }, [reservationId, isAdmin]);

  useEffect(() => {
    setState(null);
    setOpen(null);
    void load();
  }, [load]);

  const changed = () => {
    void load();
    onChanged?.();
  };

  async function toOfficial() {
    if (!active?.doc?.official) return;
    const ok = await confirmDialog({
      title: '¿Pasar al documento oficial?',
      message: `Esta reserva usa un documento de prueba. Se cambiará a «${active.doc.title}» (${active.doc.code}). Las firmas de prueba se conservan como historial, pero TODOS deben volver a firmar y ser revisados. Solo se puede hacer una vez.`,
      confirmLabel: 'Pasar al oficial',
    });
    if (!ok) return;
    try {
      setState(await switchToOfficial(reservationId, { operationId: switchOp.current, documentId: active.doc.id }));
      toast.success('La reserva ahora usa el documento oficial. Los participantes deben firmar de nuevo.');
      onChanged?.();
    } catch (e) {
      toast.error(e instanceof ApiError ? e.message : 'No pudimos cambiar el documento.');
    }
  }

  return (
    <div className={shared.subsection}>
      <h3 className={shared.subTitle}>Cartas responsivas</h3>
      {missing ? (
        <p className={shared.muted}>Pendiente: la API de responsivas aún no está publicada.</p>
      ) : error ? (
        <>
          <FormAlert inline>{error}</FormAlert>
          <Button variant="secondary" onClick={() => void load()}>
            Reintentar
          </Button>
        </>
      ) : !state ? (
        <p className={shared.muted}>Cargando responsivas…</p>
      ) : (
        <>
          <div className={shared.drawerHeadRow}>
            {state.complete ? <StatusBadge tone="success">Completas: puede llegar</StatusBadge> : <StatusBadge tone="warning">Incompletas</StatusBadge>}
            {state.doc && <StatusBadge tone={state.doc.official ? 'info' : 'neutral'}>{state.doc.official ? `Oficial · ${state.doc.code}` : `Prueba · ${state.doc.code}`}</StatusBadge>}
          </div>
          {!state.complete && state.blockReason && <p className={shared.muted}>{state.blockReason}</p>}
          {isAdmin && state.doc && !state.doc.official && active?.doc?.official && (
            <Button variant="secondary" onClick={() => void toOfficial()}>
              Pasar al documento oficial
            </Button>
          )}
          <ul className={styles.people}>
            {state.participants.map((p) => (
              <li key={p.participantId} className={styles.person}>
                <div className={styles.personHead}>
                  <span>
                    <strong>{p.name}</strong>
                    {p.number && <small>N.º {formatNumber(p.number)}</small>}
                  </span>
                  <StatusBadge tone={WAIVER_TONE[p.state]}>{p.state === 'Firmada' ? 'Por revisar' : WAIVER_LABEL[p.state]}</StatusBadge>
                </div>
                {p.signatureId ? (
                  <Button variant="secondary" onClick={() => setOpen(open === p.participantId ? null : p.participantId)}>
                    {open === p.participantId ? 'Ocultar firma' : p.state === 'Firmada' ? 'Revisar firma' : 'Ver firma'}
                  </Button>
                ) : (
                  <p className={shared.muted}>{p.state === 'Pendiente' ? 'Aún no firma. El cliente (o su tutor) firma desde su cuenta.' : ''}</p>
                )}
                {open === p.participantId && p.signatureId && <SignatureReview participant={p} id={p.signatureId} onReviewed={changed} />}
              </li>
            ))}
          </ul>
        </>
      )}
    </div>
  );
}

function SignatureReview({ participant, id, onReviewed }: { participant: WaiverParticipant; id: string; onReviewed: () => void }) {
  const [s, setS] = useState<Signature | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState<'ok' | 'no' | null>(null);
  const [msg, setMsg] = useState<string | null>(null);
  const op = useRef<{ key: string; id: string } | null>(null);

  useEffect(() => {
    setS(null);
    void getSignature(id).then(setS, (e) => setError(e instanceof ApiError ? e.message : 'No pudimos cargar la firma.'));
  }, [id]);

  async function review(approved: boolean) {
    if (!approved && reason.trim().length < 3) return setMsg('Escribe el motivo del rechazo (el cliente lo necesita para firmar de nuevo).');
    const key = `${approved}|${reason.trim()}`;
    if (op.current?.key !== key) op.current = { key, id: crypto.randomUUID() };
    setBusy(approved ? 'ok' : 'no');
    setMsg(null);
    try {
      await reviewSignature(id, { operationId: op.current.id, approved, reason });
      toast.success(approved ? `Firma de ${participant.name} aprobada.` : `Firma de ${participant.name} rechazada. Debe firmar de nuevo.`);
      onReviewed();
    } catch (e) {
      if (e instanceof ApiError && e.status === 409) onReviewed();
      setMsg(e instanceof ApiError ? e.message : 'No pudimos guardar la revisión.');
    } finally {
      setBusy(null);
    }
  }

  if (error) return <FormAlert inline>{error}</FormAlert>;
  if (!s) return <p className={shared.muted}>Cargando firma…</p>;
  return (
    <div className={shared.subsection}>
      <SignatureSvg strokes={s.strokes} label={`Firma de ${s.signerName}`} />
      <dl className={shared.facts}>
        <div>
          <dt>Firmó</dt>
          <dd>
            {s.signerName}
            {s.isTutor ? ' (tutor)' : ''}
          </dd>
        </div>
        <div>
          <dt>Participante</dt>
          <dd>
            {s.participantName} · {s.participantAge} años
          </dd>
        </div>
        <div>
          <dt>Fecha de firma</dt>
          <dd>{when(s.signedUtc)}</dd>
        </div>
        <div>
          <dt>Documento</dt>
          <dd>
            {s.doc.code} · {s.doc.official ? 'oficial' : 'prueba'} · intento {s.sequence}
          </dd>
        </div>
      </dl>
      <p className={styles.hash}>Huella de la evidencia: {s.evidenceHash}</p>
      {s.review ? (
        <p className={shared.muted}>
          {s.review.approved ? 'Aprobada' : 'Rechazada'} el {when(s.review.reviewedUtc)}
          {s.review.reason ? ` · ${s.review.reason}` : ''}
        </p>
      ) : participant.state === 'Firmada' ? (
        <>
          <TextareaField label="Motivo (obligatorio para rechazar)" rows={2} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} placeholder="Ej. firma ilegible, se pide otro intento" />
          {msg && <FormAlert>{msg}</FormAlert>}
          <div className={styles.actions}>
            <Button loading={busy === 'ok'} disabled={busy !== null} onClick={() => void review(true)}>
              Aprobar firma
            </Button>
            <Button variant="secondary" loading={busy === 'no'} disabled={busy !== null} onClick={() => void review(false)}>
              Rechazar
            </Button>
          </div>
        </>
      ) : null}
      <DownloadButton id={s.id} name={s.participantName} />
    </div>
  );
}
