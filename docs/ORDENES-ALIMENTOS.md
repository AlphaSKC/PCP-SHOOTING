# A01 · Base de órdenes de alimentos

## F44 · Pago previo con tarjeta

Aplicar `20261228235025_F44PrepagoAlimentos` antes de publicar. Se añade un destino Clip por orden con índice único para intentos no rechazados. Las órdenes existentes conservan sus estados y cobros. Down bloqueado si ya hay órdenes F44.

- Web: crear como antes. Conservar `id`, `total`, `version` y `vencePagoEnUtc`. Abrir Clip para el titular cuando `pagoEnLinea` sea true. Con prepago activo y Clip inhabilitado, el alta web devuelve 503.
- Mostrador: Recepción o Administrador comprueba la terminal y registra el total con referencia. El rol Barra no cobra. No se puede marcar manualmente una orden web de Clip ni abrir Clip para una de mostrador.
- Cocina: Barra no recibe pendientes ni vencidas en su bandeja o detalle operativo. En el panel compartido separar la cola de cobro de la de preparación. No usar `/estado` para confirmar el pago.
- Caducidad: 10 minutos desde la creación (1–60 configurables). El plazo limita iniciar Clip o registrar la terminal. Cada 30 segundos se revisan hasta 100 órdenes expiradas sin intento o solo con rechazos definitivos. Se liberan apartados sin movimiento físico y se devuelve `estado=Vencida`, `estadoPago=Vencido`. Mientras se concilia un posible cargo, conservar el apartado incluso después del plazo.

### Checkout web

`POST /api/ordenes-alimentos/{id}/checkout/clip` usa [el contrato Clip](CLIP-CHECKOUT.md) con la versión y el total exactos. Ejemplo ilustrativo sin credenciales:

```json
{
  "idOperacion": "11111111-1111-4111-8111-111111111111",
  "entorno": "Sandbox",
  "versionOrden": "22222222-2222-4222-8222-222222222222",
  "importeEsperado": 50.00,
  "cardToken": "<UUID del SDK de Clip>",
  "email": "cliente@example.test",
  "telefono": "5555555555"
}
```

Consultar `GET` en la misma ruta al regresar de 3DS o recargar. Sin intento puede responder 204. Reutilizar la misma operación y cuerpo para un reintento idéntico. Si hay intento, consultar antes de volver a cobrar. Después de rechazo definitivo, volver a leer la orden para obtener la versión actual y usar una operación y token nuevos dentro del plazo original. Un intento nuevo cambia la versión. Tras `aplicado=true`, refrescar la orden para leer `estadoPago=Confirmado`. El servidor verifica al proveedor y actualiza orden e intento en una sola transacción, también vía webhook y conciliación.

400 para método local distinto de Tarjeta o importe local incorrecto. 404 en checkout ajeno o de mostrador. 409 por plazo, importe esperado, versión, entorno, otro intento activo o transición inválida. Ante 502 o `requiereRevision=true`, consultar el intento y escalar a Administración si el resultado sigue ambiguo. No cobrar de nuevo.

## F39 · Validación al crear una orden

Si alguna partida tiene `soloMayores=true`, POST `/api/ordenes-alimentos` y POST `/api/pedidos` exigen que la persona activa asociada a la cuenta autenticada tenga una fecha de nacimiento registrada y haya cumplido 18 años en la fecha local de Cancún. La fecha procede de la cuenta. El cuerpo del pedido no puede sustituirla. Sin fecha, sin persona activa o con edad insuficiente, la API devuelve 409 y rechaza la orden completa sin apartar existencias. Se conserva la idempotencia de órdenes ya creadas.

En POST `/api/administracion/ordenes-alimentos`, el personal autorizado debe comprobar presencialmente la identificación de quien compra productos +18, incluso sin cuenta. La API no registra esa comprobación. Ver [carta](ALIMENTOS.md).

Implementada el 27 nov 2026. Este módulo separa la preparación de la confirmación de pago y de la entrega; usa productos de categoría Alimento y el inventario existentes. No incorpora Mercado Pago ni modifica sus credenciales.

## Activación y alcance

**F44 reemplaza el cobro al entregar para nuevas órdenes.** Las órdenes anteriores sin plazo conservan el cobro en Listo y las reglas de entrega, no recogidos y faltantes.

El inventario se aparta al crear. Si falta un producto ya pagado, reportar y resolver el faltante antes de entregar. Se mantiene el cobro. No se permite cerrar por faltante como impagado ni existe reembolso automático.

**Desactivado para producción por defecto:** `Alimentos:OrdenesHabilitadas=false` en appsettings. Las escrituras devuelven 503 mientras está desactivado. En pruebas controladas se activa con `Alimentos__OrdenesHabilitadas=true` (reiniciar la aplicación según el entorno). No se activó en Azure ni se modificaron User Secrets para habilitarlo.

