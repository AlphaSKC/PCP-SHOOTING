# F32.1 · Base de tarjeta de fidelidad · 2 dic 2026

## Estado y decisiones confirmadas

Implementados configuración, consulta de tarjeta/historial, ajustes administrativos y generación de recompensas pendientes. **F32 sigue parcial**: R06 aún no registra llegadas reales, por lo que no se añaden sellos automáticos ni se entregan recompensas. Kevin confirmó el 2 dic:

- La recompensa se entrega **en la siguiente visita registrada con QR**, no al completar la tarjeta ni por un ajuste manual.
- Bajar de 10 a 5 con 8 sellos genera al guardar **una recompensa y deja 3 sellos**. No se espera a la próxima visita para recalcular.

Se conserva como alcance pendiente de R06 un sello por reserva del titular y como máximo uno por día del club, sin vencimiento. No se ofrecen rutas para que el frontend declare visitas o incremente sellos por su cuenta.

## Rutas y permisos

| Ruta | Permiso / resultado |
| --- | --- |
| GET `/api/fidelidad/yo` | Cliente activo: tarjeta propia, sin ID de otro usuario en el cuerpo. |
| GET `/api/administracion/fidelidad` | Administrador activo: configuración. |
| PUT `/api/administracion/fidelidad` | Administrador activo: configura y recalcula las tarjetas en curso. |
| GET `/api/administracion/fidelidad/clientes/{usuarioId}` | Administrador/Recepción activos: tarjeta de perfil Cliente, incluido inactivo para conservar historial. Perfil inexistente/no Cliente: 404. |
| POST `…/clientes/{usuarioId}/ajustes` | Administrador activo: ajuste con motivo; cliente objetivo activo y programa activo. |
| POST `…/clientes/{usuarioId}/canjes` | Administrador/Recepción activos: verifica permiso/cliente/idOperacion, pero **no registra entregas todavía**. Sin recompensa: 409; con recompensa: 409 indicando la siguiente visita QR y R06 pendiente. |

Todas son autenticadas y no-store; sin sesión 401. Recepción no configura ni ajusta; Barra no accede a las rutas administrativas ni canjes. Las decisiones de permiso también se validan en servicio. Consultar no crea tarjetas, movimientos ni recompensas. Un cliente sin movimientos ve saldo cero e historial vacío.

## Configuración

```json
{ "activa": true, "visitasRequeridas": 10, "recompensa": "Beneficio definido por el club", "version": 1 }
```

Visitas 2–30, recompensa hasta 200 caracteres (null/blanco se normaliza a texto vacío). La versión es **numérica**, compatible con el frontend de Thiago, no UUID. GET/PUT devuelven esos campos más actualizadoEnUtc. PUT exige versión actual; inválida/rango/texto excesivo: 400, antigua: 409. Predeterminados: **desactivada**, 10 visitas, texto vacío, versión 1. Con texto vacío el frontend muestra «Recompensa por definir», sin inventar un beneficio.

El PUT recalcula de inmediato todos los saldos que alcancen el nuevo requisito, en la misma transacción que cambia la configuración. Por cada tarjeta completa resta el requisito, genera una recompensa y conserva el resto. Ejemplo: 29 sellos y nuevo requisito 2 → 14 recompensas + 1 sello. Subir el requisito no revoca premios ya ganados. Cada recompensa conserva descripción y requisito al generarse; cambiar texto no reescribe recompensas anteriores.

Apagar por sí solo conserva saldo y premios. Los ajustes de esta etapa requieren programa activo y no se aceptan mientras está apagado. Si en el mismo PUT se cambia el requisito, se recalcula el crédito **ya existente**, incluso al apagar: no son visitas ni sellos nuevos, sino conversión de saldo previamente acumulado, según la regla de recálculo al guardar confirmada por Kevin.

## Ajustes y reintentos

```json
{ "idOperacion": "UUID nuevo", "cambio": 8, "motivo": "Visitas anteriores al lanzamiento" }
```

Cambio entero entre −30 y 30, distinto de cero; motivo de 3–200 caracteres después de recortar espacios. UUID no vacío. No permite saldo actual negativo (400) ni ajusta tarjetas de usuarios inactivos (409). Cada ajuste queda como movimiento **Ajuste**, separado de una visita comprobada. Si completa tarjetas, añade movimientos Recompensa con la deducción de sellos y genera los premios pendientes. No consume ni revoca recompensas anteriores para permitir ajustes negativos.

