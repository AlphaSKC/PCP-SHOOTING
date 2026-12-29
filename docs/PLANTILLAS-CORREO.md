# E01–E04 · Plantillas de correo para Thiago

Los diseños vigentes están en [plantillas-correo](plantillas-correo/). Usar únicamente estos cuatro archivos. Los HTML de `supabase/plantillas-correo/` son históricos.

### Configurar E01–E03

En el proyecto PCP Shooting de Supabase, abrir Authentication → Emails → Templates. Guardar copia de cada asunto y cuerpo vigente antes de editar. Desde PowerShell en la raíz del repositorio, ejecutar cada comando por separado y pegar el resultado antes del siguiente.

```powershell
./supabase/plantillas-correo/Preparar.ps1 -Copiar E01 -Asunto
./supabase/plantillas-correo/Preparar.ps1 -Copiar E01
```

El primero copia el asunto. El segundo copia el cuerpo HTML sin el comentario inicial. Repetir para E02 y E03. Sin argumentos el script valida archivos y muestra asuntos, sin cambiar el portapapeles ni contactar a Supabase. Revisar la vista previa y guardar cada plantilla. En URL Configuration comprobar Site URL `https://pcp-shooting.vercel.app` y permitir los retornos de la tabla siguiente en el dominio activo.

| ID | Plantilla Supabase | Retorno del frontend |
|---|---|---|
| E01 | Confirm signup | `/login?confirmado=1` |
| E02 | Reset password | `/restablecer` |
| E03 | Change email address | `/perfil` |

### Archivos y asuntos

| ID | Archivo propuesto | Asunto propuesto |
|---|---|---|
| E01 | `01-confirmar-registro.html` | Confirma tu cuenta de PCP Shooting |
| E02 | `02-restablecer-contrasena.html` | Restablece tu contraseña de PCP Shooting |
| E03 | `03-cambiar-correo.html` | Confirma el cambio de correo de tu cuenta |
| E04 | `04-reserva-pagada.html` | El backend genera el asunto con el folio y el prefijo de pruebas cuando corresponda. |

## E01–E03 · Variables reales de Supabase Auth

Copiar los marcadores literalmente, incluido el punto y las mayúsculas. El botón siempre lleva `{{ .ConfirmationURL }}`. Supabase genera el enlace de verificación completo para cada envío. Las rutas que se indican debajo son destinos posteriores a la verificación. Usarlas directamente en el botón omitiría la validación del enlace.

