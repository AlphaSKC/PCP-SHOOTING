# PCP Shooting · continuidad desde casa y primer entregable

**Corte: 15 de diciembre de 2026. Rama revisada: `dev`.** Guía preparada para continuar desde otra computadora sin depender del historial del chat de la oficina. Leerla junto al [roadmap](ROADMAP.md) y contrastar siempre con el código/commits posteriores a esta fecha.

**Estado real:** la base del sitio y los últimos módulos de backend están desarrollados, pero el proyecto completo todavía tiene desarrollo pendiente, integración frontend, configuración y validación. No afirmar que solo falta frontend ni que todo depende del cliente. Hay filas históricas en el roadmap que siguen describiendo etapas anteriores; no usarlas para rehacer funcionalidades terminadas.

## 1. Cómo interpretar las definiciones

- **Confirmado por cliente:** respuestas/documentos recibidos, registrados en [definiciones](DEFINICIONES-CLIENTE-2026-11-27.md).
- **Autorizado por Kevin para V1:** propuestas del equipo que Kevin pidió implementar sin seguir esperando respuestas; principalmente [CARTAQ](CARTAQ-V1.md), [eventos](EVENTOS-V1.md) y [base de responsivas](RESPONSIVAS-BASE.md).
- **Propuesta siguiente:** decisiones recomendadas en esta guía para terminar el entregable. No presentarlas como código existente, respuestas del cliente ni autorización para ampliar silenciosamente el alcance.
- **Dependencia real:** texto oficial, servicios/credenciales, datos comerciales o integración que no se obtienen inventando valores.

## 2. Qué ya está en el repositorio

No volver a implementar estos bloques de cero. Las comprobaciones de publicación del roadmap son históricas; estar en Git o tener migración aplicada no demuestra que la última API esté desplegada.

| Área | Backend disponible al corte |
| --- | --- |
| Autenticación | Supabase Auth/JWKS, perfiles y permisos; Cliente, Recepción, Administrador y Barra. Login/registro/recuperación ya comprobados por el equipo. |
| Tienda | Catálogo/gestión, categorías/subcategorías/marcas, imágenes/galerías, Markdown, tallas S/M/L/XL, opciones, importación masiva y fecha de alta. [Índice de contratos](README.md). |
| Inventario/pedidos | Movimientos, mínimos, existencias, pedidos, pago, recogida e historial. Recogida local. |
| Reservas | Disponibilidad, líneas/bloqueos, apartado temporal, web/mostrador, beneficiarios, cantidades de paquetes, consultas y reportes. |
| Clip | Checkout, 3DS, consultas verificadas, webhook persistente y conciliación para reservas, tienda, CARTAQ y eventos. Mercado Pago se conserva como desarrollo anterior, pero **Clip es el proveedor elegido**. |
| Fidelidad | Matrícula aleatoria de nueve dígitos, menores del tutor, sellos por paquetes pagados, premios y canje que crea reserva gratuita con línea/horario. [Sellos](SELLOS-PAQUETES.md), [premios](PREMIOS-PAQUETES.md). |
| Alimentos | Carta, órdenes propias, estados de preparación/entrega, cobro local registrado por personal, apartados de stock, no recogidos con merma/reintegro, Barra y reportes. No confundir el false por defecto con el estado efectivo de Azure. |
| CARTAQ V1 | Contratación, revisión presencial previa al pago, Clip, activación, renovación anticipada/vencida, regularización de inscripción anterior y tarifa opcional de recarga. |
| Eventos V1 | Condiciones/cupo/grupo/edades configurables, apartado e inscripción pagada, QR de presencia y cancelación/reprogramación/traslado administrativos. |
| Responsivas | Versiones, firma por adulto/tutor, revisión, privacidad, historial, descarga imprimible y control de llegada. **Texto oficial pendiente; demo no habilita admisión.** |
| Contenido | Blog, galería, portadas/marcas, textos, avisos públicos y formulario/bandeja de contacto. Plantillas de WhatsApp y enlaces manuales; no envío automático. |
| Solicitudes recientes de Thiago | `premiosHabilitados`/`canjesHabilitados` en fidelidad y `correoCliente` en reservas administrativas para Administrador/Recepción. |

### Commits de referencia anteriores a esta guía

| Commit | Entrega |
| --- | --- |
| `3a4f912` | Banderas de fidelidad y correo en reservas. |
| `476600e` | CARTAQ V1. |
| `7bee22c` | Eventos V1. |
| `661368e` | Base de responsivas; HEAD revisado al preparar esta guía. |

