import { useCallback, useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import { Button, FormAlert, ListPager, StatusBadge, Switch, TextareaField, TextField } from '@/components/ui';
import { useAuth } from '@/features/auth/AuthProvider';
import { money, shortDayYear, when } from '@/features/admin/format';
import { AdminBody, DemoNote, Section } from '@/features/admin/ui';
import {
  KIND_LABEL,
  approveReview,
  contractStatus,
  createContract,
  getPlan,
  getQuote,
  getValidity,
  lastDayOf,
  listPersonContracts,
  needsReview,
  regularize,
  type Contract,
  type Plan,
  type Quote,
  type Validity,
} from '@/features/cartaq/api';
import { findBeneficiary, formatNumber, type BeneficiaryMatch } from '@/features/clientes/api';
import { ApiError, DATA_SOURCE } from '@/lib/api';
import { confirmDialog } from '@/lib/confirm';
import { toast } from '@/lib/toast';
import { usePaged } from '@/lib/usePaged';
import styles from './AdminShared.module.css';

const day = (ymd: string) => shortDayYear(`${ymd}T12:00:00Z`);
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);

/**
 * Socios CARTAQ (V1, 15 dic) · Administrador y Recepción. Se busca a la persona por su matrícula (adulto o menor),
 * se ve su vigencia y sus solicitudes, se aprueba la revisión presencial de documentos (habilita el pago) y se prepara
 * una solicitud. El cliente paga desde su cuenta: el personal no captura tarjetas. Regularizar: solo Administrador.
 */
