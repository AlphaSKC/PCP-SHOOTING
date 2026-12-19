# F30 · Importación de productos por lote

## Ruta y permisos

`POST /api/administracion/productos/importacion?soloValidar=true|false`, exclusivamente Administrador activo. No recibe CSV ni descarga archivos: Thiago interpreta el CSV y envía JSON. Alcance: artículos de tienda, ropa y réplicas no funcionales y sus accesorios. Alimentos y consumibles mantienen su gestión específica.

`soloValidar` predetermina **true**. Valida todo el lote y responde 200 con errores por fila, sin crear categorías, marcas, productos, opciones, movimientos ni recibos. Es una comprobación del estado actual, no un apartado ni garantía de que el catálogo no cambie después.

Para aplicar, enviar `soloValidar=false` y encabezado **`Idempotency-Key: <UUID>`**. Generar una clave por lote y conservarla durante todos sus reintentos. Misma clave, usuario y contenido devuelve el resultado guardado, incluso si hubo ventas posteriores; no vuelve a ajustar inventario. Reutilizarla con otro contenido/usuario da 409. Un lote rechazado no consume su clave. Tras editar filas de un lote aplicado, generar una clave nueva.

Límites: 1–2,000 entradas, contando padres y opciones; hasta 100 opciones por producto; cuerpo máximo 32 MiB (el alojamiento puede imponer uno inferior). Un error de formato JSON/tipos da 400; validación de negocio al aplicar da **422** con el mismo sobre de resultados. Un conflicto durante el guardado da 409 y revierte todo; revalidar/reintentar. No se guardan filas válidas de un lote con errores.

## Cuerpo

```json
[
  {
    "fila": 2,
    "sku": "DECO-001",
    "nombre": "Escultura decorativa",
    "descripcion": "Pieza inerte",
    "notasMarkdown": "- Acabado mate\n- Uso decorativo",
    "categoriaProducto": 3,
    "precio": 250.00,
    "existencia": 5,
    "publicado": false,
    "categoria": "Decorativos",
    "subcategoria": "Colección",
    "marca": "Taller Ejemplo"
  },
  {
    "fila": 3,
    "sku": "PLAYERA-001",
    "nombre": "Playera negra",
    "categoriaProducto": 2,
    "categoria": "Ropa",
    "nombreOpcion": "Talla",
    "opciones": [
      { "sku": "PLAYERA-001-S", "valor": "S", "precio": 350.00, "existencia": 4 },
      { "sku": "PLAYERA-001-M", "valor": "M", "precio": 350.00, "existencia": 6 }
    ]
  }
]
```

`fila` es opcional: sin ella se usa la posición desde 1; si se indica debe ser positiva y única. SKU obligatorio, hasta 80 caracteres, se recorta y compara exactamente como en F29 (distingue mayúsculas). Nombre obligatorio hasta 200. No repetir SKU entre padres/opciones del mismo lote. Un SKU de opción no se convierte en padre ni cambia de propietario.

| Campo | Comportamiento |
| --- | --- |
| `categoriaProducto` | Enum interno 0 SinClasificar, 2 Playera, 3 ReplicaDecorativa. Omitido conserva el anterior; nuevos usan 0. No es la categoría de navegación. |
| `categoria`, `subcategoria` | Nombre, slug o UUID. `categoria` identifica una raíz; subcategoría se resuelve **dentro de esa raíz**. Omitir/dejar en blanco conserva la asignación actual. Para cambiar a la raíz enviar categoría explícita sin tipo, siempre que sea hoja. |
| `marca` | Nombre, slug o UUID. Omitida/en blanco conserva la anterior. |
| `descripcion`, `notasMarkdown` | Null/omitido conserva; cadena vacía limpia. Máximos 4,000 y 10,000 caracteres. |
| `publicado`, `esVendible` | Omitidos conservan el valor; nuevos son borradores y vendibles. No se publica automáticamente el catálogo importado. |
| `precio` | Decimal de hasta dos decimales, máximo 9,999,999,999.99. Omitido conserva; vendibles simples requieren precio positivo. En opciones se deriva del mínimo activo, o mínimo total si todas están inactivas, como F29. |
| `existencia` | Saldo objetivo entero 0–2,147,483,647; omitido/null conserva el saldo (nuevos empiezan en cero). No es una entrada adicional. |
| `nombreOpcion`, `opciones` | Lista completa de opciones por SKU. Omitir ambos conserva su configuración. Nombre hasta 40, valor hasta 60, precio positivo por opción, orden según lista; `activa` omitida conserva, o true para nueva. |

Categorías/marcas existentes conservan IDs, visibilidad, nombres, slugs, imágenes y versiones. Los nombres se buscan sin diferencias de acentos/mayúsculas; si son ambiguos se exige ID/slug. Al crearlas se genera un slug estable; colisiones o slugs reservados se reportan, sin adivinar otro destino. Categorías nuevas activas; marcas nuevas activas con **`visibleEnCarrusel=false`**. Nunca se importan logos.

No se asignan productos a una rama con hijas. Para añadir un tipo a una raíz que actualmente tiene productos directos, incluir **todos esos productos** en el lote y trasladarlos a hojas; si queda alguno fuera se rechaza. El servicio desvincula temporalmente esas asignaciones dentro de la misma transacción, crea los tipos y aplica sus asignaciones finales. Ningún estado intermedio queda confirmado ni visible fuera de esa transacción.

## Opciones, saldos e historial

En productos con opciones enviar existencias por opción; no en el padre. Se crea **un movimiento Ajuste por selección cuyo saldo cambie**, con el UUID del lote en su motivo; delta cero no crea movimiento. Las tallas clásicas siguen funcionando, pero sus saldos no se importan agregados: usar inventario por talla o convertir explícitamente a opciones.

