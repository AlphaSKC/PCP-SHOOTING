# Responsivas · R06.3 y F38 · 22 dic 2026

El PDF «HOJA RESPONSIVA Y MENÚ PCP SHOOTING» trae la autorización para menores en las páginas 1 y 2. La página 3 pertenece a [la carta de alimentos](ALIMENTOS.md). El cliente confirmó que solo los menores requieren carta, firmada por su madre, padre o tutor registrado. Documentos versionados, aceptación expresa, firma dibujada por adulto/tutor, revisión, consulta/descarga privadas y conexión con llegada. **No se creó texto legal ni se publicó un documento oficial. Los textos de prueba nunca habilitan admisión.** Frontend a cargo de Thiago.

## F41 · Exención de adultos

La opción de backend `Responsivas__AdultosRequierenResponsiva` vale `false` por defecto. En JSON usar `{"Responsivas":{"AdultosRequierenResponsiva":false}}`. Reiniciar la API al cambiarla. El GET de documento activo devuelve `adultosRequierenResponsiva` junto con las selecciones. El PUT de documentos solo modifica esas selecciones. Para volver a exigir firmas de adultos configurar primero su documento oficial y coordinar el cambio con el frontend.

- Con la opción apagada, quien cumpla 18 años a más tardar en la fecha de actividad tiene `estado="NoRequiere"`, `puedeFirmar=false`, `documento=null`, `camposRequeridos=[]`. No se incluye en pendientes. La firma nueva de un adulto exento se rechaza con 409. Se conserva el historial privado.
- En una reserva pagada con participantes exclusivamente adultos, `completas=true` sin expediente. En grupos mixtos se comprueban las firmas y revisiones oficiales de todos los menores. Una carta demo, rechazada o aún sin revisar impide completar la llegada del grupo.
- La regla vigente se evalúa también para reservas previas. Siguen aplicando pago, horario y controles de equipo. Con la opción encendida se vuelve a exigir la carta adulta de F38.

## Reglas

- Administrador crea versiones inmutables de texto Markdown con código único, título, SHA-256, autor/fecha UTC. No hay PUT del contenido ni DELETE. Una corrección crea otra versión.
- `esOficial=false` permite pruebas. Una versión oficial exige `referenciaAprobacionCliente`, registrada por Administrador tras recibir la aprobación real; no es verificación externa de esa aprobación.
- Administrador selecciona un documento por tipo. La primera firma de cada tipo fija su versión en la reserva; seleccionar otra para el futuro no reescribe el pasado.
- Reserva pagada (incluido canje ya confirmado), pendiente de llegada y no terminada. Beneficiario identificado: si se exige carta a adultos, cada uno firma desde su cuenta; tutor registrado firma por sus menores. Organizador/Recepción no firman por otros adultos. Firmante con perfil personal activo, nacimiento y mayoría de edad actual; identidad del participante coincidente con su perfil/reserva.
- `acepto=true` y trazo dibujado. Lienzo lógico 600×200, 1–32 trazos, 2–512 puntos por trazo, máximo 4096 en total. Coordenadas dentro del lienzo; no PNG/SVG/HTML arbitrarios ni casilla sin firma.
- Se conservan documento exacto, identidades, edad del participante en la reserva, fecha/hora/zona, trazos, huellas SHA-256 y revisión. La normalización de coordenadas permite comprobar integridad después de guardar JSONB.
- Administrador/Recepción aprueba o rechaza cada intento; rechazo con motivo. Firma y revisión inmutables. Un rechazo permite otro intento con secuencia creciente y nuevo UUID, conservando el anterior. Reintentar mismo UUID/contenido no duplica.
- Llegada: **todos los participantes obligados** requieren su última firma válida sobre el documento oficial fijado y revisión aprobada. Demo firmada/revisada sigue incompleta. No hay bandera ni parámetro del cliente para saltar la comprobación.
- Cambiar datos relevantes invalida la firma para llegada y conserva evidencia histórica. Las reservas anteriores sin beneficiarios identificados necesitan resolver esa identidad; no se infiere que firme el comprador.
- Firmante consulta/descarga sus documentos y los firmados como tutor. Administrador/Recepción accede para revisar. Organizador solo ve avance de terceros, sin sus trazos/documentos personales. Otros participantes ven su propia familia dentro del grupo.
- Sin borrado automático ni plazo de conservación inventado. El cliente debe definir retención; evidencias consultables tras la visita por actores autorizados.

## API

Perfil activo en todas las rutas, `Cache-Control: no-store`, paginación general `pagina`/`tamanoPagina`. Sin bucket público, variables ni credenciales nuevas.

