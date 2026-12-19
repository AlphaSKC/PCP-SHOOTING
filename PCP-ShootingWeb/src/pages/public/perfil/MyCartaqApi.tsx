import { Link } from 'react-router';
import { ListPager, StatusBadge } from '@/components/ui';
import { shortDayYear } from '@/features/admin/format';
import { KIND_LABEL, canPay, contractStatus, lastDayOf, listMyContracts, type Contract } from '@/features/cartaq/api';
import { CARTAQ_ORIGIN, lastDayOfVigencia, type CartaqRow } from '@/features/admin/reportesApi';
import { getMyPerson, listMyMinors } from '@/features/clientes/api';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError, apiGetAll } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { usePaged } from '@/lib/usePaged';
import styles from './PerfilPage.module.css';

const day = (ymd: string) => shortDayYear(`${ymd}T12:00:00Z`);

/** Una fila del perfil: contratación en línea (con su estado y pago) o membresía anterior (B04, solo historial). */
type Entry = { key: string; sort: string; contract?: Contract; hist?: CartaqRow };

const todayYmd = () => new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Cancun' }).format(new Date());

/**
 * Perfil · «Membresía CARTAQ»: solicitudes propias y de mis menores y, con B04 (`GET /api/cartaq/historial`), también las
 * membresías anteriores; 3 por página. Cada solicitud abre su página (revisión y pago).
 */
export function MyCartaqApi() {
  const { data, loading, error } = useAsync(async () => {
    try {
      const [list, me, minors, history] = await Promise.all([
        listMyContracts(),
        getMyPerson().catch(() => null),
        listMyMinors().catch(() => undefined),
        // Si el historial B04 falla (ruta no publicada, módulo apagado o error), se muestran solo las solicitudes en línea.
        apiGetAll<CartaqRow>('/api/cartaq/historial').catch(() => [] as CartaqRow[]),
      ]);
      const names = new Map<string, string>([...(me ? [[me.id, 'Para mí'] as [string, string]] : []), ...(minors ?? []).map((m) => [m.id, m.name] as [string, string])]);
      const byId = new Map(history.map((h) => [h.id, h]));
      const entries: Entry[] = [
        ...list.map((c) => ({ key: c.id, sort: c.paidUtc ?? c.createdUtc, contract: c, hist: byId.get(c.id) })),
        ...history.filter((h) => !list.some((c) => c.id === h.id)).map((h) => ({ key: `${h.origen}-${h.id}`, sort: h.fechaReferenciaUtc, hist: h })),
      ];
      return { entries, names };
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) return null;
      throw e;
    }
  }, []);
  const list = [...(data?.entries ?? [])].sort((a, b) => b.sort.localeCompare(a.sort));
  const paged = usePaged(list, 3);

  if (loading) return <p className={styles.muted}>Cargando tu membresía…</p>;
  if (error) return <p className={styles.muted}>No pudimos cargar tu membresía. Recarga la página para intentar de nuevo.</p>;
  if (data === null) return <p className={styles.muted}>Pendiente: la membresía en línea llegará pronto.</p>;
  if (!list.length)
    return (
      <p className={styles.muted}>
        Aún no tienes solicitudes CARTAQ. <Link to="/membresias">Conoce la membresía</Link>.
      </p>
    );

  const nameOf = (e: Entry) => (e.contract ? data?.names.get(e.contract.personId) : undefined) ?? e.hist?.nombreBeneficiario ?? 'Beneficiario';

  return (
    <>
      <ul className={styles.items}>
        {paged.rows.map((e) => {
          if (e.contract) {
            const c = e.contract;
            const s = contractStatus(c);
            return (
              <li key={e.key} className={styles.item}>
                <span className={styles.itemText}>
                  <Link to={`/membresias/contratacion/${c.id}`}>
                    <strong>
                      {KIND_LABEL[c.kind]} · {nameOf(e)}
                    </strong>
                  </Link>
                  <span className={styles.muted}>
                    {formatMXN(c.total)}
                    {c.state === 'Activada' && c.from && c.untilExclusive ? ` · ${day(c.from)} – ${day(lastDayOf(c.untilExclusive))}` : ''}
                  </span>
                  {canPay(c) && (
                    <Link to={`/membresias/contratacion/${c.id}`} className={styles.muted}>
                      Pagar ahora
                    </Link>
                  )}
                </span>
                <StatusBadge tone={s.tone}>{s.label}</StatusBadge>
              </li>
            );
          }
          const h = e.hist!;
          const current = h.inicioVigencia && h.finVigenciaExclusivo ? h.inicioVigencia <= todayYmd() && todayYmd() < h.finVigenciaExclusivo : false;
          return (
            <li key={e.key} className={styles.item}>
              <span className={styles.itemText}>
                <strong>
                  {CARTAQ_ORIGIN[h.origen]} · {nameOf(e)}
                </strong>
                <span className={styles.muted}>
                  {h.importePago != null || h.totalContratado != null ? formatMXN(h.importePago ?? h.totalContratado ?? 0) : 'Sin importe registrado'}
                  {h.inicioVigencia && h.finVigenciaExclusivo ? ` · ${day(h.inicioVigencia)} – ${day(lastDayOfVigencia(h.finVigenciaExclusivo))}` : ''}
                </span>
              </span>
              <StatusBadge tone={current ? 'success' : 'neutral'}>{current ? 'Vigente' : 'Terminada'}</StatusBadge>
            </li>
          );
        })}
      </ul>
      <ListPager {...paged} onChange={paged.setPage} label="Páginas de membresía" />
    </>
  );
}
