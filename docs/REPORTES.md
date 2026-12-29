# Reportes administrativos

Requieren un token de usuario activo con rol **Administrador**. Cliente, Recepción y Barra reciben 403; una petición sin sesión recibe 401. Los reportes son consultas y no requieren migraciones.

## F42 · Ingresos por cobro

`GET /api/reportes/ingresos?desdeUtc=2026-12-01T00:00:00Z&hastaUtc=2027-01-01T00:00:00Z`. Resumen JSON sin paginación ni CSV. Límites opcionales, desde inclusivo y hasta exclusivo, 400 si están invertidos o son iguales. Para Hoy y Este mes enviar los límites locales del club convertidos a UTC.

Respuesta `{ importeConfirmado, importeSandbox, importeSinClasificar, fuentes: [{ fuente, produccion, sandbox, sinClasificar }] }`. Los importes son brutos en MXN. Cada total suma únicamente su columna. Mostrar `importeConfirmado` como ingreso de producción. Las seis fuentes aparecen incluso en cero.

| Fuente | Regla |
| --- | --- |
| Tienda | Pagos confirmados por ConfirmadoEnUtc. Clip usa el intento aplicado del pedido. Clip sin intento y Mercado Pago sin entorno histórico quedan sin clasificar. Cobros manuales cuentan en producción. |
| Reservas | Pagos confirmados por ConfirmadoEnUtc y EsPrueba, con extras prepagados incluidos. |
| ExtrasClub | Precio por cantidad al registrar el cobro en club, por CreadoEnUtc. Hereda Sandbox si la reserva tiene pago de prueba confirmado. |
| Eventos y CARTAQ | Dos fuentes, pagos confirmados por ConfirmadoEnUtc y entorno. Las membresías históricas cobradas como pedido quedan solo en Tienda. |
| Alimentos | ImporteConfirmado de órdenes con PagoConfirmadoEnUtc. Clip según el entorno guardado en la orden. Terminal local e histórico sin entorno en producción. Las partidas de pedidos ya están en Tienda. |

## Endpoints

| GET | Filtros |
| --- | --- |
| `/api/reportes/pedidos` | `usuarioId`, `estado`, `busqueda` por SKU o nombre de producto, `desdeUtc`, `hastaUtc` |
| `/api/reportes/pagos` | `usuarioId`, `pedidoId`, `estado`, `referencia`, `desdeUtc`, `hastaUtc` |
| `/api/reportes/membresias` | `usuarioId`, `desde`, `hasta`, `vigenteEn` |
| `/api/reportes/inventario` | `categoria`, `busqueda`, `activo`, `esVendible`, `conExistencias`, `bajoMinimo` |
| `/api/reportes/reservas` | `fecha` (Actividad o Pago), `usuarioId`, `estado` financiero, `estadoAsistencia` (`Pendiente`, `Utilizada`, `NoAsistio`), `desdeUtc`, `hastaUtc`; [contrato R08](REPORTES-RESERVAS.md) |
| `/api/reportes/alimentos` | `usuarioId`, `productoId`, `desdeUtc`, `hastaUtc`; solo partidas de alimentos en pedidos pagados/recogidos |
| `/api/reportes/eventos` | F31: `estado`, `desdeUtc`, `hastaUtc` por inicio del evento; [contrato](REPORTES-EVENTOS.md) |
| `/api/reportes/cartaq` | `beneficiarioId`, `origen`, `entorno`, `estadoPago`, `desdeUtc`, `hastaUtc`; [contrato y totales por entorno](REPORTES-CARTAQ.md) |

Todos aceptan `formato=json` (predeterminado) o `formato=csv`. JSON admite `pagina` (predeterminado 1) y `tamanoPagina` (predeterminado 20, máximo 100).

```json
{
  "datos": { "elementos": [], "total": 0, "pagina": 1, "tamanoPagina": 20 },
  "importeConfirmado": 0
}
```

`importeConfirmado` se calcula para pagos, membresías, reservas y alimentos. En pedidos, inventario y eventos es `null`. Corresponde al conjunto completo filtrado, no solo a la página actual. Un pedido conserva el precio unitario guardado en sus partidas; `total` de cada pedido no implica que se haya cobrado. F31 es informativo: cupo null, sin métricas ficticias de inscripción/asistencia/ingresos.

## Fechas e importes