El logo común puede usar `<img src="{{ .SiteURL }}/logo-pcp-blanco.png" width="134" alt="PCP Shooting">` sobre fondo negro. Configurar Site URL con el origen HTTPS público del frontend sin barra final. Permitir las URLs de retorno del entorno correspondiente en Supabase Auth. Ver [variables oficiales de Supabase](https://supabase.com/docs/guides/auth/auth-email-templates) y [rutas que solicita la aplicación](../PCP-ShootingWeb/src/features/auth/authSupabase.ts).

### E01 · Confirmar registro

En **Confirm signup**, dar la bienvenida y explicar que confirmar activa la cuenta. El alta y el reenvío comparten plantilla. `{{ .Data.nombre }}` es el nombre opcional enviado en el registro. Usar un saludo genérico si falta. `{{ .Email }}` es la dirección registrada y puede omitirse del diseño.

```html
<p>{{ if .Data.nombre }}Hola, {{ .Data.nombre }}.{{ else }}Hola.{{ end }}</p>
<p>Confirma tu correo para activar tu cuenta de PCP Shooting.</p>
<a href="{{ .ConfirmationURL }}">Confirmar mi cuenta</a>
<p>Si no creaste esta cuenta, puedes ignorar este correo.</p>
```

Probar registro y reenvío con confirmación de correo habilitada. El destino esperado es `/login?confirmado=1`.

### E02 · Restablecer contraseña

En **Reset password**, el único marcador obligatorio es `{{ .ConfirmationURL }}`. Se puede mostrar `{{ .Email }}` para identificar la cuenta. Evitar indicar una duración fija del enlace si depende de la configuración.

```html
<p>Recibimos una solicitud para restablecer tu contraseña.</p>
<a href="{{ .ConfirmationURL }}">Restablecer contraseña</a>
<p>Si no lo solicitaste, ignora este correo. No compartas el enlace.</p>
```

Probar desde «Olvidé mi contraseña». El enlace debe abrir `/restablecer` y permitir guardar la contraseña nueva.

### E03 · Confirmar cambio de correo

En **Change email address**, `{{ .Email }}` identifica la dirección original y `{{ .NewEmail }}` la nueva. Reservar `{{ .NewEmail }}` para esta plantilla. Si se exige confirmación en ambas direcciones, usar el mismo diseño con el enlace que Supabase genera para cada envío.

```html
<p>Se solicitó cambiar el correo de tu cuenta de {{ .Email }} a {{ .NewEmail }}.</p>
<a href="{{ .ConfirmationURL }}">Confirmar cambio de correo</a>
<p>Si no reconoces esta solicitud, no la confirmes y revisa la seguridad de tu cuenta.</p>
```

Probar el cambio desde el perfil. Completar las confirmaciones requeridas, comprobar el regreso a `/perfil` y verificar la nueva dirección.

## E04 · Reserva pagada por Resend

El proyecto de la API incorpora `04-reserva-pagada.html` como recurso al compilar. Para publicar un cambio de diseño hay que recompilar y desplegar la API. Los valores dinámicos se codifican en HTML en una sola pasada en [PlantillaReserva.cs](../PCP-Shooting/PCP-Shooting/Domain/Services/PlantillaReserva.cs). El backend genera el HTML y el texto plano y los envía directamente a Resend. No hay un motor que sustituya estos marcadores al subir el archivo.

| Marcador para Thiago | Valor en C# | Ejemplo o regla |
|---|---|---|
| `[[logo]]` | `logo` | URL absoluta de `/logo-pcp-blanco.png` |
| `[[aviso]]` | `aviso` | «Pago confirmado» o «[PRUEBA] Clip Sandbox · Sin cobro real». Siempre visible. |
| `[[folio]]` | `folio` | Ocho caracteres en mayúsculas, por ejemplo `B0510001` |
| `[[paquete]]` | `reserva.NombrePaquete` | Nombre guardado en la reserva, por ejemplo «Básico 30» |
| `[[fecha]]` | `fecha` | 15 de enero de 2027 |
| `[[hora]]` | `hora` | 11:00, en formato de 24 horas. Añadir «hora local del club». |
| `[[participantes]]` | `cantidad` | Total de participantes, por ejemplo 2 |
| `[[enlace]]` | `enlace` | URL privada completa de la reserva. El backend usa el UUID completo, no el folio corto. |

```html
<img src="[[logo]]" width="134" alt="PCP Shooting">
<p><strong>[[aviso]]</strong></p>
<h1>Tu reserva está confirmada</h1>
<p>Folio [[folio]] · [[paquete]]</p>
<p>[[fecha]] · [[hora]] (hora local del club)</p>
<p>Participantes: [[participantes]]</p>
<a href="[[enlace]]">Ver mi reservación</a>
<p>Inicia sesión con la cuenta titular para consultar los detalles.</p>
```

Conservar el prefijo de asunto `[PRUEBA]` en Sandbox, el texto plano y la codificación HTML de los valores dinámicos al integrar. No hay variables para QR, teléfono, dirección del club ni nombre del titular en el contrato actual. Validar con una reserva Sandbox desde la cuenta titular. Ver [contrato de envío](CORREO-RESERVA-PAGADA.md).

## Revisión de los cuatro archivos

- Usar HTML de correo, tablas de presentación, estilos en línea, imágenes HTTPS con texto alternativo y botones hechos con enlaces. Evitar JavaScript, React y fuentes externas obligatorias.
- Revisar en móvil y escritorio, Gmail y Outlook, con imágenes bloqueadas y textos largos. Mantener legibles el motivo del correo y la acción principal.
- Probar con valores ficticios en una copia. Entregar los archivos con sus marcadores intactos. Evitar enlaces fijos a localhost, previews o cuentas reales.
