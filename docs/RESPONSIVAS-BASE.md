# Responsivas · base de backend · 15 dic 2026

R06.3: base autorizada por Kevin mientras llega el texto oficial del cliente. Documentos versionados, aceptación expresa, firma dibujada por adulto/tutor, revisión, consulta/descarga privadas y conexión con llegada. **No se creó texto legal ni se publicó un documento oficial. Los textos de prueba nunca habilitan admisión.** Frontend a cargo de Thiago.

## Reglas

- Administrador crea versiones inmutables de texto Markdown con código único, título, SHA-256, autor/fecha UTC. No hay PUT del contenido ni DELETE. Una corrección crea otra versión.
- `esOficial=false` permite pruebas. Una versión oficial exige `referenciaAprobacionCliente`, registrada por Administrador tras recibir la aprobación real; no es verificación externa de esa aprobación.
- Administrador selecciona el documento activo con versión de concurrencia. `documentoId=null` detiene nuevos expedientes. La primera firma fija la versión a su reserva; seleccionar otra para el futuro no reescribe el pasado.
- Reserva pagada (incluido canje ya confirmado), pendiente de llegada y no terminada. Beneficiario identificado: cada adulto firma desde su cuenta; tutor registrado firma por sus menores. Organizador/Recepción no firman por otros adultos. Firmante con perfil personal activo, nacimiento y mayoría de edad actual; identidad del participante coincidente con su perfil/reserva.
- `acepto=true` y trazo dibujado. Lienzo lógico 600×200, 1–32 trazos, 2–512 puntos por trazo, máximo 4096 en total. Coordenadas dentro del lienzo; no PNG/SVG/HTML arbitrarios ni casilla sin firma.
- Se conservan documento exacto, identidades, edad del participante en la reserva, fecha/hora/zona, trazos, huellas SHA-256 y revisión. La normalización de coordenadas permite comprobar integridad después de guardar JSONB.
- Administrador/Recepción aprueba o rechaza cada intento; rechazo con motivo. Firma y revisión inmutables. Un rechazo permite otro intento con secuencia creciente y nuevo UUID, conservando el anterior. Reintentar mismo UUID/contenido no duplica.
- Llegada: **todos** los participantes requieren su última firma válida sobre el documento oficial fijado y revisión aprobada. Demo firmada/revisada sigue incompleta. No hay bandera ni parámetro del cliente para saltar la comprobación.
- Cambiar datos relevantes invalida la firma para llegada y conserva evidencia histórica. Las reservas anteriores sin beneficiarios identificados necesitan resolver esa identidad; no se infiere que firme el comprador.
- Firmante consulta/descarga sus documentos y los firmados como tutor. Administrador/Recepción accede para revisar. Organizador solo ve avance de terceros, sin sus trazos/documentos personales. Otros participantes ven su propia familia dentro del grupo.
- Sin borrado automático ni plazo de conservación inventado. El cliente debe definir retención; evidencias consultables tras la visita por actores autorizados.

## API

Perfil activo en todas las rutas, `Cache-Control: no-store`, paginación general `pagina`/`tamanoPagina`. Sin bucket público, variables ni credenciales nuevas.

| Método y ruta | Acceso / resultado |
| --- | --- |
| `GET /api/responsivas/documento-activo` | Cuenta activa; `{ version, documento }`, documento null sin configuración. |
| `GET /api/administracion/responsivas/documentos` | Administrador; versiones, aprobación, autor/fecha, paginado. |
| `POST /api/administracion/responsivas/documentos` | Administrador; crea versión idempotente, devuelve `{ id, documento, referenciaAprobacionCliente, creadoEnUtc, creadoPorId }`. |
| `PUT /api/administracion/responsivas/documento-activo` | Administrador; `{ version, documentoId }`, 409 si cambió. |
| `GET /api/responsivas/pendientes` | Participaciones propias/de menores en reservas pagadas pendientes de llegada y no terminadas; incluye firmadas para seguimiento. Consultar estado para acciones. |
| `GET /api/reservas/{reservaId}/responsivas` | Organizador/firmantes/tutores/personal; texto, avance autorizado, capacidades, `completas` y `motivoBloqueo`. |
| `POST /api/reservas/{reservaId}/responsivas/{participanteId}/firmas` | Titular adulto/tutor correspondiente; aceptación y trazos. |
| `GET /api/reservas/{reservaId}/responsivas/firmas` | Historial paginado; firmante solo sus evidencias, personal todas. No expone firmas ajenas al organizador. |
| `GET /api/responsivas/firmas/{firmaId}` | Firmante o personal; documento exacto, datos, trazos, hashes y revisión. |
| `GET /api/responsivas/firmas/{firmaId}/descarga` | Mismos permisos; HTML autocontenido imprimible con texto, firma y huellas. |
| `POST /api/administracion/responsivas/firmas/{firmaId}/revision` | Administrador/Recepción; aprobación o rechazo con motivo. |
| `POST /api/administracion/responsivas/reservas/{reservaId}/documento-oficial` | Administrador; transición demo→oficial activo, conservando evidencias y exigiendo nuevas firmas/revisiones. |

