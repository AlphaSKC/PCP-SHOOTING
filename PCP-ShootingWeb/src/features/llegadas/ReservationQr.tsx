import { QRCodeSVG } from 'qrcode.react';
import { StatusBadge } from '@/components/ui';
import { useAsync } from '@/features/reservas/useAsync';
import { ApiError } from '@/lib/api';
import { ATTENDANCE_BADGE, getReservationQr, type AttendanceState } from './api';
import styles from './ReservationQr.module.css';

/**
 * QR de llegada de una reserva pagada (R06.1): GET /api/reservas/{id}/qr → se dibuja aquí.
 * El contenido viene protegido por el servidor (solo el UUID cifrado); no es comprobante de pago.
 */
export function ReservationQr({ reservationId, attendance }: { reservationId: string; attendance?: AttendanceState }) {
  const closed = attendance === 'Utilizada' || attendance === 'NoAsistio';
  const { data, loading, error } = useAsync(closed ? null : () => getReservationQr(reservationId), [reservationId, closed]);

  if (closed) {
    return (
      <div className={styles.box}>
        <StatusBadge status={ATTENDANCE_BADGE[attendance]} />
        <p className={styles.hint}>{attendance === 'Utilizada' ? 'Tu llegada ya quedó registrada. ¡Gracias por tu visita!' : 'Esta reserva se cerró como «No asistió».'}</p>
      </div>
    );
  }
  if (loading) return <div className={styles.box}><p className={styles.hint}>Cargando tu código QR…</p></div>;
  if (error) {
    const unpaid = error instanceof ApiError && error.status === 409;
    return (
      <div className={styles.box}>
        <p className={styles.hint}>{unpaid ? 'El código QR aparece cuando el pago de tu reserva está confirmado.' : 'No pudimos cargar tu código QR. Recarga la página para intentar de nuevo.'}</p>
      </div>
    );
  }
  if (!data) {
    return (
      <div className={styles.box}>
        <p className={styles.hint}>
          <strong>Código QR de llegada: pendiente.</strong> Muy pronto aparecerá aquí; mientras tanto, en recepción te ubican por tu nombre.
        </p>
      </div>
    );
  }
  return (
    <div className={styles.box}>
      <div className={styles.qr}>
        <QRCodeSVG value={data} size={184} level="M" marginSize={0} title="Código QR de llegada de tu reserva" />
      </div>
      <p className={styles.hint}>Muéstralo en recepción al llegar. Puedes llegar hasta unos minutos antes de tu horario.</p>
    </div>
  );
}
