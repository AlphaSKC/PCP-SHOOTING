import { useCallback, useEffect, useMemo, useState } from 'react';
import { club } from '@/app/navigation';
import { Button, ButtonAnchor, ButtonLink, EmptyState, FormAlert, MenuSkeleton, MobileActionBar, PageHero, Photo, QuantityStepper, StatusBadge, TextareaField, TextField } from '@/components/ui';
import { IconCup, IconPlus } from '@/components/icons/icons';
import { useAuth } from '@/features/auth/AuthProvider';
import { getPublicMenu, groupMenu, type MenuItem } from '@/features/alimentos/alimentosApi';
import {
  MAX_QTY,
  NOTES_MAX,
  createMyFoodOrder,
  foodPayPath,
  isDisabledError,
  isFinished,
  listMyFoodOrders,
  onlineFoodPayment,
  ordersEnabled,
  type ApiFoodOrder,
} from '@/features/alimentos/ordenesApi';
import { StatusTracker } from '@/features/alimentos/StatusTracker';
import { Markdown } from '@/features/blog/Markdown';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { cx, formatMXN } from '@/lib/format';
import styles from './AlimentosPage.module.css';

const REFRESH_MS = 3 * 60 * 1000;
const TRACK_MS = 20 * 1000;
const KEY = 'pcp.alimentos.api.pedido';

type Mode = 'checking' | 'guest' | 'on' | 'off';

function loadQty(): Record<string, number> {
  try {
    return JSON.parse(sessionStorage.getItem(KEY) ?? '{}') as Record<string, number>;
  } catch {
    return {};
  }
}

function MenuCard({ item, qty, canOrder, onQty }: { item: MenuItem; qty: number; canOrder: boolean; onQty: (n: number) => void }) {
  const max = Math.min(MAX_QTY, item.stock);
  return (
    <li className={cx(styles.item, styles.apiItem, item.soldOut && styles.apiSoldOut)}>
      {item.imageUrl && (
        <div className={styles.apiPhoto}>
          <Photo src={item.imageUrl} alt={item.name} />
        </div>
      )}
      <div className={styles.itemText}>
        <h3 className={styles.itemName}>
          {item.name}
          {item.adultsOnly && (
            <span className={styles.adultTag} title="Solo mayores de 18 años">
              +18
            </span>
          )}
        </h3>
        {item.description && <p className={styles.itemDesc}>{item.description}</p>}
        {item.notes && <Markdown className={styles.apiNotes}>{item.notes}</Markdown>}
        <div className={styles.apiFoot}>
          <strong className={styles.itemPrice}>{formatMXN(item.price)}</strong>
          {item.soldOut ? (
            <span className={styles.soldOut}>Agotado</span>
          ) : canOrder ? (
            qty > 0 ? (
              <QuantityStepper label={item.name} value={qty} min={0} max={max} onChange={onQty} />
            ) : (
              <Button variant="secondary" iconStart={<IconPlus size={16} />} onClick={() => onQty(1)} aria-label={`Agregar ${item.name}`}>
                Agregar
              </Button>
            )
          ) : null}
        </div>
      </div>
    </li>
  );
}

