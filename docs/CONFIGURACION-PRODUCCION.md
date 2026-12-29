# PCP Shooting · Activación de reservas, Clip y Resend

## F44 · Alimentos

Antes de publicar aplicar `20261228235025_F44PrepagoAlimentos`. Mantener la venta desactivada hasta tener el frontend integrado. En el entorno de prueba usar:

```env
Alimentos__OrdenesHabilitadas=true
Alimentos__PagoEnLinea=true
Alimentos__MinutosPago=10
```

OrdenesHabilitadas sigue apagada por defecto. PagoEnLinea vale true por defecto y activa prepago web y de mostrador. False es compatibilidad con el flujo previo de cobro en Listo para altas nuevas, no usar para pausar ventas. MinutosPago acepta enteros de 1 a 60. Para pausar altas, desactivar OrdenesHabilitadas y mantener Clip y conciliación para intentos existentes. La tarea de vencimientos sigue funcionando.

Configurar checkout, webhook y conciliación de Clip en Sandbox. Confirmar que la API devuelve ambos indicadores activos, probar aprobación, rechazo, 3DS, vencimiento y terminal. Comprobar existencias y el desglose Sandbox de ingresos. No rotar el entorno con cobros pendientes. La terminal manual se contabiliza como producción, utilizar datos aislados en las pruebas. No revertir el esquema si ya hay órdenes F44.

Antes de abrir reservas, configurar `Reservas__UrlReglamento` en la API con el destino HTTPS absoluto del enlace de aceptación web y mostrador. Por defecto usa `https://pcp-shooting.vercel.app/reglamento`. Al cambiar al dominio del cliente, reiniciar y verificar el enlace en una reserva nueva. El historial conserva el anterior.

Guía para B05.1. El entorno de Vercel llamado Production puede servir la web de demostración con Clip Sandbox. El entorno de pagos se elige explícitamente en frontend y backend. Las variables locales de User Secrets no se copian a Azure.

## 1. Preparación

1. Confirmar el proyecto de Supabase y la base de destino sin imprimir secretos. Revisar y respaldar la base antes de migrar. Desde la raíz, con la conexión del entorno correcto, ejecutar `dotnet ef migrations list --project PCP-Shooting/PCP-Shooting`. Revisar todas las pendientes antes de ejecutar `dotnet ef database update --project PCP-Shooting/PCP-Shooting`.
2. Verificar que consten `20261217035047_CorreoReservaPagada` y `20261222185923_B051CorreoClipSandbox`. Mantener `CorreoReservas__Habilitado=false` en todas las instancias hasta publicar la versión nueva. Retirar workers anteriores antes de generar avisos Sandbox.
3. Confirmar en Azure `Supabase__Url`, la conexión PostgreSQL y `Cors__AllowedOrigins__0` con el origen HTTPS del frontend. En Supabase Auth ajustar Site URL, redirecciones y plantillas de autenticación al sitio correcto. Estos correos siguen separados de B05.
4. En Vercel configurar `VITE_DATA_SOURCE=api`, `VITE_API_URL`, `VITE_SUPABASE_URL` y `VITE_SUPABASE_PUBLISHABLE_KEY`. Usar únicamente claves públicas en el frontend. Verificar la ruta privada `/reservar/confirmacion/{id}` y el recurso `/logo-pcp-blanco.png`.

## 2. Variables del backend en Azure

Usar configuración por entorno y secretos protegidos. Para desarrollo local, los nombres usan dos puntos en lugar de doble guion bajo o secciones JSON anidadas. La API solo lee las opciones al arrancar. Reiniciar tras cambiarlas.

