# B06 · Faltantes de una orden de alimentos

Una orden abierta puede tener un faltante por partida. Barra, Recepción y Administración pueden reportarlo. Solo Recepción y Administración pueden confirmar una reposición o cerrar una orden sin cobrar. La orden conserva su precio y sus apartados mientras el faltante esté abierto.

## Operaciones

Las rutas usan `POST /api/administracion/ordenes-alimentos/{id}` más el sufijo de la tabla. Requieren perfil activo y el módulo habilitado. Enviar `idOperacion` y la `version` actual junto con los campos indicados. Repetir el mismo UUID y el mismo cuerpo devuelve el estado actual sin volver a registrar la operación. Una versión anterior en una operación nueva devuelve 409.

| Sufijo | Quién | Campos adicionales |
| --- | --- | --- |
| `/faltantes` | Barra, Recepción, Administración | `detalleId`, `cantidad` de 1 a la cantidad de la partida y `motivo`. Solo un faltante abierto por partida. |
| `/faltantes/{faltanteId}/resolver` | Recepción o Administración | `motivo`. El inventario debe alcanzar para cubrir toda la partida, respetando los apartados ajenos. |
| `/cierre-por-faltante` | Recepción o Administración | `motivo` y `partidas` con `detalleId`, `cantidadMerma`, `cantidadReintegrada` y `cantidadSinExistencia` para cada partida. |

Se puede reportar en `Recibido`, `EnPreparacion` o `Listo`, incluso si ya está pagada. Con faltantes abiertos, la API devuelve 409 al intentar pasar a `Listo`, registrar cobro, entregar o cerrar como `NoRecogido`. Una orden pagada conserva el cobro y puede continuar al reponer. Si no es posible reponerla, el faltante queda abierto para atención del club.

## Cierre por faltante

Solo aplica a órdenes abiertas sin pago confirmado, con al menos un faltante abierto y con merma o unidades sin existencia en al menos una partida reportada. Cada partida debe distribuir exactamente su cantidad entre:

- `cantidadMerma`: unidades que aún constan en inventario y requieren una salida. Se registra una sola vez al cerrar.
- `cantidadReintegrada`: unidades reutilizables que se liberan del apartado. El saldo físico no aumenta.
- `cantidadSinExistencia`: unidades que ya faltan en el inventario registrado después de respetar los apartados de otras órdenes. La cantidad debe coincidir con la diferencia entre lo pedido y lo disponible para esa orden, con mínimo cero. La salida ya está reflejada en el saldo y no se registra otra.

La declaración original se conserva aunque haya recuperación parcial. El cierre cambia el estado a `CerradaPorFaltante`, libera los apartados, conserva el importe original de la orden y mantiene cero importe confirmado. Registra quién cerró, cuándo, el motivo y cómo quedó resuelta cada incidencia abierta.

## Integración con Thiago

El detalle y listado operativos agregan `tieneFaltantesAbiertos`, `faltantes`, `cerradaPorFaltanteEnUtc`, `motivoCierreFaltante` y `cantidadSinExistencia` en cada partida. El cliente ve el indicador de faltante y el estado, sin el historial interno ni el motivo del personal. Barra puede reportar y ver el estado, y conserva la restricción sobre datos de cobro.

Agregar `CerradaPorFaltante` a los mapeos de órdenes y reportes antes de habilitar la acción de cierre en frontend. El [reporte administrativo](REPORTES-ALIMENTOS.md) admite el estado `CerradaPorFaltante` y el tipo de fecha `CierrePorFaltante`. CSV y JSON incluyen la fecha de cierre y la cantidad sin existencia por partida.

La migración `20261217040925_FaltantesOrdenAlimentos` está aplicada en Supabase y figura en el historial de EF. Agrega una tabla privada para las incidencias, el estado de cierre y las columnas de resolución. Los registros B06 deben conservarse al planificar una reversión de esquema.

Validación local. Pasaron 87 pruebas de alimentos y rol Barra. EF confirmó el modelo y generó el SQL. Las pruebas de concurrencia y las pruebas opt-in de PostgreSQL quedaron fuera.
