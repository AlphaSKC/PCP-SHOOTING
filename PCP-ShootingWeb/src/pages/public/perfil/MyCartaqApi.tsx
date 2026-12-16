import { Link } from 'react-router';
import { ListPager, StatusBadge } from '@/components/ui';
import { shortDayYear } from '@/features/admin/format';
import { KIND_LABEL, canPay, contractStatus, lastDayOf, listMyContracts } from '@/features/cartaq/api';
import { getMyPerson, listMyMinors } from '@/features/clientes/api';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { formatMXN } from '@/lib/format';
import { usePaged } from '@/lib/usePaged';
import styles from './PerfilPage.module.css';

const day = (ymd: string) => shortDayYear(`${ymd}T12:00:00Z`);

/** Perfil · «Membresía CARTAQ»: solicitudes propias y de mis menores (3 por página); cada una abre su página (revisión y pago). */
export function MyCartaqApi() {
  const { data, loading, error } = useAsync(async () => {
    try {
      const [list, me, minors] = await Promise.all([listMyContracts(), getMyPerson().catch(() => null), listMyMinors().catch(() => undefined)]);
      const names = new Map<string, string>([...(me ? [[me.id, 'Para mí'] as [string, string]] : []), ...(minors ?? []).map((m) => [m.id, m.name] as [string, string])]);
      return { list, names };
    } catch (e) {
      if (e instanceof ApiError && e.missingRoute) return null;
      throw e;
    }
  }, []);
  const list = [...(data?.list ?? [])].sort((a, b) => b.createdUtc.localeCompare(a.createdUtc));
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

  return (
    <>
      <ul className={styles.items}>
        {paged.rows.map((c) => {
          const s = contractStatus(c);
          return (
            <li key={c.id} className={styles.item}>
              <span className={styles.itemText}>
                <Link to={`/membresias/contratacion/${c.id}`}>
                  <strong>
                    {KIND_LABEL[c.kind]} · {data?.names.get(c.personId) ?? 'Beneficiario'}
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
        })}
      </ul>
      <ListPager {...paged} onChange={paged.setPage} label="Páginas de membresía" />
    </>
  );
}
