# Sellos por paquetes pagados · F32.3.4

Implementado en backend el 9 dic 2026, en `dev`; migración aplicada en Supabase. Desactivado por defecto y por publicar API. No incluye generación de premios ni canje; tampoco cambia el frontend.

Cada unidad de paquete pagada acredita un sello a su beneficiario, no necesariamente a quien paga. Una reserva con tres unidades para la misma persona acredita tres; personas distintas conservan saldos distintos. Los menores tienen saldo propio consultable por su tutor.

## Obtención y vencimiento

Clip y Mercado Pago invocan la acreditación después de verificar un pago completo de reserva. La confirmación local, reserva y sellos comparten una transacción. Un fallo revierte el conjunto local; se reconcilia consultando el pago existente, sin crear otro cargo. La clave de acreditación es el pago; reserva y participante tienen restricciones únicas para impedir créditos repetidos.

Las unidades obtenidas juntas por un participante se almacenan en un lote con cantidad, beneficiario, número de cliente y paquete históricos. Cada lote vence seis meses calendario después de su obtención, a la misma hora de America/Cancun. Los meses cortos ajustan al último día disponible. Las adquisiciones posteriores tienen su propio vencimiento. La consulta calcula vencidos sin eliminar historial. `consumidos` queda preparado para el trabajo de premios; hoy no existe endpoint de consumo.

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

Conciliación devuelve `pagoReservaId`, `acreditado`, `unidades`; repetir no agrega sellos. Un pago excluido devuelve `acreditado=false`. No acepta cantidades, titulares ni fechas indicados por el navegador. No ejecutar conciliaciones masivas para migrar tarjetas antiguas.

## Persistencia y alcance pendiente

Migración `20261209183320_LibroSellosPaquetes`: tablas privadas con RLS y permisos revocados a `anon`/`authenticated`, claves foráneas Restrict, índices únicos, límites de cantidad/consumo y protección del origen y vencimiento contra cambios. La reversión se bloquea si hay acreditaciones, evitando borrar historial.

Pendientes: identificar el paquete básico 30, generación de recompensa al completar diez, consumo de sellos vigentes y canje inmediato, vigencia de premios, lanzamiento/transición y selector frontend. Responsiva oficial de R06.3 continúa pendiente y no se evita su bloqueo de admisión.