El ajuste completo y su recibo se guardan en una transacción Serializable. Conservar idOperacion/cambio/motivo/cliente al reintentar. Se guarda actor, destino, SHA-256 y respuesta JSONB: repetir devuelve **la misma respuesta original**, aunque después cambie la configuración o el saldo. No vuelve a aplicar el ajuste. Reutilizar la clave con otro cuerpo, actor o cliente: 409. Consultar GET después si se necesita el estado más reciente tras un replay antiguo. Si falla el guardado final del recibo se revierte también saldo, movimientos y premios; la clave no se consume.

## Tarjeta e historial

```json
{
  "activa": true,
  "visitasRequeridas": 5,
  "recompensa": "Beneficio actual del programa",
  "sellos": 3,
  "recompensasPendientes": 1,
  "totalVisitas": 0,
  "historial": [],
  "llegadasIntegradas": false,
  "recompensasCanjeables": 0
}
```

Historial: últimos 20 movimientos del cliente, más recientes primero, ordenados por secuencia persistente de tarjeta (sin ambigüedad por fechas iguales). Campos id, tipo textual, fechaUtc, reservaId, folioReserva, cambio y motivo; actorId solo visible en consultas operativas, null para el cliente. En esta etapa se generan **Ajuste/Recompensa**, con reservaId/folioReserva null. Las visitas reales no se reconstruyen a partir de ajustes: **totalVisitas permanece en cero hasta R06**. No se suman reservas simplemente pagadas o pasadas.

`recompensa` es el texto actual de configuración; las descripciones originales de los premios se conservan en persistencia para respetarlas al implementar su entrega. El detalle/canje de esas recompensas debe usar esas instantáneas, no sustituirlas por el texto actual.

**No confundir pendientes con canjeables.** Se pueden acumular premios pendientes con ajustes, pero llegadasIntegradas sigue false y recompensasCanjeables sigue cero. Un POST de canje nunca descuenta ni borra una recompensa en esta etapa, ni registra un movimiento Canje.

## Para Thiago

- Conectar configuración, tarjeta propia, ficha del cliente y ajustes con las rutas anteriores; frontend sin modificaciones aquí.
- **Deshabilitar/etiquetar la entrega de recompensa mientras llegadasIntegradas=false o recompensasCanjeables=0**, aunque haya pendientes. El 409 de canje no siempre significa «ya entregada»: puede significar que falta la próxima visita QR. Mostrar el mensaje del servidor.
- Los ajustes no deben mostrarse como check-in reales ni incrementar el contador de visitas del frontend. Historial conserva el tipo Ajuste.
- Tras ajustes/configuración, recargar tarjetas cuando se necesite estado actual; un replay devuelve el resultado original. Mostrar las recompensas sin perderlas al reiniciar el saldo de sellos.
- Solo pruebas internas de configuración/ajustes por ahora; no anunciar fidelidad automática a clientes antes de R06.

## Persistencia y migración

Cinco tablas privadas: ConfiguracionFidelidad, TarjetasFidelidad, MovimientosFidelidad, RecompensasFidelidad y OperacionesFidelidad. Relaciones Restrict con perfil/actor/reserva, saldos no negativos, configuración única y versiones, secuencia única por cliente, tamaños y rangos protegidos. Auditoría común por actor/fecha/campos; instantáneas de recompensas y recibos conservadas. Lecturas conjuntas de tarjeta usan RepeatableRead cuando no hay transacción exterior; escrituras y recálculo usan Serializable.

Migración **`20261202174131_BaseFidelidad` aplicada en Supabase**, RLS habilitada y acceso directo revocado a anon/authenticated. Solo crea la configuración predeterminada; no importa visitas ni crea tarjetas o premios de clientes reales. Sin secretos, bucket ni cambios de Azure/alimentos. Pendiente publicar API e integrar por Thiago.

## Lo que falta para cerrar F32

R06 debe registrar llegada utilizada con pago y responsivas válidos. Entonces se implementará, en esa misma transacción, el sello automático único por reserva/día local y la habilitación de premios para la **siguiente** visita QR. Solo después se permitirá el canje real por Administrador/Recepción con idOperacion, conservando la descripción ganada y el historial de entrega.

Antes de completar esa integración, definir cómo revertir una visita que ya completó tarjeta o habilitó/canjeó un premio, y cómo tratar visitas repetidas del mismo día respecto a habilitación de canje (el límite confirmado es un sello por día). Esta base no inventa esas reglas ni usa un ajuste para saltarse la llegada real. El texto oficial de responsiva y las dependencias de R06 siguen pendientes.
