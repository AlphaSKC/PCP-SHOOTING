# R04.1 · Reservaciones web

## K7 · Identificación de participantes

Web y mostrador aceptan `numeroCliente` y/o `clientePersonaId` por participante. Enviar identidades de todos o mantener la asignación posterior por PUT. Una línea por persona y varias unidades mediante `cantidadPaquetes`. [Contrato, errores y ejemplo](BENEFICIARIOS-RESERVA.md).

## F40 · Aceptación del reglamento

Tanto `POST /api/reservas` como `POST /api/reservas/mostrador` requieren `"aceptaReglamento": true` en la raíz del JSON. La omisión, null o false devuelven 400. La web lo envía tras marcar la casilla. En mostrador, el personal debe confirmar la aceptación del cliente antes de enviar el formulario. No preseleccionar la casilla ni enviar true automáticamente.

El servidor conserva el instante UTC de creación y la URL configurada en `Reservas__UrlReglamento` (predeterminada `https://pcp-shooting.vercel.app/reglamento`). Debe coincidir con el destino de `club.rulesHref`. Se valida al arrancar (HTTPS absoluta sin credenciales, máximo 2048 caracteres). Cambiarla solo afecta nuevas aceptaciones. El registro guarda la URL, sin copiar el contenido de la página. El cliente no decide la hora ni el actor.

`GET /api/reservas/administracion/{id}` añade estos campos al detalle:

| Campo | Valor |
|---|---|
| `reglamentoAceptadoPorId` | UUID de quien registró la aceptación (`CreadoPorId`). Titular en web y empleado en mostrador. `clienteId` sigue identificando al titular. |
| `reglamentoAceptadoEnUtc` | Instante de aceptación en UTC. |
| `reglamentoUrl` | URL del reglamento presentado. |

Un reintento con la misma operación y datos conserva la evidencia original. Los tres valores son null en reservas históricas sin registro y en canjes gratuitos, que usan su propia ruta. La aceptación no sustituye la [responsiva de menores](RESPONSIVAS-BASE.md). Aplicar `20261222204113_F40AceptacionReglamento` antes de publicar la API. Coordinar la actualización de mostrador con Thiago para evitar errores 400.

**F37.** Los paquetes `soloPremio` rechazan apartados (404) y ventas normales de mostrador (409 si el turno es consultable). Únicamente el [canje](PREMIOS-PAQUETES.md) permite `precioPorPersona=0`, con total cero y pago confirmado. Los canjes de paquetes comerciales mantienen el precio de referencia y total cero.