- Pedidos: las fechas filtran `CreadoEnUtc`.
- Alimentos: las fechas filtran creación del pedido. Una fila por partida de categoría Alimento en pedidos `Pagado`/`Recogido`; incluye productos inactivos y conserva precio unitario contratado. Importe confirmado suma solo esas partidas, sin repetir importes de ropa en pedidos mixtos. No es ingreso por fecha de cobro ni debe sumarse a pedidos/pagos como otro ingreso. Nombre/SKU/categoría del producto y nombre del cliente son actuales; cambiar la categoría afecta la clasificación de partidas antiguas. El módulo operativo de cocina/entrega sigue pendiente.
- Reservas: las fechas filtran `InicioUtc` de la actividad, no creación ni cobro. `importeConfirmado` suma `Total` de reservas con `PagoConfirmadoEnUtc` dentro del conjunto filtrado; es valor contratado confirmado de esas actividades, no ingreso agrupado por fecha de cobro. No sumarlo a otros reportes como si fuera un ingreso adicional. Un pago en proceso o una conciliación incompleta mantiene `PendientePago` aunque venza el plazo original.
- Pagos: las fechas filtran `ConfirmadoEnUtc`. Al filtrar por fechas quedan fuera los pagos sin fecha de confirmación. Sin fechas se pueden consultar todos los estados.
- Membresías: `desde` y `hasta` filtran `InicioVigencia` y usan fechas `yyyy-MM-dd`. `vigenteEn` comprueba inicio inclusivo y fin exclusivo.
- Los límites `desde`/`desdeUtc` son inclusivos y `hasta`/`hastaUtc` exclusivos. Para incluir todo enero se usa desde el 1 de enero hasta el 1 de febrero. Los filtros UTC admiten ISO 8601 con zona horaria.
- El importe de pagos suma únicamente `EstadoPago.Confirmado`. El de membresías suma los pagos confirmados vinculados a las membresías seleccionadas. No sumar ambos reportes entre sí: pueden contener los mismos pagos. El reporte de membresías clasifica por vigencia, no por fecha de cobro.
- Inventario representa existencias actuales calculadas a partir de movimientos; incluye productos sin movimientos e inactivos salvo que se filtren. No es una reconstrucción del inventario a una fecha pasada.

## Descarga CSV

Desde el 23 nov 2026 se agregan nombre del cliente en pedidos/pagos/membresías, folio corto en pedidos/pagos y nombres de productos en pedidos. Se conservan las columnas anteriores y se amplía también el JSON. Los nombres son actuales; el folio es visual y el UUID sigue identificando la operación. Ver [contrato F15](FRONTEND-CONTRATOS.md). El 24 nov se agregaron reservas y ventas de alimentos en pedidos existentes; el 2 dic se agregó F31, reporte informativo de eventos, con ampliación comercial pendiente de OQ-04.

Reservas exporta ID/folio, usuario, nombre/teléfono actual del cliente, nombre del paquete guardado al reservar, fecha/hora/zona de actividad, inicio UTC, estado financiero, participantes, total y fecha de confirmación. R08 (2 dic) añade al final estado de asistencia, fecha/actor de su registro y modalidad QR. No expone datos de nacimiento de participantes. Incluye web y mostrador. JSON añade `asistencia: { pendientes, utilizadas, noAsistio }` sobre todo el conjunto filtrado. NoAsistio conserva el cobro; no confundir ese estado con falta de pago. [Contrato y advertencias de interpretación](REPORTES-RESERVAS.md). Pendiente publicar/integrar; admisión real todavía bloqueada por responsivas R06.3.

Ejemplo: `/api/reportes/pagos?estado=1&desdeUtc=2026-01-01T00:00:00Z&hastaUtc=2026-02-01T00:00:00Z&formato=csv`.

La respuesta es un archivo adjunto `text/csv; charset=utf-8`, UTF-8 con BOM, separador coma, decimales con punto y fechas ISO. Se escapan comillas, comas y saltos de línea. Los textos que podrían interpretarse como fórmulas reciben un apóstrofo inicial. Los estados y categorías aparecen por nombre en CSV.

La descarga ignora la paginación y exporta todas las filas coincidentes hasta 10000. Si hay más, devuelve 400 con `application/problem+json` solicitando filtros más acotados, sin archivo parcial. Un resultado vacío devuelve solo los encabezados. Los filtros y parámetros de paginación deben ser válidos incluso para CSV. Los datos pueden cambiar entre solicitudes; R08 sí conserva una instantánea de lectura dentro de cada solicitud de reservas para sus indicadores y detalle.

El CSV contiene las filas detalladas; el resumen `importeConfirmado` se obtiene de la respuesta JSON con los mismos filtros. El frontend puede descargar la respuesta como un archivo usando el token habitual. No se modificó la pantalla de reportes del frontend.