Esta guía necesita su propio commit/push para estar disponible desde casa. No se verificó la sincronización con `origin/dev` ni el despliegue en esta revisión documental.

## 3. Reglas transversales que se deben conservar

### Reservas y cuentas

- Cuenta obligatoria, incluso en mostrador; el personal puede asistir al cliente. Menores como personas beneficiarias vinculadas al tutor, sin inventar una cuenta Auth para cada menor.
- Matrículas aleatorias de nueve dígitos, no secuenciales.
- Paquetes por persona/unidades; una misma persona puede comprar varias unidades. Mantener la asignación de beneficiarios antes de abrir el pago.
- Fecha, hora y línea elegidas con disponibilidad real. Duración/margen configurables; referencia acordada de 10 minutos de actividad + 5 de salida, turnos cada 15 minutos.
- Apartado de pago de reservas: 10 minutos configurables. **No confundir esos minutos de pago con duración de actividad ni con el plazo independiente de eventos.**
- Pago completo. No cancelar ni reembolsar una reserva pagada. Ausencia conserva cobro y evita consumo de inventario de la actividad.
- Pago pendiente/ambiguo conserva la protección de capacidad mientras se verifica; cerrar el navegador no demuestra que no exista un cobro.

### Pagos

- Clip seleccionado; no continuar Mercado Pago como proveedor principal ni eliminar su implementación incidentalmente.
- Card Token en frontend; Secret Key y Basic únicamente en backend. No guardar tarjetas ni secretos en Git.
- La aprobación la acredita el backend mediante consulta autenticada a Clip y comprobación de importe, MXN, referencia, ID y comercio. Iframe/webhook/retorno no acreditan por sí solos.
- UUID estable y mismo contenido al reintentar. Un timeout no autoriza repetir un cargo.
- Sandbox y Production explícitos/coherentes. El nombre Production de Vercel no implica pagos reales. No cambiar entornos/credenciales para publicar código sin una decisión expresa.

### Fidelidad

- Crédito personal por paquetes pagados asignados al beneficiario; no por número de acompañantes ni solo por visitar.
- Cada sello vence a los seis meses desde su obtención. No confundir con vigencia de un premio.
- Diez sellos vigentes generan un premio del paquete básico 30; consume los sellos correspondientes y conserva sobrantes.
- Canje genera reserva gratuita con línea/horario; cliente/tutor o recepción pueden gestionarlo. Sin otro cargo ni sello por el premio.
- No hay acreditación retroactiva de pagos anteriores al lanzamiento; no inventar caducidad automática de premios ni cambiar el paquete histórico de un premio ganado.
- UUID del paquete, lanzamiento y banderas se configuran según [guía de premios](PREMIOS-PAQUETES.md). Revisar valores efectivos, no asumir activación por código publicado.

### Alimentos y playeras

- **Preparar sin pago previo y cobrar al entregar** en el flujo local. La propuesta intermedia de preparar solo después de pagar fue corregida por Kevin.
- Apartar unidades durante preparación; descontar físicamente una sola vez al entregar.
- No recogidos: Barra decide por partida/cantidad entre merma y reintegración a disponibles, sin entrada física duplicada ni reembolso automático.
- Barra limitada a cocina/estados/entrega/no recogidos; no otorgar cobro ni gestión general por inferencia.
- Playeras S–XL; modelos/colores como productos independientes, stock por talla cuando corresponda.

### CARTAQ V1 — autorizado por Kevin

- Inscripción única $3,000 MXN + anualidad $9,000: primera contratación $12,000; renovación ordinaria $9,000.
- Personal: membresía del menor no activa al tutor, hermanos o invitados.
- Revisión presencial por personal **antes de iniciar el pago**. Pago verificado activa vigencia; antes de ello no dar beneficios.
- Alta y renovación vencida desde el día local del pago; anticipada desde el vencimiento anterior. Fin exclusivo y año calendario.
- Administrador regulariza si la inscripción anterior ya se cubrió, conservando la vigencia original y la auditoría; no fabricar pagos de tienda ni cobrar otra inscripción por suposición.
- Recarga al 50% de la tarifa base/unidad que configure Administrador, inicialmente vacías. **Ese 50% es de recarga de aire, no descuento general de paquetes o anualidad.**
- Invitados con paquetes ordinarios, sin extender beneficios ni aplicar los $250 ambiguos.
- Sin recurrencia automática ni cobro de recargas en línea en V1. [Contrato completo](CARTAQ-V1.md).

