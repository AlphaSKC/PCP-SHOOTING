# Clip · Pruebas de tokenización y 3DS · 8 dic 2026

## Objetivo y estado

Página independiente **`/clip-sandbox`** para tokenizar tarjetas de pruebas y consultar un pago creado en Postman. Kevin confirmó despliegue Preview, tokenización, POST/GET y finalmente **pago Sandbox aprobado de $100 MXN tras 3DS**. El acceso desde Preview requirió configurar su origen exacto en CORS de Azure. La integración posterior con reservas/pedidos está en [CLIP-CHECKOUT.md](CLIP-CHECKOUT.md), con banderas y alcance independientes.

Este incremento incorpora consulta administrativa desde la API y un iframe para completar 3DS. La página no crea cargos ni aplica el resultado a reservas/pedidos. Mercado Pago permanece intacto. Las credenciales privadas quedan en el backend; nunca se pide pegarlas en el navegador.

## Consulta segura y 3DS · 8 dic 2026

Backend: **GET `/api/administracion/clip-sandbox/pagos/{paymentId}`**, requiere JWT de Supabase y rol Administrador. Deshabilitado por defecto (404). Se consulta el ID con Basic desde el servidor a `https://api.payclip.com/payments/{id}`; sin redirecciones HTTP, sin reintentos de cobro, timeout de 20 segundos y límite de respuesta. Se comprueban ID, MXN y nombre del comercio terminado en SANDBOX. Se devuelve únicamente ID, importe, moneda, estado/código, indicador aprobado y URL 3DS validada. No devuelve el JSON crudo de Clip, datos de tarjeta, token de tarjeta ni credenciales. No se modifica la BD, por lo que no necesita migración.

Configurar en **Azure → Variables de entorno**:

| Nombre | Valor |
| --- | --- |
| `ClipSandbox__Enabled` | `true` |
| `ClipSandbox__ApiKey` | API Key pública de Sandbox `test_…` |
| `ClipSandbox__SecretKey` | Secret Key de Sandbox; exclusivamente en backend |

En desarrollo local usar **User Secrets con dos puntos**, desde la raíz del repositorio (reemplazar valores localmente):

```powershell
dotnet user-secrets set "ClipSandbox:Enabled" "true" --project PCP-Shooting/PCP-Shooting
dotnet user-secrets set "ClipSandbox:ApiKey" "CLAVE_PUBLICA_SANDBOX" --project PCP-Shooting/PCP-Shooting
dotnet user-secrets set "ClipSandbox:SecretKey" "CLAVE_SECRETA_SANDBOX" --project PCP-Shooting/PCP-Shooting
```

En el Preview conservar `VITE_API_URL`, `VITE_AUTH_MODE=supabase`, URL y clave pública de Supabase del login existente. Azure CORS debe permitir **el origen exacto del Preview** mediante la configuración existente del proyecto; no usar asterisco con credenciales. Publicar API y Preview con este código después de configurar sus variables.

Flujo de prueba:

1. Iniciar sesión como Administrador **en la misma pestaña y origen Preview**; volver a abrir `/clip-sandbox` en la barra de dirección. Una sesión en producción u otro Preview no se comparte. El enlace a login usa la misma pestaña para conservar también sesiones no persistentes.
2. Pegar el **Payment ID** del POST de Postman en la sección 3 (no el Card Token). Se puede consultar el pago ya creado; no volver a cobrarlo.
3. La API consulta Clip. Si está pendiente por 3DS, se presenta su iframe HTTPS de `3ds.payclip.com`. Completar la validación de Sandbox dentro del iframe.
4. Se acepta el aviso `event.data.paymentId` únicamente desde ese origen, la ventana concreta del iframe y el mismo ID. El aviso **solo dispara otra consulta al backend**. Si no llega, usar Consultar estado en Clip.
5. Únicamente `approved / AP-PAI01` se muestra como cobrado; `authorized` no equivale a cargo completado. Un error de consulta mantiene el resultado anterior identificado como tal y no confirma un pago nuevo.