| Variable | Demostración | Producción |
|---|---|---|
| `CorreoReservas__Habilitado` | true al finalizar la configuración | true tras revisar pendientes |
| `CorreoReservas__ModoPruebas` | true | false |
| `CorreoReservas__ApiKey` | Clave de envío de pruebas | Clave de envío del cliente limitada al dominio verificado |
| `CorreoReservas__SitioUrl` | https://pcp-shooting.vercel.app | Origen HTTPS estable del cliente, sin ruta, query ni fragmento |
| `CorreoReservas__DestinatarioPruebas` | Correo de acceso de la cuenta Resend | Eliminar |
| `CorreoReservas__RemitentePruebas` | onboarding@resend.dev | Eliminar |
| `Clip__Environment` | Sandbox | Production |
| `Clip__ApiKey` y `Clip__SecretKey` | Par de pruebas | Par real del cliente |
| `Clip__MerchantName` | Según cuenta de pruebas | Nombre exacto devuelto por Clip para el comercio real |
| `Clip__Enabled`, `Clip__CheckoutEnabled`, `Clip__ConciliacionEnabled` | true | true al autorizar cobros |
| `Clip__WebhookEnabled` y `Clip__WebhookUrl` | true y URL HTTPS de la API + /api/webhooks/clip | true y URL definitiva registrada en Clip |

Si ya se usa `ClipSandbox__`, conservar ese prefijo para toda la sección de demostración. Una sección `Clip` tiene prioridad completa. No mezclar ambos prefijos. Ver [checkout](CLIP-CHECKOUT.md) y [webhook](CLIP-WEBHOOK.md).

## 3. Compilación del frontend

| Variable Vercel | Demostración | Producción |
|---|---|---|
| `VITE_CLIP_CHECKOUT_ENABLED` | true | true tras autorización |
| `VITE_CLIP_ENVIRONMENT` | sandbox | production |
| `VITE_CLIP_PUBLIC_KEY` | Pública Sandbox | Pública del comercio real |
| `VITE_CLIP_SANDBOX_ON_PRODUCTION` | true solo en la URL de demostración de Vercel Production | false |
| `VITE_CLIP_SANDBOX_ENABLED` | false | false |

Volver a compilar tras cambiar las variables. Antes de habilitar cobros revisar que coincidan entorno, API, comercio y webhook. No colocar secretos de Clip, claves privadas de Supabase ni la clave de Resend en Vercel con prefijo VITE_.

## 4. Prueba completa antes de entregar

- Activar el correo de pruebas. Crear una reserva nueva con datos ficticios en Vercel y completar el pago con Clip Sandbox. Confirmar que la API registra la aprobación y un único aviso con `EsPrueba=true`.
- Esperar el ciclo del worker (un minuto). En [Resend](https://resend.com/emails) comprobar entrega y revisar el buzón de pruebas. Esperar asunto [PRUEBA], texto sin cobro real, logo, folio, paquete, cantidad de participantes y horario local. Abrir el botón con la sesión titular y comparar el detalle. Una cuenta ajena no debe poder consultarlo.
- Repetir la consulta del pago y comprobar que no llega un duplicado. Un rechazo o un canje gratuito no debe generar aviso. Aceptado por el proveedor y entregado al buzón son estados diferentes.

## 5. Paso a producción y reversión

Verificar el dominio del cliente en [Resend](https://resend.com/domains) y configurar un remitente de ese dominio en Configuración → Plantillas de avisos (`notifyEmail`). Usar base y credenciales del cliente. Desactivar el worker durante el cambio. Revisar avisos reales pendientes y vigentes antes de activarlo, ya que podrían salir al arrancar. Los de Sandbox quedan excluidos. Solicitar autorización para cualquier cargo real y validar después la reserva, el destinatario confirmado en Supabase y la entrega.

Si hay problemas, desactivar el envío y reiniciar las instancias. Los avisos reales siguen encolándose y vencen a las 23 horas. Los nuevos pagos Sandbox con el envío apagado no generan avisos. No volver a una versión que ignore `EsPrueba` con avisos Sandbox pendientes. La migración impide retirar la columna mientras queden pendientes de prueba. Revisar [contrato de correo](CORREO-RESERVA-PAGADA.md) antes de reactivar.
