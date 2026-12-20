# Premios y reserva gratuita · F32.3.5 · 10 dic 2026

Backend implementado en `dev`. Continúa desactivado por defecto; frontend nuevo por integrar por Thiago. No se activan funciones en Azure ni se configura un paquete real en esta entrega.

## Regla y trazabilidad

La configuración vigente define cuántos sellos del mismo beneficiario generan un premio personal y qué paquete se entrega (10 sellos y paquete básico 30 como configuración histórica). Se consumen primero los sellos de obtención más antigua, con ID como desempate; se conservan los sobrantes y los vencidos no cuentan. El consumo de cada lote queda enlazado al premio. El premio no desaparece cuando vence el lote de origen. No se inventó un vencimiento del premio: sigue pendiente de respuesta del cliente y debe resolverse antes de habilitarlo comercialmente.

La generación se integra con la acreditación verificada de Clip/Mercado Pago, en la misma transacción de pago/sellos/premios. Solo operaciones de escritura generan premios, nunca un GET. Pago consultado/notificado de nuevo no duplica premios. Un Administrador puede convertir sellos ya acreditados desde la ruta de generación; no introduce sellos ni cambia beneficiarios. Por protección frente a cantidades excepcionales, se generan como máximo 100 premios por beneficiario/entorno en una operación; los sellos restantes se conservan y la generación administrativa puede repetirse.

Los sellos Sandbox y comerciales se contabilizan por separado para completar premios; los premios guardan `esPrueba`. `PermitirSandbox=false` excluye generación/canje de prueba. No existe migración automática de tarjetas anteriores.

## Canje aprobado por Kevin

El cliente puede reservar para sí o para un menor a su cargo. Administrador/Recepción pueden hacerlo de forma asistida cuando el titular está en el local. El premio no se puede transferir: el beneficiario de la reserva es el titular del premio; el dueño de la reserva de un menor es su tutor.

Cada canje crea una reserva independiente de una persona, una unidad y una línea, con fecha y horario elegidos y consumibles del paquete. El total es cero, `esCanjePremio=true` y el estado de reserva es `Pagada` como estado de cobertura existente; **no se crea un PagoReserva ni una transacción de Clip/Mercado Pago**. `precioPorPersona` conserva el valor de catálogo y `total=0` identifica lo que se cobra. El detalle/lista propios y administrativos incluyen `esCanjePremio` para mostrar «Canje / Gratis» y evitar presentarlo como ingreso.

No hace falta un apartado de diez minutos porque no hay pago pendiente: selección y canje reservan la línea al confirmar, en una transacción. Consultar disponibilidad no bloquea; si alguien ocupa el turno antes de confirmar, devuelve 409 y conserva el premio sin canjear. **No crear un apartado de pago antes del canje**; cualquier apartado existente sigue bloqueando la línea.

La selección web respeta la anticipación mínima normal. Recepción usa disponibilidad de mostrador para un turno próximo sin ese mínimo; conserva horarios, intervalos, máximo de anticipación, bloqueos y disponibilidad. Nunca permite turnos ya iniciados. Si se desea un turno inmediato, se elige el próximo turno disponible del horario configurado.

La reserva se crea con los datos actuales del beneficiario y la versión vigente del paquete, validando actividad del paquete/consumibles y edad mínima. Si el nacimiento está registrado, debe coincidir; el nacimiento del tutor de un menor debe coincidir con su perfil adulto. Se conservan las validaciones de llegada, responsivas y consumo de inventario existentes. **R06.3 sigue bloqueando la admisión real hasta disponer de las responsivas**. El canje no registra llegada, no descuenta inventario prematuramente y no genera otro sello. Una ausencia no devuelve automáticamente el premio; no se añadieron cancelaciones, devoluciones ni reembolsos.

## Contrato para Thiago

Sesión/perfil activo en todas las rutas, respuestas no-store. Las consultas usan `pagina`/`tamanoPagina` y el sobre paginado habitual.

| Método y ruta | Permiso |
| --- | --- |
| `GET /api/fidelidad/paquetes/premios/yo` | Titular adulto |
| `GET /api/fidelidad/paquetes/premios/menores/{clientePersonaId}` | Tutor |
| `GET /api/administracion/fidelidad/paquetes/clientes/{clientePersonaId}/premios` | Administrador/Recepción |
| `POST /api/administracion/fidelidad/paquetes/clientes/{clientePersonaId}/premios/generacion` | Administrador; sin body, devuelve cantidad generada |
| `POST /api/fidelidad/paquetes/premios/{premioId}/canje` | Titular/tutor |
| `POST /api/administracion/fidelidad/paquetes/premios/{premioId}/canje` | Administrador/Recepción |

Premio devuelto: `id`, `clientePersonaId`, `paqueteId`, `codigoPaquete`, `nombrePaquete`, `sellosRequeridos` (valor al generar el premio), `esPrueba`, `generadoEnUtc`, `version`, `reservaId`, `canjeadoEnUtc`. `reservaId=null` significa no canjeado; el servidor decide si el canje está habilitado. No inferir disponibilidad de canje por la tarjeta de sellos ni usar el canje anterior por visitas/QR.

Cuerpo de canje:

```json
{
  "idOperacion": "UUID nuevo para este canje",
  "version": "UUID de la consulta del premio",
  "lineaId": "UUID de la línea elegida",
  "fecha": "2026-12-11",
  "hora": "11:00:00",
  "nacimiento": "2000-01-01",
  "tutorNacimiento": null
}
```

Para menores, nacimiento del menor y `tutorNacimiento` del tutor. No enviar nombres, precio, paquete ni beneficiario alternativo: los determina el servidor a partir del premio y los perfiles.

