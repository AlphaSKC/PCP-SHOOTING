# R08 · Historial y reportes de reservas · 2 dic 2026

## Estado

Reporte de reservas ampliado en backend con asistencia, filtro e indicadores globales y CSV. Conserva la consulta existente y sus campos financieros; no modifica pagos ni registra visitas al consultar. **Pendiente publicar la API e integrar por Thiago. Frontend sin modificaciones.** No requiere migración ni nuevas credenciales.

R06.1 ya expone estado de asistencia en reservas propias/administrativas e historial del cliente y `ultimaVisitaEnUtc` en la ficha administrativa. Ese historial no deduce visitas de un pago. R08 añade los mismos estados al reporte. La admisión real sigue bloqueada por responsivas R06.3; estos reportes no habilitan ni simulan llegadas. [Contrato de llegadas](LLEGADAS.md).

## F42 · Fecha de cobro

`GET /api/reportes/reservas?fecha=Pago&desdeUtc=2026-12-23T00:00:00Z&hastaUtc=2026-12-24T00:00:00Z` ordena por pago descendente. Filas, asistencia e `importeConfirmado` corresponden a reservas pagadas en el intervalo. El total de cada fila incluye extras prepagados. Los extras posteriores se informan solo en JSON como `importeExtrasClub` por su propio CreadoEnUtc, incluso si se pagó la reserva fuera del intervalo. Respeta filtros de cliente, estado y asistencia. Puede haber extras sin filas. En Actividad se incluyen en el total de la reserva y el campo separado queda nulo. El reporte operativo incluye pruebas. Usar [ingresos](REPORTES.md) para separar entornos.

## Endpoint y filtros

`GET /api/reportes/reservas`, solo **Administrador activo**, autenticado y no-store. Sin sesión 401; Cliente, Recepción, Barra e inactivos 403, tanto para JSON como CSV.

| Parámetro | Significado |
| --- | --- |
| usuarioId | UUID del titular; incluye web y mostrador. |
| estado | Estado financiero existente: PendientePago, Vencida o Pagada. |
| estadoAsistencia | Nuevo: Pendiente, Utilizada o NoAsistio. También acepta sus valores 0/1/2; inválido → 400. |
| fecha | Actividad (predeterminada, InicioUtc) o Pago (PagoConfirmadoEnUtc, solo pagadas). También aplica a CSV. |
| desdeUtc / hastaUtc | Desde inclusivo, hasta exclusivo, ISO 8601 con zona u offset, según fecha. |
| pagina / tamanoPagina | Paginación JSON existente; los indicadores siempre abarcan todo el conjunto filtrado. |
| formato | json por defecto o csv. |

Los filtros se combinan. Por ejemplo, `estado=Pagada&estadoAsistencia=NoAsistio` devuelve las reservas cobradas cuyo personal registró ausencia. `estadoAsistencia=Utilizada&estado=Vencida` devuelve vacío con las reglas actuales, pues una utilización exige pago confirmado. No se modifica el estado guardado para ajustar un filtro.

Ejemplo: `/api/reportes/reservas?estadoAsistencia=NoAsistio&desdeUtc=2026-12-01T00:00:00-05:00&hastaUtc=2027-01-01T00:00:00-05:00`.

## JSON

Se conservan `datos` e `importeConfirmado`; se añade `asistencia`:

```json
{
  "datos": { "elementos": [], "total": 0, "pagina": 1, "tamanoPagina": 20 },
  "importeConfirmado": 0,
  "asistencia": { "pendientes": 0, "utilizadas": 0, "noAsistio": 0 }
}
```

Cada elemento conserva ID/folio, titular, nombre/teléfono actual, nombre histórico del paquete, fecha/hora/zona/inicio de actividad, `estado` financiero, participantes, total y fecha de pago confirmado. Añade:

| Campo | Contenido |
| --- | --- |
| estadoAsistencia | Enum textual Pendiente, Utilizada o NoAsistio. |
| asistenciaRegistradaEnUtc | Momento en que se registró utilización o ausencia; null si no se cerró la asistencia. No es siempre una llegada: en NoAsistio representa el registro de la ausencia. |
| asistenciaRegistradaPorId | UUID del personal que registró ese cierre, o null. No amplía permisos ni publica esa identidad al sitio público. |
| llegadaConQr | true si la utilización se registró con QR; false para manual, pendiente o ausencia. |

