# F27 · Reporte de órdenes de alimentos · 1 dic 2026

F44 mantiene este reporte operativo con todos los entornos. Para ingresos de producción usar [el consolidado](REPORTES.md), que separa los cobros web de Sandbox. Las órdenes vencidas aparecen en el historial sin sumar deuda.

## Dos fuentes separadas

- `GET /api/reportes/alimentos` conserva F15: partidas alimenticias de pedidos generales pagados/recogidos. No cambia su JSON, filtros ni CSV.
- **`GET /api/reportes/ordenes-alimentos`** reporta las órdenes propias de A01, incluyendo pendientes, preparación, listas y entregadas. No une ni copia registros de `/api/pedidos`.

Se utiliza una ruta propia porque el estado de cocina, el cobro, la entrega y las visitas sin cuenta no caben en el contrato anterior de pedidos. Thiago debe añadir esta fuente al panel de reportes; no se modifica el frontend en esta entrega. No sumar importes de ambos orígenes como si fueran órdenes nuevas: durante la transición una compra debe registrarse en un único flujo. La API no puede identificar dos registros independientes de la misma compra ni conciliarlos automáticamente.

Ambas rutas requieren **Administrador activo**, con JWT: 401 sin sesión, 403 Cliente/Recepción/Barra/inactivo. A04 no concede acceso a reportes a Barra. Lectura disponible aunque `Alimentos:OrdenesHabilitadas=false`; no activa escrituras, modifica inventario ni registra auditoría de cambios.

## Filtros

| Parámetro | Uso |
| --- | --- |
| `usuarioId` | UUID del cliente registrado (`ClienteId` de A01). Se conserva el nombre del filtro de reportes anteriores; no usar `clienteId` como parámetro. Excluye visitas sin cuenta al aplicarlo. |
| `productoId` | UUID del producto. Filtra partidas, no conserva las otras partidas de la orden. |
| `esMostrador` | true/false según el origen. Mostrador puede tener cliente registrado o visita sin cuenta; no equivale a cliente anónimo. |
| `estado` | PendientePago, Vencida, Recibido, EnPreparacion, Listo, Entregado, NoRecogido o CerradaPorFaltante. |
| `pagada` | true: cobro confirmado; false: sin confirmación. |
| `metodoCobro` | Tarjeta o Transferencia (histórica); excluye órdenes sin ese método registrado. |
| `fecha` | Creacion (predeterminada), Cobro, Entrega o NoRecogido (A03). Determina la fecha utilizada para filtrar **y ordenar**; excluye filas sin esa fecha. |
| `desdeUtc`, `hastaUtc` | Intervalo desde inclusive/hasta exclusivo; aceptar fechas con zona/offset. Hasta debe ser posterior a Desde. |
| `pagina`, `tamanoPagina` | Predeterminados 1 y 20; límites comunes 1–100 por página. |
| `formato` | json (predeterminado) o csv. |

Con `fecha=Cobro` solo se incluyen órdenes con `PagoConfirmadoEnUtc`; con `Entrega`, solo las que tienen `EntregadaEnUtc`, incluso sin límites de fechas. Un pedido creado ayer y cobrado hoy aparece en el reporte de cobros de hoy usando `fecha=Cobro`. No se fuerza la fecha de creación para ese caso. Conjunto ordenado por fecha elegida descendente, ID de orden y ID de partida ascendentes. No filtra por fecha local implícita; el frontend convierte el período del club a instantes con zona.

Filtros/tipos/enum/paginación inválidos: 400. Sin coincidencias: 200, datos vacíos y los tres importes en cero. Parámetros incompatibles válidos (por ejemplo `fecha=Cobro&pagada=false`) simplemente producen un conjunto vacío.

## JSON y significado de importes

```json
{
  "datos": { "elementos": [], "total": 0, "pagina": 1, "tamanoPagina": 20 },
  "importeConfirmado": 0,
  "importeEntregado": 0,
  "importePendiente": 0
}
```

Cada elemento es una **partida**, no una orden completa. `datos.total` cuenta partidas. Campos:

