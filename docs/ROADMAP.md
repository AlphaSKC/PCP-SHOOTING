# Roadmap compartido · PCP Shooting

Última actualización: **15 de diciembre de 2026**.

**Continuidad desde casa · 15 dic:** [CONTINUIDAD-V1.md](CONTINUIDAD-V1.md) reúne el estado completo y las reglas para retomar, no solo los últimos módulos. Distingue implementado, autorizado, propuesta y dependencia; registra pendientes B01–B07 (beneficios CARTAQ por participante, equipo propio, solicitud de factura, reportes, avisos, ampliaciones de alimentos y F06), orden recomendado, límites de V1, pasos de clon/configuración y mensaje para otro chat. Los IDs B son de esa guía, no reemplazan R/F/OQ. Las propuestas siguientes no se consideran desarrolladas ni aprobadas por el cliente; las filas históricas de este roadmap no deben usarse para rehacer bloques ya terminados.

**R06.3 · base de responsivas implementada · 15 dic:** documentos inmutables/versionados, selección activa, aceptación y firma dibujada por adulto/tutor, revisión de Administrador/Recepción, progreso de grupo e historial/descarga privados. [Contrato para Thiago](RESPONSIVAS-BASE.md). Firma ligada a texto y datos exactos del participante/reserva; cambios invalidan admisión sin borrar evidencia. Documento demo nunca habilita llegada, aunque se firme/revise. Transición administrativa demo→oficial auditada exige firmas y revisiones nuevas y conserva lo anterior. R06 ya consulta evidencia real y mantiene pago/ventana/stock; no hay bypass. Descarga HTML imprimible/guardable como PDF en navegador, sin bucket público ni PDF binario de servidor. **Pendientes del cliente: texto oficial aprobado y plazo de conservación; sin borrado automático ni texto legal inventado.** Pendientes publicar API e integrar canvas/pantallas/revisión/descarga por Thiago. 10 pruebas específicas aprobadas (una PostgreSQL), regresión 765 aprobadas/97 opt-in omitidas; concurrencia omitida. Migración `20261215213047_BaseResponsivasReservas` aplicada en Supabase; modelo EF sincronizado, revisión sin hallazgos importantes. Sin documentos sembrados ni admisión activada.

**Eventos V1 · propuestas autorizadas por Kevin · 15 dic:** implementados configuración por evento (precio positivo/cupo por persona, edades/menores, grupo, apartado 1–9 min y líneas), inscripciones por matrículas con pago Clip, protección de cupo mientras haya cobro pendiente y QR de presencia por participante. Administrador cancela/reprograma eventos futuros y traslada inscripciones pagadas de cancelados a destino compatible de igual precio, sin cobrar de nuevo ni reembolsar; conserva historial/pago y revalida edades. Bloqueos de líneas integrados a disponibilidad ordinaria, sin cruzarse con reservas/apartados; no sustituye responsivas/admisión R06.3, consumibles ni fidelidad. Consulta pública sin ingresos/datos privados, participantes ajenos sin fecha de nacimiento/nombre expuestos al comprador. [Contrato para Thiago](EVENTOS-V1.md). **Reglas de V1 decididas por el equipo y autorizadas por Kevin, no nuevas respuestas del cliente; OQ-04 deja de bloquear este flujo.** 13 pruebas específicas aprobadas (una PostgreSQL), regresión 756 aprobadas/96 opt-in omitidas, EF sincronizado y revisión sin hallazgos importantes; concurrencia omitida. Migración `20261215160018_InscripcionesEventosV1` aplicada en Supabase, sin configurar ventas ni crear eventos reales. Sin variables nuevas, eventos reales sembrados, cargos ni cambios de credenciales. Pendiente publicar API e integrar pantallas por Thiago; cada evento permanece informativo hasta configurar/abrir ventas.

**CARTAQ V1 · reglas propuestas autorizadas por Kevin · 15 dic:** completados revisión presencial antes del pago (Administrador/Recepción, fecha/actor), activación automática tras pago verificado, renovación vencida desde el nuevo pago y anticipada desde el fin anterior. Alta $12,000 y renovaciones $9,000; menores personales sin activar al tutor. Administrador regulariza inscripción anterior conservando vigencia y configura tarifa/unidad opcional de recarga (socio paga 50%); sin tarifa inicial inventada ni cargo de recargas en línea. Invitados usan paquetes ordinarios. [Contrato vigente para Thiago](CARTAQ-V1.md). **Son decisiones de primera versión aprobadas por Kevin, no respuestas atribuidas al cliente.** OQ-02 ya no bloquea el flujo ordinario; cambios posteriores del cliente se registrarán como ajustes. Estado Activada y nuevas consultas por beneficiario, con aislamiento Sandbox/Production; no se cambiaron credenciales ni se generaron cargos reales. 18 pruebas CARTAQ aprobadas (una PostgreSQL), regresión 744 aprobadas/95 opt-in omitidas; modelo EF sincronizado, revisión sin hallazgos importantes, concurrencia omitida. Migración `20261215153039_ActivacionPresencialCartaq` aplicada en Supabase, sin activar contratos anteriores ni cambiar datos comerciales. Pendientes publicar API e integrar por Thiago.

