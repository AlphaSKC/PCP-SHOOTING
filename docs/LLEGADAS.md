# R06.1/R06.2 · Llegadas y fidelidad · 2 dic 2026

**R06.3 · base implementada el 15 dic:** [contrato de responsivas](RESPONSIVAS-BASE.md). La llegada consulta firmas/revisiones reales de todos los participantes; exige texto oficial, identidad coincidente y evidencia íntegra. Documentos demo nunca habilitan admisión. Texto oficial y conservación siguen pendientes del cliente. Se conservan ventana horaria, pago, consumibles y ausencia. El contexto histórico de debajo sobre el adaptador pendiente queda sustituido por esta base.

## Estado

Backend preparado para localizar reservas por QR o UUID, consultar asistencia, registrar llegada dentro de la ventana configurada, consumir inventario una vez y cerrar como NoAsistio. Incluye integración transaccional de F32.2 (sellos y canjes). **Pendiente publicar API e integrar por Thiago; frontend sin modificaciones.**

**La admisión real está bloqueada por R06.3:** el adaptador `IResponsivasReserva` devuelve false mientras no exista el módulo de firmas con texto oficial y conservación definidos. No se admite una casilla enviada por el navegador como prueba de firmas ni hay bandera para omitirlas. Aceptar el reglamento actual no equivale a firmar la responsiva. Las pruebas de llegada exitosa sustituyen ese adaptador por un repositorio de firmas simulado, exclusivamente en su host de pruebas.

La dependencia externa para finalizar este bloque es la responsiva, además de publicar/conectar lo implementado. Las credenciales y el sandbox Mercado Pago siguen pendientes en R05, pero no bloquearon el desarrollo usando reservas con pago previamente confirmado. Este bloque no añade confirmaciones manuales de pago ni inventa pagos de clientes.

## Rutas

Todas requieren sesión y perfil activo; respuestas no-store. Las administrativas exigen Administrador o Recepción, también revalidados en el servicio. Barra no tiene acceso.

| Método/ruta | Uso |
| --- | --- |
| GET `/api/reservas/{id}/qr` | Solo titular. Pago confirmado obligatorio; reserva ajena: 404, impaga: 409. Devuelve `{ reservaId, contenido }`. El frontend convierte contenido en imagen QR. |
| POST `/api/reservas/administracion/leer-qr` | `{ "qr": "contenido recibido" }`. Localiza y devuelve la consulta de llegada; leer no registra asistencia. |
| GET `/api/reservas/administracion/{id}/llegada` | Búsqueda manual por UUID obtenido del listado/detalle administrativo existente. |
| POST `/api/reservas/administracion/{id}/llegada` | `{ "idOperacion": "UUID", "version": "UUID de consulta", "qr": "contenido opcional" }`. Valida y registra utilización. Actualmente 409 por responsivas pendientes si los demás requisitos se cumplen. |
| POST `/api/reservas/administracion/{id}/llegada/no-asistio` | `{ "idOperacion": "UUID", "version": "UUID de consulta" }`. Personal cierra manualmente tras la tolerancia; QR no admitido en esta acción. |

El propósito de Data Protection para reservas es `PCP.Reservas.Llegada.v1`. En las pruebas de integración, emitir y leer el QR dentro del mismo servidor de pruebas. Cada servidor genera sus propias claves temporales.

El QR contiene únicamente el UUID de reserva protegido con ASP.NET Data Protection y propósito exclusivo de llegada. No incluye nombres, correo ni firmas. No es el QR/enlace de Mercado Pago ni acredita pago por sí solo. Manipulado/otro formato: 400. Un QR de otra reserva no puede usarse para confirmar la elegida. Su lectura exige permisos operativos. Conservar las claves de Data Protection entre reinicios/instancias al configurar el despliegue; perderlas invalida QR anteriores y exige obtener otro desde la reserva. El backend no almacena el token en recibos ni auditoría de campos.

## Consulta y estados

La respuesta contiene `reservaId`, `version`, `estadoAsistencia`, `pagada`, `inicioUtc`, `desdeLlegadaUtc`, `hastaLlegadaUtc`, `responsivasCompletas`, `equipoPropioCompleto`, `bloqueo`, `registradaEnUtc`, `llegadaConQr` y `fidelidad`. Fidelidad es null en lectura y ausencia. En utilización devuelve la tarjeta del cliente, con `selloAgregado` indicando si esta llegada sumó uno.

`equipoPropioCompleto` es verdadero cuando toda declaración tiene una revisión aprobada aplicable o la reserva carece de declaraciones. Una revisión pendiente o rechazada produce 409 al registrar llegada manual o por QR. Después de declarar o revisar equipo, recargar el detalle de llegada para obtener la versión de asistencia actualizada. [Contrato de equipo propio CARTAQ](EQUIPO-PROPIO-CARTAQ.md).

