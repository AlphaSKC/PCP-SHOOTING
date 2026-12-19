# B07 / F06 · Liberación anticipada

El titular de una selección vigente puede liberarla antes de iniciar checkout. Esta decisión fue aprobada por Kevin para V1. Se conservan el historial, los participantes y los plazos originales.

| Método y ruta | Resultado |
| --- | --- |
| POST `/api/apartados/{id}/liberar` | Libera el apartado y, si ya existe, su reserva vinculada. |
| POST `/api/reservas/{id}/liberar` | Libera la reserva pendiente y su apartado, si existe. |

Ambas rutas exigen sesión y perfil activo del titular. No requieren cuerpo ni ID adicional. Devuelven `{ apartadoId, reservaId, liberadoEnUtc }`; los identificadores pueden ser nulos cuando no existe la entidad correspondiente. Repetir la liberación conserva la fecha original. La selección de otra cuenta devuelve 404. Una selección vencida naturalmente devuelve 409 si nunca se liberó.

La liberación se realiza en una transacción con las validaciones de propiedad, vigencia y pagos. Cualquier pago o intento registrado, incluso rechazado, bloquea la acción. No se liberan reservas pagadas ni canjes gratuitos. La disponibilidad deja de considerar la selección liberada y los checkouts Clip y Mercado Pago y la asignación de beneficiarios la rechazan.

## Integración frontend

Los estados compatibles existentes pasan a `Vencido` (apartado) o `Vencida` (reserva). El nuevo campo nullable `liberadoEnUtc` permite distinguir la liberación voluntaria del vencimiento natural. Se expone en la consulta e historial, las reservas administrativas y el reporte de reservas. Conservar los plazos originales y utilizar ese campo para mostrar el motivo.

Mostrar la acción **Liberar apartado** durante la selección o antes de iniciar checkout. Confirmar el éxito antes de regresar a la selección. Ante 409, recargar el estado y continuar por el flujo de pago vigente cuando corresponda. Después de un intento iniciado, la interfaz debe dejar de ofrecer la acción.

La migración `20261217224940_LiberacionAnticipadaApartados` agrega dos columnas nulas y las restricciones correspondientes. Debe aplicarse antes de publicar la API.