Contrato: [3DS oficial de Clip](https://developer.clip.mx/reference/autenticacion-3ds-sdk) y [consulta de una transacción](https://developer.clip.mx/reference/obtenerdetalletransaccion). El pago manual existente no tiene referencia de reserva/pedido y no se puede asociar arbitrariamente a una compra.

## Publicar el Preview

En el proyecto existente de Vercel, usando la rama `feature/clip-sandbox` y **entorno Preview**:

1. Conservar Root Directory `PCP-ShootingWeb`, framework Vite, Build Command `npm run build`, Output Directory `dist`.
2. Crear estas variables **solo para Preview**, preferiblemente limitadas a esa rama:

   | Variable | Valor |
   | --- | --- |
   | `VITE_CLIP_SANDBOX_ENABLED` | `true` |
   | `VITE_CLIP_SANDBOX_PUBLIC_KEY` | Únicamente la API Key pública Sandbox entregada por Clip (`test_…`), sin Basic, Bearer, Secret Key ni Base64 de credenciales. |

3. Publicar/republicar esa rama como Preview después de configurar las variables. Vite incorpora la clave pública al compilar; modificarla requiere otro despliegue.
4. Abrir `https://<dominio-del-preview>/clip-sandbox`, no la URL pública de producción.
5. Si el proyecto usa Deployment Protection, conservarla y acceder como colaborador autorizado. La página no implementa un login alternativo propio: una URL Preview no equivale por sí sola a control de acceso.

Vercel proporciona `VERCEL_ENV=preview`; no establecerla manualmente como variable VITE ni falsearla en Production. Si el entorno de compilación no expone esa variable del sistema, la herramienta se excluye de forma segura. El indicador `VITE_CLIP_SANDBOX_ENABLED=true` **no puede habilitarla en Production**. No se cambió la rama principal ni se hizo commit, push o despliegue desde esta sesión.

## Uso

1. La pantalla comprueba HTTPS y la configuración de clave pública de Sandbox. HTTP, incluso localhost, deja deshabilitada la carga para evitar el bloqueo `frame-ancestors` observado en Clip.
2. Confirmar el uso exclusivo de clave y tarjetas de pruebas; pulsar **Cargar formulario de Clip**.
3. Introducir una tarjeta oficial de Sandbox **dentro del iframe de Clip**. Consultar su documentación para vencimiento/CVV; no se presentan `12/29` o `123` como valores confirmados.
4. Pulsar **Generar Card Token**. Se llama a `card.cardToken()` y se muestra únicamente el campo `id` con la hora de generación, no la respuesta cruda ni datos del tarjetahabiente.
5. **Copiar Card Token** coloca únicamente el ID en el portapapeles. Pegarlo como `payment_method.token` en la petición de Postman ya preparada por el equipo. La autenticación privada permanece en Postman/backend.
6. Limpiar el resultado o reiniciar el formulario cuando se termine. No se guarda en localStorage, sessionStorage, URL, logs ni backend; el portapapeles del usuario conserva lo que este copie hasta reemplazarlo.

Clip documenta **15 minutos de vigencia y un solo uso** para el Card Token. La página genera tokens, no certifica que un pago posterior haya sido aprobado. SDK y contrato de tokenización: [documentación oficial de Checkout Transparente](https://developer.clip.mx/reference/configuracion-del-sdk-de-checkout-transparente). Tarjetas: [Sandbox de Clip](https://developer.clip.mx/reference?page=i-sand).

## Implementación y aislamiento

- Entrada MPA `clip-sandbox.html`, separada del router, login, carrito y layout públicos. Vercel `cleanUrls` permite acceder sin `.html`; la reescritura SPA excluye exactamente esta ruta. [Comportamiento documentado por Vercel](https://vercel.com/docs/project-configuration/vercel-json).
- La compilación agrega esa entrada únicamente con bandera true y entorno Preview, o para servidor local opt-in. Un build normal/Production no genera HTML ni bundle propio de esta herramienta. En producción la ruta queda fuera de la reescritura SPA y, al no existir archivo, responde no encontrada.
- No aparece en menús ni sitemap; robots la excluye. HTML y headers de la ruta incluyen noindex; respuesta no-store y referrer no-referrer.
- El SDK se carga desde `https://sdk.clip.mx/js/clip-sdk.js`, sin copiarlo ni empaquetarlo. `new ClipSDK(publicKey)`, Card light/es y `mount` siguen la configuración publicada por Clip.
- Excepción CSP limitada a la ruta: scripts de sdk.clip.mx y tools.clip.mx, iframes elements.clip.mx/3ds.payclip.com y conexiones tools.clip.mx, Supabase y API Azure. El SDK observado incorpora scripts de riesgo/métricas de tools.clip.mx; permitir conexiones no bastaba para cargarlos como scripts. **No se autoriza JavaScript inline ni unsafe-eval**; una inicialización opcional de telemetría inline del proveedor puede seguir bloqueada. La CSP del resto del sitio conserva su valor anterior y no se superpone con la excepción.
- Sin formularios propios de PAN/CVV. Se rechazan valores Basic/Bearer, credenciales combinadas y claves sin el prefijo de pruebas `test_` que se utiliza en este proyecto. La validación local no sustituye a la de Clip; no se usa para afirmar que la clave haya sido aceptada por el servidor.
- Los mensajes del proveedor no se vuelcan en pantalla: solo códigos acotados y texto genérico para evitar imprimir datos introducidos o credenciales.
- Carga del script acotada a 20 s. Tokenización acotada a 45 s; si vence, se desmonta el iframe y se exige otro formulario antes de reintentar. Evita que una respuesta tardía del SDK se confunda con un segundo intento. Doble envío bloqueado; limpieza de iframe al reiniciar/desmontar.

## Verificación realizada

- Seis comprobaciones frontend aprobadas: exclusión de Production, credenciales públicas, resultado limitado a ID, errores redactados, aislamiento CSP y destinos/mensajes 3DS.
- Ocho pruebas HTTP del backend aprobadas: permisos, deshabilitado por defecto, respuesta limitada y clasificación approved/pending/authorized; comercio ajeno a Sandbox rechazado. Suite local sin concurrencia: 645 aprobadas y 87 PostgreSQL omitidas. No se ejecutó una prueba real de Clip desde el backend por falta de credenciales privadas configuradas en esta sesión.
- `npm run build` aprobado para Production con bandera true: no existe `dist/clip-sandbox.html`.
- `npm run build` aprobado para Preview con bandera true y la clave pública de pruebas: HTML independiente generado, noindex y sin entrada en sitemap.
- Inspección visual en escritorio y móvil a 390 px (área útil 375 px), sin desbordamiento horizontal. HTTPS bloqueado en HTTP y botón deshabilitado comprobados en navegador. **No se simuló HTTPS ni se omitió esa protección para generar un token local.**
- Revisión de código: corregidos permisos de scripts de tools.clip.mx y reinicio obligatorio tras timeout. No se ejecutó pago ni se enviaron datos reales de tarjeta. El SDK se contrastó con su documentación y código oficial servido el 8 dic.

Comando de comprobación (Node 22.16 o compatible):

```text
node --experimental-strip-types --test scripts/clip-sandbox.test.mjs
```

Ejecutarlo desde `PCP-ShootingWeb`. El aviso de Node sobre soporte experimental de TypeScript no es un fallo de pruebas. La compilación también presenta avisos de anotaciones de Zod/Rollup ajenos a este cambio; termina correctamente.

## Pendientes

- Herramienta técnica publicada y aprobación Sandbox confirmada por Kevin. Pendiente prueba de rechazos y webhooks; no usar tokenización ni mensaje del iframe como confirmación.
- Checkout integrado de reservas/pedidos preparado para QA, descrito en [CLIP-CHECKOUT.md](CLIP-CHECKOUT.md). Publicar esta nueva entrega y probarla con destinos reales de QA; la aprobación manual anterior no acredita una reserva/pedido.
- Antes de producción, resolver con el cliente/Clip los puntos comunicados por Kevin: tipo de cuenta/registro de persona moral, constancia fiscal, información bancaria y aprobación de la actividad comercial para Checkout. Esta entrega no comprueba ni da por aprobados esos requisitos.