**Ampliación administrativa · 15 dic:** lista `GET /api/reservas/administracion` y detalle `GET /api/reservas/administracion/{id}` incluyen `correoCliente` (string o `null`), leído del titular actual en Supabase Auth. Solo Administrador/Recepción; no se agrega a reservas públicas/propias ni al correo de los participantes. [Contrato para Thiago](FRONTEND-CONTRATOS.md#solicitudes-de-thiago--fidelidad-y-correo-en-reservas--15-dic-2026). Sin migración ni variables nuevas.

El cliente autenticado transforma un apartado propio vigente en una reserva pendiente de pago. No se amplía el plazo: `vencePagoEnUtc` conserva `venceEnUtc` del apartado. Al vencer se devuelve `Vencida` y la disponibilidad libera las líneas mediante la expiración lógica del apartado original.

## Contrato

Todas las rutas requieren JWT y perfil activo. El propietario sale de la sesión, nunca del cuerpo de la petición.

| Método y ruta | Resultado |
| --- | --- |
| `POST /api/reservas` | 201 con la reserva y cabecera Location. |
| `GET /api/reservas/{id}` | Detalle propio; 404 para inexistente o ajena. |
| `GET /api/reservas?pagina=1&tamanoPagina=20` | Historial propio paginado, más recientes primero. |

```json
{
  "idOperacion": "UUID nuevo conservado para reintentos",
  "aceptaReglamento": true,
  "apartadoId": "UUID del apartado vigente propio",
  "participantes": [
    {
      "lineaId": "UUID de una línea del apartado",
      "nombre": "Nombre del participante",
      "nacimiento": "2000-01-01",
      "tutorNombre": null,
      "tutorNacimiento": null
    }
  ]
}
```

Cada línea apartada debe tener exactamente un participante. Máximo 15 participantes. Edad mínima: nueve años en la fecha local de la actividad. Menores de 18 requieren nombre y nacimiento de un tutor adulto. Esto captura sus datos; la responsiva y su validación pertenecen a R06.

Un mismo `idOperacion` con los mismos datos devuelve la reserva existente, incluso vencida; nunca renueva capacidad. Cambiar el apartado o los participantes bajo ese ID produce 409. Un apartado solo admite una reserva. Apartado ajeno: 404; vencido, paquete cambiado, línea desactivada o bloqueo nuevo: 409. Datos inválidos: 400. Sin sesión: 401; perfil inactivo: 403.

## Importes y datos guardados

El servidor calcula `total = precioPorPersona × participantes`; el cliente no envía precios. Se guarda copia del código, nombre, descripción, Markdown, versión del paquete, precios, consumibles por persona y totales, fecha, hora, zona y tiempos UTC. Los importes usan `numeric(12,2)`. Editar el catálogo después no modifica esa copia.

La cotización inicial usa la tarifa general. `precioSocioInformativo` conserva el precio CARTAQ fijado para el paquete. Al asignar beneficiarios, la API aplica esa tarifa por persona y unidades si su vigencia cubre la fecha local de actividad. El detalle expone `precioUnitario`, `subtotal` y `aplicaTarifaCartaq` en cada participante. [Reglas de B01](UNIDADES-PAQUETES.md#tarifa-cartaq-por-beneficiario).

## Persistencia y siguientes pasos

Tablas separadas: `ReservasWeb`, `ParticipantesReserva` y `ConsumosReserva`. Relaciones restringidas, apartado único y participante único por línea dentro de la reserva. Escritura transaccional serializable con reintentos existentes y auditoría. RLS y revocación de permisos directos para `anon`/`authenticated`; el acceso pasa por la API.

Migración `20261120203716_ReservasWebIniciales` aplicada en Supabase el 20 de noviembre de 2026. Reiniciar el backend para cargar los nuevos endpoints.

La reserva pendiente no ocupa capacidad adicional a su apartado. R05 deberá incorporar la ocupación confirmada a disponibilidad, validar el pago completo y resolver pagos tardíos antes de confirmar. Este bloque no crea pagos ni ofrece una acción para marcar una reserva pagada. R04.2 agregará la captura por Recepción para un cliente registrado, con actor separado y sin anticipación mínima web.

## R04.2 — Reservas de mostrador y consulta administrativa

`POST /api/reservas/mostrador` admite personal Recepción o Administrador con perfil activo. Requiere `aceptaReglamento=true`, cliente registrado y activo, paquete, fecha, hora, participantes y UUID `idOperacion`. El servidor calcula precios, snapshot y vencimiento configurable de pago; no requiere apartado web y conserva por separado `usuarioId` (cliente) y `creadoPorId` (empleado). La operación es idempotente por UUID y mismos empleado/datos.

El turno debe coincidir con la configuración local del club y no haber comenzado. Se permite reservar dentro de la anticipación mínima web; se respetan horario, líneas activas, bloqueos, apartados vigentes y reservas pendientes. Recepción puede asistir al cliente usando su perfil registrado, nunca la identidad del empleado.

Personal con rol Recepción o Administrador consulta `GET /api/reservas/administracion?fecha=2026-11-22&estado=PendientePago&pagina=1&tamanoPagina=20` y `GET /api/reservas/administracion/{id}`. El detalle incluye nombre/teléfono del cliente y número de línea por participante. El historial ordinario `/api/reservas` sigue limitado al propietario. El pago/checkout se incorporará en R05; hasta entonces la reserva de mostrador queda pendiente de pago por los minutos configurados.

La migración `20261122140000_ReservasMostrador` hace opcional la relación con apartado web y agrega el indicador de origen, preservando las filas actuales. **Aplicada en Supabase el 22 de noviembre de 2026.**

## Verificación

- 11 casos HTTP de R04.1: creación, copia de precios, privacidad, sesión, reintentos, correspondencia de líneas, edades/tutor, vencimiento y cambios de disponibilidad/paquete.
- Prueba PostgreSQL en esquema temporal: migración, RLS, persistencia de copias, decimales, consumibles e integridad de importes.
- Suite local: 262 aprobadas y 37 pruebas PostgreSQL omitidas por configuración; se excluyeron pruebas de concurrencia por indicación del usuario.
- Las pruebas PostgreSQL específicas se ejecutan por separado; no se afirma una ejecución completa de la suite PostgreSQL.
- R04.2, verificación del 23 nov 2026: las tres pruebas HTTP de mostrador aprobadas. Suite local: 265 aprobadas, cero fallidas y 37 PostgreSQL omitidas; concurrencia excluida por indicación del usuario. Se corrigieron el uso de transacciones con el proveedor en memoria y las expectativas de permisos y cantidad de perfiles. PostgreSQL conserva la transacción serializable; sin cambios de esquema.

## [F36 · Extras por paquete](EXTRAS-PAQUETES.md)

Web y mostrador aceptan extras por participante. El detalle distingue los cobros presenciales y el pago original.