Asistencia usa enums textuales **Pendiente, Utilizada, NoAsistio**, separados del estado financiero existente. Los listados/detalles propios y administrativos y el historial del cliente incluyen `estadoAsistencia`; el listado administrativo acepta además `estadoAsistencia=NoAsistio` (u otro estado). `estado=Pagada` sigue describiendo pago, incluso si no asistió. El historial administrativo añade `ultimaVisitaEnUtc`, máxima fecha de utilización real o null; no se deduce de reservas pagadas, ausencias ni ajustes de sellos.

Llegada permitida desde InicioUtc menos LlegadaAnticipadaMinutos hasta InicioUtc más ToleranciaLlegadaMinutos, ambos extremos incluidos (configuración actual: −3/+3). Ausencia solo **después** del extremo final, con pago confirmado. No se cambia el horario reservado ni se amplía la actividad por llegar tarde.

NoAsistio mantiene íntegros cobro e importe, sin reembolso, sin salida de inventario ni sello. Deja de ocupar líneas en disponibilidad y validación de mostrador, incluido el apartado asociado. Esto no crea turnos retrospectivos: se conservan las reglas existentes de anticipación. El cierre de ausencia es una acción del personal; no se incorpora un proceso automático en segundo plano. No hay reversión de utilización ni de ausencia en este alcance.

## Consumo y reintentos

Al utilizar se leen las cantidades históricas de ConsumosReserva, no la composición actual del paquete. Se valida existencia física menos apartados de alimentos antes de crear salidas. Un faltante bloquea todo con 409. Una salida por consumo tiene FK e índice único; no se duplica al reintentar. Estado, actor, fecha, versión nueva, inventario, fidelidad y recibo JSONB se confirman en una sola transacción Serializable.

IdOperacion y versión deben ser UUID no vacíos. Repetir la misma operación con mismo actor, reserva, acción, versión y modalidad QR devuelve la respuesta original, aunque luego cambie la tarjeta. Otro cuerpo/actor/destino con esa clave: 409. El contenido cifrado puede cambiar al pedir de nuevo un QR del mismo destino; después de validarlo se usa su identidad, no su texto variable, para comparar operaciones. Una versión antigua o un segundo cierre con clave distinta: 409. Operaciones fallidas no consumen la clave. Volver a consultar para obtener el estado actual después de un replay.

## F32.2

Se cuenta una visita real por utilización, incluso manual y con programa apagado. Solo la **llegada con QR**, con programa activo, añade sello al titular Cliente; máximo uno por día de `America/Cancun`, independientemente del número de líneas/participantes. Sin importación retroactiva. Una llegada manual no suma sello ni habilita premio.

Antes de sumar el sello se habilitan los premios pendientes que existían antes de esa llegada QR. El generado al completar la tarjeta en esta visita debe esperar otra visita QR. Una segunda reserva utilizada por QR el mismo día **no suma otro sello**, pero sí es otra visita real y habilita premios anteriores. No se introduce una restricción de canje por día no solicitada. Las recompensas conservan sus instantáneas de descripción/requisito.

El POST de canje existente entrega un premio habilitado por operación (más antiguo primero), registra actor/fecha y movimiento Canje, y es idempotente. No reduce los sellos ni borra el premio; desaparece del contador pendiente. La respuesta incluye `recompensaEntregada: { id, descripcion, visitasRequeridas, reservaId, entregadaEnUtc }` con los datos históricos del premio, conservados también en reintentos; no se usa el texto actual de configuración para sustituir el beneficio ganado. Requiere Cliente activo y Administrador/Recepción; no acepta ajustes como visitas ni canjea sin la siguiente utilización QR. Recompensas ya habilitadas se conservan al apagar el programa.

`llegadasIntegradas` sigue false con el adaptador actual de responsivas; `recompensasCanjeables` se calcula sobre premios habilitados y no entregados. Thiago debe distinguir ese contador de `recompensasPendientes`. Los canjes están implementados, pero los datos normales de producción todavía no pueden habilitar premios por una llegada real hasta R06.3.

## Persistencia y verificación

Migración `20261202180445_LlegadasYFidelidad` **aplicada en Supabase**: asistencia/versionado en reservas, recibos privados OperacionesAsistencia con RLS y revocación anon/authenticated, vínculo único salida/consumo, último día de sello y entrega/habilitación de premios. No convierte reservas antiguas en visitas ni crea pagos, sellos o consumos reales.

Verificación: 608 pruebas locales aprobadas, cero fallidas; 85 PostgreSQL omitidas en la suite general. Ejecutadas aparte: prueba PostgreSQL de llegada/rollback completo y migración privada; regresión de reconstrucción de reservas; regresión de fidelidad. Las pruebas PostgreSQL usan esquemas temporales verificados y no modifican reservas/inventario reales. Concurrencia omitida por indicación de Kevin.