| Método y ruta | Acceso / resultado |
| --- | --- |
| `GET /api/responsivas/documento-activo` | Cuenta activa; `{ version, documento, adultos, menores, adultosRequierenResponsiva }`. Cada tipo puede ser null. El campo anterior `documento` solo representa una versión común. |
| `GET /api/administracion/responsivas/documentos` | Administrador; versiones, aprobación, autor/fecha, paginado. |
| `POST /api/administracion/responsivas/documentos` | Administrador; crea versión idempotente, devuelve `{ id, documento, referenciaAprobacionCliente, creadoEnUtc, creadoPorId }`. |
| `PUT /api/administracion/responsivas/documento-activo` | Administrador; `{ version, aplicaA, documentoId }`, 409 si cambió la selección o el tipo no coincide. |
| `GET /api/responsivas/pendientes` | Participaciones propias/de menores en reservas pagadas pendientes de llegada y no terminadas; incluye firmadas para seguimiento. Consultar estado para acciones. |
| `GET /api/reservas/{reservaId}/responsivas` | Organizador/firmantes/tutores/personal; texto, avance autorizado, capacidades, `completas` y `motivoBloqueo`. |
| `POST /api/reservas/{reservaId}/responsivas/{participanteId}/firmas` | Titular adulto/tutor correspondiente; aceptación, trazos y datos según participante. |
| `GET /api/reservas/{reservaId}/responsivas/firmas` | Historial paginado; firmante solo sus evidencias, personal todas. No expone firmas ajenas al organizador. |
| `GET /api/responsivas/firmas/{firmaId}` | Firmante o personal; documento exacto, datos, trazos, hashes y revisión. |
| `GET /api/responsivas/firmas/{firmaId}/descarga` | Mismos permisos; HTML autocontenido imprimible con texto, firma y huellas. |
| `POST /api/administracion/responsivas/firmas/{firmaId}/revision` | Administrador/Recepción; aprobación o rechazo con motivo. |
| `POST /api/administracion/responsivas/reservas/{reservaId}/documento-oficial` | Administrador; transición demo→oficial activo, conservando evidencias y exigiendo nuevas firmas/revisiones. |

Barra no administra, revisa ni accede a evidencias ajenas. Firma privada ajena: 404; sin sesión: 401. En progreso, `firmaId` solo se entrega a quien puede consultar esa evidencia.

## F38 · Integración por participante

1. Crear versiones con `aplicaA` igual a `Menores` o `Adultos` y código único global. En la plantilla de menores de Thiago enviar siempre `Menores`. No activar esa carta como formato común ni crear una versión de adultos a partir de ella. El servidor calcula la edad en la fecha de la actividad. A partir de los 18 años solo se usa la versión de adultos si la opción de F41 está activada.
2. Enviar `lugar` al crear la versión si la sede es fija (máximo 120 caracteres). Se muestra al firmar y se incorpora a la evidencia aunque se omita en la firma. Un valor distinto devuelve 400. Si se deja vacío o null, el formulario lo pide al firmar. Para cambiar una sede fija crear otra versión. Puerto Morelos aparece en el pie del PDF y no se presupone como sede.
3. Leer GET activo y usar la misma `version` para el PUT del tipo elegido. Ejemplo: `{"version":"UUID_ACTUAL","aplicaA":"Menores","documentoId":"UUID_CARTA"}`. Para desactivar solo ese tipo, enviar su `aplicaA` y `documentoId:null`. Recargar tras cada cambio. La selección es independiente y la versión de configuración compartida.
4. Consultar GET de progreso. Usar `participantes[].documento`, `puedeFirmar` y `camposRequeridos`. Para un tipo obligado, la falta de documento impide completar la llegada. En reservas mixtas el campo común `documento` puede ser null. La primera firma del otro tipo puede realizarse después de configurarlo. Una versión ya fijada tiene prioridad sobre la activa.
5. Cada descriptor contiene `clave`, `etiqueta`, `obligatorio` y `maxLength`. Ejemplo: `{"clave":"contactoEmergencia.nombre","etiqueta":"Nombre del contacto de emergencia","obligatorio":true,"maxLength":150}`. Las claves con punto indican propiedades anidadas en el JSON. Adultos solo recibe el campo de lugar cuando falta. Menores recibe además los ocho campos siguientes. Si una clave no se reconoce, detener la firma y actualizar la interfaz.

| Clave en datos | Máximo | Contenido |
|---|---:|---|
| `lugar` | 120 | Sede de la actividad si no está fijada |
| `alergiasMedicamentos` | 1000 | Alergias, padecimientos o medicamentos. Se acepta «Ninguna». |
| `parentesco` | 80 | Relación del firmante con el menor |
| `telefono` | 30 | Teléfono del tutor |
| `identificacionTipo` | 80 | Tipo de identificación oficial |
| `identificacionFolio` | 100 | Folio de identificación |
| `contactoEmergencia.nombre` | 150 | Nombre completo |
| `contactoEmergencia.telefono` | 30 | Teléfono |
| `contactoEmergencia.parentesco` | 80 | Relación con el menor |

