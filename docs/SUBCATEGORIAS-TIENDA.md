# F28 · Subcategorías de tienda

Backend implementado el 30 nov 2026 para la jerarquía **categoría → tipo → marca**. Se permite un solo nivel de tipos. La categoría interna de producto (alimento, playera, decorativo, consumible…) y las marcas siguen siendo independientes; este bloque no altera precios, variantes ni inventario.

## Crear, editar y consultar

Se reutilizan las rutas de [F24](TIENDA-CATEGORIAS.md):

- GET `/api/tienda/categorias`: arreglo plano de categorías efectivamente visibles, con `categoriaPadreId` (null para raíces).
- GET `/api/administracion/tienda/categorias`: todas, con `categoriaPadreId`, `activa`, `visible` efectiva y `version`.
- POST/PUT `/api/administracion/tienda/categorias[/{id}]`: acepta `categoriaPadreId` opcional, además de los campos anteriores.
- DELETE y carga de imagen conservan sus rutas y permisos de Administrador activo.

Ejemplo de tipo (UUID ilustrativos; usar los obtenidos de la API):

```json
{
  "nombre": "Colección",
  "slug": "coleccion",
  "categoriaPadreId": "uuid-de-la-raiz",
  "descripcion": "Artículos de esta colección",
  "orden": 0,
  "activa": true,
  "version": "uuid-de-la-version-del-tipo-al-editar"
}
```

En POST sin padre se crea una raíz. En PUT **omitir el campo conserva el padre existente**, para no mover tipos al usar un cliente anterior. Enviar `null` explícitamente convierte el tipo en raíz si cumple las reglas y no duplica un slug de raíz. Al editar se usa la versión de la categoría modificada, no la del padre. Se conserva el UUID al moverla.

Los slugs son únicos entre raíces y, para las hijas, dentro de su propio padre. Dos raíces diferentes pueden tener un tipo `coleccion`. No se repite ese slug dos veces bajo la misma raíz. Siguen vigentes formato, límites y slugs reservados de F24. Versiones obsoletas o slugs duplicados en su ámbito devuelven 409; versión ausente al editar, padre desconocido/vacío, autorreferencia o intento de usar una hija como padre devuelven 400.

Listas públicas: raíces primero; luego tipos, ordenados por orden, nombre y UUID. Reconstruir el árbol con `categoriaPadreId`, no con el slug suelto. Cada tipo conserva su propia imagen; moverlo no cambia su ruta de Storage ni requiere subirla de nuevo.

## Categoría final y conservación de datos

Los productos se asignan a una **hoja**, mediante el `categoriaTiendaId` existente. Una raíz sin tipos es una hoja válida; una raíz con hijas no admite productos directos (409). No se añade una segunda asociación de producto a padre: se obtiene desde la hoja.

Antes de añadir hijas a una raíz que ya tenga productos hay que reasignarlos a una hoja o quitar temporalmente su categoría. Para preparar la estructura sin perder asociaciones se puede crear una categoría final como raíz temporal, mover allí los productos y después ubicarla bajo el padre ya vacío. No se inventa un tipo genérico ni se mueven productos automáticamente.

Se permite mover una hoja a otra raíz. No se permiten nietas, ciclos, autorreferencias ni convertir una raíz con hijas en hija. No se puede borrar una categoría con productos o con hijas, aunque estén ocultos. Mover/eliminar antes esas relaciones o desactivar la categoría; no hay cascadas.

La migración deja **todas las categorías existentes como raíces** y conserva sus IDs, slugs, versiones, imágenes y productos asignados. No crea categorías/tipos de ejemplo ni importa el CSV del cliente.

## Visibilidad y conteos

Un tipo es público solo si `activa=true` tanto en él como en su padre. Ocultar el padre oculta su familia en las categorías/filtros públicos y sus referencias; no cambia el valor propio de `activa` de las hijas. Al volver a mostrar el padre reaparecen únicamente las hijas que sigan activas. Administración expone `visible` para distinguir ese resultado del estado propio.

Se conserva la semántica anterior de F24: **ocultar la categoría no desactiva los productos**. Un artículo con `activo=true` puede seguir apareciendo en el catálogo general o por SKU, con `categoriaTienda=null` si su categoría/antecesor está oculto. Para retirar el artículo del público se usa su estado de producto. Los filtros públicos de categorías ocultas no devuelven esos artículos.

`cantidadProductos` de una raíz suma sus hojas hijas; de una hoja cuenta sus asignados. Público cuenta artículos activos/vendibles/con precio, excluye consumibles internos y ramas ocultas; agotado no equivale a oculto. Administración cuenta todos los asignados de la familia, incluidos ocultos y no vendibles. No son cantidades de stock ni de variantes.

## Catálogo y filtros

Ejemplo:

```text
GET /api/productos?categoriaTienda=decorativos
GET /api/productos?categoriaTienda=decorativos&subcategoria=coleccion
GET /api/productos?categoriaTienda=decorativos&subcategoria=coleccion&marca=marca-ejemplo
```

`categoriaTienda` identifica siempre una raíz y devuelve sus productos finales, incluidas las hijas visibles. `subcategoria` identifica un tipo **dentro de esa raíz** y requiere `categoriaTienda`; si falta el padre devuelve 400. No se infiere una subcategoría solo por su slug. Una combinación inexistente/oculta devuelve 200 con conjunto vacío. Los slugs siguen admitiendo hasta 60 caracteres y formato de F24.

GET `/api/administracion/productos` acepta la misma combinación y conserva categorías ocultas para su gestión. La marca se sigue obteniendo de los productos filtrados y no se crea otra tabla de asignación categoría-marca.

GET `/api/productos` y GET `/api/productos/{sku}` devuelven la referencia de la hoja con padre:

```json
{
  "categoriaTienda": {
    "id": "uuid-tipo",
    "nombre": "Colección",
    "slug": "coleccion",
    "padre": { "id": "uuid-raiz", "nombre": "Decorativos", "slug": "decorativos", "padre": null }
  }
}
```

En una raíz la referencia lleva `padre=null`; si no es visible, la referencia completa es null. El listado de gestión conserva `categoriaTiendaId` para el editor. Los campos de marca, imágenes, opciones F29, precios y paginación se mantienen.

## Persistencia y publicación

Migración **`20261130171729_SubcategoriasTienda` aplicada en Supabase**. Añade FK de padre Restrict, comprobación de autorreferencia e índices únicos por ámbito. Guardar/mover/eliminar usa transacciones SERIALIZABLE y auditoría. Un control privado de jerarquía serializa los cambios estructurales en base de datos, incluyendo asignaciones de productos, para impedir insertar nietas o productos en una rama fuera de las validaciones del servicio. RLS y permisos directos revocados para `anon`/`authenticated`; no requiere nuevos secretos ni bucket.

No se cambió el frontend ni se publicó la API desde esta sesión. Thiago debe conectar padre/tipo en el editor/importador, filtrar las raíces para sus botones principales y usar ambos slugs al consultar un tipo. Resolver equivalencias por `(categoriaPadreId, slug)`; no buscar un tipo solo por slug. F30 sigue pendiente para importar lotes transaccionalmente.

Revertir la migración exige mover/eliminar antes las subcategorías: no se aplana automáticamente una jerarquía ni se renombran slugs al volver al esquema anterior.
