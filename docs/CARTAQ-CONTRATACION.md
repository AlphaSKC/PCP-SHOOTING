# CARTAQ · contratación y pago · 11 dic 2026

> **Contrato histórico. Actualización del 15 dic:** Kevin autorizó las reglas propuestas para la primera versión. Usar [CARTAQ V1](CARTAQ-V1.md): revisión presencial antes de pagar, activación automática, renovación vencida desde el pago, regularización y tarifa opcional. Se sustituyen las limitaciones de activación pendiente/Sandbox de este documento; las rutas y payloads de contratación/checkout siguen vigentes con la nueva versión tras aprobar revisión.

Backend preparado para pruebas con Clip Sandbox. Pendiente publicar e integrar por Thiago; no se realizaron cargos ni se activaron socios reales. El pago y la activación son estados separados: **pagar este contrato no otorga todavía beneficios CARTAQ**.

## Reglas implementadas

- Un plan personal anual, moneda MXN: inscripción única $3,000 y anualidad $9,000; alta $12,000, renovación anticipada $9,000.
- Beneficiario identificado mediante `ClientePersonaId`, con matrícula de nueve dígitos. Adulto: su cuenta; menor: cuenta de su tutor. Recepción/Administrador pueden preparar la contratación, pero el titular/tutor autenticado completa el pago.
- Alta: periodo propuesto desde la fecha de aprobación de Clip, convertida a America/Cancun, hasta la misma fecha del siguiente año (fin exclusivo). Renovación anticipada: desde el fin exclusivo anterior, sin perder días pagados.
- Importes calculados por servidor y confirmados por el cliente; idempotencia de contratación y de intento de pago. Un pendiente por beneficiario/entorno; reintento nuevo solo tras rechazo confirmado del anterior.
- Recarga: se publica el porcentaje confirmado del 50%; no se calcula una tarifa ni se altera inventario, porque faltan base/unidad de cobro.
- Sin cobro recurrente, productos ficticios, movimientos de inventario ni sellos/recompensas por pagar CARTAQ.

## Rutas y permisos

| Método y ruta | Acceso |
| --- | --- |
| `GET /api/cartaq/plan` | Público; cuotas, `contratacionHabilitada`, `soloPruebas`, `activacion`. |
| `GET /api/cartaq/cotizacion/{clientePersonaId}` | Titular/tutor activo; importe y contratación anterior calculados. |
| `POST /api/cartaq/contrataciones` | Titular/tutor activo. |
| `GET /api/cartaq/contrataciones` | Historial propio, incluidos menores a cargo; `pagina`, `tamanoPagina`. |
| `GET /api/cartaq/contrataciones/{id}` | Titular/tutor propietario. |
| `GET /api/administracion/cartaq/cotizacion/{clientePersonaId}` | Administrador/Recepción. |
| `POST /api/administracion/cartaq/contrataciones` | Administrador/Recepción, propietario derivado del beneficiario. |
| `GET /api/administracion/cartaq/contrataciones/{id}` | Administrador/Recepción. |
| `GET /api/administracion/cartaq/clientes/{clientePersonaId}/contrataciones` | Administrador/Recepción; paginado. |
| `POST /api/cartaq/{contratacionId}/checkout/clip` | Titular/tutor propietario; mismo checkout que reservas/pedidos. |
| `GET /api/cartaq/{contratacionId}/checkout/clip` | Último intento del propietario. |
| `GET /api/pagos/clip/{idOperacion}` | Consulta del intento propio, verificada en servidor. |

## Integración frontend pendiente

1. Obtener el plan y la cotización; mostrar los dos conceptos y el total antes de confirmar. Explicar que la activación está pendiente de definición documental; no ofrecer como socio activo.
2. Crear la contratación con UUID estable para reintentos del mismo contenido. Para renovación usar `tipoEsperado: "Renovacion"`, `importeEsperado: 9000` y `contratacionAnteriorId` devuelto por la cotización. Alta:

```json
{
  "idOperacion": "UUID_DE_LA_CONTRATACION",
  "clientePersonaId": "UUID_DEL_BENEFICIARIO",
  "tipoEsperado": "Alta",
  "importeEsperado": 12000,
  "contratacionAnteriorId": null
}
```

3. Tokenizar con el SDK de Clip; crear el intento con otro UUID estable. `versionCartaq` viene de la contratación, no de la cotización:

```json
{
  "idOperacion": "UUID_DEL_INTENTO",
  "cardToken": "TOKEN_NUEVO_DEL_SDK",
  "email": "cliente@example.com",
  "telefono": "5555555555",
  "importeEsperado": 12000,
  "versionCartaq": "VERSION_DE_LA_CONTRATACION"
}
```

4. Reutilizar la validación 3DS y consulta automática del checkout existente. El iframe no acredita el pago: la API consulta Clip y aplica el cobro. Webhook y conciliación existentes cubren también CARTAQ; ver [Clip](CLIP-CHECKOUT.md) y [webhook](CLIP-WEBHOOK.md).
5. Al recibir `aplicado: true`, consultar nuevamente la contratación y mostrar su estado. Aquí `aplicado` significa cobro registrado, **no membresía activa**. El contrato devuelve `pagoConfirmadoEnUtc` (registro local), `pagoEfectuadoEnUtc` (aprobación del proveedor), `inicioPropuesto`, `finPropuestoExclusivo` y `motivoPendiente`.

| Estado | Significado |
| --- | --- |
| `PendientePago` | Contratación creada, sin pago confirmado. |
| `PagadaPendienteActivacion` | Cobro registrado y periodo propuesto; falta implementar la activación/documentación acordada. |
| `PagadaPendienteDefinicion` | Cobro registrado, periodo sin resolver. Puede ocurrir si la aprobación cruzó el vencimiento anterior o falta una fecha válida de aprobación. |

Un 409 requiere revisar cotización/versión/situación del beneficiario; no generar otro cargo si existe un intento pendiente o ambiguo. Tras un rechazo confirmado puede usarse otro UUID de intento y otro Card Token, sobre la misma contratación. El historial no se borra.

## Configuración y migración

Nueva variable de **Azure/API**: `Cartaq__Habilitada=true` para probar, después de publicar API y aplicar `20261211165018_ContratacionPagosCartaq`. Por defecto es `false`. Reutiliza todas las variables privadas/públicas Clip ya documentadas; no agrega variables de Vercel ni expone Secret Key.

Migración aplicada a Supabase el 11 dic; no se cargaron contrataciones, pagos ni socios reales. Verificada en un esquema PostgreSQL aislado: reversión/reaplicación vacía, RLS y permisos, y fallo al guardar el contrato que revierte también pago/intento. Doce pruebas específicas aprobadas, incluida esa verificación PostgreSQL; concurrencia omitida por indicación de Kevin.

Regresión general: 732 pruebas aprobadas y 95 PostgreSQL opt-in omitidas; la nueva prueba PostgreSQL se ejecutó aparte y pasó. EF confirmó que el modelo coincide con la migración. Sin pruebas de frontend ni cargos reales al proveedor en este bloque.

Solo permite crear contrataciones y nuevos cargos cuando `ClipSandbox__Environment=Sandbox`; los demás controles Clip (`Enabled`, `CheckoutEnabled`, credenciales y origen HTTPS) siguen aplicando. Cambiar a Production no habilita cobros CARTAQ: falta cerrar activación documental. Deshabilitar la contratación impide nuevos cargos, pero no bloquea registrar una confirmación de un intento ya iniciado mientras Clip siga habilitado y en su mismo entorno.

Tablas independientes `ContratacionesCartaq` y `PagosCartaq`, FK opcional desde `IntentosPagoClip`, importes `numeric(12,2)`, restricciones e índices. RLS activado y sin acceso directo `anon`/`authenticated`; acceso mediante API. Confirmación de pago/contrato/intento en la misma transacción. La migración inversa se bloquea si existen contrataciones o intentos CARTAQ.

## Pendientes

**Cliente / OQ-02:** dónde revisar documentos, si condicionan la activación y quién la aprueba; renovación una vez vencida; tarifa base y unidad de recarga; alcance/monto de invitados. Los costos, anualidad, titularidad y 50% ya están definidos: no volver a pedirlos.

**Desarrollo posterior:** implementar revisión/activación y beneficios efectivos tras esas respuestas; regularizar membresías del flujo anterior (ligadas a pagos de tienda, sin evidencia separada de inscripción). Ese caso bloquea nuevas contrataciones para evitar cobrar de nuevo una inscripción por inferencia. Resolver técnicamente pagos sin `approved_at` válido; no es otra pregunta comercial.

Las renovaciones de estas pruebas usan el periodo **propuesto** de contratos Sandbox pagados aun pendientes de activación; no representan vigencias activas ni modifican `GET /api/membresias/vigente`. No habilitar cobros comerciales ni afirmar que basta cambiar credenciales hasta completar el flujo pendiente.