**Solicitudes de Thiago · 15 dic · terminadas en backend:** consultas de fidelidad propias/de menores/administrativas exponen `premiosHabilitados` y `canjesHabilitados` efectivos (modo por paquetes + bandera respectiva); no activan funciones ni modifican saldos. Lista/detalle administrativos de reservas agregan `correoCliente` actual de Supabase Auth, nullable y disponible para Administrador/Recepción; consulta por lote solo de los titulares de la página, sin ampliar acceso al historial de usuarios. [Contrato frontend](FRONTEND-CONTRATOS.md#solicitudes-de-thiago--fidelidad-y-correo-en-reservas--15-dic-2026). **47 pruebas aprobadas, incluida consulta PostgreSQL real de correos; concurrencia omitida.** Sin migración, nuevas variables ni cambios de frontend. Pendientes publicación e integración/validación por Thiago.

**F12 · contratación y pago CARTAQ · 11 dic:** implementados en backend plan único, cotización propia/tutor y asistida, contratación idempotente, historial privado y checkout Clip independiente de tienda. Alta $12,000 ($3,000 inscripción + $9,000 anualidad), renovación anticipada $9,000; fecha de aprobación en Cancún y continuidad del periodo anterior. Solo Sandbox con `Cartaq__Habilitada=true` (apagado por defecto). El cobro queda `PagadaPendienteActivacion`, con periodo propuesto; no crea vigencia activa ni beneficios/sellos. Si la aprobación cruza el vencimiento o falta fecha válida, conserva el cobro como `PagadaPendienteDefinicion`. Migración `20261211165018_ContratacionPagosCartaq` aplicada en Supabase; 12 pruebas específicas aprobadas (una PostgreSQL), regresión general 732 aprobadas/95 opt-in omitidas y modelo EF sin diferencias. Publicación, integración por Thiago y prueba real Sandbox pendientes. [Contrato y configuración](CARTAQ-CONTRATACION.md). **OQ-02 permanece parcial:** documentación/revisión y activación, renovación vencida, tarifa base/unidad de recarga e invitados. Regularización del flujo anterior y activación son desarrollo posterior; no habilitar cobro comercial cambiando solo credenciales.

**CARTAQ · costos recibidos · 10 dic:** Kevin compartió `CARTAQ INTRO.pdf`. Página 2 confirma **inscripción única $3,000 MXN y anualidad $9,000 MXN** (alta inicial $12,000). Ya no solicitar precios ni documento intro. [Definiciones actualizadas](DEFINICIONES-CLIENTE-2026-11-27.md#cartaq--oq-02--f12). Kevin confirmó el 50% de la tarifa de recarga, sustituyendo la gratuidad anterior. La contratación/pago se avanzó el 11 dic con el alcance indicado arriba; activación y detalles comerciales restantes siguen pendientes.

**Preparación de pruebas de punta a punta · 10 dic:** Kevin confirmó que agregó `ClipSandbox__WebhookEnabled` y `ClipSandbox__WebhookUrl` en Azure. Configuración reportada por Kevin; entrega real del proveedor todavía por verificar y no equivale a despliegue comprobado. Próximo paso: publicar las últimas versiones de API/frontend, completar por Thiago premios/canje y `creadoEnUtc`, y validar reserva pagada, pedido pagado/recogido, sellos→premio→reserva gratuita y alimentos. La reserva gratuita y pagada pueden crearse/cubrirse; la llegada/utilización real sigue bloqueada por R06.3. Tras recibir texto oficial y conservación hay que implementar el módulo de firmas/responsivas, no solo activar una variable. CARTAQ, inscripciones a eventos y R07 conservan desarrollo/definiciones pendientes; no declarar todo el sitio finalizado por cerrar Clip/F33.

**Clip · Webhook implementado · 10 dic:** recepción persistente del checkout transparente y consulta privada del pago en segundo plano, reutilizando confirmación de reservas/pedidos, inventario y beneficios. [Contrato y activación](CLIP-WEBHOOK.md). URL de callback por intento con token aleatorio guardado como hash; límites de petición, entorno, ID, importes/referencia/comercio verificados desde GET, reintentos con espera y recuperación de Payment ID perdido, sin repetir cargos. Migración **20261210191431_WebhookPagosClip aplicada en Supabase**, sin cambiar pagos anteriores ni activar variables. **721 pruebas locales aprobadas, 94 PostgreSQL omitidas en suite general y dos PostgreSQL específicas aprobadas aparte** (webhook nuevo y regresión de inventario Clip). Revisión sin hallazgos importantes, modelo sincronizado; concurrencia omitida por instrucción de Kevin. Persisten advertencias NuGet preexistentes sin cambiar dependencias. Por publicar API y configurar `WebhookEnabled`/`WebhookUrl` para validar entrega real de Clip; frontend/Vercel sin cambios. No automatiza reembolsos/contracargos posteriores; conciliación y revisión administrativa se conservan.

**F33 cerrado en backend · 10 dic:** `creadoEnUtc` disponible en catálogo público, ficha por SKU y gestión administrativa. [Contrato para Thiago](PRODUCTOS-FECHA-ALTA.md). Alta UTC asignada en servidor; ediciones/importaciones conservan fecha. Migración **20261210184621_FechaAltaProductos aplicada en Supabase**: recupera primera auditoría de creación y mantiene `null` sin evidencia, con default solo para nuevas filas y protección contra cambios. Se vacían eventos diferidos del catálogo antes del DDL para compatibilidad con galería. **707 pruebas locales aprobadas, 93 PostgreSQL omitidas en suite general y una PostgreSQL específica aprobada aparte**, con migración transaccional, restricción diferida, recuperación histórica y rechazo de cambios. Revisión sin hallazgos importantes; modelo sincronizado. No se cambió frontend, ordenamiento, paginación ni variables. Pendientes publicar API e integrar la fecha en «Novedades» por Thiago. Concurrencia omitida por instrucción de Kevin; persiste aviso NuGet NU1903 ya registrado, sin cambiar dependencias.

**Clip Sandbox en dominio principal · 10 dic:** Kevin autorizó probar en `https://pcp-shooting.vercel.app` sin Preview. Checkout habilitable en Vercel Production con `VITE_CLIP_CHECKOUT_ENABLED=true`, `VITE_CLIP_ENVIRONMENT=sandbox` y nueva bandera `VITE_CLIP_SANDBOX_ON_PRODUCTION=true`, desactivada por defecto. Clave pública de pruebas validada al compilar y aviso visible «Pago de prueba»; `/clip-sandbox` permanece excluido. [Variables exactas para Vercel/Azure](CLIP-CHECKOUT.md#sandbox-en-pcp-shootingvercelapp--10-dic-2026). Nueve comprobaciones y build Production/Sandbox aprobados; clave incompatible rechazada. No cambió backend ni credenciales; por publicar y comprobar en el sitio tras redeploy. La configuración comercial de Clip es independiente de que Vercel llame Production al despliegue.

**Cierre F32.3.5 · 10 dic:** premios y canje implementados en `dev`, [contrato](PREMIOS-PAQUETES.md). Diez sellos vigentes → premio personal, consumo de los más antiguos y sobrantes conservados. Canje por titular/tutor o Recepción/Administrador → reserva gratis con línea/horario y consumibles, sin crear cargo ni otro sello. Reintentos conservan el recibo; línea ocupada no consume premio. Migración **20261210180655_PremiosYCanjesPaquetes aplicada en Supabase**, sin activar banderas ni generar premios/canjes reales. **705 pruebas locales aprobadas; ocho PostgreSQL específicas aprobadas** (incluida prueba nueva de rollback pago/sellos/premios y reserva/recibo, privacidad e inmutabilidad; repetida después de cerrar protecciones). Modelo sincronizado y revisión sin hallazgos importantes pendientes. Concurrencia omitida por instrucción de Kevin. Advertencia NuGet preexistente durante restore: Microsoft.Bcl.Cryptography 10.0.2 / NU1903; no se cambiaron dependencias en este bloque. Pendientes publicación, frontend de premios por Thiago y configuración/decisiones de activación.

**Cierre F32.3.4 · 9 dic:** libro individual de sellos implementado en `dev`, [contrato para Thiago](SELLOS-PAQUETES.md). Migración **20261209183320_LibroSellosPaquetes aplicada en Supabase**; tablas nuevas vacías, sin acreditaciones retroactivas ni cambios de activación en Azure. Crédito por unidades y beneficiario dentro de la confirmación de pago; vencimiento de seis meses locales, consultas privadas e idempotencia. Snapshot al abrir pago conserva exclusión de pagos previos, también al reintentar un rechazo. ModoPaquetes suprime el programa anterior por QR; todo apagado por defecto. Verificación: **695 pruebas locales aprobadas, 91 PostgreSQL omitidas en suite general; cuatro PostgreSQL específicas aprobadas aparte**, incluidas atomicidad de pago/sellos, RLS e inmutabilidad. Modelo sincronizado y revisión de código corregida. Concurrencia omitida por instrucción de Kevin. Pendientes publicar API, integración de Thiago y siguiente bloque de premios/canje; no se activó el programa para clientes.

**A01/A02/A03/A04 · Órdenes de alimentos:** API publicada e integrada, **activa en Azure de pruebas según validación de Thiago del 1 dic** (PR #5): pedidos, preparación/cobro/entrega, apartados, no recogidos y rol Barra. `appsettings` conserva false como predeterminado; no se modificó la configuración del ambiente en esta entrega. Faltantes de pedidos aceptados/pagados siguen por responder y la activación para clientes no se considera aprobada por estas pruebas. No cierra OQ-05 ni integra Mercado Pago. [Contrato Barra](ROL-BARRA.md).

**F32 · Avance al 10 dic:** F32.3.1–F32.3.5 implementados en backend: identidad, beneficiarios, unidades, sellos individuales y [premios con reserva gratuita](PREMIOS-PAQUETES.md). Diez sellos vigentes generan un premio personal consumiendo los más antiguos. Cliente/tutor o Recepción/Administrador pueden canjearlo con línea y horario, sin cargo ni sello nuevo. La tarjeta de sellos ya está conectada por Thiago; el frontend de premios/canje queda por integrar. Premios/canjes apagados por defecto: faltan UUID del básico 30, vigencia de premios y lanzamiento/transición antes de activación comercial.

**Clip · 8 dic:** Kevin confirmó pago manual Sandbox tras 3DS y **una reserva pagada con el checkout integrado desplegado**. A petición de Kevin, nueva revisión sin pasos técnicos: reserva va directamente al pago, formulario automático, un botón Pagar, 3DS si corresponde y confirmación automática sin Consultar pago. Se conserva POST único, aislamiento MP/manual, inventario una sola vez y conciliación de servidor. **Entornos Sandbox/Production preparados con selección explícita, comercio validado y entorno guardado por intento; no se activó ni probó producción real.** Configuración anterior de QA compatible. Pendiente publicar esta simplificación, validar también pedido Sandbox, contrato de webhook y cuenta/credenciales comerciales para producción. Migración `ClipSandboxCheckout` aplicada; `20261208220812_EntornoPagosClip` aplicada en Supabase, conservando intentos previos como Sandbox. Pruebas actuales: 659 locales, una PostgreSQL y nueve comprobaciones frontend aprobadas; build de producción verificado con clave ficticia y sin herramienta Sandbox. Concurrencia omitida por indicación de Kevin. [Contrato y activación por entorno](CLIP-CHECKOUT.md); [herramienta técnica](CLIP-SANDBOX.md).

Este documento reúne el estado actual y el orden de trabajo del equipo. Las guías de cada módulo explican los contratos de la API. Una pantalla con datos de demostración no significa que su integración esté terminada.

> **Respuestas del cliente recibidas · 27 nov:** Kevin compartió respuestas del cuestionario Parte 2 y confirmó que ya tiene acceso a la cuenta de Mercado Pago. Se registran reglas y dudas restantes en [DEFINICIONES-CLIENTE-2026-11-27.md](DEFINICIONES-CLIENTE-2026-11-27.md). OQ-02–05 están parcialmente aclaradas; no se cierran todavía ni implican módulos implementados. Pendientes destacados: precios CARTAQ/beneficios, texto oficial y plazo de conservación de responsivas, parámetros de eventos y detalles operativos de alimentos. Acceso a la cuenta no equivale a credenciales API/webhook configurados o sandbox aprobado. F24 mantiene su prioridad expresa.

**Backend actualizado a .NET 10 (24 nov):** API y pruebas migradas; despliegue a Azure confirmado por Kevin tras corregir el workflow. Ver [preparación para Azure](DOTNET10.md). F06 queda pendiente de resolver OQ-01; reservas de F14 y reporte de reservas de F15 disponibles en backend, frontend por conectar.

**R04.2 implementado y migración aplicada en Supabase: reserva de mostrador y consulta administrativa. Sus tres pruebas HTTP ya pasan. R05 está en curso en backend; contrato y migración aplicada descritos en `docs/MERCADO-PAGO.md`. R03.3 mantiene su verificación parcial.**

> **R05 backend (24 nov):** checkout, webhook y conciliación manual/programada implementados; ver [MERCADO-PAGO.md](MERCADO-PAGO.md). Checkout devuelve `checkoutUrl` para redirección o QR. Migraciones aplicadas en Supabase; la tarea programada está deshabilitada por defecto. Pendientes: credenciales de prueba, endpoint HTTPS, integración frontend y pruebas sandbox.

> **⚠️ PENDIENTE DE KEVIN · resumen al 27 nov 2026 (frontend ya listo y validado en todo lo demás)**
>
> | Qué | Estado en Azure hoy | Qué hace el frontend mientras tanto |
> | --- | --- | --- |
> | **F24 · Tienda por categorías y marcas** ([contrato](#f24--tienda-por-categorías-y-marcas-contrato-para-backend--27-nov-2026)) | **Publicado en Azure (PR #3, 28 nov).** | **Conectado y validado por Thiago (29 nov).** |
> | **F18** (buscar clientes para mostrador) | **Publicado en Azure (PR #3, 28 nov).** | Conectado y revisado 29 nov: Administrador y Recepción usan `/api/reservas/mostrador/clientes` (mín. 2 caracteres, 20 por página); el respaldo `/api/perfiles` solo aplica si la ruta faltara. **Validado por Thiago (29 nov–1 dic).** |
> | **F19** · disponibilidad para personal (turnos dentro de la anticipación web) | **Publicado en Azure (PR #3, 28 nov).** | Conectado 29 nov: la reserva de mostrador usa `GET /api/reservas/mostrador/disponibilidad` (estado real de cada línea también en turnos próximos; solo «Libre» es seleccionable). Si la ruta faltara, vuelve a la consulta pública con líneas «por confirmar». Error de consulta visible (antes parecía «día cerrado»). **Validado por Thiago (29 nov–1 dic).** |
> | **F20** · Recepción puede leer plantillas de WhatsApp | **Publicado en Azure (PR #3, 28 nov).** | Conectado 29 nov: Pedidos («pedido listo») y Reservas («recordatorio», marcadores [nombre], [fecha], [hora], [línea], [paquete]) leen `GET /api/avisos/whatsapp` con Recepción y Administrador; plantilla vacía = texto estándar. Configuración sigue con la ruta administrativa. **Validado por Thiago (29 nov–1 dic).** |
> | **F21** · Portadas de página ([contrato](#f21--portadas-de-página-contrato-para-backend--25-nov-2026)) | **Publicado en Azure (PR #3, 28 nov).** | Frontend conectado (28 nov): las 4 rutas responden y coinciden con el panel. **Validado por Thiago (29 nov–1 dic).** |
> | **F25 · Foto del recuadro de la Tienda** ([contrato final](MARCAS-Y-PORTADAS.md#f25--imagen-lateral-de-la-portada--30-nov-2026)) | **Publicado (PR #5).** | **Conectado y validado por Thiago (1 dic):** Panel → Portadas → «Imagen del recuadro». |
> | **F22** · `DELETE /api/productos/{id}` sin historial | **Publicado en Azure (PR #3, 28 nov).** Frontend conectado 29 nov: muestra el motivo exacto de cada 409 y recarga si el producto ya no existe; **Validado por Thiago (29 nov–1 dic).** | Botón listo; bloqueos 409, auditoría y limpieza reintentable de Storage. [Contrato](ELIMINAR-PRODUCTOS.md). |
> | **F23** · varias fotos por producto (listar, agregar, ordenar, quitar) | **Publicado en Azure (PR #3, 28 nov).** | Conectado 29 nov: Panel → Productos → editar producto → «Fotos (n/8)»: agregar varias (`agregar=true`, una por una, reintento con el mismo `idOperacion`), mover, «Hacer principal» (PUT orden completo), «Quitar» secundarias; recarga ante 409 y sincroniza `imagenUrl` para que el PUT del producto no revierta la principal. Producto nuevo: primera foto al crearlo. Armas y alimentos siguen con una sola foto. **Validado por Thiago (29 nov–1 dic).** |
> | **Activar órdenes de alimentos (A01)** en Azure | **Activo en Azure (1 dic):** `GET /api/ordenes-alimentos/estado` → `habilitadas: true`. | **Validado por Thiago con el módulo activo (1 dic):** pedido web, preparación, listo, cobro, entrega, descuento de inventario y orden de mostrador. |
> | **F26 · Saber si las órdenes de alimentos están activas** | **Publicado (PR #5).** | **Conectado 1 dic:** `ordersEnabled()` usa `GET /api/ordenes-alimentos/estado` (público; el visitante sin cuenta también sabe si puede pedir). La detección por POST inválido queda solo como respaldo si la ruta faltara. |
> | **A03 · No recogidos** y **A04 · rol Barra** ([A03](NO-RECOGIDOS-ALIMENTOS.md), [A04](ROL-BARRA.md)) | **Publicado (PR #5).** | **Conectado 1 dic (paquete A):** estado `NoRecogido` (vista «No recogidos», detalle con merma/reintegro y motivo; el cliente ve «pedido cerrado»); acción «Marcar como no recogido…» con merma/regreso por producto, motivo obligatorio y `idOperacion` estable. Rol `Barra`: entra directo a Alimentos (Inicio/Reservas/Pedidos redirigen), sin pestaña Carta, sin orden de mostrador ni cobro (aviso «lo registra Recepción»), referencia de cobro oculta; Configuración → Staff asigna Barra con el mismo PATCH. **Validado por Thiago (29 nov–1 dic).** |
> | **F27 · Reportes de órdenes de alimentos** ([contrato](REPORTES-ALIMENTOS.md)) | **Publicado (PR #5).** | **Conectado y validado 1 dic (paquete B):** Reportes → «Pedidos de alimentos» (`GET /api/reportes/ordenes-alimentos`): fechas según pedido/cobro/entrega/cierre no recogido, filtro por estado, indicadores Cobrado/Entregado/Pendiente de cobro/Merma (los de la API sobre todo el filtro), detalle por producto, gráfica de cobrado por día y CSV con los mismos filtros. El reporte F15 se renombró «Alimentos en pedidos de tienda». **Validado por Thiago (29 nov–1 dic).** |
> | **F29 · Opciones por producto** — prioridad 1 ([contrato](OPCIONES-PRODUCTO.md)) | **Publicado (PR #4).** | **Conectado 1 dic (paquete D):** tienda (tarjeta «Desde $X» con botones si hay ≤4 opciones, «Elegir calibre» si hay más), ficha con selector de opción y precio/existencias de cada una, carrito con cambio de opción y precio por opción, pedido `{ productoId, opcionId, cantidad }` y pedidos mostrando «Calibre .22». Panel: editor de opciones en el producto (nombre, valor, SKU sugerido, precio, activa, orden; lista completa con `version`; volver a simple), precio general calculado, existencias por opción (entrada en el producto e Inventario con `opcionId`, `GET /api/inventario/{id}/opciones`), historial con la opción. El importador aún omite productos con variaciones hasta el paquete E (F30). **Validado por Thiago (29 nov–1 dic).** |
> | **F28 · Subcategorías de la tienda («Producto > Tipo > Marca»)** ([contrato](SUBCATEGORIAS-TIENDA.md)) | **Publicado (PR #4).** | **Conectado 1 dic (paquete C):** tienda `/tienda` (solo principales) → `/tienda/{categoría}` (tipos + marcas + productos de la familia) → `/tienda/{categoría}/{tipo}` → `/tienda/{categoría}/{tipo}/{marca}`; `/tienda/{categoría}/{marca}` sigue funcionando si no es un tipo. Vista previa con ruta completa. Panel → Productos → Categorías en árbol, «Pertenece a» y «Agregar tipo dentro de…»; slug único por nivel. Editor de productos: solo categorías sin tipos o tipos («Munición › Pellets»). Importador: «Categoría > Tipo» del CSV crea el tipo dentro de su categoría; exportar usa la misma ruta. **Validado por Thiago (29 nov–1 dic).** |
> | **F30 · Importación masiva transaccional** ([contrato](IMPORTACION-PRODUCTOS.md)) | **Publicado (PR #4).** | **Conectado 1 dic (paquete E):** el importador arma el lote JSON desde el CSV de WooCommerce (simples y `variable`+`variation` como producto con opciones F29; «Categoría > Tipo» F28; marca; categoría/marca por id si se eligió «Usar existente»), lo valida solo con `soloValidar=true` en cada cambio (resultado y mensaje de la API por fila), aplica con `soloValidar=false` + `Idempotency-Key` estable por contenido (422 = errores por fila, no se guarda nada) y después sube las fotos por SKU con los `productoId` definitivos. Existencias = saldo objetivo; sin «Publicar todos» un borrador del archivo no despublica un producto existente. Exportar incluye variaciones. **Validado por Thiago (29 nov–1 dic).** |
> | **F31 · Reporte de eventos** ([contrato](REPORTES-EVENTOS.md)) | **Publicado en Azure (comprobado 9 dic).** Ampliación comercial pendiente de OQ-04. | **Frontend conectado 2 dic (paquete F):** Reportes → «Eventos» con filtro de estado (Todos/Publicado/Borrador/Archivado), fechas por inicio (rango hasta 60 días adelante), KPIs por estado, cupo «No definido» y CSV por la API. Sin inscritos ni ingresos. Si la ruta da 404 muestra «pendiente». Por validar cuando se publique. |
> | **R05 · Mercado Pago** (credenciales, HTTPS, webhook en Azure) | **Sustituido por Clip (9 dic, Kevin).** Mercado Pago ya no se usará; Clip publicado en Vercel Production según Kevin. | Frontend: cobro con **Clip** (`ClipCheckout`, hecho por Kevin) en reservas y pedidos; Configuración → Pagos muestra «Clip · activo/apagado en este sitio». Por validar en producción. |
> | **R06** · llegada con QR, cartas responsivas, última visita (F14) | **R06.1/R06.2 publicados en Azure (comprobado 9 dic). Admisión bloqueada por R06.3 (responsivas).** | **Frontend conectado 2 dic (paquete H):** cliente → QR de llegada en la confirmación de reservas pagadas (`GET /api/reservas/{id}/qr`, enlace «Ver mi código QR» en el perfil, asistencia en la lista). Panel → Reservas: «Escanear QR» (`leer-qr`, solo localiza), columna Asistencia y ficha «Llegada» (ventana, pago, responsivas, bloqueo del servidor; «Registrar llegada» con QR = sello, manual = visita sin sello; «No asistió» tras la tolerancia; resultado de fidelidad y «Recompensa entregada» si hay canjeable). Base R06.3 implementada el 15 dic; integrar canvas/revisión y mantener el bloqueo mientras falte texto oficial o firmas revisadas. Rutas 404 → «pendiente». Por validar cuando se publique. |
> | **R08 · Historial/reportes de reservas** ([contrato](REPORTES-RESERVAS.md)) | **Publicado en Azure (comprobado 9 dic).** | **Frontend conectado 2 dic (paquete F):** Reportes → «Reservas» con filtro de **Pago** y otro de **Asistencia** (Sin registrar/Asistió/No asistió), KPI «Asistieron» desde `asistencia` (todo el filtro), columnas Asistencia y «Cierre de asistencia» (fecha + con QR/manual/ausencia), CSV con ambos filtros. Si la API aún no envía `asistencia`, el KPI dice «Pendiente». Por validar cuando se publique. |
> | **R07** · envío de avisos por correo/WhatsApp | Pendiente | Plantillas guardadas (F10), sin envío. |
> | **F32 · Tarjeta de fidelidad** ([contrato de base](FIDELIDAD.md)) | **F32.1/F32.2 publicados; reemplazados por F32.3 (tarjeta por paquetes pagados) cuando Kevin active `ModoPaquetes`.** | **Frontend ajustado al contrato final 2 dic (paquete G):** distingue `recompensasPendientes` (ganadas) de `recompensasCanjeables` (listas): «Recompensa entregada» solo aparece si hay canjeables; si no, explica que se entrega en la próxima visita con QR. Aviso «Aún sin sellos automáticos» en la ficha mientras `llegadasIntegradas=false`; ajustes solo con tarjeta activa; tras ajustar se vuelve a consultar (replay); al canjear, alerta con el premio histórico (`recompensaEntregada`); folio = `PCP-` + UUID. Validado en modo pendiente (1 dic); por validar con la API publicada. |
> | **F32.3.1 · Matrículas y menores** ([contrato](CLIENTES-PERSONAS.md)) | **Terminado en backend, 3 dic; migración aplicada; publicado en Azure (comprobado 9 dic).** | **Frontend conectado y validado por Thiago 9 dic (paquete I):** Perfil → «Mi número y familia» (matrícula con «Copiar», fecha de nacimiento del adulto, menores: agregar, editar, desactivar). Panel → Clientes: matrícula en lista/búsqueda/ficha y «Menores a cargo» con alta y corrección asistida. Ruta 404 → «pendiente». |
> | **F32.3.2 · Beneficiarios de reservas** ([contrato](BENEFICIARIOS-RESERVA.md)) | **Implementado en backend, 8 dic, desde `dev`; migración aplicada; publicado en Azure (comprobado 9 dic).** | **Frontend conectado y validado por Thiago 9 dic (paquete J):** en `/reservar` (paso Participantes) y en la reserva de mostrador cada línea elige «Paquetes para» (Yo / menor del titular / otra persona por número / Sin número) y cuántos paquetes lleva; el nombre (y nacimiento conocido) se copian de la persona. Flujo: POST con `cantidadPaquetes` → PUT del lote completo (solo si todos tienen número) → recargar total y versión → pago. Si el PUT falla, la reserva se conserva: «Reintentar asignación» (mismo `idOperacion`) o «Continuar sin números». Detalle del panel y confirmación muestran paquetes y número por participante. |
> | **F32.3.3 · Unidades por beneficiario** ([contrato](UNIDADES-PAQUETES.md)) | **Implementado en backend, 9 dic, desde `dev`; migración aplicada; publicado en Azure (comprobado 9 dic).** | **Frontend conectado 9 dic (paquete J), por validar:** ver F32.3.2 (cantidad por participante, total = precio × paquetes). |
> | **F32.3.4 · Libro individual de sellos** ([contrato](SELLOS-PAQUETES.md)) | **Implementado en backend, 9 dic; apagado por defecto; publicado en Azure (comprobado 9 dic).** | **Frontend conectado 9 dic (paquete K), por validar:** Perfil → «Mi tarjeta PCP» usa `GET /api/fidelidad/paquetes/yo` (casillas con sellos vigentes, conteos Vigentes/Vencidos/Usados, aviso «vencen pronto» ≤ 30 días, compras con fecha de obtención/vencimiento) y «Tarjetas de mis menores» (`/menores/{id}`). Panel → Clientes → ficha: tarjeta del cliente y de sus menores (`/api/administracion/fidelidad/paquetes/clientes/{id}`, `clienteId` de `/api/perfiles`). Configuración muestra el estado (activa/apagada) y pliega el programa anterior por visitas. Programa apagado y sin historial → «aún no está activa». **Falta en la API (Kevin):** premio «paquete básico 30», su canje y vigencia; con 10+ sellos solo se avisa que el canje llega pronto. **9 dic:** Kevin informa que ya se puede activar; el frontend lee `programaHabilitado` (Configuración → «Estado: activa/apagada») y muestra los sellos en cuanto haya pagos acreditados. **Solicitud a Kevin:** el repositorio y los MD aún no incluyen premio «paquete básico 30», canje ni vigencia de premios; si ya existen en Azure, documentar rutas y respuesta (por ejemplo `premiosDisponibles` y POST de canje) para conectarlos. |
>
> Dependen de **decisión del cliente** (no de Kevin): OQ-02 membresías CARTAQ (F12), OQ-04 inscripción a eventos, OQ-05 pedido y cobro de alimentos, OQ-01 cancelaciones (F06).
>
> **Frontend validado por Thiago (26 nov):** pasos 0–12, subidas reales a Storage (paso A), F18 con Administrador (paso B), textos y contacto (paso C), rol Recepción, portadas en vista previa, aviso de eliminar, alertas del sitio público y celular/tableta (paso D).

> **Storage en Azure · actualización de Kevin, 25 nov 2026:** `Supabase__PublishableKey` y `Supabase__Url` ya están configuradas en App Service. El bloqueo anterior por falta de configuración se retira como tarea pendiente. **Falta verificar una subida real con sesión autorizada** en galería, imágenes de productos, logos de marcas y portadas del blog; configurar las claves no da esas pruebas por aprobadas.
>
> **Blog · portada (25 nov):** frontend **conectado** (paso 10): Contenido → Blog → editor → «Portada» sube el archivo a `POST /api/administracion/blog/{id}/portada` (artículo guardado; reintento con el mismo `idOperacion`; 409 = recargar). Claves de Storage configuradas por Kevin el 25 nov; **pendiente repetir la carga real** para comprobar que se resolvió el 503 anterior. También comprobar galería, logos de marcas y foto de producto. La alternativa de URL https se conserva.
>
> **Portadas de página (F21, backend terminado 27 nov):** tabla, bucket `pcp-portadas` y cuatro rutas implementados; migración aplicada. Frontend preparado; pendiente publicar la API y comprobar con sesión real. [Contrato](#f21--portadas-de-página-contrato-para-backend--25-nov-2026).
>
> **Eliminar productos (F22, backend terminado 27 nov):** `DELETE /api/productos/{id}` solo sin historial ni imágenes compartidas; incluye auditoría y limpieza reintentable de Storage. Botón listo en el panel; pendiente publicar y comprobar con sesión real. [Contrato](ELIMINAR-PRODUCTOS.md).

**En paralelo, frontend puede conectar configuración operativa, paquetes, blog, inventario, historial de clientes y reportes a sus endpoints existentes.** Coordinar cada conexión antes de cambiar el contrato.

## Cómo mantenerlo

- Backend: actualizar el estado de la API, migraciones, pruebas y documentación al cerrar cada bloque.
- Frontend: actualizar su columna cuando sustituya la simulación por llamadas reales y compruebe el flujo. Desde el 24 nov, las nuevas integraciones frontend quedan a cargo del compañero; este trabajo se concentra en backend salvo nueva indicación.
- Marcar un bloque como **integrado** solo cuando backend y frontend se hayan probado juntos.
- Si cambia una regla con el cliente, registrar aquí la decisión y su fecha, y actualizar la guía afectada.
- No marcar como resuelto algo que todavía dependa de credenciales, contenido o una respuesta del cliente.
- No fijar fechas de entrega sin acordarlas entre el equipo.

Estados: **Terminado**, **En curso**, **Parcial**, **Pendiente**, **Por confirmar** y **Pospuesto**. El alcance de cada estado se indica en la tabla; no implica que todo el sitio esté listo para producción.

## 1. Base disponible

| Módulo | Backend | Frontend / integración |
| --- | --- | --- |
| Supabase Auth, login, registro, recuperación, perfiles y roles | Terminado; validación JWT, roles Cliente/Recepción/Administrador y administrador inicial | El flujo de autenticación fue comprobado por el equipo. |
| Catálogo de alimentos, playeras y decorativos no funcionales | Terminado para gestión básica, categoría, imagen y notas Markdown | Catálogo de tienda conectado cuando `VITE_DATA_SOURCE=api`. **Probado (21 nov):** `/admin/productos` conectado para playeras y artículos (categorías 2 y 0): listar, crear, editar, foto, visible/oculto y entradas de inventario; probado con sesión de Administrador y reflejado en `/tienda`. Sin tallas en la API. **En curso (21 nov):** catálogo de armas conectado a la categoría 3 (decisión del backend): panel Productos → Catálogo de armas y página pública `/catalogo`; no vendible, precio vacío = «Por cotizar», datos del rifle en `especificacionesTecnicas` (`tipo`, `calibres`, `modoDisparo`, `destaca`, `resumen`, `ficha`). Pendiente prueba con Administrador. |
| Imágenes de productos | Terminado el endpoint de carga y la relación de múltiples imágenes | Pendiente primera carga completa contra Storage con una sesión real y conexión del editor/galería de producto. |
| Pedidos de clientes y pagos manuales | Terminado el flujo básico: crear, consultar, registrar/confirmar pago, cancelar pendientes y recoger | **Probado (21 nov):** checkout crea el pedido real (`POST /api/pedidos`, requiere sesión, idOperacion estable en reintentos); página del pedido, «Mis pedidos» en perfil y cancelación por el cliente. `/admin/pedidos` conectado: lista, detalle, clientes (`GET /api/perfiles`, solo Administrador), pago manual (registrar + confirmar), recogida y cancelación. Sin Mercado Pago (R05): el pedido queda «Pendiente de pago» y el club registra el pago. Estados del diseño «Preparando»/«Listo para recoger» no existen en la API. Probado de punta a punta con cliente y Administrador. |
| Inventario | Terminado: movimientos, existencias, mínimos, alertas, búsqueda y paginación; categoría interna Consumible (4), no vendible y oculta en tienda | **Probado (21 nov):** `/admin/inventario` conectado: existencias de tienda, alimentos y consumibles con alertas (bajo mínimo/agotado/inactivo), filtros y búsqueda, entradas/salidas/ajustes con UUID estable, mínimo por artículo, activar/desactivar y crear consumible; historial por artículo. Probado con Administrador. |
| Órdenes de alimentos · A01 | **Base implementada; desactivada para producción.** Recibido → EnPreparacion → Listo → Entregado, pago separado, cobro local manual y descuento al entregar; versiones, reintentos, historial y auditoría. [Contrato](ORDENES-ALIMENTOS.md). | **Frontend conectado (29 nov, Thiago):** `/alimentos` con carrito, notas, «Enviar pedido» (con cuenta), folio `ALI-xxxxxxxx` y seguimiento automático; `/admin/alimentos` → pestaña «Pedidos» (bandeja con preparar → listo → cobro tarjeta/transferencia → entregar, alta en mostrador con cliente o visita) y pestaña «Carta». Probado con API simulada en escritorio y celular. **Validado por Thiago con el módulo apagado (29 nov):** carta sin pedido, aviso en panel, pestañas Pedidos/Carta, celular. **Falta validar con el módulo activo.** **Falta en Azure: activar `Alimentos__OrdenesHabilitadas=true`** (hoy escrituras → 503; el sitio muestra solo la carta y el panel avisa). Solicitud F26 (bandera de lectura). Pendientes OQ-05, pago online y reportes propios. |
| Membresías CARTAQ | V1 implementada en backend, 15 dic | [Reglas autorizadas por Kevin](CARTAQ-V1.md): revisión presencial, pago, activación, renovación anticipada/vencida, regularización y recarga configurable al 50%. Pendientes publicación e integración por Thiago; sin cobros reales ni recurrencia. |
| Historial del cliente | Terminado para perfil, pedidos, pagos y membresías | **Probado (21 nov):** `/admin/clientes` conectado: lista de clientes (`GET /api/perfiles?rol=Cliente`), ficha con historial (pedidos, pagos, membresías), activar/desactivar cuenta y WhatsApp. Sin cartas responsivas ni última visita (no existen en la API). Probado con Administrador. **24 nov (F14):** agrega correo y reservas del cliente; pendiente prueba. |
| Reportes CSV/JSON | Terminado para pedidos, pagos, membresías e inventario | **Probado (21 nov):** `/admin/reportes` conectado con datos reales: ventas de tienda (pedidos), ingresos (pagos confirmados), membresías (con socios vigentes hoy) e inventario; rango de fechas en días del club, KPIs, gráfica diaria, tabla con nombre del cliente y CSV generado por la API. Reservas, alimentos y eventos se muestran como «pendiente» (sin datos de ejemplo). Probado con Administrador. |
| Blog | Terminado: borradores, programación, publicación, archivo, filtros y auditoría | **Probado (21 nov):** conectado. Panel `/admin/contenido` → pestaña Blog: crear/editar con `version`, slug, resumen, categoría, portada por URL, destacado, Markdown con barra de formato y vista previa, publicar ahora, programar (hora del club), despublicar y archivar. Público `/blog` y `/blog/:slug` leen la API y renderizan Markdown de forma segura (`react-markdown`, sin HTML crudo). Galería, textos y avisos muestran «pendiente». Probado con Administrador. |
| Configuración operativa, líneas y bloqueos | Terminado el punto R01; migración aplicada en Supabase | **Probado (21 nov):** `/admin/configuracion` conectado: horario semanal con primer/último turno, reglas (actividad, margen, apartado, anticipación, llegada/tolerancia) con `version`, 15 líneas (nombre/activa) y bloqueos (crear/quitar, hora del club). Staff real: lista Administrador/Recepción, dar acceso a un cliente registrado y quitarlo (`PATCH /api/perfiles/{id}/acceso`). Plantillas de WhatsApp/correo de avisos siguen locales (sin API). Probado con Administrador. |
| Paquetes y consumibles | Terminado R02: gestión por persona, precios general/CARTAQ opcional, composición, versiones, permisos y catálogo público | **Probado (21 nov):** `/admin/paquetes` conectado: lista con estado (visible al reservar / activo oculto / inactivo), crear y editar con `version`, código, incluye/requisitos (Markdown), precio general y CARTAQ (vacío = pendiente), activar/desactivar y composición de consumibles por persona; crear consumible interno (categoría 4) desde el editor. Recepción solo lectura. Sin «renta de rifle» (no existe en la API). Falta cargar el catálogo real del cliente y conectar `/reservar` (siguiente bloque). Probado con Administrador. |
| Consulta de disponibilidad | Terminado R03.1 y ampliado en R03.2: turnos, mapa, bloqueos, anticipación y apartados vigentes | **Probado (21 nov):** `/reservar` consulta los próximos 8 días (`GET /api/disponibilidad` con `personas`) y muestra días, turnos y mapa de líneas con el motivo real de cada turno/línea (No disponible, Bloqueada, Inactiva, Ocupada). Probado con cliente. |
| Apartados temporales | Terminado R03.2: selección atómica de líneas, plazo configurable, idempotencia, privacidad y expiración lógica | **Probado (21 nov):** `/reservar` aparta N líneas (una por persona) con UUID estable en reintentos y contador de vencimiento; si vence o hay 409, recarga disponibilidad. Probado. |
| Galería del sitio | **Implementada en backend y conectada en frontend, 24 nov; migración aplicada** | Álbumes/fotos, carga, orden, publicación y visor. Pendiente despliegue y primera carga con Administrador real. [Contrato](GALERIA.md). |

Última verificación del backend al cerrar R03.2: **291 pruebas aprobadas**, incluidas las pruebas PostgreSQL en esquemas temporales. Las migraciones de blog, configuración operativa, paquetes/consumibles y apartados están aplicadas en Supabase. Esta cifra es evidencia de ese cierre, no una sustitución de las pruebas de cambios posteriores.

## 2. Orden de trabajo de reservaciones

Los IDs R01–R08 son estables para usarlos en mensajes y tareas. No son los números del plan anterior de mejoras, cuyo punto 5 era blog/galería.

| ID | Bloque | Estado backend | Dependencias y criterio de cierre |
| --- | --- | --- | --- |
| R01 | Configuración operativa, horarios, líneas y bloqueos | **Terminado** | Endpoints con permisos, auditoría, versiones, valores iniciales y migración aplicada. Panel conectado y validado (paso A3, Configuración). |
| R02 | Paquetes y consumibles | **Terminado — backend** | Gestión implementada, composición por persona, tarifa general/CARTAQ opcional, consumibles internos, permisos, auditoría y concurrencia. Migración aplicada. Panel conectado y validado (paso A4, Paquetes); falta recibir/cargar el catálogo definitivo; no se inventaron paquetes reales. |
| R03 | Disponibilidad y apartados temporales | **Terminado - backend; concurrencia omitida en el cierre R03.3** | Consulta y apartados implementados. R05 agrega la confirmación de reservas y pagos; ver [MERCADO-PAGO.md](MERCADO-PAGO.md).
| R04 | Reservaciones web y de mostrador | **Parcial - R04.1 y R04.2 terminados en backend; integracion de `/admin/reservas` pendiente** | R04.2 agrega mostrador y consultas administrativas; migracion aplicada en Supabase. Confirmacion y ocupacion pagada dependen de R05. El wizard `/reservar` esta conectado a R04.1. **Frontend (24 nov):** `/admin/reservas` conectado a R04.2 (lista, mapa, detalle y mostrador); ver F18/F19. |
| R05 | Mercado Pago en entorno de pruebas | **En curso — checkout, webhook y conciliación manual/programada implementados** | Progreso persistente, lotes y reintentos; tarea deshabilitada por defecto. Migración de conciliación aplicada en Supabase el 24 nov. Pendientes credenciales, HTTPS, frontend y sandbox. Ver [MERCADO-PAGO.md](MERCADO-PAGO.md). |
| R06 | Responsivas, llegadas y ausencias | **R06.1/R06.2 y base R06.3 implementados en backend, 15 dic** | [Llegadas](LLEGADAS.md) y [responsivas](RESPONSIVAS-BASE.md): firma por adulto/tutor y revisión reales conectadas a admisión. Texto oficial/retención pendientes del cliente; demos no habilitan llegada. Publicar API e integrar pantallas por Thiago. |
| R07 | Avisos y solicitud de factura | **Pendiente** | R05/R06, correo correcto, proveedor de correo/WhatsApp y datos fiscales acordados. QR en perfil y avisos. Captura fiscal para facturación del club, sin emitir CFDI automáticamente. |
| R08 | Historial y reportes de reservas | **Terminado en backend, 2 dic; por publicar e integrar** | [Contrato](REPORTES-RESERVAS.md): historial con asistencia/última visita (R06.1), reporte con filtro y campos de asistencia, indicadores globales y CSV ampliado. Sin migración ni frontend. Admisión real sigue condicionada a responsivas R06.3; consultar reportes no la habilita. |

R03.2 ya crea apartados reales y libera su capacidad lógica al vencer, sin esperar a borrar registros. **Todavía no existen reservas confirmadas ni integración de pagos en ese flujo**. Eso corresponde a R04/R05.

### Entregas de R03

| ID | Entrega | Estado |
| --- | --- | --- |
| R03.1 | Consulta pública de turnos y mapa de líneas usando configuración, paquetes y bloqueos. | **Terminado — backend**. [Contrato y límites](DISPONIBILIDAD.md). |
| R03.2 | Crear apartados temporales con el plazo configurado y evitar empalmes entre clientes. | **Terminado — backend**. [Contrato](APARTADOS.md). Revalidación, grupos atómicos e idempotencia probados con solicitudes simultáneas. |
| R03.3 | Cierre de vencimientos, conservación/consolidación de registros y pruebas ampliadas de límites. | **Terminado — backend**. Historial paginado propio, filtros y corte UTC coherente; conservación sin borrado. Por indicación del usuario se omiten las pruebas de concurrencia de este cierre. |

La anticipación máxima se interpreta provisionalmente como una ventana móvil de 48 horas. La distinción entre 48 horas y dos fechas locales sigue pendiente del cliente. La consulta ya incluye apartados vigentes, pero todavía no comprueba stock ni incorpora reservas confirmadas.

### Entregas de R04

| ID | Entrega | Estado |
| --- | --- | --- |
| R04.1 | Reserva web desde apartado propio, participantes, copias de datos e historial propio. | **Terminado — backend**. [Contrato](RESERVAS-WEB.md). Tarifa general; beneficio CARTAQ por participante pendiente de definición. Sin confirmación de pago. |
| R04.2 | Reserva de mostrador para cliente registrado, actor empleado separado y horario inmediato. | **Terminado — backend; migración aplicada y tres pruebas HTTP aprobadas.** `POST /api/reservas/mostrador`; listado/detalle administrativo; permisos de Recepción/Administrador. Checkout QR queda en R05. |

### Entregable esperado de cada bloque

- Contrato documentado y ejemplos HTTP para frontend.
- Permisos y validaciones de negocio implementados.
- Migración, cuando corresponda, verificada antes de aplicarse.
- Pruebas relevantes aprobadas, incluidas concurrencia y PostgreSQL si afectan capacidad, pagos o inventario.
- Registro de qué quedó conectado en frontend y qué sigue pendiente.

## 3. Trabajo que frontend ya puede tomar

| Prioridad | Trabajo | Referencia |
| --- | --- | --- |
| 1 | Conectar configuración, horarios, líneas y bloqueos; respetar diferencia entre Administrador y Recepción. | [OPERACION.md](OPERACION.md) |
| 2 | Conectar gestión y catálogo de paquetes, composición y categoría interna de consumibles. | [PAQUETES.md](PAQUETES.md) |
| 3 | Conectar editor y consulta pública del blog; renderizar Markdown de forma segura. | [BLOG.md](BLOG.md) |
| 4 | Conectar inventario, historial de clientes, pedidos y gestión de productos a los contratos actuales. | Swagger y [ejemplos HTTP](../PCP-Shooting/PCP-Shooting/PCP-Shooting.http) |
| 5 | Conectar reportes existentes, sin presentar reservas/eventos de demostración como resultados reales. | [REPORTES.md](REPORTES.md) |
| 6 | Completar carga de imágenes con JWT real y verificar el resultado en el catálogo. | [IMAGENES-API.md](IMAGENES-API.md) |
| 7 | Conectar horarios/mapa y apartados propios con contador y UUID estable en reintentos. Mantener deshabilitada la confirmación/pago de reservas hasta R04/R05. | [DISPONIBILIDAD.md](DISPONIBILIDAD.md), [APARTADOS.md](APARTADOS.md) |

El equipo acuerda qué toma cada uno antes de modificar archivos compartidos. El panel guarda actualmente buena parte de sus acciones en un almacén de demostración local; debe reemplazarse módulo por módulo.

## 4. Reglas confirmadas para los próximos módulos

Estas reglas se recopilaron del cuestionario del cliente y las aclaraciones del equipo del **22 de noviembre de 2026**. Algunas son configuración ya persistida; otras son requisitos para módulos aún pendientes.

- Hora local del club: Cancún. Atención martes a domingo, 08:00–18:00; lunes cerrado.
- Primer inicio reservable 11:00, último 15:30. Actividad de 10 minutos más margen de 5: inicios cada 15 minutos. El paquete se vende por actividad/tirada, no como tiempo de renta.
- 15 líneas equivalentes, una persona por línea. El flujo de participantes y asignación de varias líneas se concretará en R03/R04.
- Apartado de pago de 10 minutos por defecto, modificable por Administrador. Cada apartado conservará el vencimiento que recibió al crearse.
- Reservas web con cuenta: mínimo una hora antes, máximo dos días antes. El corte exacto de los dos días —48 horas o límite por fecha local— debe acordarse antes de implementarlo.
- Precio por persona. Admiten precios temporales en cero durante desarrollo; falta el catálogo y no debe asumirse que cero habilita cobros reales o acceso gratuito en producción.
- Desde nueve años; menores con tutor. Responsiva por participante, con mecanismo y texto pendientes.
- Equipo propio únicamente para miembros CARTAQ; falta cerrar cómo verificar el beneficio y si cambia el precio.
- Sin cancelación/reprogramación ni devolución por decisión del cliente en el flujo ordinario. Los errores de cobro, pagos tardíos, duplicados y contracargos requieren tratamiento propio; no se consideran resueltos por esa regla.
- Llegada desde tres minutos antes y tolerancia de tres minutos. Al vencer sin llegada, marcar **No asistió**, conservar el pago y liberar la línea. No descontar consumibles si no se realizó la actividad.
- Al registrar llegada, marcar la reserva utilizada y descontar consumibles una sola vez. Validar pago y responsivas antes de admitir la llegada.
- Recepción y Administrador pueden generar reservas de mostrador para ese momento si hay disponibilidad; excepción al mínimo de una hora.
- Cobro de reservas de mostrador mediante Mercado Pago: QR con enlace al checkout como opción principal; abrir el mismo checkout en el dispositivo del club como alternativa. Sin registro de efectivo ni terminal externa en ese flujo.
- No almacenar datos bancarios ni de tarjeta. QR de pago y QR de llegada son distintos; escanear un QR de pago no confirma la reserva.
- Tarjeta de débito/crédito y saldo de Mercado Pago. Solo pagos inmediatos para reservas, sin OXXO.
- Tienda con recogida local, sin envíos. La reserva se confirma con pago completo verificado por backend, nunca solo por la pantalla de retorno.

## 5. Definiciones y accesos pendientes

| Tema | Qué falta | Trabajo afectado |
| --- | --- | --- |
| Paquetes | Nombres, precios, tarifas CARTAQ, tiros, blancos y demás consumibles/cantidades. | R02, R03, R06 |
| Paquetes/tiros adicionales | Confirmar si se compran en línea, en el club o ambos, y cómo afectan la ocupación de la línea. | R02–R04 |
| Anticipación máxima | Precisar si dos días son 48 horas o dos fechas del calendario local. | R03/R04 |
| Pago fuera de plazo | Regla acordada (22 nov): los 10 minutos limitan el inicio del checkout. Si se inicia antes de vencer, el backend mantiene la línea ocupada mientras Mercado Pago procesa; aprobación tardía confirma la reserva. Rechazo/cancelación libera la protección. | R05 |
| Cuenta de Mercado Pago | El cliente indicó que debe abrirla. Identificar al responsable que dará acceso a la aplicación/credenciales (pregunta 4.2). | R05 y producción |
| Pruebas de Mercado Pago | Crear/configurar la aplicación, entorno de pruebas, tarjetas/cuentas necesarias y URL HTTPS de notificaciones. | R05 |
| Reserva de mostrador | Resuelto: cliente registrado obligatoriamente, por sí mismo o con ayuda de Recepción; se selecciona su perfil activo, sin usar la cuenta del empleado. | R04 |
| Responsivas | Texto oficial aprobado y conservación. Firma por adulto/tutor, revisión y privacidad ya implementadas en la base R06.3. | R06 |
| Correo de avisos | El recibido tiene dos arrobas: confirmar dirección correcta y configurar el envío. | R07 |
| WhatsApp | Proveedor, acceso, plantillas y automatización acordada; el número de contacto no basta para enviar mensajes automáticamente. | R07 |
| Facturación | Datos fiscales que capturará el sitio y procedimiento de entrega al club. Sin CFDI automático. | R07 |
| Alimentos | Confirmar pago en línea o en el club y completar el flujo específico de preparación/entrega. | Pedidos de alimentos |
| CARTAQ | Planes, precios, beneficios, vigencia y condiciones de renovación/cancelación. | Membresías y tarifas R02 |
| Contenido real | Imágenes, textos, precios y datos del negocio definitivos. | Catálogo, blog, galería y publicación |

Las preguntas 3.8 y 4.2 ya fueron explicadas al cliente: **3.8 está resuelta** con las aclaraciones de mostrador y pago; **4.2 sigue pendiente**. No volver a tratarlas a ambas como pendientes.

## 6. Después del flujo de reservas

| Trabajo | Estado / alcance siguiente |
| --- | --- |
| Compras de tienda con Mercado Pago | Pendiente conectar pedidos existentes a checkout y notificaciones, revisar stock durante pago, entregas y conciliación. Reutilizar lo preparado en R05. |
| Suscripciones CARTAQ automáticas | Investigación realizada; **sin implementación**. El usuario pidió explorar cobro periódico hasta cancelar, pero falta confirmar con el cliente los planes y condiciones antes de sustituir la renovación manual original. |
| Galería del sitio | **Implementada el 24 nov** según diseño aceptado, con Storage público y migración aplicada. Ver [contrato y pendientes reales](GALERIA.md). |
| Eventos e inscripciones | **V1 implementada en backend, 15 dic.** Catálogo conservado; operación configurable, cupo/grupos/edades, pago Clip, QR y cambios administrativos con historial. [Contrato vigente](EVENTOS-V1.md). Sin reembolsos automáticos ni sustitución de responsivas. Pendientes publicación e integración por Thiago. |
| Alimentos y preparación | **Parcial — carta pública disponible en backend, 24 nov.** Lista/detalle de productos Alimento activos/vendibles, con precio, imagen, notas y stock. Gestión existente para Administrador/Recepción. Flujo específico y método de pago pendientes de OQ-05. [Contrato](ALIMENTOS.md). |
| Otros contenidos | Textos institucionales/contacto/redes y formulario con bandeja implementados y conectados en código el 24 nov; migraciones aplicadas. Avisos públicos terminados en backend (24 nov); **frontend conectado 25 nov** (Contenido → Avisos y franja en el sitio), pendiente prueba con Administrador. [Contenido](CONTENIDO-SITIO.md), [contacto](CONTACTO.md), [avisos públicos](AVISOS-PUBLICOS.md). |
| Producción | Configuración por ambiente, secretos, HTTPS, correo, monitoreo, copias/restauración, pruebas conjuntas y despliegue. No dar por listo el sitio solo porque pasen las pruebas del backend. |

## 7. Historial breve

| Fecha | Avance o decisión |
| --- | --- |
| 20 nov 2026 | Backend del blog terminado, migración aplicada y guía publicada. |
| 20 nov 2026 | Revisadas respuestas del cliente; acordados turnos de 15 minutos, apartado configurable, ausencias y reserva de mostrador con pago Mercado Pago. |
| 20 nov 2026 | R01 terminado: configuración operativa, siete horarios, 15 líneas y bloqueos con permisos/auditoría/concurrencia. Migración aplicada y 232 pruebas aprobadas. |
| 20 nov 2026 | Creado este roadmap. Próximo bloque: R02. Galería continúa pospuesta. |
| 20 nov 2026 | R02 terminado en backend: paquetes por persona, tarifa CARTAQ opcional, consumibles internos, composición y control de concurrencia. Migración aplicada, 257 pruebas aprobadas; siguiente R03. |
| 20 nov 2026 | R03.1 terminado: GET público de disponibilidad con horarios, líneas, bloqueos, margen y anticipación. Lectura consistente PostgreSQL, 277 pruebas aprobadas, sin migración. Siguiente R03.2. Corte de 48 horas provisional. |
| 21 nov 2026 | Frontend: panel de tienda conectado y probado; catálogo de armas usa la categoría 3 por indicación del backend. |
| 21 nov 2026 | Frontend: configuración operativa (R01) y staff conectados en el panel y probados. |
| 21 nov 2026 | Frontend: panel de paquetes y consumibles (R02) conectado y probado. |
| 21 nov 2026 | Frontend: reservaciones web conectadas (disponibilidad, apartados, reserva con participantes, confirmación y perfil). Solicitudes al backend en §8. |
| 21 nov 2026 | Frontend: inventario y clientes (historial, cuenta, membresía) conectados y probados. Nuevas solicitudes F12–F14. |
| 21 nov 2026 | Frontend: reportes conectados y probados (pedidos, pagos, membresías, inventario). Solicitud F15. |
| 24 nov 2026 | Frontend paso 5 (F13): `/admin/inventario` → pestaña «Historial general» (solo Administrador) con `GET /api/inventario/movimientos`: búsqueda por artículo/SKU, tipo, rango de fechas del club, paginación de 25 y columna «Registró» (`actorNombre`); el historial por artículo también muestra el usuario. Probado con Administrador. |
| 24 nov 2026 | Frontend paso 6 (F14): ficha de `/admin/clientes` con correo de Supabase Auth y reservas paginadas (`paginaReservas`), enlace a `/admin/reservas?fecha=…&reserva=…` (abre el día y el detalle). Paso 5 probado con Administrador. Paso 6 probado con Administrador. Sigue pendiente en API: última visita (R06| 24 nov 2026 | Frontend: revisión responsiva de todo el sitio y panel (360, 390, 768 y 1000 px, con fichas, pestañas, mapa y formularios abiertos). Corregido: barras de filtros del panel en celular (chips se deslizan dentro de la pantalla), Fecha + Lista/Mapa en reservas, encabezados de sección, etiquetas de estado y textos largos (correos, SKU). Sin desbordes horizontales medidos. |
| 25 nov 2026 | Frontend paso 7 (F15): `/admin/reportes` conecta **Reservas** (`/api/reportes/reservas`, fechas = día de la actividad; KPIs con `importeConfirmado`, gráfica de pagadas, tabla con folio/cliente/paquete/personas/estado) y **Alimentos y bebidas** (`/api/reportes/alimentos`, una fila por partida pagada/recogida) con CSV de la API. Pedidos/pagos/membresías usan `nombreCliente`, `folio` y `productos` del JSON (se quitó la consulta aparte de perfiles). Eventos sigue «pendiente». Probado con Administrador. |
| 25 nov 2026 | Frontend paso 8 (avisos públicos): Contenido → **Avisos** con lista (filtro por estado calculado Vigente/Programado/Vencido/Inactivo), editor (título opcional, texto plano ≤1000, orden, «mostrar desde/hasta» en hora del club → UTC, activo), vista previa y 409 = recargar sin sobrescribir. Sitio: franja arriba del header en todas las páginas públicas (`GET /api/avisos-publicos`), se vuelve a consultar cada 5 min y al volver a la pestaña, se oculta sola al vencer y se puede cerrar por sesión. Paso 7 probado con Administrador. Paso 8 probado. |
| 25 nov 2026 | Frontend paso 9 (F10): plantillas de avisos en `/admin/configuracion` conectadas a `GET/PUT /api/administracion/avisos` (versión, 409, vista previa con marcadores, «Descartar cambios»); Pedidos rellena WhatsApp con la plantilla guardada. Nueva solicitud F20 (lectura para Recepción). Paso 8 probado con Administrador. Paso 9 probado. |
| 25 nov 2026 | Frontend paso 10 (F16): subida de portada del blog conectada (arrastrar/elegir JPG/PNG/WebP ≤ 5 MB, vista previa, «Reintentar subida», mensaje claro ante 503, quitar portada, alternativa URL https). Paso 9 probado. **En espera de Kevin** (Storage en Azure) para la prueba real. |
| 25 nov 2026 | Frontend paso 11 (eventos informativos): `/admin/eventos` conectado a `/api/administracion/eventos`; sitio `/eventos` con Próximos/Pasados (`proximos=true|false`) y nueva ruta `/eventos/:slug` (detalle Markdown seguro, fecha en hora del club, 404 → página no encontrada). Sin inscripciones/cupo/precio (OQ-04). Paso 10 validado en lo posible (subida real en espera de Kevin). Paso 11 probado. |
| 25 nov 2026 | Frontend paso 12 (alimentos): sitio `/alimentos` con la carta real (`GET /api/alimentos`: foto, descripción, notas Markdown seguras, precio, agotados al final; se vuelve a consultar cada 3 min y al volver a la pestaña; sin pedido en línea: «pide y paga en barra»). Panel `/admin/alimentos` (Administrador y Recepción): productos categoría 1 con KPIs, filtros, crear/editar (SKU, precio, notas), mostrar/ocultar, foto (503 hasta Storage) y entradas de inventario. Paso 11 probado. Probado con Administrador; foto del producto pendiente de Storage (503). Propuesta de pedido web en OQ-05. OQ-05 sigue abierta (pedido, pago, cocina). |
| 25 nov 2026 | Frontend: foto de fondo en el encabezado de Inicio (`public/img/hero-tirador.webp`, velo oscuro, cifras semitransparentes) y nuevo módulo **Panel → Portadas** (`/admin/portadas`, solo Administrador): portada por página, enfoque tocando la foto, velo suave/normal/fuerte, reutilizar imagen de otra página; `PageHero` la aplica según la ruta. En vista previa hasta F21 ([§ F21 al final de este documento](#f21--portadas-de-página-contrato-para-backend--25-nov-2026)). |
| 26 nov 2026 | Frontend: **alertas emergentes en todo el proyecto** (`src/lib/toast.ts` + `Toaster`): cada acción de guardar, editar, agregar, eliminar o subir que pasa por la API muestra un aviso verde (éxito) o rojo (error con el mensaje de la API); perfil también. Los errores **502/503/504 ahora muestran el mensaje de la API con su código** (antes «El servidor no pudo completar la solicitud»), para diagnosticar Storage. Galería: aviso de que las fotos suben **ocultas**. Las alertas van arriba a la derecha (celular: arriba, a todo el ancho). Un 404 sin mensaje (ruta inexistente en Azure) o un 405 ahora dice qué acción y ruta falló. Galería: los interruptores «Álbum publicado» y «Foto publicada» no mostraban su texto (corregido). Prueba de subida real (paso A): en Galería, «Guardar» devolvió **404 de ruta inexistente**; las rutas de galería sí existen en Azure, pendiente identificar la URL con la nueva alerta. |
| 26 nov 2026 | Frontend (UX): **un solo aviso por acción**. Los mensajes verdes dentro de las pantallas se quitaron en todo el proyecto: ahora solo sale la alerta emergente, con el texto específico de la pantalla, que reemplaza al genérico de la API. Los errores de una acción también salen solo como alerta. Siguen en pantalla los avisos que deben quedarse visibles: validación del formulario, error al cargar datos, «pendiente de backend», «Revisa tu correo», contador del apartado y «foto NO guardada». Lógica central en `FormAlert` (`inline` = fijo en pantalla) y `src/lib/toast.ts`. |
| 26 nov 2026 | Prueba real de subida (paso A): **Galería validada** con Azure/Storage (subir, publicar foto y álbum, visible en `/galeria`). Siguiente: foto de producto. Productos y Catálogo de armas muestran aviso fijo «foto NO guardada» si la subida falla. |
| 26 nov 2026 | Prueba real de subida (paso A): **foto de producto validada**. Siguiente: logo de marca (Contenido → Marcas), que ahora muestra un aviso fijo «logo NO guardado» si la subida falla. |
| 26 nov 2026 | Prueba real de subida (paso A): **logo de marca validado**. Siguiente: portada del blog (F16), que ahora muestra un aviso fijo «portada NO guardada» junto a «Reintentar subida» si la subida falla. |
| 26 nov 2026 | Prueba real de subida (paso A): **portada del blog validada** (la imagen se guarda en Storage). Corregido en frontend un **409 «El artículo cambió»**: la portada se sube sola al elegirla y cambia la `version`; guardar o escribir durante la subida mandaba la versión anterior. Ahora los botones de guardar se bloquean mientras sube, las ediciones no pisan la versión nueva y, si aun así hay 409, se carga la versión actual con un mensaje claro. Backend sin cambios (comportamiento correcto). Siguiente: foto de alimento. |
| 26 nov 2026 | Paso A: **portada del blog validada** sin 409. Siguiente prueba: foto de alimento («Kit de pollo», hoy sin imagen en `/api/alimentos`). Corregido en frontend: en Alimentos, escribir mientras subía la foto podía devolver el `imageUrl` anterior y, al guardar, el PUT (que reemplaza todo) borraba la foto; ahora las ediciones no pisan la foto nueva y no se puede elegir otra foto con una acción en curso. Productos y Armas ya bloqueaban Guardar durante la subida. |
| 26 nov 2026 | **Paso A terminado** (subidas reales a Storage: galería, producto, marca, portada del blog y alimento, validadas). Paso B: **F18 conectado** en `/admin/reservas` → Reserva de mostrador (`searchCounterClients` en `reservasAdminApi.ts`); Azure aún da 404, con respaldo para Administrador y aviso «pendiente» para Recepción. `ApiError.missingRoute` detecta rutas no publicadas aunque Azure mande el título en inglés «Not Found»; esos títulos ya no se muestran al usuario. **Kevin: falta publicar F18 en Azure.** |
| 26 nov 2026 | F18 validado con Administrador (respaldo `/api/perfiles`); Recepción en espera de que se publique. Revisión en Azure: **sin publicar** F18 (404), F19 (404), F21 portadas (404), F22 DELETE productos (405) ni webhook de Mercado Pago (404). Tablas «Módulos SIN API» y «Estado de integración» actualizadas. Siguiente (paso C): validar Textos del sitio (Contenido → Textos) y Contacto (formulario + Mensajes), conectados en código pero sin prueba con Administrador. |
| 26 nov 2026 | Paso C: **Textos del sitio y Contacto validados** con Administrador. Pendientes de validar del lado frontend (paso D): rol Recepción con cuenta real, Portadas en vista previa, aviso de «Eliminar producto» (F22 pendiente), alertas del sitio público (perfil, checkout, cancelar pedido, reservar) y revisión en celular/tableta reales. |
| 26 nov 2026 | **Paso D validado** (rol Recepción con cuenta real, Portadas en vista previa, aviso de eliminar producto, alertas del sitio público, celular/tableta). Frontend sin pendientes de validación propios; lo que falta es de Kevin o del cliente (resumen al inicio del documento). Siguiente: mejoras pedidas por Thiago. |
| 27 nov 2026 | Mejora 1 · **vista previa de producto** `/tienda/producto/:sku` (estilo tienda deportiva): galería grande (miniaturas en escritorio, deslizable con contador en celular), categoría, precio, «Quedan N», selector de tallas obligatorio con tallas agotadas tachadas, cantidad con tope de existencias, «Agregar al carrito» (abre el carrito en tableta/escritorio, alerta en celular), recolección en el club, descripción y notas Markdown, y «También te puede gustar». Se abre desde la foto o nombre en la tienda, la portada y el carrito. Precio/existencias salen del catálogo (la ficha `GET /api/productos/{sku}` no los trae). **Varias fotos: no existen en la API** (solo `imagenUrl`); solicitud **F23** a Kevin. |
| 27 nov 2026 | Mejora 1 validada. Ajuste: **toda la tarjeta de producto abre la vista previa** (enlace extendido sobre la tarjeta, borde y sombra al pasar el cursor, foco visible con teclado); «Agregar» sigue agregando sin abrir la página. |
| 27 nov 2026 | Mejora 1 · ajustes: **tallas seleccionables en la tarjeta de la tienda** (botones S/M/L/XL; «Agregar» exige talla y la manda al carrito, con alerta); sin borde negro al pasar el cursor (solo sombra, y solo con mouse); en la vista previa la **descripción larga se recorta a 6 líneas con «Leer más / Ver menos»** y la foto queda fija mientras se lee. |
| 27 nov 2026 | Mejora 2 · **tienda por categorías y marcas (F24, PRIORIDAD 1 para Kevin)**. Frontend completo: `/tienda` con botones de categoría con foto («Compra por categoría») y «Todos los productos»; `/tienda/{categoria}` con logos de marcas (salen de los productos) y productos; `/tienda/{categoria}/{marca}`; vista previa con ruta Tienda › Categoría › Marca y etiqueta de marca en tarjetas. Panel: Productos → pestaña **Categorías** (crear, foto, dirección web, orden, visible, eliminar si está vacía) y listas **Categoría de la tienda / Marca** en el editor de producto («Tipo de producto» sigue para tallas). Contenido → Marcas: dirección web y «Mostrar también en el carrusel». Textos de la tienda actualizados (ya no solo ropa). Probado con datos simulados de F24 y con Azure actual (sin F24 todo queda como antes y el panel dice «pendiente (F24)»). Contrato al final del documento. |
| 29 nov 2026 | Frontend, validado por Thiago tras el PR #3: F24, F21 (+ F25 propuesto: foto del recuadro de la tienda, recuadro oculto sin foto), F22, F18 con Recepción, F20, F19 y F23 (editor de hasta 8 fotos). Órdenes de alimentos A01 conectadas (sitio + panel) y validadas con el módulo apagado; falta validar con el módulo activo (Kevin: `Alimentos__OrdenesHabilitadas=true`). |
| 29 nov 2026 | Mejora 3 · **esqueletos de carga** en toda carga de producto que ve el cliente (tienda, categoría, producto, inicio, catálogo de armas, carta de alimentos) en lugar del círculo girando o «Cargando…». Solo frontend. |
| 29 nov 2026 | Mejora 4 · **importación/exportación masiva de productos** (formato WooCommerce del cliente, ≈420 filas reales): Panel → Productos → «Importar / Exportar», vista previa, equivalencias, fotos por SKU, reporte y exportar. Contenido → Marcas separa patrocinadores y marcas de productos. Ajuste tras prueba real: la API respondía 409 «Reintenta con el mismo IdOperacion» al importar 3 productos en paralelo (transacciones SERIALIZABLE); el importador ahora va de uno en uno y reintenta solo ese 409 con el mismo idOperacion (con F30 dejaría de ser necesario). La plantilla descargable trae una fila AYUDA (qué va en cada columna) y ejemplos `EJEMPLO-` (simple y con calibres) que el importador ignora. Solicitudes a Kevin: **F29 opciones por producto (prioridad 1)**, F28 subcategorías, F30 importación transaccional. |
| 1 dic 2026 | Revisión de PR #4/#5 de Kevin: F25, F26, F27, F28, F29, F30, A02, A03 y A04 publicados en Azure; pedidos de alimentos activos. Validados por Thiago: F25 (recuadro de la tienda) y pedidos de alimentos con el módulo activo. **Paquete A conectado y validado:** F26, no recogidos (A03) y rol Barra (A04). Mejora: el perfil del cliente tiene «Pedidos de alimentos» (`GET /api/ordenes-alimentos`) con todos los estados, incluidos Entregado y No recogido. Siguen: F27 (reporte), F28 (subcategorías), F29 (opciones) y F30 (importador por lote). |
| 1 dic 2026 | Paquete B (F27, reporte «Pedidos de alimentos») validado por Thiago. **Paquete C conectado:** F28 subcategorías en tienda, vista previa, panel de categorías, editor de productos e importador. Nueva solicitud a Kevin: **F31 reporte de eventos** (depende de OQ-04). |
| 1 dic 2026 | Paquete C (F28) validado por Thiago. **Paquete D conectado:** F29 opciones por producto en tienda, ficha, carrito, pedido, panel de productos, inventario y pedidos. Sigue el paquete E (importador sobre F30 con variaciones). |
| 1 dic 2026 | Paquete D (F29) validado por Thiago. **Paquete E conectado:** importador sobre F30 (validar → aplicar todo o nada → fotos), con variaciones y tipos; exportación con variaciones. |
| 1 dic 2026 | Paquete E validado por Thiago. Nueva solicitud del cliente: **F32 tarjeta de fidelidad** (10 visitas → recompensa configurable). Reglas acordadas y contrato para Kevin; frontend construido en modo «pendiente». Depende de R06. |
| 2 dic 2026 | Revisión de los commits de Kevin del 2 dic (F31, F32.1/F32.2, R06.1/R06.2, R08, F14 última visita): implementados en `dev`, **por publicar en Azure** (las rutas nuevas dan 404). F32 validado por Thiago en modo pendiente. **Paquete F conectado:** F31 reporte de eventos y R08 asistencia en el reporte de reservas. Siguen G (ajustes de F32: canjeables, `llegadasIntegradas`, `recompensaEntregada`) y H (llegadas con QR R06 + última visita F14). |
| 2 dic 2026 | Paquete F validado por Thiago. **Paquete G conectado:** F32 con canjeables vs. pendientes, `llegadasIntegradas`, premio histórico al canjear y recarga tras ajustes. Sigue H (llegadas con QR R06 + última visita F14). |
| 2 dic 2026 | Paquete G validado por Thiago. **Paquete H conectado:** R06.1/R06.2 (QR del cliente, escaneo, consulta, llegada, No asistió, fidelidad al llegar) y F14 «Última visita» + asistencia en la ficha del cliente. Pendiente de publicar en Azure para validar. |
| 9 dic 2026 | Revisión de los commits de Kevin del 3 al 9 dic (Clip Sandbox, F32.3.1–F32.3.4): **todo publicado en Azure**. Limpieza de §8: filas ya conectadas marcadas como tales y resumen «Pendiente de frontend» al inicio de §8. **Paquete I conectado** (matrícula y menores en perfil y panel). Siguen J (beneficiarios y paquetes por persona) y K (tarjeta por paquetes). |
| 9 dic 2026 | Paquete I validado por Thiago. **Paquete J conectado:** beneficiarios por número y cantidad de paquetes por persona en `/reservar` y mostrador, asignación antes del pago con reintento. Sigue K (tarjeta por paquetes). |
| 9 dic 2026 | Paquete J validado por Thiago. **Paquete K conectado:** tarjeta por paquetes pagados en perfil (propia y de menores), ficha del cliente y estado en Configuración. Esperan a Kevin: premio «paquete básico 30», canje y vigencia de premios; lanzamiento del programa. |
| 9 dic 2026 | Kevin informa: tarjeta por paquetes lista para activar y **pagos solo con Clip** (Mercado Pago descartado), Clip publicado en Vercel Production. Frontend: textos de pago cambiados a Clip (Configuración → Pagos, mostrador, avisos). Pendiente de Kevin: contrato de premio y canje (no está en el repo). |
| 9 dic 2026 | **Limpieza de frontend:** se quitó la interfaz del programa anterior por visitas con QR (F32.1/F32.2: configuración, ajustes, canje, historial y resultado en la llegada); la tarjeta es solo por paquetes (F32.3.4). Datos de contacto de la API con respaldo del club (sin enlaces vacíos). Barrido automático de 84 pantallas (sitio y panel × celular, tableta, escritorio): sin desbordes horizontales y sin fallas graves de accesibilidad (axe, WCAG A/AA). Build de producción correcto; pantallas por carga diferida y sin datos de demostración en modo API. |
| 9 dic 2026 | **Fotos en pantallas fijas** (no administrables): login, Eventos (eventos privados) y las 4 actividades de Nosotros, en `PCP-ShootingWeb/public/img/` (`login-tirador`, `eventos-grupo`, `actividad-recreativo|bench-rest|plinking|ipsc`). Fotos de banco con licencia **CC0** (uso libre, sin créditos) obtenidas de rawpixel vía Openverse. **Provisionales:** sustituir por fotos reales del club cuando el cliente las entregue (mismo nombre de archivo). |
| 9 dic 2026 | **Rediseño de la tienda** (estilo tienda deportiva, misma marca PCP): `/tienda` = encabezado + ventajas + «¿Qué estás buscando?» (círculos con la foto de cada categoría principal; «Ver todo» junto a las flechas) + carrusel «Novedades» con 10 productos de todo un poco (flechas, «Ver todo» → catálogo). Ajuste del mismo día: se quitaron los carruseles por categoría; en el catálogo, «Ocultar filtros» (escritorio, se recuerda en el navegador; 4 columnas). **Carga continua** en el catálogo: 24 productos por tanda que aparecen al bajar (entrada suave), aviso final «Ya viste los N productos» y «Volver arriba»; se reinicia al cambiar filtros u orden. Catálogo nuevo con **filtros a la izquierda** en `/tienda/todo` y `/tienda/{categoría}[/{tipo}]` (categorías y tipos, marca, precio, solo disponibles, búsqueda y orden en la URL; en celular, panel «Filtros» desde abajo). Las tarjetas abren la ficha del producto (ahí se elige talla/opción y se agrega). `todo` es slug reservado. **Solicitud a Kevin (F33):** agregar `creadoEnUtc` a `GET /api/productos` para ordenar «Novedades» por fecha de alta (hoy usa el orden de la API). |
| 10 dic 2026 | **Ficha de producto en celular** al estilo tienda deportiva (escritorio sin cambios): marca en rojo, nombre, línea «Categoría · Tipo» y precio arriba; galería cuadrada a todo lo ancho con puntos de posición y miniaturas deslizables debajo; opciones/tallas, cantidad y «Agregar al carrito» a todo lo ancho con botones redondos; sin migas de pan en celular. |
| 10 dic 2026 | Carga de 40 productos reales de AIRMEX (AEA, FX, Donny FL, ZAN, H&N, Saber Tactical, Black Arts, Scandinavian) con el importador F30, hecha por Thiago. **Panel → Productos:** búsqueda (nombre, SKU, marca, categoría, SKU de opción), filtros de categoría (incluye sus tipos), marca y estado (visibles, ocultos, agotados, bajo mínimo), 10 por página con paginación compacta y «Mostrando X–Y de N». |
| 10 dic 2026 | **Inicio del panel:** «Reservas de hoy» conectado (antes decía «pendiente F02/F03», ya estaba publicado): lista del día con pago y asistencia, enlace a Reservas y KPI «Reservas de hoy». **Perfil:** reservas (3), pedidos de tienda (4), pedidos de alimentos (4) y compras de la tarjeta (4) con paginación («1–3 de 8»). Perfil más robusto ante respuestas inesperadas de `/api/clientes/yo`. |
| 25 nov 2026 | Frontend: botón «Eliminar producto» (`DeleteProductButton`, `DELETE /api/productos/{id}`) en Productos, Catálogo de armas y Alimentos; solicitud **F22** para Kevin (solo sin historial, 409 si lo tiene). Mientras no exista la ruta, el panel avisa «pendiente de backend». |
). |
| 24 nov 2026 | Frontend paso 4 (R04.2): `/admin/reservas` conectado: reservas por fecha con filtro de estado, KPIs, vista lista y mapa de 15 líneas × horario, detalle con participantes por línea y WhatsApp, y reserva de mostrador (cliente registrado, paquete, fecha/hora, líneas, participantes, UUID estable). Nuevas solicitudes F18 (búsqueda de clientes para Recepción) y F19 (disponibilidad para personal). Pendiente prueba con Administrador. |
| 24 nov 2026 | Frontend paso 3 (F04/F05): `/reservar` consulta solo las fechas de `GET /api/disponibilidad/ventana` (antes 8 días fijos); números de línea desde `lineasDetalle` y `participantes[].numeroLinea` (confirmación y perfil ya no dependen de sessionStorage); «Mis reservas» muestra personas y el estado `Pagada` (Confirmada). Pendiente prueba con cliente. |
| 24 nov 2026 | Frontend paso 2 (F07): `/admin/pedidos` e inicio del panel usan `nombreCliente`/`telefonoCliente` de cada pedido (Recepción ya ve nombre y teléfono; se quitó la consulta a `/api/perfiles`). Búsqueda por folio, nombre o teléfono. Probado con Administrador; probado con Recepción (paso D, 26 nov). |
| 24 nov 2026 | Frontend paso 1 (F08/F09/F11): tienda con existencias (`existencia`/`agotado`, «Agotado», «Quedan N»), tallas S/M/L/XL en tarjeta, carrito (tallas agotadas deshabilitadas, tope por existencia, avisos), checkout (refresca existencias, bloquea faltantes, maneja 409) y pedidos con `talla` por partida. Panel: interruptor «Maneja tallas» en playeras, existencias y entradas por talla en Productos, movimientos e historial por talla en Inventario, talla en el detalle de pedidos. Probado con Administrador y cliente (paso 1). |
| 24 nov 2026 | Validación con API de Azure: crear álbum OK; subir imagen → 503 «Falta configurar Supabase Storage» (pendiente Kevin, ver aviso al inicio). Galería: subida inmediata al elegir archivos; `UploadDrop` admite arrastrar y soltar y reelegir el mismo archivo. |
| 24 nov 2026 | Frontend (validación paso 0): corregido el alta de álbumes de galería (se enviaba `version: ""` y la API respondía 400); `guardarFoto` envía solo campos editables; los errores técnicos en inglés del binder ya no se muestran al usuario. |
| 22 nov 2026 | Frontend: SEO técnico (prerender de páginas públicas y artículos, sitemap, robots, canonical, Open Graph, datos estructurados, noindex en cuenta/panel). Guía en [SEO.md](SEO.md). Redirecciones del WordPress pendientes. |
| 21 nov 2026 | Frontend: panel de marcas (Contenido → Marcas) construido contra el contrato F17; carrusel en bucle continuo. Pendiente API de Kevin. |
| 21 nov 2026 | Frontend: portada `/` con paquetes, productos y blog reales + carrusel «Marcas que nos acompañan» (logos pendientes del cliente). |
| 21 nov 2026 | Frontend: todas las pantallas sin API muestran «pendiente» (sin datos simulados); inicio del panel con datos reales. |
| 21 nov 2026 | Frontend: blog conectado y probado (panel y público, Markdown seguro). Solicitud F16. |
| 21 nov 2026 | Acordado: en modo API no se muestran datos simulados; lista «Módulos SIN API» agregada en §8. |
| 21 nov 2026 | Frontend: pedidos de tienda conectados y probados (checkout, perfil y panel con pago manual/recogida/cancelación). Falta Mercado Pago (R05, backend). |
| 13 dic 2026 | Revisión de los commits de Kevin del 10 y 11 dic: **premios/canje (F32.3.5) y F33 publicados en Azure**; **CARTAQ (F12) aún no publicado** (`/api/cartaq/plan` → 404); webhook de Clip sin cambios de frontend; Sandbox en Vercel Production por variables. Frontend: siguen paquetes L (Novedades por fecha), M (premios y canje) y N (CARTAQ, al publicarse). |
| 13 dic 2026 | **Paquete L conectado (F33):** «Novedades» de la tienda toma lo más reciente de cada categoría (`creadoEnUtc` descendente, sin fecha al final, desempate por microsegundos y luego orden de la API) y el catálogo suma el orden «Lo más nuevo» (`?orden=nuevos`). Nueva petición del cliente anotada: mapa de 15 líneas en una sola fila. |
| 13 dic 2026 | Paquete L validado por Thiago. **Paquete M conectado (F32.3.5):** premios en el perfil (propios y de cada menor) y en la ficha del cliente; canje = día + hora + 1 línea con la disponibilidad web (cliente) o de mostrador (personal), nacimientos del perfil (o se piden si faltan), `idOperacion` estable para reintentos, 409 recarga premios y turnos; «Generar premios pendientes» (Administrador); reservas `esCanjePremio` como «Canje / Gratis» en perfil, confirmación, `/admin/reservas` e inicio del panel. Petición a Kevin: exponer `premiosHabilitados`/`canjesHabilitados`. |
| 14 dic 2026 | Paquete M validado por Thiago. **Ajuste de la ficha del cliente:** cada lista muestra 3 y el resto en páginas (membresías, menores, compras de la tarjeta, premios, tarjetas de menores, reservas, pedidos y pagos). Las reservas piden a la API solo las páginas que faltan al avanzar. Sin cambios en el backend. |
| 14 dic 2026 | **Panel más claro:** Clientes en columnas (Cliente, Celular, N.º de cliente, Cuenta, Acciones) con íconos WhatsApp / Llamar / Abrir ficha en lugar de «Ver ficha»; mismas acciones con íconos en Productos (ver en tienda, editar), Armas (ver catálogo, editar) y Pedidos (WhatsApp, abrir; el folio ya no es enlace). **Correo del cliente en `/admin/reservas`** (lista y ficha): de la reserva si la API manda `correoCliente`; mientras tanto el Administrador lo lee del historial y Recepción ve «pendiente». Petición a Kevin: fila 9 del bloque «Para Kevin». |
| 14 dic 2026 | Ajustes del panel validados por Thiago. **Mapa de líneas en una sola fila** (petición del cliente): las 15 líneas siempre en una fila como carriles verticales hacia la zona de blancos, en `/reservar`, mostrador y canje de premios; el tamaño se ajusta al ancho del mapa (container queries): en computadora «Línea»/«Ocupada» en vertical, en celular solo el número; aviso «Línea(s) elegida(s): …» debajo. Sin cambios en el backend. |
| 14 dic 2026 | Mapa de líneas validado por Thiago. **Tienda a todo el ancho en computadora:** portada y catálogo usan `container-fluid` (sin el máximo de 1280 px, margen lateral 32–56 px); la cuadrícula mete tantas tarjetas como quepan (mín. ~240 px: 1440 px → 4 con filtros / 5 sin filtros; 1920 px → 5 / 6); el carrusel «Novedades» muestra 3 → 4 → 5 → 6 según el ancho; carga continua en tandas de 60. Tableta y celular sin cambios. |
| 14 dic 2026 | Tienda a todo el ancho validada. **Paquete O (panel):** (1) menú superior a todo el ancho solo en portada, catálogo y categorías de la tienda; (2) **editor de texto con formato** (barra de íconos: negritas, cursivas, título, subtítulo, listas, cita, enlace, línea, quitar formato, deshacer/rehacer) que guarda en Markdown, en descripción detallada de productos (`notasMarkdown`, antes solo por importación), blog, eventos, «Qué incluye»/«Requisitos» de paquetes y notas de alimentos; (3) **Productos:** lista a todo el ancho, panel lateral solo al pulsar (fila/ojo = Ver sin editar, lápiz = Editar, bote = Borrar con confirmación), aviso al cerrar con cambios sin guardar; (4) diálogo de confirmación propio (`confirmDialog`) al borrar productos (también en Alimentos y Armas) y al descartar cambios; las demás confirmaciones del panel (15 con la ventana del navegador) se cambian al aplicar el patrón a cada pantalla. Sin cambios en el backend. |
| 14 dic 2026 | Paquete O validado por Thiago. **Clientes y Pedidos con panel lateral:** lista a todo el ancho; fila u ojo = Ver (solo consulta), lápiz = Editar. Clientes: «Ver» muestra datos, membresía, menores, tarjeta, reservas, pedidos y pagos sin botones de cambio; «Editar» agrupa registrar membresía, menores, canje/generar premios y cuenta activa (desactivar con confirmación). Sin bote: la API no borra cuentas (se desactivan). Pedidos: lápiz «Gestionar» solo en pendientes/pagados (pago, recogida, WhatsApp); ✕ «Cancelar pedido» con confirmación solo en pendientes de pago (no hay DELETE: queda «Cancelado»). Sin cambios en el backend. |
| 14 dic 2026 | Clientes y Pedidos validados por Thiago. **Inventario y Paquetes con panel lateral:** Paquetes: Ver (precios, qué incluye y requisitos con formato, consumibles) y Editar (aviso de cambios sin guardar); la API no borra paquetes (`DELETE` → 405), así que el ✕ es **Desactivar** con confirmación (PUT completo con `activo=false` y versión). Inventario: Ver (existencias, tallas/opciones, mínimo e historial 8 por página) y lápiz «Registrar movimiento» (entrada/salida/ajuste, mínimo, activo); 🗑 solo en **consumibles** sin historial (`DELETE /api/productos/{id}`; si tiene historial, la API explica y se sugiere desactivar). «Nuevo consumible» también en panel. Sin cambios en el backend. |
| 14 dic 2026 | Inventario y Paquetes validados por Thiago. **Inventario:** lista con 25 por página. **Eventos, Blog, Avisos y Marcas con tabla + panel lateral** (10 por página): Ver (con formato y vista previa) / Editar (aviso de cambios sin guardar); la API no borra ninguno, así que el ✕ es **Archivar** (eventos, artículos) u **Ocultar/Desactivar** (marcas, avisos), con confirmación y PUT con versión. Marcas conserva las flechas de orden. «Quitar logo» y archivar ya usan la confirmación propia. Galería y Textos sin cambios (no son lista + editor). Sin cambios en el backend. |
| 14 dic 2026 | Eventos y Contenido validados por Thiago. **Armas y Categorías con tabla + panel lateral:** Armas (10 por página): Ver (foto, datos, ficha técnica) / Editar / 🗑 Borrar con confirmación (`DELETE /api/productos/{id}`, solo sin historial). Categorías (árbol completo, sin paginar): Ver (círculo de vista previa, dirección, productos, tipos) / Editar / ＋ agregar tipo / 🗑 solo si no tiene productos ni tipos (`DELETE /api/administracion/tienda/categorias/{id}`), flechas de orden. Sin cambios en el backend. |
| 14 dic 2026 | Armas y Categorías validados por Thiago. **Confirmaciones unificadas:** las 9 que quedaban con la ventana del navegador usan ahora `confirmDialog` (quitar foto del producto, quitar bloqueo de línea, quitar acceso al panel, importar productos, entregar orden de alimentos, cancelar pedido en el sitio público y 3 pantallas de demostración). Ya no queda ningún `window.confirm` en el sitio. Sin cambios en el backend. |
| 15 dic 2026 | Confirmaciones validadas por Thiago. **Nuevo diseño del catálogo de armas (`/catalogo`, «Showroom»):** encabezado «Pruébala en el campo, llévatela a casa» con 3 pasos; banda negra con la **arma destacada** (foto grande, calibres, modo, precio, botones); cuadrícula «Todos los modelos» con filtros (para probar, calibre, tipo) y ficha lateral al tocar; se quitó la tabla de comparación. Marcas por arma en el panel (Productos → Catálogo de armas → «En el catálogo»): **Destacada**, **Disponible para probar** (etiqueta 🎯 y botón a Reservar) y **Producto de la tienda** («Ver en la tienda» lleva a su ficha; sin producto, «Solicitar cotización»). Se guardan en `especificacionesTecnicas` (`destacado`, `probar`, `tiendaSku`): **sin cambios en el backend**. |
| 20 nov 2026 | R03.2 terminado: apartados privados con TTL configurable, selección atómica, reintentos sin renovación, vencimiento lógico y protección concurrente. Migración aplicada, 291 pruebas aprobadas. Siguiente R03.3. |

## 8. Solicitudes de frontend al backend · para validar y probar (Kevin / Codex)

> **⚙️ PARA KEVIN · qué activar (revisado 13 dic 2026)** — el frontend ya está listo para todo esto; solo falta configuración en el servidor.
>
> | # | Qué | Dónde | Variables / acción | Cómo se nota en el sitio |
> | --- | --- | --- | --- | --- |
> | 1 | **Tarjeta por paquetes (F32.3.4)** | Azure App Service | `FidelidadPaquetes__ModoPaquetes=true` · `FidelidadPaquetes__Habilitado=true` · `FidelidadPaquetes__InicioUtc=<fecha y hora UTC del lanzamiento>` · en producción `FidelidadPaquetes__PermitirSandbox=false` (true solo para pruebas con Clip Sandbox). Reiniciar la API. | Configuración → Tarjeta de fidelidad dice «Estado: activa»; Perfil → Mi tarjeta PCP muestra los sellos tras pagar. |
> | 2 | Recordatorio sobre la tarjeta | — | Solo acreditan sellos los pagos **abiertos después de `InicioUtc`** y con **beneficiarios asignados** (el frontend asigna los números antes de ir al pago). `ModoPaquetes=true` apaga el programa anterior por QR. | Reservas pagadas antes del lanzamiento no suman sellos (correcto). |
> | 3 | **Premio «paquete básico 30» y canje · F32.3.5** | Backend/Azure + frontend | **Publicado en Azure y frontend conectado (13 dic, paquete M).** [Rutas y respuestas](PREMIOS-PAQUETES.md). Para probar: `FidelidadPaquetes__PaquetePremioId=<UUID del paquete básico 30>`, `FidelidadPaquetes__PremiosHabilitados=true`, `FidelidadPaquetes__CanjesHabilitados=true` (con `ModoPaquetes=true`; `PermitirSandbox=true` solo en pruebas). **Implementado en backend, 15 dic:** `GET /api/fidelidad/paquetes/yo` (y menores/administración) devuelve `premiosHabilitados` y `canjesHabilitados`; pendiente publicar e integrar por Thiago para ocultar «Canjear» si está apagado. | Perfil → Mi tarjeta PCP: «Premios disponibles» con **Canjear** (día, hora, 1 línea) → reserva «Canje / Gratis». Ficha del cliente: canje asistido y «Generar premios pendientes». |
> | 4 | **Clip en producción** (hecho por Kevin; confirmar) | Azure + Vercel Production | Azure: `Clip__Enabled`, `Clip__CheckoutEnabled`, `Clip__ConciliacionEnabled` = true, `Clip__Environment=Production`, `Clip__ApiKey`, `Clip__SecretKey`, `Clip__MerchantName` (exacto). Vercel Production: `VITE_CLIP_CHECKOUT_ENABLED=true`, `VITE_CLIP_ENVIRONMENT=production`, `VITE_CLIP_PUBLIC_KEY` (real). CORS con el dominio de producción. | Configuración → Pagos dice «Clip · activo en este sitio (producción)»; reservas y pedidos muestran «Pago seguro». |
> | 6 | **F33 · Fecha de alta de productos** | Backend | **Publicado en Azure y conectado en frontend (13 dic, paquete L).** `creadoEnUtc` en catálogo/ficha/gestión; fecha UTC preservada al editar/importar, históricos desconocidos null. [Contrato](PRODUCTOS-FECHA-ALTA.md). | Thiago integra la fecha en «Novedades»; orden/paginación API conservados. |
> | 5 | Mercado Pago | Azure | Ya no se usa (decisión 9 dic). Si sigue alguna tarea/configuración de MP encendida, apagarla. | — |
> | 7 | **CARTAQ · contratación y pago (F12, 11 dic)** | Azure | **No publicado (13 dic):** `GET /api/cartaq/plan` (público) responde **404**. Publicar la API con la migración `20261211165018_ContratacionPagosCartaq` y poner `Cartaq__Habilitada=true` (solo Sandbox). | `/membresias` deja de decir «pendiente» cuando el frontend lo conecte (paquete N). |
> | 9 | **Correo del cliente en reservas (petición 14 dic)** | Backend | **Implementado en backend, 15 dic; por publicar:** `correoCliente` (correo actual de Supabase Auth, `null` si no tiene) en `ReservaAdministrativaResumen` (`GET /api/reservas/administracion`) y `ReservaAdministrativaConsulta` (`GET /api/reservas/administracion/{id}`), visible para **Administrador y Recepción**. Tras publicar, Thiago puede retirar el respaldo de `GET /api/administracion/usuarios/{id}/historial`, que sigue siendo solo de Administrador. | `/admin/reservas`: el correo aparece bajo el nombre en la lista y en la ficha de la reserva también para Recepción (hoy dice «Correo: pendiente»). |
> | 8 | **Clip Sandbox en el dominio principal (10 dic)** | Vercel Production | `VITE_CLIP_CHECKOUT_ENABLED=true`, `VITE_CLIP_ENVIRONMENT=sandbox`, `VITE_CLIP_SANDBOX_ON_PRODUCTION=true`, `VITE_CLIP_PUBLIC_KEY` = clave pública de **pruebas**; volver a desplegar. Webhook en Azure: `ClipSandbox__WebhookEnabled=true` + `ClipSandbox__WebhookUrl` (Kevin dice que ya están). | El pago muestra «Pago de prueba (Sandbox)»; con tarjeta de prueba la reserva queda Pagada aunque se cierre la página (webhook). |
>
> Fuera de configuración, sigue pendiente **R06.3 · cartas responsivas** (texto oficial del cliente): mientras no exista, «Registrar llegada» queda bloqueado.

> **Pendiente de frontend · al 14 dic 2026** (lo demás de esta tabla ya está conectado; ver la columna derecha de cada fila)
>
> | Qué | Estado | Depende de |
> | --- | --- | --- |
> | **I · F32.3.1** matrícula y menores ([contrato](CLIENTES-PERSONAS.md)) | **Validado por Thiago (9 dic)** | — |
> | **J · F32.3.2 + F32.3.3** beneficiarios y paquetes por persona ([1](BENEFICIARIOS-RESERVA.md), [2](UNIDADES-PAQUETES.md)) | **Validado por Thiago (9 dic)** | I |
> | **K · F32.3.4** tarjeta por paquetes pagados ([contrato](SELLOS-PAQUETES.md)) | **Validado por Thiago**; premio y canje conectados en M | J |
> | Validar con la API real: paquete F (reportes eventos/asistencia), paquete H (QR, llegada, No asistió, última visita) | Por validar (Thiago) | — |
> | **Pagos con Clip en producción** (Vercel Production, informado por Kevin 9 dic): pagar una reserva y un **pedido** de tienda con tarjeta real ([contrato](CLIP-CHECKOUT.md)) | Por validar (Thiago) | — |
> | ~~F01 · Mercado Pago~~ | **Descartado (9 dic):** Kevin confirmó que el cobro será solo con Clip. Textos del sitio y del panel ya hablan de Clip | — |
> | **L · F33** «Novedades» por fecha de alta (`creadoEnUtc`) ([contrato](PRODUCTOS-FECHA-ALTA.md)) | **Validado por Thiago (13 dic)** | — |
> | **Mapa de líneas en una sola fila** (pedido del cliente, 13 dic): al elegir línea en `/reservar` (y en el mostrador), las **15 líneas en horizontal, en una sola fila**, en computadora, tableta y celular, aunque cada casilla quede chica (área táctil cómoda) | **Validado por Thiago (14 dic)** | — |
> | **M · F32.3.5** premios «paquete básico 30» y canje con reserva gratuita (perfil, menores y ficha del cliente; etiqueta «Canje / Gratis» con `esCanjePremio`) ([contrato](PREMIOS-PAQUETES.md)) | **Validado por Thiago (14 dic)** | Kevin: `PaquetePremioId`, `PremiosHabilitados`, `CanjesHabilitados` (fila 3) |
> | **N · F12** contratación CARTAQ con Clip Sandbox (`/membresias`, ficha del cliente) ([contrato](CARTAQ-CONTRATACION.md)) | Esperando publicación en Azure (14 dic: `/api/cartaq/plan` sigue en 404) | Kevin (fila 7) |
> | **Panel: lista a todo el ancho + Ver / Editar / Borrar en panel lateral** (pedido de Thiago, 14 dic). Hecho y validado en **Productos**, **Clientes**, **Pedidos**, **Inventario**, **Paquetes**, **Eventos** y **Contenido** (blog, avisos, marcas); **Armas** y **Categorías** (validados 14 dic); falta Alimentos (carta, espera a Kevin) y Galería, y cambiar sus `window.confirm` por `confirmDialog`. «Borrar» solo donde la API tenga DELETE | En curso (frontend) | — |
> | Registrar llegada real | Bloqueado | R06.3 responsivas (cliente) |
> | Eventos V1 y CARTAQ V1 | Backend terminado, pendiente publicar e integrar | Thiago; contratos nuevos en EVENTOS-V1.md y CARTAQ-V1.md |


Lista viva. Frontend ya integró todo lo que la API permite; estas piezas faltan o mejorarían la integración. Al cerrar una, marcarla aquí con fecha y avisar el contrato. **Codex: valida cada punto contra el código actual, prioriza con Kevin y agrega pruebas.**

| ID | Prioridad | Qué se necesita | Por qué / dónde lo usa el frontend |
| --- | --- | --- | --- |
| F01 | **Descartado — 9 dic** | Contrato R05 de backend disponible; migración aplicada en Supabase. | Mercado Pago sustituido por **Clip** (Kevin, 9 dic). El checkout de Clip ya está en el frontend; ver [CLIP-CHECKOUT.md](CLIP-CHECKOUT.md). |
| F02 | **Alta - integracion frontend** | Endpoints backend disponibles: listado por fecha/estado y detalle para Administrador y Recepcion, con cliente, participantes, lineas y total. | **Frontend conectado y validado por Thiago (paso A5).** `/admin/reservas`: lista y mapa de 15 líneas por horario con detalle. |
| F03 | **R06.1/R06.2 implementados; habilitación pendiente R06.3** | Mostrador y consulta disponibles; QR protegido, llegada, ausencia, consumo único y fidelidad preparados. [Contrato](LLEGADAS.md). Admisión real bloqueada por responsivas pendientes, sin bypass. | Boton Nueva reserva y escaner QR de `/admin/reservas`; QR en confirmacion del cliente. |
| F04 | **Terminado — backend, 23 nov** | `lineasDetalle` en apartados sin alterar `lineas` UUID; `numeroLinea`/`nombreLinea` por participante y `cantidadParticipantes` en resumen propio. [Contrato](FRONTEND-CONTRATOS.md). | **Frontend conectado y validado por Thiago (paso A5).** Perfil, confirmación y panel muestran las líneas con `numeroLinea` tras recargar. |
| F05 | **Terminado — backend, 23 nov** | `GET /api/disponibilidad/ventana` público: límites UTC, fechas del club y anticipación configurada. [Contrato](FRONTEND-CONTRATOS.md). | **Frontend conectado y validado por Thiago (paso A5).** El asistente usa la ventana pública y la disponibilidad real por paquete/grupo. |
| F06 | **Pendiente de aclaración — OQ-01** | Solicitud original: **cancelar un apartado o reserva pendiente** por el cliente (liberar líneas antes del vencimiento). Alcance sin aprobar por conflicto con la regla del cliente sin cancelaciones/reembolsos. | Frontend debe precisar el comportamiento del botón «Cancelar» en el paso de pago y en la confirmación. Ver [OQ-01](#oq-01--f06-abandonar-un-apartado-o-cancelar-una-reserva). |
| F07 | **Terminado — backend, 23 nov** | `nombreCliente` y `telefonoCliente` en pedidos administrativos, detalle e historial/reporte JSON. Permisos existentes; directorio de perfiles sigue restringido. [Contrato](FRONTEND-CONTRATOS.md). | **Frontend conectado y validado por Thiago.** `/admin/pedidos` muestra nombre y teléfono del cliente a Recepción. |
| F08 | **Stock terminado — backend, 23 nov** | Pedidos nuevos validan stock y devuelven 409 sin pedido parcial; pago revalida y descuenta. Preparando/Listo para recoger queda por definir si el cliente lo solicita. | **Frontend conectado y validado por Thiago.** El carrito recalcula existencias y muestra el 409 sin crear pedidos parciales. |
| F09 | **Terminado — backend, 23 nov** | S/M/L/XL, `usaTallas` explícito, stock por talla, pedidos multitalle y descuento idempotente al pagar. Modelo/color sigue siendo producto independiente y precio común. Migración aplicada sin repartir stock anterior. [Contrato](TALLAS.md). | **Frontend conectado y validado por Thiago.** Tallas en el editor, stock por talla, selección y carrito producto+talla. |
| F10 | **Terminado — backend, 23 nov** | GET/PUT `/api/administracion/avisos`: `notifyEmail`, `waOrderReady`, `waReminder`, versión y hora UTC. Solo Administrador; auditoría y migración aplicada. [Contrato](AVISOS.md). Envío efectivo sigue en R07; marcas es F17. | **Frontend conectado y validado por Thiago.** Configuración → Plantillas de avisos guarda en la API (ya no en el navegador). |
| F11 | **Terminado — backend, 23 nov** | `existencia`/`agotado` públicos; nulos para no vendibles. [Contrato](FRONTEND-CONTRATOS.md). | **Frontend conectado y validado por Thiago.** Agotados en tienda y cantidades limitadas a la existencia. |
| F12 | Media | **V1 terminada en backend, 15 dic:** cotización → contratación → revisión presencial → pago Clip verificado → activación. Renovaciones anticipadas y vencidas, regularización anterior, tarifa/unidad de recarga opcional. [Contrato](CARTAQ-V1.md). | Publicar API e integrar `/membresias`/gestión asistida por Thiago; pruebas de sitio pendientes. |
| F13 | **Terminado — backend, 23 nov** | `GET /api/inventario/movimientos` para Administrador, paginado/filtrable. Producto y autor desde auditoría, también por producto; desconocidos nulos. [Contrato](FRONTEND-CONTRATOS.md). | **Frontend conectado y probado (24 nov, paso 5):** `/admin/inventario` → «Historial general» con filtros, paginación y autor; columna Usuario en el historial por artículo. Recepción conserva su límite a alimentos por producto. |
| F17 | **Terminado — backend, 23 nov** | Listas pública/administrativa, alta/edición con versión, ocultar, logos PNG/JPG/WebP de 2 MiB y quitar logo. Seis marcas iniciales sin imágenes. Migración/bucket/políticas aplicados. [Contrato](MARCAS-Y-PORTADAS.md). | **Frontend conectado y validado por Thiago.** Contenido → Marcas (patrocinadores y marcas de productos) y carrusel de la portada con sesión real. |
| F16 | **Terminado — backend, 23 nov** | `POST /api/administracion/blog/{id}/portada`: PNG/JPG/WebP de 5 MiB, idempotencia y versión actualizada sin publicar borradores. Bucket/políticas aplicados. [Contrato](MARCAS-Y-PORTADAS.md). | **Frontend conectado y validado por Thiago (paso 10).** Portada del blog por archivo con sesión real. |
| F15 | **Reservas ampliadas con R08, 2 dic** · **Publicado en Azure** (comprobado 9 dic) | JSON/CSV de reservas incorpora asistencia, filtro e indicadores globales sin alterar importes confirmados. [Contrato R08](REPORTES-RESERVAS.md). Reportes de alimentos y eventos básicos disponibles; ampliación comercial de eventos pendiente de OQ-04. [Contrato](FRONTEND-CONTRATOS.md). | **Frontend conectado y validado por Thiago.** Reportes de reservas y alimentos; ampliación R08 (asistencia) conectada el 2 dic (paquete F). |
| F14 | **Última visita implementada en backend, 2 dic** · **Publicado en Azure** (comprobado 9 dic) | Historial administrativo agrega reservas paginadas, correo y ultimaVisitaEnUtc de utilizaciones reales o null. [Contrato](FRONTEND-CONTRATOS.md). | **Frontend conectado y validado por Thiago.** Ficha del cliente con correo y reservas; «Última visita» y asistencia conectadas el 2 dic (paquete H). |
| F18 | **Terminado — backend, 25 nov** | GET `/api/reservas/mostrador/clientes?busqueda=` para Administrador/Recepción activos, solo clientes activos; coincidencia parcial nombre/teléfono, búsqueda obligatoria 2–150 caracteres, paginación y DTO mínimo `id`/`nombre`/`telefono`. Sin ampliar permisos de `/api/perfiles`. [Contrato](FRONTEND-CONTRATOS.md#f18--buscar-clientes-para-reservas-de-mostrador--25-nov-2026). | **Frontend conectado y validado por Thiago (29 nov).** Mostrador busca clientes con `/api/reservas/mostrador/clientes` (Administrador y Recepción). |
| F19 | **Terminado — backend, 27 nov** | GET `/api/reservas/mostrador/disponibilidad`, solo Administrador/Recepción activos, con parámetros/DTO de disponibilidad existentes. Omite mínimo web; conserva máximo, turnos futuros, bloqueos, inactivas, apartados y protección de pagos/conciliación. Crear mostrador usa la misma variante. [Contrato](FRONTEND-CONTRATOS.md#f19--disponibilidad-para-mostrador--27-nov-2026). | **Frontend conectado y validado por Thiago (29 nov).** Mostrador usa la disponibilidad para personal; 409 recarga. |
| F20 | **Terminado — backend, 27 nov** | GET `/api/avisos/whatsapp` para Recepción/Administrador activos, solo `waOrderReady` y `waReminder`, sin correo, versión o fechas. No amplía GET/PUT `/api/administracion/avisos` ni habilita envío. [Contrato](AVISOS.md#f20--lectura-operativa-de-whatsapp--27-nov-2026). | **Frontend conectado y validado por Thiago (29 nov).** WhatsApp de Pedidos y Reservas usa las plantillas; vacía = texto estándar. |
| F21 | **Publicado en Azure, 28 nov** | **Portadas de página** (foto de fondo del encabezado negro en Inicio, Nosotros, Reservar, Catálogo, Tienda, Eventos, Alimentos, Membresías y Contacto): `GET /api/portadas` (público), `GET /api/administracion/portadas`, `PUT /api/administracion/portadas/{pagina}` (activa, imagenUrl, posicion, velo, version) y `POST …/{pagina}/imagen` (multipart, bucket `pcp-portadas`, 8 MB). Contrato completo en [§ F21 al final de este documento](#f21--portadas-de-página-contrato-para-backend--25-nov-2026). | **Frontend conectado (28 nov):** contrato verificado contra Azure; el enfoque se limita a 0–100 % (la API rechaza otros valores). Nota: al subir la foto la API ya la publica; «Guardar portada» guarda enfoque y velo. **Validado por Thiago (29 nov–1 dic).** |
| F22 | **Terminado — backend, 27 nov** · **Publicado en Azure** (comprobado 9 dic) | DELETE `/api/productos/{id}` → 204 solo sin partidas de pedidos, movimientos (incluso iniciales/neto cero), consumos de reserva, composición de paquetes ni imágenes compartidas. 409 sugiere ocultar; 404 desconocido. Administrador todas las categorías, Recepción solo alimentos, también en reintentos. Auditoría, borrado explícito de cargas propias y limpieza reintentable de Storage con JWT del operador; protección contra reutilizar imágenes eliminadas. [Contrato y errores/reintentos](ELIMINAR-PRODUCTOS.md). | **Frontend conectado y validado por Thiago (29 nov).** «Eliminar» solo sin historial; muestra el motivo de cada 409. |
| F23 | **Terminado — backend, 27 nov** · **Publicado en Azure** (comprobado 9 dic) | `imagenes: [{ id, url, orden }]` en catálogo, ficha por SKU y listado administrativo. Hasta ocho fotos, incluyendo cargas pendientes de agregar. POST imagen con `agregar=true` agrega sin cambiar principal; valor omitido/false reemplaza principal conservando secundarias. PUT `/api/productos/{id}/imagenes/orden` recibe todos los ids actuales y elige principal. DELETE `/api/productos/{id}/imagenes/{imagenId}` retira una secundaria; principal/única → 409. Administrador y Recepción solo alimentos. [Contrato](PRODUCTOS-GALERIA.md). | **Frontend conectado y validado por Thiago (29 nov).** Editor «Fotos (n/8)»: agregar, ordenar, principal y quitar. |
| F24 | **Terminado — backend, 27 nov** · **Publicado en Azure** (comprobado 9 dic) | **Tienda por categorías y marcas**, configurable por el cliente desde el panel (Rifles, Municiones, Cargadores, Accesorios, Tanques, Compresores, Repuestos, Ropa PCP… y las que agregue después). Tabla de categorías de tienda, `slug` y `visibleEnCarrusel` en marcas, y `categoriaTiendaId`/`marcaId` en productos. [Contrato completo](#f24--tienda-por-categorías-y-marcas-contrato-para-backend--27-nov-2026). | **Frontend conectado y validado por Thiago (29 nov).** Tienda por categorías y marcas; panel de categorías y selects en el editor. |
| F25 | **Terminado — backend, 30 nov** · **Publicado en Azure** (comprobado 9 dic) | Foto lateral independiente: `imagenLateralUrl` en DTO público/administrativo, PUT omitido conserva/null quita, carga de 8 MiB con operación idempotente y versión. [Contrato final](MARCAS-Y-PORTADAS.md#f25--imagen-lateral-de-la-portada--30-nov-2026). Migración aplicada, mismo bucket. | **Frontend conectado y validado por Thiago (1 dic).** Panel → Portadas → «Imagen del recuadro» de la Tienda. |
| F26 | **Terminado — backend, 1 dic** · **Publicado en Azure** (comprobado 9 dic) | GET público `/api/ordenes-alimentos/estado` devuelve solo `habilitadas`, con la misma configuración de escrituras y no-store; sin acceso a BD ni migración. [Contrato](ORDENES-ALIMENTOS.md#f26--consulta-pública-de-habilitación--1-dic-2026). | **Frontend conectado y validado por Thiago (1 dic, paquete A).** `ordersEnabled()` usa `GET /api/ordenes-alimentos/estado`. |
| F27 | **Terminado — backend, 1 dic** · **Publicado en Azure** (comprobado 9 dic) | GET `/api/reportes/ordenes-alimentos`, solo Administrador. Partidas históricas, totales confirmados/entregados/pendientes, fechas de creación/cobro/entrega, filtros y CSV. F15 conserva su fuente anterior; sin migración ni habilitación de A01. [Contrato](REPORTES-ALIMENTOS.md). | **Frontend conectado y validado por Thiago (1 dic, paquete B).** Reportes → «Pedidos de alimentos», separado de pedidos de tienda. |
| F29 | **Terminado — backend, 30 nov** · **Publicado en Azure** (comprobado 9 dic) | Opciones con SKU global único, precio/stock propios, GET/PUT con versión, lectura pública/administrativa y selección `opcionId` en pedido/movimiento. Snapshots y descuento único al pagar; tallas existentes compatibles. Migración aplicada, sin conversión automática de stock. [Contrato](OPCIONES-PRODUCTO.md). | **Frontend conectado y validado por Thiago (1 dic, paquete D).** Opciones en tienda, ficha, carrito, pedidos, editor e inventario. |
| F28 | **Terminado — backend, 30 nov** · **Publicado en Azure** (comprobado 9 dic) | `categoriaPadreId`, un nivel de tipos, slug único por ámbito, conteos de familia y visibilidad heredada. Productos en hojas, sin ciclos/nietas/borrado de padres con hijas. Catálogo con referencia de padre y filtros raíz + tipo. [Contrato](SUBCATEGORIAS-TIENDA.md). | **Frontend conectado y validado por Thiago (1 dic, paquete C).** Árbol «Producto > Tipo > Marca» en tienda, panel, editor e importador. |
| F30 | **Terminado — backend, 30 nov** · **Publicado en Azure** (comprobado 9 dic) | Lote JSON de hasta 2,000 entradas contando opciones; upsert por SKU, validación sin escrituras, aplicación atómica e idempotente, categorías/marcas y ajustes por selección. Migración aplicada. [Contrato](IMPORTACION-PRODUCTOS.md). | **Frontend conectado y validado por Thiago (1 dic, paquete E).** Importador: validar → aplicar todo o nada → fotos; exportación con variaciones. |
| F31 | **Reporte básico terminado — backend, 2 dic** · **Publicado en Azure** (comprobado 9 dic) | GET `/api/reportes/eventos`, Administrador, filtros de inicio/estado, paginación y CSV hasta 10,000. Desde el 15 dic, cupo configurado o null para informativos; importeConfirmado del reporte básico sigue null, indicadores financieros en la operación administrativa del evento. [Contrato](REPORTES-EVENTOS.md). | **Frontend conectado (2 dic, paquete F); publicado en Azure (9 dic), por validar con datos reales.** Reportes → Eventos con estado, fechas por inicio, cupo «No definido» y CSV. |
| F32 | **F32.3.1–F32.3.5 backend implementados; premios/canjes apagados** | Identidad, menores, asignación, unidades, sellos y [premios/reserva gratuita](PREMIOS-PAQUETES.md). | Publicar API y conectar frontend de premios; confirmar UUID básico 30, vigencia y lanzamiento/transición. Admisión mantiene bloqueo de responsivas. |

### Módulos SIN API · el frontend muestra «pendiente» (sin datos simulados)

Regla acordada (21 nov 2026): en modo API **no se muestran datos de ejemplo**. Donde falta backend, la pantalla dice «pendiente» y explica qué falta. **Codex: cada fila es trabajo de backend por hacer; al terminar una, avisar el contrato para conectarla.**

| Módulo / pantalla | Qué falta en la API | Estado en el frontend |
| --- | --- | --- |
| **Reservas en el panel** (`/admin/reservas`) | Integrar listado/detalle y alta de mostrador ya disponibles en backend (F02/F03); llegada con QR de R06. | **Conectado y probado (24–26 nov):** lista, mapa, detalle y reserva de mostrador; búsqueda F18 conectada (Azure aún 404). Llegada con QR pendiente de R06; disponibilidad para personal pendiente de F19. |
| **Pago de reservas y pedidos** | R05 Mercado Pago (F01). | Pedido/reserva quedan «Pendiente de pago»; pedidos se cobran manualmente en el panel. |
| **Alimentos y bebidas** (`/alimentos`, `/admin/alimentos`) | Carta y gestión disponibles. **A01 implementa la base de órdenes/preparación/cobro local manual/entrega**, con inventario al entregar y migración aplicada. Desactivada para producción; OQ-05 sigue abierta para stock durante preparación, faltantes/no recogidos, barra y otros parámetros. [Carta](ALIMENTOS.md), [órdenes](ORDENES-ALIMENTOS.md). | Carta/gestión conectadas el 25 nov. **Órdenes A01 conectadas el 29 nov** (sitio y panel, ver fila A01). En espera de que Kevin active el módulo en Azure para validar con sesión real. Los pedidos generales (`/api/pedidos`) no se tocaron. |
| **Eventos e inscripciones** (`/eventos`, `/admin/eventos`) | **V1 terminada en backend, 15 dic:** configuración, cupos/grupos, Clip, QR y gestión administrativa de cambios. [Contrato](EVENTOS-V1.md). | Catálogo informativo conectado; Thiago integra operación, compra, pases y recepción tras publicar la API. OQ-04 resuelta para V1 por decisión de Kevin. |
| **Reportes por módulo** | Reservas/ventas alimenticias F15 y órdenes A01 F27 disponibles; F31 informativo de eventos implementado el 2 dic, ampliación comercial pendiente de OQ-04. | F15/F27 conectados según validación de Thiago; conectar `/api/reportes/eventos` y distinguir cupo no definido de cero. |
| **Cartas responsivas** | Texto oficial, firma, almacenamiento y validación por participante (R06). | En `/reservar` solo se acepta el reglamento; perfil y clientes muestran «pendiente». |
| **Galería** | API y gestión implementadas, migración aplicada; carga con sesión real pendiente. | **Conectado y probado con Azure (26 nov):** subir, publicar foto y álbum, visible en `/galeria`. |
| **Contenido institucional y avisos** (textos, avisos del sitio) | Contenido institucional y avisos públicos disponibles en backend; avisos con vigencia, orden, versión y auditoría, distintos de F10. [Textos](CONTENIDO-SITIO.md), [avisos](AVISOS-PUBLICOS.md). | Avisos públicos **conectados y probados (25 nov, paso 8)**: Contenido → Avisos y franja del sitio. Textos **conectado y probado (26 nov, paso C)**. |
| **Contacto** | Contacto implementado: recepción pública, bandeja solo Administrador, estados y notas. Notificaciones por correo pendientes de R07. Newsletter fuera del alcance actual por decisión de Kevin (24 nov); no es pendiente de entrega. [Contrato](CONTACTO.md). | Formulario `/contacto` y menú Mensajes (`/admin/contacto`) **conectados y probados (26 nov, paso C)**. Newsletter fuera de alcance. |
| **Plantillas de avisos** (WhatsApp/correo) | F10 disponible en backend para los tres campos actuales; envío R07 pendiente. | **Frontend conectado (25 nov, paso 9):** `/admin/configuracion` → «Plantillas de avisos» lee GET y guarda PUT con `version` (409 = recargar sin sobrescribir), con vista previa y contadores; Pedidos usa la plantilla «pedido listo» para WhatsApp (texto estándar si está vacía o si el rol es Recepción, ver F20). Se quitó «guardado en este navegador» y la sección de datos de demostración en modo API. |
| **Membresías: planes y cobro** | Planes CARTAQ y flujo de pago (F12; definición del cliente). | `/membresias` muestra «pendiente» (planes de ejemplo ocultos); renovación manual en `/admin/clientes`; el perfil muestra la vigencia real. |

### Contrato F17 · Marcas aliadas (implementado)

El frontend ya consume exactamente esto (`PCP-ShootingWeb/src/features/marcas/api.ts`). Si cambia algo, avisar para ajustarlo.

| Método y ruta | Acceso | Cuerpo / respuesta |
| --- | --- | --- |
| `GET /api/marcas` | Público | `[{ id, nombre, descripcion, url, logoUrl, orden }]` solo activas, ordenadas por `orden`. |
| `GET /api/administracion/marcas` | Administrador | Igual + `activo`, `version`; incluye inactivas. |
| `POST /api/administracion/marcas` | Administrador | `{ nombre (≤80, obligatorio), descripcion (≤60, opcional), url (https, opcional), activo, orden }` → la marca creada (201). |
| `PUT /api/administracion/marcas/{id}` | Administrador | Mismo cuerpo + `version` → la marca actualizada; 409 si la versión es vieja. |
| `POST /api/administracion/marcas/{id}/logo` | Administrador | `multipart/form-data`: `archivo` (PNG/JPG/WebP, ≤ 2 MiB) + `idOperacion` (UUID) → `{ logoUrl, version }`. Bucket público `pcp-marcas`. SVG excluido y selector alineado al contrato; reintentos antiguos no restauran logos retirados. |
| `DELETE /api/administracion/marcas/{id}/logo` | Administrador | 204. La marca queda «solo texto» (`logoUrl = null`). |

Reglas: sin borrado físico (se oculta con `activo=false`); `orden` entero (el panel intercambia el orden de dos marcas con dos PUT); auditoría como en los demás módulos; RLS y permisos revocados para `anon`/`authenticated` como el resto de tablas. Valores iniciales sugeridos: Airguns FV, Altaros, ZAN Projectiles, Donny FL, AEA, H&V (sin logo; el cliente los sube).

### Estado de integración del frontend (actualizado 26 nov 2026)

| Módulo | Estado |
| --- | --- |
| Login, registro, recuperación, perfiles y roles | Probado |
| Productos de tienda y catálogo de armas (categoría 3) | Probado |
| Pedidos de tienda (sin Mercado Pago) | Probado |
| Configuración operativa, líneas, bloqueos y staff | Probado |
| Paquetes y consumibles | Probado |
| Reservaciones web (sin Mercado Pago) | Probado |
| Inventario | Probado |
| Reportes (pedidos, pagos, membresías, inventario) | Probado |
| Clientes e historial | Probado |
| Blog (panel y público) | Probado |
| Inicio del panel (pedidos por cobrar/entregar, ingresos del día, alertas de inventario) | Probado |
| Portada `/` (paquetes, productos y blog reales; carrusel de marcas) | Probado |
| SEO técnico (prerender, sitemap, robots, vistas previas) | Hecho; validar tras publicar ([SEO.md](SEO.md)) |
| Reservas en el panel (lista, mapa, detalle, mostrador; F18 conectado, Azure pendiente) | Probado (26 nov) |
| Subidas a Storage: galería, producto, marca, portada del blog, alimento | Probado (26 nov) |
| Avisos públicos, plantillas F10, eventos informativos, carta de alimentos | Probado (25 nov) |
| Alertas emergentes (un aviso por acción) | Probado (26 nov) |
| Textos del sitio y contacto (formulario + Mensajes) | Probado (26 nov) |
| Rol Recepción con cuenta real (menú, pedidos, reservas, alimentos) | Probado (26 nov, paso D) |
| Membresías públicas, inscripción a eventos, pedido de alimentos, pagos | Pendientes de F12, OQ-04, OQ-05 y R05 |

### Pruebas sugeridas de integración (frontend + API)

1. Pedido: cliente crea pedido → staff confirma pago → existencias bajan → «Marcar como recogido». Repetir confirmación con existencias insuficientes (debe dar 409 legible).
2. Reserva: elegir paquete visible, 2 personas, turno con 2 líneas libres → apartar → otra cuenta intenta las mismas líneas (409) → registrar participantes (adulto + menor con tutor) → la reserva aparece en «Mis reservas» → al vencer, `estado=Vencida` y las líneas vuelven a `Libre`.
3. Reintentos: repetir `POST /api/apartados` y `POST /api/reservas` con el mismo `idOperacion` (no duplica ni reinicia el contador).
4. Inventario: entrada de 10 → salida de 3 → ajuste −20 (debe dar 409 por existencias negativas) → mínimo 8 → aparece «Bajo mínimo».
5. Clientes: confirmar pago de un pedido del cliente → registrar membresía de 12 meses con ese pago → el cliente ve «Socio CARTAQ» en su perfil; reutilizar el mismo pago (409).
6. Configuración: cambiar actividad/margen y comprobar que `/api/disponibilidad` refleja la nueva grilla; bloqueo global de 1 hora → turnos afectados sin disponibilidad.

## 9. OQ — Open Questions

Dudas abiertas que requieren aclaración del equipo antes de implementar. Mantener IDs estables y registrar la respuesta, su fecha y los contratos afectados al resolverlas. Una propuesta de backend no equivale a una regla aprobada.

Kevin confirmó el 24 nov que no había respuestas nuevas. **El 27 nov sí se recibieron respuestas**: ver [registro contrastado con el cuestionario](DEFINICIONES-CLIENTE-2026-11-27.md). Las secciones conservan el contexto histórico; las actualizaciones fechadas del 27 nov prevalecen sobre las listas antiguas. No volver a pedir las reglas ya contestadas; tampoco cerrar los puntos todavía ambiguos o sin respuesta.

| ID | Tema | Quién debe resolver | Trabajo afectado |
| --- | --- | --- | --- |
| OQ-01 | Abandonar selección frente a cancelar reserva | Frontend; cliente si propone excepciones | F06 |
| OQ-02 | **Resuelta para V1 por decisión de Kevin, 15 dic:** revisión presencial antes del pago, activación al confirmar, renovación vencida desde pago, recarga configurable al 50%, invitados con paquetes ordinarios. No son nuevas respuestas del cliente. | Cliente puede solicitar ajustes posteriores; equipo publica e integra | [CARTAQ V1](CARTAQ-V1.md) |
| OQ-03 | **Base implementada, 15 dic:** casilla/firma por adulto/tutor, revisión, privacidad y control real de llegada. Faltan texto oficial aprobado y plazo de conservación; no se inventaron. Sin borrado automático ni demos que habiliten admisión. | Cliente entrega contenido/retención; Thiago integra interfaces | [R06.3](RESPONSIVAS-BASE.md) y admisión real |
| OQ-04 | **Resuelta para V1 por decisión de Kevin, 15 dic:** condiciones configurables por evento, grupos pagados, apartado 1–9 min, QR y gestión administrativa de cancelación/reprogramación/traslado equivalente. No son nuevas respuestas del cliente. | Equipo publica e integra; cliente podrá solicitar ajustes de alcance | [Eventos V1](EVENTOS-V1.md) |
| OQ-05 | **Parcialmente aclarada; A01 base implementada, 27 nov:** preparación, registro manual del cobro local y entrega con inventario. Desactivada para producción: faltan protección de stock durante preparación, permisos de barra, ambigüedad 4.5 y faltantes/no recogidos. Pago online y transición desde pedidos generales por integrar. | Cliente y equipo; Thiago integra frontend | Activación de A01, ampliaciones de alimentos y F15 |

### OQ-01 · F06: abandonar un apartado o cancelar una reserva

**Estado:** abierta, 24 nov 2026. **Responsable de aclaración:** frontend. **Bloque afectado:** F06; implementación pendiente hasta definir su alcance.

**Origen del inconveniente.** En la lista de solicitudes de frontend, F06 pide «Cancelar un apartado o reserva pendiente» para liberar líneas antes del vencimiento, con un botón «Cancelar» en el paso de pago y en la confirmación. Sin embargo, la regla confirmada con el cliente establece que no habrá cancelaciones ni reembolsos; también está registrada en las reglas de este roadmap y en [RESERVAS-DISENO.md](RESERVAS-DISENO.md). La solicitud mezcla abandonar una selección temporal con cancelar una reserva, por lo que no podemos implementarla como una cancelación general.

Hay tres momentos con consecuencias distintas:

| Momento | Inconveniente / aclaración necesaria |
| --- | --- |
| Apartado o reserva pendiente sin haber iniciado checkout | Liberar las líneas permitiría abandonar la selección sin esperar al vencimiento. Confirmar si este es el único caso que frontend necesita y si incluye ambos registros. |
| Checkout iniciado, pago pendiente o conciliación incompleta | Cerrar la ventana o volver del proveedor no demuestra que no exista un cobro. Liberar líneas podría permitir otra reserva antes de recibir la aprobación del pago original. Debe conservarse la protección de capacidad mientras se verifica el resultado. |
| Reserva pagada / pantalla de confirmación | Cancelarla contradice la regla del cliente. Aclarar si el botón solo pretende cerrar la pantalla o volver al inicio, sin alterar la reserva, o si frontend está solicitando una excepción de negocio. |

**Respuesta que necesitamos de frontend:** indicar en qué pantallas y estados aparece el botón, qué acción espera el usuario y si «confirmación» significa reserva ya pagada o un resumen previo al pago. Confirmar si F06 puede limitarse a abandonar la selección antes de iniciar checkout; en la confirmación pagada, precisar si basta con navegación sin cambios en backend. Si se pretende cancelar después de iniciar el pago o una reserva pagada, señalarlo expresamente para validarlo con el cliente antes de cambiar su regla.

**Propuesta de backend, todavía no aprobada:** limitar F06 a «Liberar apartado antes de iniciar el pago» y conservar las reservas pagadas, sin cancelación ni devolución. El alcance exacto para una reserva pendiente creada desde ese apartado también requiere aclaración. No se han creado endpoints ni cambiado estados o reglas para F06.

**Criterio de cierre:** registrar aquí la respuesta de frontend y el alcance acordado; si hay una excepción a la política del cliente, obtener y documentar su definición. Después actualizar F06 y el contrato de API antes de implementar.

### OQ-02 · F12: planes y cobro de membresías CARTAQ

**Decisión vigente · 15 dic:** Kevin autorizó implementar las propuestas del equipo para entregar V1. [Reglas, API y límites](CARTAQ-V1.md). Revisión presencial por personal antes de pagar; activación al confirmar; renovación vencida desde el nuevo pago; inscripción anterior declarada por Administrador; tarifa/unidad configurable sin valor inventado; acompañantes sin beneficios y con paquetes ordinarios. No se necesitan respuestas adicionales para entregar este flujo. Las preguntas y restricciones de los párrafos históricos siguientes quedan sustituidas para V1; el cliente puede pedir ajustes al revisar. No habilita firma responsiva ni admisión R06.3, que son otro módulo. Falta integrar frontend/publicar, no volver a consultar OQ-02 como bloqueo general.

**Estado vigente · 11 dic:** contratación y cobro preparados para Sandbox; [contrato backend](CARTAQ-CONTRATACION.md). Ya están definidos e implementados plan personal anual, alta $12,000, renovación anticipada $9,000 e inscripción única $3,000. **Preguntar únicamente:** (1) ¿los documentos se revisan presencialmente o se suben, quién aprueba y debe completarse antes de activar beneficios? (2) ¿desde cuándo comienza una renovación pagada después del vencimiento? (3) ¿cuál es la tarifa base/unidad de recarga para aplicar el 50%? (4) ¿qué cubre el cobro de invitados y cuál es su importe/unidad vigente? No pedir otra vez cuotas, anualidad, titularidad ni elección de proveedor/recurrencia. La regularización de vigencias anteriores es trabajo del equipo. Los párrafos históricos de debajo no representan preguntas pendientes actuales.

**Actualización del 10 dic:** recibido `CARTAQ INTRO.pdf`, revisado visualmente: inscripción única $3,000 MXN y anualidad $9,000 MXN, página 2. El documento intro y precios ya están entregados. **Decisión de Kevin del 10 dic: aplicar recargas al 50% de la tarifa, conforme a página 3 del PDF más reciente; se sustituye la gratuidad del 27 nov. Contradicción cerrada, sin volver a solicitar esa elección.** Falta concretar tarifa base y unidad de cobro. Documentación de ingreso listada en PDF, pero su validación y efecto sobre la activación no se definieron. Mantener pendientes renovación después de vencer, alcance de invitados y desarrollo de contratación/activación; no aplicar tarifas de exceso de la regla anterior sin nueva definición. Las solicitudes de precios/documento de los párrafos históricos siguientes quedan sustituidas por esta actualización.

**Actualización del 27 nov:** un plan, inscripción única y cuota/vigencia anual; inicio al pagar anualidad y renovación anticipada desde el vencimiento actual. Beneficios solo titular; Recepción registra/verifica equipo en cada visita. Faltan importes de anualidad/posible inscripción, documento «intro», condiciones de carga incluida/exceso y significado exacto de $250 para invitados. La periodicidad anual no confirma débito automático; esa elección técnica sigue en el equipo según Kevin. [Detalle y límites de interpretación](DEFINICIONES-CLIENTE-2026-11-27.md#cartaq--oq-02--f12). El contexto siguiente es histórico, no una solicitud de repetir lo ya respondido.

**Estado:** abierta, 24 nov 2026. **Responsable:** cliente; frontend debe trasladar la definición acordada al equipo backend.

**Origen del inconveniente.** Hoy se puede registrar una vigencia con un pago de pedido confirmado, pero no existe un catálogo de planes que permita al cliente comprar una membresía y activar su vigencia automáticamente. Se investigó el cobro recurrente por petición del equipo, mientras que el alcance inicial contemplaba renovación con pago completo sin recurrencia. No hay una decisión definitiva que permita sustituir un flujo por otro.

**Respuesta necesaria:** nombres de planes, precio/moneda, duración e inicio de vigencia; beneficios y requisitos (incluido equipo propio), si son personales o aplican a acompañantes; condiciones para renovar antes/después del vencimiento; y elección explícita entre pago único con renovación manual o cobro recurrente. Si eligen recurrencia, definir frecuencia, cancelación de renovaciones, impago y efecto sobre la vigencia ya pagada. No trasladar automáticamente la política de reservas a suscripciones.

**Qué queda pendiente:** catálogo de planes, compra/checkout de membresía, activación automática y cualquier suscripción. La gestión de vigencias ya disponible se conserva. **Cierre:** registrar respuesta y reglas acordadas, actualizar F12/contrato y después implementar; no crear precios o beneficios de ejemplo como definitivos.

### OQ-03 · F03/R06: responsivas, llegada y QR

**Estado vigente · 15 dic:** Kevin autorizó desarrollar la base dejando pendiente el texto oficial. [Contrato completo](RESPONSIVAS-BASE.md). Ya implementados versiones, aceptación, firma por adulto/tutor, revisión, historial/descarga privados y control de llegada; no queda desarrollar de cero este mecanismo. Pedir al cliente **texto oficial aprobado y plazo de conservación**. No borrar automáticamente mientras se define; no se sembraron documentos oficiales ni se habilitó admisión con demo. Organizador consulta avance, no firmas ajenas; personal y firmante/tutor consultan sus evidencias autorizadas. El frontend/canvas lo integra Thiago. Los párrafos históricos de debajo sobre «módulo pendiente de implementar» quedan sustituidos por esta actualización.

**Actualización del 27 nov:** aceptación mediante casilla y firma dibujada, cada adulto firma; tutor firma por menor con sus nombres y edad del menor. Firma por reserva, revisión de responsiva por Recepción y consulta/descarga de Administrador/Recepción/cliente dentro de su acceso autorizado. Texto oficial se enviará después. **2.5 sigue pendiente:** pregunta retención; «por cada visita» no indica años/plazo. Falta precisar acceso del organizador en grupos. [Detalle](DEFINICIONES-CLIENTE-2026-11-27.md#responsivas--oq-03--r06). No habilitar admisión con un texto ficticio ni eliminar documentos al terminar una visita. El contexto siguiente es histórico.

**Estado:** abierta, 24 nov 2026. **Responsable:** cliente para contenido y procedimiento; frontend para concretar captura/firma y escaneo.

**Origen del inconveniente.** La llegada exige pago verificado y responsiva por participante. Aceptar el reglamento en el wizard actual no equivale a firmar esa responsiva. Falta definir qué documento se acepta y cómo queda evidencia de quién lo firmó, especialmente cuando el participante es menor. Por eso tampoco se puede calcular una última visita real a partir de una reserva pagada.

**Respuesta necesaria:** texto/documento oficial y su versión; mecanismo de aceptación/firma (digital, carga de documento o validación presencial); quién firma por cada adulto/menor y cómo se vincula al tutor; si se firma por reserva o tiene vigencia reutilizable; datos/evidencias a conservar, plazo de conservación y acceso/descarga. Frontend debe indicar en qué pantalla se firma y cómo Recepción revisa la evidencia antes de admitir.

**Reglas ya confirmadas, no volver a decidir:** llegada desde tres minutos antes y tolerancia de tres minutos; validar pago y responsivas; al admitir, registrar utilización y descontar consumibles una sola vez. No asistió conserva el cobro, libera la línea y no consume inventario. La cuenta del cliente es obligatoria.

**Actualización 2 dic:** formato QR implementado con Data Protection y propósito de llegada; solo UUID protegido, acceso del titular y lectura por personal activo. Búsqueda manual por UUID y estados de asistencia implementados. [Rutas y contrato](LLEGADAS.md). Falta integración de Thiago; el QR no es comprobante de pago.

**Qué queda pendiente:** evidencia de responsivas, admisión/llegadas, ausencias y QR; última visita de F14 y asistencia en F15. **Cierre:** disponer de contenido y procedimiento acordados, documentar contrato y luego implementar/pruebar. No habilitar llegada saltándose responsivas para completar otro pendiente.

### OQ-04 · Eventos e inscripciones

**Decisión vigente · 15 dic:** Kevin autorizó avanzar con las propuestas del equipo para V1. [Reglas y API](EVENTOS-V1.md). Cupo/precio/edades/menores/grupo/plazo/líneas configurables; configuración explícita para abrir ventas. Cancelación/reprogramación administrativa y traslado solo entre eventos de igual precio/cupo compatible, sin diferencias/saldos/reembolsos automatizados. QR registra presencia en evento, no admisión a tiro ni responsiva. El backend de este flujo ya está implementado; no esperar otra respuesta de OQ-04 para publicarlo/integrarlo. Preguntas históricas de debajo sustituidas para V1; cambios posteriores del cliente se registrarán como ajustes.

**Actualización del 27 nov:** todos pagados, cupo por persona, una persona inscribe a varios, apartado temporal, asistencia por QR, pase a otro evento si el organizador cancela e inscripción trasladada a nueva fecha al reprogramar. Pendientes expresos: edades/menores (3.4), plazo de apartado (3.8; prefieren menos de 10 min sin fijarlo), líneas afectadas (3.9), límite por grupo y condiciones del traslado. [Detalle](DEFINICIONES-CLIENTE-2026-11-27.md#eventos--oq-04). No se implementaron esas operaciones con esta actualización; el contexto siguiente es histórico.

**Estado:** abierta, 24 nov 2026. **Responsables:** cliente y frontend.

**Origen del inconveniente.** Existen pantallas, pero falta acordar el modelo operativo de inscripciones. El 24 nov Kevin autorizó desarrollar únicamente eventos informativos: catálogo/gestión, fechas, descripción, imagen por URL y publicación. Esta entrega no implica inscripción, reserva de cupo ni cobro. Generar un reporte operativo antes de acordar y registrar esas operaciones produciría datos sin una definición común.

**Respuesta necesaria:** datos del evento, fecha/hora/zona/duración y ubicación; cupo y unidad de inscripción (persona/grupo), edades y tutor; inscripción con cuenta, pago gratuito/de pago y plazo de apartado si corresponde; participantes y comprobación de asistencia; relación con líneas y disponibilidad de reservas ordinarias. Precisar si cancelación por organizador, reprogramación y devoluciones tienen reglas propias, sin asumir que la política de reservas aplica a eventos. Frontend debe identificar pantallas y estados que necesita gestionar.

**Qué queda pendiente:** inscripción/pago, cupos, inscritos/asistencia, relación con reservas/líneas y reporte F15. Catálogo y gestión informativa disponibles según [EVENTOS.md](EVENTOS.md); frontend por integrar. **Cierre:** acordar el flujo operativo y sus reglas, documentar contrato y después implementar; no tratar datos de demostración como eventos reales. OQ-04 permanece abierta.

### OQ-05 · Alimentos: cobro, preparación y entrega

**Avance A04 · 1 dic:** rol Barra=3 implementado, asignable solo por Administrador. Puede consultar órdenes, preparar/Listo, entregar y resolver no recogidos; no cobra, crea mostrador, edita carta/inventario ni hereda otros permisos de Recepción. Revalidación de perfil activo en servidor y referenciaCobro oculta. Migración aplicada, sin cuentas reales asignadas ni frontend cambiado. [Matriz y conexión frontend](ROL-BARRA.md). Acceso de Barra pasa de desarrollo pendiente a API por publicar/conectar; no activa alimentos ni cierra dudas de faltantes/horario/pago online.

**Avance A03 · 1 dic:** no recogidos implementados, con cierre manual de orden abierta y decisión por partida/cantidad entre merma (salida física) y reintegración (solo liberar apartado). Motivo/actor/fecha, pago preservado, operación completa idempotente, terminal NoRecogido y métricas F27. Hoy Administrador/Recepción; **rol Barra aún pendiente**. [Contrato para frontend](NO-RECOGIDOS-ALIMENTOS.md). No activa el módulo ni resuelve la pregunta de faltantes/sustituciones/reembolsos de órdenes aceptadas/pagadas; mantener A01 apagado.

**Avance A02 · 1 dic:** apartados al aceptar implementados; preparación/cobro los conservan y entrega libera el propio con salida física única. Carta muestra disponible, inventario expone físico/apartado/disponible. Migración aplicada y API por publicar. Las órdenes anteriores sin apartado intentan obtenerlo al avanzar/cobrar/entregar; sin stock devuelven 409. No recogidos/merma/reintegración y rol Barra continúan como desarrollo pendiente. A01 permanece apagado; faltantes de órdenes aceptadas/pagadas siguen esperando respuesta. [Contrato A02](ORDENES-ALIMENTOS.md#a02--apartados-de-inventario--1-dic-2026).

**Decisiones de Kevin · 30 nov:** confirmado cobro al entregar (descartada su propuesta intermedia de preparar solo después de pagar). Apartar las unidades desde que el pedido se acepta y durante preparación/entrega. Para no recogidos, Barra elige por producto/cantidad **Merma** (salida física) o **Reintegrar a disponibles** (liberar apartado, sin nueva entrada física); admitir ambas opciones en órdenes mixtas, con auditoría e idempotencia. Nuevo rol **Barra** limitado a consulta operativa de alimentos, preparación/estados, entrega y esa resolución; no hereda permisos generales de Recepción ni se le concede cobro. Opciones visibles en el frontend por Thiago; backend aún por implementar. [Reglas completas](DEFINICIONES-CLIENTE-2026-11-27.md#aclaración-de-kevin--30-nov-2026--reglas-acordadas-pendientes-de-implementar).

La definición de protección de stock/no recogidos/rol deja de ser una pregunta abierta y pasa a desarrollo pendiente; **no se considera funcionalidad terminada**. Pregunta 2 pendiente: tratamiento de faltantes de pedidos ya aceptados/pagados (sustitución, diferencias de precio y alternativa rechazada). Horario 4.5 conserva su interpretación provisional documentada, sin asumir horario reducido. Mantener A01 desactivado. F26, pausado durante la aclaración de Kevin, se retomó el 1 dic y solo consulta la habilitación; no implementa esas reglas ni habilita el módulo.

**Desarrollo A01, 27 nov:** base implementada con rutas propias, estados de preparación/pago separados, registro manual de cobro local y entrega transaccional/idempotente con inventario. Se publica **desactivada para producción** hasta acordar protección de stock durante preparación y casos de faltantes/no recogidos. Crear comprueba existencias sin reservarlas; no garantiza suministro a todas las órdenes abiertas. No se creó rol Barra ni cancelaciones/reembolsos. El equipo/Thiago deben coordinar además la transición desde alimentos en `/api/pedidos`, que conserva su comportamiento anterior. [Contrato](ORDENES-ALIMENTOS.md). OQ-05 sigue abierta.

**Actualización del 27 nov:** acepta pago online/local; local con tarjeta o transferencia. Preparar sin exigir pago previo; cobro local al entregar. Bebidas/snacks/comida, compra sin reserva, recogida en Recepción y flujo Recibido → En preparación → Listo → Entregado. Recepción/barra avanzan estados; stock se descuenta solo al entregar. Política declarada: no cancelaciones, reembolsos ni devoluciones, y señalar agotados desde Administración. **No confundir entrega con confirmación de pago de la tienda actual.** Falta decidir acceso de barra, interpretar 4.5 («No, todo el horario del club» frente a horario restringido), proteger stock aceptado y resolver faltantes posteriores/no recogida. [Detalle](DEFINICIONES-CLIENTE-2026-11-27.md#alimentos-y-bebidas--oq-05). Las opciones A/B/C y preguntas siguientes son históricas: la respuesta nueva combina pago online/local y preparación sin pago previo; no habilitar automáticamente B con la antigua exigencia de pago antes de preparar.

**Estado:** abierta, 24 nov 2026. **Responsables:** cliente y frontend.

**Origen del inconveniente.** Ya existen productos categoría Alimento, inventario, pedidos generales y reporte de sus partidas pagadas/recogidas. Esto no define el flujo específico de cocina ni cuándo se acepta y prepara una orden de alimentos.

**Respuesta necesaria:** pago en línea, en el club o ambos y forma de registrar/verificar el cobro; si se prepara antes o después de confirmar pago; carta/subcategorías, disponibilidad y horarios; relación de la orden con reserva, cliente o recogida; estados y quién puede avanzar recibido → preparación → listo → entregado; momento del descuento de stock y tratamiento de falta de existencias, pedidos no recogidos o cancelaciones antes de preparar. Frontend debe describir el recorrido esperado en `/alimentos` y `/admin/alimentos`.

**Propuesta de frontend (25 nov 2026) — para decidir con el cliente y Kevin.**

Hoy la carta `/alimentos` es **solo de consulta** (precio, foto, agotado). No se piden alimentos desde la web **ni al reservar**: se piden y pagan en barra. La cotización sí incluye el pedido desde el sitio con estados recibido → en preparación → listo → entregado; agregar alimentos a la reserva (combo) **no** está en la cotización y sería un extra.

| Opción | Recorrido | Backend (Kevin) | Frontend |
| --- | --- | --- | --- |
| **A. Pedido web · pago en barra** *(recomendada)* | Durante su visita el cliente pide desde el celular (a su línea o en barra). Recepción ve el pedido, lo avanza recibido → en preparación → listo → entregado y cobra al entregar. | Orden de alimentos con estados de cocina, permisos de Recepción para avanzar estados, registro del cobro en barra y descuento de stock al entregar (o al cobrar). | Pantallas ya diseñadas en modo demo (`/alimentos` con carrito y seguimiento; `/admin/alimentos` con tablero por estado y venta en mostrador): solo conectar. |
| **B. Pedido web · pago en línea** | Igual que A, pero se paga con Mercado Pago al pedir; cocina prepara solo pedidos pagados. | Lo de A + cobro con Mercado Pago (depende de R05) y reglas de reembolso si se agota. | Lo de A + botón de pago. |
| **C. Solo carta** | Como hoy: consultar en la web, pedir y pagar en barra. | Nada. | Nada (ya conectado). |

**Preguntas para el cliente:**
1. ¿Opción A, B o C? (¿Se cobra en barra, en línea o ambas?)
2. ¿Se puede pedir solo si el cliente está en el club / tiene reserva ese día, o cualquiera?
3. Entrega: ¿a la línea de tiro, en barra o ambas?
4. Horario de cocina (¿igual al del club?) y categorías de la carta (bebidas, snacks, comida…).
5. Si un producto se agota después de pedir o el cliente no recoge: ¿qué pasa?

**Para Kevin (cuando el cliente responda):** contrato de órdenes de alimentos con estados, permisos de Recepción, momento del descuento de stock y, si aplica, cobro. Mientras tanto no se cambia nada en el frontend: la carta sigue como consulta.

**Qué queda pendiente tras A01:** activar el flujo operativo cuando se acuerden protección de stock, faltantes/no recogidos y permisos de barra; integración de pago online, frontend, transición desde pedidos anteriores, subcategorías/horarios y métricas propias. La carta básica sigue disponible según [ALIMENTOS.md](ALIMENTOS.md). El reporte existente conserva sus partidas en pedidos generales pagados/recogidos y no representa las nuevas órdenes de cocina. El contrato de la base ya está documentado, pero **OQ-05 permanece abierta y el módulo comercial no se declara cerrado**.

## Referencias

- [Índice de documentación](README.md).
- [Configuración operativa](OPERACION.md).
- [Paquetes y consumibles](PAQUETES.md).
- [Consulta de disponibilidad](DISPONIBILIDAD.md).
- [Apartados temporales](APARTADOS.md).
- [Autenticación y roles](AUTH-BACKEND.md).
- [Blog](BLOG.md).
- [Reportes](REPORTES.md).
- [Imágenes](IMAGENES-API.md).
- [SEO](SEO.md): prerender, sitemap y pasos de Search Console y Perfil de Empresa.
- [Contexto e instrucciones del proyecto](../CLAUDE.md): contiene acuerdos y estado histórico; contrastar sus pendientes antiguos con este roadmap y las aclaraciones posteriores.

Los PDF de preguntas y respuestas fueron proporcionados al equipo y analizados, pero no se incorporan automáticamente al repositorio desde la carpeta personal de descargas.

## Cierre R03.3 · 20 nov 2026

Historial propio implementado en GET /api/apartados, con filtros de estado, paginación y consultadoEnUtc. No requiere migración ni proceso de borrado. Verificación local: 251 pruebas aprobadas; 36 PostgreSQL omitidas en esa ejecución y casos de concurrencia excluidos por petición del usuario. La ejecución completa previa encontró límite de conexiones PostgreSQL (53300); no se presenta como aprobada. Las cifras de R03.2 anteriores son históricas.

Verificación PostgreSQL adicional y acotada: 3 pruebas aprobadas de vencimiento exacto, conservación de ocupación al cambiar configuración y migración protegida. No se ejecutaron casos de concurrencia en esta comprobación. Sigue pendiente una ejecución completa de PostgreSQL sin saturación de conexiones.

Decision R04 - 20 nov 2026: cuenta del cliente obligatoria tambien en mostrador; registro autonomo o asistido mediante el flujo existente. Esta decision se implemento en R04.2.

## Cierre R04.1 · 20 nov 2026

Reservaciones web implementadas desde apartado propio, con participantes/tutor, copias de precios y consumibles, idempotencia, detalle e historial. No se cobra ni descuenta inventario; aplica tarifa general mientras se define CARTAQ. R04.2 (mostrador) se cerro el 22 nov 2026; R05 confirmara pagos y agregara ocupacion confirmada.

Verificación: 262 pruebas locales aprobadas, 37 PostgreSQL omitidas en esa ejecución; concurrencia excluida por indicación del usuario. Tres pruebas PostgreSQL específicas aprobadas por separado: reserva/snapshots/migración protegida y compatibilidad con las migraciones anteriores de apartados y operación. Sin ejecución completa de PostgreSQL. Modelo sincronizado con la migración `20261120203716_ReservasWebIniciales`, aplicada en Supabase.

## Corrección de pruebas · 23 nov 2026

Corregidos tres fallos reproducidos: el flujo de mostrador ahora omite la transacción únicamente con el proveedor no relacional de pruebas, como el flujo web existente; PostgreSQL conserva su transacción serializable. La prueba de paginación cuenta los cuatro perfiles iniciales, incluido Recepción. La prueba de acceso administrativo espera 403 para un cliente, según la política del endpoint.

Verificación actual: **265 pruebas locales aprobadas, cero fallidas y 37 PostgreSQL omitidas**. Casos de concurrencia excluidos por indicación del usuario. No se ejecutó PostgreSQL en este cierre; no requiere migración. Las tres pruebas HTTP de mostrador ya tienen resultado aprobado. R05 sigue pendiente de conciliación, credenciales, HTTPS y pruebas integradas.

## Avance R05 · 23 nov 2026

Conciliación manual por pedido/reserva para Administrador, búsqueda paginada y consulta de detalle en Mercado Pago, reintentos idempotentes y validaciones compartidas con webhook. Se corrigió la asociación de intentos sucesivos: una aprobación posterior guarda el identificador del cobro correcto sin sobrescribir una confirmación previa. No requiere migración ni credenciales para ejecutar las pruebas simuladas.

Verificación: **282 pruebas locales aprobadas, cero fallidas y 38 PostgreSQL omitidas**; concurrencia excluida por indicación del usuario. Incluye 17 casos nuevos de R05. Una prueba PostgreSQL de conciliación aprobada por separado en esquema temporal, con HTTP simulado. No se presenta como ejecución completa de PostgreSQL ni compra sandbox real. Siguiente: credenciales de Mercado Pago, webhook HTTPS, conexión frontend y pruebas integradas; la conciliación programada queda pendiente.

## Avance F04, F05 y F07 · 23 nov 2026

Backend terminado para los tres contratos: datos de líneas y conteo de participantes; ventana pública de anticipación; nombre/teléfono en pedidos administrativos. Integración frontend pendiente. Sin migración: solo se vincula la navegación de línea a su FK existente y se amplían las respuestas. Se ajustó la prueba de reconstrucción de reservas para respetar la FK de pagos y las migraciones posteriores de mostrador/R05 dentro del esquema temporal.

Verificación: 285 pruebas locales aprobadas; 39 PostgreSQL omitidas en esa ejecución y concurrencia excluida por indicación del usuario. Dos pruebas PostgreSQL específicas aprobadas por separado: reservas/líneas y pedidos/reportes. Modelo sin cambios de esquema pendientes. Ver [contratos](FRONTEND-CONTRATOS.md). Continúan pendientes las otras solicitudes F; próximos candidatos de backend: F08/F11 (existencias de tienda), F13 (historial global), F15 (CSV legible) y F17 (marcas). F06 debe coordinarse con pagos iniciados y las reglas de cancelación; F09/F12 requieren cerrar variantes/planes.

## Avance F08/F11/F13/F15 · 23 nov 2026

Stock al crear pedidos, existencias/agotado públicos, historial global de inventario con autor y CSV legibles implementados. F08 conserva pendientes los estados adicionales; F15 conserva pendientes los nuevos reportes por módulo. Sin migración. La prueba de falta de stock al pagar ahora retira existencias después de crear el pedido, para seguir comprobando esa segunda validación.

Verificación: **290 pruebas locales aprobadas, cero fallidas y 40 PostgreSQL omitidas**. Diez pruebas PostgreSQL específicas aprobadas por separado (nueve de escrituras sin concurrencia y una de stock/autor/reportes). Concurrencia omitida por indicación del usuario. Se corrigió la traducción SQL del filtro de autor antes de cerrar. Modelo sin cambios de esquema pendientes.

F09 requiere definir tallas/variantes, SKU e inventario por variante y relación con pedidos. F10 se normaliza como plantillas de avisos; marcas queda solo en F17. F10 no tiene bloqueo técnico y puede implementarse separada del envío R07. Trabajo disponible: F10/F17 y F16; F06 requiere coordinar cancelación con pagos iniciados.

## Cierre F10 · 23 nov 2026

Persistencia de correo remitente y dos plantillas actuales implementada, solo Administrador, versión obligatoria y auditoría. Valores iniciales vacíos. Migración `20261123213918_ConfiguracionAvisos` aplicada en Supabase. Frontend por conectar; no se envían mensajes ni se configura proveedor en este bloque. [Contrato](AVISOS.md).

Verificación: **296 pruebas locales aprobadas, cero fallidas y 41 PostgreSQL omitidas**; una prueba PostgreSQL específica aprobada por separado (migración, RLS, persistencia, auditoría y límites). Concurrencia omitida por indicación del usuario. Modelo sincronizado con migración. Revisión sin hallazgos importantes.

Definición posterior a los pendientes anteriores: F09 ya tiene tallas S/M/L/XL, colores como productos independientes y precio común del producto; implementación pendiente. F17 (marcas) y F16 (portadas del blog) continúan disponibles como siguientes mejoras. R05 sigue esperando credenciales/HTTPS y pruebas integradas.

## Cierre F09 · 23 nov 2026

Backend de tallas implementado: catálogo/ficha/gestión, stock por talla, movimientos e historial, pedidos con varias tallas del mismo producto, pagos y nombres de talla en checkout/reportes. Mantiene precio común y productos independientes por modelo/color. Activación explícita para conservar la compatibilidad; cambiar el modo exige saldo cero por grupo y ausencia de pedidos pendientes. No se asignan tallas al stock histórico.

Migración `20261123214835_TallasPlayeras` aplicada en Supabase. Frontend por conectar según [contrato](TALLAS.md). Verificación: **300 pruebas locales aprobadas, cero fallidas y 42 PostgreSQL omitidas**, más una prueba PostgreSQL específica aprobada por separado para migración/datos anteriores y flujos por talla. Concurrencia omitida por indicación del usuario. Modelo sincronizado; revisión sin hallazgos importantes. Siguientes mejoras disponibles: F17 y F16; R05 sigue pendiente de credenciales, HTTPS y pruebas integradas.

## Cierre F17/F16 · 23 nov 2026

Marcas y carga de logos, junto con portadas del blog, implementadas. Migración `20261123223905_MarcasYPortadasBlog` aplicada: tablas con RLS y buckets públicos `pcp-marcas`/`pcp-blog` con políticas ligadas a cargas reservadas por Administrador. Logos 2 MiB, portadas 5 MiB, PNG/JPG/WebP; SVG excluido del contrato y selector. Los archivos anteriores se conservan, y las operaciones antiguas no restauran imágenes sustituidas/retiradas. Se ajustó el panel de marcas para recargar versiones y reintentar sin editar otra vez los mismos campos.

Verificación: **310 pruebas locales aprobadas, cero fallidas y 44 PostgreSQL omitidas**. Tres comprobaciones PostgreSQL específicas aprobadas por separado (migración/cargas simuladas, provisión real de Storage y migración anterior del blog). Modelo sincronizado y revisión sin hallazgos importantes. TypeScript/Vite/prerender compilan. Concurrencia omitida por indicación del usuario.

Pendiente prueba de carga con JWT real y conexión del selector de portada del blog. Marcas ya dispone del panel/consumo público existente. [Contrato](MARCAS-Y-PORTADAS.md). R05 continúa pendiente de credenciales, HTTPS y pruebas integradas; F06, F12, F14 y los reportes restantes de F15 siguen abiertos con sus dependencias.

## Avance R05 · 24 nov 2026

Conciliación programada implementada para pedidos de Mercado Pago y reservas, con configuración validada, lotes, timeout, rotación y progreso persistente. Excluye pagos manuales y conserva la ocupación durante revisiones parciales o fallidas. Reabrir un checkout rechazado lo vuelve elegible; un intento posterior pendiente puede reemplazar un rechazo anterior sin sobrescribir confirmaciones. La conciliación manual puede completar la protección de una reserva interrumpida.

Migración `20261124141606_ConciliacionProgramada` aplicada en Supabase. Clasifica pagos anteriores solo cuando existe una preferencia Mercado Pago. **Servicio deshabilitado por defecto y no activado en este entorno**; depende de credenciales y de mantener la API encendida. No tiene exclusión distribuida entre réplicas; las confirmaciones reutilizan la idempotencia existente.

Verificación: **324 pruebas locales aprobadas, cero fallidas y 45 PostgreSQL omitidas**; una prueba PostgreSQL específica aprobada por separado en esquema temporal para migración, datos anteriores, exclusión de pagos manuales y confirmaciones sin doble descuento. Modelo sin cambios pendientes y revisión realizada. Concurrencia omitida por indicación del usuario. No hubo compras sandbox reales ni cambios en frontend.

R05 sigue abierto por credenciales de Mercado Pago, publicación HTTPS, conexión frontend y pruebas sandbox. F06/R06 deben coordinar cancelaciones/llegadas con pagos pendientes y `ConciliacionEnCurso`; F12, F14 y reportes restantes F15 conservan sus dependencias. [Configuración y operación](MERCADO-PAGO.md).

## Actualización a .NET 10 · 24 nov 2026

API y pruebas migradas a `net10.0`, paquetes Microsoft/EF Core 10.0.15 y proveedor PostgreSQL Npgsql 10.0.4. SDK estable .NET 10 seleccionado mediante `global.json` y herramienta EF reproducible con `dotnet tool restore`. Se mantiene User Secrets y el contrato del frontend. No se cambiaron tablas, datos ni migraciones históricas; EF no detecta cambios de modelo pendientes.

Verificación: **324 pruebas locales aprobadas, cero fallidas y 45 PostgreSQL omitidas**; cuatro pruebas PostgreSQL específicas aprobadas por separado y secuencialmente para conciliación, reservas, tallas/inventario y flujo HTTP administrativo/auditoría. Concurrencia omitida por indicación del usuario. Compilación sin advertencias y publicación Release correctas; artefactos publicados arrancados localmente, Swagger HTTP 200 con 70 rutas. Sin paquetes vulnerables detectados en la API por NuGet al verificar. No se desplegó a Azure ni se hicieron pagos sandbox reales.

Siguiente: configurar/publicar App Service con .NET 10 y verificar login real, CORS y webhook HTTPS cuando estén las credenciales. F06 continúa pendiente de la definición de cancelación anterior. [Guía de ejecución y publicación](DOTNET10.md).

## Corrección del flujo Azure · 24 nov 2026

Corregido `MSB1003` en `.github/workflows/main_pcpshootingapi.yml`: compilación y publicación apuntan explícitamente a `PCP-Shooting/PCP-Shooting/PCP-Shooting.csproj`, en lugar de buscar un proyecto en la raíz. SDK fijado a la familia 10.0; artefactos publicados y descargados en carpetas explícitas, con error si no existen archivos. Se conservan aplicación, slot y autenticación Azure existentes. Comandos de compilación y publicación comprobados localmente, sin errores ni advertencias, con DLL generada. La ejecución remota y el despliegue siguen pendientes de comprobar en GitHub Actions.

## Avance F14/F15 · 24 nov 2026

F14 agrega reservas web/mostrador al historial administrativo del cliente, con `paginaReservas`, orden estable, aislamiento por usuario y los estados actuales de pago. F15 agrega `GET /api/reportes/reservas` en JSON/CSV: filtros de usuario, estado y rango UTC sobre el inicio de actividad, total confirmado sobre el conjunto filtrado, límite y protección CSV existentes. Ambas consultas requieren Administrador activo. La ficha y el reporte respetan pagos pendientes y `ConciliacionEnCurso`; no interpretan una reserva pagada como visita realizada.

Sin migración; modelo sincronizado. Frontend por conectar según [contratos](FRONTEND-CONTRATOS.md) y [reportes](REPORTES.md). Despliegue de la base .NET 10 confirmado por Kevin; estos cambios nuevos todavía deben subirse y desplegarse.

Verificación: **335 pruebas locales aprobadas, cero fallidas y 45 PostgreSQL omitidas**; cuatro pruebas PostgreSQL específicas aprobadas por separado y secuencialmente (historial con reservas y reporte en los tres estados, contratos administrativos, tienda/inventario y tallas). Se corrigió y comprobó la traducción SQL de los filtros antes de cerrar. Revisión sin hallazgos materiales; concurrencia omitida por indicación del usuario.

F14 sigue parcial: correo de Supabase Auth y última visita pendientes (esta última depende de R06). F15 sigue parcial: reportes de alimentos/eventos y datos de llegada/ausencia pendientes; el modelo actual no tiene entidades de eventos ni registros de visitas. F12 conserva la dependencia de planes y reglas CARTAQ definitivos. F06 sigue en OQ-01, sin cambios en cancelaciones ni reembolsos.

## Avance F14/F15 · correo y alimentos · 24 nov 2026

F14 agrega `correo` a la raíz del historial administrativo. Se consulta por UUID exacto en Supabase Auth mediante la conexión del servidor existente, sin duplicar el correo en perfiles ni modificar cuentas. Devuelve nulo para cuenta ausente/eliminada o sin correo; errores de conexión/permisos se propagan como errores. Solo Administrador activo; los otros roles no llegan a consultar Auth. La última visita continúa pendiente de R06.

F15 agrega `GET /api/reportes/alimentos` JSON/CSV para partidas de categoría Alimento en pedidos Pagado/Recogido. Filtra usuario, producto y fechas de creación del pedido; conserva cantidades/precios unitarios históricos, suma solo las partidas alimenticias y excluye ropa de pedidos mixtos. CSV mantiene exportación completa filtrada, límite 10000 y protección de fórmulas. Categoría/nombre/SKU actuales del producto: la clasificación histórica no es inmutable. Este reporte no sustituye el módulo pendiente de preparación/entrega de alimentos ni es un reporte por fecha de cobro.

Verificación: **347 pruebas locales aprobadas, cero fallidas y 47 PostgreSQL omitidas**. Cuatro pruebas PostgreSQL específicas aprobadas por separado y secuencialmente: alimentos, consulta real de correo de Auth (solo lectura), historial y contratos administrativos. Compilación Release sin errores/advertencias; EF sin cambios de modelo pendientes. Sin migración; revisión sin hallazgos materiales. Concurrencia omitida por indicación del usuario. Frontend por conectar y cambios por desplegar.

Pendientes actuales: F06/OQ-01, F12/planes CARTAQ, última visita y llegadas/ausencias R06, eventos y su reporte F15, flujo operativo de alimentos e integración/pruebas reales de Mercado Pago. [Contrato actualizado](FRONTEND-CONTRATOS.md).

## Diagnóstico Azure · 24 nov 2026

HTTPS responde y CORS permite http://localhost:5173 después de configurar las variables de entorno. Las rutas protegidas sin sesión devuelven 401. Catálogo y ventana de disponibilidad siguen devolviendo 500; falta la excepción del servidor para identificar la causa. No dar por verificada la conexión PostgreSQL ni el login real del despliegue.

Se agregó Microsoft.Extensions.Logging.AzureAppServices 10.0.15 y AddAzureWebAppDiagnostics para integrar ILogger con los registros de App Service. Debe publicarse el cambio, conservar activo el registro de aplicaciones en sistema de archivos y reproducir la petición con Secuencia de registro conectada. No se activaron páginas públicas de errores detallados ni se cambiaron secretos. Ver docs/DOTNET10.md.

Verificación local: 347 pruebas aprobadas, cero fallidas y 47 PostgreSQL omitidas; concurrencia excluida por indicación del usuario. Sin cambios de modelo ni migración. La captura remota y la causa del 500 quedan pendientes de comprobar después del despliegue.

### Resolución de conexión Azure · 24 nov 2026

Kevin corrigió un salto de línea accidental en la contraseña de ConnectionStrings__Postgres. La excepción de formato de Npgsql quedó resuelta. Comprobación remota posterior: GET /api/productos y /api/disponibilidad/ventana devuelven 200; /api/usuarios/yo y /health/postgres sin sesión devuelven 401 con desafío Bearer. Preflight para http://localhost:5173 devuelve 204 y permite ese origen. Las consultas públicas verifican acceso a PostgreSQL desde Azure; no se ejecutó el health check administrativo autenticado.

Pendientes de comprobar en el despliegue: login con JWT real, permisos por rol con sesiones reales, subida a Storage y frontend conectado a esta URL. No se modificaron productos, cuentas ni otros datos durante estas comprobaciones.

### Frontend local conectado a Azure · 24 nov 2026

Configurado PCP-ShootingWeb/.env.local con VITE_DATA_SOURCE=api y VITE_API_URL apuntando al App Service publicado, conservando configuración Supabase existente. El archivo local está ignorado por Git; la plantilla .env.example incluye la URL pública de Azure. Compilación TypeScript/Vite/prerender aprobada y servidor local en http://localhost:5173 comprobado con HTTP 200; módulo API servido por Vite contiene el destino Azure. Login real todavía pendiente de comprobar por el usuario.

Vercel necesita variables propias (datos en modo api, URL Azure, URL y publishable key Supabase); configurar su dominio exacto como origen adicional en Azure y URLs de retorno en Supabase. No se publicó frontend desde esta sesión. Guía en docs/DOTNET10.md.

## Galería implementada · 24 nov 2026

Diseño y ejecución aprobados por Kevin. Backend con álbumes/fotos, versiones, orden, portada derivada de la primera foto visible, publicación/ocultación, paginación y carga idempotente. Administración exclusiva para Administrador activo. JPG/PNG/WebP hasta 5 MiB; sin videos ni borrado físico. Bucket público pcp-galeria: ocultar quita de listados, no revoca enlaces anteriores, según lo aprobado.

Migración 20261124171633_GaleriaInicial aplicada en Supabase después de comprobar esquema, RLS y función/política de Storage. Verificada la provisión real del bucket y permisos. Frontend conectado en /galeria y Contenido → Galería, con carga múltiple por archivo, recuperación de fichas sin imagen, reemplazo, edición de metadatos, orden y publicación; filtros/visor públicos sin datos ficticios.

Verificación: 355 pruebas locales aprobadas, cero fallidas y 50 PostgreSQL omitidas en esa ejecución; tres comprobaciones PostgreSQL específicas aprobadas por separado. Modelo sin cambios pendientes y compilación TypeScript/Vite/prerender correcta. Revisión independiente corrigió filtro seleccionado, duplicación de páginas y conservación de aviso/borrador ante conflicto. Concurrencia omitida por indicación del usuario.

Comprobación en navegador: galería vacía contra API local y panel denegado con la sesión no administrativa disponible. Sin contenido ficticio público ni carga con JWT real de Administrador. Pendientes: desplegar API/frontend, primera carga/publicación con Administrador y comprobación visual completa con fotos reales, incluida móvil. El frontend local quedó nuevamente apuntando a Azure. Contrato y límites en docs/GALERIA.md; registro de ejecución en docs/GALERIA-PLAN.md. Los OQ de otros módulos permanecen abiertos.

## Contenido institucional editable · 24 nov 2026

API pública y gestión solo Administrador para textos de Nosotros/seguridad, testimonio opcional, pie del sitio, contacto, mapa y redes. Configuración única JSONB tipada, validación de documento completo/enlaces/teléfonos, versión y auditoría; migración 20261124173746_ContenidoInstitucional aplicada en Supabase con RLS. No se inicializa un testimonio ficticio ni se cambia la configuración operativa de reservas.

Panel Contenido → Textos conectado; guardar publica y actualiza la pestaña actual. Fuente compartida en Nosotros, Contacto, pie, menú lateral, portada, recogida de pedidos y enlaces de soporte. Contactos/redes actualizados también en JSON-LD de inicio; horario informativo separado de turnos y horario SEO estructurado. Si la API pública falla se conserva el contenido conocido del sitio; otras pestañas deben recargar. Sin cambios en formularios de contacto, correo de avisos ni Auth.

Verificación: 367 pruebas locales aprobadas, cero fallidas y 51 PostgreSQL omitidas; cinco comprobaciones PostgreSQL aprobadas por separado y secuencialmente (contenido, galería x3 e historial). Frontend compila y modelo sincronizado. El fixture PostgreSQL ahora ejecuta los scripts generados mediante ADO para soportar JSON literal sin interpolación de formato. Revisión corrigió datos de contacto obsoletos en JSON-LD. Concurrencia omitida por indicación del usuario.

Pendientes: desplegar API/frontend y comprobar edición con sesión real de Administrador y recorrido visual completo. Avisos públicos y formulario de contacto siguen disponibles como próximos desarrollos; los OQ ajenos permanecen abiertos. Contrato en docs/CONTENIDO-SITIO.md.

## Formulario y bandeja de contacto · 24 nov 2026

Recepción pública implementada con nombre, correo, teléfono opcional, motivo y mensaje; exige aceptación declarada de privacidad y registra su fecha UTC. UUID estable evita duplicar reintentos del mismo contenido; respuestas públicas no exponen estado de atención ni notas. Límite de 5 intentos por ventana fija de 5 minutos por IP remota/instancia, campo trampa y tamaño de petición limitado. Sin guardar IP ni confiar directamente en X-Forwarded-For del navegador.

Administración dispone de listado paginado con búsqueda/filtros, detalle y seguimiento Pendiente/Atendida/Archivada con notas internas y control de versión. Solo Administrador activo; Recepción no tiene acceso a esta bandeja. Archivar conserva el registro. No hay envío automático de correos ni suscripción al newsletter.

Frontend /contacto envía a la API real, conserva datos/operación al fallar y confirma únicamente tras respuesta satisfactoria; campos deshabilitados durante envío. Nuevo menú Mensajes y /admin/contacto conectados con recuperación de errores y conservación de notas ante conflictos. Migración 20261124175502_SolicitudesContacto aplicada en Supabase con RLS y revocación de acceso directo.

Verificación: 377 pruebas locales aprobadas, cero fallidas y 52 PostgreSQL omitidas; una prueba PostgreSQL específica aprobada por separado para migración, RLS, flujo HTTP, filtros, idempotencia y auditoría. Frontend compila; modelo sincronizado y revisión independiente sin hallazgos materiales. Formulario público revisado visualmente en local sin enviar datos a producción. Concurrencia omitida por indicación del usuario.

Pendientes: desplegar API/frontend y comprobar envío y atención desde el sitio publicado con Administrador real; revisión visual móvil completa. Avisos públicos se completaron después en backend (ver bloque siguiente); correo/notificaciones siguen pendientes de R07. Newsletter excluido del alcance actual por decisión posterior de Kevin. Contrato en docs/CONTACTO.md.

## Avisos públicos · 24 nov 2026

**Terminado en backend.** API pública GET `/api/avisos-publicos` y gestión solo Administrador GET/listado/detalle, POST y PUT `/api/administracion/avisos-publicos`. Título opcional, texto plano, activación, orden y fechas UTC opcionales de inicio/fin; inicio incluido y fin excluido. Estados calculados Inactivo/Programado/Vigente/Vencido, filtros administrativos, paginación, versión obligatoria al editar y auditoría. Desactivar conserva el registro. Los avisos no cambian la disponibilidad de las reservas ni las plantillas de F10.

Migración aditiva `20261124180906_AvisosPublicos` aplicada en Supabase, con RLS y acceso directo revocado a `anon`/`authenticated`. Verificación: 382 pruebas locales aprobadas y 53 PostgreSQL omitidas en la suite general; una prueba PostgreSQL de este módulo aprobada por separado. Después se añadió una comprobación de orden/paginación/errores: las seis pruebas HTTP del módulo pasan. Modelo sincronizado y revisión completada. Concurrencia omitida por indicación del usuario.

**Frontend sin cambios por indicación del usuario:** el compañero conectará la presentación pública y el panel administrativo usando [AVISOS-PUBLICOS.md](AVISOS-PUBLICOS.md). Pendiente publicar la API y comprobar después el flujo integrado. No se requieren respuestas ni credenciales nuevas del cliente para este bloque.

## Eventos informativos · 24 nov 2026

**Terminado el alcance informativo en backend**, autorizado por Kevin para avanzar mientras llegan las respuestas de OQ-04. Gestión solo Administrador activo: listado/detalle, alta y edición con versión. Título, slug único, resumen, descripción Markdown, ubicación opcional, imagen opcional mediante URL HTTPS, inicio y fin UTC; estados Borrador/Publicado/Archivado. Consulta pública de lista y detalle por slug muestra solo publicados, incluidos pasados; filtros de inicio en rango semiabierto, búsqueda, próximos/finalizados y paginación. No se asignaron precios, cupos ni contenido ficticio. Archivar oculta y conserva auditoría; no es una cancelación operativa.

Migración aditiva `20261124215554_EventosInformativos` aplicada en Supabase, con restricciones de fechas/estado/textos, índice único de slug, versión de concurrencia y RLS/acceso directo revocado. Verificación: **391 pruebas locales aprobadas, cero fallidas y 54 PostgreSQL omitidas**; una comprobación PostgreSQL específica aprobada por separado para migración, RLS, traducción de filtros, publicación/archivo, persistencia y auditoría. Ocho pruebas HTTP del módulo incluidas en la suite local. Modelo sincronizado y revisión sin hallazgos materiales; concurrencia omitida por indicación del usuario.

**Frontend sin cambios:** Thiago puede integrar catálogo y gestión con [EVENTOS.md](EVENTOS.md). La imagen se asocia por URL de recurso existente (por ejemplo Storage público); no se implementó carga de archivo ni bucket propio de eventos. Pendiente desplegar la API y comprobar el flujo integrado. Inscripciones, cupos, pagos, participantes/asistencia, relación con líneas y reporte F15 siguen pendientes de OQ-04; no cambian reservas, disponibilidad o inventario.

## Carta pública de alimentos y bebidas · 24 nov 2026

**Terminado el catálogo básico en backend.** GET `/api/alimentos` paginado con búsqueda/rango de precio y GET `/api/alimentos/{sku}` con detalle, precio, imagen, notas Markdown y existencias actuales. Solo productos Alimento activos y vendibles; agotados visibles con indicador, ocultos/no vendibles/otras categorías excluidos también por SKU. Consulta anónima de solo lectura; no aparta ni descuenta inventario. Gestión existente de productos, imágenes e inventario conserva permisos de Administrador/Recepción.

Se reutilizan tablas, datos y proyección del catálogo general, sin migración ni nuevos productos de ejemplo. Verificación: **399 pruebas locales aprobadas, cero fallidas y 55 PostgreSQL omitidas**; una comprobación PostgreSQL específica aprobada por separado para filtros SQL, precio/stock, aislamiento y actualización desde gestión real. Ocho pruebas HTTP del módulo incluidas en la suite, con gestión de alimentos por Recepción. Modelo sin cambios pendientes y revisión sin hallazgos materiales; concurrencia omitida por indicación del usuario.

**Frontend sin cambios:** contrato para Thiago en [ALIMENTOS.md](ALIMENTOS.md); pendiente desplegar API e integrar carta y gestión. OQ-05 sigue abierta para subcategorías/horarios, método de pago y flujo específico de preparación/entrega. No se crearon estados de cocina ni otra forma de cobro. Los reportes mantienen su alcance actual.

## Newsletter fuera de alcance · 24 nov 2026

Kevin decidió no desarrollar newsletter: no hay evidencia de una solicitud explícita del cliente. Se retiró la propuesta y no cuenta como pendiente, dependencia ni criterio de entrega. No se creó código, modelo, migración ni suscripciones reales. Solo se reconsiderará con una petición explícita y alcance acordado. Esta decisión no afecta las membresías CARTAQ ni los avisos operativos de R07.

## F18 · Búsqueda de clientes para mostrador · 25 nov 2026

**Terminado en backend.** GET `/api/reservas/mostrador/clientes` permite a Administrador/Recepción activos buscar por nombre/teléfono de clientes activos, con término obligatorio 2–150 caracteres y paginación. Devuelve únicamente ID, nombre y teléfono; excluye personal e inactivos. El directorio general de perfiles conserva su restricción de Administrador. La creación de mostrador mantiene su revalidación de cliente y disponibilidad. [Contrato para frontend](FRONTEND-CONTRATOS.md#f18--buscar-clientes-para-reservas-de-mostrador--25-nov-2026).

Sin migración ni cambios en frontend. Verificación: **410 pruebas locales aprobadas, cero fallidas y 56 PostgreSQL omitidas**; una comprobación PostgreSQL específica aprobada por separado para filtros SQL, roles, paginación, teléfono nulo y exclusión después de desactivar un cliente. Once pruebas HTTP del módulo incluidas en la suite local. Modelo sin cambios pendientes y revisión sin hallazgos materiales; concurrencia omitida por indicación de Kevin.

Kevin confirmó configuradas `Supabase__PublishableKey` y `Supabase__Url` en Azure. Se actualizaron el aviso principal y F16: queda por comprobar una subida real, sin darla por aprobada. Pendiente publicar F18 y que Thiago conecte la búsqueda; siguientes solicitudes F19/F20. F21 espera el documento PORTADAS.md que Thiago debe incorporar.

**Respuesta frontend (Thiago, 25 nov):** el contrato de F21 ya está **dentro de este ROADMAP** (sección «F21 · Portadas de página», al final). El archivo `PORTADAS.md` no se subía por una regla local de git y se eliminó para no duplicar. A partir de ahora toda solicitud nueva del frontend se anota solo aquí. Siguiente prueba del frontend: subida real a Storage (galería, producto, logo, portada del blog, foto de alimento); después se conecta F18 cuando esté publicado en Azure (hoy responde 404).

## F21 · Portadas de página (contrato para backend) · 25 nov 2026

**Estado actualizado, 27 nov 2026:** backend implementado y migración `20261127180413_PortadasPagina` aplicada en Supabase. Frontend preparado por Thiago; pendiente publicar la API y comprobar integración con sesión real. Contrato original debajo; notas de implementación y seguridad en [MARCAS-Y-PORTADAS.md](MARCAS-Y-PORTADAS.md#f21--portadas-de-página--27-nov-2026).

### Qué se quiere

El encabezado negro de las páginas públicas puede llevar una **foto de fondo** con un velo oscuro para que el texto siga legible (como la portada de Inicio). El Administrador, desde **Panel → Portadas** (`/admin/portadas`), elige para cada página:

- si muestra portada o se queda en negro,
- la imagen (subir archivo o reutilizar la de otra página),
- el punto de enfoque de la foto (qué parte se ve al recortarla),
- la intensidad del velo: `suave`, `normal` o `fuerte`.

Las imágenes van a **Supabase Storage** (bucket público nuevo `pcp-portadas`) y la **configuración y la URL** se guardan en la base de datos, igual que marcas y portadas del blog (F16/F17). No se guardan binarios en tablas.

### Páginas (clave fija)

| `pagina` | Ruta | Nota |
| --- | --- | --- |
| `inicio` | `/` | Hoy tiene una foto fija en el código (`/img/hero-tirador.webp`). |
| `nosotros` | `/nosotros` | |
| `reservar` | `/reservar` | |
| `catalogo` | `/catalogo` | |
| `tienda` | `/tienda` | |
| `eventos` | `/eventos` | Lista. El detalle de cada evento usa su propia imagen. |
| `alimentos` | `/alimentos` | |
| `membresias` | `/membresias` | |
| `contacto` | `/contacto` | |

Blog y Galería no aplican (su encabezado es claro en tableta/escritorio). Rechazar con 404 cualquier otra clave. Si el cliente pide más páginas, se agregan a esta lista en ambos lados.

### Rutas propuestas

| Método y ruta | Acceso | Resultado |
| --- | --- | --- |
| GET `/api/portadas` | Anónimo | Páginas **ya configuradas**: `[{ pagina, activa, imagenUrl, posicion, velo }]`. Si `activa=false`, `imagenUrl` puede ir `null`. Sin versión ni auditoría. Lista vacía válida. |
| GET `/api/administracion/portadas` | Administrador activo | Una fila por página configurada: `{ pagina, activa, imagenUrl, posicion, velo, version, actualizadoEnUtc }`. (El frontend completa las que falten.) |
| PUT `/api/administracion/portadas/{pagina}` | Administrador activo | Crea o reemplaza la configuración de la página. Cuerpo abajo. |
| POST `/api/administracion/portadas/{pagina}/imagen` | Administrador activo | Sube la imagen (multipart). Respuesta `{ imagenUrl, version }`. |

Recepción y Cliente: 403. Sin sesión: 401. Respuestas con `Cache-Control: no-store` (o un caché corto en la pública).

#### PUT · cuerpo

```json
{
  "activa": true,
  "imagenUrl": "https://PROYECTO.supabase.co/storage/v1/object/public/pcp-portadas/portadas/inicio/OPERACION.webp",
  "posicion": "50% 30%",
  "velo": "normal",
  "version": "UUID leído (null si la página aún no tiene fila)"
}
```

- `activa` obligatorio. Si `activa=true`, `imagenUrl` es obligatoria.
- `imagenUrl`: `null`, una URL **del bucket `pcp-portadas` de este proyecto** (permite reutilizar la imagen de otra página) o una ruta del sitio que empiece con `/img/` (fotos incluidas en el frontend, p. ej. la de Inicio). Rechazar cualquier otra URL (400).
- `posicion`: `"X% Y%"` con X e Y enteros de 0 a 100 (regex `^(100|[1-9]?\d)% (100|[1-9]?\d)%$`). Predeterminado `"50% 50%"`.
- `velo`: `suave` | `normal` | `fuerte`. Predeterminado `normal`.
- `version`: obligatoria si la fila existe; 409 si no coincide (el frontend recarga y no sobrescribe). Para la primera vez se acepta `null`.
- Devuelve la fila completa con la nueva `version`.

#### POST imagen · formulario

Igual que F16 (portada del blog) y F17 (logos): `multipart/form-data` con `archivo` e `idOperacion` (UUID estable para reintentos del mismo archivo). JPG/PNG/WebP hasta **8 MB** (fotos anchas de encabezado). Valida firma/MIME/tamaño, genera la ruta (sin usar el nombre del archivo), sube a `pcp-portadas/portadas/{pagina}/{idOperacion}.{ext}`, asigna `imagenUrl` a la fila (creándola si no existe, con `activa=true`, `posicion="50% 50%"`, `velo="normal"`) y devuelve `{ imagenUrl, version }`. No cambia `activa` si la fila ya existía. Fallo del proveedor: conserva la imagen anterior (502/504). 503 si Storage no está configurado.

### Persistencia sugerida

Implementado: tabla `PortadasPagina` con UUID interno para la auditoría existente y `Pagina` única (texto, lista fija), `Activa`, `ImagenUrl`, `Posicion`, `Velo`, `Version` y `ActualizadoEnUtc`. Indicador interno `Configurada` oculta reservas de primera carga hasta completar la asociación; no se expone por API. Tabla `CargasPortadaPagina` conserva idempotencia, creador, huella, ruta y versión. RLS habilitado y acceso directo revocado a `anon`/`authenticated` (todo por la API). Bucket público `pcp-portadas`: insertar solo en la ruta reservada por un Administrador activo con versión vigente, sin sobrescritura ni borrado directo. Migración aditiva, **sin datos iniciales**.

### Comportamiento acordado en el frontend

- **Página sin fila** en `GET /api/portadas` → usa la portada fija del código (hoy solo Inicio) o fondo negro.
- **Fila con `activa=true` e `imagenUrl`** → muestra esa foto con su `posicion` y `velo`.
- **Fila con `activa=false`** → fondo negro (permite quitar incluso la foto fija de Inicio).
- Si `/api/portadas` responde 404/405 (backend sin F21), el sitio sigue con la foto fija y el panel entra en **modo vista previa** (prueba local sin guardar, botón «Guardar (pendiente de backend)»).

Archivos frontend: `src/features/portadas/api.ts` (contrato y `usePortada`), `src/components/ui/PageHero.tsx` (lee la portada según la ruta), `src/pages/admin/AdminPortadasPage.tsx` (panel).

### Cómo probar cuando esté publicado

1. Panel → Portadas → Nosotros: subir una foto, mover el enfoque, velo «fuerte», guardar. `/nosotros` debe verse con foto.
2. Tienda: «usar la imagen de Nosotros», guardar. `/tienda` usa la misma URL (sin subir de nuevo).
3. Inicio: apagar «Mostrar portada» y guardar → `/` queda en negro; volver a encender.
4. Dos pestañas guardando la misma página → la segunda recibe 409 y recarga.
5. Recepción no ve el módulo (403 en la API).

## F24 · Tienda por categorías y marcas (contrato para backend) · 27 nov 2026

**Backend implementado el 27 nov**, migración `20261127172920_CategoriasTiendaYMarcas` aplicada en Supabase. Sin cambios de frontend. Pendiente publicar API y comprobar la integración. [Guía de implementación y compatibilidad](TIENDA-CATEGORIAS.md); ver el cierre al final para verificaciones y límites.

**Prioridad 1 para Kevin.** Pedido expreso del cliente: la tienda vende rifles, municiones, cargadores, accesorios, tanques, compresores, repuestos y ropa PCP. El cliente quiere entrar por **botones de categoría → marcas de esa categoría → productos de la marca** (como la tienda de su distribuidor) y **poder crear categorías nuevas él solo** desde el panel. Los rifles se venden en la tienda; `/catalogo` (informativo, «Por cotizar») sigue aparte.

### Por qué no basta el enum `CategoriaProducto`

`CategoriaProducto` (SinClasificar, Alimento, Playera, ReplicaDecorativa, Consumible) controla reglas internas (tallas, carta de alimentos, consumibles de paquetes, catálogo informativo) y es fijo en código. La categoría de tienda es **otra dimensión, editable**: no reemplaza al enum ni cambia sus reglas.

### Datos

- **Tabla nueva `CategoriasTienda`:** `Id`, `Nombre` (≤ 60, obligatorio), `Slug` (≤ 60, único, `^[a-z0-9]+(-[a-z0-9]+)*$`; **reservados: `carrito`, `checkout`, `pedido`, `producto`** porque son rutas del sitio), `Descripcion` (≤ 300, nulo), `ImagenUrl` (≤ 2048, nulo; bucket público nuevo `pcp-tienda`), `Orden` (int), `Activa` (bool), `Version` (UUID de concurrencia), `ActualizadoEnUtc`, auditoría. RLS como el resto (todo por la API). Sin datos iniciales obligatorios; opcional sembrar las 8 del cliente: Rifles, Municiones, Cargadores, Accesorios, Tanques, Compresores, Repuestos, Ropa PCP.
- **Marcas (`MarcaAliada`, F17) — se reutilizan**, no se crea otra tabla: agregar `Slug` (≤ 80, único, mismo formato; la migración lo genera desde `Nombre`) y `VisibleEnCarrusel` (bool; migración = `Activo`). `GET /api/marcas` (carrusel de la portada) devuelve solo `Activo && VisibleEnCarrusel`. Una marca con `Activo=false` no aparece en ningún lado.
- **Producto:** `CategoriaTiendaId` (FK nula) y `MarcaId` (FK nula). Independientes de `Categoria` (enum).
- **Las marcas de una categoría NO se configuran aparte:** salen de los productos. Una marca aparece en «Municiones» si tiene productos activos, vendibles y con precio en esa categoría. (Así la libreta del cliente se vuelve simplemente dar de alta los productos con su categoría y marca.)

### Rutas públicas (anónimas)

| Método y ruta | Resultado |
| --- | --- |
| GET `/api/tienda/categorias` | Activas, ordenadas por `orden` y `nombre`: `[{ id, nombre, slug, descripcion, imagenUrl, orden, cantidadProductos }]`. `cantidadProductos` = productos activos, vendibles y con precio de esa categoría. Lista vacía válida. |
| GET `/api/productos` (existente) | Agregar a cada `ProductoCatalogo`: `categoriaTienda: { id, nombre, slug }` o `null`, y `marca: { id, nombre, slug, logoUrl, orden }` o `null` (marca `null` si está inactiva). Filtros opcionales nuevos: `categoriaTienda={slug}` y `marca={slug}`. |
| GET `/api/productos/{sku}` (existente) | Los mismos dos campos. |

### Rutas de administración (Administrador activo; Recepción y Cliente 403)

| Método y ruta | Resultado |
| --- | --- |
| GET `/api/administracion/tienda/categorias` | Todas (también inactivas): `{ id, nombre, slug, descripcion, imagenUrl, orden, activa, version, cantidadProductos }` (aquí `cantidadProductos` cuenta todos los productos asignados, activos o no). |
| POST `/api/administracion/tienda/categorias` | `{ nombre, slug, descripcion, orden, activa }` → fila completa. 409 si el `slug` existe o es reservado. |
| PUT `/api/administracion/tienda/categorias/{id}` | Mismo cuerpo + `version` → fila con versión nueva. 409 si la versión no coincide (el frontend recarga). |
| POST `/api/administracion/tienda/categorias/{id}/imagen` | `multipart/form-data` con `archivo` e `idOperacion` (igual que F16/F17). JPG/PNG/WebP ≤ 5 MB → `{ imagenUrl, version }`. 503 si Storage no está configurado. |
| DELETE `/api/administracion/tienda/categorias/{id}` | 204. **409** si tiene productos asignados («Mueve sus productos a otra categoría o desactívala»). |
| GET/POST/PUT `/api/administracion/marcas` (existentes) | Agregar `slug` y `visibleEnCarrusel` al cuerpo y a la respuesta. `slug` opcional al crear (se genera del nombre). |
| GET `/api/administracion/productos` (existente) | Agregar `categoriaTiendaId` y `marcaId`. |
| POST/PUT `/api/productos` (existentes) | Aceptar `categoriaTiendaId` y `marcaId` (nulos permitidos; 400 si no existen). El PUT sigue reemplazando todo: el frontend reenvía ambos. |

### Cómo lo usa el frontend (ya construido)

- **Sitio:** `/tienda` muestra botones con foto por categoría (y abajo «Todos los productos» con búsqueda). `/tienda/{categoria}` muestra los logos de las marcas de esa categoría y sus productos. `/tienda/{categoria}/{marca}` muestra solo esa marca. La vista previa del producto lleva la ruta «Tienda › Categoría › Marca».
- **Panel:** Productos → pestaña **«Categorías»** (crear, editar, ordenar, foto, activar, eliminar si está vacía) y en el editor de producto las listas **«Categoría de la tienda»** y **«Marca»**. Contenido → Marcas agrega **«Mostrar en el carrusel de la portada»**.
- **Mientras F24 no exista** (`GET /api/tienda/categorias` → 404): la tienda se ve como hoy (lista única), las ligas de categoría dicen «pendiente» y el panel muestra «pendiente de backend (F24)». Sin datos inventados.

### Cómo probar cuando esté publicado

1. Panel → Productos → Categorías: crear «Municiones» con foto; `/tienda` muestra el botón.
2. Asignar a 3 productos categoría Municiones y marcas JSB/H&N: `/tienda/municiones` muestra los 2 logos; `/tienda/municiones/jsb` solo los de JSB.
3. Marca con «Mostrar en el carrusel» apagado: sale en la tienda pero no en el carrusel de `/`.
4. Eliminar una categoría con productos → 409 legible. Slug `carrito` → 409.
5. Dos pestañas editando la misma categoría → la segunda recibe 409 y recarga.

## Revisión de estado para configurar Mercado Pago · 27 nov 2026

Revisión de código/configuración y consultas remotas, sin crear compras ni modificar datos de negocio. Checkout y webhook existentes requieren AccessToken, WebhookSecret, NotificationUrl y retornos SuccessUrl/FailureUrl/PendingUrl. No se encontró configuración MercadoPago en User Secrets ni variables del proceso local; no se mostraron sus valores. La configuración de Azure no se inspeccionó: pendiente verificarla desde App Service.

Comprobaciones remotas sobre el App Service conocido: GET `/api/productos` → 200; GET `/api/reservas/mostrador/clientes?busqueda=cliente` sin sesión → 404 (F18 todavía no disponible allí); GET `/api/webhooks/mercadopago` → 405 y POST sin firma/data.id → 401, coherente con un webhook publicado protegido por firma. No confirma credenciales, firma válida, pagos ni conciliación. El workflow despliega `main`; el checkout local actual está en `dev`.

Kevin confirmó el frontend de pruebas: **https://pcp-shooting.vercel.app**. Tiene correo/contraseña de la cuenta de Mercado Pago, pero el formulario de acceso rechaza el correo; todavía no se ha accedido ni comprobado si existe aplicación Developers. Pendiente resolver acceso, obtener credenciales de prueba y configurar secretos/URLs. No registrar contraseña, AccessToken o WebhookSecret en el repositorio. F24 conserva su prioridad y puede desarrollarse sin credenciales de Mercado Pago. No se ejecutó la suite de pruebas en esta revisión documental.

## Cierre F24 · Categorías y marcas de tienda · 27 nov 2026

**Terminado en backend; pendiente publicar API.** Categorías de tienda editables con CRUD exclusivo de Administrador, slugs únicos/reservados, versión, orden, visibilidad, conteos público/administrativo y carga de imagen. Producto agrega categoría/marca opcionales y devuelve referencias públicas; filtros por slugs. Marca añade slug único y visibilidad independiente en carrusel. Se mantienen tipos internos, tallas, alimentos, consumibles y reglas de venta/pago existentes. Sin categorías ni productos de ejemplo; no se asignan asociaciones ficticias.

Migraciones **`20261127172920_CategoriasTiendaYMarcas`** y **`20261127173922_CompatibilidadMarcasF24`** aplicadas en Supabase. Backfill con nombres/estados actuales de marcas y sufijo UUID, versiones renovadas; productos previos conservados sin asignaciones. Defaults adicionales permiten altas de marcas desde la API anterior durante el despliegue. Bucket público **`pcp-tienda`** (5 MiB, JPG/PNG/WebP), RLS y función/política de inserción limitada a cargas reservadas por Administrador activo con versión vigente; provisión real verificada. Se conservan los archivos públicos al eliminar categoría vacía; eliminar categoría con productos asignados, incluso ocultos, devuelve 409.

Verificación final: **418 pruebas locales aprobadas, cero fallidas y 60 PostgreSQL omitidas** en la suite general; **siete comprobaciones PostgreSQL aprobadas por separado y secuencialmente**: migración/F24 completo, función Storage aislada, provisión de tienda y galería, compatibilidad con alta de marcas de API anterior, regresión de logos/blog y carta de alimentos. Siete pruebas HTTP nuevas de F24 y una selección de bucket añadidas a la suite local. Modelo sin cambios pendientes, `git diff --check` limpio y revisión sin hallazgos materiales. Concurrencia omitida por indicación de Kevin.

**Frontend sin cambios.** Thiago tiene el [contrato y notas de compatibilidad](TIENDA-CATEGORIAS.md) para publicar/probar categorías, asignación de productos, filtros, carrusel e imágenes con sesión real. No se desplegó a Azure, no se hicieron compras ni se cargaron archivos reales de usuario. Próximos pendientes definidos al cerrar este bloque: F19/F20, F21 y F22/F23; R05 sigue a la espera de resolver el correo correcto y configurar sus credenciales API.

## Cierre F19 · Disponibilidad de mostrador · 27 nov 2026

**Terminado en backend.** GET `/api/reservas/mostrador/disponibilidad` exige Administrador/Recepción activos y devuelve el DTO existente sin datos de ocupantes. Comparte cálculo/instantánea de disponibilidad pública y elimina únicamente el mínimo de anticipación web: inicio estrictamente futuro y máximo configurado inclusivo. Conserva bloqueo global/por línea, inactivas, apartados y ocupación de reservas pagadas/pendientes/con conciliación incompleta. Consulta de solo lectura, sin caché ni cambios de inventario.

La creación de mostrador ahora valida mediante esa variante, corrigiendo la reimposición del mínimo web que impedía crear un turno inmediato aunque el mostrador estuviera autorizado. Mantiene idempotencia, transacción y revalidación de disponibilidad/cliente. La API pública y su ventana no cambian ni aceptan una bandera para obtener permisos de mostrador.

Sin migración ni frontend modificado. Verificación: **426 pruebas locales aprobadas, cero fallidas y 61 PostgreSQL omitidas**; dos comprobaciones PostgreSQL aprobadas por separado (consulta/creación de mostrador en el mínimo con transacciones reales y regresión pública de bloqueos/margen). Ocho pruebas HTTP del módulo incluidas en la suite: permisos, mapa real, privacidad de consulta pública, límites, creación/reintentos y protección por pagos/conciliación. Modelo sin cambios pendientes, revisión sin hallazgos y `git diff --check` limpio. Concurrencia omitida por indicación de Kevin.

Pendiente publicar API e integrar/probar el selector de mostrador por Thiago, según [FRONTEND-CONTRATOS.md](FRONTEND-CONTRATOS.md#f19--disponibilidad-para-mostrador--27-nov-2026) y [DISPONIBILIDAD.md](DISPONIBILIDAD.md#f19--consulta-de-mostrador-para-personal). Sigue **F20**, lectura de plantillas de WhatsApp para Recepción. R06/llegadas y demás OQ conservan su estado.

## Cierre F20 · Plantillas WhatsApp para Recepción · 27 nov 2026

**Terminado en backend.** GET `/api/avisos/whatsapp` exige Recepción/Administrador activos y devuelve únicamente `waOrderReady`/`waReminder`, incluso si están vacíos. Proyección específica, sin correo remitente, versión, fechas o valores ficticios. Solo lectura y sin caché. GET/PUT `/api/administracion/avisos` siguen exclusivos de Administrador; Recepción no puede leer configuración completa ni escribirla. No se envían mensajes, no se sustituyen marcadores y R07 no cambia.

Sin migración ni frontend modificado. Verificación: **432 pruebas locales aprobadas, cero fallidas y 61 PostgreSQL omitidas** en la suite general; una comprobación PostgreSQL aprobada por separado para configuración/versión/auditoría y nueva proyección limitada. Seis casos HTTP nuevos incluidos en la suite cubren roles, campos exactos, plantillas actuales/vacías, caché y permisos de escritura. Se usa reloj fijo en la prueba PostgreSQL anterior para evitar diferencias entre precisión de DateTime y microsegundos de PostgreSQL. Modelo sin cambios pendientes y `git diff --check` limpio; concurrencia omitida por indicación de Kevin.

Thiago debe usar la nueva ruta para los textos de WhatsApp en Pedidos y conservar la administrativa para el editor. [Contrato](AVISOS.md#f20--lectura-operativa-de-whatsapp--27-nov-2026). Pendiente publicar API y verificar el flujo integrado con Recepción real. Siguiente bloque definido: **F21**, portadas de página, según el contrato incorporado en este roadmap.

## Cierre F21 · Portadas de página · 27 nov 2026

**Terminado en backend.** Cuatro rutas del contrato implementadas: consultas pública/administrativa, PUT por página y carga multipart. Nueve páginas fijas, activación, URL del bucket propio o `/img/`, enfoque porcentual, velo y versión. Público solo recibe configuración visible sin versión/auditoría; una fila desactivada permite quitar el respaldo fijo. Primera carga fallida no publica configuración incompleta. Carga sobre una portada existente conserva su estado activo/inactivo y metadatos. Rutas, permisos y campos del frontend conservados; no se modificó frontend.

Migración **`20261127180413_PortadasPagina`** aplicada en Supabase: tablas de configuración/cargas con UUID internos para auditoría y página única, sin datos iniciales, RLS/permisos directos revocados y bucket público **`pcp-portadas`** de **8 MiB**. Función y política de inserción limitadas a ruta reservada por su Administrador activo con versión vigente; sin sobrescritura/borrado directo. Objetos públicos previos se conservan. Desactivar no revoca URLs conocidas.

Verificación: **446 pruebas locales aprobadas, cero fallidas y 64 PostgreSQL omitidas** en la suite general; **cuatro comprobaciones PostgreSQL aprobadas por separado**: migración/carga/estado/auditoría, función de permisos aislada, provisión real del bucket/política y regresión de cargas de logos/blog. Doce casos HTTP nuevos de F21 y dos comprobaciones del transporte compartido (bucket y recuperación de duplicado mayor de 5 MiB). La revisión detectó y se corrigió el límite antiguo de lectura del archivo duplicado: ahora verifica longitud esperada y SHA-256, sin ampliar límites de otros módulos. Modelo sin cambios pendientes y `git diff --check` limpio. Concurrencia omitida por indicación de Kevin.

Pendiente **publicar API en Azure**, recargar frontend y comprobar con Administrador real los cinco recorridos del contrato F21. Guía de implementación en [MARCAS-Y-PORTADAS.md](MARCAS-Y-PORTADAS.md#f21--portadas-de-página--27-nov-2026). No se hicieron subidas reales de usuario ni despliegue desde esta sesión. Siguen F22/F23; R05 mantiene su dependencia de credenciales API de Mercado Pago.

## Cierre F22 · Eliminar productos sin historial · 27 nov 2026

Implementado DELETE `/api/productos/{id}` con los permisos existentes de edición: Administrador activo en todas las categorías y Recepción activa solo en alimentos. Devuelve 409 ante cualquier partida de pedido, movimiento de inventario, composición de paquete, consumo de reserva, imagen compartida o carga pendiente. No elimina relaciones de negocio en cascada. Comprueba también imágenes antiguas y referencias en Markdown/JSON de contenido, paquetes y reservas.

El producto, sus registros de carga, la auditoría y la lista de limpieza se confirman atómicamente antes de borrar archivos mediante la API de Storage. Cada archivo conserva su progreso; un fallo 502/504 permite repetir el mismo DELETE/id sin recrear la ficha. Un id desconocido devuelve 404; una eliminación ya completada devuelve 204 al reintentar. Las URL externas no autorizan eliminar archivos ajenos y las rutas de Storage sin propiedad verificable se bloquean. [Contrato completo](ELIMINAR-PRODUCTOS.md).

Migración **`20261128014109_EliminacionSeguraProductos` aplicada en Supabase**: tablas privadas con RLS, permisos de limpieza limitados por perfil/categoría/ruta pendiente y protección de referencias a imágenes eliminadas. Verificación: **463 pruebas locales aprobadas, cero fallidas**; **dos pruebas PostgreSQL aprobadas por separado** (migración/transacciones/auditoría/reintentos/protección de referencias y permisos aislados; provisión real de tablas/políticas/funciones). Storage simulado en las pruebas de borrado. Revisión sin hallazgos importantes pendientes, modelo sin cambios pendientes y `git diff --check` limpio. Concurrencia omitida por indicación de Kevin.

**Frontend sin cambios.** Falta publicar API en Azure y comprobar un borrado de un producto desechable con sesión real, incluyendo los permisos de Recepción y el manejo de limpieza pendiente. No se borraron productos ni archivos reales del cliente. Siguiente bloque definido: **F23, galería de imágenes por producto**; R05 sigue pendiente de credenciales API de Mercado Pago.

## Cierre F23 · Galería por producto · 27 nov 2026

Implementado `imagenes: [{ id, url, orden }]` en catálogo, ficha por SKU y listado administrativo. Hasta **8 fotos**, incluyendo reservas pendientes de agregar. POST de imagen acepta `agregar=true` para sumar al final; omitido/false conserva la operación de reemplazar principal y mantiene las secundarias. Reintentos exigen la modalidad original y no duplican ni restauran fotos retiradas. PUT de orden exige todos los ids actuales una sola vez y actualiza también `imagenUrl`. DELETE retira solo secundarias; para quitar la principal hay que elegir otra primero y no se permite vaciar la galería desde la edición general. Permisos de Administrador/Recepción en alimentos sin ampliaciones. [Contrato](PRODUCTOS-GALERIA.md).

Se conservan los archivos y el historial al retirar una foto; F22 limpia las cargas propias al eliminar el producto completo. F22 comprueba también fotos secundarias de otros productos y borra explícitamente las asociaciones propias, sin cascadas de negocio. Cambios transaccionales con auditoría y tabla privada con RLS.

Migración **`20261128020056_GaleriaImagenesProducto` aplicada en Supabase**: conserva la principal actual, incluidas URL externas, sin publicar versiones históricas automáticamente. Una conciliación diferida mantiene compatibles las escrituras del backend anterior que solo actualiza `imagenUrl` mientras se publica la nueva versión; no pisa una galería ya consistente.

Verificación: **473 pruebas locales aprobadas, cero fallidas y 68 PostgreSQL omitidas** en la suite general; **dos pruebas PostgreSQL de F23 aprobadas por separado** (migración, foto previa, carga, lecturas reales, orden, retirada, compatibilidad y limpieza; provisión real y restricciones RLS). **Dos regresiones PostgreSQL de F22 aprobadas**, incluida su protección de referencias y auditoría; **seis regresiones PostgreSQL de imágenes/productos/logos/blog aprobadas**. Diez comprobaciones PostgreSQL en total, ejecutadas por bloques. Revisión sin hallazgos importantes pendientes, modelo sin cambios pendientes y `git diff --check` sin errores. Concurrencia omitida por indicación de Kevin.

**Frontend sin cambios.** Pendiente publicar API en Azure, conectar el editor por Thiago y probar con sesión real: agregar sin cambiar principal, reemplazar, reordenar y retirar. No se hicieron cargas ni borrados reales de archivos del cliente. No requiere nuevas credenciales ni bucket. R05 mantiene su dependencia de credenciales API de Mercado Pago; los restantes pendientes se conservan en sus filas/OQ.

## Cierre A01 · Base de órdenes de alimentos · 27 nov 2026

Implementado un flujo independiente de los pedidos generales, con alta web propia y mostrador, consulta privada, bandeja de Administrador/Recepción, preparación sin pago previo, registro manual del cobro local completo y entrega. Estados Recibido → EnPreparacion → Listo → Entregado, pago separado, precios/nombres/SKU históricos, fecha UTC, UUID de versión e idempotencia por operación/actor/contenido. Mostrador permite identificar por nombre una visita sin cuenta; la web requiere perfil activo y no puede elegir otra cuenta. Sin reserva obligatoria, cancelaciones ni reembolsos nuevos. [Contrato](ORDENES-ALIMENTOS.md).

Entregar valida todas las existencias antes de registrar salidas, en una transacción SERIALIZABLE con auditoría. El cobro no descuenta inventario. FK e índice único por partida evitan duplicar salidas; reintentos originales no repiten cambios. Una falta de stock devuelve 409 sin entrega parcial ni alterar el pago. No se puede cambiar la categoría del producto con órdenes nuevas sin entregar ni eliminar productos con partidas de este historial.

Migración **`20261128030835_BaseOrdenesAlimentos` aplicada en Supabase**, tablas privadas con RLS y permisos directos revocados. Verificación: **484 pruebas locales aprobadas, cero fallidas**; **dos comprobaciones PostgreSQL de A01 aprobadas** (migración/flujo real/reintentos/privacidad/inventario/auditoría y provisión real de RLS/índice único); **dos regresiones PostgreSQL de F22 aprobadas**. Revisión sin hallazgos importantes, modelo sin cambios pendientes y `git diff --check` sin errores. Concurrencia omitida por indicación de Kevin.

**No habilitado para producción:** `Alimentos:OrdenesHabilitadas=false` por defecto; nuevas escrituras devuelven 503. Crear comprueba stock pero no lo reserva: falta acordar protección durante preparación, faltantes/no recogidos y acceso de barra. El cobro actual es un registro manual de personal autorizado, no validación bancaria ni integración de Mercado Pago. Faltan pago online, frontend por Thiago, coordinación de la transición desde alimentos en `/api/pedidos`, horarios/subcategorías y reportes de estas órdenes (F15 conserva el alcance anterior). **OQ-05 permanece abierta.** No se activó en Azure, no se desplegó la API, no se modificó el frontend ni se generaron cobros/consumos reales.

## F25 · Foto del recuadro lateral (ampliación de F21) · 28 nov 2026

**Estado 30 nov:** implementado en backend y migración `20261130180605_ImagenLateralPortadas` aplicada. [Contrato final y compatibilidad](MARCAS-Y-PORTADAS.md#f25--imagen-lateral-de-la-portada--30-nov-2026). Pendiente publicar API y comprobar con sesión real; frontend sin cambios en este bloque.

**Por qué:** el encabezado de `/tienda` tiene, además de la foto de fondo (F21), un recuadro a la derecha del título para una foto de producto (por ejemplo, las playeras PCP). Hoy no hay dónde guardarla, así que el club no puede cambiarla desde el panel. Mientras no exista, el frontend **oculta el recuadro** (no se muestran marcadores vacíos).

**Propuesta (misma tabla `PortadaPagina`, mismas reglas de F21):**

| Cambio | Detalle |
| --- | --- |
| Campo nuevo | `ImagenLateralUrl` (string?, 2048) en `PortadaPagina`. |
| Respuestas | `imagenLateralUrl` en `PortadaPublica`, `PortadaGestion` (GET público y administrativo). El frontend detecta F25 porque el campo **existe** en la respuesta administrativa (aunque valga `null`). |
| `PUT /api/administracion/portadas/{pagina}` | Acepta `imagenLateralUrl` (null = quitar). Misma validación que `imagenUrl`: bucket `pcp-portadas` o ruta `/img/`. **No exigir** imagen lateral para `activa`; `activa` sigue refiriéndose solo a la foto de fondo. |
| `POST /api/administracion/portadas/{pagina}/imagen-lateral` | multipart `{ archivo, idOperacion }`, 8 MB, JPG/PNG/WebP, solo Administrador, idempotente por `idOperacion` igual que `…/imagen`. Ruta en Storage sugerida `portadas/{pagina}/lateral/{idOperacion}.ext`. Responde `{ imagenLateralUrl, version }` y deja la página `Configurada`. |
| Páginas | Por ahora solo `tienda` usa el recuadro; aceptar cualquier página válida de `PaginasPortada` para no tener que cambiar la API si se agrega otra. |
| Errores | 409 por `version` igual que F21; 404 si la página no es válida. |

**Frontend (listo):** `src/features/portadas/api.ts` (`usePortadaSide`, `uploadPortadaSide`, `imagenLateralUrl` en el PUT), `TiendaPage.tsx` (recuadro solo con foto) y `AdminPortadasPage.tsx` (sección «Imagen del recuadro»: subir, cambiar, quitar; «pendiente (F25)» mientras el campo no exista).

## F28, F29, F30 · Importación masiva del catálogo (WooCommerce) · 29 nov 2026

**Contexto.** El cliente carga su catálogo real desde Excel/CSV en el **formato de exportación de WooCommerce** (≈420 filas: rifles, pistolas, moderadores, adaptadores, munición, cargadores, botellas, miras, bípodes, compresores, fundas; 12 marcas). Pide la estructura **Producto > Tipo > Marca** y que las variaciones (calibre .22/.25/.30, color, diámetro) sean **opciones del mismo producto** (no productos sueltos). Las «marcas» del panel (Contenido → Marcas) que salen en el carrusel son **patrocinadores**; las marcas de los productos son otra cosa, aunque una marca puede ser ambas.

**Frontend listo (Thiago, 29 nov):** Panel → Productos → pestaña **«Importar / Exportar»** (`src/features/admin/importacion/`, `AdminImportarProductos.tsx`): lee el CSV de WooCommerce (UTF-8 o Windows-1252, «,» o «;»), vista previa con qué se crea/actualiza/omite y por qué, equivalencias de categorías y marcas con las existentes, fotos nombradas por SKU (`SKU.jpg`, `SKU_2.jpg`…), publicación según `Published` u opción «Publicar todos», existencias (entrada inicial o ajuste al valor del archivo), reporte descargable y **Exportar** en el mismo formato. Volver a importar no duplica (SKU = llave). Las marcas que crea el importador quedan con `visibleEnCarrusel = false`; Contenido → Marcas ahora separa «Patrocinadores» y «Marcas de productos». Usa las rutas actuales; **no necesita F28–F30 para los productos simples**.

**Marcas (decisión):** se mantiene una sola tabla de marcas (F24). Patrocinador = `visibleEnCarrusel = true`. No se pide cambio de backend; si Kevin prefiere un campo explícito (`esPatrocinador`) se adapta el frontend.

### F29 · Opciones por producto — PRIORIDAD 1

**Estado 30 nov:** implementado en backend; migración `20261130165211_OpcionesProductos` aplicada. Pendiente publicar API e integrar por Thiago según [OPCIONES-PRODUCTO.md](OPCIONES-PRODUCTO.md). Kevin confirmó que el catálogo se refiere a réplicas decorativas totalmente inertes, incluidas sus piezas de munición simulada, y ropa. No se cargó el catálogo del cliente ni se alteraron sus nombres/datos. Se conserva debajo el pedido original de frontend; el contrato final incluye límites, versiones, stock y compatibilidad.

Generalizar las tallas de playera (F09) a **opciones** de cualquier producto de la tienda.

| Cambio | Detalle propuesto |
| --- | --- |
| Producto | `nombreOpcion` (string?, 40: «Calibre», «Color», «Diámetro», «Talla»). Si es null, producto simple. |
| Opciones | Tabla `OpcionesProducto`: `id`, `productoId`, `sku` (único global, el de la variación en WooCommerce), `valor` (60, p. ej. «.22»), `precio` (decimal 12,2; requerido > 0), `orden`, `activa`. |
| Inventario | Existencia **por opción** (como hoy por talla): movimientos con `opcionId`; `GET /api/inventario/{id}/opciones`. |
| Lectura | `GET /api/productos`, `/api/productos/{sku}` y administración incluyen `nombreOpcion` y `opciones: [{ id, sku, valor, precio, existencia, agotado }]`. Precio del producto = el menor de sus opciones («desde $X»). |
| Escritura | `PUT /api/productos/{id}/opciones` con la lista completa (`version`); crear/actualizar por `sku`; quitar solo si no tiene historial (si no, desactivar). |
| Pedidos | `POST /api/pedidos` acepta `{ productoId, opcionId, cantidad }`; el precio se toma de la opción. |
| Tallas | Las playeras pueden migrar a opciones («Talla» S/M/L/XL); mientras tanto `usaTallas`/`tallas` siguen funcionando. |

Frontend: la vista previa del producto ya tiene el selector de talla; se reutiliza para cualquier opción. El importador ya lee `variable` + `variation` (padre por `Parent`, valor por el atributo distinto de «Marca», precio y existencias por variación) y está listo para mandarlas cuando exista la ruta.

### F28 · Subcategorías (Producto > Tipo > Marca)

**Estado 30 nov:** backend implementado, migración `20261130171729_SubcategoriasTienda` aplicada. Pendiente publicar API e integración por Thiago. [Contrato final](SUBCATEGORIAS-TIENDA.md): lista plana con padre, scope de slug, visibilidad/conteos, hojas, compatibilidad del PUT y consultas `categoriaTienda=raiz&subcategoria=tipo`. Las categorías actuales se conservaron como raíces y no se movieron productos.

| Cambio | Detalle propuesto |
| --- | --- |
| Categorías de tienda | `categoriaPadreId` (Guid?) — **un solo nivel** de subcategoría. Slug único dentro del padre. |
| Lectura pública | `GET /api/tienda/categorias` incluye `categoriaPadreId` (o `subcategorias[]`); `cantidadProductos` del padre suma sus hijas. |
| Producto | Se asigna a la hoja (subcategoría si existe, si no la categoría). `categoriaTienda` en el catálogo trae `{ id, nombre, slug, padre: { id, nombre, slug } | null }`. |
| Reglas | No borrar una categoría con hijas; ocultar el padre oculta las hijas. |

Frontend previsto: `/tienda/municion` muestra botones de sus tipos (Pellets, Slugs, Muestrarios) y luego marcas; `/tienda/municion/pellets/{marca}`. El importador ya conserva el «Tipo» del CSV (`Munición > Pellets`) y lo asignará al publicarse F28.

### F30 · Importación masiva (recomendable)

**Estado 30 nov:** backend implementado; migración `20261130175155_ImportacionMasivaProductos` aplicada en Supabase. [Contrato final](IMPORTACION-PRODUCTOS.md). Pendiente publicar API y que Thiago conecte su importador; frontend sin cambios. Aplicación exige `Idempotency-Key` UUID; preview predeterminado sin escrituras; error de fila al aplicar devuelve 422 sin guardar el lote. Existencias por selección y fotos por F23.

`POST /api/administracion/productos/importacion?soloValidar=true|false` (solo Administrador) con las filas ya interpretadas por el frontend: `[{ sku, nombre, descripcion, notasMarkdown, precio, existencia, publicado, categoria, subcategoria, marca, nombreOpcion, opciones: [{ sku, valor, precio, existencia }] }]`. Upsert por SKU, crea categorías/marcas faltantes (marcas con `visibleEnCarrusel=false`), existencias como ajuste al valor indicado con un movimiento por producto, **todo o nada** con `soloValidar=false`, y respuesta por fila `{ fila, sku, resultado: creado|actualizado|error, mensaje }`. Límite sugerido: 2,000 filas por llamada. Las fotos siguen por las rutas de F23.

## Cierre F29 · Opciones por producto · 30 nov 2026

Implementado el contrato genérico para el alcance de decorativos inertes/piezas simuladas y ropa confirmado por Kevin. GET/PUT de opciones con versión y hasta 100 entradas; UUID estable por SKU, valor, precio decimal(12,2), orden y estado. SKU único compartido entre padres y opciones, con registro privado transaccional en base de datos; una opción con historial no se borra, se desactiva. DTO público/administrativo y ficha incluyen nombre, versión y opciones con precio/stock; público solo activas, precio mínimo activo y saldos por selección. [Contrato final](OPCIONES-PRODUCTO.md).

Pedidos y movimientos aceptan `opcionId` con validación de pertenencia. El detalle conserva SKU/valor/nombre/precio históricos. Pago revalida el saldo de esa opción y descuenta una vez; títulos de checkout, historial y reportes distinguen la variante. Desactivar bloquea compras nuevas, pero conserva las condiciones de los pedidos pendientes existentes, igual que ocultar el producto en el flujo anterior. Las tallas clásicas siguen funcionando. La conversión exige todos los saldos previos en cero y ningún pedido pendiente; no se reparte stock ni se crean opciones automáticamente. F22 puede eliminar las opciones de un producto sin historial y libera sus SKU de forma atómica.

Migración **`20261130165211_OpcionesProductos` aplicada en Supabase**, con RLS/acceso directo revocado, versión predeterminada para compatibilidad, referencias compuestas producto+opción y namespace de SKU protegido por clave única compartida. No se cargó el catálogo real ni se crearon pedidos/pagos reales.

Verificación: **493 pruebas locales aprobadas, cero fallidas y 72 PostgreSQL omitidas** en la suite general. **Dos comprobaciones PostgreSQL de F29 aprobadas por separado**: migración, lecturas/filtros, inventario y pago idempotente, snapshots, búsqueda/título en reporte, FK de pertenencia, SKU global, auditoría y borrado F22 con liberación de SKU; provisión real privada y consistencia del registro compartido. **Una regresión PostgreSQL de tallas aprobada.** Revisión sin hallazgos importantes pendientes, modelo sin cambios pendientes y `git diff --check` sin errores. Concurrencia omitida por indicación de Kevin.

**Frontend sin cambios.** Falta publicar la API y que Thiago conecte configuración, selector/carrito producto+opción e importador con movimientos por variante. F28 (subcategorías), F30 (importación masiva), F25/F26/F27 y demás pendientes conservan su estado. No se activó A01 ni se modificaron sus reglas; Mercado Pago continúa a la espera de credenciales/pruebas reales.

## Cierre F28 · Subcategorías de tienda · 30 nov 2026

Implementada la relación opcional `categoriaPadreId` con un único nivel de tipos. Slugs únicos entre raíces y dentro de cada padre, sin ciclos/nietas/autorreferencias; no se borra un padre con hijas. Los productos solo se asignan a hojas y no se añaden hijas a una raíz con productos directos. Las categorías actuales siguen siendo raíces, con sus IDs/slugs/imágenes y asignaciones; no se movieron productos ni se crearon tipos automáticamente. PUT sin campo de padre conserva la relación anterior; null explícito permite promover a raíz si cumple las reglas. [Contrato final](SUBCATEGORIAS-TIENDA.md).

Consulta pública plana con padre, conteos por familia y visibilidad heredada; administración conserva estado propio y añade visibilidad efectiva. Catálogo/ficha incluyen el padre de la categoría final; filtros `categoriaTienda=raiz` y `subcategoria=tipo`, este último siempre con raíz para evitar mezclar tipos de igual slug. El filtro administrativo conserva ramas ocultas. Se mantiene F24: ocultar una categoría afecta la taxonomía y sus filtros/referencias, no desactiva artículos publicados individualmente.

Migración **`20261130171729_SubcategoriasTienda` aplicada en Supabase**: FK Restrict, índices únicos por ámbito y protección estructural en base de datos para jerarquía/hojas. Un control privado serializa esos cambios sin depender de un snapshot obsoleto; no requiere nuevos secretos ni bucket. Guardar/eliminar conserva transacciones, auditoría y versiones.

Verificación: **496 pruebas locales aprobadas, cero fallidas y 74 PostgreSQL omitidas** en la suite general; **dos comprobaciones PostgreSQL de F28 aprobadas por separado** (migración, conservación, lecturas/conteos/filtros, restricciones SQL y auditoría; provisión real de índices y control privado). **Cuatro regresiones PostgreSQL F24 aprobadas**, incluida carga de imágenes, permisos y compatibilidad. La prueba que reconstruye la tabla F24 aplica después F28 para usar el modelo actual. Revisión sin hallazgos importantes, modelo sin cambios pendientes y `git diff --check` sin errores. Concurrencia omitida por indicación de Kevin.

**Frontend sin cambios.** Pendiente publicar API y conectar padre/tipo en editor, navegación e importador por Thiago. Resolver tipos por padre+slug; no por slug global. F30 sigue pendiente para el lote transaccional; F25/F26/F27 y las dependencias de Mercado Pago/OQ conservan su estado. No se activó A01 ni se hicieron operaciones comerciales reales.

## Cierre F30 · Importación masiva transaccional · 30 nov 2026

Implementado `POST /api/administracion/productos/importacion?soloValidar=true|false`, solo Administrador activo. JSON ya interpretado por el frontend, hasta 2,000 entradas contando opciones. Preview predeterminado sin escrituras; validación por fila y 422 al intentar aplicar un lote inválido. Upsert por SKU con nombre, descripción/Markdown, precio, publicación, categoría raíz/tipo, marca y opciones completas. Creación de taxonomía faltante, marcas fuera del carrusel, productos nuevos como borrador salvo publicación explícita. [Contrato final](IMPORTACION-PRODUCTOS.md).

Aplicación en una única transacción Serializable: respeta hojas y SKU globales de F28/F29, conserva imágenes/especificaciones e historial, y ajusta al saldo objetivo con un movimiento por producto/opción solo cuando hay diferencia. Conversiones a opciones exigen saldos previos en cero y ningún pedido pendiente; opciones históricas se desactivan, no se eliminan. La clave UUID `Idempotency-Key` registra actor, hash y resultado: un reintento devuelve el recibo sin repetir movimientos ni revertir ventas posteriores. Auditoría y recibo forman parte de la misma confirmación. Fotos permanecen por F23.

Migración **`20261130175155_ImportacionMasivaProductos` aplicada en Supabase**, con tabla de recibos privada, RLS y acceso directo revocado a anon/authenticated. Sin nuevos secretos/buckets, ni importaciones comerciales reales. Modelo sin cambios pendientes.

Verificación: **510 pruebas locales aprobadas, cero fallidas y 76 PostgreSQL omitidas** en la suite general. **Dos pruebas PostgreSQL de F30 aprobadas por separado**: migración y provisión real privada; preview, lote con opciones/jerarquía y conservación de imagen, saldos y replay idempotente, auditoría, y reversión completa provocando un fallo al guardar el inventario tras guardar fases previas. Las operaciones de esa prueba usan un esquema aislado, no productos reales. Revisión sin hallazgos importantes y `git diff --check` correcto. Concurrencia omitida por indicación de Kevin.

**Pendiente publicar API y conectar el importador por Thiago. Frontend sin cambios.** Sustituir las llamadas individuales por preview y aplicación del mismo JSON, con clave estable durante reintentos; después subir fotos por F23. F28/F29 ya implementados en backend. F25/F26/F27 y demás dependencias de Mercado Pago/OQ conservan su estado; A01 sigue desactivado.

**Flujo de fotografías documentado:** [pantalla, fotos por SKU y endpoints](IMPORTACION-PRODUCTOS.md#flujo-de-la-pantalla-y-fotografías-por-sku). CSV y archivos separados; validar/aplicar datos F30 y después cargar cada foto por F23 usando el ID devuelto para su SKU. Un fallo de imagen no revierte el lote de datos; reintentar la carga con su misma clave. Galería por producto padre, conservación de fotos existentes e integración pendiente por Thiago aclaradas; no se modificó frontend ni backend en esta actualización documental.

## Cierre F25 · Foto lateral de portadas · 30 nov 2026

Implementado `imagenLateralUrl` en lectura pública/administrativa y PUT, incluyendo null en la respuesta para detectar soporte. PUT sin el campo conserva la foto actual; null/blanco la quita. `POST /api/administracion/portadas/{pagina}/imagen-lateral` recibe archivo + idOperacion, exige Administrador activo y admite JPG/PNG/WebP de hasta 8 MiB. Responde imagenLateralUrl + versión. Admite todas las páginas válidas de F21. Fondo, enfoque, velo y estado activo se conservan; la imagen lateral puede configurarse sin fondo activo. [Contrato final](MARCAS-Y-PORTADAS.md#f25--imagen-lateral-de-la-portada--30-nov-2026).

Carga reservada y auditada en el mismo bucket `pcp-portadas`, subdirectorio lateral; reutiliza autorización de Storage por ruta, actor y versión. Reintento no duplica cargas ni restaura fotos retiradas/reemplazadas; una clave no puede intercambiarse entre fondo y lateral. Se maneja una reserva inicial de fondo fallida sin publicar una portada activa sin fondo. Quitar desvincula sin borrar objetos/historial. Migración **`20261130180605_ImagenLateralPortadas` aplicada en Supabase**, conserva datos anteriores y asigna false a EsLateral para reservas antiguas. Sin nuevos secretos ni bucket, sin archivos reales subidos o borrados.

Verificación: **519 pruebas locales aprobadas, cero fallidas y 78 PostgreSQL omitidas** en la suite general. **Dos pruebas PostgreSQL F25 aprobadas** (migración con conservación, cargas/reintentos, separación de destinos, retirada/versiones/auditoría y provisión real privada), más **tres regresiones PostgreSQL F21 aprobadas** (migración, gestión/carga y autorización de Storage). La reconstrucción de esquema antiguo F21 aplica ahora F25 antes de usar el modelo actual. Storage simulado en pruebas de carga; no sustituye comprobación con JWT real. Modelo sin cambios pendientes, revisión sin hallazgos importantes y diff sin errores. Concurrencia omitida por indicación de Kevin.

**Pendiente publicar API y comprobar carga/cambio/retirada desde el panel con sesión real. Frontend sin modificaciones.** Thiago ya tiene el campo y ruta preparados; recargar datos/versión tras la carga y ante 409. F26 y F27 siguen pendientes; A01 conserva su estado desactivado y Mercado Pago/OQ no cambian.

## Cierre F26 · Consulta de habilitación de alimentos · 1 dic 2026

Retomado tras la pausa de aclaraciones con Kevin. Implementado GET público `/api/ordenes-alimentos/estado` → 200 `{ "habilitadas": false|true }`, usando `IOptions<OrdenesAlimentosOptions>` igual que las escrituras. Sin sesión requerida, sin metadatos privados ni acceso a pedidos, perfiles, inventario o auditoría; respuesta no-store. No es healthcheck ni confirmación de stock/horario/pago. [Contrato para Thiago](ORDENES-ALIMENTOS.md#f26--consulta-pública-de-habilitación--1-dic-2026).

No activa A01, no cambia configuración de Azure/User Secrets, roles ni permisos de las operaciones existentes. Sin migración ni nuevos secretos. Apartados, no recogidos y rol Barra siguen como desarrollo pendiente; faltantes de órdenes aceptadas/pagadas continúan esperando respuesta. F27 conserva su estado pendiente.

Verificación: **525 pruebas locales aprobadas, cero fallidas y 78 PostgreSQL omitidas** en la suite general, excluyendo concurrencia como pidió Kevin. Seis casos F26 comprueban ambos valores, acceso anónimo y con roles, único campo de respuesta, no-store y ausencia de órdenes/movimientos/auditoría nuevos. Las comprobaciones específicas de F26 más las regresiones HTTP de A01 sumaron 17 aprobadas; luego la suite general confirmó también el acceso sin encabezado Bearer. Diff sin errores. No se ejecutaron pruebas PostgreSQL adicionales: este endpoint no usa persistencia.

**Pendiente publicar API y que Thiago reemplace el POST inválido por este GET. Frontend sin modificaciones.** Diferenciar un error de consulta de `habilitadas:false`; conservar las validaciones de escritura aunque una lectura previa devuelva true.

## Cierre F27 · Reporte de órdenes de alimentos · 1 dic 2026

Implementada nueva fuente GET `/api/reportes/ordenes-alimentos`, solo Administrador activo. La alternativa de categoría propia permite conservar `/api/reportes/alimentos` F15 y su contrato de pedidos generales sin mezclar estados de cocina o inventar usuarios para visitas sin cuenta. Cada fila A01 es una partida con SKU/nombre/precio histórico, folio ALI, origen mostrador, cliente nullable, estado, pago/método y fechas. Métricas confirmadas/entregadas/pendientes de todo el conjunto filtrado, sumando partidas una vez (no repetir el total de una orden mixta). Entregado se superpone con confirmado; no constituye ingreso adicional. [Contrato final para Thiago](REPORTES-ALIMENTOS.md).

Filtros usuarioId (cliente registrado), productoId, esMostrador, estado, pagada, metodoCobro y fecha Creacion/Cobro/Entrega, desde inclusive/hasta exclusivo. Orden estable y paginación; CSV completo con límite 10,000 sin truncar y protección de fórmulas compartida. Cobro/Entrega excluyen órdenes sin la fecha correspondiente. Consulta disponible con A01 apagado; no registra cambios ni genera ventas/pagos/movimientos.

Verificación: **540 pruebas locales aprobadas, cero fallidas y 79 PostgreSQL omitidas** en la suite general. **Una prueba PostgreSQL F27 aprobada por separado**: traducción real de consultas, órdenes con varias partidas, sumas globales frente a página/producto, filtros de cliente/método/estado/fechas y sus límites, snapshots, mostrador sin cuenta, CSV y ausencia de cambios de auditoría/inventario. **Una regresión PostgreSQL F15 aprobada** y sus siete casos HTTP se conservan; nuevo bloque HTTP F27 añade 15 casos (permisos, filtros y reporte). Revisión sin hallazgos importantes; filtro documentado como `usuarioId`, no `clienteId`. Modelo sin cambios pendientes y diff sin errores. Concurrencia omitida por indicación de Kevin.

**Sin migración, cambios en Azure, nuevas claves ni frontend modificado. Pendiente publicar API e integrar la fuente por Thiago.** Apartados, no recogidos/merma/reintegración y rol Barra continúan por implementar; sus métricas se incorporarán al existir esas operaciones. Faltantes de órdenes aceptadas/pagadas aún pendientes del cliente. A01 sigue desactivado.

## Cierre A02 · Apartados de inventario de alimentos · 1 dic 2026

Implementado el primer bloque operativo aprobado por Kevin: al aceptar una orden web/mostrador se apartan todas las cantidades dentro de la transacción Serializable. La disponibilidad descuenta apartados existentes; repetir creación conserva la orden sin apartar dos veces. Preparar, Listo y cobro mantienen el apartado; entregar comprueba el saldo incluyendo el propio, libera sus cantidades y registra la salida física una sola vez junto con estado, versión, operación y auditoría. Se respetan las unidades de otras órdenes. [Contrato A02 y ejemplos de saldos](ORDENES-ALIMENTOS.md#a02--apartados-de-inventario--1-dic-2026).

Se protegen además ajustes manuales, creación y confirmación de pagos de pedidos generales frente al consumo de unidades apartadas. La carta/listado/detalle público de alimentos muestran disponibilidad, sin nuevo nombre de campo; inventario/listado/reporte conserva Existencia física y añade Apartada/Disponible (CSV al final). CantidadApartada se incluye en cada partida de la orden. Inventario por ID, alertas y filtros de mínimos conservan significado físico; los apartados no crean movimientos ni ventas.

Migración **`20261201154233_ApartadosInventarioAlimentos` aplicada en Supabase**: cantidad por partida con default cero, restricción 0..Cantidad e índice por producto con apartados positivos. No reparte inventario de órdenes anteriores ni crea movimientos; al avanzar estado/cobrar/entregar esas órdenes intentan obtener su apartado y responden 409 si no alcanza. Tablas privadas/RLS de A01 conservadas, sin nuevas claves/bucket. Antes de habilitar, revisar órdenes anteriores y publicar todos los escritores nuevos.

Verificación: **543 pruebas locales aprobadas, cero fallidas y 80 PostgreSQL omitidas** en la suite general. **Una prueba PostgreSQL A02 aprobada por separado**: migración conservando orden antigua con cantidad cero, múltiples apartados, entrega con stock propio, reintentos sin duplicar, protección de otra orden/ajustes, carta e inventario, salidas y auditoría. **Dos regresiones PostgreSQL A01 aprobadas** (migración/flujo/privacidad y provisión). Nuevos casos HTTP comprueban segunda orden rechazada, carta/disponibilidad, stock físico intacto, bloqueo del pago general anterior, y adquisición del apartado por orden antigua tras reposición. La regresión de entrega comprueba cantidades antes/después y replay de creación ya entregada. Modelo sincronizado, revisión sin hallazgos importantes y diff sin errores; concurrencia omitida por indicación de Kevin. Pruebas en esquemas aislados, sin órdenes/pagos reales.

**Módulo continúa desactivado; frontend sin modificaciones, API por publicar.** Siguiente: no recogidos por partida/cantidad (merma o liberar a disponibles), después rol Barra limitado; faltantes siguen pendientes de respuesta. No se incorporaron vencimientos, cancelaciones, liberaciones automáticas ni reembolsos. Apagar A01 u ocultar el producto no libera apartados.

## Cierre A03 · No recogidos, merma y reintegración · 1 dic 2026

Implementado POST `/api/administracion/ordenes-alimentos/{id}/no-recogido`, actualmente Administrador/Recepción activos. Cierre manual desde Recibido/EnPreparacion/Listo con motivo, idOperacion, versión y reparto completo de todas las partidas entre cantidadMerma y cantidadReintegrada; admite ambos destinos en una misma partida. Terminal **NoRecogido** con fecha/operador/motivo; no permite entrega, reapertura, cobro posterior ni otra resolución. Usuario cliente no puede cerrar; en consulta propia no se exponen operador/motivo internos. [Contrato completo y flujo de pantalla para Thiago](NO-RECOGIDOS-ALIMENTOS.md).

Libera apartados propios y registra solo las salidas físicas de merma; reintegrar no genera entradas duplicadas. Merma respeta saldos/apartados de otras órdenes. Transacción Serializable con auditoría y operación idempotente; reintento compatible no repite movimientos, clave incompatible/nueva resolución sobre cerrado devuelve 409. Pago confirmado o pendiente se conserva íntegro, sin cobros automáticos ni reembolsos. Se permite editar categoría de producto tras el cierre, manteniendo historial y restricciones F22.

F27 añade fecha/estado NoRecogido, cantidades por fila y métricas globales unidadesMerma/unidadesReintegradas/valorMermaPrecioVenta; esta última es valoración a precio de venta histórico, no costo ni pérdida contable. CSV añade tres columnas al final. Cobros confirmados de no recogidos permanecen en confirmado, no en entregado; los cerrados sin pago dejan de sumar al importe pendiente. La consulta y los filtros conservan su contrato anterior para las demás órdenes.

Migración **`20261201155432_NoRecogidosAlimentos` aplicada en Supabase**, preserva estados/pagos/apartados anteriores, añade datos nullable de resolución, cantidades con default cero, checks e historial/actor con FK Restrict. Mismas tablas privadas/RLS, sin claves o buckets nuevos. Sin cerrar ni mover stock de órdenes reales del cliente.

Verificación: **551 pruebas locales aprobadas, cero fallidas y 81 PostgreSQL omitidas** en la suite general. **Una prueba PostgreSQL A03 aprobada**: migración conservando órdenes/apartados, cierre mixto de dos productos, pago preservado, protección de otra reserva, replay sin duplicación, reporte, auditoría y checks; fallo inyectado al guardar merma confirma rollback completo antes de reintentar la misma operación. **Cuatro regresiones PostgreSQL aprobadas**: A01 (dos), A02 (una), F27 (una). Ocho casos HTTP nuevos cubren pagado/sin pagar, reintegración sin entrada física, cantidades/versiones/partidas inválidas, privacidad, permisos, módulo apagado y faltante físico con apartado ajeno. Revisión sin hallazgos importantes; modelo sincronizado y diff sin errores. Concurrencia omitida por indicación de Kevin.

**Siguiente bloque: rol Barra limitado a alimentos.** API por publicar y opciones de frontend por Thiago; sin modificaciones del frontend. A01 permanece desactivado. No se inventó tiempo de abandono ni decisión automática por tipo de producto. Faltantes de pedidos aceptados/pagados y horario conservan sus definiciones pendientes; no se consideran resueltos por esta ruta.

## Cierre A04 · Rol Barra limitado · 1 dic 2026

Implementado **Barra=3**, JSON `"Barra"`, asignable por Administrador mediante PATCH `/api/perfiles/{id}/acceso` existente. Nueva política OperacionAlimentos para bandeja/detalle, preparación/Listo, entrega y resolución de no recogidos; alta de mostrador y cobro conservan adicionalmente OperacionPedidos (Administrador/Recepción). No se amplió ese permiso general ni se concedieron gestión de carta/inventario, pedidos/pagos generales, reservas de mostrador, usuarios, configuración o reportes. [Matriz, sesión y guía para Thiago](ROL-BARRA.md).

El dominio vuelve a comprobar perfil activo/rol y permite Barra solo en las mutaciones de cocina/entrega/no recogidos; cobra/mostrador bloqueados incluso en llamadas directas al servicio. Entregar sigue exigiendo el cobro confirmado por personal autorizado. ReferenciaCobro se oculta en todas las respuestas de Barra, incluidos reintentos de creación; pago/importe/método necesarios para coordinar la entrega conservados. Sesión/asignación toman el rol del perfil guardado, no de claims/metadata aportados; degradar/desactivar retira acceso con el mismo token. Acciones personales de perfil activo conservan reglas previas sin dar capacidad de actuar por otros clientes.

Migración **`20261201160747_RolBarraAlimentos` aplicada en Supabase**: CK_Perfil_Rol admite 0/1/2/3, sin asignaciones automáticas ni cambios en cuentas reales. No hay nuevas tablas, secretos, políticas de Storage ni cambios de JWKS. Roles anteriores conservados.

Verificación: **565 pruebas locales aprobadas, cero fallidas y 82 PostgreSQL omitidas** en la suite general. **Una prueba PostgreSQL A04 aprobada**: migración conservando roles previos, asignación por Administrador, permisos de preparación/entrega/no recogidos, cobro/mostrador/otras áreas rechazados, referencia oculta, stock/auditoría y desactivación. **Dos regresiones PostgreSQL A01 aprobadas.** Catorce casos HTTP/JWT nuevos cubren funcionamiento, separación de permisos, servicio directo, asignación, claims falsos, revocación con el mismo JWT, inactivo y referencia oculta también en replay de orden propia. La revisión detectó ese último camino y se corrigió con regresión roja/verde; no quedan hallazgos importantes. Modelo sincronizado y diff sin errores; concurrencia omitida por indicación de Kevin.

**Frontend sin modificaciones; pendiente publicar API, añadir Barra al selector/tipos/navegación y comprobar con sesión real por Thiago.** Alimentos sigue desactivado en Azure/configuración local. No se creó cuenta de Barra real ni se cambiaron privilegios de usuarios del cliente. Permanecen dudas de faltantes/horario, integración de pago online y validación conjunta antes de activar A01; estos pendientes no se consideran cerrados por el rol.

## F32 · Tarjeta de fidelidad (contrato para backend) · 1 dic 2026

**Estado 2 dic, actualizado con R06.2:** F32.1/F32.2 implementan configuración, tarjeta, ajustes/recálculo, sellos y canjes idempotentes. [Contrato vigente](FIDELIDAD.md). **Pendiente habilitación real mediante responsivas R06.3**, publicación e integración. Canje solo con premio habilitado en otra visita QR real; mientras falten firmas no se admiten utilizaciones para habilitar premios. Se conserva la regla 8/10→1 premio+3/5 al guardar. Un ajuste nunca suple una visita.

**Qué pide el cliente:** una tarjeta de sellos visual, como la de una peluquería. Los clientes **con cuenta** juntan un sello por visita; al llegar a **10 visitas**, la visita 11 lleva **recompensa**. La recompensa todavía se está definiendo, así que debe ser **configurable**.

**Cuándo cuenta una visita:** cuando el cliente muestra el QR de su reserva y el personal **autoriza la llegada (check-in de R06)**. El sello lo pone **el servidor** en la misma transacción en que la reserva pasa a utilizada. El frontend nunca suma sellos por su cuenta.

### Reglas acordadas (Thiago, 1 dic)

1. **Un sello por reserva**, para el titular de la cuenta. Aunque la reserva tenga varias líneas o participantes, cuenta como 1.
2. **Máximo 1 sello por día del club** (`America/Cancun`). Una segunda reserva el mismo día no suma.
3. Las reservas de **mostrador cuentan** si se hicieron a nombre de una cuenta de cliente. Sin cuenta no hay sello.
4. Los **sellos no vencen**.
5. Al juntar los sellos requeridos (10), se genera **1 recompensa pendiente de canjear** y la tarjeta vuelve a 0. La recompensa **no se pierde**: queda pendiente hasta que el personal la marca como entregada. La visita 11 cuenta como el primer sello de la tarjeta nueva y es cuando se entrega la recompensa.
6. **Configurable por el Administrador:** activa o no, visitas requeridas (por defecto 10, rango 2–30) y texto de la recompensa (máximo 200 caracteres; mientras el cliente no la defina puede quedar vacío y se muestra «Recompensa por definir»). Si cambian las visitas requeridas, aplica a las tarjetas en curso. Si se apaga, se conservan los sellos pero no se suman nuevos.
7. Las **visitas anteriores** al lanzamiento no se cargan automáticamente. El Administrador puede **ajustar** sellos a mano (+/−) con motivo obligatorio; el ajuste queda auditado.
8. Si una reserva utilizada se revierte (si R06 lo permite), se quita su sello con un movimiento de tipo Ajuste.
9. Pueden **canjear** (marcar «Recompensa entregada») Administrador y Recepción. Barra no.

### Rutas propuestas

| Método y ruta | Quién | Respuesta |
| --- | --- | --- |
| `GET /api/fidelidad/yo` | Cliente con sesión | `{ activa, visitasRequeridas, recompensa, sellos, recompensasPendientes, totalVisitas, historial: [{ id, tipo: "Sello"\|"Canje"\|"Ajuste"\|"Recompensa", fechaUtc, reservaId, folioReserva, cambio, motivo }] }` (historial: últimos 20, más reciente primero) |
| `GET /api/administracion/fidelidad` | Administrador | `{ activa, visitasRequeridas, recompensa, version, actualizadoEnUtc }` |
| `PUT /api/administracion/fidelidad` | Administrador | Cuerpo `{ activa, visitasRequeridas, recompensa, version }` → misma forma; 409 si la versión cambió; 400 ProblemDetails si se sale de rango |
| `GET /api/administracion/fidelidad/clientes/{usuarioId}` | Administrador, Recepción | Misma forma que `/api/fidelidad/yo` |
| `POST /api/administracion/fidelidad/clientes/{usuarioId}/ajustes` | Administrador | `{ idOperacion, cambio, motivo }` (cambio ≠ 0, entre −30 y 30; motivo 3–200) → tarjeta actualizada. No deja sellos negativos (400). Si el ajuste completa la tarjeta, genera la recompensa como un sello normal |
| `POST /api/administracion/fidelidad/clientes/{usuarioId}/canjes` | Administrador, Recepción | `{ idOperacion }` → tarjeta actualizada; 409 con mensaje si no hay recompensas pendientes |

**Check-in (R06):** la respuesta de la llegada debe incluir `fidelidad: { selloAgregado, sellos, visitasRequeridas, recompensasPendientes, recompensa }`, o `null` si la reserva no tiene cuenta o la tarjeta está apagada. Con eso, Recepción ve al momento «Sello 7 de 10» o «Tiene una recompensa: entrégala» y puede canjearla desde ahí.

Para todo: enums como texto, `idOperacion` idempotente (repetir la misma operación devuelve el mismo resultado), ProblemDetails en español y reportes/auditoría con autor.

### Cómo lo usa el frontend (ya construido, en modo «pendiente»)

- **Perfil → «Mi tarjeta PCP»:** tarjeta negra con la marca y 10 casillas. Los sellos se pintan en rojo y la casilla 11 es el regalo. Debajo van la recompensa, las recompensas por canjear y el historial. Si la ruta da 404/405 se muestra «Tarjeta de fidelidad: pendiente».
- **Configuración → «Tarjeta de fidelidad»** (Administrador): activa, visitas requeridas, recompensa y una vista previa de la tarjeta.
- **Clientes → ficha del cliente:** su tarjeta, «Recompensa entregada» (Administrador/Recepción) y «Ajustar sellos» con motivo (Administrador).
- **Reservas → llegada:** cuando exista R06 se mostrará el sello y el aviso de recompensa.

### Cómo probar cuando esté publicado

1. Configuración → Tarjeta de fidelidad: activarla con 3 visitas y la recompensa «Prueba» → guardar → recargar y comprobar que se conserva.
2. Clientes → un cliente → ajustar +2 con motivo → la tarjeta muestra 2/3. Ajustar +1 → 0/3 y «1 recompensa por canjear».
3. Entrar como ese cliente → Perfil → «Mi tarjeta PCP» → ve lo mismo y el historial.
4. **F32.1 actual:** Recepción puede consultar la tarjeta, pero intentar canje da 409 indicando la próxima llegada QR y conserva el premio. **Cuando exista R06 y la siguiente visita habilite el canje**, «Recompensa entregada» consumirá la recompensa de manera idempotente; esta entrega real sigue pendiente. El frontend debe distinguir pendientes de canjeables.
5. Con R06: registrar la llegada de una reserva → +1 sello; una segunda llegada el mismo día → sin sello.

## Cierre F31 · Reporte informativo de eventos · 2 dic 2026

Implementado el alcance mínimo aprobado por Kevin: GET `/api/reportes/eventos`, solo Administrador activo, con una fila por evento existente. Filtros desdeUtc inclusivo/hastaUtc exclusivo sobre InicioUtc y estado opcional Borrador/Publicado/Archivado; orden estable por inicio descendente/UUID ascendente y paginación común. JSON `{ datos, importeConfirmado:null }`; cada evento incluye id/titulo/slug/inicioUtc/finUtc/estado y **cupo:null**, porque la capacidad aún no existe en el modelo. Sin ceros ficticios de inscritos/asistentes/cobros. [Contrato final para Thiago](REPORTES-EVENTOS.md).

CSV completo con los mismos filtros, nombre reporte-eventos.csv, campos anteriores y cupo vacío. Límite 10,000 sin truncar; exceso/filtros inválidos dan 400 ProblemDetails. Exportador común con UTF-8, fechas UTC, escape y neutralización de fórmulas. Consulta no-store, sin cambios de datos/auditoría, sin migración ni secretos nuevos. **La ampliación comercial de F31 (capacidad, inscripción, asistencia e ingresos) sigue pendiente de OQ-04** y no se considera terminada por este reporte básico.

Verificación: **579 pruebas locales aprobadas, cero fallidas y 83 PostgreSQL omitidas** en la suite general. Catorce casos F31 comprueban todos los roles, filtros/offset/intervalo de inicio, estados, paginación, nulls explícitos, CSV completo y límites exactos 10,000/10,001. **Una prueba PostgreSQL F31 aprobada por separado**: traducción de consulta, estados y fechas, datos no definidos nulos, CSV, autorización y ausencia de modificaciones/auditoría nueva. Usa esquema aislado sin eventos reales del cliente. Revisión sin hallazgos importantes, modelo sin cambios pendientes y diff sin errores. Concurrencia omitida por indicación de Kevin.

**Pendiente publicar API y conectar la fuente de reportes por Thiago. Frontend sin modificaciones.** No se cambió Azure ni la activación de alimentos; el encabezado del roadmap ahora distingue el default local false de la activación de pruebas registrada por Thiago el 1 dic. F32 permanece pendiente, con dependencia de R06 para sellos automáticos y decisiones de fidelidad por precisar antes de implementarlo.

## Cierre F32.1 · Base de fidelidad · 2 dic 2026

Implementadas configuración GET/PUT con versión numérica, tarjeta propia, lectura por Administrador/Recepción, historial de 20 movimientos y ajustes solo por Administrador, auditados e idempotentes. Programa inicialmente apagado, requisito 10 y recompensa sin definir. Recalcular al guardar cumple la aclaración de Kevin: 8/10 al bajar a 5 genera una recompensa pendiente y conserva 3/5; premia todos los ciclos completos y preserva instantáneas de premios anteriores. Ajustes sin saldo negativo, motivo obligatorio, sin importar reservas o visitas pasadas automáticamente. [Contrato de base, rutas y limitaciones](FIDELIDAD.md).

**F32 no se cierra completo.** Kevin confirmó que se entrega en la siguiente visita QR real. R06 no existe todavía: no se crean sellos de visita ni movimientos Canje, totalVisitas permanece cero aunque haya ajustes, y canjes responden 409 sin consumir recompensas. DTO añade llegadasIntegradas=false/recompensasCanjeables=0; Thiago debe distinguir pendientes de canjeables y no habilitar el botón como entrega inmediata. Se requiere integrar llegada/sello/habilitación con R06 antes de entrega real; reversiones y visitas repetidas del día quedan para esa etapa.

Migración **`20261202174131_BaseFidelidad` aplicada en Supabase**: cinco tablas privadas con RLS y acceso revocado a anon/authenticated, relaciones Restrict, saldo/configuración/secuencia protegidos e índices, instantáneas de premios y recibos JSONB. Seed solo de configuración apagada; no se crearon tarjetas/premios/visitas reales del cliente ni se cambiaron Azure/alimentos. Ajustes y recálculo Serializable; lectura coherente de tarjeta con RepeatableRead, sin crear registros al consultar. Reintentar ajuste devuelve el snapshot original sin repetir efectos, aunque la tarjeta después haya cambiado.

Verificación: **594 pruebas locales aprobadas, cero fallidas y 84 PostgreSQL omitidas** en la suite general; quince casos nuevos de F32.1 comprueban reglas/configuración, roles, validaciones, historial, no escritura al leer, snapshots/replay y bloqueo QR. **Una prueba PostgreSQL de fidelidad aprobada**: migración, recálculo, JSONB, premio/historial/auditoría, reintentos y rollback completo provocando fallo al guardar el recibo después de saldo/movimientos/premios; comprueba también las cinco tablas privadas en public sin modificar sus datos. **Una regresión PostgreSQL de reservas aprobada**; la reconstrucción de su tabla antigua retira/restaura únicamente la FK nueva de fidelidad en esquema temporal verificado. Revisión sin hallazgos importantes, modelo sincronizado y diff sin errores. Concurrencia omitida por indicación de Kevin.

**Pendiente publicar API e integrar esta base por Thiago. Frontend sin modificaciones.** Para pruebas usar configuración y ajustes; no anunciar visitas automáticas ni canjes reales. R06 conserva dependencia del texto oficial de la responsiva y su flujo de llegada. Los permisos de Barra y los demás módulos no se amplían en este bloque.


## Cierre R06.1/R06.2 · Llegadas y conexión F32 · 2 dic 2026

Kevin autorizó desarrollar R06 y después conectar F32 dejando pendiente la responsiva. Implementados QR propio del titular de reserva pagada, lectura operativa, búsqueda manual por UUID, consulta con versión y ventana de llegada, utilización y cierre manual NoAsistio. Permisos Administrador/Recepción, sin Barra; estado de asistencia separado del financiero, expuesto en listados/detalles y filtro administrativo. Ausencia conserva el cobro, no consume y deja de ocupar líneas; no crea turnos pasados. Última visita F14 sale únicamente de utilizaciones reales. [Contrato completo para Thiago](LLEGADAS.md).

Utilización valida pago, ventana inclusiva, firmas de todos los participantes y existencia antes de consumir snapshots. Asistencia, salidas únicas por ConsumoReserva, sello/premio y recibo idempotente quedan bajo Serializable. F32.2 implementa sello QR máximo uno por día America/Cancun, contador de visitas reales, habilitación de premios anteriores en la siguiente visita QR y canje idempotente auditado. Una segunda visita QR del día habilita premios anteriores sin otro sello. Sin reversión de asistencias en este alcance.

**Única dependencia del cliente para habilitar estas llegadas: responsiva R06.3 (texto oficial y conservación).** El módulo de firmas aún debe implementarse con esas definiciones. El adaptador actual responde false, sin bandera o parámetro para saltarlo: una llegada normal devuelve 409 por responsiva, sin inventario ni sello. Los flujos exitosos se comprobaron con firmas simuladas exclusivamente en pruebas. No se marca R06/F32 como operativo ni se inventan firmas. R05 conserva aparte sus credenciales/sandbox pendientes; no fue necesario para desarrollar este bloque usando pagos confirmados.

Migración **20261202180445_LlegadasYFidelidad aplicada en Supabase**: cambios aditivos, defaults de asistencia Pendiente sin convertir reservas antiguas, tabla privada de recibos con RLS/revocación, relaciones Restrict, checks e índices únicos. Sin crear visitas, pagos, salidas o premios reales ni cambiar Azure/alimentos. Frontend sin modificaciones; **pendiente publicar API e integrar por Thiago**.

Verificación: **608 pruebas locales aprobadas, 85 PostgreSQL omitidas, cero fallidas**. Catorce casos nuevos HTTP cubren roles, QR, bloqueo por firmas, límites inclusivos, stock insuficiente, ausencia/replay, última visita, consumo único y siguiente visita/canje. **Tres pruebas PostgreSQL aprobadas aparte:** migración R06/rollback de asistencia+inventario+fidelidad al fallar el recibo, regresión de fidelidad y reconstrucción histórica de reservas adaptada a las nuevas FK. Esquemas temporales verificados; sin concurrencia por indicación de Kevin. Revisión sin hallazgos importantes y modelo sincronizado con la migración.


## Cierre R08 · Historial y reportes de reservas · 2 dic 2026

Implementada la ampliación aprobada por Kevin sobre GET `/api/reportes/reservas`: nuevo filtro `estadoAsistencia` Pendiente/Utilizada/NoAsistio, campos de fecha/autor del cierre y modalidad QR, resumen `asistencia` del conjunto completo y CSV con cuatro columnas añadidas al final de las 14 existentes. Se conservan ruta, permisos Administrador activo, no-store, filtros por titular/estado financiero/inicio de actividad, `datos` e `importeConfirmado`. **NoAsistio conserva el cobro**; cada reserva se cuenta una vez aunque tenga varios participantes. Pendientes significa sin cierre de asistencia, no necesariamente próxima llegada. [Contrato para Thiago](REPORTES-RESERVAS.md).

Indicadores, importe, total y detalle comparten instantánea RepeatableRead dentro de la solicitud. Paginación JSON no afecta los indicadores; exportación completa hasta 10,000, exceso 400 sin archivo parcial, protección de fórmulas/escape y sin datos de nacimiento/tutores. No se modifican reservas ni se registran visitas al consultar. El historial y última visita ya añadidos por R06.1 se documentan en el contrato vigente; esta entrega completa el reporte de asistencia, no cambia frontend ni la política de admisión.

**R08 terminado en backend; pendiente publicar API e integrar por Thiago.** No requiere migración, nuevas credenciales ni decisiones del cliente. R06.3 sigue pendiente de texto oficial, conservación e implementación de responsivas; su bloqueo de admisión no se omite para generar datos en el reporte. R05 mantiene aparte sus pendientes de credenciales/sandbox.

Verificación: **620 pruebas locales aprobadas, cero fallidas, 86 PostgreSQL omitidas** en la suite general. Doce casos nuevos comprueban filtros/enums, roles, indicadores independientes de página, cobro separado de asistencia, fechas con offset/rangos, vacío, CSV completo y límites exactos 10,000/10,001. **Una prueba PostgreSQL R08 aprobada aparte:** agregación/contadores, dos participantes sin duplicar cobro, filtros, páginas, fechas, CSV y ausencia de nuevas escrituras/auditoría. Esquema temporal aislado; sin datos reales ni pruebas de concurrencia. Revisión sin hallazgos, modelo sin cambios pendientes y diff sin errores.


## Definición F32.3 · Identidad de beneficiarios y menores · 3 dic 2026

Kevin aprobó que cada menor tenga perfil personal y número de cliente propio, con tarjeta, sellos, paquetes e historial separados de los del tutor. El tutor lo gestiona desde su cuenta; el menor no requiere correo o contraseña independientes. Cada adulto tiene su propia cuenta/número. En compra web o recepción se asignan paquetes al beneficiario correcto; pagar por varias personas no concentra los sellos en el pagador. El número no concede permisos ni permite consultar datos privados o gestionar/canjear sin autorización. Vincular tutor y menor para la responsiva sin sustituir la evidencia de firma.

También se registraron las nuevas respuestas del cliente sobre paquete/persona y recompensa básica 30 canjeable de inmediato, y las propuestas de Kevin sobre seis meses por sello y pago confirmado. [Detalle y decisiones todavía abiertas](FIDELIDAD.md). **Esta entrega solo documenta decisiones:** perfiles de menores, identificadores y adaptación de fidelidad aún no están implementados. No se cambiaron modelos, endpoints, frontend ni Supabase. F32.1/F32.2 mantienen el código anterior hasta realizar F32.3; no activar ni presentar ese comportamiento anterior como conforme a las nuevas reglas.


## Cierre F32.3.1 · Matrículas y menores vinculados al tutor · 3 dic 2026

Kevin pidió proceder con la base de identidad y matrícula aleatoria de nueve dígitos. Implementadas ClientePersona, matrículas únicas/permanentes (adultos y menores en un solo espacio), datos personales, perfiles de menores sin usuario Auth propio y vinculación al tutor. PerfilConsulta agrega numeroCliente/clienteId sin cambiar los campos anteriores; el nombre del adulto sigue saliendo de su perfil de cuenta. El tutor declara nacimiento adulto antes de registrar menores; edad por día del club America/Cancun. Menores editables/desactivables, sin borrar ni transferir identidades. Cumplir 18 no renumera ni crea una cuenta automáticamente. [Contrato para Thiago](CLIENTES-PERSONAS.md).

Rutas propias para identidad/familia, y asistidas solo Administrador/Recepción; Barra/otros titulares no gestionan menores ajenos. Búsqueda exacta de beneficiarios por matrícula devuelve solo ID/número/tipo/nombre; un menor solo aparece a su tutor o personal autorizado. Conocer la matrícula no autoriza consultar nacimiento/roles, editar, firmar ni canjear. Barra conserva acciones personales propias, sin permisos operativos nuevos. Datos privados con no-store; servicios revalidan perfil/roles/vínculo. Versiones e idOperacion, recibos JSONB auditados y transacciones Serializable; colisiones de número generan otro, guardado fallido revierte identidad/recibo/auditoría. Reintentar un alta al cumplir 18 recupera primero el recibo exitoso, sin duplicar perfil.

Migración **20261203214519_ClientesPersonalesYMenores aplicada en Supabase**: dos tablas privadas con RLS/revocación, relaciones Restrict, formato e índices únicos; funciones privadas para asignación aleatoria automática al registrar cuenta, backfill de matrículas a perfiles existentes y protección de permanencia. **Sí crea identidades de cuentas existentes**, con matrícula y sin inventar nacimientos; no crea menores reales, usuarios Auth, compras, visitas, tarjetas ni sellos. Perfiles desactivados conservan número. No cambió Azure ni frontend; pendiente publicar API e integrar por Thiago.

**Siguiente bloque F32.3.2:** asignar paquetes a beneficiarios y después adaptar fidelidad a pago confirmado, vencimiento individual de sellos y premio inmediato. La tarjeta actual aún referencia UsuarioId y no admite menores como titulares: esta base no cierra F32 completo ni adapta los contratos de compra/reserva. Permanecen por concretar paquete básico 30, lanzamiento/transición y vigencia de premios. Responsivas R06.3 mantienen su dependencia y bloqueo.

Verificación: **637 pruebas locales aprobadas, cero fallidas y 87 PostgreSQL omitidas** en suite general; diecisiete casos nuevos. **Una prueba PostgreSQL nueva aprobada aparte:** migración/backfill, cuenta nueva por el flujo real de perfiles, matrícula estable al editar nombre, tablas/funciones privadas, unicidad y permanencia, alta/edición de menor con recibo, aislamiento entre titulares, auditoría y rollback completo al fallar recibo. Solo esquema temporal verificado; no modifica menores ni compras reales. Se corrigió en revisión el reintento al cumplir 18; revisión final sin hallazgos importantes. Modelo sincronizado, diff limpio; concurrencia omitida por indicación de Kevin.


## Clip · Página temporal de Sandbox · 8 dic 2026

Objetivo autorizado: tokenizar únicamente tarjetas de pruebas mediante SDK de Checkout Transparente desde HTTPS, copiar el Card Token para Postman y mostrar errores. Implementada página MPA React/TypeScript independiente, sin dependencia de login/API, sin menús/sitemap y con noindex/no-store. Clave pública Sandbox por entorno Preview; Secret Key/Basic nunca en frontend. El SDK permanece remoto en Clip; resultado limitado al ID y memoria de pestaña, sin almacenamiento/logs de tarjeta ni solicitud de cargos.

Build de producción excluye la página aun con bandera true. CSP de Clip limitada exactamente a su ruta, incluidos scripts de riesgo/métricas del SDK; la del resto del sitio permanece igual. Reescritura SPA conserva reservas y excluye el archivo temporal para permitir su URL limpia. Los timeouts/doble envío están controlados; después de timeout se exige nuevo iframe para evitar correlaciones tardías del SDK. [Contrato técnico, configuración y pasos de prueba](CLIP-SANDBOX.md).

**No se hizo commit/push ni despliegue. Pendiente publicar Preview con VITE_CLIP_SANDBOX_ENABLED=true y VITE_CLIP_SANDBOX_PUBLIC_KEY (solo pública de pruebas), generar token y validar después los pagos Sandbox.** La cuenta y pruebas negativas previas fueron comunicadas por Kevin; no se consideran pago aprobado. Mercado Pago no fue eliminado ni sustituido. Sin cambios en reservas ni backend; esta evaluación no decide aún proveedor de producción ni cierra R05.

Verificación: TypeScript/Vite/SEO compilan en Production y Preview; comprobada ausencia del HTML temporal en Production con flag true y presencia aislada/noindex en Preview, sin sitemap. Cinco comprobaciones automatizadas aprobadas sobre entorno, credenciales, salida/errores y CSP/rutas; inspección visual de escritorio y móvil sin desbordamiento y bloqueo correcto de HTTP. Revisión con correcciones de CSP y reintentos aplicadas. No se realizaron cargos ni se probó tokenización real: depende del Preview HTTPS. Clave pública usada solo en entorno local, sin escribirla en archivos versionados. Los requisitos de cuenta/fiscales/bancarios/actividad autorizada de Clip permanecen pendientes antes de producción según el contexto entregado.
