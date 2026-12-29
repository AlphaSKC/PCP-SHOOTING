# PCP Shooting — Contexto del proyecto (frontend)

> Estado actual, prioridades y pendientes compartidos: [docs/ROADMAP.md](docs/ROADMAP.md). Actualizarlo al cerrar cada bloque; distinguir API terminada de frontend integrado.

Este archivo resume todo lo decidido hasta ahora para que cualquier sesión de Claude (o cualquier desarrollador) arranque con el contexto completo. **Léelo antes de escribir código.**

## 1. El proyecto

- **Cliente:** PCP Shooting. La tienda ofrece réplicas no funcionales y sus accesorios. Km 23 Ruta de los Cenotes, Quintana Roo. Martes a domingo 08:00–18:00; lunes cerrado (texto en `club.hours` de `src/app/navigation.ts`). Tel. 998 159 6699 · contacto@pcpshooting.com. Sitio actual en WordPress: pcpshooting.com (se reemplaza).
- **Qué se construye:** plataforma web integral con sitio público responsivo, cuentas de usuario, reservación de líneas de tiro con pago, tienda de ropa con carrito, eventos, membresías **CARTAQ**, alimentos y bebidas, inventario y panel administrativo con reportes.
- **Cotización aceptada:** `docs/pcp-handoff/docs/Cotizacion_PCP_Shooting.pdf` (folio COT-PCP-2026-001). Es la fuente de verdad del **alcance**: cada módulo, qué incluye y qué NO incluye.
- **Meta de fecha:** primera versión funcional antes de enero de 2027.

## 2. Equipo y reparto

