# Clip · Checkout Sandbox de reservas y pedidos · 8 dic 2026

## Estado y alcance

Kevin confirmó tokenización, creación de un pago manual de $100 MXN y aprobación tras 3DS en el Preview. Esta entrega conecta el SDK con **reservas y pedidos propios**: tokenizar → API → Clip → 3DS si corresponde → consulta verificada → confirmación local. Implementado y probado localmente; **pendiente publicar esta entrega y probar el flujo completo con una reserva y un pedido de QA**. No es una habilitación de producción.

Mercado Pago se conserva. No se conectan alimentos, eventos, membresías, cobros recurrentes ni dispositivos de terminal física. Recepción puede seguir creando reservas asistidas; el pago Clip de esta entrega requiere sesión del titular de la reserva/pedido, no autoriza al empleado a cargar tarjetas por otra cuenta.

## Configuración

Conservar las credenciales privadas ya configuradas en Azure: `ClipSandbox__Enabled`, `ClipSandbox__ApiKey` y `ClipSandbox__SecretKey`. Agregar:

| Entorno | Variable | Valor para pruebas |
| --- | --- | --- |
| API Azure | `ClipSandbox__CheckoutEnabled` | `true` |
| API Azure | `ClipSandbox__ConciliacionEnabled` | `true` |
| Vercel **Preview** | `VITE_CLIP_CHECKOUT_ENABLED` | `true` |
| Vercel Preview | `VITE_CLIP_SANDBOX_PUBLIC_KEY` | Conservar clave pública Sandbox `test_…` |

Los indicadores del backend son false por defecto. En User Secrets se usa `ClipSandbox:CheckoutEnabled` y `ClipSandbox:ConciliacionEnabled`, con dos puntos. No colocar Secret Key ni Basic en Vercel. La validación rechaza claves sin prefijo `test_`; además exige que Clip identifique el comercio como Sandbox en cada consulta.

El frontend excluye el formulario de Production incluso si la bandera está en true. Conservar configuración de Auth/Supabase y `VITE_DATA_SOURCE=api`/`VITE_API_URL` del sitio. Permitir el **origen exacto del nuevo Preview** en `Cors__AllowedOrigins__N` de Azure sin sobrescribir los existentes, reiniciar la API y reconstruir el Preview tras cambiar variables.

Migración: `20261208174005_ClipSandboxCheckout`, **aplicada al Supabase compartido el 8 de diciembre de 2026**. Añade `EsClip=false` a pagos existentes y la tabla privada `IntentosPagoClip`, con RLS habilitado, FK restrictivas, precisión 12,2 e índices únicos para ID remoto y un intento activo por destino. No transforma pagos anteriores ni elimina datos.

## Uso en el sitio

1. Iniciar sesión en el Preview con la cuenta dueña del destino.
2. Crear una reserva o un pedido real de **QA** como hasta ahora. En la confirmación de reserva o detalle del pedido aparece **Pagar con Clip · Pruebas**.
3. Si aparece **Continuar al pago seguro**, pulsarlo: abre el documento con sus permisos de tarjeta y 3DS. Navegar con React Router no cambia los headers del documento anterior, por lo que el componente no intenta cargar Clip bajo una política incompatible.
4. Comprobar el teléfono de diez dígitos y aceptar las condiciones. Cargar el formulario, introducir únicamente una tarjeta oficial Sandbox y pulsar Pagar. La tarjeta vive en el iframe de Clip; la API recibe solo el token y datos de contacto.
5. Completar 3DS si Clip lo solicita. Un mensaje del iframe solo vuelve a consultar la API: origen `https://3ds.payclip.com`, ventana concreta e ID remoto deben coincidir.
6. Cuando la API verifique el pago, se actualiza la reserva/pedido y se recarga su detalle. El inventario del pedido se descuenta una vez; los consumibles de una reserva siguen descontándose al registrar llegada, según su flujo existente.
7. Si se pierde conexión, **Consultar estado del pago** recupera el intento existente. Reabrir el detalle también lo recupera desde el servidor; no depende de localStorage ni del token anterior.

No se marca como pagado por tokenización, respuesta del iframe, retorno del navegador o estado `authorized`. La API exige `approved / AP-PAI01`, el mismo Payment ID, MXN, importe exacto del destino y `external_reference` igual al UUID local del intento.

## Contrato HTTP

Todas las rutas del cliente requieren JWT válido y PerfilActivo. La propiedad del destino/intento se valida en backend; un Administrador no adquiere por ello acceso al checkout de otro titular.

| Método y ruta | Función |
| --- | --- |
| POST `/api/reservas/{id}/checkout/clip` | Iniciar o recuperar un intento de la reserva propia |
| POST `/api/pedidos/{id}/checkout/clip` | Iniciar o recuperar un intento del pedido propio |
| GET a las mismas rutas | Consultar el intento activo o último rechazado; 204 si no hay intento propio |
| GET `/api/pagos/clip/{idOperacion}` | Consultar y conciliar un intento propio |
| POST `/api/administracion/clip/intentos/{idOperacion}/recuperacion` | Solo Administrador: recuperar un resultado ambiguo mediante un ID remoto verificado |

POST de creación:

