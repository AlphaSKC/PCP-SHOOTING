# F29 · Opciones por producto

Backend implementado el 30 nov 2026. Ámbito confirmado por Kevin: réplicas no funcionales y sus accesorios, incluidas piezas/accesorios de munición simulada, y ropa. Se implementa un modelo genérico de opciones comerciales; no se cargaron productos ni variantes reales del cliente.

## Configuración

Solo Administrador activo:

- GET `/api/productos/{id}/opciones` → `{ productoId, nombreOpcion, version, opciones }`.
- PUT `/api/productos/{id}/opciones` → mismo resultado actualizado.

```json
{
  "version": "uuid-obtenido-al-consultar",
  "nombreOpcion": "Acabado",
  "opciones": [
    { "sku": "DEC-MATE", "valor": "Mate", "precio": 250.00, "activa": true },
    { "sku": "DEC-BRILLO", "valor": "Brillante", "precio": 300.00, "activa": true }
  ]
}
```

UUID y datos ilustrativos. Enviar **lista completa**, máximo 100 opciones; el orden del arreglo determina `orden` desde cero. Nombre de opción hasta 40 caracteres, SKU hasta 80 y valor hasta 60. Se recortan extremos; no repetir SKU ni valores. Precio positivo, hasta dos decimales y máximo 9999999999.99. `activa` omitida equivale a true. No se envía inventario aquí.

`version` es la obtenida del GET de opciones; también se expone como `versionOpciones` en los DTO del producto. Solo para la primera configuración se puede omitir/null si todavía no tiene opciones. Una versión obsoleta devuelve 409: recargar, revisar y guardar; no sobrescribir automáticamente. SKU identifica la opción dentro de la lista: el mismo SKU conserva su UUID. Cambio de valor/precio conserva los datos originales de pedidos existentes.

Los SKU son únicos entre productos principales y opciones, incluso de otros productos. Se conserva la comparación exacta sensible a mayúsculas del catálogo anterior, sin normalizar ni cambiar SKU históricos. La base de datos lo garantiza mediante el registro privado `SkuCatalogo`, actualizado transaccionalmente por ambos tipos de entidad.

Una opción omitida se elimina solo si no tiene **ninguna** partida de pedido ni movimiento de inventario, aunque el saldo sea cero. Si tiene historial, incluirla con `activa=false`; no se elimina ni cambia su SKU histórico. No hay reasignación a otro producto.

Categorías admitidas: artículos generales de tienda (0), playeras (2) y decorativos (3). Alimentos/consumibles mantienen sus flujos actuales. Las opciones y `usaTallas` son modalidades excluyentes. Para convertir desde producto simple/tallas, todos los saldos previos deben estar en cero y no puede haber pedidos pendientes. Las tallas anteriores se conservan sin conversión automática; configurar opciones desactiva `usaTallas`. No se reparten existencias. Para volver a simple, enviar `nombreOpcion=null` y lista vacía, solo si todas las opciones se pueden eliminar sin historial.

Editar la ficha general no borra la configuración ni modifica los precios individuales: `precio` se mantiene como mínimo de opciones activas. No se puede activar `usaTallas` ni cambiar a alimentos/consumibles mientras use opciones.

## Lecturas

GET `/api/productos`, GET `/api/productos/{sku}` (SKU del padre) y GET `/api/administracion/productos` añaden:

```json
{
  "nombreOpcion": "Acabado",
  "versionOpciones": "uuid",
  "opciones": [
    { "id": "uuid", "sku": "DEC-MATE", "valor": "Mate", "precio": 250.00,
      "orden": 0, "activa": true, "existencia": 3, "agotado": false }
  ]
}
```

Público: solo opciones activas, ordenadas, precio del padre = mínimo de esas opciones y existencias vendibles = suma de las activas. Si todas están inactivas, devuelve `opciones=[]`, precio nulo y agotado. Administración devuelve también las inactivas y sus saldos físicos; si no hay activas, mantiene como precio de referencia el mínimo configurado, sin habilitar compras. Los productos simples conservan su funcionamiento con `nombreOpcion=null` y `opciones=[]`.

Los filtros de precio usan el mínimo activo; búsqueda por SKU/valor de opción activa encuentra el producto padre. Los datos de galería, categorías y marcas se conservan. El catálogo carga los saldos por lote de productos de la página, sin una consulta por cada variante.

## Inventario

GET `/api/inventario/{productoId}/opciones` → arreglo completo de opciones y saldos. Conserva la política de inventario: Administrador; Recepción limitada a alimentos, que no utilizan esta modalidad. No amplía permisos a ropa/decorativos.

POST existente `/api/inventario/{productoId}/movimientos` acepta `opcionId`:

```json
{
  "idOperacion": "uuid-nuevo",
  "opcionId": "uuid-opcion",
  "tipo": 0,
  "variacionCantidad": 3,
  "motivo": "Entrada inicial"
}
```

Debe elegirse una opción del producto; no se combina con `talla`. Cada saldo se valida independientemente y no puede quedar negativo. El reintento conserva UUID y contenido; el servidor incluye `opcionId` en la comprobación de idempotencia. Puede ajustarse una opción inactiva para conciliar su inventario. Historial por producto/general añade `opcionId`, `opcionSku` y `opcionValor` actuales; el general permite filtrar `opcionId`. Existencia general física conserva todos los movimientos, incluidas opciones inactivas; no equivale al stock vendible público.

## Pedidos y pagos

POST `/api/pedidos` acepta partidas `{ productoId, opcionId, cantidad }`. En un producto con opciones es obligatorio seleccionar una activa, perteneciente a ese padre. No puede usarse una talla simultáneamente. Se permiten partidas del mismo padre con opciones diferentes; se rechaza duplicar la misma selección.

El precio lo obtiene el servidor de la opción y guarda `opcionId`, `opcionSku`, `opcionValor`, `nombreOpcion` y precio unitario como datos históricos en el detalle. El cliente no fija el precio. La consulta propia/administrativa devuelve esos campos; los títulos del checkout y reportes distinguen la variante.

Al crear se valida saldo de esa opción; al confirmar pago se revalida y registra una sola salida por partida, con su `opcionId`. Se conservan los mecanismos transaccionales e idempotencia existentes, incluidos los del checkout/webhook. No se hicieron pagos reales ni se verificó sandbox de Mercado Pago.

**Desactivar detiene nuevas compras, no anula pedidos pendientes existentes.** Estos conservan selección y precio pactados; confirmar sigue sujeto a existencias, igual que el tratamiento anterior de ocultar productos. No se añaden cancelaciones ni reembolsos. Un pago repetido no duplica salidas. El inventario de otras variantes no compensa una opción agotada.

## Persistencia, publicación y siguientes bloques

Migración `20261130165211_OpcionesProductos` aplicada en Supabase: tabla privada `OpcionesProducto`, versión en producto con valor predeterminado para compatibilidad con inserciones anteriores, referencias compuestas que garantizan pertenencia de cada opción a su producto, datos históricos en detalles y registro privado de SKU compartidos. RLS y acceso directo revocado a `anon`/`authenticated`. Borrados Restrict; F22 retira opciones sin historial al eliminar el producto completo. Cambios auditados.

No se crean variantes automáticamente ni se migra stock real. El frontend sigue a cargo de Thiago: configurar lista con versión, selector y carrito por producto+opción, registrar stock por opción y usar los precios/agotados correspondientes. Publicar la API antes de conectar esas rutas. A01, F28 y F30 conservan su estado: no se incluyen aquí subcategorías ni importación masiva transaccional.