### Eventos V1 — autorizado por Kevin

- Administrador configura precio positivo/cupo por persona, edad mínima, aceptación de menores, límite de grupo, apartado de 1–9 minutos y líneas ocupadas. Cinco minutos en ejemplos, no plazo atribuido al cliente.
- Evento previo sigue informativo hasta configurar y abrir ventas. Adultos por matrícula; menores solo del tutor comprador.
- Cupones/plazas de un pago pendiente conservados hasta resolverlo. Cerrar nuevas ventas permite pagar los apartados previos vigentes.
- Cancelación/reprogramación por Administrador antes del inicio y sin pagos ambiguos. Traslado de pagados de cancelados a destino compatible de igual precio/cupo, con motivo e historial; sin reembolso/saldo/diferencias automáticas.
- Reprogramar mueve bloqueos y revalida edades. QR registra presencia por participante, no admisión de tiro, consumibles o fidelidad. [Contrato completo](EVENTOS-V1.md).

### Responsivas — base implementada

- Texto versionado/inmutable, aceptación y firma dibujada por adulto/tutor en cada reserva; revisión de Administrador/Recepción.
- Firma vinculada a versión/datos exactos; organizador ve progreso, no firmas ajenas. Consulta/descarga privadas.
- Demo nunca habilita llegada. Cambiar un expediente demo al oficial exige operación administrativa y nuevas firmas/revisiones; conserva evidencias previas.
- No borrar automáticamente ni inventar conservación. **Texto oficial aprobado y retención siguen pendientes del cliente.**
- Descarga actual HTML imprimible, guardable como PDF desde navegador; no PDF binario generado por servidor. [Contrato completo](RESPONSIVAS-BASE.md).

## 4. Trabajo pendiente de desarrollo — proyecto completo

Los siguientes IDs **B01–B07 son nuevos de esta guía**, no reemplazan ni renumeran R/F/OQ. Son una propuesta de orden de continuación, no funcionalidades ya hechas. Revisar alcance con Kevin antes de implementar el bloque elegido; no pedir otra vez definiciones que ya autorizó.

| ID | Pendiente real | Propuesta para primera entrega / límites |
| --- | --- | --- |
| **B01** | Aplicar automáticamente tarifa CARTAQ a paquetes/reservas por beneficiario. Hoy `PrecioSocioInformativo` no determina el total. | Usar `PrecioSocioCartaq` del paquete para socio con vigencia aplicable; si no hay tarifa, conservar general. Precisar como regla de V1 evaluar vigencia para fecha de actividad. Grupos mixtos requieren cálculo por participante/unidades; nunca aplicar 50% de aire a tiradas. |
| **B02** | Registro de equipo propio CARTAQ y revisión por visita. | Registro básico ligado al beneficiario y comprobación manual de Recepción de correspondencia/equipo y condición de menos de 140 julios indicada por cliente. Proponer campos mínimos/identificador y evidencia de operador/fecha; no venta, medición automática ni habilitación por un dato declarado sin revisión. |
| **B03** | Solicitud de factura. No hay módulo/API de solicitudes. | Captura de datos fiscales, vínculo a operación pagada, bandeja y seguimiento administrativo; el club emite por fuera. Propuesta de campos a validar: RFC, razón social, CP/régimen/uso fiscal y correo. No implementar emisión CFDI/PAC ni inventar requerimientos fiscales como reglas confirmadas. |
| **B04** | Unificación de reportes/historiales CARTAQ nuevos y anteriores; ampliación comercial de eventos. | Distinguir origen, beneficiario, entorno y pago. No presentar un pago CARTAQ como pago de tienda ni duplicar ingresos. Eventos ya tiene indicadores/listado; un CSV comercial adicional puede posponerse si se acuerda. |
| **B05** | Avisos automáticos por correo/WhatsApp. Guardar plantillas/contacto no envía mensajes. | V1 puede usar WhatsApp manual existente. Se puede preparar envío de correo/reintentos sin credenciales, pero envío real depende de proveedor/remitente/configuración. WhatsApp automático requiere su integración; no asumir que el número de contacto la habilita. |
| **B06** | Ampliaciones de alimentos: cobro en línea propio, faltantes después de aceptar, horarios/subcategorías operativas. | Propuesta: conservar cobro al entregar para V1; resolver faltantes por revisión del personal y mantener sustituciones/diferencias de importe fuera de esa versión. No rehacer apartados, merma/reintegro, Barra o reportes ya terminados. Concretar horario si se exige restricción; no anunciar soporte que no existe. |
| **B07 / F06** | Abandonar apartado antes del pago, distinto de cancelar reserva. OQ-01 espera aclaración de Thiago. | Puede quedar vencimiento automático en V1. Si se desarrolla liberación anticipada: solo antes de checkout, sin intento/pago pendiente o ambiguo. Pagada se conserva. Aclarar pantallas/estados del botón; no inventar cancelación/reembolso. |

