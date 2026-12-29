# Clip · Checkout de reservas y pedidos · 8 dic 2026

## F44 · Órdenes de alimentos

Nuevo destino `ordenes-alimentos` en POST/GET `/api/ordenes-alimentos/{id}/checkout/clip`. En POST son obligatorios `versionOrden` e `importeEsperado` además de los campos comunes. Es exclusivo del titular web. Confirmación por consulta verificada, webhook o conciliación. El plazo limita el inicio y se protege la orden en revisión. [Estados, reintentos y ejemplo](ORDENES-ALIMENTOS.md).

## B05.1 · Avisos de prueba

El checkout de reservas conserva su contrato. Una aprobación Sandbox verificada puede generar un [correo de prueba](CORREO-RESERVA-PAGADA.md) al buzón configurado por el servidor. La respuesta de pago no acredita entrega del correo. El enlace requiere la sesión del titular. [Configuración por entorno](CONFIGURACION-PRODUCCION.md).

## Estado y alcance

Kevin confirmó tokenización, un pago manual de $100 MXN tras 3DS y después **una reserva pagada desde el flujo integrado Sandbox**. La nueva revisión simplifica la experiencia: formulario automático y un botón Pagar; consulta automática del resultado sin botón de diagnóstico. Preparada selección explícita Sandbox/Production, sin activar ni realizar cobros reales. **Pendiente publicar esta revisión de interfaz y validar también un pedido integrado. Producción no ha sido validada con dinero real.**

Mercado Pago se conserva. No se conectan alimentos, eventos, membresías, cobros recurrentes ni dispositivos de terminal física. Recepción puede seguir creando reservas asistidas; el pago Clip de esta entrega requiere sesión del titular de la reserva/pedido, no autoriza al empleado a cargar tarjetas por otra cuenta.

## Configuración

Conservar las credenciales privadas ya configuradas en Azure: `ClipSandbox__Enabled`, `ClipSandbox__ApiKey` y `ClipSandbox__SecretKey`. Agregar:

| Entorno | Variable | Valor para pruebas |
| --- | --- | --- |
| API Azure | `ClipSandbox__CheckoutEnabled` | `true` |
| API Azure | `ClipSandbox__ConciliacionEnabled` | `true` |
| Vercel **Preview** | `VITE_CLIP_CHECKOUT_ENABLED` | `true` |
| Vercel Preview | `VITE_CLIP_SANDBOX_PUBLIC_KEY` | Conservar clave pública Sandbox `test_…` |

Los indicadores del backend son false por defecto. En User Secrets se usa `ClipSandbox:CheckoutEnabled` y `ClipSandbox:ConciliacionEnabled`, con dos puntos. No colocar Secret Key ni Basic en Vercel. Sin nueva configuración el entorno sigue siendo Sandbox: exige prefijo `test_` y comercio Sandbox. Las variables existentes de QA siguen funcionando.

Por defecto el frontend excluye **checkout Sandbox** de Vercel Production. Desde el 10 dic puede habilitarse explícitamente en el dominio principal mediante `VITE_CLIP_SANDBOX_ON_PRODUCTION=true`, como se describe a continuación. La herramienta `/clip-sandbox` continúa excluida. Conservar Auth/Supabase y `VITE_DATA_SOURCE=api`/`VITE_API_URL`. Permitir el origen exacto usado en `Cors__AllowedOrigins__N` de Azure sin sobrescribir los existentes; reiniciar API y reconstruir Vercel tras cambiar variables.

### Sandbox en pcp-shooting.vercel.app · 10 dic 2026

Autorizado por Kevin para probar en el dominio principal sin Preview. Vercel Production identifica el despliegue, no el entorno de cobro de Clip. El opt-in requiere ambas banderas de checkout y entorno Sandbox explícito; no habilita cobros reales ni la herramienta temporal.

En el proyecto Vercel, ámbito **Production**:

```text
VITE_CLIP_CHECKOUT_ENABLED=true
VITE_CLIP_SANDBOX_ON_PRODUCTION=true
VITE_CLIP_ENVIRONMENT=sandbox
VITE_CLIP_PUBLIC_KEY=<API Key pública de pruebas, prefijo test_>
VITE_CLIP_SANDBOX_ENABLED=false
```

Conservar `VITE_DATA_SOURCE=api`, `VITE_API_URL` y las dos variables públicas de Supabase. Guardar las variables y hacer un nuevo despliegue Production tras publicar el código: cambiar variables no cambia un bundle ya compilado.

En Azure, usando la sección existente `ClipSandbox` de la captura de Kevin:

```text
ClipSandbox__Enabled=true
ClipSandbox__CheckoutEnabled=true
ClipSandbox__ConciliacionEnabled=true
ClipSandbox__Environment=Sandbox
ClipSandbox__ApiKey=<API Key pública de pruebas>
ClipSandbox__SecretKey=<Secret Key de pruebas, únicamente backend>
Cors__AllowedOrigins__N=https://pcp-shooting.vercel.app
```

