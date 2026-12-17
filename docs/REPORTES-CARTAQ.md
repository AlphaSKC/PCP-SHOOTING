# B04 · Historial y reporte CARTAQ

## Rutas

| GET | Acceso y respuesta |
| --- | --- |
| `/api/cartaq/historial` | Cuenta activa. Devuelve una página con el historial de esa cuenta, incluidas las contrataciones que pagó como tutor. |
| `/api/reportes/cartaq` | Administrador activo. Devuelve `{ datos, importeConfirmadoProduction, importeConfirmadoSandbox }` para todo el conjunto filtrado. |
| `/api/reportes/cartaq?formato=csv` | Administrador activo. Descarga las filas filtradas en `reporte-cartaq.csv`, hasta 10 000. Si hay más devuelve 400 y pide acotar los filtros. |

Todas las consultas admiten `beneficiarioId`, `origen` (`Historica` o `ContratacionV1`), `entorno` (`Production` o `Sandbox`), `estadoPago`, `desdeUtc` inclusivo y `hastaUtc` exclusivo. Sin filtro de entorno se incluyen también históricos de entorno desconocido. Los JSON aceptan `pagina` y `tamanoPagina` (1–100). El orden es `fechaReferenciaUtc` descendente, seguido por ID y origen.

## Cómo leer las filas

- **Histórica.** Una fila por membresía del flujo anterior. `pagoId`, `pedidoId` e `importePago` identifican el pago de tienda que respaldó la vigencia. El importe histórico es referencia y queda fuera de ambos totales. El entorno se muestra si hay un intento Clip aprobado que coincide con el pedido, el identificador del pago y su importe. En los demás casos queda nulo. La fecha de referencia es la confirmación del pago o, como respaldo, la creación del pedido. Un registro anterior sin perfil personal conserva su titular y puede tener `beneficiarioId` nulo.
- **Contratación V1.** Una fila por contrato, incluso cuando aún no existe un pago. `usuarioId` identifica al pagador y `beneficiarioId` a la persona con la membresía. `pedidoId` queda nulo. Si se conoce cuándo se efectuó el pago, esa es la fecha de referencia, seguida por la confirmación y la fecha de creación del contrato. El inicio y el fin de vigencia se exponen una vez activado el contrato.
- **Regularización.** La fila histórica indica `regularizadaEnProduction` y `regularizadaEnSandbox`. Un contrato V1 que usa una regularización expone `regularizacionId` y `membresiaAnteriorId`. Así se puede seguir el vínculo con el registro original sin agregar una fila de cobro por la regularización.
- **Importes del reporte.** Cada total suma pagos V1 confirmados con fecha de confirmación, del entorno indicado y sobre todas las filas que coinciden con los filtros. Puede incluir pagos de contratos pendientes de activación. Los filtros de fechas usan la fecha de referencia de cada fila. Si se busca un corte de caja, la fecha de referencia de un contrato sin pago corresponde a su creación y ese contrato aporta cero al total.

En CSV se conservan el origen, el entorno y los vínculos. Para usar los totales de la API con paginación, leerlos del JSON. Las rutas anteriores de membresías, contrataciones, pedidos y pagos siguen disponibles para los flujos existentes.

Pasaron 69 pruebas de CARTAQ, historial, reportes y eventos. Npgsql generó el SQL de la página y los totales sin conectarse a una base de datos. EF confirmó que el modelo no requiere migración.
