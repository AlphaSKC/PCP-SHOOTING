# Ampliaciones para frontend

## F44 · Pago de alimentos antes de preparar

[Contrato y ejemplo](ORDENES-ALIMENTOS.md). Thiago debe comprobar `habilitadas` y `pagoEnLinea`, abrir `/alimentos/pedido/:id` con `ClipCheckout` para `ordenes-alimentos`, habilitar esa página en `checkoutDocumentAllowsClip` y la CSP de Clip en `vercel.json`. Enviar `versionOrden` e `importeEsperado`. Usar GET de checkout al volver de 3DS y refrescar la orden. No ofrecer otro pago ante dudas. Separar PendientePago y Vencida de cocina, cobrar en mostrador con Tarjeta antes de preparar y conservar el flujo anterior para órdenes sin plazo. Validar con Clip Sandbox antes de habilitar ventas.

## K7 y K3 · 28 dic

- [K7](BENEFICIARIOS-RESERVA.md) — Usar una línea por persona, con `cantidadPaquetes` para más unidades. Para validar en el POST, enviar `numeroCliente` o `clientePersonaId` para todos. Si se omiten, se valida al asignar por PUT. Duplicados devuelven 400.
- [K3](CARTAQ-V1.md) — Quitar Configuración → CARTAQ → Recargas, llamadas GET/PUT de recargas y mapeo de `porcentajePagoRecarga`. El plan ya omite el campo. PUT administrativo devuelve 410.

## F42 y F43 · Ingresos y blog

- Inicio (Todo, Este mes y Hoy) puede reemplazar el cálculo provisional por [GET /api/reportes/ingresos](REPORTES.md) con los límites del periodo. Mostrar producción y separar Sandbox y sin clasificar. No volver a sumar los reportes individuales.
- [Reservas](REPORTES-RESERVAS.md) admite `fecha=Actividad` o `fecha=Pago`. En Pago mostrar `importeExtrasClub` separado de `importeConfirmado`.
- [Blog](BLOG.md) ya acepta `categoriaId`. Tras aplicar F43 comprobar alta, selección, edición y filtros públicos con una categoría personalizada. Usar `categoriaNombre` y `categoriaSlug`.

## F40 y F41 · Reglamento y responsivas

- [F40](RESERVAS-WEB.md) exige `aceptaReglamento: true` al crear reservas web y de mostrador. Web y mostrador ya envían la casilla. Verificar que el enlace coincida con `Reservas__UrlReglamento` y comprobar en el detalle administrativo `reglamentoAceptadoPorId`, `reglamentoAceptadoEnUtc` y `reglamentoUrl`. Mostrar «Sin registro» cuando sean null.
- [F41](RESPONSIVAS-BASE.md) devuelve `adultosRequierenResponsiva` en el GET activo. Para `NoRequiere` ocultar acciones de firma y revisión. Probar reservas de adultos, menores y grupos mixtos. El tutor firma por el menor y solo personal autorizado revisa.

## E01–E04 · Correos

[Guía para Thiago](PLANTILLAS-CORREO.md) con archivos, asuntos, variables, botones y pruebas de aceptación. E01–E03 usan la sintaxis de Supabase. E04 ya está integrada en el backend local. Probar el enlace con la sesión del titular tras publicar. Las rutas de retorno de E01–E03 se conservan.

## F39 · Carta de alimentos

[Gestión y carta pública](ALIMENTOS.md) incluyen `seccion`, `ordenCarta` y `soloMayores`. Mostrar el motivo del 409 de [pedidos](ORDENES-ALIMENTOS.md) cuando falte la fecha de nacimiento o no se cumpla la edad mínima. En mostrador, indicar al personal que compruebe la identificación.

## B07 · Liberar apartado

Usar POST `/api/apartados/{id}/liberar` o POST `/api/reservas/{id}/liberar` antes de iniciar el checkout. La respuesta e historial permiten identificar una liberación por `liberadoEnUtc`. [Contrato](LIBERACION-APARTADOS.md).

## B06 · Faltantes de alimentos

Mostrar `tieneFaltantesAbiertos` en la ficha operativa. Barra puede reportar una partida. Recepción o Administración puede confirmar la reposición o cerrar una orden sin cobrar. El mapeo de estados y el reporte deben incorporar `CerradaPorFaltante`. [Rutas, permisos y distribución de unidades](FALTANTES-ALIMENTOS.md)