Todos los campos devueltos son obligatorios. Datos faltantes, en blanco, demasiado largos o ajenos al esquema dan 400. Un documento equivocado o sustituido da 409. La fecha de actividad procede de la reserva y la de firma se registra en UTC. El contrato cubre una actividad por reserva.

**Compatibilidad.** `General` es el valor heredado al omitir `aplicaA` en el alta. No solicita datos adicionales y conserva las huellas anteriores. El PUT infiere el tipo de una versión indicada. Un PUT sin tipo ni documento intenta desactivar la selección común. Si las selecciones difieren se exige el tipo específico. La migración conserva la selección anterior y los expedientes previamente fijados para ambos tipos.

**Privacidad.** Los datos se guardan en JSONB dentro de la firma inmutable y forman parte de la huella de evidencia. Solo el firmante (incluido el tutor que firmó), Recepción y Administración pueden leerlos en el detalle y la descarga. No aparecen en el progreso ni en el listado del historial. Evitar datos sensibles en logs, almacenamiento del navegador, correos o motivos de rechazo. Usar datos ficticios hasta que el club defina aviso de privacidad y conservación.

## Flujo para Thiago

1. Crear inicialmente un documento **de prueba**, sin presentar el ejemplo como carta legal:

```json
{
  "idOperacion": "UUID_ESTABLE_DOCUMENTO",
  "codigoVersion": "demo-menores-1",
  "aplicaA": "Menores",
  "lugar": null,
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
  "datos": {
    "lugar": "Sede de prueba",
    "alergiasMedicamentos": "Ninguna",
    "parentesco": "Madre",
    "telefono": "5550000001",
    "identificacionTipo": "Identificación de prueba",
    "identificacionFolio": "DEMO-01",
    "contactoEmergencia": { "nombre": "Contacto de prueba", "telefono": "5550000002", "parentesco": "Tía" }
  },
  "trazos": [[{"x":10,"y":20},{"x":70,"y":80},{"x":110,"y":25}]]
}
```

Nombres, nacimiento, tutor y fechas se toman del servidor/perfil/reserva. Límite de cuerpo de documento/firma: 256 KiB. Conservar UUID y payload al reintentar; guardar `id` de respuesta. Estados: `NoRequiere`, `Pendiente`, `Firmada`, `Revisada`, `Rechazada`, `DatosCambiados`; usar `puedeFirmar`/`puedeConsultar`.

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

Solo demo→oficial por tipo antes de llegada/fin. El documento de destino determina el tipo. Se guarda cambio/actor/fecha, y las firmas previas siguen ligadas al demo original. **Los participantes del tipo afectado vuelven a aceptar, firmar y ser revisados.** Una firma demo no se convierte en consentimiento del texto oficial. Reservas fijadas a un oficial conservan su versión cuando se selecciona otro para reservas futuras.

## Descarga, persistencia y pendientes

Descarga autenticada mediante fetch con token y Blob, sin URL pública. `text/html; charset=utf-8`, `Content-Disposition: attachment`; texto/datos escapados y SVG generado desde números validados, sin scripts ni recursos remotos. Imprimible/guardable como PDF desde el navegador; **esta base no genera PDF binario en servidor**.

Migración `20261215213047_BaseResponsivasReservas`: seis tablas privadas, RLS/permisos directos revocados a `anon`/`authenticated`, secuencias/idempotencia, FK Restrict, documentos/firmas/revisiones/cambios inmutables. Expediente solo cambia demo→oficial con registro administrativo validado al cerrar transacción. Reversión bloqueada si hay documentos/evidencias/configuración. Sin plantillas legales sembradas ni borrado periódico.

Migración aplicada en Supabase el 15 dic, sin cargar documentos ni activar admisión. Verificación: 10 pruebas específicas aprobadas (una PostgreSQL: JSONB/hashes, transición demo→oficial, rollback, RLS e inmutabilidad), regresión 765 aprobadas/97 opt-in omitidas. EF sincronizado y revisión sin hallazgos importantes; concurrencia omitida por indicación de Kevin.

Aplicar `20261222192210_F38ResponsivasPorTipo` antes de publicar la API. Se bloquea la reversión cuando hay versiones tipadas, datos adicionales o documentos distintos por tipo. Pendientes del cliente: aprobación para activar la versión de menores, sede, aviso de privacidad y plazo de conservación. Pendientes de integración: publicar API y pantallas/canvas/revisión/descarga por Thiago. El mecanismo está desarrollado; se prueba con demos sin habilitar admisión real. No se añadieron firmas de eventos ni se sustituyó su registro de presencia.
