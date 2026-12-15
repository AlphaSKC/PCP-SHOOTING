# F31 · Reporte básico de eventos · 2 dic 2026

**Ampliación del 15 dic:** `cupo` ya refleja la configuración comercial del evento, o `null` si sigue siendo informativo. El resto del CSV se conserva. [Eventos V1](EVENTOS-V1.md) agrega consulta administrativa de operación con personas pagadas/apartadas, asistencias e ingreso original, además de listados privados de inscripciones. No inferir esos indicadores desde una página del reporte informativo; no se agregó CSV financiero en esta versión.

`GET /api/reportes/eventos` requiere **Administrador activo**. Sin sesión devuelve 401; Cliente, Recepción, Barra e inactivo reciben 403, también al exportar. Mantiene `Cache-Control: no-store`. Es una consulta de los eventos informativos existentes: no crea eventos, inscripciones, llegadas, pagos ni cambios de auditoría.

## Consulta y filtros

```http
GET /api/reportes/eventos?desdeUtc=2026-12-01T05:00:00Z&hastaUtc=2027-01-01T05:00:00Z&estado=Publicado&pagina=1&tamanoPagina=20
Authorization: Bearer TOKEN_ADMINISTRADOR
```

- `desdeUtc` inclusivo y `hastaUtc` exclusivo sobre **InicioUtc del evento**, no su creación ni el solapamiento con el período. Un evento que comenzó antes del rango queda fuera aunque termine dentro. Acepta offsets y los compara en UTC; frontend convierte el período local del club a instantes con zona.
- `estado` opcional: Borrador, Publicado o Archivado. Sin estado se incluyen los tres, incluso eventos pasados o no visibles públicamente. No se filtra por el reloj actual.
- `pagina` desde 1 (predeterminado 1) y `tamanoPagina` entre 1 y 100 (predeterminado 20).
- `formato=json` predeterminado o `csv`. Fechas/tipos/estados inválidos, intervalo vacío/invertido o paginación fuera de rango: 400 ProblemDetails. Sin coincidencias: 200 con total 0 y lista vacía. Página fuera del conjunto: lista vacía conservando el total.

Orden: inicio descendente y UUID ascendente para desempatar. Mismos filtros para JSON y CSV.

## Respuesta

```json
{
  "datos": {
    "elementos": [
      {
        "id": "UUID del evento",
        "titulo": "Encuentro del club",
        "slug": "encuentro-del-club",
        "inicioUtc": "2026-12-10T15:00:00Z",
        "finUtc": "2026-12-10T17:00:00Z",
        "estado": "Publicado",
        "cupo": null
      }
    ],
    "total": 1,
    "pagina": 1,
    "tamanoPagina": 20
  },
  "importeConfirmado": null
}
```

Una fila por evento. `total` cuenta todos los eventos filtrados, no solo los de esa página. `cupo` es **null**, porque el modelo actual no define capacidad; no significa cero plazas ni agotado. JSON conserva el campo incluso nulo. `importeConfirmado` también es null: este reporte no registra ingresos. No se añaden campos de inscritos/asistentes con ceros inventados.

Los textos/fechas/estado son los datos actuales del evento; no se presenta como un corte histórico inmutable ni un reporte de ocupación/ventas. Cuando se implemente OQ-04 se ampliará con datos reales de cupos, inscripciones, asistencia y cobros. Esa ampliación permanece pendiente; el reporte informativo básico ya puede usarse sin esperar esas definiciones.

## CSV

Misma ruta con `formato=csv`; archivo **`reporte-eventos.csv`** con columnas:

`Id,Titulo,Slug,InicioUtc,FinUtc,Estado,Cupo`

Exporta **todo el conjunto filtrado**, ignorando la página solicitada; la paginación igualmente debe ser válida. Cupo se exporta como celda vacía. Máximo 10,000 eventos: si hay 10,001 o más se devuelve 400, nunca un archivo truncado. Usa el exportador común UTF-8 con fechas UTC, escape de separadores/comillas y neutralización de fórmulas de hoja de cálculo en títulos/slugs.

## Integración por Thiago y estado

1. Añadir `eventos` a los tipos/fuentes del panel de reportes y reemplazar el marcador «pendiente» por la consulta de esta ruta.
2. Mostrar título, slug, inicio, fin y estado; para cupo null usar «No definido» o un guion, sin contador de plazas disponibles.
3. Usar el total de eventos para el conjunto filtrado; no dibujar cobros, inscritos o asistencia con ceros de relleno. Los indicadores financieros quedan pendientes del módulo de inscripciones.
4. Exportar por la API con los mismos filtros y `formato=csv`; manejar 400 cuando sea necesario acotar fechas/estado.

**Backend implementado; pendiente publicar API e integrar por Thiago. Frontend sin modificaciones.** Sin migración, nuevas claves, cambios de Azure ni de alimentos. No se cargaron eventos reales para probarlo; la comprobación PostgreSQL usa un esquema aislado. El cliente aún debe definir las reglas de inscripción OQ-04 para el reporte comercial completo.