## B05 · Correo de reserva pagada

El backend prepara el correo tras confirmar el pago real. Usa el campo `notifyEmail` de configuración y el enlace existente `/reservar/confirmacion/{id}`. El frontend muestra la confirmación de pago según la API de reservas. La entrega del correo se comprueba por separado en el proveedor. [Contrato y configuración](CORREO-RESERVA-PAGADA.md).

## B04 · Historial y reportes CARTAQ

El perfil puede usar `GET /api/cartaq/historial` para consultar toda la actividad CARTAQ de la cuenta en un historial paginado. Administrador puede consultar o exportar `GET /api/reportes/cartaq`. Mostrar el origen de cada fila y los totales V1 de Production y Sandbox por separado. Los importes históricos referencian pagos de tienda. [Campos, filtros y reglas](REPORTES-CARTAQ.md).

## B02 · Revisión de equipo propio en llegada

El detalle administrativo de reserva incluye `participanteId`. Recepción usa ese identificador para declarar y revisar por visita el equipo registrado del beneficiario. Después de cada operación, recargar la ficha de llegada para leer `equipoPropioCompleto` y la nueva versión. [Rutas, campos y reglas](EQUIPO-PROPIO-CARTAQ.md).

## B01 · Tarifa CARTAQ por beneficiario

