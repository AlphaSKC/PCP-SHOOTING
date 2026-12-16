import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { Button, ButtonLink, EmptyState, FormAlert, PageHero, StatusBadge } from '@/components/ui';
import { IconCheck } from '@/components/icons/icons';
import { useAuth } from '@/features/auth/AuthProvider';
import { KIND_LABEL, contractStatus, createContract, getPlan, getQuote, getRecharge, listMyContracts, type Contract, type Quote } from '@/features/cartaq/api';
import { formatNumber, getMyPerson, listMyMinors, type Person } from '@/features/clientes/api';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { usePaged } from '@/lib/usePaged';
import { ListPager } from '@/components/ui';
import styles from './MembresiasApi.module.css';

const money = (n: number) => formatMXN(n).replace(' MXN', '');

/** Membresía CARTAQ conectada a la API (V1, 15 dic): plan anual, solicitud en línea, revisión presencial, pago con Clip y activación. */
export default function MembresiasApi() {
  const plan = useAsync(getPlan, []);
  const recharge = useAsync(getRecharge, []);
  const { user } = useAuth();
  const p = plan.data;

  return (
    <>
      <title>Membresía CARTAQ · PCP Shooting</title>
      <PageHero eyebrow="Membresía CARTAQ" title="Hazte socio del club" lead="Membresía anual personal. Pago único por año, renovación manual y sin cargos automáticos." />
      <div className={`container ${styles.main}`}>
        {plan.error ? (
          <EmptyState title="No pudimos cargar la membresía" description="Revisa tu conexión e intenta de nuevo." action={<Button onClick={() => window.location.reload()}>Reintentar</Button>} />
        ) : !p ? (
          <p className={styles.muted}>Cargando…</p>
        ) : (
          <div className={styles.layout}>
            <section className={styles.card} aria-labelledby="plan-titulo">
              <span className={styles.eyebrow}>Plan anual</span>
              <h2 id="plan-titulo" className={styles.title}>
                CARTAQ
              </h2>
              <dl className={styles.prices}>
                <div>
                  <dt>Inscripción (una sola vez)</dt>
                  <dd>{money(p.enrollment)}</dd>
                </div>
                <div>
                  <dt>Anualidad</dt>
                  <dd>{money(p.annual)}</dd>
                </div>
                <div className={styles.total}>
                  <dt>Primer año</dt>
                  <dd>{money(p.firstTotal)} MXN</dd>
                </div>
                <div>
                  <dt>Renovación anual</dt>
                  <dd>{money(p.annual)}</dd>
                </div>
              </dl>
              <ul className={styles.points}>
                <li>
                  <IconCheck size={16} strokeWidth={3} /> Socio paga el {p.rechargePct}% en recargas
                  {recharge.data?.member != null && recharge.data.unit ? ` (${money(recharge.data.member)} ${recharge.data.unit.toLowerCase()})` : ''}.
                </li>
                <li>
                  <IconCheck size={16} strokeWidth={3} /> Membresía personal: cada adulto la suya; los menores, pagada por su tutor.
                </li>
                <li>
                  <IconCheck size={16} strokeWidth={3} /> Sin cobros automáticos: tú decides cuándo renovar.
                </li>
              </ul>
              <ol className={styles.steps}>
                <li>
                  <strong>Solicítala aquí.</strong> Eliges para quién es y ves el total.
                </li>
                <li>
                  <strong>Lleva tus documentos al club.</strong> Recepción los revisa en persona.
                </li>
                <li>
                  <strong>Paga en línea.</strong> El pago se habilita al aprobar tus documentos.
                </li>
                <li>
                  <strong>Listo.</strong> Tu membresía se activa al confirmarse el pago.
                </li>
              </ol>
            </section>

            <section className={styles.card} aria-labelledby="solicitar-titulo">
              <h2 id="solicitar-titulo" className={styles.title}>
                Solicitar
              </h2>
              {!p.enabled ? (
                <p className={styles.notice}>La solicitud en línea está pausada por ahora. Pregunta en Recepción o escríbenos para inscribirte.</p>
              ) : !user ? (
                <>
                  <p className={styles.muted}>Inicia sesión para solicitar tu membresía.</p>
                  <ButtonLink to="/login?next=/membresias" size="lg">
                    Iniciar sesión
                  </ButtonLink>
                </>
              ) : (
                <SignupForm testOnly={p.testOnly} />
              )}
              {user && <MyRequests />}
            </section>
          </div>
        )}
      </div>
    </>
  );
}

