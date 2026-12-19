# F36 · Extras por paquete

El club configura extras genéricos, incluidas réplicas no funcionales y sus accesorios. Los precios incluyen IVA. La migración `20261219062542_ExtrasPorPaquete` crea las tablas privadas de catálogo y detalle. Cada paquete comienza sin extras.

## Catálogo

`GET /api/administracion/paquetes/{id}/extras` permite Administrador y Recepción. `PUT` exige Administrador y reemplaza la lista completa. Ambos devuelven el documento actualizado. Ejemplo de PUT con un elemento nuevo:

```json
{
  "version": "6e7c504a-809d-47dd-9c58-a78b150fa492",
  "extras": [
    {"nombre":"Accesorio","descripcion":null,"precio":25,"grupo":null,"porDefecto":false,"orden":0,"activo":true,"productoId":null}
  ]
}
```

Conservar el `id` de cada elemento existente. Omitirlo para altas. Quitar una fila elimina la opción del catálogo y conserva las selecciones históricas. La versión es la del paquete. Tras un 409 recargar el documento y revisar cambios. El límite es 100 opciones por paquete. Cada grupo activo requiere exactamente una opción predeterminada. Los precios admiten hasta dos decimales.

`GET /api/paquetes` y el detalle público incluyen `extras` activos ordenados. Los horarios de `GET /api/disponibilidad` y `GET /api/reservas/mostrador/disponibilidad` incluyen `extras: [{extraId, disponibles}]`. Un valor null indica disponibilidad ilimitada. Las opciones vinculadas al mismo producto comparten su existencia, incluso entre paquetes. Se restan unidades de reservas que se solapan con la ocupación del turno, pagadas, vigentes o con pago pendiente o en conciliación. Una ausencia libera las unidades. El préstamo no genera salidas de inventario.

## Reserva web y mostrador

En `POST /api/reservas` y `POST /api/reservas/mostrador`, enviar por participante `extras: [{extraId, cantidad}]`. Cada cantidad es un entero entre cero y el número de paquetes de esa persona. Cada grupo completa las unidades faltantes con la opción predeterminada, incluso si se omite la lista. Las opciones sin grupo son independientes. Una selección inválida devuelve 400 y la falta de existencia devuelve 409. Un reintento conserva el mismo identificador y selección.

Los detalles propio y administrativo incluyen `participantes[].extras: [{extraId, nombre, precio, cantidad, enClub}]`. El subtotal suma el precio base o CARTAQ por unidad y los extras por cantidad a precio completo. Para cambiar unidades de una persona con extras hay que volver a seleccionar el paquete. Al pagar con extras se requieren versión de reserva e importe esperado. Los canjes gratuitos quedan fuera de este flujo.

## Cobro presencial

Administrador o Recepción registra en `POST /api/reservas/administracion/{id}/extras` un cobro ya realizado con `{idOperacion, participanteId, extraId, cantidad, metodo, referencia}`. Usar UUID nuevo por operación, método `Tarjeta` o `Transferencia` y referencia obligatoria. Repetir el mismo cuerpo con el mismo actor devuelve el detalle original. La respuesta incluye `enClub: true`. Recargar la ficha tras el éxito.

Se requiere pago confirmado, asistencia pendiente y extra activo de precio positivo. Una opción de grupo puede sustituir unidades gratuitas del mismo grupo, hasta cubrir la cantidad de paquetes. Las unidades pagadas se conservan. Un conflicto de cupo, estado o reutilización de operación devuelve 409. El cobro se suma al total mostrado y al importe confirmado del reporte de reservas. El importe del pago original permanece separado.
