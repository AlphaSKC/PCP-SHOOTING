# B02 · Equipo propio CARTAQ

Recepción y Administración registran un identificador y una descripción breve del equipo asociado a un beneficiario. Para cada visita con equipo propio, registran la declaración del participante y el resultado de la revisión presencial. El sistema conserva el operador y la fecha UTC del registro, de la declaración y de cada revisión.

## Reglas de llegada

- Una visita con equipo declarado requiere que la última revisión para cada participante correspondiente esté aprobada. La comprobación se aplica en el backend a la llegada manual y por QR antes de consumir inventario o registrar la visita. Las reservas sin equipo propio declarado siguen el flujo habitual.
- Aprobar requiere que Recepción confirme la correspondencia con el equipo registrado y el cumplimiento de la condición del club de **menos de 140 julios**. El backend guarda la confirmación del personal. La vigencia CARTAQ debe cubrir la fecha local de la reserva en el entorno de Clip activo, igual que en B01. Se admite una vigencia anterior regularizada en ese entorno.
- La revisión es por participante y por reserva, incluso si el equipo ya se revisó en otra visita. Una nueva declaración para el participante queda pendiente. Una revisión posterior conserva las anteriores en el historial. Se exige reserva pagada y asistencia pendiente para registrar declaraciones o revisiones. La declaración se puede registrar por adelantado. La revisión presencial se registra dentro de la ventana de llegada.
- El bloqueo es adicional al pago, la ventana de llegada, las responsivas oficiales y el inventario. Registrar ausencia conserva su flujo.

## Contrato para Thiago

Las rutas requieren Administrador o Recepción con perfil activo. El detalle administrativo de la reserva devuelve `participanteId` para cada fila de `participantes`. Usar ese ID en la ruta de visita, y `clientePersonaId` para consultar el equipo del beneficiario.

| Método y ruta | Cuerpo y respuesta |
| --- | --- |
| GET `/api/administracion/cartaq/beneficiarios/{persona}/equipos` | Lista de `{ id, identificador, descripcion, registradoPorId, registradoEnUtc }`. |
| POST en la misma ruta | `{ idOperacion, identificador, descripcion }`. Identificador de 1–80 caracteres, único por beneficiario y normalizado a mayúsculas. Descripción de 1–200 caracteres. Devuelve el registro. |
| GET `/api/reservas/administracion/{reserva}/participantes/{participante}/equipo` | Historial del participante en esa reserva, el más reciente primero. |
| POST en la misma ruta | `{ idOperacion, equipoId, version? }`. Omitir `version` en la primera declaración. Para reemplazar el equipo, enviar la versión más reciente. |
| POST en la misma ruta con `/revision` | `{ idOperacion, version, coincide, cumpleCondicion }`. Ambos booleanos son obligatorios. Si alguno es falso, la revisión queda rechazada. |

Cada declaración o revisión devuelve `{ version, participanteId, equipoId, estado, coincide, cumpleCondicion, actorId, fechaUtc }`. Estados posibles `Pendiente`, `Aprobada` y `Rechazada`. En una declaración pendiente, ambas comprobaciones son nulas. Reutilizar el mismo UUID y contenido al reintentar. Un conflicto de versión devuelve 409 y requiere recargar el historial.

Después de declarar o revisar, recargar `GET /api/reservas/administracion/{reserva}/llegada`. La respuesta incorpora `equipoPropioCompleto` y la versión vigente de asistencia. Si el campo es falso, mostrar el bloqueo y deshabilitar la acción de marcar llegada. El rechazo de backend aplica también si el frontend usa una vista anterior.

La migración `20261217032853_EquipoPropioCartaq` agrega tablas privadas con RLS y evidencia de solo inserción. Está pendiente aplicar la migración e integrar las pantallas.

Validación local del 16 dic. Pasaron 40 pruebas de llegadas, responsivas y beneficiarios, incluidos los flujos B02 manual y QR. EF confirmó la correspondencia del modelo con la migración y generó el SQL. Quedaron fuera las pruebas de concurrencia, las opt-in de PostgreSQL y dos pruebas QR preexistentes que fallan en este entorno.