function SignupForm({ testOnly }: { testOnly: boolean }) {
  const navigate = useNavigate();
  const me = useAsync(getMyPerson, []);
  const minors = useAsync(listMyMinors, []);
  const [personId, setPersonId] = useState<string | null>(null);
  const [quote, setQuote] = useState<Quote | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const op = useRef<{ sig: string; id: string } | null>(null);

  const people: Person[] = [...(me.data ? [me.data] : []), ...(minors.data ?? []).filter((m) => m.active)];

  useEffect(() => {
    setQuote(null);
    setError(null);
    if (!personId) return;
    let alive = true;
    getQuote(personId).then(
      (q) => alive && setQuote(q),
      (e) => alive && setError(e instanceof ApiError ? e.message : 'No pudimos calcular el total.'),
    );
    return () => {
      alive = false;
    };
  }, [personId]);

  async function submit() {
    if (!quote) return;
    const sig = JSON.stringify(quote);
    if (op.current?.sig !== sig) op.current = { sig, id: crypto.randomUUID() };
    setBusy(true);
    setError(null);
    try {
      const c = await createContract(quote, op.current.id);
      navigate(`/membresias/contratacion/${c.id}`);
    } catch (e) {
      setError(e instanceof ApiError ? e.message : 'No pudimos crear la solicitud. Intenta de nuevo: no se duplicará.');
    } finally {
      setBusy(false);
    }
  }

  if (me.loading || minors.loading) return <p className={styles.muted}>Cargando tus datos…</p>;
  if (me.data === null) {
    return (
      <p className={styles.muted}>
        Primero completa tu fecha de nacimiento en <Link to="/perfil#familia">tu perfil</Link> para tener tu matrícula.
      </p>
    );
  }
  if (me.data === undefined) return <p className={styles.muted}>Solicitud en línea: pendiente.</p>;

  return (
    <div className={styles.form}>
      {testOnly && <p className={styles.notice}>Ambiente de pruebas: los pagos son de prueba y no se cobra dinero real.</p>}
      <fieldset className={styles.who}>
        <legend>¿Para quién es la membresía?</legend>
        {people.map((x) => (
          <label key={x.id} className={styles.option}>
            <input type="radio" name="beneficiario" checked={personId === x.id} onChange={() => setPersonId(x.id)} />
            <span>
              <strong>{x.id === me.data?.id ? `Para mí · ${x.name}` : `${x.name} (menor)`}</strong>
              <small>N.º {formatNumber(x.number)}</small>
            </span>
          </label>
        ))}
      </fieldset>
      {error && <FormAlert>{error}</FormAlert>}
      {quote && (
        <dl className={styles.prices}>
          <div>
            <dt>Tipo</dt>
            <dd>{KIND_LABEL[quote.kind]}</dd>
          </div>
          {quote.enrollment > 0 && (
            <div>
              <dt>Inscripción</dt>
              <dd>{money(quote.enrollment)}</dd>
            </div>
          )}
          <div>
            <dt>Anualidad</dt>
            <dd>{money(quote.annual)}</dd>
          </div>
          <div className={styles.total}>
            <dt>Total</dt>
            <dd>{money(quote.total)} MXN</dd>
          </div>
        </dl>
      )}
      <Button size="lg" fullWidth loading={busy} disabled={!quote} onClick={() => void submit()}>
        Solicitar membresía
      </Button>
      <p className={styles.muted}>Todavía no se cobra nada: primero Recepción revisa tus documentos en el club.</p>
    </div>
  );
}

function MyRequests() {
  const list = useAsync(listMyContracts, []);
  const items = [...(list.data ?? [])].sort((a, b) => b.createdUtc.localeCompare(a.createdUtc));
  const paged = usePaged(items, 3);
  if (!list.data || items.length === 0) return null;
  return (
    <div className={styles.requests}>
      <h3 className={styles.subTitle}>Tus solicitudes</h3>
      <ul className={styles.list}>
        {paged.rows.map((c: Contract) => {
          const s = contractStatus(c);
          return (
            <li key={c.id}>
              <Link to={`/membresias/contratacion/${c.id}`} className={styles.request}>
                <span>
                  <strong>{KIND_LABEL[c.kind]}</strong>
                  <small>{money(c.total)} MXN</small>
                </span>
                <StatusBadge tone={s.tone}>{s.label}</StatusBadge>
              </Link>
            </li>
          );
        })}
      </ul>
      <ListPager {...paged} onChange={paged.setPage} label="Páginas de solicitudes" />
    </div>
  );
}
