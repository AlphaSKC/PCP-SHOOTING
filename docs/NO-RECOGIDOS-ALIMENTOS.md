# A03 · Órdenes de alimentos no recogidas · 1 dic 2026

## Acción operativa

`POST /api/administracion/ordenes-alimentos/{id}/no-recogido`, con JWT de Administrador/Recepción/**Barra** activos y el módulo de alimentos habilitado. Sin sesión 401; Cliente/inactivo 403; módulo apagado 503. **A04, 1 dic:** Barra ya puede usar esta operación y las acciones de cocina/entrega, con permiso específico; no recibe cobro/mostrador ni permisos generales de Recepción. [Asignación y matriz de permisos](ROL-BARRA.md).

El personal declara manualmente que una orden abierta no fue recogida y decide el destino de **todas sus unidades**. Puede resolver desde Recibido, EnPreparacion o Listo, pagada o sin pagar; no se inventa un plazo automático de recogida. No se permite resolver una orden Entregada ni volver a resolver una NoRecogido. No hay cancelación por el cliente, entrega parcial ni reapertura.

```json
{
  "idOperacion": "UUID nuevo",
  "version": "UUID actual de la orden",
  "motivo": "El cliente no recogió el pedido",
  "partidas": [
    { "detalleId": "UUID de la partida de comida", "cantidadMerma": 2, "cantidadReintegrada": 0 },
    { "detalleId": "UUID de la partida de refrescos", "cantidadMerma": 0, "cantidadReintegrada": 3 }
  ]
}
```

Los UUID del ejemplo son marcadores: enviar los obtenidos al consultar la orden. El identificador es **el de la partida**, no productoId. Motivo obligatorio no blanco, hasta 500 caracteres; entre 1 y 50 partidas, todas las de esa orden exactamente una vez. Cada cantidad es un entero no negativo hasta 100 y `cantidadMerma + cantidadReintegrada` debe coincidir con la cantidad original. Se pueden dividir unidades de una misma partida entre ambos destinos.

Cantidades incompletas, excesivas, negativas, duplicadas o partidas ajenas: 400. Versión antigua, orden ya cerrada, clave reutilizada incompatible o merma que consumiría unidades ajenas/inexistentes: 409. Orden inexistente: 404. No hay cierre parcial si una partida falla.

## Inventario y pago

- **Merma:** una salida física por partida con cantidad de merma mayor que cero, ligada a `DetalleOrdenAlimentosId` y motivo identificando la orden. Comprueba que quede stock suficiente respetando los apartados de otras órdenes.
- **Reintegrar:** libera las unidades apartadas para que vuelvan a estar disponibles. **No genera una entrada física**, porque el apartado A02 nunca descontó esas unidades del saldo físico.
- Se libera todo el apartado propio al cerrar y se guardan `CantidadMerma` y `CantidadReintegrada` por partida. Las otras órdenes conservan sus apartados.

Ejemplo: físico 4, apartado propio 3, disponible 1. Si se resuelve 1 como merma y 2 como reintegradas: físico final 3, apartado propio 0, disponible 3. La disponibilidad aumenta solo por las dos unidades recuperables; no aparece stock duplicado.

Para órdenes anteriores con apartado cero, resolver tampoco crea una entrada artificial. Merma valida el saldo disponible excluyendo las reservas ajenas; reintegrar libera únicamente el apartado que realmente existía. Una pérdida física no registrada requiere revisión de inventario: no se genera stock ni se consumen apartados de terceros para cuadrar cantidades.

**El pago no cambia.** Si ya estaba confirmado se conserva fecha, método, referencia e importe íntegros; no genera reembolso ni crédito. Si estaba pendiente, conserva importe confirmado cero: no registra cobro ni deuda automática. Una orden cerrada no puede cobrar mediante la operación de Listo, entregarse ni pasar de nuevo a preparación.

## Transacción, historial y reintentos

La resolución completa, movimientos de merma, liberación de apartados, versión, estado y registro de operación/auditoría se confirman en una única transacción Serializable. Un fallo revierte todo. El índice único existente por detalle en movimientos impide otra salida por la misma partida; merma y entrega son destinos terminales excluyentes.

Conservar `idOperacion`, `version` original y cuerpo al reintentar. El hash incluye motivo recortado y decisiones ordenadas por detalleId; el orden de la lista no altera su significado. Un reintento compatible devuelve la orden sin repetir movimientos ni efectos. Cambiar decisiones, motivo, actor u orden con esa clave da 409. Una nueva clave para una orden ya NoRecogido también da 409; no vuelve a disponer de sus unidades.

Respuesta 200 usa el DTO de orden existente y agrega:

- `estado: "NoRecogido"`, `noRecogidoEnUtc` y nueva `version`.
- Por partida: `cantidadApartada: 0`, `cantidadMerma` y `cantidadReintegrada`.
- Solo consulta/respuesta **operativa**: `resueltoPorId` y `motivoNoRecogido`. En consultas del cliente de su propia orden esos dos campos son null; estado, fecha y cantidades permanecen visibles. No se expone el motivo interno al cliente.

La auditoría registra actor, fecha, entidad y campos; las cantidades/motivo quedan además en el registro persistente. Se permite cambiar categoría de productos una vez cerradas sus órdenes; no se elimina su historial ni se habilita el borrado F22 de productos con partidas históricas.

## Reporte F27

`GET /api/reportes/ordenes-alimentos` admite `estado=NoRecogido` y **`fecha=NoRecogido`**, esta última filtra/ordena por la fecha de resolución y excluye órdenes no resueltas. Conserva filtros por fecha desde inclusive/hasta exclusivo, cliente, producto y pago. Las filas añaden `noRecogidoEnUtc`, `cantidadMerma`, `cantidadReintegrada`; el CSV incorpora esas columnas al final.

Nuevas métricas globales del conjunto filtrado (no solo página):

- `unidadesMerma` y `unidadesReintegradas`.
- `valorMermaPrecioVenta`: merma × precio unitario **histórico de venta**. No es costo de insumos ni pérdida contable calculada, porque no se conoce ese costo.

Los cobros confirmados de órdenes no recogidas permanecen en `importeConfirmado`; no se reducen por merma ni reintegración. `importeEntregado` no los incluye. Las órdenes NoRecogido sin pagar **ya no suman a `importePendiente`**, porque están cerradas; continúan consultables con `pagada=false` y su valor nominal por partida. No sumar métricas de movimiento al ingreso como si fueran ventas adicionales.

## Para Thiago

En el panel de pedidos de alimentos, ofrecer «Marcar no recogido» solo en órdenes abiertas al personal autorizado. Mostrar cada producto/cantidad y permitir decidir merma/reintegración (incluyendo reparto de unidades); exigir motivo y mostrar un resumen antes de enviar el cierre completo. La decisión depende del estado físico del producto, no de una clasificación automática por categoría.

Enviar ruta/cuerpo anteriores con una clave de operación estable para reintentos. Tras éxito, recargar orden, carta e inventario; retirar acciones de preparación/cobro/entrega y mostrar el estado NoRecogido. Ante 409 recargar/revisar antes de emitir otra decisión. No inventar un pedido entregado para ocultarlo del tablero ni simular entradas de inventario desde el frontend. Actualizar filtros/etiquetas y métricas del reporte. **Frontend sin cambios en esta entrega.**

## Persistencia y publicación

Migración **`20261201155432_NoRecogidosAlimentos` aplicada en Supabase**: nuevo estado 4 y operación NoRecogido, fecha/actor/motivo en la orden, FK Restrict al actor, cantidades con default cero y restricciones de distribución. Órdenes anteriores conservan datos/pagos/apartados y no se cierran automáticamente. Mismas tablas privadas/RLS de A01, sin bucket ni secretos nuevos.

Alimentos sigue desactivado en producción. Pendiente publicar API y conectar las opciones y el rol Barra por Thiago. La pregunta de faltantes en órdenes aceptadas/pagadas y el horario conservan su estado pendiente. Esta ruta no sustituye esa definición ni activa reembolsos o sustituciones. No se hicieron órdenes, cobros ni movimientos reales del cliente para probarla.
