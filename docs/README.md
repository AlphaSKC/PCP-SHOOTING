# Documentación de PCP Shooting

Las guías del proyecto se encuentran en esta carpeta.

Reservaciones web/mostrador y pagos con Clip disponibles; CARTAQ V1, Eventos V1 y base de responsivas implementados. Consultar la guía de continuidad para el plan completo del primer entregable y el roadmap para el historial.

**Para retomar desde otra computadora: [continuidad y primer entregable](CONTINUIDAD-V1.md).**

**Para conocer el estado actual y qué sigue, empezar por el [roadmap compartido](ROADMAP.md).**

| Documento | Contenido |
| --- | --- |
| [Continuidad desde casa y alcance V1](CONTINUIDAD-V1.md) | Estado completo, reglas acordadas, pendientes B01–B07, dependencias, configuración local y mensaje para el nuevo chat. |
| [Responsivas · base y texto oficial pendiente](RESPONSIVAS-BASE.md) | Versiones, firmas por adulto/tutor, revisión, descarga privada y control de llegada R06.3. |
| [Eventos · primera versión](EVENTOS-V1.md) | Cupo/precio/edades configurables, inscripciones grupales, Clip, QR, líneas y cancelación/reprogramación/traslado administrativos. |
| [CARTAQ · primera versión](CARTAQ-V1.md) | Reglas autorizadas por Kevin: revisión presencial, activación al pagar, renovación vencida, regularización y retiro de recargas (K3). |
| [Contratación y pago CARTAQ](CARTAQ-CONTRATACION.md) | Alta y renovación anticipada, checkout Clip Sandbox, historial y pendientes de activación documental. |
| [Clip · webhook verificado](CLIP-WEBHOOK.md) | Recepción persistente, consulta privada del pago y reintentos; dos variables de Azure y prueba de entrega pendiente. |
| [Fecha de alta de productos · F33](PRODUCTOS-FECHA-ALTA.md) | `creadoEnUtc` en catálogo/ficha/gestión; UTC, históricos desconocidos nulos y conservación al editar/importar. |
| [Premios y reserva gratuita · F32.3.5](PREMIOS-PAQUETES.md) | Diez sellos vigentes por premio, consumo trazable y reserva gratuita por cliente/tutor o Recepción; contrato y banderas de activación. |
| [Sellos por paquetes · F32.3.4](SELLOS-PAQUETES.md) | Crédito por pago y beneficiario, vencimiento individual, consultas privadas y configuración apagada; premios y canje pendientes. |
| [Roadmap compartido](ROADMAP.md) | Estado de backend/frontend, siguiente bloque, dependencias y pendientes del cliente. |
| [Clip Sandbox · tokenización temporal](CLIP-SANDBOX.md) | Página Preview de tokenización, consulta administrativa de pagos Sandbox y validación 3DS; variables públicas/privadas y límites de alcance. No crea cargos ni sustituye Mercado Pago. |
| [Clip · checkout y entornos](CLIP-CHECKOUT.md) | Pago directo, entornos y opt-in Sandbox en el dominio principal de Vercel; variables de frontend/API y límites de pruebas. |
| [Beneficiarios de reservas · F32.3.2](BENEFICIARIOS-RESERVA.md) | Matrícula por participante antes del pago, menores del tutor, snapshots y reintentos; frontend y sellos nuevos pendientes. |
| [Unidades por beneficiario · F32.3.3](UNIDADES-PAQUETES.md) | Varias unidades por participante, cálculo de importes/consumibles y confirmación de cotización antes de cobrar; frontend de selección pendiente. |
| [Llegadas, ausencias y fidelidad](LLEGADAS.md) | R06.1/R06.2: QR, consulta manual, utilización, consumo único y F32.2; admisión bloqueada hasta responsivas R06.3. |
| [Historial y reportes de reservas](REPORTES-RESERVAS.md) | R08: asistencia separada del pago, filtro, indicadores sobre todo el conjunto y CSV; publicación/integración pendientes. |
| [Respuestas del cliente · 27 nov](DEFINICIONES-CLIENTE-2026-11-27.md) | Reglas confirmadas de CARTAQ, responsivas, eventos y alimentos; dudas restantes y acceso a Mercado Pago. |
| [Formulario de contacto](CONTACTO.md) | Recepción pública, límite de frecuencia, bandeja administrativa y notas internas. |
| [Avisos públicos](AVISOS-PUBLICOS.md) | Mensajes del sitio, vigencia opcional, gestión administrativa y contrato para frontend. |
| [Eventos informativos](EVENTOS.md) | Gestión administrativa, consulta pública y alcance pendiente de inscripciones/pagos. |
| [Carta de alimentos](ALIMENTOS.md) | Consulta pública de alimentos/bebidas con precio, imagen y stock; gestión existente y dependencias. |
| [Órdenes de alimentos](ORDENES-ALIMENTOS.md) | A01: preparación, cobro y entrega; A02: apartados y disponibilidad; F26: consulta de habilitación. Módulo desactivado con pendientes OQ-05. |
| [Alimentos no recogidos](NO-RECOGIDOS-ALIMENTOS.md) | A03: cierre por partida con merma/reintegración, pago preservado, auditoría y métricas; acceso de Barra mediante A04. |
| [Rol Barra](ROL-BARRA.md) | A04: asignación por Administrador, permisos de cocina/entrega/no recogidos y bloqueos de cobro/mostrador/otras áreas; contrato frontend. |
| [Reportes de alimentos](REPORTES-ALIMENTOS.md) | F27: reporte propio de órdenes A01, cobros/entregas/pendientes, filtros, snapshots y CSV; conserva F15 anterior. |
| [Reporte de eventos](REPORTES-EVENTOS.md) | F31: reporte informativo por fecha/estado, paginación y CSV; cupo no definido e inscripciones/ingresos pendientes de OQ-04. |
| [Tarjeta de fidelidad](FIDELIDAD.md) | F32.1/F32.2: tarjetas, ajustes, sellos y canjes preparados; habilitación real condicionada a responsivas R06.3. |
| [Matrículas y perfiles personales](CLIENTES-PERSONAS.md) | F32.3.1: números aleatorios de nueve dígitos, identidad propia y menores gestionados por tutor; base para futuras asignaciones de paquetes. |
| [Categorías y marcas de tienda](TIENDA-CATEGORIAS.md) | F24: gestión de categorías, relaciones con productos, slugs, carrusel e imágenes. |
| [Subcategorías de tienda](SUBCATEGORIAS-TIENDA.md) | F28: un nivel de tipos, slugs por padre, hojas, visibilidad heredada, conteos y filtros. |
| [Contenido institucional](CONTENIDO-SITIO.md) | Textos de Nosotros, contacto y redes, edición administrativa y publicación. |
| [Galería](GALERIA.md) | API y gestión de álbumes/fotos, Storage público, publicación y verificaciones pendientes. |
| [Diseño de galería](GALERIA-DISENO.md) | Diseño aceptado de álbumes/fotos, Storage público, API y conexión de pantallas. |
| [Plan de galería](GALERIA-PLAN.md) | Plan aceptado y registro de ejecución de API, Storage y frontend. |
| [Backend .NET 10 y publicación](DOTNET10.md) | SDK, herramientas EF, comprobaciones y preparación del despliegue en Azure. |
| [Ampliaciones para frontend](FRONTEND-CONTRATOS.md) | Líneas, calendario, clientes, existencias, movimientos con autor y CSV legibles (solicitudes F). |
| [Playeras por talla](TALLAS.md) | F09: S/M/L/XL, activación, movimientos, pedidos y pagos por talla. |
| [Opciones por producto](OPCIONES-PRODUCTO.md) | F29: variantes con SKU/precio/stock propios, versiones, pedidos históricos y compatibilidad con tallas. |
| [Importación de productos](IMPORTACION-PRODUCTOS.md) | F30: validación previa, lote atómico por SKU, categorías/marcas, opciones, ajustes e idempotencia. |
| [Autenticación del backend](AUTH-BACKEND.md) | Supabase Auth, tokens JWT, perfiles, roles y primer administrador. |
| [Mercado Pago](MERCADO-PAGO.md) | Checkout de pedidos/reservas, webhook, conciliación manual, configuración y pruebas. |
| [Imágenes de productos](IMAGENES-API.md) | Subida de imágenes, permisos, Storage y reintentos. |
| [Galería por producto](PRODUCTOS-GALERIA.md) | F23: hasta ocho fotos, principal, cargas de agregar/reemplazar, orden y retirada. |
| [Eliminar productos](ELIMINAR-PRODUCTOS.md) | F22: borrado sin historial, imágenes compartidas, limpieza de Storage y reintentos. |
| [Paquetes y consumibles](PAQUETES.md) | Catálogo por persona, precios CARTAQ, inventario interno y composición. |
| [Disponibilidad](DISPONIBILIDAD.md) | R03.1: horarios y mapa de líneas; anticipación, bloqueos y límites de la consulta. |
| [Apartados temporales](APARTADOS.md) | R03.2: selección de líneas, vencimiento, idempotencia y concurrencia. |
| [Reservaciones web](RESERVAS-WEB.md) | R04.1: participantes, tutor, precios y consumibles guardados, plazo de pago y consultas propias. |
| [Configuración operativa](OPERACION.md) | Horarios, turnos, líneas, permisos y bloqueos. |
| [Configuración de avisos](AVISOS.md) | F10: gestión de correo/plantillas; F20: lectura limitada de WhatsApp para Recepción. |
| [Marcas y portadas](MARCAS-Y-PORTADAS.md) | F17/F16: logos/blog; F21: portadas por página; F25: imagen lateral independiente, carga, retirada y reintentos. |
| [Blog](BLOG.md) | Artículos, borradores, programación, archivo y consultas públicas. |
| [Reportes administrativos](REPORTES.md) | Endpoints, filtros, importes y exportación CSV. |
| [SEO](SEO.md) | Prerender, sitemap, robots, vistas previas y pasos de Search Console / Perfil de Empresa en Google. |
| [Configuración de Supabase](SUPABASE.md) | Lista de configuración del panel y seguridad. Conserva el estado de revisión fechado en el documento; para el contrato de roles y la inicialización del administrador, consultar la guía de autenticación. |
| [Contexto e instrucciones del proyecto](../CLAUDE.md) | Contexto funcional, frontend y acuerdos del equipo. Se conserva en la raíz para que las herramientas lo encuentren. |

## Archivos relacionados

- [Ejemplos de peticiones a la API](../PCP-Shooting/PCP-Shooting/PCP-Shooting.http).
- [Script de seguridad de Supabase](../supabase/seguridad/01_rls_bloquear_acceso_publico.sql).

Las nuevas guías Markdown deben agregarse a `docs/` y enlazarse en este índice. Las rutas de ejecución indicadas en las guías parten de la raíz del repositorio, salvo que se indique otra ubicación.
