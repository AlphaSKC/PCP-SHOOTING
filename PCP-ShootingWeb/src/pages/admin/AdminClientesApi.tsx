import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router';
import { AdminPageHeader } from '@/components/layout/AdminPageHeader';
import { Button, Chip, ChipGroup, DataTable, EmptyState, FormAlert, KpiCard, KpiGrid, ListPager, SelectField, StatusBadge, Switch, TextField, type Column } from '@/components/ui';
import { IconChat, IconDownload, IconEye, IconPencil, IconPhone } from '@/components/icons/icons';
import { money, shortDayYear, when } from '@/features/admin/format';
import {
  addMonths,
  clubDate,
  clubWhen,
  currentMembership,
  getMoreReservations,
  getClientHistory,
  lastDay,
  listClients,
  renewMembership,
  setClientActive,
  todayClub,
  type Client,
  type ClientHistory,
} from '@/features/admin/clientesApi';
import { STATE_VIEW } from '@/features/admin/reservasAdminApi';
import { downloadCsv, waLink } from '@/features/admin/store';
import { AdminBody, AdminDrawer, DemoNote, IconAction, RowActions } from '@/features/admin/ui';
import { ClientPackageLoyalty } from '@/features/fidelidad/ClientPackageLoyalty';
import { ATTENDANCE_BADGE } from '@/features/llegadas/api';
import { formatNumber } from '@/features/clientes/api';
import { ClientMinors } from '@/features/clientes/ClientMinors';
import { ApiError } from '@/lib/api';
import { confirmDialog } from '@/lib/confirm';
import { usePaged } from '@/lib/usePaged';
import styles from './AdminShared.module.css';

/** Elementos por página en cada lista de la ficha del cliente. */
const FICHA_PAGE = 3;

type Filter = 'todos' | 'activos' | 'inactivos';
type Msg = { tone: 'error' | 'success'; text: string } | null;
const errorText = (e: unknown, fallback: string) => (e instanceof ApiError ? e.message : fallback);
const PAYMENT_LABEL = ['Pendiente', 'Confirmado', 'Rechazado', 'Cancelado'];
const ORDER_LABEL: Record<string, string> = { pendiente_pago: 'Pendiente de pago', pagado: 'Pagado', entregado: 'Recogido', cancelada: 'Cancelado' };