### Advertencias de implementación para B01

No basta con cambiar un precio en la respuesta pública. `ReservaWeb` mantiene hoy precio global y varios cálculos suponen tarifa uniforme. Revisar al menos:

- `Domain/Services/ReservasWebService.cs`: creación web/mostrador y snapshots.
- `Domain/Services/BeneficiariosReservaService.cs` y cantidades por participante.
- `PCP-Shooting/PCP-Shooting/Domain/Services/UnidadesReserva.cs` y comprobaciones de cotización/versiones.
- `Domain/Services/ClipCheckoutService.cs` y confirmación de importes.
- `Domain/Services/SellosPaquetesService.cs`: acredita unidades, no dividir un total mixto por tarifa general.
- Consultas/reportes, canjes gratuitos, menores y aislamiento de membresía Sandbox/Production.

El contrato nuevo debe conservar precios acordados, impedir cargos con cotización vieja y no recalcular pagos ya confirmados. El diseño de tarifa mixta todavía es desarrollo pendiente, no algo implementado al crear CARTAQ V1.

## 5. Qué falta para entregar, aunque ya haya código

| Frente | Trabajo / responsable |
| --- | --- |
| Publicación | Kevin/equipo publica API y frontend con los commits correctos. Comprobar Azure/Vercel; no asumir que `dev`, `main` y los despliegues coinciden. |
| Integración frontend | Thiago conecta CARTAQ V1, operación/inscripción de eventos y responsivas; revisar también banderas de fidelidad y correo en reservas. Usar [contratos frontend](FRONTEND-CONTRATOS.md). |
| Datos de prueba | Configurar paquetes/stock/líneas, paquete de premio, precios/condiciones de eventos y documentos demo explícitos; sin inventar catálogo comercial definitivo. |
| Prueba de punta a punta | Reservar/pagar, tienda/pagar/recoger, alimentos/preparar/cobrar/entregar/no recogido, sellos/premio/canje, CARTAQ/revisar/pagar/activar, evento/pagar/QR/cambios y responsivas/firmar/revisar/bloqueo demo. |
| Pagos reales | Revisar habilitación de cuenta Clip, credenciales, comercio y configuración efectiva antes del lanzamiento comercial. Una prueba Sandbox no demuestra cobro real. |
| Contenido comercial | Fotografías/textos/precios/contactos/tarifas/condiciones definitivos para publicación del cliente. Se puede revisar una V1 con datos de prueba claramente identificados. |

### Dependencias del cliente que siguen siendo reales

1. **Responsiva oficial aprobada y conservación.** Se puede demostrar el mecanismo con demo; no admitir clientes reales mediante texto inventado.
2. **Cuenta/operación real de pagos**, si siguen faltando habilitaciones o accesos. Verificar estado al retomar; no asumir que siguen pendientes ni que quedaron resueltos por tener claves Sandbox.
3. **Datos comerciales definitivos y cambios a las reglas propuestas.** Precios CARTAQ ya recibidos: no volver a pedirlos. Tarifa de recarga y condiciones de cada evento son configurables, no bloquean construir el mecanismo.
4. **Servicios externos de mensajería**, solo si se incluye envío automático. Conservar alternativa manual para revisión inicial.

## 6. Alcance propuesto y lo que no debe colarse en V1

**Ya autorizado/implementado:** CARTAQ, eventos y base de responsivas con los límites de sus contratos. **Recomendado para continuar:** B01 → B02 → B03 → B04. B05/B06/B07 requieren elegir el alcance concreto; se pueden mantener alternativas manuales/actuales para una primera revisión.

No prometer como entregado: emisión CFDI automática, débito recurrente CARTAQ, recargas vendidas en línea, almacenamiento de documentos sensibles de ingreso, diferencias/saldos/reembolsos de eventos, PDF binario de responsiva, envíos automáticos sin proveedor ni integración o excepciones comerciales aún no implementadas.