La activación operativa requiere comprobar el recorrido con Thiago y el personal. Crear comprueba la disponibilidad y **aparta** todas las partidas en la misma transacción. Entregar usa el apartado propio y descuenta una sola vez. A03 permite cerrar como `NoRecogido` y B06 permite [gestionar un faltante y cerrar una orden sin cobrar](FALTANTES-ALIMENTOS.md). Apagar el módulo no cancela intentos en curso ni detiene los vencimientos.

La carta pública y las lecturas de órdenes siguen disponibles con sus permisos. No se exige reserva para pedir alimentos. Las órdenes web requieren cuenta activa; Recepción puede crear una orden local para un cliente registrado o para una visita sin cuenta, identificada por nombre de recogida. No hay pedidos web anónimos ni entrega en la línea de tiro.

## Rutas

### F26 · Consulta pública de habilitación · 1 dic 2026

`GET /api/ordenes-alimentos/estado` es público y no-store. Devuelve `{"habilitadas":true,"pagoEnLinea":true}` si las órdenes, el prepago y el checkout Clip están habilitados. Los indicadores no verifican credenciales ni disponibilidad bancaria.

No activa/desactiva el módulo: en Azure se mantiene la configuración actual y siguen pendientes los faltantes y la comprobación operativa antes de habilitar A01. Barra ya está implementado en A04. Si se cambia la variable del entorno, reiniciar la aplicación para que lectura y escrituras usen el mismo valor. F26 no requiere migración ni secretos nuevos.

**Para Thiago:** reemplazar el POST inválido que detecta 503/400 por este GET. Si devuelve false, mostrar solo la carta y el aviso del panel; si true, puede ofrecer el flujo de pedidos con sus permisos actuales. Un error de red no equivale a false: mostrar que no se pudo comprobar el estado. Crear/cambiar/cobrar/entregar mantienen sus validaciones y pueden rechazar una operación aunque antes se haya leído true. Sin cambios de frontend en F26; pendiente publicar API y conectar esta lectura.

Las rutas nuevas son independientes de `/api/alimentos/{sku}` para no reservar ni romper un SKU llamado `ordenes`.

| Método y ruta | Permiso y resultado |
| --- | --- |
| POST `/api/ordenes-alimentos` | Perfil activo; crea para sí mismo, devuelve 200 con la orden. |
| GET `/api/ordenes-alimentos` | Lista paginada de las órdenes propias, incluidas las creadas por mostrador para ese cliente. |
| GET `/api/ordenes-alimentos/{id}` | Solo orden propia; desconocida/ajena devuelve 404. |
| POST `/api/administracion/ordenes-alimentos` | Administrador/Recepción activos; alta de mostrador. |
| GET `/api/administracion/ordenes-alimentos` | Administrador/Recepción activos; bandeja paginada. |
| GET `/api/administracion/ordenes-alimentos/{id}` | Administrador/Recepción activos; detalle operativo. |
| POST `/api/administracion/ordenes-alimentos/{id}/estado` | Avanza a EnPreparacion o Listo. |
| POST `/api/administracion/ordenes-alimentos/{id}/cobro` | Registra el cobro local completo confirmado por el operador. |
| POST `/api/administracion/ordenes-alimentos/{id}/entrega` | Entrega y descuenta inventario una sola vez. |
| POST `/api/administracion/ordenes-alimentos/{id}/no-recogido` | A03: cierra una orden abierta con merma/reintegración por partida; Administrador/Recepción, sin modificar pago. [Cuerpo, reintentos y permisos](NO-RECOGIDOS-ALIMENTOS.md). |

**A04:** Barra puede consultar bandeja/detalle operativos y preparar, marcar Listo, entregar o resolver no recogidos. No puede crear mostrador ni cobrar; esas dos rutas siguen limitadas a Administrador/Recepción. No obtiene gestión de carta/inventario ni permisos generales de Recepción. `referenciaCobro` se oculta para Barra, incluyendo reintentos. [Contrato por rol y conexión frontend](ROL-BARRA.md). Todas las lecturas llevan `Cache-Control: no-store`. Los filtros son `pagina` (1 por defecto), `tamanoPagina` (20, máximo 100), `estado`, `pagada`, `desdeUtc` inclusivo y `hastaUtc` exclusivo sobre la fecha de creación. Orden por creación descendente y UUID como desempate. Estados, fechas y paginación inválidos devuelven 400. Respuesta paginada habitual `{ elementos, total, pagina, tamanoPagina }`.

## Alta

```json
{
  "idOperacion": "uuid-nuevo",
  "partidas": [{ "productoId": "uuid-alimento", "cantidad": 2 }],
  "notas": "Sin hielo"
}
```

