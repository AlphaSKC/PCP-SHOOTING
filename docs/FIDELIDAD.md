# F32 · Tarjeta de fidelidad · actualizado 10 dic 2026

## Definiciones nuevas · 3 dic 2026 · pendientes de implementación

**Avance F32.3.1–F32.3.5:** identidad, beneficiarios, unidades, sellos individuales y [premios/canje con reserva gratuita](PREMIOS-PAQUETES.md) implementados en backend. Cada premio conserva su umbral de sellos. F35 requiere la migración correctiva `20261219063652_ConsumosPremioConfigurables`. El titular, su tutor o el personal de Recepción o Administración pueden crear la reserva gratuita con línea/horario. Premios/canjes desactivados por defecto. Tarjeta de sellos conectada por Thiago; frontend de premios por integrar.

**Estas definiciones sustituyen las reglas anteriores de visita/QR, máximo diario y ausencia de caducidad de sellos. El código anterior se conserva aislado y no se utiliza con ModoPaquetes=true. Las secciones fechadas 2 dic son referencia histórica, no el contrato del canje nuevo.**

### Identidad personal y menores · aprobado por Kevin

- Cada adulto tiene cuenta propia y un número de cliente único.
- Cada menor tiene **perfil personal, número de cliente propio y tarjeta de fidelidad individual**, gestionados desde la cuenta de su tutor; no requiere correo ni contraseña independientes.
- El perfil del menor conserva nombre y fecha de nacimiento y el vínculo con su tutor. Sus paquetes, participación e historial quedan asociados a su identidad, sin mezclar sus sellos con los del adulto.
- Al comprar se asigna cada paquete a su beneficiario: comprador, menor vinculado u otro cliente identificado por número. Se confirma la selección antes de pagar. Recepción utiliza el mismo mecanismo.
- El número de cliente identifica al beneficiario; **no acredita identidad, consentimiento ni permisos**, y no autoriza consultar información privada, gestionar al menor o canjear premios por sí solo. El acceso del tutor requiere sesión y vínculo verificado; no se exponen perfiles de menores mediante una búsqueda pública por número.
- El vínculo servirá para asociar al tutor firmante en la responsiva; no sustituye el documento ni su evidencia. R06.3 sigue pendiente.

### Compra, sellos y premio

Respuesta del cliente compartida por Kevin: un paquete para cada una de tres personas genera un sello en cada tarjeta; tres paquetes para una persona generan tres sellos en su tarjeta. Aplica tanto a compras por internet como en recepción. Solo cuenta a partir del lanzamiento de la tarjeta. Tras diez paquetes se gana un **paquete básico 30 gratis**, canjeable inmediatamente en la misma visita o posteriormente; ya no se exige otro QR ni otra visita para habilitarlo.

Kevin propuso que **cada sello tenga su propio vencimiento a los seis meses de obtenerlo**, en lugar de vencer la tarjeta completa en una fecha común. Criterio de acreditación propuesto por Kevin y recomendado en la conversación: pago completo confirmado por backend, incluso si no asiste, con idempotencia para no duplicar sellos. Se debe distinguir al pagador del beneficiario de cada paquete y los paquetes pagados de los premios gratuitos; no asumir que un premio genera otro sello.

Para completar diez sellos, la propuesta operativa es consumir primero los vigentes más antiguos. La caducidad de un sello no debe borrar automáticamente un premio ya generado. **La vigencia de premios ganados aún está por definir**, al igual que el tratamiento definitivo de pagos posteriormente revertidos; no inventar expiraciones de premios ni operaciones de reversión.

### Trabajo pendiente · F32.3

F32.3.1–F32.3.5 implementaron identidad, asignación, unidades, sellos y premio/canje inmediato como reserva gratuita. Faltan configurar paquete básico 30, vigencia de premios y lanzamiento/transición; publicar API e integrar frontend nuevo. [Contrato vigente](PREMIOS-PAQUETES.md).

## Estado implementado al 2 dic · referencia del código actual

Implementados configuración, consulta de tarjeta/historial, ajustes administrativos, recompensas y, mediante R06.2, sellos automáticos y canjes idempotentes. **F32 sigue pendiente de habilitación real con R06.3:** el adaptador de responsivas bloquea admisión mientras faltan el documento oficial y su conservación. [Contrato de llegadas y F32.2](LLEGADAS.md). Frontend sin cambios; pendiente publicar/conectar. Kevin confirmó el 2 dic:

- La recompensa se entrega **en la siguiente visita registrada con QR**, no al completar la tarjeta ni por un ajuste manual.
- Bajar de 10 a 5 con 8 sellos genera al guardar **una recompensa y deja 3 sellos**. No se espera a la próxima visita para recalcular.