/** Resumen de un pedido con su seguimiento (F44: Pendiente de pago → Recibido → En preparación → Listo → Entregado). */
function OrderSummary({ order }: { order: ApiFoodOrder }) {
  const ready = order.status === 'listo';
  if (order.status === 'pendiente_pago' || order.status === 'vencida') {
    const pending = order.status === 'pendiente_pago';
    return (
      <div className={styles.confirm} role="status">
        <StatusBadge status={order.status} />
        <p>
          {pending
            ? 'Falta pagar con tarjeta para que lo preparemos. Si no se paga a tiempo, el pedido se cancela solo.'
            : 'Este pedido venció porque no se pagó a tiempo. No se te cobró nada: arma uno nuevo cuando quieras.'}
        </p>
        <dl className={styles.totals}>
          <div className={styles.grand}>
            <dt>{pending ? 'Total a pagar' : 'Total'}</dt>
            <dd>{formatMXN(order.total)}</dd>
          </div>
        </dl>
        {/* Página propia de pago (documento completo: la seguridad de Clip se aplica al cargarla). */}
        {pending && (
          <ButtonAnchor href={foodPayPath(order.id)} size="lg" fullWidth>
            Pagar ahora · {formatMXN(order.total)}
          </ButtonAnchor>
        )}
      </div>
    );
  }
  return (
    <div className={styles.confirm} role="status">
      {order.status === 'no_recogido' || order.status === 'cerrada_faltante' ? <StatusBadge status={order.status} /> : <StatusTracker status={order.status} />}
      {order.hasOpenShortages && order.status !== 'cerrada_faltante' && <StatusBadge tone="warning">Falta un producto</StatusBadge>}
      <p>
        {order.status === 'no_recogido'
          ? 'Este pedido se cerró porque no se recogió. Si tienes dudas, pregunta en la barra con tu folio.'
          : order.status === 'cerrada_faltante'
          ? 'Este pedido se cerró sin cobro porque nos faltó producto. Disculpa la molestia; pregunta en la barra si quieres pedir otra cosa.'
          : order.hasOpenShortages
          ? `Nos falta un producto de tu pedido y lo estamos resolviendo. Pregunta en la barra con tu folio ${order.folio}.`
          : order.status === 'entregado'
          ? '¡Entregado! Buen provecho.'
          : ready
            ? `¡Tu pedido está listo! Recógelo en la barra con tu folio ${order.folio}.`
            : `Recibimos tu pedido. Recógelo en la barra con tu folio ${order.folio} cuando esté listo; esta página se actualiza sola.`}
      </p>
      <dl className={styles.totals}>
        {order.lines.map((l) => (
          <div key={l.id}>
            <dt>
              {l.name} × {l.quantity}
            </dt>
            <dd>{formatMXN(l.unitPrice * l.quantity)}</dd>
          </div>
        ))}
        <div className={styles.grand}>
          <dt>{order.paid ? 'Pagado' : order.paymentDueUtc ? 'Por pagar' : 'A pagar en barra'}</dt>
          <dd>{formatMXN(order.total)}</dd>
        </div>
      </dl>
      {order.notes && <p className={styles.payNote}>Notas: {order.notes}</p>}
    </div>
  );
}

/**
 * Carta con la API (GET /api/alimentos) y pedido en línea (A01, POST /api/ordenes-alimentos).
 * Pago solo con tarjeta y por adelantado (cliente, 28 dic; F44): al enviar el pedido se pasa a pagarlo con Clip en
 * `/alimentos/pedido/:id`; se prepara cuando el pago se confirma. Si la API no tiene pago en línea (`pagoEnLinea=false`),
 * se conserva el flujo anterior. Sin cuenta o con el módulo apagado: solo consulta.
 */