Esto **no equivale a que el cliente haya aprobado excluir todo lo anterior del contrato comercial**. Es el recorte técnico propuesto para la revisión V1; si una función es obligatoria para aceptación, debe volver al plan de desarrollo con su definición explícita.

## 7. Retomar desde la computadora de casa

### Antes de salir de la oficina

Hacer commit y push de esta guía, del índice y del roadmap. Un archivo que se queda solo en el disco de la oficina no aparecerá al clonar en casa. Kevin lleva los commits/push/merge; no se hizo push automáticamente al preparar este documento.

### Clonar o actualizar

Desde una carpeta de trabajo propia:

```powershell
git clone https://github.com/AlphaSKC/PCP-SHOOTING.git
cd PCP-SHOOTING
git switch dev
git pull --ff-only origin dev
git status --short
git log -6 --oneline
```

Si ya existe el clon, comprobar cambios locales antes de actualizar; no usar reset/clean para descartarlos. Continuar en `dev`, salvo instrucción posterior. La rama temporal `feature/clip-sandbox` no es necesaria para este trabajo.

### Herramientas y secretos

- Instalar SDK .NET 10 compatible con `global.json`; comprobar `dotnet --info`. Node/npm compatibles con el frontend y sus dependencias.
- Restaurar herramientas con `dotnet tool restore`; EF fijado en `.config/dotnet-tools.json`.
- **User Secrets son locales a cada computadora:** no viajan con Git. Proyecto API: `PCP-Shooting/PCP-Shooting/PCP-Shooting.csproj`, UserSecretsId `PCP-Shooting-Postgres`.
- Recuperar la conexión PostgreSQL y credenciales privadas por un medio privado; no pegarlas en Markdown, `appsettings` versionados ni `.env` de frontend. Usar un archivo local de frontend a partir de `.env.example`.
- Los PDFs originales de Downloads y rutas temporales de la oficina no se clonan; las definiciones recibidas están registradas en los MD. Si un futuro trabajo requiere el archivo original, recuperarlo aparte.
- Cualquier SDK/helper instalado en AppData de la oficina no es parte del proyecto ni reemplaza instalar las herramientas en casa. No agregar `.tools`/binarios al seguimiento para trasladarlas.

Todos los comandos siguientes parten de la raíz del repo:

```powershell
dotnet tool restore
dotnet restore PCP-Shooting/PCP-Shooting.slnx
dotnet user-secrets set "ConnectionStrings:Postgres" "<CADENA_PRIVADA>" --project PCP-Shooting/PCP-Shooting
dotnet run --project PCP-Shooting/PCP-Shooting --launch-profile http
```

API HTTP local según launchSettings: `http://localhost:5026`; HTTPS: `https://localhost:7100`. Conservar también la configuración Supabase/Storage/Clip que necesite el escenario. No sobrescribir una configuración funcional con placeholders.

Frontend, solo si se necesita comprobar/integrar (Thiago lo desarrolla):

```powershell
cd PCP-ShootingWeb
if (-not (Test-Path .env.local)) { Copy-Item .env.example .env.local }
npm ci
npm run dev
```

Copiar `.env.example` solo si aún no existe `.env.local`. En modo real de integración usar `VITE_DATA_SOURCE=api`; demo no comprueba backend. `VITE_API_URL` puede apuntar a API local o desplegada; no mezclar rutas/configuraciones creyendo que las dos usan el último código.

### Referencias de configuración

| Dónde | Qué recuperar/verificar |
| --- | --- |
| Backend local/Azure | `ConnectionStrings:Postgres`, Supabase URL/configuración de Storage, CORS y credenciales/entorno Clip. |
| Backend Clip | Sección completa `Clip` **o** `ClipSandbox`. Si existe `Clip`, prevalece completa; no mezclar claves entre ambas. Webhook/conciliación según [guía](CLIP-WEBHOOK.md). |
| Frontend | `VITE_SUPABASE_URL`, `VITE_SUPABASE_PUBLISHABLE_KEY`, `VITE_DATA_SOURCE`, `VITE_API_URL`, flags/entorno y **solo** clave pública de Clip. |
| Módulos | `Cartaq__Habilitada`, `Alimentos__OrdenesHabilitadas` y banderas de fidelidad/premios existentes. Eventos se abre por configuración de cada evento; responsivas requieren documento oficial, sin bypass. |

