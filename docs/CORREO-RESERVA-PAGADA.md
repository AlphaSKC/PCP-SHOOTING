# B05 · Correo de confirmación de reserva pagada

El backend registra un aviso por reserva cuando confirma por primera vez un pago real. Se guarda en la misma transacción que confirma el pago y el procesamiento del correo ocurre después. La consulta privada a Clip debe confirmar una operación de Production. Para pagos del flujo histórico de Mercado Pago se exige evidencia `live_mode=true` en la consulta autenticada y configuración de producción. El aviso excluye Sandbox, canjes gratuitos y reservas confirmadas antes de aplicar esta migración.

## Mensaje y entrega

- El destinatario es el correo confirmado en Supabase Auth de la cuenta titular de la reserva. El mensaje incluye folio, fecha, hora local del club y enlace a `/reservar/confirmacion/{id}` en el sitio configurado. Consultar el detalle requiere la sesión del titular. El email introducido para pagar no decide el destinatario.
- El worker toma avisos pendientes y usa Resend con una clave estable por reserva. Al primer intento guarda el cuerpo exacto. Si hay un error transitorio, reintenta con el mismo cuerpo y clave dentro de las 23 horas desde la confirmación. Antes de cada intento comprueba que el destinatario sigue siendo el correo confirmado del titular. Si cambió, cierra el aviso sin reenviarlo al correo anterior. [Idempotencia de Resend](https://resend.com/docs/dashboard/emails/idempotency-keys).
- Los estados operativos distinguen `Aceptado`, `Vencido`, `SinDestinatario` y `Rechazado`. `Aceptado` indica que Resend devolvió un ID, de modo que ese ID puede consultarse en el proveedor para confirmar entrega o rebote. Al cerrar el aviso, la API borra el cuerpo y conserva el estado, el número de intentos y el ID de Resend cuando existe.
- Las plantillas y enlaces de WhatsApp manual conservan su flujo. Los recordatorios y el envío automático por WhatsApp quedan para otro paso.

## Configuración para activar

| Clave | Valor esperado |
| --- | --- |
| `CorreoReservas__Habilitado` | Predeterminado `false`. Activar tras aplicar la migración y verificar configuración. |
| `CorreoReservas__ApiKey` | Clave privada de Resend guardada como secreto del backend. |
| `CorreoReservas__SitioUrl` | Origen HTTPS del frontend público. Usar el dominio estable, sin ruta, query ni fragmento. |
| `notifyEmail` | Remitente guardado en **Configuración → Plantillas de avisos**. Debe pertenecer a un dominio verificado en Resend. |

La migración `20261217035047_CorreoReservaPagada` crea la tabla privada `CorreosReservasPagadas` con RLS y un registro por reserva. Aplicar la migración antes de desplegar el backend que encola avisos. El worker solo envía cuando está habilitado y el sitio y la clave tienen configuración válida. Al habilitarlo procesará también los avisos todavía vigentes que se hayan encolado después de aplicar la migración. Si falta remitente, el aviso espera mientras conserve vigencia.

No hay un endpoint público de envío. Thiago puede conservar las pantallas y el contrato existente de `notifyEmail` y de confirmación de reserva.

Pasaron 61 pruebas de correo, avisos y pagos. La verificación cubrió la confirmación en producción, la exclusión de pruebas, la repetición de avisos del proveedor, los reintentos con el mismo cuerpo y clave, el vencimiento y el cambio de destinatario. EF confirmó el modelo y generó el SQL de la migración. El envío se probó con un proveedor simulado. Las pruebas de concurrencia y las de PostgreSQL opt-in quedaron fuera.
