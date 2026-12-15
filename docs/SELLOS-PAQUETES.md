# Sellos por paquetes pagados · F32.3.4

Implementado en backend el 9 dic 2026, en `dev`; migración aplicada en Supabase y publicación/integración de la tarjeta confirmadas por Thiago en el roadmap. Desactivado por defecto en el repositorio. El 10 dic F32.3.5 añadió [premios y reserva gratuita](PREMIOS-PAQUETES.md), con banderas independientes todavía apagadas; consultar ese contrato para el canje.

Cada unidad de paquete pagada acredita un sello a su beneficiario, no necesariamente a quien paga. Una reserva con tres unidades para la misma persona acredita tres; personas distintas conservan saldos distintos. Los menores tienen saldo propio consultable por su tutor.

## Obtención y vencimiento

Clip y Mercado Pago invocan la acreditación después de verificar un pago completo de reserva. La confirmación local, reserva y sellos comparten una transacción. Un fallo revierte el conjunto local; se reconcilia consultando el pago existente, sin crear otro cargo. La clave de acreditación es el pago; reserva y participante tienen restricciones únicas para impedir créditos repetidos.

Las unidades obtenidas juntas por un participante se almacenan en un lote con cantidad, beneficiario, número de cliente y paquete históricos. Cada lote vence seis meses calendario después de su obtención, a la misma hora de America/Cancun. Los meses cortos ajustan al último día disponible. Las adquisiciones posteriores tienen su propio vencimiento. La consulta calcula vencidos sin eliminar historial. Desde F32.3.5, `consumidos` refleja sellos convertidos en premios con trazabilidad; no se acepta un consumo arbitrario indicado por frontend.

Al abrir el pago se guarda `AcreditaSellosPaquetes`, calculado exclusivamente por backend tras validar beneficiarios. Pagos abiertos con el programa apagado o antes del lanzamiento conservan `false`: pueden confirmarse después sin exigir nuevas asignaciones ni generar sellos retroactivos. Pagos históricos quedan excluidos. `EsPrueba` se guarda desde la configuración del proveedor; pruebas excluidas por defecto. No se acreditan pedidos de tienda, alimentos, eventos o membresías.

## Configuración de despliegue

Valores por defecto:

```text
FidelidadPaquetes__ModoPaquetes=false
FidelidadPaquetes__Habilitado=false
FidelidadPaquetes__PermitirSandbox=false
```

`InicioUtc` debe configurarse con la fecha/hora UTC del lanzamiento acordado. Habilitar exige `ModoPaquetes=true` y `InicioUtc`. Para pruebas aisladas puede usarse `PermitirSandbox=true`; esos créditos conservan su marca de prueba.

`ModoPaquetes=true` desactiva créditos por QR, ajustes, recálculos y canjes del programa anterior. Para pausar obtenciones, cambiar solamente `Habilitado=false` y conservar `ModoPaquetes=true`; las consultas históricas siguen disponibles. No volver a activar el programa anterior como mecanismo de pausa. La transición de tarjetas y fecha de lanzamiento siguen pendientes; no activar todavía para clientes.

## Contrato API para Thiago

Todas requieren sesión/perfil activo. Respuestas privadas con `Cache-Control: no-store`. Paginación `pagina` y `tamanoPagina` usa las reglas generales.

| Método y ruta | Acceso |
| --- | --- |
| `GET /api/fidelidad/paquetes/yo` | Titular adulto |
| `GET /api/fidelidad/paquetes/menores/{clientePersonaId}` | Tutor del menor; ajeno recibe 404 |
| `GET /api/administracion/fidelidad/paquetes/clientes/{clientePersonaId}` | Administrador o Recepción |
| `POST /api/administracion/fidelidad/paquetes/pagos/{pagoReservaId}/conciliacion` | Administrador; reparación de un pago confirmado elegible, sin crear cargos |

Consulta: `clientePersonaId`, `numeroCliente`, `programaHabilitado`, `totalObtenidos`, `vigentes`, `vencidos`, `consumidos`, `historial` paginado. Totales son enteros de 64 bits. Cada lote incluye reserva/pago/paquete, cantidad, consumidos, disponibles, fechas UTC y estado `Vigente`, `Vencido` o `Consumido`. `disponibles` representa unidades no consumidas; únicamente `Vigente` cuenta al saldo utilizable. No inferir premios disponibles a partir de este saldo.

**Ampliación del 15 dic:** las tres consultas de saldo (propio, menor y administrativa) también devuelven `premiosHabilitados` y `canjesHabilitados`, booleanos siempre presentes. Cada uno combina `ModoPaquetes` con su respectiva bandera de configuración; con `ModoPaquetes=false` ambos son `false`. Pausar acreditaciones con `Habilitado=false` no apaga por sí mismo generación/canje de premios existentes. Usar `canjesHabilitados` para ocultar o deshabilitar «Canjear» y `premiosHabilitados` para la acción de generación; siguen aplicando permisos, disponibilidad, versión y validaciones del POST. No equivalen a cantidad de premios ni garantizan que un beneficiario tenga alguno. No cambia saldos ni activa variables.

Conciliación devuelve `pagoReservaId`, `acreditado`, `unidades`; repetir no agrega sellos. Un pago excluido devuelve `acreditado=false`. No acepta cantidades, titulares ni fechas indicados por el navegador. No ejecutar conciliaciones masivas para migrar tarjetas antiguas.

## Persistencia y alcance pendiente

Migración `20261209183320_LibroSellosPaquetes`: tablas privadas con RLS y permisos revocados a `anon`/`authenticated`, claves foráneas Restrict, índices únicos, límites de cantidad/consumo y protección del origen y vencimiento contra cambios. La reversión se bloquea si hay acreditaciones, evitando borrar historial.

F32.3.5 implementó generación al completar diez, consumo de sellos vigentes y canje inmediato como reserva gratuita. Pendientes: configurar el UUID del paquete básico 30, vigencia de premios, lanzamiento/transición y frontend del canje. Responsiva oficial de R06.3 continúa pendiente y no se evita su bloqueo de admisión. Consultar [PREMIOS-PAQUETES.md](PREMIOS-PAQUETES.md) antes de habilitar las nuevas banderas.