Al confirmar beneficiarios, usar `total` y `version` devueltos por el PUT. Cada elemento de `asignaciones` trae `precioUnitario`, `subtotal` y `aplicaTarifaCartaq`. Los detalles web y administrativo devuelven el mismo desglose en `participantes`, junto con `total` y `versionBeneficiarios`. Mostrar el total guardado y bloquear el inicio de checkout hasta que el comprador confirme el importe actualizado. Enviar `importeEsperado` y `versionReserva` al checkout de Clip. Ante un 409 de cotización, recargar el detalle antes de intentar pagar. [Contrato de cantidades, cotización y compatibilidad](UNIDADES-PAQUETES.md#tarifa-cartaq-por-beneficiario).

## F38 · Responsivas por participante

[Contrato y ejemplo de firma](RESPONSIVAS-BASE.md). Thiago debe enviar `aplicaA` y `lugar` al crear la versión. La plantilla del PDF corresponde únicamente a `Menores`. Configurar cada tipo por separado, leer `participantes[].documento` y construir `datos` con `camposRequeridos`. Mostrar los datos privados en el detalle de revisión. No habilitar llegada si falta una carta oficial o su revisión.

## R06.3 · base de responsivas · 15 dic 2026

[Contrato y ejemplos](RESPONSIVAS-BASE.md): versiones inmutables, documento activo, firma por adulto/tutor desde su cuenta, revisión de Administrador/Recepción, progreso e historial/descarga privados. Canvas 600×200; aceptación y trazos, sin PNG/SVG arbitrario. Descarga HTML imprimible/guardable como PDF en navegador. Primera firma fija texto; demo→oficial exige operación administrativa y firmas/revisiones nuevas. Demo nunca habilita llegada. R06 verifica evidencia real, sin parámetro para omitirla. El cliente eximió a adultos y falta definir la conservación; sin texto sembrado ni admisión habilitada. Publicar API e integrar pantallas por Thiago; frontend sin cambios en esta entrega.

## Eventos V1 · inscripciones y pagos · 15 dic 2026

Backend implementado, pendiente publicación/integración por Thiago. [Contrato completo](EVENTOS-V1.md): configurar operación por evento → consultar cupo/condiciones → apartar grupo por matrículas y confirmar importe/versión → checkout Clip con `versionInscripcion` → pases QR por participante. Recepción/Administrador registra presencia, distinta de admisión de tiro R06.3. Administrador cancela/reprograma o traslada pagados a evento equivalente con versiones, motivo e idempotencia; nunca reembolso automático. Ocultar ingresos/datos de terceros: las rutas públicas y de comprador ya están separadas de las administrativas. Sin variables nuevas; eventos anteriores siguen informativos hasta configurar y abrir ventas.

## CARTAQ V1 · revisión y activación · 15 dic 2026

Kevin autorizó las reglas propuestas de primera versión. [Contrato vigente](CARTAQ-V1.md): crear contrato → revisión presencial por personal → usar nueva `version` en checkout → pago verificado → `Activada`. Se admite renovación vencida desde el nuevo pago; admin regulariza inscripción/vigencia anterior. Rutas nuevas de revisión, regularización, vigencia por beneficiario descritas en la guía. Sandbox/Production soportados sin cambiar variables reales. No presentar activación futura como vigencia actual ni membresía del menor como membresía del tutor. Pendientes publicación e integración por Thiago; sin frontend nuevo en este bloque.

## Solicitudes de Thiago · fidelidad y correo en reservas · 15 dic 2026

Backend implementado, pendiente publicar y validar con frontend:

- Las consultas `GET /api/fidelidad/paquetes/yo`, `/api/fidelidad/paquetes/menores/{id}` y `/api/administracion/fidelidad/paquetes/clientes/{id}` agregan `premiosHabilitados` y `canjesHabilitados`. Booleanos efectivos (`ModoPaquetes` y bandera específica); al pausar solo acreditaciones siguen disponibles premios/canjes si sus propias banderas continúan activas. [Detalle](SELLOS-PAQUETES.md#contrato-api-para-thiago).
- `GET /api/reservas/administracion` (cada elemento) y `GET /api/reservas/administracion/{id}` agregan `correoCliente`, string o `null`. Correo actual del titular de la reserva en Supabase Auth, no del empleado ni de cada participante. Disponible para Administrador y Recepción; no se amplía el acceso al historial administrativo de usuarios. Cuenta inexistente/eliminada o sin correo devuelve `null`. La lista consulta solo los titulares de la página, en un lote; el detalle inexistente conserva 404 sin consultar Auth.

Sin migraciones, nuevas variables ni cambios de frontend en esta entrega. Mantener los campos anteriores; mostrar «Sin correo registrado» para `null` y retirar el respaldo administrativo de correos cuando se publique la API.

## CARTAQ · contratación y pago · 11 dic 2026

Backend preparado; [rutas, ejemplos, estados y configuración](CARTAQ-CONTRATACION.md). Plan anual $9,000 más inscripción única $3,000 en el alta. Cotizar beneficiario, crear contratación y reutilizar checkout Clip con `versionCartaq`; Recepción puede preparar, titular/tutor paga. Solo Sandbox. Cobro aplicado no equivale a socio activo: mostrar `PagadaPendienteActivacion` y periodo propuesto; mantener membresía vigente existente como fuente de beneficios. `Cartaq__Habilitada` solo en API, sin variables nuevas de Vercel. Integración de frontend pendiente de Thiago; documentación/activación y renovación vencida en OQ-02.

## Clip · Webhook de pagos · 10 dic 2026

Backend implementado en `dev`: recepción persistente de notificaciones del checkout transparente y verificación asíncrona del pago desde servidor. [Contrato/configuración/prueba de entrega](CLIP-WEBHOOK.md). Sin cambios de frontend o variables de Vercel: conservar la consulta automática como respaldo. Nunca acreditar por el body de un webhook. Activación de WebhookEnabled/WebhookUrl en la sección efectiva de Clip, después de publicar API; intentos anteriores siguen con polling. No automatiza reembolsos o contracargos posteriores.

## F33 · Fecha de alta de productos · 10 dic 2026

`creadoEnUtc` agregado al catálogo público, ficha por SKU y gestión administrativa. Fecha UTC de creación, inmutable al editar/importar; `null` en históricos sin evidencia de alta. [Contrato para «Novedades»](PRODUCTOS-FECHA-ALTA.md). Sin variables nuevas ni cambios de orden/paginación. Thiago integra el campo; frontend sin cambios en este bloque.

## F32.3.5 · Premios y canje con reserva gratuita · 10 dic 2026

Backend implementado en `dev`. [Contrato completo para integrar](PREMIOS-PAQUETES.md): diez sellos vigentes generan premio personal, consumiendo los más antiguos y conservando sobrantes. Listas de premios propias/de menores/administrativas y POST de canje propio/tutor o asistido por Recepción/Administrador. El canje crea una reserva gratuita individual con línea/horario; devuelve `{ premioId, reserva }`, `total=0`, `estado="Pagada"`, `esCanjePremio=true`, sin cargo de proveedor ni sello nuevo. Reintentar conserva `idOperacion` y body. No crear apartado de pago previamente; disponibilidad y canje se validan de forma atómica.

Sin frontend nuevo en este bloque; programa de sellos existente conectado por Thiago. Premios/canjes nuevos apagados por defecto. Falta confirmar el UUID del básico 30 y la vigencia de premios antes de activar comercialmente. No existe vencimiento automático inventado; R06.3 sigue bloqueando la admisión real por responsivas.

## F32.3.4 · Sellos por paquetes pagados · 9 dic 2026

Backend implementado en `dev`, programa apagado por defecto. Consultas propias, de menores del tutor y administrativas, saldo/historial de lotes con vencimiento individual de seis meses. Clip/Mercado Pago acreditan al beneficiario por unidad de reserva, sin repeticiones. [Endpoints, configuración y alcance](SELLOS-PAQUETES.md).

Thiago debe integrar estas consultas separadas de la tarjeta anterior: no inferir recompensas ni habilitar canjes nuevos todavía. Al seleccionar `ModoPaquetes` el programa anterior deja de sellar por QR y rechaza ajustes/canjes. Frontend sin modificaciones en este bloque. Pagos abiertos antes de activar conservan su confirmación sin sellos retroactivos. Premios, paquete básico 30 y transición/lanzamiento pendientes.

## F32.3.3 · Varias unidades por participante · 9 dic 2026

Backend en `dev`: `cantidadPaquetes` por participante en creación web/mostrador (default uno), campo opcional en PUT de beneficiarios (omitir conserva), y cantidad devuelta en detalles/asignaciones. Unidades multiplican precio/consumos en servidor sin aumentar personas, líneas ni duración. [Contrato completo](UNIDADES-PAQUETES.md).

Thiago debe añadir la selección en el paso existente, guardar y recargar total/`versionBeneficiarios` antes de pagar. Clip ya manda `importeEsperado` y `versionReserva`; Mercado Pago propio/mostrador recibe esos valores por query. Son obligatorios para reservas con unidades múltiples o beneficiarios asignados; un importe o versión anterior devuelve 409 sin crear cargo. Ante resultado ambiguo no reenviar cobro. No se generan todavía sellos.

## F32.3.2 · Beneficiarios de paquetes en reservas · 8 dic 2026

Backend implementado desde `dev`; frontend sin cambios. Detalles propio y administrativo agregan `versionBeneficiarios` y, por participante, `clientePersonaId`/`numeroCliente` nullable. GET/PUT `/api/reservas/{id}/beneficiarios` para titular y `/api/reservas/administracion/{id}/beneficiarios` para Administrador/Recepción. PUT exige lote completo por línea con matrícula de nueve dígitos, versión e idOperacion. Menores solo del tutor titular; no se permite reasignar después de iniciar pago. [Contrato completo](BENEFICIARIOS-RESERVA.md).

Integrar en el paso existente de participantes: crear reserva, asignar lote y **esperar PUT antes de la navegación automática a Clip**. No añadir una pantalla técnica ni iniciar cobro si falló la asignación. Este bloque no crea sellos ni modifica cantidades/precios; no anunciar todavía la tarjeta nueva como operativa.

## F14 · Reservas en ficha del cliente · 24 nov 2026

`GET /api/administracion/usuarios/{id}/historial` agrega `reservas`, con la misma estructura paginada de las secciones existentes (`elementos`, `total`, `pagina`, `tamanoPagina`). Requiere Administrador activo; Recepción y Cliente conservan 403. Perfil inexistente: 404. Permite consultar perfiles desactivados para conservar el historial administrativo.

Nuevo parámetro `paginaReservas` (por defecto 1, mínimo 1). `tamanoPagina` sigue siendo común a todas las secciones, con máximo 100; `paginaPedidos`, `paginaPagos` y `paginaMembresias` permanecen independientes. Una página fuera de rango devuelve elementos vacíos y conserva el total. Sin reservas se devuelve una colección paginada vacía.

Cada reserva contiene `id`, `apartadoId` (nulo en mostrador), `nombrePaquete`, `inicioUtc`, `vencePagoEnUtc`, `total`, `estado` y `cantidadParticipantes`. Se ordenan por creación descendente y UUID para desempatar; incluyen web y mostrador del usuario indicado en la ruta. Los estados son `PendientePago`, `Vencida` y `Pagada`, con las reglas actuales de pagos: una conciliación incompleta o pago pendiente conserva `PendientePago` después del vencimiento original. No significa que la persona haya asistido.

Ejemplo: `/api/administracion/usuarios/{id}/historial?paginaReservas=2&tamanoPagina=10`. Para detalle usar el endpoint administrativo de reservas existente. **Actualización 2 dic (R06.1/R08):** las reservas incluyen `estadoAsistencia` y la raíz del historial añade `ultimaVisitaEnUtc` de utilizaciones reales, o null. No se infiere de una reserva pagada o de su fecha. Backend implementado, pendiente publicar/conectar; las admisiones reales siguen bloqueadas por responsivas R06.3.

La respuesta del historial agrega `correo` en la raíz, junto a `perfil`, `pedidos`, `pagos`, `membresias` y `reservas`. Se consulta el correo actual de Supabase Auth por el UUID de la ruta mediante conexión de servidor; no se obtiene de metadatos editables ni del token del administrador. Si no existe una cuenta vinculada, fue eliminada o no tiene correo, devuelve `null`. No se copia a `PerfilesUsuario` ni se modifica Auth; un error de conexión/permisos no se disfraza como correo inexistente. La conexión PostgreSQL de la API requiere lectura de `auth.users`, como ya exige la inicialización del administrador. Solo Administrador activo puede acceder a esta ficha; el campo no se agrega al catálogo público ni al directorio general de perfiles.

## F15 · Reporte de reservas · 24 nov 2026

`GET /api/reportes/reservas`, solo Administrador activo, disponible como JSON paginado y CSV. Filtros: `usuarioId`, `estado`, `desdeUtc` inclusivo y `hastaUtc` exclusivo sobre **inicio de la actividad**. CSV ignora la página y exporta todas las filas filtradas, con el límite existente de 10000 y protección de fórmulas. Ver [campos, fechas e importes](REPORTES.md).

`importeConfirmado` suma el total contratado de reservas pagadas del conjunto filtrado, no ingresos por fecha de cobro. No usarlo como registro de asistencia ni sumar este valor a reportes financieros como un ingreso distinto. **Actualización R08, 2 dic:** filtro separado `estadoAsistencia`, campos de asistencia/fecha/actor/QR y resumen global `asistencia: { pendientes, utilizadas, noAsistio }`. Se conservan los datos financieros y las primeras 14 columnas CSV; se añaden cuatro columnas al final. Una ausencia conserva su pago. [Contrato vigente de reservas](REPORTES-RESERVAS.md). Backend sin migración; pendiente publicar e integrar esta ampliación por Thiago. El reporte básico de eventos F31 también existe; su ampliación comercial sigue pendiente de OQ-04.

## F15 · Reporte de ventas de alimentos en pedidos existentes · 24 nov 2026

`GET /api/reportes/alimentos`, solo Administrador activo, JSON paginado o `formato=csv`. Filtros: `usuarioId`, `productoId`, `desdeUtc` inclusivo y `hastaUtc` exclusivo sobre **creación del pedido**. Incluye únicamente partidas de productos categoría Alimento en pedidos `Pagado` o `Recogido`, incluso si el producto está inactivo hoy. No incluye pedidos pendientes/cancelados ni partidas de otras categorías.

Cada fila representa una partida, no un pedido: `id`, `pedidoId`, `folioPedido`, `usuarioId`, `nombreCliente`, `productoId`, `sku`, `nombreProducto`, `creadoEnUtc`, `estado`, `cantidad`, `precioUnitario` y `total`. Precio y total salen de la partida guardada al comprar. `importeConfirmado` suma solo las partidas alimenticias del conjunto completo filtrado; evita incluir ropa u otros productos del mismo pedido mixto. No sumar este reporte al total de pedidos como ingreso adicional. Categoría, nombre, SKU y nombre del cliente son actuales: cambiar la categoría puede cambiar qué partidas históricas se incluyen. No es una clasificación histórica inmutable ni un reporte por fecha de cobro.

CSV usa las mismas protecciones y límite de 10000 filas que otros reportes. Sin ventas devuelve JSON vacío con importe 0 o CSV con encabezados. Este endpoint permite reportar ventas ya registradas en pedidos; **no implementa** carta por subcategorías ni estados de cocina/preparación/entrega del módulo de alimentos pendiente.

F09 implementado después de estos contratos: [playeras con stock por talla](TALLAS.md). Incluye activación explícita, campos nuevos y requisitos de selección en carrito/pedidos. Los contratos sin tallas se mantienen para los productos anteriores.

Los contratos F04/F05/F07 y ampliaciones de tienda/inventario siguientes se implementaron el 23 de noviembre de 2026. Cambios aditivos: se conservan rutas, campos anteriores y permisos. No requieren migración. Falta consumir los nuevos campos desde las pantallas.

## F04 · Líneas y participantes

`POST /api/apartados`, `GET /api/apartados/{id}` y cada elemento de `GET /api/apartados` conservan `lineas` como lista de UUID y agregan:

```json
{
  "lineas": ["UUID de línea"],
  "lineasDetalle": [
    { "lineaId": "UUID de línea", "numeroLinea": 1, "nombreLinea": "Línea 1" }
  ]
}
```

Los detalles se ordenan por número de línea. No sustituir `lineas` por objetos: los contratos de creación siguen recibiendo UUID.

Cada elemento de `ReservaWebConsulta.participantes` agrega `numeroLinea` y `nombreLinea`. Se devuelve en la creación web/mostrador, reintentos y consulta propia. `GET /api/reservas` agrega `cantidadParticipantes` a cada resumen. El listado administrativo ya disponía de ese conteo.

Número y nombre provienen de la configuración actual de la línea; no son una copia histórica. Los demás datos contratados del paquete siguen siendo copias inmutables. El frontend puede mostrar la línea tras recargar sin depender de `sessionStorage`. Se mantienen las consultas propias por usuario y las políticas administrativas.

## F05 · Ventana pública de anticipación

`GET /api/disponibilidad/ventana`, sin autenticación y sin caché:

```json
{
  "zonaHoraria": "America/Cancun",
  "consultadoEnUtc": "2026-11-20T15:00:00Z",
  "anticipacionMinimaMinutos": 60,
  "anticipacionMaximaDias": 2,
  "inicioMinimoUtc": "2026-11-20T16:00:00Z",
  "inicioMaximoUtc": "2026-11-22T15:00:00Z",
  "primeraFecha": "2026-11-20",
  "ultimaFecha": "2026-11-22"
}
```

Valores del ejemplo según configuración inicial; leer siempre la respuesta actual. El servidor calcula los límites con su reloj y la configuración vigente. La ventana máxima sigue siendo móvil (días × 24 horas). Las fechas se expresan en la zona del club.

El calendario debe consultar disponibilidad únicamente entre `primeraFecha` y `ultimaFecha`, ambas inclusivas. Esa franja **no garantiza días abiertos ni líneas libres**: continuar usando `GET /api/disponibilidad?paqueteId=...&fecha=...&personas=...` para obtener turnos, cierres, bloqueos y capacidad del paquete/grupo. La creación del apartado revalida las condiciones. Con la regla inicial se consultan como máximo tres fechas locales en lugar de ocho fechas fijas. Mostrador conserva sus reglas específicas.

## F07 · Datos del cliente en pedidos administrativos

`PedidoAdministrativo` agrega:

```json
{
  "nombreCliente": "Nombre del perfil",
  "telefonoCliente": "1234567890"
}
```

Disponible en cada elemento de `GET /api/administracion/pedidos`, en `pedido` de `GET /api/administracion/pedidos/{id}` y en los pedidos del historial y reporte administrativo JSON. La ampliación del CSV se describe en F15 más abajo.

Recepción y Administrador conservan acceso a las rutas administrativas de pedidos. No se habilita el directorio general de perfiles a Recepción. Los valores son actuales del perfil; teléfono puede ser `null`, y un perfil ausente produce ambos campos `null`. Los pedidos propios/públicos no agregan información de otros clientes.

## Verificación

- Tres pruebas HTTP cubren creación, reintentos, detalle e historial de F04, configuración dinámica y reloj de F05, datos y permisos de F07.
- Dos pruebas PostgreSQL específicas comprueban carga de líneas, conteo y proyecciones de pedidos/reportes, incluido teléfono nulo. Se ejecutan por separado en esquemas temporales.
- Concurrencia omitida por indicación del usuario. No requiere cambios de esquema ni publicación para probar localmente.

## F08 y F11 · Existencias de tienda

`POST /api/pedidos` valida stock por partida antes de guardar pedidos nuevos; 409 si es insuficiente, sin pedido parcial. Repetir un ID con el mismo contenido devuelve el pedido existente aunque el stock cambie. Crear un pedido no reserva ni descuenta existencias: el pago sigue revalidando y descontando transaccionalmente. No se añadieron estados Preparando/Listo para recoger, pendientes de definición del cliente.

`GET /api/productos` agrega `existencia` (entero de 64 bits) y `agotado` por producto vendible. Sin movimientos: 0 y `true`. Para fichas no vendibles ambos son `null`. Consumibles internos e inactivos siguen ocultos. Frontend debe mostrar estos datos y actualizar el catálogo ante un 409; el dato público no garantiza stock al pagar.

## F13 · Movimientos con autor

`GET /api/inventario/movimientos` devuelve `PaginaConsulta<MovimientoConsulta>` y exige Administrador activo. Recepción/Cliente: 403; sin sesión: 401. Filtros: `pagina`, `tamanoPagina` (máximo 100), `productoId`, `actorId`, `tipo` (0 Entrada, 1 Salida, 2 Ajuste), `busqueda` por SKU/nombre, `desdeUtc` inclusivo y `hastaUtc` exclusivo. Orden: fecha descendente y UUID.

`MovimientoConsulta` conserva sus campos y agrega `productoId`, `sku`, `nombreProducto`, `actorId`, `actorNombre`. El autor procede del evento `Added` de auditoría con actor conocido; sin registro de usuario, queda `null`. El nombre del perfil es el actual y puede ser nulo si no existe. No se inventan autores históricos. También se amplía el historial por producto existente; Recepción mantiene su acceso limitado a alimentos.

## F15 · CSV actuales legibles

Se conservan las columnas anteriores y se agregan al final:

| Reporte | Columnas nuevas |
| --- | --- |
| Pedidos | `NombreCliente`, `Folio`, `Productos` (nombres separados por `; `). |
| Pagos | `NombreCliente`, `FolioPedido`. |
| Membresías | `NombreCliente`. |

JSON de pedidos conserva sus campos y agrega `folio`/`productos` (lista de nombres). JSON de pagos/membresías agrega `nombreCliente`. El folio de ocho caracteres es visual: el UUID completo sigue siendo el identificador único para acciones/enlaces. Nombres actuales de perfil/catálogo; importes guardados del pedido. Sin perfil, nombre nulo/celda vacía.

Se mantienen filtros, permisos, límite de 10000 filas, BOM UTF-8, comillas y protección contra fórmulas. F15 sigue parcial: los reportes específicos de reservas, alimentos y eventos quedan pendientes.

### Verificación del 23 nov 2026

290 pruebas locales aprobadas, cero fallidas y 40 PostgreSQL omitidas en esa ejecución. Diez pruebas PostgreSQL específicas aprobadas por separado: nueve flujos de escritura y una de stock, autor y reportes. Concurrencia omitida por indicación del usuario. Sin cambios pendientes de esquema ni migración.

## F18 · Buscar clientes para reservas de mostrador · 25 nov 2026

GET `/api/reservas/mostrador/clientes?busqueda=nombre-o-telefono&pagina=1&tamanoPagina=20`

Requiere Administrador o Recepción con perfil activo. Sin sesión: 401; Cliente u otro perfil no autorizado/inactivo: 403. Conserva `Cache-Control: no-store`. No abre `/api/perfiles` a Recepción ni permite consultar otros roles por esta ruta.

`busqueda` es obligatoria, de 2 a 150 caracteres en la petición; después de quitar espacios exteriores debe conservar al menos dos caracteres. Coincidencia parcial en nombre o teléfono, sin distinguir mayúsculas. Se busca el teléfono como está guardado: no se eliminan separadores, no se interpreta como número ni se busca en Supabase Auth. No se buscan correos ni UUID. Caracteres como `%` se tratan como texto, no como un patrón proporcionado por el usuario.

Solo incluye perfiles `Cliente` activos. Devuelve `{ elementos, total, pagina, tamanoPagina }`; cada elemento contiene únicamente `id`, `nombre`, `telefono` (puede ser nulo). Orden por nombre y UUID ascendente. Página desde 1, tamaño entre 1 y 100, predeterminados 1 y 20. Sin coincidencias o página fuera del conjunto: 200 con lista vacía; filtros inválidos: 400. No se permite listar sin término de búsqueda.

Ejemplo de elemento:

```json
{ "id": "bc292a54-df06-4cd3-8d37-bf6733dcf253", "nombre": "Cliente", "telefono": null }
```

Frontend puede usar `id` como `clienteId` de POST `/api/reservas/mostrador`. La selección no reserva ni garantiza que el perfil siga activo: la creación de mostrador revalida cliente y disponibilidad según el contrato existente. Se recomienda esperar a que se escriban dos caracteres y consultar con una breve espera entre cambios, conservando paginación. Una respuesta vacía no crea ni registra un usuario; el alta continúa mediante Supabase Auth y su perfil.

Sin migración ni cambios de frontend en esta entrega. Integración por Thiago y publicación de la API pendientes. La disponibilidad para personal se documenta como F19 a continuación.

## F19 · Disponibilidad para mostrador · 27 nov 2026

GET `/api/reservas/mostrador/disponibilidad` con `paqueteId`, `fecha` y opcionales `hora`/`personas`, iguales a GET `/api/disponibilidad`. JWT de Recepción/Administrador activo; Cliente/inactivo 403, sin sesión 401. Devuelve `DisponibilidadConsulta`, sin datos personales, con `Cache-Control: no-store`.

Conectar el mapa/selector de mostrador a esta ruta en lugar de suponer libres las líneas FueraDeAnticipacion del endpoint público. Esta variante omite solo el mínimo web, conserva el máximo y exige inicio estrictamente posterior al reloj UTC capturado. Muestra bloqueos, líneas inactivas y ocupación real, incluidos pagos pendientes y conciliación incompleta. No aparta ni garantiza disponibilidad al confirmar la selección. La creación de mostrador ahora revalida usando la misma variante; conservar el manejo de 409 y el UUID estable de reintento.

No cambia `/api/disponibilidad` ni `/api/disponibilidad/ventana`, y no se puede activar con una bandera de consulta pública. Sin migración ni frontend modificado. [Detalle de fechas, estados y respuesta](DISPONIBILIDAD.md#f19--consulta-de-mostrador-para-personal). Publicación e integración pendientes.


## F32.3.1 · Matrículas y familia · 3 dic 2026

Backend implementado, migración aplicada, por publicar. [Contrato de rutas, cuerpos y permisos](CLIENTES-PERSONAS.md). Los perfiles de cuenta añaden numeroCliente (string de nueve dígitos) y clienteId (UUID de persona), distintos de usuarioId. La matrícula es generada por servidor, única e inmutable. No convierte al menor en usuario Auth ni modifica roles.

Thiago puede mostrar la matrícula en perfil/ficha, consultar y completar datos personales por `/api/clientes/yo`, gestionar menores por `/api/clientes/yo/menores` y usar las rutas asistidas correspondientes con Administrador/Recepción. Datos privados solo de la familia propia o personal autorizado; no-store, versiones e idOperacion estable en reintentos. Búsqueda por matrícula devuelve únicamente los datos mínimos del beneficiario; menores ajenos no se exponen a otros clientes/Barra.

**No cambiar todavía los cuerpos de reserva/pedido:** la asignación de paquetes y fidelidad por pago corresponde al siguiente contrato F32.3.2. Las rutas actuales de fidelidad siguen usando el UUID de usuario y el modelo anterior; no enviarles clienteId de persona/menor ni la matrícula. Frontend sin modificaciones en este bloque.

## [F36 · Extras por paquete](EXTRAS-PAQUETES.md)

Thiago puede integrar catálogo, cupos por horario, selección por participante y cobros presenciales. Tras registrar un cobro, recargar el detalle.