`asistencia` cuenta **reservas**, no líneas ni personas, y usa exactamente los mismos filtros que las filas y el importe. Sus tres contadores suman `datos.total`, incluso si se pide una página vacía. No se cuentan únicamente los elementos visibles de la página. Se conserva `cantidadParticipantes` para conocer el tamaño de cada reserva; una reserva de varias personas se cuenta y cobra una sola vez en este reporte.

**Pendiente no equivale a próxima llegada:** incluye cualquier reserva cuyo estado de asistencia siga Pendiente, incluso si está impaga, vencida o su turno pasó sin cierre manual. No se crea NoAsistio por consultar ni se inventa asistencia desde el calendario. Para contar solo pendientes pagadas, combinar `estadoAsistencia=Pendiente&estado=Pagada`.

En modo Actividad, `importeConfirmado` sigue sumando el total contratado de las reservas con pago confirmado dentro del conjunto seleccionado. **NoAsistio conserva el cobro**; la ausencia no resta ese importe ni equivale a reembolso. Utilizada no agrega un ingreso nuevo. Este importe no es una agrupación por fecha de cobro ni debe sumarse otra vez a reportes de pagos.

Las consultas de indicadores, cantidad y detalle usan una misma transacción de lectura RepeatableRead cuando no hay una transacción exterior. Distintas solicitudes (por ejemplo, JSON y luego CSV) pueden ver cambios realizados entre ellas.

## CSV

`formato=csv` conserva las **14 columnas anteriores, con el mismo orden**, y añade al final:

`EstadoAsistencia, AsistenciaRegistradaEnUtc, AsistenciaRegistradaPorId, LlegadaConQr, LiberadoEnUtc`.

`LiberadoEnUtc` indica cuándo el titular liberó anticipadamente la reserva. La celda queda vacía si no hubo liberación.

Archivo `reporte-reservas.csv`, UTF-8 con BOM, comas, celdas entre comillas, escape de comillas y protección contra fórmulas. Estados por nombre y fechas UTC ISO; actor/fecha pendientes quedan vacíos. No incluye nacimiento, nombres de participantes/tutores, firmas ni documentos.

Exporta todo el conjunto filtrado ignorando pagina/tamanoPagina, hasta **10,000 filas**. Si hay 10,001 o más: 400 ProblemDetails solicitando acotar filtros, sin CSV parcial. Un resultado vacío contiene solo encabezados. Los parámetros de paginación deben ser válidos aun al exportar. CSV contiene detalle, no una fila adicional de totales: los indicadores se obtienen del JSON con los mismos filtros.

## Integración por Thiago

- Conservar el filtro financiero y añadir otro separado para asistencia; no reemplazar Pagada por Utilizada/NoAsistio.
- Leer `asistencia` para indicadores globales y enviar ambos filtros al descargar CSV. No calcular indicadores desde la página visible.
- Mostrar fecha/autor de cierre con la etiqueta adecuada a utilización o ausencia; no presentar una ausencia como llegada.
- Mantener el aviso de responsivas pendientes: la existencia del reporte no habilita el check-in real ni elimina la dependencia R06.3.

## Verificación

Doce casos locales nuevos: combinación de filtros, indicadores fuera de la página, estados financieros independientes, fechas con offset y límites, vacío, permisos, enums inválidos, CSV completo/seguro y límites exactos 10,000/10,001. Prueba PostgreSQL independiente con grupo/contadores, dos participantes en una reserva sin duplicar cobro, filtros, rango, CSV y consulta sin escrituras ni eventos nuevos de auditoría. Esquema temporal aislado; sin reservas o pagos reales ni pruebas de concurrencia.

Suite general: **620 aprobadas, cero fallidas y 86 PostgreSQL omitidas**. La prueba PostgreSQL R08 se ejecutó aparte y pasó. Modelo sin cambios pendientes; no requiere migración.

## [F36 · Extras por paquete](EXTRAS-PAQUETES.md)

El total por reserva y el importe confirmado incluyen los extras cobrados en el club una sola vez.