R06.2 implementa un sello por reserva utilizada con QR del titular y como máximo uno por día del club, sin vencimiento. No se ofrecen rutas para que el frontend declare visitas o incremente sellos por su cuenta.

## Rutas y permisos

| Ruta | Permiso / resultado |
| --- | --- |
| GET `/api/fidelidad/yo` | Cliente activo: tarjeta propia, sin ID de otro usuario en el cuerpo. |
| GET `/api/administracion/fidelidad` | Administrador activo: configuración. |
| PUT `/api/administracion/fidelidad` | Administrador activo: configura y recalcula las tarjetas en curso. |
| GET `/api/administracion/fidelidad/clientes/{usuarioId}` | Administrador/Recepción activos: tarjeta de perfil Cliente, incluido inactivo para conservar historial. Perfil inexistente/no Cliente: 404. |
| POST `…/clientes/{usuarioId}/ajustes` | Administrador activo: ajuste con motivo; cliente objetivo activo y programa activo. |
| POST `…/clientes/{usuarioId}/canjes` | Administrador/Recepción activos: entrega un premio habilitado en la siguiente visita QR, con recibo idempotente. Sin premio canjeable: 409. La admisión real sigue bloqueada por responsivas; los ajustes solos nunca habilitan premios. |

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
  "recompensasCanjeables": 0,
  "selloAgregado": false
}
```

Historial: últimos 20 movimientos del cliente, más recientes primero, ordenados por secuencia persistente de tarjeta (sin ambigüedad por fechas iguales). Campos id, tipo textual, fechaUtc, reservaId, folioReserva, cambio y motivo; actorId solo visible en consultas operativas, null para el cliente. Se generan **Ajuste/Recompensa/Sello/Canje**. Sello y Canje incluyen reservaId; folioReserva sigue null (usar el UUID). Las visitas reales no se reconstruyen a partir de ajustes: totalVisitas cuenta solo utilizaciones, incluidas las manuales; no se suman reservas simplemente pagadas o pasadas.

`recompensa` es el texto actual de configuración. El POST de canje añade `recompensaEntregada: { id, descripcion, visitasRequeridas, reservaId, entregadaEnUtc }` usando la descripción y requisito históricos del premio, aunque la configuración ya sea distinta. El recibo/replay conserva esa misma instantánea. En GET/ajustes ese campo es null.

**No confundir pendientes con canjeables.** Se pueden acumular premios pendientes con ajustes, que no los habilitan para canje. Un POST exitoso entrega un premio habilitado, registra movimiento Canje y resta uno del contador pendiente, sin borrar la recompensa ni cambiar los sellos. Sin la siguiente llegada QR devuelve 409. Con el adaptador actual llegadasIntegradas sigue false y no se pueden registrar utilizaciones reales para habilitar premios.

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

R06.1/R06.2 implementan llegada utilizada con pago y responsivas válidos, consumo, sello y habilitación en la misma transacción; el canje tiene recibo independiente. **R06.3 sigue pendiente:** texto oficial, conservación e implementación de firmas de todos los participantes. El adaptador actual bloquea la admisión sin omisiones ni firmas ficticias. No hay reversión de utilización; las visitas repetidas del día cuentan como visitas y habilitan premios anteriores si fueron por QR, pero no suman un segundo sello. [Contrato vigente](LLEGADAS.md).


## Actualización R06.2 · 2 dic

Sellos por QR y canje real ya tienen implementación transaccional y pruebas PostgreSQL; su habilitación operativa sigue condicionada a R06.3. Las limitaciones históricas de F32.1 sobre ausencia de código de llegada/canje se sustituyen por el [contrato vigente](LLEGADAS.md#f322). `totalVisitas` ahora cuenta utilizaciones reales, no ajustes; sigue cero para quien no tenga ninguna. `selloAgregado` solo será true en la respuesta de la utilización que generó ese sello. El GET de tarjeta siempre lo devuelve false.

`llegadasIntegradas` depende de la disponibilidad del adaptador de responsivas; con la implementación actual es false. Premios nacidos durante esta llegada esperan otra; una visita QR posterior el mismo día habilita premios anteriores, aunque el máximo diario impida sumar un nuevo sello. Una llegada manual cuenta como visita pero no suma sellos ni habilita premios. No se implementan reversiones de utilización; por tanto no se inventa cómo deshacer un premio ya entregado.

**F37.** Las tarjetas admiten `textoPremio` personalizado y el premio puede ser un paquete exclusivo (`soloPremio`). Ver [reglas de presentación y canje](PREMIOS-PAQUETES.md).

**F35:** el programa por paquetes permite configurar umbral de sellos, paquete de premio e interruptores desde Administración. Las tarjetas devuelven los valores vigentes y cada premio conserva su configuración histórica. Ver [contrato de configuración y premios](PREMIOS-PAQUETES.md#f35--configuración-desde-administración).