/** Clientes conectados a la API: lista, ficha con historial, cuenta activa y membresía CARTAQ. */
export default function AdminClientesApi() {
  const [clients, setClients] = useState<Client[]>([]);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [loadError, setLoadError] = useState('');
  const [filter, setFilter] = useState<Filter>('todos');
  const [q, setQ] = useState('');

  const [selectedId, setSelectedId] = useState<string | null>(null);
  /** Panel lateral: «ver» (solo consulta) o «editar» (membresía, menores, premios, cuenta). Cerrado = lista a todo el ancho. */
  const [mode, setMode] = useState<'ver' | 'editar' | null>(null);
  const [history, setHistory] = useState<ClientHistory | null>(null);
  const [historyError, setHistoryError] = useState<string | null>(null);
  const [msg, setMsg] = useState<Msg>(null);
  const [busy, setBusy] = useState<'active' | 'renew' | 'more' | null>(null);
  const [renew, setRenew] = useState({ paymentId: '', from: todayClub(), months: '12', op: crypto.randomUUID() });

  // Ficha: cada lista muestra 3 y el resto en páginas, para no saturar.
  const membershipsPaged = usePaged(history?.memberships ?? [], FICHA_PAGE);
  const ordersPaged = usePaged(history?.orders ?? [], FICHA_PAGE);
  const paymentsPaged = usePaged(history?.payments ?? [], FICHA_PAGE);
  const [resPage, setResPage] = useState(1);
  const historyId = history?.profile.id;
  useEffect(() => {
    membershipsPaged.setPage(1);
    ordersPaged.setPage(1);
    paymentsPaged.setPage(1);
    setResPage(1);
    // Solo al cambiar de cliente: cada lista vuelve a la página 1.
  }, [historyId]);

  const load = useCallback(async () => {
    try {
      setClients(await listClients());
      setStatus('ready');
    } catch (e) {
      setLoadError(errorText(e, 'No pudimos cargar los clientes.'));
      setStatus('error');
    }
  }, []);
  useEffect(() => void load(), [load]);

  const openHistory = useCallback(async (id: string) => {
    setHistory(null);
    setHistoryError(null);
    try {
      setHistory(await getClientHistory(id));
    } catch (e) {
      setHistoryError(errorText(e, 'No pudimos cargar la ficha.'));
    }
  }, []);

  const visible = useMemo(() => {
    const t = q.trim().toLowerCase();
    const digits = t.replace(/\D/g, '');
    return clients.filter(
      (c) =>
        (filter === 'todos' || (filter === 'activos' ? c.active : !c.active)) &&
        // Nombre/teléfono por texto; matrícula por dígitos (admite «583 194 726»).
        (!t || `${c.name} ${c.phone ?? ''}`.toLowerCase().includes(t) || (digits.length >= 3 && (c.number ?? '').includes(digits))),
    );
  }, [clients, filter, q]);

  /** Abre la ficha en «ver» o «editar». Si es el mismo cliente, solo cambia de modo (sin recargar). */
  function open(c: Client, next: 'ver' | 'editar') {
    setMode(next);
    setMsg(null);
    if (c.id === selectedId && history) return;
    setSelectedId(c.id);
    setRenew({ paymentId: '', from: todayClub(), months: '12', op: crypto.randomUUID() });
    void openHistory(c.id);
  }

  function close() {
    setMode(null);
    setMsg(null);
  }

  /**
   * Reservas: la API las da en páginas de 50; la ficha muestra 3 por página.
   * Al ir a una página que aún no está cargada, se piden las siguientes páginas de la API.
   */
  async function goToReservationsPage(page: number) {
    if (!history) return;
    const needed = Math.min(page * FICHA_PAGE, history.reservationsTotal);
    if (needed <= history.reservations.length) return setResPage(page);
    setBusy('more');
    try {
      let loaded = history.reservations;
      let apiPage = history.reservationsPage;
      let total = history.reservationsTotal;
      while (loaded.length < needed && loaded.length < total) {
        apiPage += 1;
        const more = await getMoreReservations(history.profile.id, apiPage);
        if (more.items.length === 0) break;
        loaded = [...loaded, ...more.items];
        total = more.total;
      }
      setHistory((h) => (h ? { ...h, reservations: loaded, reservationsTotal: total, reservationsPage: apiPage } : h));
      setResPage(Math.min(page, Math.max(1, Math.ceil(loaded.length / FICHA_PAGE))));
    } catch (e) {
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos cargar más reservas.') });
    } finally {
      setBusy(null);
    }
  }

  const selected = clients.find((c) => c.id === selectedId) ?? null;
  const membership = history ? currentMembership(history.memberships) : null;
  const usedPayments = new Set(history?.memberships.map((m) => m.paymentId));
  const usablePayments = (history?.payments ?? []).filter((p) => p.status === 1 && !usedPayments.has(p.id));

  async function onToggle(active: boolean) {
    if (!selected) return;
    if (
      !active &&
      !(await confirmDialog({
        title: `¿Desactivar la cuenta de ${selected.name}?`,
        message: 'No podrá iniciar sesión ni comprar hasta que la vuelvas a activar. Su historial se conserva.',
        confirmLabel: 'Desactivar',
        tone: 'danger',
      }))
    )
      return;
    setBusy('active');
    setMsg(null);
    try {
      await setClientActive(selected.id, active);
      await load();
      await openHistory(selected.id);
      setMsg({ tone: 'success', text: active ? 'Cuenta activada.' : 'Cuenta desactivada.' });
    } catch (e) {
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos cambiar la cuenta.') });
    } finally {
      setBusy(null);
    }
  }

  async function onRenew() {
    if (!selected) return;
    if (!renew.paymentId) return setMsg({ tone: 'error', text: 'Elige el pago confirmado con el que se cubrió la membresía.' });
    const months = Number(renew.months);
    if (!renew.from || !Number.isInteger(months) || months < 1) return setMsg({ tone: 'error', text: 'Indica la fecha de inicio y la duración en meses.' });
    setBusy('renew');
    setMsg(null);
    try {
      await renewMembership({ operationId: renew.op, userId: selected.id, paymentId: renew.paymentId, from: renew.from, untilExclusive: addMonths(renew.from, months) });
      await openHistory(selected.id);
      setRenew({ paymentId: '', from: todayClub(), months: renew.months, op: crypto.randomUUID() });
      setMsg({ tone: 'success', text: 'Membresía registrada.' });
    } catch (e) {
      setMsg({ tone: 'error', text: errorText(e, 'No pudimos registrar la membresía.') });
    } finally {
      setBusy(null);
    }
  }

  const cols: Column<Client>[] = [
    { key: 'name', header: 'Cliente', primary: true, strong: true, render: (c) => c.name },
    { key: 'phone', header: 'Celular', render: (c) => c.phone ?? <span className={styles.muted}>Sin teléfono</span> },
    { key: 'number', header: 'N.º de cliente', render: (c) => (c.number ? formatNumber(c.number) : <span className={styles.muted}>—</span>) },
    { key: 'status', header: 'Cuenta', render: (c) => <StatusBadge status={c.active ? 'activo' : 'pausado'} /> },
    {
      key: 'actions',
      header: 'Acciones',
      align: 'end',
      render: (c) => (
        <RowActions>
          {c.phone && <IconAction label={`WhatsApp a ${c.name}`} tone="whatsapp" icon={<IconChat size={18} />} href={waLink(c.phone, `Hola ${c.name.split(' ')[0]}, te escribimos de PCP Shooting.`)} external />}
          <IconAction label={`Ver ficha de ${c.name}`} icon={<IconEye size={18} />} onClick={() => open(c, 'ver')} />
          <IconAction label={`Editar ${c.name}`} tone="primary" icon={<IconPencil size={18} />} onClick={() => open(c, 'editar')} />
        </RowActions>
      ),
    },
  ];

  return (
    <>
      <title>Clientes · Panel PCP</title>
      <AdminPageHeader
        title="Clientes"
        subtitle="Cuentas, historial de compras y membresías CARTAQ"
        actions={
          <Button
            variant="secondary"
            iconStart={<IconDownload size={16} />}
            disabled={clients.length === 0}
            onClick={() => downloadCsv('clientes.csv', [['Cliente', 'Celular', 'N.º de cliente', 'Cuenta'], ...clients.map((c) => [c.name, c.phone ?? '', c.number ?? '', c.active ? 'Activa' : 'Desactivada'])])}
          >
            Exportar
          </Button>
        }
      />
      <AdminBody>
        {status === 'error' ? (
          <EmptyState title="No pudimos cargar los clientes" description={loadError} action={<Button onClick={() => void load()}>Reintentar</Button>} />
        ) : (
          <>
            <KpiGrid>
              <KpiCard label="Clientes" value={String(clients.length)} hint="Cuentas registradas" highlight />
              <KpiCard label="Activos" value={String(clients.filter((c) => c.active).length)} hint="Pueden iniciar sesión" />
              <KpiCard label="Desactivados" value={String(clients.filter((c) => !c.active).length)} hint="Sin acceso" />
            </KpiGrid>
            <DemoNote>Pendiente en la API: cartas responsivas y última visita (llegan con el registro de llegadas, R06). Una reserva pagada no significa que el cliente asistió.</DemoNote>

                            <>
                  <div className={styles.toolbar}>
                    <ChipGroup label="Filtrar">
                      <Chip selected={filter === 'todos'} onClick={() => setFilter('todos')}>Todos ({clients.length})</Chip>
                      <Chip selected={filter === 'activos'} onClick={() => setFilter('activos')}>Activos</Chip>
                      <Chip selected={filter === 'inactivos'} onClick={() => setFilter('inactivos')}>Desactivados</Chip>
                    </ChipGroup>
                    <TextField label="Buscar cliente" placeholder="Nombre, teléfono o n.º de cliente" value={q} onChange={(e) => setQ(e.target.value)} className={styles.search} />
                  </div>
                  <div className={styles.tableCard}>
                    <DataTable
                      caption="Clientes"
                      columns={cols}
                      rows={visible}
                      rowKey={(c) => c.id}
                      onRowClick={(c) => open(c, 'ver')}
                      selectedKey={mode ? selectedId ?? undefined : undefined}
                      empty={<p className={styles.empty}>{status === 'loading' ? 'Cargando clientes…' : 'No hay clientes con este filtro.'}</p>}
                    />
                  </div>
                </>

            <AdminDrawer
              open={mode !== null && Boolean(selected)}
              eyebrow={mode === 'editar' ? 'Editar cliente' : 'Ficha del cliente'}
              title={selected?.name ?? ''}
              resetKey={`${mode}-${selectedId}`}
              onClose={close}
              headerActions={
                selected?.phone && (
                  <RowActions>
                    <IconAction label={`WhatsApp a ${selected.name}`} tone="whatsapp" icon={<IconChat size={18} />} href={waLink(selected.phone, `Hola ${selected.name.split(' ')[0]}, te escribimos de PCP Shooting.`)} external />
                    <IconAction label={`Llamar a ${selected.name}`} icon={<IconPhone size={18} />} href={`tel:${selected.phone.replace(/[^\d+]/g, '')}`} />
                  </RowActions>
                )
              }
              footer={
                selected && (
                  <>
                    <Button variant="secondary" onClick={close}>
                      Cerrar
                    </Button>
                    {mode === 'ver' ? (
                      <Button iconStart={<IconPencil size={16} />} onClick={() => open(selected, 'editar')}>
                        Editar
                      </Button>
                    ) : (
                      <Button variant="dark" iconStart={<IconEye size={16} />} onClick={() => open(selected, 'ver')}>
                        Ver ficha
                      </Button>
                    )}
                  </>
                )
              }
            >
              {selected && (
                <>
                  <div className={styles.drawerHeadRow}>
                    <StatusBadge status={selected.active ? 'activo' : 'pausado'} />
                  </div>
                    <p className={styles.stack}>
                      {selected.number && <strong>N.º de cliente {formatNumber(selected.number)}</strong>}
                      <span>{selected.phone ?? 'Sin teléfono'}</span>
                      {history?.email ? (
                        <a href={`mailto:${history.email}`} className={styles.wrapAny}>{history.email}</a>
                      ) : history && history.email === null ? (
                        <span className={styles.muted}>Sin correo vinculado</span>
                      ) : history ? (
                        <span className={styles.muted}>Correo: pendiente de publicar en la API</span>
                      ) : null}
                      {history && (
                        <span className={styles.muted}>
                          Última visita:{' '}
                          {history.lastVisitUtc === undefined ? 'pendiente de publicar en la API (R06)' : history.lastVisitUtc === null ? 'sin visitas registradas' : clubWhen(history.lastVisitUtc)}
                        </span>
                      )}
                    </p>
                  {msg && <FormAlert tone={msg.tone}>{msg.text}</FormAlert>}
                  {historyError && <FormAlert>{historyError}</FormAlert>}
                  {!history && !historyError && <p className={styles.muted}>Cargando ficha…</p>}

                  {history && mode === 'ver' && (
                    <>
                      <div className={styles.subsection}>
                        <h3 className={styles.subTitle}>Membresía CARTAQ</h3>
                          {membership ? (
                            <p>
                              <StatusBadge status="activo" /> Vigente hasta el <strong>{shortDayYear(lastDay(membership.untilExclusive))}</strong>
                            </p>
                          ) : (
                            <p className={styles.muted}>Sin membresía vigente.</p>
                          )}
                          {history.memberships.length > 0 && (
                            <ul className={styles.list}>
                              {membershipsPaged.rows.map((m) => (
                                <li key={m.id} className={styles.muted}>
                                  {shortDayYear(m.from)} → {shortDayYear(lastDay(m.untilExclusive))}
                                </li>
                              ))}
                            </ul>
                          )}
                          <ListPager {...membershipsPaged} onChange={membershipsPaged.setPage} label="Páginas de membresías" />
                      </div>
                      <ClientMinors userId={selected.id} readOnly />
                      <ClientPackageLoyalty personId={selected.personId ?? history.profile.personId} userId={selected.id} name={selected.name} readOnly />
                        <div className={styles.subsection}>
                          <h3 className={styles.subTitle}>{`Reservas (${history.reservationsTotal})`}</h3>
                          {history.reservations.length === 0 ? (
                            <p className={styles.muted}>Sin reservas.</p>
                          ) : (
                            <ul className={styles.list}>
                              {history.reservations.slice((resPage - 1) * FICHA_PAGE, resPage * FICHA_PAGE).map((r) => (
                                <li key={r.id} className={styles.row}>
                                  <span className={styles.stack}>
                                    <Link to={`/admin/reservas?fecha=${clubDate(r.startUtc)}&reserva=${r.id}`}>
                                      <strong>{r.packageName}</strong>
                                    </Link>
                                    <span>{clubWhen(r.startUtc)}</span>
                                    <span>
                                      {r.people} {r.people === 1 ? 'persona' : 'personas'} · {r.origin === 'web' ? 'Web' : 'Mostrador'}
                                    </span>
                                  </span>
                                  <span className={styles.stack}>
                                    <strong>{money(r.total)}</strong>
                                    <StatusBadge status={STATE_VIEW[r.state]?.status ?? 'pendiente_pago'} />
                                    {r.attendance && r.attendance !== 'Pendiente' && <StatusBadge status={ATTENDANCE_BADGE[r.attendance]} />}
                                  </span>
                                </li>
                              ))}
                            </ul>
                          )}
                          <ListPager
                            page={resPage}
                            totalPages={Math.ceil(history.reservationsTotal / FICHA_PAGE)}
                            range={
                              history.reservationsTotal
                                ? `${(resPage - 1) * FICHA_PAGE + 1}–${Math.min(resPage * FICHA_PAGE, history.reservationsTotal)} de ${history.reservationsTotal}`
                                : ''
                            }
                            onChange={(p) => void goToReservationsPage(p)}
                            label="Páginas de reservas"
                          />
                          {busy === 'more' && <p className={styles.muted}>Cargando reservas…</p>}
                        </div>

                        <div className={styles.subsection}>
                          <h3 className={styles.subTitle}>{`Pedidos (${history.ordersTotal})`}</h3>
                          {history.orders.length === 0 ? (
                            <p className={styles.muted}>Sin pedidos.</p>
                          ) : (
                            <ul className={styles.list}>
                              {ordersPaged.rows.map((o) => (
                                <li key={o.id} className={styles.row}>
                                  <span className={styles.stack}>
                                    <strong>#{o.folio}</strong>
                                    <span>{when(o.createdAt)}</span>
                                  </span>
                                  <span className={styles.stack}>
                                    <strong>{money(o.total)}</strong>
                                    <span>{ORDER_LABEL[o.status] ?? o.status}</span>
                                  </span>
                                </li>
                              ))}
                            </ul>
                          )}
                          <ListPager {...ordersPaged} onChange={ordersPaged.setPage} label="Páginas de pedidos" />
                          {history.orders.length < history.ordersTotal && (
                            <p className={styles.muted}>
                              Se muestran los {history.orders.length} pedidos más recientes de {history.ordersTotal}. Consulta todos en <Link to="/admin/pedidos">Pedidos</Link>.
                            </p>
                          )}
                        </div>

                        <div className={styles.subsection}>
                          <h3 className={styles.subTitle}>{`Pagos (${history.payments.length})`}</h3>
                          {history.payments.length === 0 ? (
                            <p className={styles.muted}>Sin pagos.</p>
                          ) : (
                            <ul className={styles.list}>
                              {paymentsPaged.rows.map((p) => (
                                <li key={p.id} className={styles.muted}>
                                  {money(p.amount)} · {p.reference ?? 'sin referencia'} · {PAYMENT_LABEL[p.status] ?? p.status}
                                </li>
                              ))}
                            </ul>
                          )}
                          <ListPager {...paymentsPaged} onChange={paymentsPaged.setPage} label="Páginas de pagos" />
                        </div>
                    </>
                  )}

                  {history && mode === 'editar' && (
                    <>
                      <div className={styles.subsection}>
                        <h3 className={styles.subTitle}>Membresía CARTAQ</h3>
                        {selected.number && (
                          <p className={styles.muted}>
                            Solicitudes, revisión de documentos y pago en línea (CARTAQ V1):{' '}
                            <Link to={`/admin/socios?matricula=${selected.number}`}>abrir en Socios CARTAQ</Link>. Lo de abajo es el registro anterior con pagos de la tienda.
                          </p>
                        )}
                        {membership ? (
                          <p>
                            <StatusBadge status="activo" /> Vigente hasta el <strong>{shortDayYear(lastDay(membership.untilExclusive))}</strong>
                          </p>
                        ) : (
                          <p className={styles.muted}>Sin membresía vigente.</p>
                        )}
                          <p className={styles.muted}>
                            Para registrar o renovar, el cliente debe tener un <strong>pago confirmado</strong> (de un pedido) que cubra la membresía. Renovación manual, sin cargos automáticos.
                          </p>
                          {usablePayments.length === 0 ? (
                            <p className={styles.muted}>No tiene pagos confirmados disponibles. Regístralo en <Link to="/admin/pedidos">Pedidos</Link>.</p>
                          ) : (
                            <>
                              <SelectField
                                label="Pago que cubre la membresía"
                                value={renew.paymentId}
                                placeholder="Elige el pago…"
                                onChange={(e) => setRenew({ ...renew, paymentId: e.target.value })}
                                options={usablePayments.map((p) => ({ value: p.id, label: `${money(p.amount)} · ${p.reference ?? 'sin referencia'}${p.confirmedAt ? ` · ${when(p.confirmedAt)}` : ''}` }))}
                              />
                              <div className={styles.grid2}>
                                <TextField label="Inicio" type="date" value={renew.from} onChange={(e) => setRenew({ ...renew, from: e.target.value })} />
                                <SelectField
                                  label="Duración"
                                  value={renew.months}
                                  onChange={(e) => setRenew({ ...renew, months: e.target.value })}
                                  options={[{ value: '1', label: '1 mes' }, { value: '3', label: '3 meses' }, { value: '6', label: '6 meses' }, { value: '12', label: '12 meses' }]}
                                />
                              </div>
                              <Button fullWidth loading={busy === 'renew'} disabled={busy !== null} onClick={() => void onRenew()}>
                                Registrar membresía
                              </Button>
                            </>
                          )}
                      </div>

                      <ClientMinors userId={selected.id} />

                      {/* F32: Clientes es solo de Administrador, que puede canjear y generar premios. */}
                      <ClientPackageLoyalty personId={selected.personId ?? history.profile.personId} userId={selected.id} name={selected.name} />

                      <div className={styles.subsection}>
                        <h3 className={styles.subTitle}>Cuenta</h3>
                        <Switch label="Cuenta activa" showLabel checked={selected.active} disabled={busy !== null} onChange={(a) => void onToggle(a)} />
                        <p className={styles.muted}>Las cuentas no se borran (se conserva su historial): desactívala para que no pueda iniciar sesión.</p>
                      </div>
                    </>
                  )}
                </>
              )}
            </AdminDrawer>
          </>
        )}
      </AdminBody>
    </>
  );
}