| Parte | Responsable | Tecnología |
|---|---|---|
| Frontend: sitio público + panel admin | Nosotros (este repo) | **React + TypeScript + React Router** |
| Backend / API REST | Otro desarrollador | **ASP.NET Core (C#)**, Entity Framework Core / Dapper |
| Base de datos, auth y archivos | Compartido | **Supabase** (PostgreSQL, Supabase Auth, Supabase Storage) |
| Pagos | Backend integra, frontend redirige | **Mercado Pago** (Checkout Pro / Bricks) |
| Hosting | — | Frontend en **Vercel**, API en **Azure App Service** |

> La cotización menciona Next.js; el equipo decidió **React con React Router** (por ejemplo, Vite + React Router). La cotización permite ajustar tecnologías.

**Regla de oro:** el frontend **no** habla directo con la base de datos para reglas de negocio. Todo pasa por la API C#. Supabase Auth da el JWT y el frontend lo manda en `Authorization: Bearer <token>` a la API.

## 3. Diseños de referencia (carpeta `docs/pcp-handoff/design/`)

> Todas las rutas de esta tabla son relativas a `docs/pcp-handoff/`.

| Carpeta | Qué hay | Cómo usarlo |
|---|---|---|
| `design/prototipos/` | 3 HTML navegables: `sitio-web.html`, `panel-admin.html`, `version-celular.html` | Ábrelos en el navegador para ver el flujo real (clics, pasos, carrito). |
| `design/capturas/escritorio/` | PNG de cada pantalla pública (1440 px) | Referencia visual para maquetar. |
| `design/capturas/admin/` | PNG de las 8 pantallas del panel | Ídem. |
| `design/capturas/movil/` | PNG de cada pantalla en celular (390 px), sitio y admin | Ídem: versión responsiva. |
| `design/fuente-dc/` | Código fuente de cada pantalla (`*.dc.html`) | Tiene el **HTML y los estilos exactos** (colores, tamaños, espaciados). Usa `{{variable}}`, `<sc-for>` (repetir) y `<sc-if>` (condición); cada archivo trae al final una clase `Component` con los datos de ejemplo. Tradúcelo a componentes React. |
| `design/pdf/` | Los mismos diseños en PDF con explicación por pantalla | Para presentar o consultar rápido. |
| `assets/` | Logo oficial en PNG transparente: color y blanco | Usa el blanco sobre negro (header, footer), el de color sobre blanco. |
| `docs/Manual_identidad_PCP.pdf` | Manual de marca | Colores y tipografía oficiales. |

Archivos fuente por pantalla: `Main` = tienda de ropa, `Catalogo`, `Blog`, `Contacto`, `Login`, `Reservas`, `Eventos`, `Membresia`, `Perfil`, `Nosotros`, `Galeria`, `Menu` (menú lateral). Admin: `AdminInicio`, `AdminReservas`, `AdminPedidos`, `AdminProductos`, `AdminEventos`, `AdminClientes`, `AdminContenido`, `AdminConfig`. Celular: `MReserva1`–`MReserva5`, `MTienda`, `MCarrito`, `MCheckout`, `MPedidoOk`, `MCatalogo`, `MEventos`, `MMembresia`, `MLogin`, `MRegistro`, `MPerfil`, `MNosotros`, `MGaleria`, `MBlog`, `MContacto`, `MAdmin*`.

**Ojo:** los diseños de celular son la misma app adaptada. En React se construye **un solo componente responsivo por pantalla**, no dos versiones.

## 4. Sistema de diseño

**Tipografía:** Montserrat (Google Fonts), pesos 400, 500, 600, 700, 800. Títulos en MAYÚSCULAS, peso 700.

**Colores**

| Token | Hex | Uso |
|---|---|---|
| `black` | `#000000` | Header, footer, hero, sidebar admin, textos |
| `bg` | `#F7F7F7` | Fondo de páginas públicas (`#F2F2F2` en admin) |
| `surface` | `#FFFFFF` | Tarjetas |
| `border` | `#E3E3E3` | Bordes de tarjetas; inputs `#B9B9BA` |
| `muted` | `#424242` | Texto secundario sobre claro |
| `muted-dark` | `#B9B9BA` | Texto secundario sobre negro |
| `primary` | `#D30000` | Botones principales (texto blanco), selección activa |
| `accent` | `#FF0000` | Detalles sobre fondo negro (eyebrows, íconos activos) |
| `link` | `#940000` | Enlaces y eyebrows sobre fondo claro |
| `primary-soft` | `#FFE5E5` / `#FFF5F5` | Fondos de selección, íconos |
| `gold` | `#C4992F` / `#F9F293` | Solo membresía "Socio Oro" |

**Estados (chips):** Pagado `#E8F0FE/#1E3A8A` · Preparando `#FFF4E5/#7A4100` · Listo para recoger, Llegó, Firmada, Activo `#E7F5EC/#14532D` · Entregado, Borrador `#EFEFEF/#333` · Pendiente, Vencida `#FFE5E5/#940000`.

**Medidas:** radios 10–16 px (tarjetas 16, botones 10–12, chips 999). Botones de 44 a 52 px de alto. Áreas táctiles de 44 px como mínimo. Contenedor a todo el ancho (23 dic, como la tienda: sin máximo; padding `clamp(32px, 3vw, 56px)` en escritorio, 16 px en celular).

**Componentes base a crear:** `Header` (logo, nav, cuenta, carrito, botón "Reservar línea"), `MobileTopBar`, `BottomTabBar` (Reservar, Eventos, Tienda, Socios, Perfil), `SideMenu` (drawer), `Footer`, `Button` (primary, secondary, dark, ghost, gold), `Chip/StatusBadge`, `Card`, `Input/Select/Textarea` con label, `StepBar`, `LineMap` (mapa de 15 líneas), `ProductCard`, `CartDrawer`, `KpiCard`, `AdminLayout` (sidebar + topbar), `DataTable`, `EmptyState`.

## 5. Rutas propuestas (React Router)

**Públicas**

| Ruta | Pantalla (archivo de diseño) |
|---|---|
| `/` | Inicio (no hay diseño propio: usar Nosotros/hero + accesos a Reservar, Tienda, Eventos) |
| `/nosotros` | `Nosotros` (incluye modos y actividades) |
| `/catalogo` | `Catalogo` (réplicas no funcionales y sus accesorios, informativo, botón cotizar) |
| `/reservar` | `Reservas` (wizard 4 pasos + confirmación); en celular `MReserva1–5` |
| `/reservar/confirmacion/:id` | Paso 5 (código QR) |
| `/tienda` | `Main` (tienda de ropa) |
| `/tienda/carrito` | Carrito (drawer en escritorio, página en celular) |
| `/tienda/checkout` | Finalizar compra |
| `/tienda/pedido/:id` | Pedido confirmado |
| `/alimentos` | **Sin diseño todavía**: carta de alimentos y bebidas (ver sección 7) |
| `/eventos` | `Eventos` |
| `/membresias` | `Membresia` (planes CARTAQ + inscripción) |
| `/galeria` | `Galeria` |
| `/blog` y `/blog/:slug` | `Blog` |
| `/contacto` | `Contacto` |
| `/login`, `/registro`, `/recuperar` | `Login` (pestañas) |
| `/perfil` | `Perfil` (protegida) |

**Panel administrativo** (protegido por rol; layout `AdminLayout`)

| Ruta | Pantalla |
|---|---|
| `/admin` | `AdminInicio` (dashboard) |
| `/admin/reservas` | `AdminReservas` (calendario 15 líneas × horario, validar QR, registrar llegada) |
| `/admin/pedidos` | `AdminPedidos` (estados + WhatsApp) |
| `/admin/productos` | `AdminProductos` (tienda; pestaña catálogo de réplicas no funcionales y sus accesorios) |
| `/admin/paquetes` | **Sin diseño**: paquetes/actividades de tiro (precio, condiciones, consumibles) |
| `/admin/alimentos` | **Sin diseño**: carta, pedidos y ventas de alimentos y bebidas |
| `/admin/inventario` | **Sin diseño**: existencias, entradas/salidas, mínimos, historial |
| `/admin/eventos` | `AdminEventos` |
| `/admin/clientes` | `AdminClientes` (socios CARTAQ, cartas responsivas) |
| `/admin/reportes` | **Sin diseño**: 6 categorías de reportes con filtros y CSV |
| `/admin/contenido` | `AdminContenido` (blog, galería) |
| `/admin/configuracion` | `AdminConfig` (horarios, líneas, staff y roles, plantillas WhatsApp) |

Roles: `cliente`, `recepcion` (reservas, llegadas, pedidos, alimentos), `barra` (solo pedidos de alimentos: preparar, entregar, no recogidos), `admin` (todo).

## 6. Reglas de negocio acordadas en la cotización (respetarlas aunque el diseño diga otra cosa)

- **Paquetes por actividad o tirada, NO por duración.** El diseño muestra "1 hora" y "Duración de cada turno": quitar la duración y mostrar lo que incluye el paquete.
- El cliente elige **paquete → fecha → horario → una de las 15 líneas**. La API valida disponibilidad y evita duplicados. No hay asignación automática de líneas.
- **Cobro anticipado del 100%** del paquete. La reserva solo se confirma cuando la API valida el pago (webhook de Mercado Pago). Estados: `pendiente_pago`, `confirmada`, `utilizada`, `cancelada`.
- Cada reservación genera un **código QR**. El staff lo valida y registra la llegada; al marcarla como utilizada se descuentan los consumibles del inventario.
- **Tienda: solo recolección en el club. NO hay envío a domicilio.** El diseño de checkout trae la opción de envío y el costo de $150: **quitarlos**.
- **Membresías CARTAQ:** internas, pago único por periodo y **renovación manual** (nuevo pago). Sin cobros recurrentes. En el diseño los planes se llaman Tirador, Socio y Socio Oro: los nombres reales están pendientes.
- **Alimentos y bebidas:** carta digital, pedido desde el sitio, estados `recibido → en_preparacion → listo → entregado`, consumo o recolección en el club. **El método de pago está pendiente** (en línea o en el club).
- **Inventario:** productos, alimentos, bebidas y consumibles; entradas, salidas, ajustes, mínimos, alertas, historial; consumo configurable por paquete.
- **Pagos:** la plataforma **no guarda datos de tarjeta**. Sin pagos parciales ni recurrentes.
- **Carta responsiva:** el diseño trae firma en pantalla. El mecanismo legal está pendiente (sección 8).
- **Fuera de alcance:** apps nativas, CFDI automático, envíos, terminales físicas, firma electrónica certificada, multialmacén y reportes extra.

## 7. Pantallas que faltan por diseñar

Siguen el mismo sistema de diseño de la sección 4:

1. `/alimentos`: carta de alimentos y bebidas con categorías y carrito propio o pedido rápido.
2. `/admin/alimentos`: pedidos entrantes por estado y registro de venta en mostrador.
3. `/admin/inventario`: tabla de existencias con alertas, movimientos y ajuste manual.
4. `/admin/paquetes`: CRUD de paquetes con consumibles asociados.
5. `/admin/reportes`: filtros por fecha, KPIs, tablas, gráficas básicas y exportar a CSV.
6. `/` Inicio.

## 8. Definiciones pendientes con el cliente (no inventar; dejar configurable)

Configuración operativa definida el 20 de noviembre de 2026: turnos de 10 minutos de actividad y 5 de margen, inicios de 11:00 a 15:30, apartado de pago de 10 minutos configurable y una persona por línea. El backend de horarios, líneas y bloqueos está documentado en [docs/OPERACION.md](docs/OPERACION.md); el frontend de demostración aún debe conectarse a esa configuración.
- Políticas de cancelación, reprogramación y ausencia.
- Consumibles exactos por paquete.
- Alimentos y bebidas: si se pagan en línea o en el club.
- Carta responsiva: firma, validación, almacenamiento y requisitos legales.
- Membresías CARTAQ: planes, vigencias, beneficios y renovación.
- Precios reales, textos y fotos (el cliente los entrega). Los prototipos usan precios y nombres **de ejemplo**: no son datos reales.

## 9. Contrato con la API (coordinarlo con el desarrollador del backend)

Propuesta de recursos REST; confirmar nombres y formas con él antes de consumir:

```
Auth: Supabase Auth (JWT) → header Authorization en cada llamada a la API
GET    /api/paquetes                        · catálogo de paquetes/actividades
GET    /api/disponibilidad?paqueteId&fecha  · horarios y estado de las 15 líneas
POST   /api/reservas                        · crea reserva pendiente_pago → devuelve preferencia de pago
GET    /api/reservas/mias | /api/reservas/{id}
POST   /api/reservas/{id}/checkin           · (staff) valida QR y marca utilizada
GET    /api/productos?categoria             · tienda de ropa
POST   /api/pedidos                         · crea pedido desde el carrito → preferencia de pago
GET    /api/pedidos/mios | PATCH /api/pedidos/{id}/estado (staff)
GET    /api/alimentos  · POST /api/alimentos/pedidos · PATCH estado
GET    /api/eventos    · POST /api/eventos/{id}/inscripciones
GET    /api/membresias/planes · POST /api/membresias (contratar/renovar)
POST   /api/pagos/webhook/mercadopago       · (backend) confirma pagos
GET    /api/inventario · POST /api/inventario/movimientos
GET    /api/reportes/{categoria}?desde&hasta[&formato=csv]
CRUD   /api/admin/... (productos, paquetes, eventos, contenido, usuarios, configuración)
```

Recomendación: pedirle al backend su **Swagger/OpenAPI** (la cotización lo incluye) y generar los tipos de TypeScript desde ahí (`openapi-typescript`). Mientras la API no exista, usar datos simulados (MSW o JSON locales) con la misma forma.

## 10. Estructura sugerida del frontend

```
src/
  app/            router.tsx, providers (auth, query client)
  layouts/        PublicLayout, AdminLayout
  pages/          una carpeta por ruta (public/*, admin/*)
  components/     ui/ (Button, Card, Chip, Input…), layout/ (Header, Footer, TabBar, SideMenu)
  features/       reservas/, tienda/, carrito/, eventos/, membresias/, alimentos/, inventario/, reportes/
  lib/            api.ts (fetch con JWT), supabase.ts, format.ts (moneda MXN, fechas es-MX)
  styles/         tokens.css (variables de la sección 4)
```

**Decisiones tomadas (paso 1):**
- El frontend vive en `PCP-ShootingWeb/` (Vite 7 + React 19 + React Router 7). Comandos: `npm run dev`, `npm run build`.
- **No tocar `PCP-Shooting/` (backend C#)**: lo mantiene otro desarrollador. Lo que el frontend necesite de la API se le pide a él.
- Estilos con **CSS Modules + variables CSS** (`src/styles/tokens.css`). Nada de colores ni medidas sueltas: usar los tokens.
- Montserrat desde Google Fonts (400–800) en `index.html`. Alias `@/` → `src/`.
- Cortes responsivos (cada pantalla debe verse bien en los 3): celular `< 768px` (barra superior compacta + pestañas inferiores), tableta `768–1023px` (header sin navegación central, menú lateral), escritorio `≥ 1024px`.
- Navegación centralizada en `src/app/navigation.ts`; rutas en `src/app/router.tsx` con carga diferida por página.
- `/api` se redirige por proxy a `http://localhost:5026` en desarrollo (sin CORS).
- **Auth con Supabase (conectado).** Credenciales en `PCP-ShootingWeb/.env.local` (`VITE_SUPABASE_URL`, `VITE_SUPABASE_PUBLISHABLE_KEY`; plantilla en `.env.example`). `src/features/auth/authService.ts` elige: Supabase (`authSupabase.ts`) si hay credenciales válidas, si no el modo demo (`authDemo.ts`). Cliente en `src/lib/supabase.ts` (flujo PKCE, "mantener sesión" = localStorage vs sessionStorage, bloquea claves secretas). Reglas de seguridad:
  - Supabase solo da identidad. El **rol sale de la API** (`GET /api/perfiles/yo`; 0 = Cliente, 1 = Administrador), nunca de `user_metadata`. Si la API no responde, el usuario queda como cliente (mínimo privilegio). El primer acceso crea el perfil con `PUT /api/perfiles/yo`.
  - `src/lib/api.ts` envía `Authorization: Bearer <token>` en cada llamada; la API revalida el rol en cada petición.
  - Mensajes genéricos en registro/recuperación (no revelan qué correos existen). Contraseña: 8–72, letras y números.
  - Flujos: login, registro con confirmación de correo (`/login?confirmado=1`), reenviar confirmación, recuperar (`/recuperar`) → `/restablecer`, cambio de correo con confirmación, cierre de sesión local, sincronización entre pestañas (`onAuthStateChange`). Google oculto hasta `VITE_AUTH_GOOGLE=true`.
  - Cabeceras de seguridad (CSP, HSTS, X-Frame-Options, Permissions-Policy) en `vercel.json`.
  - Base de datos: `supabase/seguridad/01_rls_bloquear_acceso_publico.sql` (RLS + revocar anon/authenticated) y lista de verificación del panel en [docs/SUPABASE.md](docs/SUPABASE.md).
  - `RequireAuth`/`RequireRole` (`src/app/auth.tsx`) protegen `/perfil` y `/admin/*`. Pendiente backend: rol **Recepción**.

**Componentes base (paso 2)** en `src/components/ui/` (importar desde `@/components/ui`): `Button`/`ButtonLink`/`ButtonAnchor`, `Card`/`CardHeader`, `Chip`/`ChipGroup`, `StatusBadge` (mapa `STATUS` con los estados de la API), `TextField`/`SelectField`/`TextareaField`/`Checkbox`/`Switch`, `StepBar`, `LineMap` (siempre en UNA fila: `--lines` = cantidad, container queries según el ancho del mapa, «Línea(s) elegida(s)» debajo; petición del cliente 14 dic), `Photo` (marcador rayado si no hay foto), `ProductCard`/`ProductGrid`, `QuantityStepper`, `CartDrawer`, `KpiCard`/`KpiGrid`, `DataTable` (en celular las filas se vuelven tarjetas), `EmptyState`, `PageHero`. Layout en `src/components/layout/`. Catálogo visual en `/dev/componentes` (solo en `npm run dev`). Formato de moneda: `formatMXN` en `src/lib/format.ts`.

**Reservas (paso 5):** wizard en `/reservar` (actividad → fecha/hora/línea → datos + carta con firma → pago) y confirmación con QR en `/reservar/confirmacion/:id`. Todo en `src/features/reservas/`: `api.ts` simula `GET /api/paquetes`, `GET /api/disponibilidad`, `POST /api/reservas` y el webhook de Mercado Pago; `config.ts` concentra lo pendiente de definir (horarios, personas por línea, firma). Reglas aplicadas: sin duración en paquetes; el pago NO captura tarjeta (redirige a Mercado Pago); la reserva nace `pendiente_pago` y se confirma con el pago. En modo API (`ReservarApiPage`) el avance NO se guarda: recargar o salir empieza de cero (15 dic).

**Tienda (paso 6):** `/tienda` (filtros, búsqueda y orden en la URL), carrito global `src/features/tienda/CartProvider.tsx` (localStorage, se sincroniza entre pestañas), panel lateral en tableta/escritorio y página `/tienda/carrito` en celular, `/tienda/checkout` y `/tienda/pedido/:id`. `src/features/tienda/api.ts` simula `GET /api/productos`, `POST /api/pedidos` y el pago. Reglas: solo recolección en el club (se quitó envío y $150) y pago en Mercado Pago (sin campos de tarjeta; componente compartido `src/features/pagos/PaymentMethods.tsx`).

**Eventos, membresías y alimentos (paso 7):**
- `/eventos`: filtros por tipo en la URL, cupo restante y diálogo de inscripción con pago (requiere cuenta). `src/features/eventos/api.ts` simula `GET /api/eventos` y `POST /api/eventos/{id}/inscripciones`.
- `/membresias`: planes CARTAQ con periodo Mensual/Anual mostrado como **pago único por periodo, renovación manual, sin cargos automáticos**; inscripción con identificación oficial (requiere cuenta) y aviso de renovación si ya es socio. Planes en `src/features/membresias/plans.ts` (nombres/precios de EJEMPLO, pendientes). En demo, `activateMembership` de `authService` activa la credencial.
- `/alimentos` (sin diseño): carta, pedido a la línea de tiro o en barra, seguimiento recibido → en preparación → listo → entregado. `FOOD_PAYMENT_MODE` en `src/features/alimentos/api.ts` (por defecto `en_club`) porque el método de pago está pendiente.

**Panel administrativo (paso 8):** las 12 pantallas de `/admin` funcionan con un almacén de DEMO compartido (`src/features/admin/store.ts` + `seed.ts`, guardado en localStorage; se restaura desde Configuración). Las acciones se reflejan entre pantallas: el **check-in** (código o QR con la cámara vía BarcodeDetector) marca la reserva `utilizada` y descuenta del inventario los consumibles del paquete por persona. Incluye: calendario 15 líneas × horario (lista + minimapa en celular), nueva reserva en mostrador (sin pago queda `pendiente_pago`), bloqueo de líneas; pedidos con cambio de estado y WhatsApp; productos con existencias por talla y catálogo de réplicas no funcionales y sus accesorios; eventos con cupo e inscritos; clientes con renovación manual de membresía; paquetes con consumibles (sin duración); inventario con movimientos, mínimos y alertas; reportes de 6 categorías con fechas, gráfica, tabla y CSV; contenido (blog, galería, textos, avisos) y configuración (horario, intervalo, líneas activas, staff, plantillas). Piezas compartidas en `src/features/admin/ui.tsx`. Al integrar la API, cada `update(...)` se sustituye por su endpoint `/api/admin/...`.

**Integración con la API (paso 9, en curso):**
- Cliente HTTP en `src/lib/api.ts` (`apiGet`, `apiGetAll` que recorre páginas de 100, errores ProblemDetails → `ApiError` en español). Respuestas camelCase; enums numéricos; paginación `{ elementos, total, pagina, tamanoPagina }`.
- Interruptor `VITE_DATA_SOURCE=api|demo` (ver `.env.example`; por defecto `demo`). En desarrollo `/api` va por proxy a `API_PROXY_TARGET` (por defecto `http://localhost:5026`).
- **Conectado:** catálogo de la tienda → `GET /api/productos?esVendible=true` (público). Se excluyen categoría 1 (Alimento) y 3 (ReplicaDecorativa); 2 = Playera, 0 = otros artículos. El carrito guarda en caché los productos de la API (`pcp.catalogo.api`).
- **Panel · Productos (paso A1):** `/admin/productos` en modo API usa `src/features/admin/productosApi.ts` + `src/pages/admin/AdminProductosApi.tsx` (lista `GET /api/administracion/productos` + existencias `GET /api/inventario`, `POST/PUT /api/productos`, `PATCH .../estado`, foto `POST .../imagen`, entradas `POST /api/inventario/{id}/movimientos`). El PUT reemplaza todo: reenviar imagenUrl/notas/especificaciones. Lista (10 dic): búsqueda + filtros categoría/marca/estado y 10 por página (`Pagination` compacta con «…»; clases `filterBar`/`filterInfo`/`pager` en `AdminShared.module.css`). Normalmente se oculta; «Eliminar» (`DeleteProductButton`, `DELETE /api/productos/{id}`, F22 pendiente de backend) solo para productos sin historial. Sin tallas en la API. Catálogo de réplicas no funcionales y sus accesorios = categoría 3 (`src/features/catalogo/api.ts`, `AdminArmasApi.tsx`, `/catalogo`): `esVendible=false`, precio null = «Por cotizar», datos en `especificacionesTecnicas` { tipo, calibres, modoDisparo, destaca, resumen, ficha[], destacado, probar, tiendaSku }; `/catalogo` = «Showroom» (15 dic: destacada + cuadrícula con filtros + ficha en `AdminDrawer`; «Ver en la tienda» si `tiendaSku` coincide con un producto vendible, si no «Solicitar cotización»); **sin «probar en el campo»** (cliente, 28 dic: no se prueban las que se venden; `probar` ya no se muestra ni se edita); en modo demo sigue `AdminArmasDemo.tsx`. Estado compartido en `docs/ROADMAP.md`.
- **Pedidos (paso A2):** en modo API `src/features/tienda/api.ts` crea/consulta/cancela pedidos reales (checkout exige sesión; `ONLINE_PAYMENT=false` hasta Mercado Pago/R05: el pedido queda pendiente y el club cobra). Perfil → `MyOrdersSection.tsx`. Panel → `src/features/admin/pedidosApi.ts` + `AdminPedidosApi.tsx` (pago manual = `POST /api/pedidos/{id}/pagos` + `POST /api/pagos/{id}/confirmacion`, recogida, cancelación). Estados API: PendientePago→Pagado→Recogido (`entregado`) / Cancelado (`cancelada`). Folio visible = `PCP-` + 8 primeros del UUID.
- **Configuración (paso A3):** `/admin/configuracion` en modo API → `src/features/admin/operacionApi.ts` + `AdminConfigApi.tsx`: configuración/horarios (`version` obligatoria; 409 = recargar), líneas, bloqueos (horas del club `America/Cancun`, UTC−5 fijo) y staff (`GET /api/perfiles?rol=`, `PATCH /api/perfiles/{id}/acceso`). Plantillas de avisos (F10) → `src/features/admin/avisosConfigApi.ts` (`GET/PUT /api/administracion/avisos`, solo Administrador; Pedidos usa `waOrderReady` o `DEFAULT_ORDER_READY`).
- **Paquetes (paso A4):** `/admin/paquetes` en modo API → `src/features/admin/paquetesApi.ts` + `AdminPaquetesApi.tsx` (`/api/administracion/paquetes`, PUT con `version` y composición completa; consumibles = productos categoría 4 creados con `POST /api/productos`). Precio vacío = pendiente, nunca 0. `visibleEnCatalogo` decide si sale al reservar.
- **Reservas (paso A5):** `/reservar` en modo API → `ReservarApiPage.tsx` + `src/features/reservas/reservasApi.ts` (paquetes, ventana pública `GET /api/disponibilidad/ventana` + disponibilidad por fecha, apartado de N líneas con contador, reserva con participantes, edad ≥ 9 y tutor < 18). Confirmación → `ConfirmacionApi.tsx`; perfil → `MyReservationsApi.tsx` (líneas desde `numeroLinea`, estados PendientePago/Vencida/Pagada). Sin Mercado Pago las reservas vencen. `/admin/reservas` → `src/features/admin/reservasAdminApi.ts` + `AdminReservasApi.tsx` (R04.2: `/api/reservas/administracion`, detalle y `POST /api/reservas/mostrador`; mapa con detalles del día; búsqueda de clientes F18 `searchCounterClients`: `GET /api/reservas/mostrador/clientes`, si la ruta no existe el Administrador usa `/api/perfiles` y Recepción ve «pendiente»; `ApiError.missingRoute` = ruta no publicada). Lo que falta en la API está en `docs/ROADMAP.md` §8 (F01–F11).
- **Inventario y clientes (pasos A6–A7):** `/admin/inventario` → `src/features/admin/inventarioApi.ts` + `AdminInventarioApi.tsx` (movimientos 0 Entrada/1 Salida/2 Ajuste con `idOperacion`, mínimo, activar, crear consumible; historial global con autor en `AdminMovimientos.tsx`, F13). `/admin/clientes` → `clientesApi.ts` + `AdminClientesApi.tsx` (perfiles rol Cliente, historial con correo de Auth y reservas paginadas F14, activar cuenta, membresía con pago confirmado). `/admin/reservas` acepta `?fecha=AAAA-MM-DD&reserva=<id>`. Estado global y solicitudes al backend: `docs/ROADMAP.md` §8.
- **Reportes (paso A8):** `/admin/reportes` → `src/features/admin/reportesApi.ts` + `AdminReportesApi.tsx` (F42, 23 dic: `incomeBetween` usa `GET /api/reportes/ingresos` (producción; Sandbox/sin clasificar aparte; 404 → cálculo provisional) en el Inicio del panel; reservas con `fecha=Actividad|Pago` e `importeExtrasClub`; `/api/reportes/{pedidos|pagos|membresias|inventario|reservas|alimentos|ordenes-alimentos}`; F27 `foodOrdersReport` con `fecha=Creacion|Cobro|Entrega|NoRecogido` y totales de la API, rango local → `desdeUtc/hastaUtc` exclusivos, CSV con `apiDownload`; nombres de cliente desde `nombreCliente`). **2 dic:** R08 en reservas (`ReservationFilters` pago + `estadoAsistencia`, `asistencia` global, columnas de cierre; badges `asistencia_pendiente`/`asistio`/`no_asistio`) y F31 eventos (`eventsReport`, filtro de estado, rango futuro, cupo «No definido»); ruta 404 → «pendiente».
- **Blog (paso A9):** público `src/features/blog/api.ts` (`/api/blog`, `/api/blog/{slug}`) + `Markdown.tsx` (react-markdown 10.1.0, `skipHtml`, `defaultUrlTransform`; usarlo para TODO Markdown de la API). Panel → `src/features/admin/blogApi.ts` + `AdminContenidoApi.tsx` (estados Borrador/Programado/Publicado/Archivado, `version`; portada por archivo con `uploadPostCover`, F16, o URL https). Galería/textos/avisos: «pendiente».
- **Avisos públicos (paso 8):** `src/features/avisos/` (`api.ts`, `AdminAvisosApi.tsx` en Contenido → Avisos, `NoticeBanner.tsx` arriba del header en `PublicLayout`). Texto plano, fechas en hora del club → UTC, `version` obligatoria (409 = recargar). La franja se vuelve a consultar cada 5 min y al volver a la pestaña. Contrato: `docs/AVISOS-PUBLICOS.md`. Distinto de las plantillas F10.
- **Eventos informativos (paso 11):** `src/features/eventos/eventosApi.ts`; sitio `EventosPage.tsx` (modo API: Próximos/Pasados) + `EventoPage.tsx` (`/eventos/:slug`); panel `AdminEventosApi.tsx`. Sin inscripciones (OQ-04). Contrato `docs/EVENTOS.md`.
- **Eventos V1 (15 dic, paquete R):** `src/features/eventos/inscripcionesApi.ts` (operación pública/admin, `createRegistration` con `idOperacion` estable por firma, mis inscripciones, QR, asistencia, cancelar/reprogramar/trasladar; 404 de operación = evento informativo). Sitio: `EventSignup.tsx` en `EventoPage` (`fallback` = contacto si es informativo), `pages/public/eventos/InscripcionPage.tsx` en `/eventos/inscripcion/:id` (RequireAuth; contador, `ClipCheckout tipo="inscripciones-eventos"` con `versionReserva` = versión de la inscripción → `versionInscripcion`, pases `QRCodeSVG`), perfil `MyEventsApi.tsx`. Panel: `features/eventos/AdminEventSales.tsx` en un `AdminDrawer` («Venta e inscritos»: KPIs, inscritos + `QrScanner`, `OperationForm`, `EventChanges`, `TransferForm`). `/admin/eventos` ahora es STAFF: Recepción usa `listPublicEvents(true)` y solo ve venta/inscritos/asistencia. Contrato `docs/EVENTOS-V1.md`. Imagen del evento: archivo con `uploadEventImage` (F34 `POST /api/administracion/eventos/{id}/imagen`, solicitada; `missingRoute` → «pendiente» + enlace https); al guardar se cierra el panel con un solo aviso. **Toda página nueva con `ClipCheckout` debe agregarse a `checkoutDocumentAllowsClip` (safety.ts) y a la CSP de Clip en `vercel.json`, o se recarga sin fin.**
- **Responsivas (15 dic, paquete S, R06.3 base):** `src/features/responsivas/` (`api.ts` contrato `docs/RESPONSIVAS-BASE.md`; `SignaturePad.tsx` lienzo 600×200 con Pointer Events + `SignatureSvg`; `MyReservationWaivers.tsx` leer/aceptar/firmar/descargar/copiar enlace; `MyPendingWaivers.tsx` en el perfil `#carta`; `AdminReservationWaivers.tsx` en la ficha de `/admin/reservas` (revisión, demo→oficial; remonta `ArrivalPanel`); `AdminWaiverDocs.tsx` en Configuración). Página `/responsivas/:id` (RequireAuth) porque la reserva solo la abre el comprador. El personal no firma por clientes; la demo nunca habilita llegada.
- **CARTAQ V1 (15 dic, paquete Q):** `src/features/cartaq/api.ts` (plan, cotización, contrataciones propias/asistidas, revisión presencial `approveReview` → versión nueva, vigencia 204 = sin vigencia, regularización, recargas; `contractStatus`, `canPay`, `needsReview`). Sitio: `MembresiasApi.tsx` (modo API de `/membresias`), `ContratacionPage.tsx` en `/membresias/contratacion/:id` (RequireAuth; `ClipCheckout tipo="cartaq"` → `versionCartaq`), perfil `MyCartaqApi.tsx` (`#cartaq`). Panel: `/admin/socios` (`AdminSociosPage.tsx`, STAFF; búsqueda por matrícula con `findBeneficiary`) y `AdminCartaqRecharge` en Configuración. Contratos `docs/CARTAQ-V1.md`, `docs/CARTAQ-CONTRATACION.md`.
- **V1 final (17 dic, paquetes T–X, contratos de Kevin B01–B07):** B01 `PriceBreakdown` (`features/reservas/components/`) en `ConfirmacionApi` (con Clip, «Confirmo el total» antes de `ClipCheckout`; llave versión+total) y desglose en la ficha de `/admin/reservas` (`unitPrice`/`subtotal`/`cartaq`); B07 `releaseHold`/`releaseReservation` + `RELEASED_LABEL` (`liberadoEnUtc`) en el asistente, confirmación, perfil, panel y reporte; B04 `cartaqReport`/`myCartaqHistory` (`features/admin/reportesApi.ts`) en Reportes → CARTAQ y `MyCartaqApi`; B06 `reportShortage`/`resolveShortage`/`closeForShortage` y estado `cerrada_faltante` en `AdminOrdenesAlimentos`, sitio y reportes; B02 `features/cartaq/equipoApi.ts` + `AdminOwnGear.tsx` en la ficha de la reserva y `ownGearComplete` en `ArrivalPanel`.
- **Extras con costo (F36, 17 dic, contrato PROPUESTO a Kevin):** `features/reservas/extrasApi.ts` (extras POR PAQUETE: `ExtraPick { extraId, quantity }`, grupo suma N con `setGroupQty`/`normalizeExtras`, adicionales 0..N, `extrasCost` = precio × cantidad, tope por turno `ExtraStock` ← `slotExtraStock(horario)` con `takenByOthers`/`stockProblem`; sin CARTAQ en extras; precios con IVA), `components/ExtrasPicker.tsx` (1 paquete: radio + casillas; varios: cantidades; «Quedan N»/«Agotado»), `components/ClubExtrasForm.tsx` (ficha de reserva: agregar extra cobrado en el club, `addClubExtra`); `ExtrasPicker` en `ReservarApiPage` **paso 1** (cliente, 28 dic: `Draft.extrasPlan` uno por persona, suma al total desde el inicio, pasa a cada participante al apartar) y editable en el paso 3, y en `CounterBooking`; `Participant.extras` → POST `extras: [{ extraId, cantidad }]`; `components/PackageExtrasEditor.tsx` (`PackageExtrasSection` en el editor de `/admin/paquetes`; 404 → «pendiente»); desglose con `participantes[].extras`. Vista previa `/dev/extras` (`pages/dev/ExtrasPreviewPage.tsx`, solo dev). No son consumibles (esos se descuentan al llegar).
- **Premio configurable (F35, 19 dic):** `getLoyaltyConfig`/`saveLoyaltyConfig` (`/api/administracion/fidelidad/configuracion`, solo Administrador, `version`) en `features/fidelidad/paquetesApi.ts`; `PackageStamps.required`/`rewardName` ← `sellosRequeridos`/`nombrePaquetePremio` (`rewardLabel`; respaldo 10 y `REWARD_NAME` solo si la API no los manda). Formulario en `LoyaltyProgramSection` (`AdminConfigApi.tsx`). F37 (21 dic): `PackageDraft.rewardOnly` ↔ `soloPremio` (sin precios ni extras; insignia «Solo premio»), `LoyaltyConfig.rewardText` ↔ `textoPremio` y `PackageStamps.rewardName` = `textoPremio` o «<paquete> gratis». F36: la versión de los extras = versión del paquete (`onVersion` en `PackageExtrasSection`, `key` = versión del paquete).
- **Documentos del cliente (21 dic):** responsiva oficial para menores como plantilla en `features/responsivas/textos.ts` (botón en `AdminWaiverDocs`; no activarla como único documento hasta F38: documento por tipo de firmante + datos al firmar). Carta de alimentos: F39 propuesto (`seccion`, `ordenCarta`, `soloMayores`) → `groupMenu`/`MENU_SECTIONS` en `alimentosApi.ts`, carta agrupada con «+18» y campos en el editor solo si la API devuelve `seccion`.
- **F38 responsivas por tipo (22 dic):** `WaiverDoc.audience` (`aplicaA` General|Adultos|Menores) y `place` (`lugar`); `ActiveDoc.adults/minors`, `setActiveWaiver(version, audience, id|null)`; `WaiverParticipant.doc/fields` (`camposRequeridos`, `KNOWN_FIELDS`), `signWaiver(..., data)` con `nestData` (claves con punto → objeto); `Signature.data` + `DATA_LABEL` en la revisión. Datos sensibles: solo en memoria, nunca en localStorage ni en avisos. Plantillas de correo E01–E04 en `docs/plantillas-correo/`. **Decisión del cliente (22 dic): solo los menores firman carta responsiva** (`isAdultParticipant` en `responsivas/api.ts`; panel solo crea/activa versiones de menores; F41 pendiente en la API para no bloquear la llegada de adultos).
- **Alimentos (paso 12):** `src/features/alimentos/alimentosApi.ts`; sitio `pages/public/alimentos/AlimentosApi.tsx` (carta `GET /api/alimentos`); panel `AdminAlimentosApi.tsx` (productos categoría 1 con las rutas de productos/inventario). Contrato `docs/ALIMENTOS.md`.
- **Órdenes de alimentos (A01, 29 nov):** `src/features/alimentos/ordenesApi.ts` (`/api/ordenes-alimentos`, `/api/administracion/ordenes-alimentos`; folio `ALI-` + 8 del UUID; `ordersEnabled()` detecta el 503 del módulo apagado con un alta inválida silenciosa vía `apiPostQuiet`). Sitio: carrito + notas + seguimiento cada 20 s, recoger en barra y pagar ahí con tarjeta o transferencia. Panel: `/admin/alimentos` con pestañas Pedidos (`AdminOrdenesAlimentos.tsx`: Recibido → EnPreparacion → Listo → cobro manual → Entregado, alta en mostrador) y Carta (`?vista=carta`). Cada acción conserva `idOperacion` + `version` para reintentos; 409 = recargar. Contrato `docs/ORDENES-ALIMENTOS.md`. **F44 (28 dic, pago por adelantado):** órdenes nuevas nacen `pendiente_pago` con `paymentDueUtc` (10 min) → web paga con Clip en `pages/public/alimentos/PedidoAlimentosPage.tsx` (`/alimentos/pedido/:id`, `ClipCheckout tipo="ordenes-alimentos"` con `versionOrden`; relee la orden cada 5 s), mostrador cobra con terminal ANTES de preparar; `vencida` si no se paga. Panel: vistas `cobro` / `pendientes` (cocina) / `vencidas`; órdenes sin plazo conservan el cobro en Listo. **1 dic:** `ordersEnabled()` usa F26 `GET /api/ordenes-alimentos/estado` (público); estado `no_recogido` y acción A03 (`resolveNotCollected`, merma/reintegro por partida); perfil → `MyFoodOrdersSection.tsx` (todos los estados, hora del club); rol **`barra`** (A04: `Role` incluye `barra`, `canCharge()` en `features/auth/types.ts`, `StaffOnly` en `app/auth.tsx` lo manda a `/admin/alimentos`, sin Carta/mostrador/cobro).
- **Portadas de página (F21, propuesta):** `src/features/portadas/api.ts` (`PORTADA_PAGES`, `usePortada`); `PageHero` (tono oscuro) aplica la portada según la ruta con velo `suave|normal|fuerte`; panel `/admin/portadas` (`AdminPortadasPage.tsx`, solo admin) en vista previa si la API da 404. Foto fija de Inicio: `public/img/hero-tirador.webp`. Fotos fijas (CC0, provisionales hasta tener las del club): `public/img/login-tirador.webp` (AuthShell), `eventos-grupo.webp` (EventosPage, eventos privados) y `actividad-*.webp` (`imageUrl` en `src/data/club.ts`; en modo API Nosotros → «¿Cómo quieres disparar hoy?» muestra los paquetes de `GET /api/paquetes` con esas fotos repartidas y `/reservar?paquete=<id>` preselecciona el paquete). Para cambiarlas basta reemplazar el archivo con el mismo nombre. Contrato en `docs/ROADMAP.md` (sección F21).
- **Pantallas «pendiente» (paso A10):** `src/features/pendiente/Pending.tsx` (`PendingPublicPage`, `PendingAdminPage`) en `/alimentos`, `/galeria`, `/membresias`, `/admin/eventos`, `/admin/alimentos`, `/admin/reservas`; contacto muestra canales directos y el newsletter se oculta; perfil (eventos, carta) con aviso. `/admin` (inicio) → `AdminInicioApi.tsx` con datos reales (incluye «Reservas de hoy» con `listReservationsByDate`). Listas del perfil paginadas con `src/lib/usePaged.ts` + `Pagination` (clase `.pager`). **Regla (14 dic):** toda lista larga muestra pocas filas y el resto en páginas; pie común `ListPager` (`@/components/ui`, rango «1–3 de N» + páginas). Ficha del cliente: 3 por página (`FICHA_PAGE`) en todo; reservas cargan más páginas de la API al avanzar (`goToReservationsPage`). `MinorsManager` y `RewardsPanel`: 3; `PackageStampsView` acepta `pageSize` (perfil 4, ficha 3).
- **Portada `/` (paso A11; rediseño 23 dic):** `src/pages/public/inicio/InicioPage.tsx` (propuesta 5, editorial: paleta propia solo en `InicioPage.module.css` (`.page`: #090909/#191919/#D50000/#F2F1EF), hero con franja de datos integrada, manifiesto, índice «¿Qué quieres hacer hoy?», galería de instalaciones, comunidad, paquetes (API), tienda, marcas, blog y visita; los bloques de la API se ocultan si no hay datos y se acomodan a 1 o varios; propuestas en `docs/disenos/`). **Fotos de la portada:** `src/data/inicioFotos.ts` + `InicioFoto.tsx` (`src: null` = marcador «Foto pendiente» con tamaño; las 6 de `public/img/inicio/` son fotos del club tomadas de pcpshooting.com). `BrandCarousel.tsx` (marquesina CSS, pausa al pasar el cursor/enfocar). Marcas: `src/features/marcas/api.ts` (contrato F17; si `/api/marcas` da 404 usa `src/data/brands.ts`) y panel `AdminMarcasApi.tsx` en Contenido → Marcas.
- **Idioma (28 dic):** español/inglés con Google Translate (como el GTranslate del sitio anterior): `src/features/idioma/translate.ts` (cookie `googtrans`, `loadTranslator` solo en inglés, `setLang` cambia sin recargar con respaldo de recarga, `onLangChange`, `patchDomForTranslation`, `NO_TRANSLATE_PATH` = páginas de Clip) + `LanguageSwitcher.tsx` (flotante en `PublicLayout`, `compactHidden` con `hideTabBar`) y botones en `SideMenu`. El panel nunca se traduce (`AdminLayout` recarga si llega traducido; `translate="no"`). Si se agrega un dominio de Google o una página de pago, revisar la CSP de `vercel.json`. Textos que cambian mientras se usa la página o que Google traduce mal: ponerlos con `useLang`/`tr` (`features/idioma/useLang.ts`, diccionario corto) y `translate="no"`; fechas con `localeOf(lang)`.
- **SEO:** datos por página en `src/app/seo.json`; `RouteSeo`/`JsonLd` en `src/app/seo.tsx`; `npm run build` ejecuta `scripts/prerender-seo.mjs` (HTML por página pública, `sitemap.xml`, `robots.txt`; artículos si `SEO_API_URL`). Las etiquetas prerender llevan `data-prerender` y `main.tsx` las quita al arrancar. El texto prerenderizado dentro de `#root` va oculto a la vista (evita el parpadeo antes de React); `index.html` trae el fondo en línea y `tokens.css` la fuente `Montserrat Fallback` (Arial con medidas ajustadas). Vercel: `cleanUrls` + rewrite a `/app`. Guía: `docs/SEO.md`. Nueva página pública → agregarla a `seo.json`.
- **Existencias y tallas (F08/F09/F11):** `features/tienda/api.ts` mapea `existencia`/`agotado`/`usaTallas`/`tallas` (`availableFor`, `firstAvailableSize`, `canBuy`, `cardData`); el carrito usa clave producto+talla, topa cantidades y recalcula con el evento `pcp:catalogo`; `POST /api/pedidos` envía `{ productoId, talla, cantidad }`. Panel: `usaTallas` solo en playeras (cambiarlo exige existencias en 0), movimientos con `talla`, `GET /api/inventario/{id}/tallas`. Contrato: `docs/TALLAS.md`.
- **Opciones por producto (F29, 1 dic):** `Product.optionName/options` (solo activas, precio = mínimo). En el carrito la opción va en `CartItem.size` (= id de la opción); helpers en `features/tienda/api.ts`: `hasVariants`, `variantChoices`, `variantLabel`, `variantNoun`, `priceFor`, `priceVaries`; `toPartidas` manda `opcionId` (sin talla). `ProductCard` usa `sizes` genérico (≤4 opciones) o `chooseOnPage`. Panel: `features/admin/ProductOptionsEditor.tsx` (`saveProductOptions`, lista completa + `version`), `addStock`/`registerMovement` con `optionId`, `getOptionStock` en Inventario. Contrato `docs/OPCIONES-PRODUCTO.md`.
- **Importar / Exportar productos (F30, 1 dic):** `src/features/admin/importacion/` (`csv.ts`, `woo.ts` formato WooCommerce → Markdown, `template.ts` fila AYUDA + `EJEMPLO-` ignoradas, `importer.ts`: `buildPlan` → `buildBatch` (lote JSON con opciones F29 y tipo F28) → `validateBatch` (soloValidar=true, automático) → `applyBatch` (soloValidar=false + `Idempotency-Key` por contenido; 422 = errores por fila) → `uploadPhotos` (SKU.jpg/SKU_2.jpg con los `productoId` definitivos) y `exportStoreCsv` con variaciones) + `pages/admin/AdminImportarProductos.tsx`. `apiPostEnvelope` en `lib/api.ts` para encabezados propios y 422 como datos. Marcas nuevas con `visibleEnCarrusel=false` (las crea la API). Contenido → Marcas separa Patrocinadores (`visibleEnCarrusel`) y Marcas de productos.
- **Tarjeta de fidelidad (F32):** el programa por visitas con QR (F32.1/F32.2) **se retiró del frontend el 9 dic**; solo queda la tarjeta por paquetes (ver «Tarjeta por paquetes»). `LoyaltyCard.tsx` sigue siendo la tarjeta visual.
- **Llegadas con QR (R06.1/R06.2 + F14, 2 dic, paquete H):** `src/features/llegadas/` (`api.ts`: `getReservationQr`, `readArrivalQr`, `getArrival`, `registerArrival` (con `qr` = llegada con QR; sin él = manual), `markNoShow`, `ATTENDANCE_BADGE`; `ReservationQr.tsx` en `ConfirmacionApi` (reserva pagada); `ArrivalPanel.tsx` en la ficha de `/admin/reservas`, sin bloque de fidelidad). Escáner `features/admin/QrScanner.tsx` (prop `fallback`; `onCode` estable). `estadoAsistencia` en reservas propias/administrativas/historial; `ultimaVisitaEnUtc` en Clientes. Admisión bloqueada por R06.3 (responsivas): el botón se deshabilita con `bloqueo`. Contrato `docs/LLEGADAS.md`.
- **Matrícula y menores (F32.3.1, 9 dic, paquete I):** `src/features/clientes/` (`api.ts`: `getMyPerson` (undefined = ruta no publicada, null = sin identidad), `saveMyBirth`, `listMyMinors`, `createMyMinor`, `updateMyMinor`, `findBeneficiary` (para J), asistidas `listTutorMinors`/`createTutorMinor`/`updateMinorAssisted`, `formatNumber`; `MinorsManager.tsx` compartido; `ClientMinors.tsx` en la ficha de Clientes). Perfil → `MyFamilySection.tsx` (`#familia`). `Client.number` desde `numeroCliente` de `/api/perfiles`. Matrícula = texto de 9 dígitos, identifica pero no autoriza. Contrato `docs/CLIENTES-PERSONAS.md`.
- **Beneficiarios y paquetes por persona (F32.3.2/F32.3.3, 9 dic, paquete J):** `Participant.quantity`/`beneficiary` (`mode` self|minor|other|none + `number`) en `features/reservas/reservasApi.ts` (`qtyOf`, `totalPackages`, `allAssigned`, `assignBeneficiaries(id, …, admin)`); POST manda `cantidadPaquetes`. Componente `features/reservas/components/BeneficiaryPicker.tsx` (+ `lockedName`) en `ReservarApiPage` (paso 3; preselecciona «Yo») y en el mostrador (`CounterBooking`, menores con `listTutorMinors`). PUT solo con el lote completo; si falla, la reserva se conserva (`assignOp`, «Reintentar asignación» / «Continuar sin números»). Total = precio × paquetes. Contratos `docs/BENEFICIARIOS-RESERVA.md`, `docs/UNIDADES-PAQUETES.md`.
- **Tarjeta por paquetes (F32.3.4, 9 dic, paquete K):** `src/features/fidelidad/paquetesApi.ts` (`getMyPackageStamps`, `getMinorPackageStamps`, `getClientPackageStamps`, `expiringSoon`, `STAMPS_FOR_REWARD`=10, `REWARD_NAME`), `PackageStampsView.tsx` (tarjeta + conteos + compras con vencimiento), `ClientPackageLoyalty.tsx` (ficha; ruta faltante → «pendiente»). `LoyaltyCard` acepta `unit="paquetes"` y `statusText`. Perfil `MyLoyaltySection`: tarjeta por paquetes (y la de cada menor); ruta faltante → «pendiente». `Client.personId` = `clienteId` de `/api/perfiles`. Configuración: `LoyaltyProgramSection` (estado activa/apagada). Sin premios/canje en la API: no inferir premios del saldo. Contrato `docs/SELLOS-PAQUETES.md`.
- **Patrón de listas del panel (14 dic, paquete O):** la lista ocupa todo el ancho; el detalle va en `AdminDrawer` (`features/admin/ui.tsx`: `<dialog>` lateral, pantalla completa en celular, `footer`, `headerActions`, `resetKey`). Fila u ojo = **Ver** (solo lectura, p. ej. `ProductView.tsx`), lápiz `IconPencil` = **Editar**, bote `IconTrash` (`tone="danger"`) = **Borrar** con `confirmDialog` (`lib/confirm.ts` + `ConfirmHost` en main.tsx; no usar `window.confirm`: desde el 14 dic no queda ninguno en el sitio). Al cerrar con cambios sin guardar se pregunta. Hecho en Productos (`AdminProductosApi.tsx`, `deleteProductFlow`), Clientes (Ver/Editar; `readOnly` en `ClientMinors`/`MinorsManager`/`ClientPackageLoyalty`/`RewardsPanel`; sin borrar: se desactiva) Pedidos (Ver/Gestionar; ✕ cancelar en pendientes), Paquetes (Ver/Editar; ✕ desactivar: sin DELETE) e Inventario (Ver con historial / Registrar movimiento; 🗑 solo consumibles; lista 25 por página), Eventos, Blog (`AdminContenidoApi`), Avisos y Marcas (tabla 10 por página; ✕ = archivar/ocultar, sin DELETE en la API), Réplicas no funcionales (🗑 `deleteProductFlow`), Categorías (árbol, ＋ tipo, 🗑 solo vacías), Alimentos/carta (`AdminAlimentosApi.tsx`, 🗑 solo Administrador) y Galería (`features/galeria/AdminGaleria.tsx`: tabla de álbumes, panel «Fotos» con `AlbumFotos`/`FotoEditor`, sin DELETE en la API). `.drawerBody > *` no se encoge (clases `facts`, `preLine`, `md`, `drawerHeadRow` en `AdminShared.module.css`). **Texto con formato:** `RichTextEditor` (`features/admin/RichTextEditor.tsx`, carga diferida de `RichTextEditorImpl.tsx`; TipTap 2.27.3 + tiptap-markdown 0.8.10) guarda Markdown; sin tachado ni código (la página pública no usa GFM). Usarlo para todo campo Markdown del panel. Header público: `container-fluid` solo en tienda ancha (`isWideStore` en `SiteHeader.tsx`).
- **Acciones con íconos en tablas (14 dic):** si la fila ya abre la ficha/editor, no usar «Ver ficha»/«Editar» en texto: `RowActions` + `IconAction` (`features/admin/ui.tsx`; `tone` whatsapp|primary, `href` o `onClick`, no propaga el clic a la fila). Usado en Clientes (WhatsApp, llamar, abrir), Productos (ver en tienda, editar), Réplicas no funcionales y Pedidos. Clientes en columnas separadas (Celular, N.º de cliente). Correo del cliente en `/admin/reservas`: `AdminReservation.clientEmail` ← `correoCliente` (publicado 15 dic; null = «Sin correo registrado»). Premios: `PackageStamps.rewardsEnabled/redeemEnabled` ← `premiosHabilitados/canjesHabilitados`; `RewardsPanel redeemEnabled` oculta «Canjear».
- **Premios y canje (F32.3.5, 13 dic, paquete M):** `src/features/fidelidad/premiosApi.ts` (`listMyRewards`, `listMinorRewards`, `listClientRewards` → `null` si la ruta no existe; `generateClientRewards` (Administrador); `redeemReward(id, input, staff)`), `RewardsPanel.tsx` (premios disponibles con «Canjear»: día/hora/1 línea, web = `getBookableDays(paquete, 1)`, personal = `getCounterAvailability` desde hoy; nacimientos del perfil o se piden; `idOperacion` estable por firma; 409 → recarga). Se muestra en `MyLoyaltySection` (titular y menores, `tutorBirth` = nacimiento propio) y `ClientPackageLoyalty` (canje asistido + «Generar premios pendientes»). `PackageStampsView` acepta `rewards`. Reservas con `esCanjePremio` → `FREE_REWARD_LABEL` («Canje / Gratis») en perfil, `ConfirmacionApi`, `/admin/reservas` (`AdminReservation.freeReward`) e inicio del panel. No se infiere disponibilidad del canje por los sellos: el servidor responde 409 si está apagado.
- **Pagos (9 dic):** **solo Clip** (Kevin descartó Mercado Pago). `features/pagos/ClipCheckout.tsx` (Kevin) en confirmación de reserva y pedido, activo con `VITE_CLIP_CHECKOUT_ENABLED` / `VITE_CLIP_ENVIRONMENT` / `VITE_CLIP_PUBLIC_KEY` (Vercel; en local no se cobra). Contrato `docs/CLIP-CHECKOUT.md`. Los componentes de Mercado Pago (`PaymentMethods`, etc.) quedan solo para el modo demo.
- **Rediseño de la tienda (9 dic):** portada `TiendaPage.tsx` = hero + ventajas + `CategoryCircles` («¿Qué estás buscando?», categorías principales; «Ver todo» junto a las flechas) + `ProductCarousel` (solo «Novedades»: 10 productos alternando categorías) en `features/tienda/components/` (`useHScroll`, `ShelfArrows`, `Shelf.module.css`, `ProductTile` + `TileGrid`). Catálogo con filtros a la izquierda: `pages/public/tienda/TiendaCatalogoPage.tsx` en `/tienda/todo` y `/tienda/:categoria[/:sub[/:marca]]` (marca en ruta → `?marca=`); filtros en la URL `q`, `marca` (coma), `precio`, `disponibles=1`, `orden`; celular/tableta: `<dialog>` desde abajo. `TiendaCategoriaPage` y `StoreNav` se retiraron; el panel de Categorías previsualiza con `CategoryCirclePreview`. Las tarjetas abren la ficha (sin «Agregar» en el listado). Slug reservado `todo`. Escritorio: «Ocultar filtros» (`pcp.tienda.ocultarFiltros` en localStorage). **A todo el ancho (14 dic):** portada y catálogo usan la clase global `container-fluid` (`styles/base.css`) y `PageHero fluid`; `TileGrid` = `auto-fill, minmax(240px, 1fr)` (caben más tarjetas al ensanchar; <1024 px siguen 2 columnas); carrusel 3/4/5/6 tarjetas por ancho (`Shelf.module.css`). F33 (13 dic): `Product.createdUtc` ← `creadoEnUtc`; `newestFirst` en `features/tienda/api.ts` (null al final, compara microsegundos) ordena «Novedades» y el orden «Lo más nuevo» (`orden=nuevos`). Carga continua: `features/tienda/components/InfiniteTiles.tsx` (tandas de 60 con IntersectionObserver; `key` = ruta + búsqueda para reiniciar; sin animación con `prefers-reduced-motion`).
- **Esqueletos de carga (29 nov):** `src/components/ui/Skeleton.tsx` (`Skeleton`, `ProductGridSkeleton`, `CategoryTilesSkeleton`, `ProductDetailSkeleton`, `CategoryPageSkeleton`, `MenuSkeleton`, `RifleListSkeleton`). Toda carga de producto que ve el cliente usa esqueleto con la forma del contenido, no `LoadingScreen` ni «Cargando…»: tienda, categoría, producto, inicio, catálogo de réplicas no funcionales y sus accesorios y carta de alimentos. Brillo desactivado con `prefers-reduced-motion`.
- **Alertas (toasts):** `src/lib/toast.ts` (`toast.success/error/info`) + `Toaster` montado en `main.tsx`. `src/lib/api.ts` muestra solo el aviso de cada acción que no sea GET (tabla `NOTICES`: `false` = sin aviso, p. ej. `/api/perfiles/yo`, apartados); un 404 sin mensaje o un 405 (ruta no publicada) muestra método y ruta; 502/503/504 muestran el mensaje de la API con su código. Posición: arriba a la derecha (celular: arriba, a todo el ancho). El contenedor es `popover="manual"` para verse encima de `AdminDrawer`/diálogos modales. **Un solo aviso por acción:** `FormAlert` verde ya no se pinta, se vuelve alerta y reemplaza al genérico de la API; un `FormAlert` de error justo tras una acción fallida también; los demás errores se quedan en pantalla. `FormAlert inline` = siempre visible en la pantalla (auth, contador, «pendiente», foto no guardada). Las acciones que no pasan por la API llaman a `toast` a mano.
- **Vista previa de producto (mejora 1, 27 nov):** `/tienda/producto/:sku` → `pages/public/tienda/ProductoPage.tsx` (galería, tallas obligatorias, cantidad, relacionados). **Celular (10 dic):** `.head` (marca, nombre, `subtitle`, precio) va arriba de la galería con `.info { display: contents }` + `order`; galería cuadrada a todo lo ancho con `.dots` y miniaturas horizontales; botones redondos; escritorio sin cambios. `productPath`/`getProductByCode`/`cachedProducts` en `features/tienda/api.ts`; `cart.add(product, size, quantity)`. Se abre desde `ProductCard` (`href`: toda la tarjeta es clicable con enlace extendido; los botones quedan encima), carrito y portada. Varias fotos: `Product.images` lee `imagenes[]` (F23, pendiente de backend).
- **Tienda por categorías y marcas (F24, prioridad 1 de backend, 27 nov):** `src/features/tienda/categoriasApi.ts` (público `getStoreCategories` → `null` si F24 no existe; panel CRUD + foto), `features/tienda/components/StoreNav.tsx` (`CategoryTiles`, `BrandTiles`), `pages/public/tienda/TiendaCategoriaPage.tsx` (`/tienda/:categoria` y `/tienda/:categoria/:marca`; marcas derivadas de los productos), `Product.storeCategory`/`brand`. Panel: `pages/admin/AdminCategoriasTienda.tsx` (pestaña «Categorías» en Productos), selects en el editor (`saveProduct(d, withTaxonomy)`), Marcas con `slug`/`visibleEnCarrusel`. Slugs reservados: carrito, checkout, pedido, producto. Contrato en `docs/ROADMAP.md` (sección F24). **F28 (1 dic):** `parentId` en `StoreCategory` (un nivel de «tipos»), helpers `rootsOf`/`childrenOf`/`treeOrder`/`categoryPath`/`categoryUrl`/`assignableCategories` en `categoriasApi.ts`; `Product.storeCategory.parent`; rutas `/tienda/:categoria/:sub` (tipo o marca) y `/tienda/:categoria/:sub/:marca`; productos solo en hojas; comparar categorías por id (slug de tipo único solo dentro de su principal).
- **Regla:** en modo API nunca datos simulados; lo que falta en la API se muestra como «pendiente» y se anota en `docs/ROADMAP.md` §8.
- **Pendiente (requiere login Supabase):** pedidos, membresías, perfiles, inventario y administración ya existen en la API pero exigen JWT; no se conectan hasta el paso 4b. Aún no hay endpoints de reservas, paquetes, disponibilidad, eventos ni alimentos (pedidos).

**Páginas informativas (paso 3):** Nosotros, Catálogo, Galería (con visor), Blog (filtros y búsqueda en la URL, `/blog/:slug`) y Contacto. Reglamento en `/reglamento` y Políticas de privacidad en `/privacidad` (22 dic; textos en `src/features/reglamento/contenido.ts` y `src/features/privacidad/contenido.ts`, plantilla común `src/features/legal/LegalPage.tsx`; `club.rulesHref`/`club.privacyHref` apuntan ahí; enlaces en la franja legal del footer). Los contenidos de ejemplo viven en `src/data/` (sustituir por API/datos del cliente). Formularios con React Hook Form + Zod (`src/features/contacto/`). Envíos simulados hasta que el backend publique `POST /api/contacto` y `POST /api/suscripciones` (propuesta pendiente de confirmar con él). Precios del catálogo de réplicas no funcionales y sus accesorios: `null` = "Por cotizar" hasta que el cliente los entregue.

Librerías sugeridas: React Router, TanStack Query (datos de la API), React Hook Form + Zod (formularios), Supabase JS (solo auth y subida de archivos), Tailwind o CSS Modules con los tokens. El carrito vive en un estado global (Zustand o Context) persistido en localStorage.

## 11. Orden de trabajo sugerido

1. Configurar el proyecto, los tokens de diseño, Montserrat, el layout público y el router con todas las rutas en blanco.
2. Componentes base de la sección 4.
3. Páginas informativas: nosotros, catálogo, galería, blog, contacto.
4. Auth con Supabase: login, registro, perfil y rutas protegidas.
5. Wizard de reservas con mapa de líneas (con datos simulados y luego la API).
6. Tienda, carrito y checkout (solo recolección).
7. Eventos y membresías; alimentos y bebidas.
8. Panel admin: layout, reservas con check-in QR, pedidos y productos; después inventario, paquetes, reportes, contenido y configuración.
9. Integración real con la API y Mercado Pago, pruebas en celular, publicación en Vercel.