Respuesta: `{ premioId, reserva }`, donde `reserva` sigue el contrato de detalle de reservas, con `total=0`, `estado="Pagada"` y `esCanjePremio=true`. Conservar `idOperacion`, versión y body al reintentar tras un error de conexión: devuelve el recibo original sin crear otra reserva, aunque el premio ya esté canjeado. Cambiar datos usando el mismo ID devuelve 409. Usar otro ID para un premio gastado también devuelve 409. Un premio ajeno devuelve 404; Barra no tiene permiso de operación asistida.

Seleccionar turnos mediante las consultas de disponibilidad existentes, con el `paqueteId` devuelto por el premio y una persona. Después del canje refrescar sellos, premios y reservas. El saldo de sellos disminuye al generar el premio, no al reservarlo.

## Configuración y despliegue

```text
FidelidadPaquetes__PremiosHabilitados=false
FidelidadPaquetes__CanjesHabilitados=false
FidelidadPaquetes__PaquetePremioId=<UUID real del paquete básico 30>
```

Premios/canjes exigen `ModoPaquetes=true`; generación exige un ID de paquete no vacío y existente. Conservar la configuración de lanzamiento de [sellos](SELLOS-PAQUETES.md). Las banderas de obtención, generación y canje son independientes: pausar obtenciones no reactiva el sistema anterior ni obliga a perder premios. No cambiar el ID de un premio existente al cambiar configuración; el canje utiliza el paquete histórico del premio y comprueba que siga disponible.

Migración `20261210180655_PremiosYCanjesPaquetes`: tablas privadas con RLS, permisos revocados a anon/authenticated, FKs Restrict e índices únicos por premio/reserva/operación; consumo trazable, versión de premio y saldo consumido protegidos. Restricciones diferidas verifican diez sellos vigentes del mismo titular/entorno y el origen de la reserva gratis al cerrar la transacción. Recibos y fuentes históricas inmutables; reversión bloqueada con historial.

Pendientes de activación: confirmar el UUID del paquete básico 30, vigencia de premios y lanzamiento/transición; publicar API y conectar las pantallas nuevas. Sin cambios en envío de mensajes ni proveedores de pago.

## F37 · Nombre del premio y paquetes exclusivos

En el PUT de F35, `textoPremio` admite de 1 a 120 caracteres tras quitar espacios exteriores. Omitirlo, enviar null o dejarlo en blanco borra el texto. Una longitud mayor devuelve 400. GET, PUT y las tres tarjetas devuelven el valor vigente. Mostrar `textoPremio` si existe y, en su ausencia, mantener «<nombrePaquetePremio> gratis». El nombre real del paquete y los premios emitidos se conservan.

En Administración, elegir cualquier paquete activo, incluidos los marcados [soloPremio](PAQUETES.md). Consultar [disponibilidad](DISPONIBILIDAD.md) con el ID del paquete del premio emitido. Usar las mismas rutas de canje personal y asistido. Cambiar el paquete de la configuración conserva el canje de premios previos si su paquete sigue activo y válido.

Aplicar `20261220023319_F37PaquetesSoloPremio` antes de publicar. Los paquetes existentes conservan `soloPremio=false`. La reversión exige resolver antes los paquetes activos y canjes con precio cero que incumplan las restricciones anteriores.

## F35 · Configuración desde administración

GET y PUT `/api/administracion/fidelidad/configuracion`, solo Administrador activo. GET devuelve `sellosRequeridos`, `paquetePremioId` (UUID o null), `nombrePaquetePremio` (texto o null), `textoPremio` (texto o null), `premiosHabilitados`, `canjesHabilitados` y `version`. PUT recibe los mismos campos salvo `nombrePaquetePremio`, que se obtiene del catálogo. Los sellos deben ser un entero positivo; el paquete seleccionado debe estar activo y es obligatorio al habilitar premios. El modo por paquetes debe estar activo para habilitar premios o canjes. PUT devuelve configuración actualizada con nueva versión; 409 obliga a recargar y 400 indica datos inválidos.

Antes de la primera edición se conservan los valores de entorno actuales y el umbral de 10; GET devuelve versión UUID vacío. Después del primer PUT la configuración se guarda en la tabla privada `ConfiguracionPremiosPaquetes` y prevalece sobre esos valores de entorno. Los sellos y premios existentes conservan sus datos; nuevas generaciones por pago o por la ruta administrativa usan la configuración vigente y consumen el saldo disponible según las reglas existentes. Cambiar la configuración no genera premios automáticamente. El interruptor de canje aplica también a premios anteriores.

Las tres tarjetas (`GET /api/fidelidad/paquetes/yo`, `GET /api/fidelidad/paquetes/menores/{id}` y `GET /api/administracion/fidelidad/paquetes/clientes/{id}`) añaden `sellosRequeridos`, `paquetePremioId`, `nombrePaquetePremio` y `textoPremio`. Thiago puede usar esos valores en tarjeta, perfil y ficha; los interruptores continúan indicando disponibilidad efectiva.

La migración inicial de F35 es `20261219060537_ImagenEventosYConfiguracionPremios`. Aplicar también `20261219063652_ConsumosPremioConfigurables` antes de usar umbrales distintos de 10.

PostgreSQL valida al confirmar la transacción que la suma de consumos coincida con `sellosRequeridos` del premio generado. Un lote puede aportar más de 10 sellos. Cada consumo debe ser positivo y se comprueban saldo, titular, entorno y vigencia. Los cambios posteriores de configuración conservan el umbral y los canjes históricos. Si existen premios con umbral distinto de 10, la reversión de la corrección se bloquea para proteger el historial.
