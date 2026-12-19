# Eventos · primera versión · 15 dic 2026

Kevin autorizó avanzar con las propuestas del equipo para V1. No son respuestas nuevas del cliente. Se conservan los eventos informativos; se agregan configuración comercial por evento, inscripciones por persona, pago con Clip, asistencia QR y operaciones administrativas de cambio. Sin eventos/precios reales sembrados ni cargos al proveedor en esta entrega.

## Reglas de primera versión

- Cuenta obligatoria. Un comprador puede inscribir varios adultos por matrícula; los menores deben pertenecer a su familia. Cada perfil requiere cuenta/tutor activo y nacimiento registrado. Una matrícula solo ocupa un lugar en el mismo evento y entorno; no se repite dentro del grupo.
- Administrador configura **precio positivo por persona, cupo, edad mínima, aceptación de menores, límite por grupo y minutos de apartado**. No hay eventos gratuitos ni importes inventados. Límite técnico de grupo 1–100; cupo 1–100,000; límite de grupo no mayor al cupo. Apartado entre 1 y 9 minutos, configurable por evento (5 en los ejemplos, no regla confirmada del cliente).
- Edad calculada en la fecha local del evento (America/Cancun). Si no se aceptan menores, todos deben ser mayores de edad; si se aceptan, el menor requiere perfil con tutor y cumplir la edad mínima configurada. No se aceptan nombres o nacimientos arbitrarios enviados en el registro.
- Crear inscripción aparta todas las plazas del grupo en una transacción. Vence al terminar los minutos configurados o al inicio del evento, lo que suceda primero. Repetir el mismo UUID/contenido conserva el mismo apartado y vencimiento. Cupo vencido sin pago en curso se libera lógicamente; no hace falta una tarea que borre registros.
- Si se inició un intento Clip y está pendiente, ambiguo o sin aplicar, conserva sus plazas aunque venza el reloj. Solo se liberan al verificar rechazo y vencer el apartado; un pago tardío aprobado se registra conservando el cupo comprometido. No repetir cargos tras timeout ni crear otro intento hasta resolver el anterior.
- Precio, cantidad y versión se confirman antes del cargo. El backend calcula el total. Webhook/consulta privada de Clip confirman el pago; no basta el mensaje del navegador o el estado declarado en una notificación.
- Con plazas comprometidas, las condiciones comerciales y líneas quedan protegidas. Administrador sí puede abrir/cerrar nuevas ventas manteniendo esas condiciones. Cerrar ventas permite pagar los apartados previos que todavía estén vigentes; no los cancela ni devuelve pagos.
- No hay cancelación ordinaria del cliente ni reembolsos. El organizador puede cancelar administrativamente un evento futuro. El cobro se conserva y la inscripción pagada queda disponible para traslado administrativo.
- Traslado V1: solo de evento cancelado a otro publicado, futuro y abierto, con cupo suficiente, mismo precio por persona, grupo/edades compatibles y sin asistencias previas. No cobra de nuevo, no crea saldo, no hace devoluciones ni resuelve diferencias de precio. El destinatario se acuerda fuera del sistema y Administrador ejecuta el cambio con motivo e idempotencia. Se conservan evento original, pago y participantes.
- Reprogramación: conserva inscripciones/pagos en el mismo evento y cambia fecha/horario, moviendo los bloqueos de líneas. Revalida las edades de todos los participantes comprometidos. Cancelación/reprogramación esperan a resolver todos los intentos Clip pendientes, incluso de otro entorno.
- El pase usa el propósito de Data Protection `PCP.Eventos.Asistencia.v1`. Para conservar los pases tras un reinicio, las instancias de la API deben compartir las claves persistentes. En las pruebas de integración, emitir y leer el pase dentro del mismo servidor de pruebas porque sus claves son temporales.
- QR protegido por participante, disponible para el comprador al confirmar el pago. Recepción/Administrador registra presencia durante el intervalo del evento; el QR debe corresponder al evento elegido y el registro no se duplica. Esta presencia **no registra una visita de tiro, no descuenta consumibles, no da sellos ni sustituye responsivas/admisión R06.3**.

## Líneas y disponibilidad ordinaria

