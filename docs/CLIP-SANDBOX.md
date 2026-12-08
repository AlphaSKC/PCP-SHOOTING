# Clip · Prueba temporal de tokenización · 8 dic 2026

## Objetivo y estado

Página independiente **`/clip-sandbox`** para obtener un Card Token de una tarjeta de pruebas mediante Checkout Transparente de Clip, copiarlo y utilizarlo después en Postman. Implementada en React/TypeScript, en la rama **`feature/clip-sandbox`**. **Todavía no desplegada ni validada con un token real en Vercel.**

Esta página no envía cargos, no consulta pedidos ni reservas y no necesita Supabase Auth o la API C#. No se eliminó ni modificó Mercado Pago ni se incorpora todavía Clip como proveedor formal del backend.

Kevin informó que cuenta con credenciales Sandbox y que su prueba con un token ficticio alcanzó la validación `payment_method.token not found`. Es evidencia comunicada de autenticación/validación negativa, **no de un pago aprobado ni del contrato completo de pagos**. La clave pública de pruebas facilitada se usó solo en el entorno de compilación local; no se escribió en archivos versionados. No se solicitaron Secret Key ni Basic.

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
- Excepción CSP limitada a la ruta: scripts de sdk.clip.mx y tools.clip.mx, iframe elements.clip.mx y conexiones tools.clip.mx. El SDK observado incorpora scripts de riesgo/métricas de tools.clip.mx; permitir conexiones no bastaba para cargarlos como scripts. **No se autoriza JavaScript inline ni unsafe-eval**; una inicialización opcional de telemetría inline del proveedor puede seguir bloqueada. La CSP del resto del sitio conserva su valor anterior y no se superpone con la excepción.
- Sin formularios propios de PAN/CVV. Se rechazan valores Basic/Bearer, credenciales combinadas y claves sin el prefijo de pruebas `test_` que se utiliza en este proyecto. La validación local no sustituye a la de Clip; no se usa para afirmar que la clave haya sido aceptada por el servidor.
- Los mensajes del proveedor no se vuelcan en pantalla: solo códigos acotados y texto genérico para evitar imprimir datos introducidos o credenciales.
- Carga del script acotada a 20 s. Tokenización acotada a 45 s; si vence, se desmonta el iframe y se exige otro formulario antes de reintentar. Evita que una respuesta tardía del SDK se confunda con un segundo intento. Doble envío bloqueado; limpieza de iframe al reiniciar/desmontar.

## Verificación realizada

- Cinco comprobaciones automatizadas aprobadas: exclusión de Production aun con bandera true, rechazo de credenciales equivocadas, resultado limitado a ID, errores sin información sensible y aislamiento de CSP/reescrituras por ruta.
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

- Publicar el Preview con las variables indicadas y comprobar la carga real del iframe bajo sus headers de Vercel.
- Generar un token real de Sandbox; después comprobar pago aprobado, rechazos, consulta y webhooks desde Postman/backend. No usar el resultado de tokenización como confirmación de pago.
- Incorporación formal futura de Clip como proveedor independiente, conservando Mercado Pago y reutilizando reglas de negocio sin mezclarlas con esta página temporal.
- Antes de producción, resolver con el cliente/Clip los puntos comunicados por Kevin: tipo de cuenta/registro de persona moral, constancia fiscal, información bancaria y aprobación de la actividad comercial para Checkout. Esta entrega no comprueba ni da por aprobados esos requisitos.