Los UUID del ejemplo son marcadores: usar valores reales. Entre 1 y 50 partidas diferentes, 1–100 unidades por partida. Precio, nombre y SKU se toman del servidor y se conservan históricamente; cambios posteriores del producto no alteran la orden. No se aceptan otras categorías, productos ocultos/no vendibles/sin precio válido, cantidades duplicadas o existencias insuficientes. No hay mezcla de ropa y alimentos dentro de esta orden.

En mostrador puede enviarse `clienteId` de un perfil activo; su nombre se toma del perfil. Si se omite, `nombreRecogida` es obligatorio (máximo 150 caracteres). Notas opcionales, máximo 500 caracteres, texto plano. Un cliente web no puede elegir otra cuenta. El actor y el origen Web/Mostrador se determinan en el servidor, no desde el cuerpo.

El id de la orden coincide con `idOperacion` de alta. Repetir la misma solicitud por el mismo actor devuelve la orden existente; cambiar cliente, notas, cantidades u origen con el mismo id devuelve 409. Reordenar las partidas no cambia el significado de una solicitud. Un cambio posterior de precio o nombre no invalida el reintento original.

## Preparación, cobro y entrega

La orden devuelve `estado`, `estadoPago`, `version`, `total`, `importeConfirmado`, `metodoCobro`, `referenciaCobro`, fechas UTC y `partidas` históricas con id propio. F44 inicia en `PendientePago`, pago `Pendiente`. Se añaden `vencePagoEnUtc` y `entornoPago` (Sandbox/Production para Clip, null para terminal local o histórico).

Cada cambio requiere un UUID nuevo `idOperacion` y la `version` actual obtenida al consultar. Un reintento conserva **ambos y el resto del cuerpo original**. El servidor guarda operación/actor/huella; una repetición válida devuelve el estado actual sin repetir efectos ni retrocederlo. Reutilización incompatible o versión desactualizada devuelve 409. Id/versión vacíos devuelven 400.

```json
{
  "idOperacion": "uuid-nuevo",
  "version": "uuid-version-actual",
  "estado": "EnPreparacion"
}
```

Flujo F44: PendientePago → Recibido → EnPreparacion → Listo → Entregado. Solo el cobro confirmado habilita Recibido. No se permite saltar etapas. Vencida es terminal.

En `/cobro` de mostrador, durante PendientePago y antes de vencer. Para órdenes anteriores sin plazo, solo en Listo:

```json
{
  "idOperacion": "uuid-nuevo",
  "version": "uuid-version-actual",
  "metodo": "Tarjeta",
  "referencia": "Referencia del comprobante",
  "importe": 50.00
}
```

Solo `Tarjeta`. Las transferencias históricas siguen visibles. Importe exacto del total, sin pagos parciales ni efectivo. La referencia es obligatoria y tiene hasta 150 caracteres. **Es un registro manual del operador después de comprobar el cobro fuera de esta API:** no carga una tarjeta, no comprueba un depósito bancario ni realiza el checkout web. No almacenar números de tarjeta, contraseñas ni credenciales en referencia/notas. Confirmar el cobro marca el pago como Confirmado y no descuenta stock ni entrega automáticamente.

`/entrega` recibe solo `idOperacion` y `version`. Requiere Listo y pago completo confirmado. Comprueba todas las partidas y registra sus salidas junto con el estado Entregado, versión, fechas y auditoría en una transacción SERIALIZABLE. Si falta cualquier producto, responde 409 sin descontar parcialmente ni alterar el pago ya registrado. No se generan sustituciones, saldos ni reembolsos. Una segunda operación distinta no puede entregar una orden entregada; repetir la operación original devuelve éxito sin otro descuento.

Hasta completar el flujo no se puede cambiar la categoría de sus productos. Ocultar un producto o cambiar su precio no cancela las órdenes existentes. F22 bloquea el borrado de productos con partidas de estas órdenes, cualquiera que sea su estado.

## A02 · Apartados de inventario · 1 dic 2026

Cada partida incluye **`cantidadApartada`** en el detalle/listado de orden. Al crear una orden web o de mostrador, disponibilidad = saldo físico de movimientos − suma de CantidadApartada de todas las órdenes del producto. Si falta alguna partida, se rechaza la orden completa con 409. La operación de creación es Serializable e idempotente: repetir idOperacion no aparta de nuevo ni restaura el apartado de una orden ya entregada.

Preparar, marcar Listo y registrar cobro conservan el apartado. Cada mutación verifica saldo físico menos apartados de **otras órdenes**, para no rechazar la entrega del dueño del apartado cuando disponible para nuevas ventas sea cero. Entregar deja CantidadApartada en cero y registra las salidas físicas en la misma transacción que el estado/operación/auditoría. Con diez unidades, tres apartadas y una entrega de esas tres: antes físico 10/apartado 3/disponible 7; después físico 7/apartado 0/disponible 7. No se descuenta dos veces.