La configuración admite hasta 15 `lineasIds`, o `[]` si el evento no ocupa líneas. El servidor crea bloqueos operativos para todo el intervalo del evento, sin reutilizar la grilla de tiradas. Rechaza cruces con reservas/apartados comprometidos, líneas inactivas o bloqueos ajenos. Cancela o mueve únicamente los bloqueos del propio evento, conservando su historial.

Los bloqueos vinculados no se editan desde el endpoint genérico de bloqueos. Una vez configurada la operación, las fechas del evento tampoco se cambian mediante el PUT informativo: usar reprogramación para conservar inscripciones, edades y líneas. Archivar un evento informativo no equivale a cancelarlo ni libera automáticamente sus líneas/pagos.

## Rutas y permisos

| Método y ruta | Acceso / uso |
| --- | --- |
| `GET /api/eventos/{eventoId}/operacion` | Público; solo publicados con configuración. Condiciones, fechas, versión y plazas disponibles. 404 si sigue siendo informativo. |
| `GET /api/administracion/eventos/{eventoId}/operacion` | Administrador/Recepción; condiciones, líneas, personas pagadas/apartadas, asistencias e importe cobrado. |
| `PUT /api/administracion/eventos/{eventoId}/operacion` | Administrador; versión de configuración (Guid vacío al crear). |
| `POST /api/eventos/{eventoId}/inscripciones` | Comprador autenticado; crea apartado de grupo. |
| `GET /api/inscripciones-eventos` | Historial privado del comprador, paginado. |
| `GET /api/inscripciones-eventos/{id}` | Detalle propio y participantes. |
| `GET /api/administracion/eventos/{eventoId}/inscripciones` | Administrador/Recepción; inscritos paginados. |
| `GET /api/administracion/inscripciones-eventos/{id}` | Administrador/Recepción; detalle. |
| `POST /api/inscripciones-eventos/{id}/checkout/clip` | Comprador propietario; mismo SDK/3DS y conciliación existentes. |
| `GET /api/inscripciones-eventos/{id}/checkout/clip` | Último intento propio. |
| `GET /api/pagos/clip/{idOperacion}` | Consulta verificada del intento; sin nuevos cargos. |
| `GET /api/inscripciones-eventos/{id}/qr` | Comprador; lista `{ participanteId, qr }`, un pase por persona. |
| `POST /api/administracion/eventos/{eventoId}/asistencia` | Administrador/Recepción; `{ idOperacion, qr }`. |
| `POST /api/administracion/eventos/{eventoId}/cancelacion` | Administrador; `{ idOperacion, version, motivo }`. |
| `POST /api/administracion/eventos/{eventoId}/reprogramacion` | Administrador; además `inicioUtc` y `finUtc` futuros. |
| `POST /api/administracion/inscripciones-eventos/{id}/traslado` | Administrador; versiones de inscripción/destino y motivo. |

`pagina`/`tamanoPagina` conservan los límites generales. Todas las respuestas tienen `no-store`. Barra no hereda permisos del personal. Listas y detalles se restringen al entorno Clip efectivo; comprador ajeno recibe 404. La consulta pública no expone ingresos, asistencias ni identificadores internos de líneas.

El comprador ve nombres propios/de sus menores. Otros adultos aparecen como «Participante invitado» con la matrícula que indicó; nunca se devuelven fechas de nacimiento. El personal autorizado sí ve los nombres de los inscritos para la recepción. Las fechas se usan internamente para comprobar edades, sin permitir consultar perfiles de terceros a través del apartado.

## Ejemplos para Thiago

Configurar un evento ya creado mediante las rutas informativas:

```json
{
  "version": "00000000-0000-0000-0000-000000000000",
  "cupo": 30,
  "precioPorPersona": 100.00,
  "edadMinima": 18,
  "aceptaMenores": false,
  "limiteGrupo": 5,
  "apartadoMinutos": 5,
  "inscripcionesAbiertas": true,
  "lineasIds": []
}
```

Son valores ilustrativos, no tarifas ni edades atribuidas al cliente. El PUT devuelve la versión de **operación**, distinta de la versión de la ficha informativa. Esa versión se usa para apartar, cancelar, reprogramar o seleccionar destino.

Crear una inscripción (matrículas ilustrativas):

