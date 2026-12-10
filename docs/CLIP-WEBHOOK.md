# Clip · Webhook de Checkout Transparente · 10 dic 2026

Backend implementado en `dev`, migración aplicada en Supabase y desactivado por defecto. No requiere cambios de frontend ni variables de Vercel. Publicar la API y configurar Azure antes de comprobar entrega real de notificaciones.

## Contrato comprobado

Se utiliza el webhook de **Checkout Transparente / POST /payments**, no Checkout Redireccionado, PinPad ni Postback del Dashboard. La URL se envía como `webhook_url` al crear cada pago. El aviso documentado contiene `id` (Payment ID), `origin="payments-api"` y `event_type="INSERT"` o `"UPDATE"`. La documentación general aclara que no hay firma: el backend consulta el pago mediante GET autenticado antes de cambiar el negocio.

Fuentes oficiales revisadas el 10 dic: [Webhook de Checkout Transparente](https://developer.clip.mx/reference/webhookstransparent), [referencia general de webhooks](https://developer.clip.mx/reference?page=i-wh) y [consulta del pago](https://developer.clip.mx/reference/obtenerdetalletransaccion). No se implementa una cabecera HMAC o una firma inventada de Clip. No se presupone una política de reenvíos fiable.

## Recepción y confirmación

Al crear un intento nuevo con webhook habilitado, el backend genera un token aleatorio de 32 bytes y guarda únicamente su hash SHA-256. Envía a Clip la URL completa con el UUID del intento y ese token. Es una protección adicional de la aplicación para limitar avisos capaces de activar consultas; **no demuestra que Clip haya cobrado ni sustituye su GET autenticado**.

La ruta es `POST /api/webhooks/clip/{idOperacion}?token=...`, accesible sin sesión de usuario. Acepta únicamente el esquema documentado, con límite de cuerpo de 2 KiB y 120 solicitudes/minuto/IP. Valida el token por comparación de tiempo constante, pertenencia del intento al entorno actual y coherencia con el Payment ID conocido. Un origen textual correcto no se trata como autenticación.

Recibir un aviso válido guarda la consulta pendiente en `IntentosPagoClip` dentro de una transacción y responde 200 sin contactar a Clip. No se responde éxito antes de persistir. Tokens inválidos/inexistentes reciben 404; formato/eventos no soportados reciben 400. Un Payment ID incompatible o un entorno anterior se ignoran sin revelar estados del negocio. No se guardan el body completo, datos de tarjeta, credenciales ni token de callback en texto claro; se mantienen identificador, fecha, versión y estado de procesamiento.

El worker revisa cada cinco segundos hasta diez avisos vencidos, uno por contexto, y reutiliza `ClipCheckoutService.ConsultarAsync`. Comprueba ID, importe, MXN, referencia del intento y comercio mediante credenciales privadas del entorno correspondiente. Solo el resultado verificado aplica pago, inventario o sellos/premios con sus reglas existentes. La recepción por sí sola nunca aprueba un pago.

Si se perdió el ID en la respuesta del POST, el aviso puede aportar un candidato: se vincula al intento solo después del GET y las verificaciones completas. Un fallo no genera otro POST de cobro. Los estados pendientes se reconsultan después de 30 segundos; fallos temporales usan espera creciente hasta cinco minutos. La versión del aviso evita descartar uno más reciente al terminar una consulta anterior. Los logs propios contienen ID local y tipo de error, sin respuestas crudas del proveedor.

La cola es persistente y se retoma tras reiniciar la API. Si el proceso se detiene no se garantiza un plazo de confirmación; el worker continúa cuando vuelva a ejecutarse. La conciliación programada anterior y la consulta desde el navegador se conservan como respaldo. El worker de webhooks depende de `WebhookEnabled`, no de `ConciliacionEnabled`.

## Configurar en Azure

Usando la sección `ClipSandbox` existente en el ambiente de pruebas:

```text
ClipSandbox__WebhookEnabled=true
ClipSandbox__WebhookUrl=https://pcpshootingapi-b6hdcuembxbnbxa7.mexicocentral-01.azurewebsites.net/api/webhooks/clip
```

Conservar Enabled/CheckoutEnabled, credenciales de pruebas y Environment=Sandbox. Se recomienda conservar ConciliacionEnabled=true como respaldo. Si el ambiente ya utiliza una sección `Clip`, esta prevalece completa: usar `Clip__WebhookEnabled`/`Clip__WebhookUrl` en esa misma sección, sin mezclarla con ClipSandbox.

WebhookUrl es la URL base HTTPS, **sin UUID, token, query, credenciales ni fragmento**. El backend agrega el callback individual automáticamente. No se crea otra clave privada que Kevin tenga que copiar. No registrar ni compartir la URL completa con token; configurar la observabilidad para excluir ese parámetro de trazas de solicitudes.

Guardar/reiniciar Azure después de publicar la API. No hay que registrar este webhook en Postback del Dashboard, cambiar CORS ni modificar variables de Vercel: es una llamada servidor a servidor y el backend envía su URL en cada nuevo pago.

## Comprobación en el sitio

1. Crear una reserva o pedido **nuevo**, iniciar un pago Sandbox y completar 3DS cuando corresponda.
2. Cerrar la página antes de que la consulta del navegador confirme el resultado, sin repetir el pago.
3. Verificar desde el panel/consulta del titular que el pago termina confirmado por backend. El inventario y los beneficios aplicables deben cambiar una sola vez.
4. Reabrir/consultar de nuevo y comprobar que no hay otro cargo ni descuento/beneficio duplicado.

Los intentos anteriores conservan hash nulo: no se vuelve a enviar su POST ni se les agrega webhook retroactivamente. Mantienen sus consultas y recuperación administrativa. Un pago manual creado en Postman sin `webhook_url` tampoco queda incorporado automáticamente.

Las notificaciones de intentos ya aplicados o rechazados no reabren ni revierten sus efectos. **Este bloque no automatiza reembolsos, contracargos o anulaciones posteriores al pago**; su tratamiento operativo sigue pendiente. Un aviso perdido antes de persistir, especialmente con respuesta de creación ambigua y sin ID local, todavía puede necesitar revisión administrativa. No se eliminan esos mecanismos de respaldo.

## Persistencia y alcance verificado

Migración `20261210191431_WebhookPagosClip`: campos aditivos de hash, candidato, versión, recepción, próximo intento, fallos y pendiente; índice parcial para la cola; hash inmutable y restricciones de consistencia. Se conserva la tabla privada, RLS y se revocan permisos de anon/authenticated. Reversión bloqueada mientras haya callbacks activos o avisos pendientes. No se cargan avisos históricos ni se modifican pagos anteriores.

Verificado con proveedor simulado y PostgreSQL aislado: cola sin GET en recepción, confirmación en reservas/pedidos, duplicados, origen/token/entorno/ID incompatibles, timeout de creación y recuperación por aviso, referencia/importe incorrectos, espera y reintentos, conservación de aviso más reciente, worker independiente de conciliación anterior, rollback de recepción, reanudación con otro contexto, hash protegido e inventario único. No se ejecutaron pruebas de concurrencia ni se realizaron cargos reales. Entrega efectiva de Clip en Azure pendiente después de publicar/configurar.