Los ajustes manuales y las ventas/pagos del flujo anterior `/api/pedidos` también descuentan apartados al validar disponibilidad; no pueden consumir las unidades reservadas. Esto incluye confirmaciones procesadas por Mercado Pago mediante el servicio común. La importación F30 no admite alimentos y no modifica estos saldos. No se protegen frente a pérdidas físicas no registradas ni escritura administrativa directa fuera de la API: si se detecta un faltante al continuar, responde 409, conserva el pago/orden y exige revisión; no inventa sustituciones ni reembolsos.

### Lecturas para frontend

- `/api/alimentos`, su detalle y el catálogo público reutilizado muestran `existencia` **disponible para nuevos pedidos** y `agotado` acorde al apartado. No cambian campos ni rutas.
- `/api/inventario` y `/api/reportes/inventario` conservan `existencia` **física**, y añaden `apartada` y `disponible`. El CSV de inventario añade esas dos columnas al final. Filtros ConExistencias/BajoMinimo y las alertas conservan su significado de saldo físico; no cambian silenciosamente a disponibilidad.
- `/api/inventario/{id}/existencia` mantiene su número de existencia física; los movimientos siguen mostrando únicamente entradas/salidas/ajustes físicos. Un apartado no se presenta como salida ni como cobro.
- La orden añade `cantidadApartada` por partida (cero tras entrega); permisos actuales conservados. El frontend debe distinguir estos saldos y recargar la carta/inventario tras operar; no se modificó frontend aquí.

### Migración, órdenes anteriores y límites

Migración **`20261201154233_ApartadosInventarioAlimentos` aplicada en Supabase**: campo entero con valor predeterminado cero, CHECK entre cero y Cantidad e índice por producto con apartados positivos. Tablas, RLS y permisos privados de A01 conservados. Sin nuevos secretos/bucket.

Las órdenes anteriores conservan sus partidas con apartado cero; **no se asigna stock automáticamente ni se inventan movimientos para órdenes antiguas**. Al avanzar estado, cobrar o entregar se intenta conseguir el apartado completo en esa transacción. Si no alcanza devuelve 409 sin confirmar el cobro ni avanzar. Antes de habilitar el módulo, revisar órdenes abiertas anteriores y coordinar la publicación de todos los escritores de stock; una API antigua no conoce esta protección.

No hay vencimiento automático del apartado ni cancelación por el cliente. **A03 agrega resolución de no recogidos, merma y reintegración** mediante su operación validada, no edición directa de cantidades. Ocultar un producto o apagar A01 no libera apartados. F27 expone las métricas comerciales y las unidades resueltas, sin registrar apartados como venta ni merma. El módulo sigue apagado para producción.

## Persistencia y límites de la entrega

Entidades en Persistence/Models: `OrdenAlimentos`, `DetalleOrdenAlimentos`, `OperacionOrdenAlimentos`. Relaciones Restrict, totales/precios decimal(12,2), comprobaciones de estado/pago/entrega y UUID de versión. `MovimientoInventario.DetalleOrdenAlimentosId` es nullable para conservar los movimientos existentes, con FK e índice único para evitar dos descuentos de la misma partida. Las tablas nuevas tienen RLS y permisos directos revocados para `anon` y `authenticated`. Auditoría por solicitud, actor, entidad y campos.

Migración `20261128030835_BaseOrdenesAlimentos` aplicada en Supabase. No se crearon órdenes, cobros ni consumos reales. El flujo se comprobó con perfiles de prueba y PostgreSQL en esquemas aislados.

**El flujo anterior de `/api/pedidos` permanece separado:** sigue admitiendo sus ventas alimenticias existentes y descuenta al confirmar pago. Este desarrollo no migra pedidos antiguos ni redirige el carrito automáticamente. Antes de activar A01, Thiago/equipo deben conectar alimentos a las rutas nuevas y acordar la transición de pedidos anteriores/mixtos, evitando crear la misma compra en ambos sistemas.

El reporte F15 `/api/reportes/alimentos` sigue incluyendo solo partidas alimenticias de pedidos generales. **F27, 1 dic: implementado un reporte propio `/api/reportes/ordenes-alimentos`**, con cobros, entregas, pendientes, snapshots, filtros y CSV; A03 añade no recogidos, unidades de merma/reintegradas y valoración de merma a precio de venta histórico. [Contrato y significado de totales](REPORTES-ALIMENTOS.md). No une ni duplica ambos flujos; Thiago debe conectar la fuente y sus métricas. No se da por completo el módulo comercial de alimentos. Siguen pendientes: pago online, resolución de faltantes, horarios/subcategorías y política visible. Apartados/disponibilidad se exponen en inventario. Rol Barra implementado en A04, por conectar en frontend; no se modificó frontend en estos bloques.