```json
{
  "idOperacion": "UUID-nuevo-por-intento",
  "cardToken": "UUID-del-SDK",
  "email": "cliente@example.com",
  "telefono": "5555555555"
}
```

No se recibe importe del frontend. Un reintento con el mismo UUID y datos recupera el resultado; otro destino, usuario o contenido devuelve 409. Solo se permite otro UUID después de un rechazo/cancelación **verificado con Clip**. El token, correo y teléfono no se almacenan en la tabla: se conserva un hash de solicitud para comparar reintentos. No se registran PAN/CVV, credenciales ni respuestas crudas.

Respuesta: `id`, `paymentId`, `importe`, `estado` (`Creando`, `Pendiente`, `Aprobado`, `Rechazado`, `Revision`), `codigo`, `autenticacionUrl`, `aplicado`, `requiereRevision`. **Para mostrar confirmación local debe ser `aplicado=true`.** `Aprobado` con `aplicado=false` requiere conciliación de negocio; no habilita otro cobro.

Recuperación administrativa: cuerpo `{ "paymentId": "UUID-remoto" }`. El servidor consulta Clip y exige importe, moneda y referencia local exactos antes de asociarlo. No acepta el pago manual de la prueba inicial, cuya referencia estaba vacía, ni un ID enviado por el cliente sin verificación.

## Seguridad operativa y recuperación

- Primero se confirma una transacción local Serializable que reserva el intento y el registro de pago; después se realiza **un solo POST** remoto. No se mantienen transacciones de BD abiertas durante llamadas a Clip.
- No se presupone una cabecera de idempotencia de Payments que no se haya verificado en su contrato. Si POST da timeout, error HTTP o respuesta incompleta, el intento queda en revisión; **no se repite automáticamente el cargo**.
- Si se recibió el ID remoto, se guarda y se consulta. Si la respuesta se perdió antes de conocerlo, un Administrador debe localizarlo en Clip por la referencia UUID y usar recuperación. Una interrupción antes de enviar el POST también puede requerir revisión conservadora; no hay liberación automática de intentos ambiguos.
- La tarea de conciliación opt-in consulta hasta diez intentos conocidos por ciclo de un minuto; usa un contexto independiente por intento y rota también los que fallan para no bloquear los siguientes. No crea cargos. App Service debe estar activo para ejecutarla; si está detenido, al volver a abrir el detalle se puede consultar de nuevo.
- **No se implementa un webhook de Clip con firma inventada.** La recuperación actual se hace por polling de servidor y consultas autenticadas. Un webhook formal queda pendiente de validar su contrato; no se acepta su body como prueba de pago.
- La reserva conserva el plazo inicial configurable de diez minutos. Un intento iniciado dentro del plazo mantiene la ocupación mientras Clip tenga resultado pendiente/ambiguo, como el flujo existente de conciliación; no se libera una línea si aún puede llegar un cobro. Rechazado y plazo vencido permiten liberarla. Los intentos ambiguos sin ID requieren revisión para evitar bloqueos indefinidos.
- Al comenzar Clip se fija ese proveedor para el destino: no se permite otro checkout de Mercado Pago ni confirmación/registro manual. Su webhook/conciliación tampoco modifica pagos de Clip. La cancelación de pedidos se bloquea mientras exista intento activo o cobro recibido.
- Si Clip cobró y faltan existencias, la transacción de inventario revierte completa. El intento conserva aprobación sin aplicar y se muestra en revisión; no invita a pagar de nuevo. Tras resolver el inventario, otra conciliación puede terminar la confirmación. Reembolsos externos antes de aplicarlo dejan revisión, no se acreditan como pago completo.

## Validación y límites

Pruebas HTTP con proveedor simulado: confirmación e idempotencia en reservas/pedidos, rechazo y nuevo intento, referencia/importe/moneda, propiedad, timeout y recuperación, aislamiento MP/manual y rotación tras fallo. Prueba PostgreSQL en esquema temporal: cobro aprobado con faltante, rollback sin descuento parcial y posterior aplicación una sola vez sin otro POST. No se ejecutan pruebas de concurrencia por indicación de Kevin.

Resultado local: 654 pruebas aprobadas y 88 PostgreSQL omitidas en la suite general; la nueva prueba PostgreSQL se ejecutó por separado y pasó. Siete comprobaciones frontend y builds Preview/Production correctos; se comprobó que el build Production no contiene el formulario Clip aun con sus banderas true. EF no detecta cambios de modelo pendientes.

Documentación contrastada: [SDK y POST desde backend](https://developer.clip.mx/reference/realizar-el-pago-con-el-sdk-de-checkout-transparente), [consulta de transacción y referencia de máximo 36 caracteres](https://developer.clip.mx/reference/obtenerdetalletransaccion), [3DS](https://developer.clip.mx/reference/autenticacion-3ds-sdk). El UUID local usa 36 caracteres y no reutiliza el prefijo `reserva:` de Mercado Pago.

Pendiente: QA de este flujo integrado en Vercel/Azure con tarjetas Sandbox, contrato/prueba de webhooks, operación de revisión de intentos ambiguos y habilitación de producción/credenciales comerciales. No cambiar credenciales por las de producción: esta entrega está limitada a Sandbox.
