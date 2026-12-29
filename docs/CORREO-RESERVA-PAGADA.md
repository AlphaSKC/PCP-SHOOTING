# B05 · Correo de confirmación de reserva pagada

El backend registra un aviso por reserva cuando confirma por primera vez un pago real. Se guarda en la misma transacción que confirma el pago y el procesamiento del correo ocurre después. La consulta privada a Clip debe confirmar una operación de Production. Para pagos del flujo histórico de Mercado Pago se exige evidencia `live_mode=true` en la consulta autenticada y configuración de producción. Se excluyen canjes gratuitos y confirmaciones anteriores a la instalación. No hay envíos retroactivos por activar el modo de pruebas.

## K5 · Diseño de reserva pagada

El backend incluye [E04](plantillas-correo/04-reserva-pagada.html) como recurso de la API. Resend recibe HTML y texto plano en el mismo mensaje. Se conservan el enlace privado, el aviso Sandbox y el destinatario de pruebas. Los avisos ya preparados conservan su contenido. Validar con una reserva nueva después del despliegue. [Variables y pruebas](PLANTILLAS-CORREO.md).

## B05.1 · Clip Sandbox

Aplicar `20261222185923_B051CorreoClipSandbox` antes de arrancar la nueva API. Añade `EsPrueba` a la cola. Los avisos existentes son de producción. El origen queda fijado en la primera confirmación. [Guía de activación y reversión](CONFIGURACION-PRODUCCION.md).

| Evento | Resultado |
|---|---|
| Reserva aprobada por Clip Sandbox con correo habilitado, modo de pruebas y configuración válida | Un aviso marcado de prueba, en la misma transacción. |
| Sandbox con correo desactivado, configuración inválida o modo de pruebas apagado | El pago sigue su flujo y no se encola aviso. |
| Confirmación real elegible | Se encola aunque el envío esté desactivado. Solo se envía en modo real. |
| Pedido de tienda, evento, CARTAQ, pago pendiente o rechazado, canje o prueba de Mercado Pago | Sin correo de reserva. |

El worker revisa la cola cada minuto y solo envía avisos del modo configurado. Puede cerrar avisos vencidos de ambos modos. En pruebas usa exclusivamente el buzón configurado, ignora el correo de Supabase, el de pago y el remitente del panel. El asunto incluye `[PRUEBA]` y el cuerpo identifica Clip Sandbox y la ausencia de cobro real. Si cambia el destino tras el primer intento, cierra el aviso sin reenviar. No hay cambios en las rutas ni en el JSON del checkout.

## Mensaje y entrega

- En producción, el destinatario es el correo confirmado en Supabase Auth de la cuenta titular de la reserva. Las versiones HTML y texto incluyen folio, paquete, cantidad de participantes, fecha, hora local del club y enlace a `/reservar/confirmacion/{id}` en el sitio configurado. Consultar el detalle requiere la sesión del titular. El email introducido para pagar no decide el destinatario.
- El worker toma avisos pendientes y usa Resend con una clave estable por reserva. Al primer intento guarda el cuerpo exacto. Si hay un error transitorio, reintenta con el mismo cuerpo y clave dentro de las 23 horas desde la confirmación. En producción, antes de cada intento comprueba que el destinatario sigue siendo el correo confirmado del titular. Si cambió, cierra el aviso sin reenviarlo al correo anterior. [Idempotencia de Resend](https://resend.com/docs/dashboard/emails/idempotency-keys).
- Los estados operativos distinguen `Aceptado`, `Vencido`, `SinDestinatario` y `Rechazado`. `Aceptado` indica que Resend devolvió un ID, de modo que ese ID puede consultarse en el proveedor para confirmar entrega o rebote. Al cerrar el aviso, la API borra el cuerpo y conserva el estado, el número de intentos y el ID de Resend cuando existe.
- Las plantillas y enlaces de WhatsApp manual conservan su flujo. Los recordatorios y el envío automático por WhatsApp quedan para otro paso.

## Configuración para activar

| Clave | Valor esperado |
| --- | --- |
| `CorreoReservas__Habilitado` | Predeterminado `false`. Activar tras aplicar la migración y verificar configuración. |
| `CorreoReservas__ModoPruebas` | Por defecto `false`. Activar solo para la cola de Clip Sandbox. |
| `CorreoReservas__DestinatarioPruebas` | Una dirección, la del usuario de Resend. Obligatoria en pruebas. |
| `CorreoReservas__RemitentePruebas` | En pruebas solo se acepta `onboarding@resend.dev`, valor predeterminado. |
| `CorreoReservas__ApiKey` | Clave privada de Resend guardada como secreto del backend. |
| `CorreoReservas__SitioUrl` | Origen HTTPS del frontend público. Usar el dominio estable, sin ruta, query ni fragmento. |
| `notifyEmail` | Remitente guardado en **Configuración → Plantillas de avisos**. Debe pertenecer a un dominio verificado en Resend. |

La migración `20261217035047_CorreoReservaPagada` está aplicada en Supabase. Crea la tabla privada `CorreosReservasPagadas` con RLS y un registro por reserva. El worker solo envía cuando está habilitado y el sitio y la clave tienen configuración válida. Al habilitarlo procesará los avisos vigentes de su modo. Si falta remitente, el aviso espera mientras conserve vigencia.

No hay un endpoint público de envío. Thiago puede conservar las pantallas y el contrato existente de `notifyEmail` y de confirmación de reserva.

En la validación inicial de B05 pasaron 61 pruebas de correo, avisos y pagos. La verificación cubrió la confirmación en producción, la exclusión de pruebas, la repetición de avisos del proveedor, los reintentos con el mismo cuerpo y clave, el vencimiento y el cambio de destinatario. EF confirmó el modelo y generó el SQL de la migración. El envío se probó con un proveedor simulado. Las pruebas de concurrencia y las de PostgreSQL opt-in quedaron fuera.