Sitio de pruebas conocido: `https://pcp-shooting.vercel.app`. API conocida: `https://pcpshootingapi-b6hdcuembxbnbxa7.mexicocentral-01.azurewebsites.net`. Supabase: `https://itucrxtwphlecugsbauf.supabase.co`. Estas URL no prueban que esté desplegado el último commit ni contienen claves para operar.

## 8. Migraciones y comprobaciones

Migraciones recientes **ya aplicadas en Supabase según ejecución del 15 dic**:

- `20261211165018_ContratacionPagosCartaq`.
- `20261215153039_ActivacionPresencialCartaq`.
- `20261215160018_InscripcionesEventosV1`.
- `20261215213047_BaseResponsivasReservas`.

No borrar, recrear ni editar estas migraciones aplicadas al retomar. Revisar historial y modelo antes de generar otra; una instalación contra base nueva necesitará aplicar la cadena correspondiente. No rehacer la base compartida para preparar la máquina de casa.

Última evidencia del desarrollo: **765 pruebas generales aprobadas y 97 PostgreSQL opt-in omitidas**; suite específica de responsivas **10 aprobadas, incluida una PostgreSQL aislada**. Las cifras se solapan: no sumarlas como casos únicos. Modelo EF sincronizado y revisión de código sin hallazgos importantes. No se volvieron a ejecutar pruebas al escribir esta guía documental.

**Concurrencia omitida por instrucción expresa de Kevin.** Mantenerla fuera de la ejecución salvo que él cambie esa instrucción. Prueba general usada desde raíz, con `StorageCheck` para no bloquear una API local Debug:

```powershell
dotnet test PCP-Shooting/PCP-Shooting.Tests --configuration StorageCheck --filter "FullyQualifiedName!~Concurrencia&FullyQualifiedName!~Consistencia&FullyQualifiedName!~Simultaneo&FullyQualifiedName!~Concurrente&FullyQualifiedName!~Compiten&FullyQualifiedName!~GrupoDeLineasSeAparta&FullyQualifiedName!~HistorialMantieneUnCorte"
```

No habilitar `PCP_RUN_POSTGRES_TESTS=1` sin recuperar la conexión y comprobar el uso de esquemas aislados del fixture. Usar solo pruebas apropiadas al cambio, no repetir la suite completa por una edición de MD. Existe advertencia NuGet previa `NU1903` sobre Microsoft.Bcl.Cryptography 10.0.2; no se resolvió incidentalmente durante estos módulos. Revisarla como mantenimiento identificado, sin afirmar que la ausencia de fallos de pruebas elimina ese aviso.

## 9. Mensaje listo para el nuevo chat

```text
Estamos continuando PCP Shooting desde otra computadora. Lee primero docs/CONTINUIDAD-V1.md, después docs/ROADMAP.md y los contratos actuales enlazados. Revisa git status, rama y commits posteriores al corte del 15 dic; contrasta los pendientes con el código, porque hay entradas históricas en el roadmap.

Trabajamos backend ASP.NET Core/.NET 10 con EF Core y Supabase PostgreSQL; Thiago integra React/TypeScript. No rehagas CARTAQ V1, Eventos V1 ni la base de responsivas: ya están implementados. Texto oficial de responsiva y conservación siguen pendientes del cliente; demos no habilitan llegada. Clip es el proveedor elegido; no cambies credenciales, entornos ni hagas cargos reales.

Confirma el estado actual y retoma el plan de backend completo por B01 (tarifa CARTAQ por beneficiario), con el alcance propuesto en la guía. Antes de modificarlo, comprueba reglas y cálculos compartidos de reservas, cantidades, pagos y sellos. Conserva trazabilidad y no cambies pagos ya confirmados. Las pruebas de concurrencia se omiten por mi instrucción. Cada entrega debe actualizar roadmap/contratos y devolver un mensaje de commit en inglés que empiece con FT:. No hagas commit, push, merge ni despliegue automáticamente.
```

## 10. Mantener esta guía útil

Al terminar B01 u otro bloque: actualizar estado, decisiones confirmadas/propuestas, contratos, migraciones, verificación e integración pendiente tanto aquí como en el roadmap. Si cambia el alcance de V1, escribirlo explícitamente; no convertir una recomendación en un acuerdo del cliente ni marcar todo el proyecto terminado por cerrar un módulo.