export default function AdminSociosPage() {
  const { user } = useAuth();
  const isAdmin = user?.role === 'admin';
  const [params, setParams] = useSearchParams();
  const [q, setQ] = useState(params.get('matricula') ?? '');
  const [person, setPerson] = useState<BeneficiaryMatch | null>(null);
  const [searching, setSearching] = useState(false);
  const [msg, setMsg] = useState<string | null>(null);
  const [plan, setPlan] = useState<Plan | null>(null);

  useEffect(() => {
    void getPlan().then(setPlan, () => setPlan(null));
  }, []);

  const search = useCallback(
    async (raw: string) => {
      const n = raw.replace(/\D/g, '');
      if (!/^[1-9]\d{8}$/.test(n)) return setMsg('Escribe la matrícula de 9 dígitos (está en el perfil del cliente).');
      setSearching(true);
      setMsg(null);
      try {
        const p = await findBeneficiary(n);
        setPerson(p);
        if (!p) setMsg('No encontramos una persona activa con esa matrícula.');
        else setParams({ matricula: n }, { replace: true });
      } catch (e) {
        setMsg(errorText(e, 'No pudimos buscar la matrícula.'));
      } finally {
        setSearching(false);
      }
    },
    [setParams],
  );

  useEffect(() => {
    const n = params.get('matricula');
    if (n) void search(n);
    // Solo al abrir con ?matricula=
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  return (
    <>
      <title>Socios CARTAQ · Panel PCP</title>
      <AdminPageHeader title="Socios CARTAQ" subtitle="Revisión presencial de documentos, solicitudes y vigencias" />
      <AdminBody>
        {DATA_SOURCE !== 'api' ? (
          <DemoNote>Disponible solo con la API real.</DemoNote>
        ) : (
          <>
            {plan && !plan.enabled && (
              <DemoNote>La contratación CARTAQ está apagada en el servidor (`Cartaq__Habilitada`): se pueden consultar vigencias y solicitudes, pero no crear nuevas ni cobrar.</DemoNote>
            )}
            <Section title="Buscar socio">
              <form
                className={styles.toolbar}
                onSubmit={(e) => {
                  e.preventDefault();
                  void search(q);
                }}
              >
                <TextField label="Matrícula" inputMode="numeric" placeholder="583 194 726" value={q} onChange={(e) => setQ(e.target.value)} className={styles.search} />
                <Button type="submit" loading={searching}>
                  Buscar
                </Button>
              </form>
              {msg && <FormAlert inline>{msg}</FormAlert>}
              <p className={styles.muted}>Adultos y menores tienen su propia matrícula. La de un menor la paga su tutor desde su cuenta.</p>
            </Section>
            {person && <PersonCartaq key={person.id} person={person} isAdmin={isAdmin} plan={plan} />}
          </>
        )}
      </AdminBody>
    </>
  );
}

function PersonCartaq({ person, isAdmin, plan }: { person: BeneficiaryMatch; isAdmin: boolean; plan: Plan | null }) {
  const [validity, setValidity] = useState<Validity | null | undefined>(undefined);
  const [contracts, setContracts] = useState<Contract[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [quote, setQuote] = useState<Quote | null>(null);
  const createOp = useRef<{ sig: string; id: string } | null>(null);

  const load = useCallback(async () => {
    setError(null);
    try {
      const [v, list] = await Promise.all([getValidity(person.id), listPersonContracts(person.id)]);
      setValidity(v);
      setContracts([...list].sort((a, b) => b.createdUtc.localeCompare(a.createdUtc)));
    } catch (e) {
      setError(errorText(e, 'No pudimos cargar la membresía.'));
    }
  }, [person.id]);

  useEffect(() => {
    void load();
  }, [load]);

  const paged = usePaged(contracts ?? [], 3);
  const open = contracts?.some((c) => c.state === 'PendientePago');

  async function approve(c: Contract) {
    const ok = await confirmDialog({
      title: `¿Aprobar los documentos de ${person.name}?`,
      message: `Confirma que revisaste EN PERSONA los documentos completos de la lista CARTAQ${person.kind === 'Menor' ? ' y la representación del tutor' : ''}. La aprobación queda registrada con tu nombre y no se puede deshacer. Después el cliente podrá pagar desde su cuenta.`,
      confirmLabel: 'Aprobar documentos',
    });
    if (!ok) return;
    setBusy(c.id);
    try {
      await approveReview(c.id, c.version);
      toast.success(c.state === 'PendientePago' ? 'Documentos aprobados. El cliente ya puede pagar desde su cuenta.' : 'Documentos aprobados: la membresía ya pagada se activa.');
      void load();
    } catch (e) {
      toast.error(errorText(e, 'No pudimos aprobar la revisión.'));
      if (e instanceof ApiError && e.status === 409) void load();
    } finally {
      setBusy(null);
    }
  }

  async function prepare() {
    setBusy('quote');
    try {
      setQuote(await getQuote(person.id, true));
    } catch (e) {
      toast.error(errorText(e, 'No pudimos calcular el total.'));
    } finally {
      setBusy(null);
    }
  }

  async function create() {
    if (!quote) return;
    const sig = JSON.stringify(quote);
    if (createOp.current?.sig !== sig) createOp.current = { sig, id: crypto.randomUUID() };
    setBusy('create');
    try {
      await createContract(quote, createOp.current.id, true);
      toast.success('Solicitud creada. Aprueba los documentos y el cliente paga desde su cuenta.');
      setQuote(null);
      createOp.current = null;
      void load();
    } catch (e) {
      toast.error(errorText(e, 'No pudimos crear la solicitud.'));
    } finally {
      setBusy(null);
    }
  }

  return (
    <Section
      title={person.name}
      actions={
        <StatusBadge tone={validity ? 'success' : 'neutral'}>
          {validity === undefined ? 'Consultando…' : validity ? `Socio vigente hasta el ${day(lastDayOf(validity.untilExclusive))}` : 'Sin membresía vigente'}
        </StatusBadge>
      }
    >
      <p className={styles.muted}>
        N.º {formatNumber(person.number)} · {person.kind === 'Menor' ? 'menor (paga su tutor)' : 'adulto'}
      </p>
      {error && <FormAlert inline>{error}</FormAlert>}

      <div className={styles.subsection}>
        <h3 className={styles.subTitle}>Solicitudes</h3>
        {!contracts ? (
          <p className={styles.muted}>Cargando…</p>
        ) : contracts.length === 0 ? (
          <p className={styles.muted}>Sin solicitudes CARTAQ.</p>
        ) : (
          <ul className={styles.list}>
            {paged.rows.map((c) => {
              const s = contractStatus(c);
              return (
                <li key={c.id} className={styles.box}>
                  <span className={styles.stack}>
                    <strong>
                      {KIND_LABEL[c.kind]} · {money(c.total)}
                    </strong>
                    <span>Creada {when(c.createdUtc)}</span>
                    {c.reviewedUtc && <span>Documentos aprobados {when(c.reviewedUtc)}</span>}
                    {c.state === 'Activada' && c.from && c.untilExclusive && (
                      <span>
                        Periodo: {day(c.from)} – {day(lastDayOf(c.untilExclusive))}
                      </span>
                    )}
                    {c.state === 'PagadaPendienteDefinicion' && <span>{c.pendingReason || 'Requiere revisión técnica del cobro.'}</span>}
                    {needsReview(c) && (
                      <Button loading={busy === c.id} disabled={busy !== null} onClick={() => void approve(c)}>
                        Aprobar documentos (revisión presencial)
                      </Button>
                    )}
                  </span>
                  <StatusBadge tone={s.tone}>{s.label}</StatusBadge>
                </li>
              );
            })}
          </ul>
        )}
        <ListPager {...paged} onChange={paged.setPage} label="Páginas de solicitudes" />
      </div>

      {plan?.enabled && !open && (
        <div className={styles.subsection}>
          <h3 className={styles.subTitle}>Nueva solicitud</h3>
          {!quote ? (
            <Button variant="secondary" loading={busy === 'quote'} disabled={busy !== null} onClick={() => void prepare()}>
              Preparar solicitud para {person.name}
            </Button>
          ) : (
            <>
              <p>
                {KIND_LABEL[quote.kind]}: {quote.enrollment > 0 ? `inscripción ${money(quote.enrollment)} + ` : ''}anualidad {money(quote.annual)} = <strong>{money(quote.total)}</strong>
              </p>
              <p className={styles.muted}>El cliente (o su tutor) paga desde su cuenta en «Membresías». El personal no cobra con tarjeta.</p>
              <div className={styles.toolbar}>
                <Button loading={busy === 'create'} disabled={busy !== null} onClick={() => void create()}>
                  Crear solicitud
                </Button>
                <Button variant="secondary" disabled={busy !== null} onClick={() => setQuote(null)}>
                  Cancelar
                </Button>
              </div>
            </>
          )}
        </div>
      )}

      {isAdmin && person.kind === 'Adulto' && <Regularize personId={person.id} onDone={() => void load()} />}
    </Section>
  );
}

/** Regularizar una membresía del flujo anterior (pagos de tienda). Solo Administrador, una vez por persona. */
function Regularize({ personId, onDone }: { personId: string; onDone: () => void }) {
  const [open, setOpen] = useState(false);
  const [covered, setCovered] = useState(true);
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const op = useRef<{ sig: string; id: string } | null>(null);

  async function submit() {
    if (reason.trim().length < 3) return toast.error('Escribe el motivo (por ejemplo, dónde verificaste la inscripción).');
    const ok = await confirmDialog({
      title: '¿Regularizar esta membresía anterior?',
      message: `Se registra una sola vez y no se puede cambiar. ${covered ? 'Su siguiente renovación costará solo la anualidad.' : 'Su siguiente contrato incluirá la inscripción.'} No mueve fechas ni cobra nada.`,
      confirmLabel: 'Regularizar',
    });
    if (!ok) return;
    const sig = `${covered}|${reason.trim()}`;
    if (op.current?.sig !== sig) op.current = { sig, id: crypto.randomUUID() };
    setBusy(true);
    try {
      await regularize(personId, { operationId: op.current.id, enrollmentCovered: covered, reason });
      toast.success('Membresía anterior regularizada.');
      setOpen(false);
      onDone();
    } catch (e) {
      toast.error(errorText(e, 'No pudimos regularizar.'));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className={styles.subsection}>
      <h3 className={styles.subTitle}>Membresía anterior</h3>
      {!open ? (
        <>
          <p className={styles.muted}>Solo si ya era socio con el registro anterior (pagado en tienda) y todavía no tiene solicitudes nuevas.</p>
          <Button variant="secondary" onClick={() => setOpen(true)}>
            Regularizar membresía anterior
          </Button>
        </>
      ) : (
        <>
          <Switch label="La inscripción ya está cubierta" showLabel checked={covered} onChange={setCovered} />
          <TextareaField label="Motivo" rows={2} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} placeholder="Inscripción verificada en expediente presencial" />
          <div className={styles.toolbar}>
            <Button loading={busy} onClick={() => void submit()}>
              Regularizar
            </Button>
            <Button variant="secondary" disabled={busy} onClick={() => setOpen(false)}>
              Cancelar
            </Button>
          </div>
        </>
      )}
    </div>
  );
}