export function AlimentosApiPage() {
  const { user, status: authStatus } = useAuth();
  const authLoading = authStatus === 'loading';
  const [refresh, setRefresh] = useState(0);
  const { data: menu, loading, error } = useAsync(getPublicMenu, [refresh]);
  const [q, setQ] = useState('');
  const [mode, setMode] = useState<Mode>('checking');
  const [qty, setQty] = useState<Record<string, number>>(loadQty);
  const [notes, setNotes] = useState('');
  const [op, setOp] = useState<string | null>(null);
  const [sending, setSending] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [mine, setMine] = useState<ApiFoodOrder[]>([]);
  const [shown, setShown] = useState<string | null>(null);
  /** F44: la API cobra en línea antes de preparar. */
  const [online, setOnline] = useState(false);

  // La carta cambia con el inventario: se vuelve a consultar cada 3 min y al regresar a la pestaña.
  useEffect(() => {
    const timer = window.setInterval(() => setRefresh((n) => n + 1), REFRESH_MS);
    const onVisible = () => document.visibilityState === 'visible' && setRefresh((n) => n + 1);
    document.addEventListener('visibilitychange', onVisible);
    return () => {
      window.clearInterval(timer);
      document.removeEventListener('visibilitychange', onVisible);
    };
  }, []);

  // ¿Se puede pedir en línea? Que el módulo esté activo (F26, consulta pública) y, para pedir, tener sesión.
  useEffect(() => {
    if (authLoading) return;
    let alive = true;
    void ordersEnabled().then((on) => {
      if (!alive) return;
      setOnline(onlineFoodPayment() === true);
      if (on === false) setMode('off');
      else setMode(user ? 'on' : 'guest');
    });
    return () => {
      alive = false;
    };
  }, [user, authLoading]);

  useEffect(() => {
    try {
      sessionStorage.setItem(KEY, JSON.stringify(qty));
    } catch {
      /* sin almacenamiento */
    }
  }, [qty]);

  // Mis pedidos (con sesión): se actualizan solos mientras alguno no se ha entregado.
  const loadMine = useCallback(async () => {
    try {
      setMine(await listMyFoodOrders());
    } catch {
      /* el seguimiento no es crítico */
    }
  }, []);
  const active = mine.filter((o) => !isFinished(o));
  useEffect(() => {
    if (mode !== 'on') return;
    void loadMine();
  }, [mode, loadMine]);
  useEffect(() => {
    if (mode !== 'on' || active.length === 0) return;
    const t = window.setInterval(() => void loadMine(), TRACK_MS);
    return () => window.clearInterval(t);
  }, [mode, active.length, loadMine]);

  const visible = useMemo(() => {
    const t = q.trim().toLowerCase();
    const list = (menu ?? []).filter((m) => !t || `${m.name} ${m.description ?? ''}`.toLowerCase().includes(t));
    return [...list].sort((a, b) => Number(a.soldOut) - Number(b.soldOut));
  }, [menu, q]);

  // Solo cuenta lo que sigue en la carta y con existencias (topado a lo disponible).
  const lines = useMemo(
    () =>
      (menu ?? []).flatMap((item) => {
        const n = Math.min(qty[item.id] ?? 0, item.stock, MAX_QTY);
        return n > 0 && !item.soldOut ? [{ item, quantity: n }] : [];
      }),
    [menu, qty],
  );
  const count = lines.reduce((s, l) => s + l.quantity, 0);
  const total = lines.reduce((s, l) => s + l.item.price * l.quantity, 0);

  const setItemQty = (id: string, n: number) => {
    setOp(null); // otro contenido = otra solicitud
    setFormError(null);
    setQty((prev) => {
      const next = { ...prev };
      if (n <= 0) delete next[id];
      else next[id] = n;
      return next;
    });
  };

  async function submit() {
    if (count === 0) return setFormError('Agrega al menos un producto.');
    setSending(true);
    setFormError(null);
    const operationId = op ?? crypto.randomUUID();
    setOp(operationId);
    try {
      const order = await createMyFoodOrder(
        operationId,
        lines.map((l) => ({ productId: l.item.id, quantity: l.quantity })),
        notes,
      );
      setOp(null);
      setQty({});
      setNotes('');
      try {
        sessionStorage.removeItem(KEY);
      } catch {
        /* sin almacenamiento */
      }
      // F44: directo a pagar (página propia; documento completo por la seguridad de Clip).
      if (order.status === 'pendiente_pago' && order.paymentDueUtc) {
        window.location.assign(foodPayPath(order.id));
        return;
      }
      setShown(order.id);
      setMine((list) => [order, ...list.filter((o) => o.id !== order.id)]);
      setRefresh((n) => n + 1);
      document.getElementById('tu-pedido')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    } catch (e) {
      if (isDisabledError(e)) {
        setMode('off');
        setFormError(null);
      } else if (e instanceof ApiError && e.status === 409 && lines.some((l) => l.item.adultsOnly)) {
        // F39: productos +18 exigen cuenta con fecha de nacimiento y 18 años cumplidos (la API rechaza la orden completa).
        setOp(null);
        setFormError(
          `${e.message} Los productos marcados +18 solo se venden a mayores de edad con su fecha de nacimiento registrada en Perfil → Mi familia. Quítalos del pedido o regístrala.`,
        );
      } else if (e instanceof ApiError && e.status === 409) {
        // Existencias insuficientes u otra solicitud con el mismo id: se recarga la carta y se arma una nueva.
        setOp(null);
        setRefresh((n) => n + 1);
        setFormError(`${e.message} Actualizamos la carta: revisa tu pedido.`);
      } else {
        setFormError(e instanceof ApiError ? e.message : 'No pudimos enviar tu pedido. Intenta de nuevo.');
      }
    } finally {
      setSending(false);
    }
  }

  const canOrder = mode === 'on';
  const current = mine.find((o) => o.id === shown) ?? null;
  const others = active.filter((o) => o.id !== shown);

  const info =
    mode === 'on'
      ? online
        ? 'Arma tu pedido y págalo con tarjeta en línea: lo preparamos en cuanto se confirma el pago y lo recoges en la barra con tu folio. Precios en pesos mexicanos.'
        : 'Arma tu pedido y recógelo en la barra con tu folio. El pago es solo con tarjeta. Precios en pesos mexicanos.'
      : mode === 'guest'
        ? 'Para pedir en línea inicia sesión con tu cuenta. También puedes pedir directamente en la barra del club. Precios en pesos mexicanos.'
        : 'Por ahora los alimentos se piden y pagan en la barra del club. El pedido en línea llegará pronto. Precios en pesos mexicanos.';

  const panel = (
    <aside id="tu-pedido" className={styles.panel} aria-labelledby="pedido-titulo">
      <h2 id="pedido-titulo" className={styles.panelTitle}>
        {current ? `Pedido ${current.folio}` : `Tu pedido${count ? ` (${count})` : ''}`}
      </h2>
      {current ? (
        <>
          <OrderSummary order={current} />
          <Button variant="secondary" size="lg" fullWidth onClick={() => setShown(null)}>
            Hacer otro pedido
          </Button>
        </>
      ) : count === 0 ? (
        <EmptyState icon={IconCup} title="Tu pedido está vacío" description="Agrega bebidas, snacks o comida de la carta." className={styles.empty} />
      ) : (
        <div className={styles.form}>
          <ul className={styles.lines}>
            {lines.map(({ item, quantity }) => (
              <li key={item.id}>
                <span className={styles.lineName}>{item.name}</span>
                <QuantityStepper label={item.name} value={quantity} min={0} max={Math.min(MAX_QTY, item.stock)} onChange={(v) => setItemQty(item.id, v)} />
                <strong>{formatMXN(item.price * quantity)}</strong>
              </li>
            ))}
          </ul>
          <TextareaField
            label="Notas (opcional)"
            placeholder="Sin hielo, sin cebolla…"
            rows={2}
            maxLength={NOTES_MAX}
            value={notes}
            onChange={(e) => {
              setOp(null);
              setNotes(e.target.value);
            }}
          />
          <dl className={styles.totals}>
            <div className={styles.grand}>
              <dt>Total</dt>
              <dd>{formatMXN(total)}</dd>
            </div>
          </dl>
          {formError && <FormAlert>{formError}</FormAlert>}
          <p className={styles.payNote}>
            {online
              ? 'Al continuar pasas a pagar con tarjeta. Tienes unos minutos para pagar; si no, el pedido se cancela solo. Recoges en la barra con tu folio.'
              : 'Recoges en la barra con tu folio. Pago solo con tarjeta.'}
          </p>
          <Button size="lg" fullWidth loading={sending} onClick={() => void submit()} className={styles.desktopSubmit}>
            {online ? 'Continuar al pago' : 'Enviar pedido'} · {formatMXN(total)}
          </Button>
        </div>
      )}
      {others.length > 0 && (
        <div className={styles.form}>
          <h3 className={styles.panelTitle}>Tus pedidos en curso</h3>
          <ul className={styles.lines}>
            {others.map((o) => (
              <li key={o.id}>
                <button type="button" className={cx(styles.lineName, styles.orderLink)} onClick={() => setShown(o.id)}>
                  {o.folio} · {formatMXN(o.total)}
                </button>
                <StatusBadge status={o.status} />
              </li>
            ))}
          </ul>
        </div>
      )}
    </aside>
  );

  return (
    <>
      <title>Alimentos y bebidas · PCP Shooting</title>
      <meta name="description" content="Carta de bebidas, snacks y comida de PCP Shooting. Pide en línea y recoge en la barra del club." />

      <PageHero eyebrow="Alimentos y bebidas" title="Nuestra carta" lead="Bebidas, snacks y comida para tu visita. Pide en línea o en barra y recoge en el club." />

      <div className={cx('container', canOrder ? styles.layout : styles.apiLayout)}>
        <div className={styles.menu}>
          <div className={styles.apiInfo} role="note">
            <IconCup size={22} />
            <p>
              <strong>¿Cómo pedir?</strong> {info}
            </p>
            {mode === 'guest' && (
              <ButtonLink to={`/login?next=${encodeURIComponent('/alimentos')}`} variant="secondary">
                Iniciar sesión
              </ButtonLink>
            )}
          </div>

          <section className={styles.menu} aria-labelledby="carta">
            <div className={styles.menuHead}>
              <h2 id="carta" className={styles.menuTitle}>
                Carta
              </h2>
              {(menu?.length ?? 0) > 6 && <TextField label="Buscar en la carta" hideLabel placeholder="Buscar: corona, agua, tacos…" value={q} onChange={(e) => setQ(e.target.value)} />}
            </div>

            {loading && !menu ? (
              <MenuSkeleton />
            ) : error && !menu ? (
              <EmptyState title="No pudimos cargar la carta" description="Intenta de nuevo en un momento." />
            ) : visible.length === 0 ? (
              <EmptyState
                title={q ? 'No encontramos ese producto' : 'La carta se publicará pronto'}
                description={q ? 'Prueba con otra palabra.' : 'Mientras tanto, pregunta en barra o por WhatsApp qué tenemos hoy.'}
                action={
                  q ? undefined : (
                    <ButtonAnchor href={club.whatsappHref} target="_blank" rel="noreferrer" variant="secondary">
                      Preguntar por WhatsApp
                    </ButtonAnchor>
                  )
                }
              />
            ) : (
              // F39: por secciones si los productos las traen; si no, una sola lista.
              groupMenu(visible).map((g) => (
                <div key={g.section ?? 'carta'} className={styles.menuSection}>
                  {g.section && <h3 className={styles.sectionTitle}>{g.section}</h3>}
                  <ul className={styles.items}>
                    {[...g.items].sort((a, b) => Number(a.soldOut) - Number(b.soldOut)).map((m) => (
                      <MenuCard key={m.id} item={m} qty={qty[m.id] ?? 0} canOrder={canOrder} onQty={(n) => setItemQty(m.id, n)} />
                    ))}
                  </ul>
                </div>
              ))
            )}
          </section>
        </div>

        {canOrder && panel}
      </div>

      {canOrder && !current && count > 0 && (
        <MobileActionBar label={`Tu pedido · ${count} producto${count === 1 ? '' : 's'}`} amount={total}>
          <Button size="lg" fullWidth onClick={() => document.getElementById('tu-pedido')?.scrollIntoView({ behavior: 'smooth', block: 'start' })}>
            Ver mi pedido
          </Button>
        </MobileActionBar>
      )}
    </>
  );
}
