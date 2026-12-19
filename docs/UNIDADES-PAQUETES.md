# F32.3.3 · Unidades de paquetes por beneficiario · 9 dic 2026

## Alcance

Backend implementado en `dev`. Un participante puede comprar varias unidades del paquete de su reserva, todas asociadas a su beneficiario personal cuando se asigna su matrícula. Ejemplos: una persona con tres paquetes usa una sola línea; tres personas con uno usan tres líneas. La reserva sigue teniendo **un mismo tipo de paquete** y un participante por línea.

La cantidad no crea participantes, líneas ni horarios adicionales. Se conservan inicio, actividad, margen y vencimiento del apartado. Importe y consumibles se calculan en servidor por unidades. No se generan sellos ni premios; el siguiente bloque es el libro de sellos individual y su acreditación por pago. No se habilita la fidelidad anterior por QR.

Frontend de selección pendiente de Thiago. Solo se ajustó el contrato técnico de Clip para enviar el total y versión que confirmó el comprador y manejar una cotización desactualizada sin iniciar otro cargo. No se añadieron pantallas ni selectores de cantidades.

## Crear una reserva

POST `/api/reservas` y `/api/reservas/mostrador` aceptan `cantidadPaquetes` por participante:

```json
{
  "lineaId": "UUID-linea",
  "nombre": "Nombre del participante",
  "nacimiento": "2000-01-01",
  "cantidadPaquetes": 3
}
```

Si se omite, vale **uno**, incluso para clientes anteriores y reservas existentes. Cero, negativos o valores fuera de capacidad técnica: 400. No se inventa un máximo comercial: se respetan las restricciones existentes de importe decimal 12,2, total de consumibles hasta 1.500.000 y capacidad entera del total de unidades.

- `total = precioPorPersona × suma(cantidadPaquetes)`.
- `consumible.cantidadTotal = consumible.cantidadPorPersona × suma(cantidadPaquetes)`.
- Los nombres anteriores `precioPorPersona`/`cantidadPorPersona` se conservan por compatibilidad: representan el precio/composición de **una unidad de paquete**. No multiplicar nuevamente por personas en frontend.
- `cantidadParticipantes` en listados/reportes sigue contando personas/líneas, no paquetes. Para unidades usar las cantidades por participante en el detalle.

Los GET propios/administrativos y las respuestas de creación agregan `cantidadPaquetes` a cada participante. Los paquetes gratuitos, combinaciones de actividades distintas en una misma reserva y cambios en duración no forman parte de esta entrega.

## Seleccionar beneficiarios y ajustar unidades

Los PUT de [beneficiarios](BENEFICIARIOS-RESERVA.md) aceptan la cantidad opcional en cada asignación:

```json
{
  "idOperacion": "UUID-operacion",
  "version": "versionBeneficiarios-del-detalle",
  "asignaciones": [
    {
      "lineaId": "UUID-linea",
      "numeroCliente": "824716953",
      "cantidadPaquetes": 3
    }
  ]
}
```

La matrícula del ejemplo es ficticia. Se sigue enviando el lote completo: titular u otro adulto registrado, o menor vinculado al tutor titular. Se conservan las validaciones de nombre, nacimiento conocido, actividad del perfil, privacidad y permisos de F32.3.2.

Omitir `cantidadPaquetes` o enviarla null **conserva la cantidad actual**; no la vuelve a uno. Enviar un entero expresa la selección nueva. El servidor valida el lote, calcula importes y consumos de las copias de la reserva, y guarda participantes, total, consumos, versión y recibo en la misma transacción. No toma precios actuales del catálogo ni importa un total enviado por el navegador.

Se debe usar una operación nueva al cambiar selección/cantidad. El mismo ID con el mismo contenido devuelve el recibo original; cambiar cantidades dentro de un ID ya usado: 409. La versión de beneficiarios protege también las unidades; otra operación con versión antigua: 409.

Después del PUT, **recargar el detalle de la reserva** para mostrar su total vigente antes de pagar. Un replay devuelve la respuesta histórica, no una cotización nueva.

## Confirmación del importe antes de cobrar

Para reservas con varias unidades o con beneficiarios asignados, el checkout exige el importe y versión vistos por el comprador. El servidor los compara con su estado actual dentro de la transacción que inicia el pago; son condiciones de confirmación, nunca la fuente del monto a cobrar.

**Clip:** cuerpo habitual más:

```json
{
  "importeEsperado": 300.75,
  "versionReserva": "versionBeneficiarios-confirmada"
}
```

El componente actual de Clip ya envía estos campos desde el detalle. Pedidos también envían importe esperado; su versión de reserva no aplica. Los recibos anteriores sin estos campos mantienen su hash original.

**Mercado Pago, propio y mostrador:**

```text
POST /api/reservas/{id}/checkout?importeEsperado=300.75&versionReserva=UUID
POST /api/reservas/administracion/{id}/checkout?importeEsperado=300.75&versionReserva=UUID
```

Omitirlos en una reserva antigua de una unidad por persona y sin beneficiarios conserva compatibilidad. Si se proporcionan, siempre se comprueban. En una reserva nueva con varias unidades/asignaciones son obligatorios. Una cotización distinta o ausente donde se necesita: 409 **antes de crear el intento o contactar al proveedor**.