Barra no administra, revisa ni accede a evidencias ajenas. Firma privada ajena: 404; sin sesión: 401. En progreso, `firmaId` solo se entrega a quien puede consultar esa evidencia.

## Flujo para Thiago

1. Crear inicialmente un documento **de prueba**, sin presentar el ejemplo como carta legal:

```json
{
  "idOperacion": "UUID_ESTABLE_DOCUMENTO",
  "codigoVersion": "demo-1",
  "titulo": "Responsiva de demostración",
  "textoMarkdown": "DOCUMENTO DE PRUEBA. Texto pendiente del cliente; no habilita admisión.",
  "esOficial": false,
  "referenciaAprobacionCliente": null
}
```

2. Seleccionar mediante PUT activo con `version` de GET activo (Guid vacío antes de la primera selección) y `documentoId`. Las reservas ya firmadas usan su versión fijada, no necesariamente la selección global actual.
3. Tras pagar, cada adulto accede por su participación o enlace a la reserva; tutor ve sus menores. Leer el texto y las capacidades del progreso. Renderizar Markdown sin HTML crudo. Normalizar canvas a 600×200 y enviar el trazo **dibujado por el usuario**, no puntos precargados:

```json
{
  "idOperacion": "UUID_ESTABLE_FIRMA",
  "documentoId": "UUID_DOCUMENTO_LEIDO",
  "acepto": true,
  "trazos": [[{"x":10,"y":20},{"x":70,"y":80},{"x":110,"y":25}]]
}
```

Nombres, nacimiento, tutor y fechas se toman del servidor/perfil/reserva. Límite de cuerpo de documento/firma: 256 KiB. Conservar UUID y payload al reintentar; guardar `id` de respuesta. Estados: `Pendiente`, `Firmada`, `Revisada`, `Rechazada`, `DatosCambiados`; usar `puedeFirmar`/`puedeConsultar`.

4. Personal consulta evidencia y revisa:

```json
{
  "idOperacion": "UUID_ESTABLE_REVISION",
  "aprobada": false,
  "motivo": "Firma ilegible; se solicita otro intento"
}
```

Con `aprobada=true`, motivo opcional. Solo se revisa el último intento de la versión vigente en la reserva; una corrección no modifica la revisión anterior. Rechazo: volver a dibujar con otro UUID, conservando historial.
5. Refrescar progreso y consulta de llegada existente. R06 ya comprueba evidencias reales; conserva ventana horaria, pago, consumibles y duplicados. Disponibilidad informada a fidelidad requiere texto oficial activo. Demo no habilita llegada aunque todas las revisiones digan aprobadas.

## Transición al texto oficial

Al recibir el texto aprobado, Administrador crea **otra versión** con `esOficial=true`, referencia real, y la selecciona activa. No promover ni editar el demo. Para reservas con expediente demo:

```json
{
  "idOperacion": "UUID_ESTABLE_CAMBIO",
  "documentoId": "UUID_OFICIAL_ACTIVO"
}
```

Solo demo→oficial, una vez por reserva antes de llegada/fin. Se guarda cambio/actor/fecha, y las firmas previas siguen ligadas al demo original. **Todos vuelven a aceptar, firmar y ser revisados.** Una firma demo no se convierte en consentimiento del texto oficial. Reservas fijadas a un oficial conservan su versión cuando se selecciona otro para reservas futuras.

## Descarga, persistencia y pendientes

Descarga autenticada mediante fetch con token y Blob, sin URL pública. `text/html; charset=utf-8`, `Content-Disposition: attachment`; texto/datos escapados y SVG generado desde números validados, sin scripts ni recursos remotos. Imprimible/guardable como PDF desde el navegador; **esta base no genera PDF binario en servidor**.

Migración `20261215213047_BaseResponsivasReservas`: seis tablas privadas, RLS/permisos directos revocados a `anon`/`authenticated`, secuencias/idempotencia, FK Restrict, documentos/firmas/revisiones/cambios inmutables. Expediente solo cambia demo→oficial con registro administrativo validado al cerrar transacción. Reversión bloqueada si hay documentos/evidencias/configuración. Sin plantillas legales sembradas ni borrado periódico.

Migración aplicada en Supabase el 15 dic, sin cargar documentos ni activar admisión. Verificación: 10 pruebas específicas aprobadas (una PostgreSQL: JSONB/hashes, transición demo→oficial, rollback, RLS e inmutabilidad), regresión 765 aprobadas/97 opt-in omitidas. EF sincronizado y revisión sin hallazgos importantes; concurrencia omitida por indicación de Kevin.

Pendientes del cliente: texto oficial aprobado y plazo de conservación. Pendientes de integración: publicar API y pantallas/canvas/revisión/descarga por Thiago. El mecanismo está desarrollado; se prueba con demos sin habilitar admisión real. No se añadieron firmas de eventos ni se sustituyó su registro de presencia.