`N` es un índice libre de la lista de orígenes; no añadir otro si ya está permitido. Guardar y reiniciar la API. Si ya existe una sección `Clip`, esta prevalece completa sobre `ClipSandbox`: configurar el entorno/credenciales de pruebas en la sección efectiva, sin mezclar secretos de ambas. No es necesario crear `Clip` para este ajuste.

El checkout de reservas y pedidos muestra **«Pago de prueba (Sandbox). No se realiza un cobro real»**. Compilar un checkout habilitado exige clave pública compatible con el entorno; Sandbox acepta únicamente `test_`, mientras Production rechaza esas claves. La Secret Key permanece fuera del frontend. La confirmación sigue consultándose desde el backend; cambiar esta bandera no altera idempotencia, 3DS, importes ni aplicación de pagos.

Al habilitar cobros reales posteriormente, quitar la excepción (`VITE_CLIP_SANDBOX_ON_PRODUCTION=false`) y seguir la configuración comercial completa de la sección siguiente. No basta con cambiar una clave.

Verificación: nueve comprobaciones del checkout aprobadas; build completo TypeScript/Vite/SEO con `VERCEL_ENV=production`, Sandbox y opt-in usando clave pública ficticia; `/clip-sandbox.html` ausente aun con bandera técnica true. Compilación con clave de otro entorno rechazada. No se cambiaron variables de Azure/Vercel ni se desplegó desde Codex; prueba real en el dominio pendiente del despliegue de Kevin.

### Preparación para producción · no activada

El cambio no se limita a sustituir claves de pruebas por reales. La cuenta/Checkout del cliente debe estar habilitada por Clip y hace falta seleccionar el mismo entorno en ambos lados y verificar el comercio esperado.

Crear una sección **completa** `Clip` en Azure (no combinar claves entre las secciones):

| Variable API | Valor al autorizar el lanzamiento real |
| --- | --- |
| `Clip__Enabled` | `true` |
| `Clip__CheckoutEnabled` | `true` |
| `Clip__ConciliacionEnabled` | `true` |
| `Clip__Environment` | `Production` |
| `Clip__ApiKey` | API Key real de Clip |
| `Clip__SecretKey` | Secret Key real de Clip, solo en API |
| `Clip__MerchantName` | Nombre **exacto** del comercio real devuelto por Clip, verificado con el cliente/proveedor; no inferirlo quitando SANDBOX del nombre de pruebas |

En Vercel **Production**, cuando se autorice el lanzamiento:

| Variable frontend | Valor |
| --- | --- |
| `VITE_CLIP_CHECKOUT_ENABLED` | `true` |
| `VITE_CLIP_ENVIRONMENT` | `production` |
| `VITE_CLIP_PUBLIC_KEY` | API Key pública real de Clip |

Para QA, `VITE_CLIP_ENVIRONMENT=sandbox` (predeterminado) y clave pública Sandbox; se admite `VITE_CLIP_PUBLIC_KEY` y, como compatibilidad, `VITE_CLIP_SANDBOX_PUBLIC_KEY`. Una clave `test_` hace fallar la compilación si se habilita checkout Production. Los Preview no habilitan el modo Production; `/clip-sandbox` sigue excluido de Production. No se cambiaron variables reales ni se realizó despliegue desde esta entrega.

Si existe la sección `Clip`, se usa completa; **no** se rellenan sus secretos ausentes desde `ClipSandbox`. Si no existe, se conserva la sección anterior sin cambios. Se puede usar `Clip__Environment=Sandbox` con una sección completa para unificar nombres en QA, pero no es obligatorio migrar ahora.

Cada intento guarda `Entorno`; el POST incluye `entorno: Sandbox|Production` y rechaza discrepancias con 409 antes del cargo. GET y el worker no consultan intentos con credenciales de otro entorno. Migración `20261208220812_EntornoPagosClip`, aplicada en Supabase el 8 de diciembre: los intentos previos quedan Sandbox. No reutilizar reservas/pedidos de pruebas para cobros reales.

Migración: `20261208174005_ClipSandboxCheckout`, **aplicada al Supabase compartido el 8 de diciembre de 2026**. Añade `EsClip=false` a pagos existentes y la tabla privada `IntentosPagoClip`, con RLS habilitado, FK restrictivas, precisión 12,2 e índices únicos para ID remoto y un intento activo por destino. No transforma pagos anteriores ni elimina datos.

## Uso en el sitio