Convertir simple/tallas a opciones exige cada saldo previo en cero y ningún pedido pendiente. No se reparte stock automáticamente. Una opción con cualquier movimiento o detalle de pedido no se elimina: incluirla con `activa=false`. Enviar `nombreOpcion:null, opciones:[]` vuelve a simple solo si se pueden quitar todas las opciones. Omitir la lista conserva opciones e IDs. Pedidos/precios históricos no se reescriben.

Se conservan imágenes principal/galería, especificaciones, stock mínimo y campos no incluidos en el contrato. Fotografías se gestionan después por F23; este endpoint no recibe rutas ni URLs, no descarga imágenes y no llama a Storage ni Mercado Pago. Campos desconocidos de JSON no incorporan capacidades adicionales.

## Respuesta

```json
{
  "soloValidar": true,
  "valido": true,
  "aplicado": false,
  "total": 1,
  "idLote": null,
  "filas": [
    { "fila": 2, "sku": "DECO-001", "resultado": "creado", "mensaje": "Fila válida; aún no aplicada.", "productoId": null }
  ]
}
```

`resultado`: `creado`, `actualizado` o `error`. En preview y lotes rechazados las etiquetas creado/actualizado indican **acciones previstas**, no guardadas. `productoId` solo se devuelve para registros existentes o después de aplicar. Al éxito: `soloValidar:false, valido:true, aplicado:true, idLote:<UUID>` y todos los IDs definitivos.

La transacción Serializable incluye categorías, marcas, productos, opciones, ajustes, auditoría y recibo. La tabla privada `LotesImportacionProductos` conserva actor, hash SHA-256 del cuerpo interpretado y respuesta JSONB. Migración `20261130175155_ImportacionMasivaProductos`; RLS habilitada y acceso revocado a anon/authenticated. No requiere secretos ni buckets adicionales. No borrar recibos para permitir reintentos antiguos.

Frontend pendiente por Thiago: reemplazar las llamadas fila por fila del importador por preview, mostrar errores, y aplicar el mismo JSON con una clave de lote. El backend ya valida nuevamente al aplicar. El flujo de fotos por SKU sigue separado. No se modifica el importador en este trabajo.

## Flujo de la pantalla y fotografías por SKU

El **importador** es la pantalla del frontend en Panel → Productos → Importar / Exportar. El administrador selecciona el CSV y las fotografías como archivos separados; la API no recibe una carpeta ni interpreta el CSV. El soporte actual de lectura es CSV: un archivo Excel `.xlsx` debe exportarse a CSV antes de usar esa pantalla.

Las fotos se preparan identificadas por el SKU del producto padre:

```text
Fotografías/
  DECO-001.jpg       → principal de DECO-001
  DECO-001_2.jpg     → segunda foto de DECO-001
  DECO-001_3.png     → tercera foto de DECO-001
  PLAYERA-002.webp  → principal de PLAYERA-002
```

JPG, PNG o WebP, máximo 5 MiB por archivo y ocho fotos por producto. La galería es del producto padre; no hay galería independiente por opción. El frontend interpreta los nombres para emparejar SKU y fotos; el backend recibe el ID definitivo del producto, no deduce la relación por el nombre del archivo. El CSV puede importar productos sin fotos; para publicarlos después, completar/revisar sus datos e imágenes.

1. **Seleccionar y preparar:** el frontend lee el CSV, identifica productos/opciones y relaciona las fotografías seleccionadas con sus SKU. Presenta una vista previa; las fotos sin correspondencia deben mostrarse para revisión, sin asignarlas arbitrariamente.
2. **Validar datos:** enviar el JSON normalizado a `POST /api/administracion/productos/importacion?soloValidar=true`, con sesión de Administrador. No enviar archivos en esta llamada. Mostrar los errores por fila; aún no se guarda el lote.
3. **Aplicar datos:** tras la confirmación del administrador, enviar el mismo JSON a `POST /api/administracion/productos/importacion?soloValidar=false` con `Idempotency-Key: <UUID del lote>`. Conservar esa clave si se reintenta. Solo continuar con las fotos cuando la respuesta indique `aplicado:true`; cada resultado incluye el SKU y `productoId` definitivo.
4. **Subir fotografías:** para cada SKU emparejado, usar su `productoId` en `POST /api/productos/{id}/imagen`, con `multipart/form-data`: `archivo` e `idOperacion` UUID. La primera foto usa la modalidad principal (`agregar` ausente/false); las siguientes añaden `agregar=true`. El backend guarda el archivo en Supabase Storage y su asociación con el producto. Conservar el mismo `idOperacion`, archivo y modalidad al reintentar una carga.
5. **Consultar y mostrar resultado:** recargar los productos/galerías y presentar por separado el resultado del lote de datos y las fotografías pendientes o fallidas. Si el producto ya tiene fotos, el importador actual las conserva y omite sus nuevas fotos; cualquier cambio de esa política corresponde a una decisión explícita en frontend, no a reemplazarlas silenciosamente.

**Datos y fotos son dos fases separadas.** El todo-o-nada de F30 cubre los datos del lote y su inventario, no las cargas posteriores a Storage. Si falla una fotografía, los productos ya guardados permanecen; reintentar esa carga, sin borrar productos ni repetir ajustes. Fotos faltantes se pueden agregar después desde el editor/galería F23. Ver [contrato de galería](PRODUCTOS-GALERIA.md).

Estado: el frontend actual todavía usa las rutas individuales para los datos; la asociación de archivos por SKU y su carga ya están contempladas. Thiago debe conectar la validación/aplicación F30 y adaptar el resumen/reintentos a estas dos fases. Esta documentación no indica que esa integración ya esté realizada.
