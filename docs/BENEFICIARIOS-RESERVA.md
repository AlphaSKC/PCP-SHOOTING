# F32.3.2 · Beneficiarios de paquetes en reservas · 8 dic 2026

## K7 · Una línea por persona

En ambos POST (`/api/reservas` y `/api/reservas/mostrador`) enviar en cada participante `numeroCliente` (cadena de nueve dígitos sin cero inicial), `clientePersonaId` (UUID de persona) o ambos para la misma identidad. Ejemplo de participante adulto:

```json
{"lineaId":"11111111-1111-4111-8111-111111111111","nombre":"Ana Pérez","nacimiento":"1990-04-21","numeroCliente":"824716953","cantidadPaquetes":2}
```

Si se identifica a alguien, identificar al grupo completo. Al crear se validan las personas y se calcula la tarifa CARTAQ en la misma operación. Usar el total y la versión devueltos para el checkout. Se conserva el POST sin identificadores para el flujo anterior de asignación posterior. En ese caso solo se puede comprobar la identidad al hacer el PUT. Los homónimos con igual fecha de nacimiento pueden ser personas distintas.

En PUT propio y administrativo, cada asignación requiere al menos uno de esos identificadores. Repetir persona en la reserva, incluso combinando UUID y matrícula, o enviar un lote incompleto devuelve 400. Usar `cantidadPaquetes` para varias unidades en una línea. Identificadores incompatibles o persona no disponible devuelven 404. Datos personales incompatibles o reutilizar la operación cambiando la identidad devuelven 409. El rechazo conserva la versión y las asignaciones anteriores. Sin migración ni cambios retroactivos.

## Alcance implementado

Cada participante de una reserva puede vincularse a una **ClientePersona** mediante su matrícula permanente de nueve dígitos: comprador, otro adulto registrado o menor vinculado al tutor titular. El pagador sigue siendo `ReservaWeb.UsuarioId`; la matrícula elegida no cambia la cuenta que paga ni da acceso a esa cuenta.

F32.3.2 añadió el vínculo de identidad sin cambiar precios/cantidades. **Actualización 9 dic, F32.3.3:** se permiten varias unidades por participante y cantidad opcional en el PUT; el servidor recalcula importe/consumibles antes de pagar. Omitir la cantidad conserva la actual. [Contrato de unidades y confirmación de cotización](UNIDADES-PAQUETES.md). No se crean líneas u horarios extra. El libro de sellos sigue pendiente.

No se generan sellos, tarjetas para menores ni recompensas. La fidelidad anterior no se ha sustituido ni habilitado; siguen pendientes los siguientes bloques de F32.3 y la responsiva oficial para admisión. Frontend sin cambios: Thiago debe integrar la selección en el paso existente de participantes.

## Rutas

Todas requieren JWT, perfil activo y `Cache-Control: no-store`.

| Método y ruta | Permisos |
| --- | --- |
| GET `/api/reservas/{id}/beneficiarios` | Titular de la reserva |
| PUT `/api/reservas/{id}/beneficiarios` | Titular de la reserva |
| GET `/api/reservas/administracion/{id}/beneficiarios` | Administrador o Recepción |
| PUT `/api/reservas/administracion/{id}/beneficiarios` | Administrador o Recepción |

Las rutas propias no permiten consultar/modificar reservas ajenas por tener rol administrativo. Para trabajo asistido usar las administrativas; Barra no tiene ese acceso. Los permisos se revalidan en el servicio.

Consultar devuelve las asignaciones actuales sin crearlas. PUT reemplaza el **lote completo** de beneficiarios; no hay altas parciales ni un endpoint para transferir sellos.

