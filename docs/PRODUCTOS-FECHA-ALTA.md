# F33 · Fecha de alta de productos · 10 dic 2026

Backend en `dev`, migración aplicada en Supabase; API por publicar e integración frontend por Thiago. Se agrega `creadoEnUtc` como campo de lectura en:

- `GET /api/productos` (`ProductoCatalogo`, en cada elemento).
- `GET /api/productos/{sku}` (ficha).
- `GET /api/administracion/productos` (gestión).

Es una fecha ISO 8601 UTC, por ejemplo `2026-12-10T18:00:00Z`, o `null` si no se puede recuperar la fecha histórica. No es fecha de última edición ni fecha de publicación.

Las altas individuales y masivas obtienen la fecha del servidor al guardar. Cambios de nombre, precio, visibilidad, imágenes, stock o una nueva importación del mismo producto no la reinician. El contrato de escritura e importación no acepta establecer la fecha desde frontend. No se modifica el orden alfabético, paginación ni filtros existentes de la API.

## Integración de Thiago

El carrusel «Novedades» puede ordenar los productos recibidos por `creadoEnUtc` descendente, dejando los `null` al final y conservando un desempate estable. No tratar `null` como fecha de hoy. Ordenar una sola página no equivale a ordenar todo el catálogo: este bloque agrega el campo solicitado, no un filtro/orden nuevo en servidor. Frontend sin cambios en esta entrega.

## Persistencia

Migración `20261210184621_FechaAltaProductos`: columna nullable `timestamp with time zone`. Para productos existentes recupera la primera auditoría `Entidad=Producto`, `Accion=Added`; cuando falta evidencia conserva `null`. El default de nuevas inserciones se instala después del backfill, evitando marcar el catálogo anterior como nuevo el día de la migración. Trigger protege la fecha contra actualizaciones y asigna una fecha a inserciones sin ella.

La migración vacía las restricciones diferidas después del backfill y antes de instalar el default/trigger para convivir con la sincronización de galería existente. Verificada dentro de una transacción PostgreSQL con trigger diferido.

No se requieren variables nuevas en Azure o Vercel. Publicar la API y conectar el campo desde frontend. No se modifican fechas de pedidos/pagos ni se reimportan productos.