`id` (partida), `ordenId`, `folioOrden` (`ALI-` + primeros ocho caracteres del UUID sin guiones, mayúsculas), `clienteId` nullable, `nombreRecogida`, `esMostrador`, `productoId`, `sku`, `nombreProducto`, `creadaEnUtc`, `estado`, `pagada`, `metodoCobro` nullable, `pagoConfirmadoEnUtc` nullable, `entregadaEnUtc` nullable, `cantidad`, `precioUnitario`, `total`.

SKU, nombre y precio proceden de los **snapshots de la partida**; no del catálogo actual. Cambiar el precio/nombre, ocultar o reclasificar posteriormente el producto no reescribe este reporte. Las visitas sin cuenta se muestran con `clienteId:null` y su nombre de recogida. No se exponen notas, referencia bancaria ni datos de tarjeta.

- **ImporteConfirmado:** suma de `cantidad × precioUnitario` de las partidas filtradas cuyo cobro fue confirmado. No repite el total de la orden por cada producto. A01 admite cobro completo, sin pagos parciales.
- **ImporteEntregado:** valor de las partidas filtradas de órdenes entregadas; **se superpone con ImporteConfirmado**, no se suma a él como ingreso adicional.
- **ImportePendiente:** valor de las partidas filtradas sin cobro confirmado **y todavía abiertas**. Se excluyen Vencida, CerradaPorFaltante y NoRecogido sin pagar: su cierre no genera cobro ni deuda automática. No es ingreso recibido ni autorización para cargar al cliente.

Los tres importes se calculan sobre **todo el conjunto filtrado**, no solo la página. Si se filtra un producto, únicamente cuentan sus partidas. Las fechas determinan el conjunto: con `fecha=Cobro` el pendiente será cero; para entregas ocurridas en el período elegir `fecha=Entrega`, no inferirlo del valor Entregado bajo otra base temporal.

No es un cierre contable conciliado con banco/Mercado Pago. Son consultas separadas del estado actual de las órdenes, igual que los reportes existentes; no ofrece una exportación histórica inmutable ni un corte transaccional común entre todas las consultas ante cambios concurrentes. **A03 añade** noRecogidoEnUtc/cantidadMerma/cantidadReintegrada por fila, y unidadesMerma/unidadesReintegradas/valorMermaPrecioVenta globales; la valoración usa precio de venta histórico, no costo de insumos. CSV añade esas tres columnas al final. Cobros confirmados de no recogidos permanecen en el importe confirmado; no se reembolsan ni se cuentan como entrega. [Contrato de resolución y métricas](NO-RECOGIDOS-ALIMENTOS.md#reporte-f27). Apartados/disponibilidad se consultan en inventario.

## CSV

Misma ruta con `formato=csv`, nombre `reporte-ordenes-alimentos.csv`. Columnas: Id, OrdenId, FolioOrden, ClienteId, NombreRecogida, EsMostrador, ProductoId, Sku, NombreProducto, CreadaEnUtc, Estado, Pagada, MetodoCobro, PagoConfirmadoEnUtc, EntregadaEnUtc, Cantidad, PrecioUnitario, TotalPartida.

Exporta todas las partidas filtradas ignorando la página solicitada, hasta **10,000 filas**. Si excede el límite, rechaza con 400 y pide acotar filtros, sin truncar silenciosamente. Usa el exportador común: UTF-8, escape de comillas/comas/saltos, neutralización de fórmulas de hoja de cálculo y valores monetarios sin depender del idioma del servidor. No añade filas de resumen que parezcan partidas; las métricas se consultan en JSON.

## Estado y alcance

Sin migración, nuevas claves ni cambios en Azure. A01 permanece desactivado. Pendiente publicar API y conectar el reporte por Thiago, mostrando claramente el origen y las métricas sin duplicar ingresos. El reporte anterior continúa operativo. No se crean órdenes, cobros, entregas ni movimientos reales para esta entrega.

## Cierre por faltante · B06

El reporte admite `estado=CerradaPorFaltante` y `fecha=CierrePorFaltante`. JSON y CSV incluyen `cerradaPorFaltanteEnUtc` y `cantidadSinExistencia` por partida. Las órdenes cerradas por faltante quedan fuera del importe pendiente. Las unidades que ya no figuran en inventario se registran aparte de la merma, que sí genera una salida. [Contrato de faltantes](FALTANTES-ALIMENTOS.md)