1. Iniciar sesión en el Preview con la cuenta dueña del destino.
2. Elegir actividad, horario, líneas y participantes, o confirmar el pedido del carrito. La reserva pasa directamente al pago sin una pantalla intermedia para volver a pulsar Continuar.
3. La página **Pago seguro** comprueba intentos previos y carga automáticamente el formulario. Si viene desde otra ruta SPA sin los permisos CSP adecuados, recarga automáticamente el documento de pago; no pide pulsar otro botón.
4. El teléfono se toma del perfil y solo se solicita si falta uno válido de diez dígitos. Capturar tarjeta, aceptar las condiciones y pulsar **Pagar**. En Sandbox permanece un aviso discreto de entorno de pruebas; usar solo tarjetas oficiales de pruebas. La tarjeta vive en el iframe de Clip; la API recibe token y contacto.
5. Completar 3DS si Clip/banco lo solicitan; no se fuerza su solicitud desde el payload. El mensaje valida origen, ventana e ID y solo dispara una consulta del servidor.
6. La confirmación llega automáticamente y actualiza el detalle. El inventario del pedido se descuenta una vez; consumibles de reserva siguen ligados a llegada, como antes.
7. No hay botón Consultar pago en el flujo del cliente. Se consulta cada cuatro segundos mientras esté pendiente, sin superponer peticiones, con espera creciente hasta treinta segundos ante fallos y un minuto en pestaña oculta. Los intentos en revisión se consultan cada treinta segundos. Se detiene al aplicar/rechazar o desmontar la pantalla. El rechazo carga automáticamente un formulario para otro intento; Reintentar solo aparece ante error de carga/tokenización.
8. Si se pierde la respuesta de creación, se bloquea otro cargo y se recupera automáticamente el intento. Una respuesta vacía no permite reenviar. Reabrir el detalle también recupera el estado del servidor; no depende de localStorage ni del token anterior.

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
  "telefono": "5555555555",
  "entorno": "Sandbox"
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
- **Webhook de Checkout Transparente implementado el 10 dic**, con recepción persistente y GET privado obligatorio. No hay firma inventada ni se acredita por el body. Desactivado por defecto; [configuración y límites](CLIP-WEBHOOK.md). Polling y recuperación administrativa se conservan como respaldo.
- La reserva conserva el plazo inicial configurable de diez minutos. Un intento iniciado dentro del plazo mantiene la ocupación mientras Clip tenga resultado pendiente/ambiguo, como el flujo existente de conciliación; no se libera una línea si aún puede llegar un cobro. Rechazado y plazo vencido permiten liberarla. Los intentos ambiguos sin ID requieren revisión para evitar bloqueos indefinidos.
- Al comenzar Clip se fija ese proveedor para el destino: no se permite otro checkout de Mercado Pago ni confirmación/registro manual. Su webhook/conciliación tampoco modifica pagos de Clip. La cancelación de pedidos se bloquea mientras exista intento activo o cobro recibido.
- Si Clip cobró y faltan existencias, la transacción de inventario revierte completa. El intento conserva aprobación sin aplicar y se muestra en revisión; no invita a pagar de nuevo. Tras resolver el inventario, otra conciliación puede terminar la confirmación. Reembolsos externos antes de aplicarlo dejan revisión, no se acreditan como pago completo.

## Validación y límites

Pruebas HTTP con proveedor simulado: confirmación e idempotencia en reservas/pedidos, rechazo y nuevo intento, referencia/importe/moneda, propiedad, timeout y recuperación, aislamiento MP/manual y rotación tras fallo. Prueba PostgreSQL en esquema temporal: cobro aprobado con faltante, rollback sin descuento parcial y posterior aplicación una sola vez sin otro POST. No se ejecutan pruebas de concurrencia por indicación de Kevin.

La revisión actual pasó 659 pruebas locales (88 PostgreSQL omitidas en la suite general), una PostgreSQL ejecutada aparte y nueve comprobaciones frontend. Incluye comercio Production con proveedor simulado, cruce de entornos, reglas de compilación y decisión de polling. Build Production con clave pública ficticia aprobado: solo incluye checkout cuando se habilita explícitamente ese entorno, y nunca incluye la herramienta técnica Sandbox. No equivale a un cargo real ni valida la cuenta comercial del cliente.

Documentación contrastada: [SDK y POST desde backend](https://developer.clip.mx/reference/realizar-el-pago-con-el-sdk-de-checkout-transparente), [consulta de transacción y referencia de máximo 36 caracteres](https://developer.clip.mx/reference/obtenerdetalletransaccion), [3DS](https://developer.clip.mx/reference/autenticacion-3ds-sdk). El UUID local usa 36 caracteres y no reutiliza el prefijo `reserva:` de Mercado Pago.

Pendiente: publicar y validar esta simplificación, pedido completo Sandbox, entrega real de webhooks tras publicación/configuración, operación de revisión de intentos ambiguos y habilitación comercial/prueba supervisada de producción. Cambiar solo las claves anteriores no activa producción ni constituye validación de cobros reales.
