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
  DATA_LABEL,
  isAdultParticipant,
  type WaiverDoc,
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
  // Un idOperacion estable por documento de destino (reintento seguro).
  const switchOps = useRef(new Map<string, string>());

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

  /** F38: el cambio demo → oficial es por tipo (el documento de destino decide si aplica a adultos o menores). */
  async function toOfficial(target: WaiverDoc) {
    const who = target.audience === 'Adultos' ? 'los adultos' : target.audience === 'Menores' ? 'los menores' : 'todos';
    const ok = await confirmDialog({
      title: `¿Pasar al documento oficial de ${who}?`,
      message: `Se cambiará a «${target.title}» (${target.code}). Las firmas de prueba se conservan como historial, pero ${who} de esta reserva deben volver a firmar y ser revisados. Solo se puede hacer una vez.`,
      confirmLabel: 'Pasar al oficial',
    });
    if (!ok) return;
    try {
      if (!switchOps.current.has(target.id)) switchOps.current.set(target.id, crypto.randomUUID());
      setState(await switchToOfficial(reservationId, { operationId: switchOps.current.get(target.id)!, documentId: target.id }));
      toast.success('La reserva ahora usa el documento oficial. Los participantes deben firmar de nuevo.');
      onChanged?.();
    } catch (e) {
      toast.error(e instanceof ApiError ? e.message : 'No pudimos cambiar el documento.');
    }
  }

  // Documentos de la reserva (uno por tipo) y a cuáles oficiales se puede pasar.
  const docs = state ? [...state.participants.map((p) => p.doc), state.doc].filter((d): d is WaiverDoc => Boolean(d)).filter((d, i, all) => all.findIndex((x) => x.id === d.id) === i) : [];
  const upgrades = (['Adultos', 'Menores'] as const).flatMap((aud) => {
    const target = aud === 'Adultos' ? active?.adults : active?.minors;
    return target?.official && docs.some((d) => d.audience === aud && !d.official) ? [target] : [];
  });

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
            {docs.map((d) => (
              <StatusBadge key={d.id} tone={d.official ? 'info' : 'neutral'}>
                {d.official ? 'Oficial' : 'Prueba'} · {d.code}
              </StatusBadge>
            ))}
          </div>
          {!state.complete && state.blockReason && <p className={shared.muted}>{state.blockReason}</p>}
          {isAdmin &&
            upgrades.map((t) => (
              <Button key={t.id} variant="secondary" onClick={() => void toOfficial(t)}>
                Pasar al documento oficial ({t.audience === 'Adultos' ? 'adultos' : 'menores'})
              </Button>
            ))}
          <ul className={styles.people}>
            {state.participants.map((p) => {
              // Decisión del cliente (22 dic): los adultos no firman (F41 en la API para que no bloqueen la llegada).
              const adult = isAdultParticipant(p, Boolean(active?.minors) || docs.some((d) => d.audience === 'Menores'));
              return (
              <li key={p.participantId} className={styles.person}>
                <div className={styles.personHead}>
                  <span>
                    <strong>{p.name}</strong>
                    {p.number && <small>N.º {formatNumber(p.number)}</small>}
                  </span>
                  {adult ? (
                    <StatusBadge tone="neutral">Adulto: no firma</StatusBadge>
                  ) : (
                    <StatusBadge tone={WAIVER_TONE[p.state]}>{p.state === 'Firmada' ? 'Por revisar' : WAIVER_LABEL[p.state]}</StatusBadge>
                  )}
                </div>
                {adult ? null : p.signatureId ? (
                  <Button variant="secondary" onClick={() => setOpen(open === p.participantId ? null : p.participantId)}>
                    {open === p.participantId ? 'Ocultar firma' : p.state === 'Firmada' ? 'Revisar firma' : 'Ver firma'}
                  </Button>
                ) : (
                  <p className={shared.muted}>{p.state === 'Pendiente' ? 'Aún no firma. Su madre, padre o tutor firma desde su cuenta.' : ''}</p>
                )}
                {open === p.participantId && p.signatureId && <SignatureReview participant={p} id={p.signatureId} onReviewed={changed} />}
              </li>
              );
            })}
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
        {/* F38: datos que capturó el firmante (solo personal y firmante los ven). */}
        {Object.entries(s.data).map(([k, v]) => (
          <div key={k}>
            <dt>{DATA_LABEL[k] ?? k}</dt>
            <dd className={shared.preLine}>{v}</dd>
          </div>
        ))}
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