Mercado Pago fija el importe desde la reserva leída dentro de la transacción y construye la preferencia desde el pago y las unidades fijados; no usa un objeto cargado antes de abrir el pago. Clip utiliza el importe persistido del intento. Ningún proveedor cobra la cantidad de participantes como si fuera el número de paquetes.

En Clip, un 409 no se interpreta por sí solo como «no hubo cobro». Se consulta el intento existente: si lo hay, se recupera; solo cuando la API confirma que no existe se ofrece **Actualizar total** y se recarga la página. Un error/timeout ambiguo mantiene la conciliación y el bloqueo de otro cargo.

## Pago, inventario e historial

No se pueden cambiar unidades, beneficiarios, total ni composición después de iniciar un pago, incluso rechazado: las preferencias anteriores podrían seguir recibiendo operaciones. Los triggers de PostgreSQL protegen cantidad por participante, total/precio de reserva y cantidades de consumos, además de los guardas del servicio.

No se descuentan existencias al seleccionar unidades ni al pagar la reserva. La llegada sigue descontando una sola vez la `cantidadTotal` guardada de cada consumible, conforme al módulo existente y con su validación de stock. Las compras de tienda conservan su comportamiento separado.

Migración `20261209180235_UnidadesPaquetesReserva`, **aplicada en Supabase el 9 de diciembre de 2026**: columna con default uno y mínimo uno, protección de importes/consumos tras pago y ampliación del trigger de beneficiarios. No crea reservas, cobros, sellos ni movimientos. Se conserva el hash anterior de creación para una unidad por participante y el de asignación cuando omite el campo; los recibos anteriores sin cantidad se interpretan como uno.

La reversión de migración se bloquea si hay participantes con cantidades distintas de uno, para no perder cantidades históricas ni su relación con importes pagados. No ejecutar un rollback destructivo para limpiar datos de QA.

Verificado: **684 pruebas locales aprobadas**, 90 PostgreSQL omitidas en la suite general y **cuatro PostgreSQL aprobadas por separado** (unidades, reserva inicial, beneficiarios y regresión de pedido Clip). Nueve comprobaciones frontend y build Preview correctos; modelo EF sin cambios pendientes. Pruebas cubren tres unidades/una línea, mostrador, importes para ambos proveedores, cotización anterior sin cargo, compatibilidad de hashes/recibos, rollback de importes/consumos y protección tras pago. Revisión independiente sin P1/P2 abiertos. Concurrencia omitida por indicación de Kevin. No se hicieron compras ni cobros a clientes reales.

## Integración de Thiago y pendientes

Añadir cantidad en el paso existente de participantes/beneficiarios, tanto web como mostrador; enviar la selección al crear/asignar, esperar confirmación, recargar total/versión y continuar al pago. No duplicar participantes para representar tres paquetes de una persona ni ampliar el tiempo por cantidad. Mostrar unidades y precio por paquete diferenciados de personas y líneas.

Quedan para siguientes bloques: libro individual de sellos con vencimiento de seis meses, crédito desde pago confirmado, premio básico 30 y canje nuevo. El paquete de recompensa, lanzamiento/transición y vigencia de premios requieren sus definiciones antes de habilitar la fidelidad nueva.
## Tarifa CARTAQ por beneficiario

La creación de reservas web y de mostrador devuelve la cotización inicial con tarifa general. El PUT de beneficiarios vuelve a cotizar todas las unidades con las tarifas que se guardaron al crear la reserva. Para usar la tarifa CARTAQ, el paquete debe tener `precioSocioCartaq` y el titular de las unidades debe contar con una contratación activada o una vigencia histórica regularizada para el entorno de Clip. La fecha local de la actividad debe estar dentro del intervalo de vigencia, con inicio inclusivo y fin exclusivo. La membresía es individual, también para menores.

Ejemplo con una tarifa general de $100 y CARTAQ de $70. Dos unidades de una persona elegible más una unidad de un invitado suman $240 MXN.

- El GET y el PUT de beneficiarios exponen `total` y agregan `precioUnitario`, `subtotal` y `aplicaTarifaCartaq` a cada asignación. Los detalles de reserva web y administración devuelven los mismos campos por participante. `precioPorPersona` sigue identificando la tarifa general y `precioSocioInformativo`, donde se expone, identifica la tarifa CARTAQ del catálogo guardada en la reserva.
- La asignación devuelve una nueva versión. El checkout de Clip requiere el importe y la versión confirmados para reservas con beneficiarios. Un importe o versión anterior, o un entorno distinto al de la tarifa aplicada, devuelve 409 antes de crear un intento. Un reintento idempotente de asignación devuelve el recibo original. Los recibos previos a B01 pueden devolver campos nuevos nulos.
- Los cobros con tarifa CARTAQ usan Clip. Mercado Pago conserva el flujo anterior para cotizaciones generales.
- Los pagos previos se conservan con su importe original y los canjes gratuitos muestran precio y subtotal cero. Los sellos se acreditan por las unidades guardadas.

## [F36 · Extras por paquete](EXTRAS-PAQUETES.md)

El subtotal agrega los extras por cantidad a precio completo tras calcular la tarifa base o CARTAQ. Las personas con extras conservan sus unidades al asignar beneficiarios.