En B01 el PUT vuelve a cotizar la reserva y devuelve una nueva `version` y el `total`. Tanto el GET como el PUT incluyen `precioUnitario`, `subtotal` y `aplicaTarifaCartaq` por asignación. Tras un PUT exitoso, enviar la versión y el importe de la cotización que confirmó el comprador al checkout de Clip. [Reglas de tarifa y reintentos](UNIDADES-PAQUETES.md#tarifa-cartaq-por-beneficiario).

```json
{
  "idOperacion": "UUID-nuevo-para-esta-seleccion",
  "version": "versionBeneficiarios-devuelta-por-la-reserva",
  "asignaciones": [
    { "lineaId": "UUID-de-la-linea-del-participante", "numeroCliente": "824716953" }
  ]
}
```

La matrícula del ejemplo es ficticia; no se crean clientes ni matrículas de demostración en la BD. La selección debe cubrir exactamente las líneas de todos los participantes, una por línea, sin duplicar líneas ni personas. El máximo sigue siendo quince participantes por reserva.

Respuesta:

```json
{
  "reservaId": "UUID-reserva",
  "version": "UUID-nueva-version",
  "completos": true,
  "asignaciones": [
    { "lineaId": "UUID-linea", "clientePersonaId": "UUID-persona", "numeroCliente": "824716953" }
  ]
}
```

`clientePersonaId` identifica a la persona beneficiaria, **no** es el UUID de Supabase Auth. `completos` indica que cada participante tiene vínculo; no significa que haya pago, elegibilidad para sellos, responsiva ni autorización de acceso físico.

## Validaciones y privacidad

- Se aceptan solo personas activas con cuenta adulta activa, o menores activos cuyo tutor activo es **el titular de esta reserva**. Recepción no puede asignar un menor de otra familia por conocer su matrícula.
- El nombre coincide con el del participante, ignorando mayúsculas y espacios de los extremos. No se reescribe el nombre o nacimiento para hacer coincidir arbitrariamente a otra persona.
- Si la persona tiene nacimiento registrado, coincide con el declarado en la reserva. En adultos anteriores sin nacimiento personal se permite compatibilidad: nombre coincidente y mayoría de edad declarada en la fecha de la actividad. No es verificación documental de identidad.
- Los menores siempre tienen nacimiento registrado y deben seguir siendo menores en la fecha de la actividad; los participantes adultos deben tener al menos dieciocho años. La edad mínima de la actividad y los datos del tutor ya son validados por la creación de la reserva.
- La respuesta de asignación no devuelve nacimiento, teléfono, usuario ni tutor del beneficiario. La búsqueda de adultos conserva el contrato limitado existente de `/api/clientes/beneficiarios/{numero}`; no se crea una búsqueda pública de menores.
- Una matrícula inexistente/inactiva o un menor ajeno devuelve el mismo 404 genérico; no revela la familia a la que pertenece. Identidad incompatible: 409, sin incluir los datos correctos de la persona en el error.

## Pago, versiones e historial

Solo se escribe mientras la reserva esté vigente, no haya comenzado y **no exista ningún pago de reserva iniciado**, incluso rechazado. Esto evita mover beneficiarios mientras una preferencia o intento anterior aún pueda recibir un cobro. Reservas pagadas, utilizadas, ausentes o vencidas no se reasignan.

PUT valida todo el lote antes de modificar filas. La asignación, nueva versión y recibo se guardan juntos en una transacción Serializable. La actualización de `VersionBeneficiarios` participa en el mismo control de consistencia que los servicios de apertura de pago, sin mantener transacciones abiertas durante llamadas al proveedor.

Repetir el mismo `idOperacion`, actor, ruta propia/administrativa, reserva, versión y selección devuelve el recibo original sin volver a modificar nada, incluso si posteriormente comenzó el pago o se desactivó una persona. Reutilizarlo con otro contenido: 409. Una operación nueva con versión antigua: 409. Tras un replay, usar GET si se necesita el estado más reciente.

`ParticipantesReserva` conserva FK restrictiva a la persona y una copia de `NumeroCliente`. Desactivar el perfil no borra ni reasigna su historial. Las reservas anteriores permanecen sin beneficiario: no se atribuyen retroactivamente sus paquetes al pagador ni se generan sellos históricos.

Los GET existentes de detalle propio y administrativo añaden `versionBeneficiarios`; cada participante añade `clientePersonaId` y `numeroCliente`, ambos nullable. Son campos adicionales compatibles con el frontend actual. El flujo actual de pago no exige aún asignaciones: esa obligatoriedad se coordinará con la integración frontend y activación de las reglas nuevas de fidelidad.

## Integración para Thiago

1. Dentro del paso de participantes, seleccionar una matrícula por persona usando perfil propio, lista de menores propios o búsqueda autenticada exacta de adulto. No añadir una pantalla técnica después del pago.
2. Crear la reserva con el POST existente. Usar su `versionBeneficiarios` y las líneas reales que devuelve para enviar PUT con toda la selección.
3. **Esperar a que PUT termine antes de navegar al pago Clip.** Actualmente `ReservarApiPage.onReserved` navega directamente al detalle: insertar allí la asignación antes de `window.location.replace`, conservando operación/versión/cuerpo para reintentos. Sin esa integración aún no existe selección visible.
4. Si falla PUT, conservar la reserva y reintentar su asignación con el mismo ID; no crear otra reserva ni iniciar el pago automáticamente. No reiniciar la selección en silencio tras 409.
5. Para mostrador, usar la reserva creada para el cliente y las rutas administrativas. La condición de tutor se evalúa contra ese cliente titular, no contra el empleado que opera.

## Persistencia y verificación

Migración `20261208222601_BeneficiariosReserva`, **aplicada en Supabase el 8 de diciembre de 2026**: versión con UUID predeterminado en reservas, FK e instantánea nullable en participantes y tabla privada `OperacionesBeneficiariosReserva` con recibos JSONB, actor, hash y fecha. RLS y acceso directo revocado a anon/authenticated para la tabla nueva. Restricciones de matrícula/vínculo y trigger que bloquea reasignación tras iniciar pago y exige correspondencia entre matrícula y persona. Auditoría común por actor y campos modificados, sin volcar nacimientos en recibos.

Pruebas HTTP: titular, otro adulto, adulto anterior sin nacimiento, fecha incompatible, menores propios/ajenos, permisos, versiones, replays, bloqueo tras pago, snapshot de perfil desactivado y lote inválido sin cambios parciales. PostgreSQL: reconstrucción de migración en esquema temporal, RLS, rollback al fallar el recibo, reintento y protección por trigger después del pago. Se actualizó la prueba de migración inicial de reservas para conservar las dependencias de Clip y beneficiarios. No se ejecutan pruebas de concurrencia por indicación de Kevin.

Verificado: **672 pruebas locales aprobadas**, 89 PostgreSQL omitidas en la suite general; **dos pruebas PostgreSQL aprobadas por separado** (módulo nuevo y regresión de reservas). EF sin cambios de modelo pendientes; revisión independiente sin hallazgos P1/P2. No se hicieron asignaciones ni cobros a clientes reales.

Unidades por beneficiario implementadas en F32.3.3, por integrar en frontend. Pendientes libro de sellos con vencimiento individual, acreditación por pago, eliminación del sello anterior por QR y recompensa/canje nuevo. El paquete básico 30, lanzamiento/transición y vigencia de premios siguen en las definiciones abiertas correspondientes.