```json
{
  "idOperacion": "UUID_ESTABLE_DEL_APARTADO",
  "versionEvento": "VERSION_DE_OPERACION",
  "importeEsperado": 200.00,
  "numerosCliente": ["824716953", "695184237"]
}
```

El resultado incluye `version` de la **inscripción**, total, cantidad, vencimiento, estado, evento actual/original, título y fechas actuales del evento. Estados de consulta: `Apartada`, `PagoEnProceso`, `Pagada`, `PagadaEventoCancelado`, `Vencida`. El cliente conserva el UUID y el contenido al reintentar; una operación distinta no prolonga el apartado anterior de los mismos participantes.

Pago:

```json
{
  "idOperacion": "OTRO_UUID_ESTABLE_PARA_EL_INTENTO",
  "cardToken": "TOKEN_DEL_SDK",
  "email": "cliente@example.com",
  "telefono": "5555555555",
  "importeEsperado": 200.00,
  "versionInscripcion": "VERSION_DE_LA_INSCRIPCION",
  "entorno": "Sandbox"
}
```

Usar el entorno efectivo de Clip del sitio; no inferirlo del nombre Production de Vercel. `aplicado=true` confirma la inscripción pagada. Refrescar detalle para obtener la versión nueva y habilitar pases QR. Tras rechazo confirmado se puede abrir otro intento si el apartado sigue vigente. Si venció, crear un apartado nuevo después de resolver el intento anterior.

Traslado:

```json
{
  "idOperacion": "UUID_ESTABLE_DEL_TRASLADO",
  "version": "VERSION_ACTUAL_DE_INSCRIPCION",
  "eventoDestinoId": "UUID_DESTINO",
  "versionDestino": "VERSION_DE_OPERACION_DESTINO",
  "motivo": "Destino acordado con el comprador tras cancelación"
}
```

Repetir el mismo cambio devuelve su recibo histórico. Un QR previo sigue identificando al participante, pero la recepción valida su evento **actual**; no acepta el pase en el evento anterior. Ante 409, refrescar versiones/cupo e informar el motivo sin iniciar un cargo alterno.

## Persistencia, reportes y entrega

Migración `20261215160018_InscripcionesEventosV1`: configuración, vínculos de bloqueos, inscripciones, participantes, pagos y movimientos propios de eventos; cuarto destino opcional en `IntentosPagoClip`. Importes `numeric(12,2)`, claves Restrict, restricciones, índices, RLS y acceso directo revocado a `anon`/`authenticated`. Snapshots de inscripción/participantes y registros administrativos protegidos; reversión bloqueada si hay configuración, bloqueos o inscripciones.

Cupo y cobro se guardan en transacciones serializables. No se escriben pedidos ficticios ni se afectan reservas, stock o fidelidad. El reporte F31 muestra cupo para eventos configurados y conserva `null` para informativos. La consulta administrativa de operación aporta indicadores sobre todo el evento: ocupación/asistencias actuales e importe cobrado **en el evento original**, conservando la atribución del ingreso tras un traslado. Inscritos y detalle tienen rutas propias; no se añadió CSV financiero de eventos en esta versión.

No hay variables nuevas ni activación global: cada evento sigue siendo informativo hasta configurar su operación; requiere `inscripcionesAbiertas=true` para nuevas ventas. Se reutilizan credenciales, webhook y conciliación Clip existentes, sin modificarlos. Sandbox y Production mantienen inscripciones/cupo financiero separados por entorno; la configuración y los bloqueos físicos de un evento son compartidos, por lo que las pruebas deben utilizar eventos de prueba propios.

Migración aplicada en Supabase el 15 dic sin abrir ventas ni crear eventos reales. Verificación: 13 pruebas específicas aprobadas (una PostgreSQL con migración/rollback del pago/RLS), regresión 756 aprobadas y 96 opt-in omitidas; EF sincronizado, revisión sin hallazgos importantes. Concurrencia omitida por indicación de Kevin. Pendientes de entrega: publicar API e integrar pantallas por Thiago. Fuera de V1: diferencias de precio/saldos/reembolsos, cancelación ordinaria del comprador, firma responsiva, consumibles y reglas especiales no configurables. No se necesitan más respuestas de OQ-04 para probar este flujo; cambios posteriores del cliente se registran como ajustes de alcance.
