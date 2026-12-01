# A04 · Rol Barra · 1 dic 2026

Cuarto rol: **`Barra = 3`** en persistencia; se devuelve **`"Barra"`** como texto en JSON, igual que Cliente/Administrador/Recepcion. La sesión sigue siendo Supabase Auth con JWT validado. Los permisos se obtienen del perfil activo en PostgreSQL; no se confía en roles de user_metadata ni en claims de rol enviados por el cliente.

## Asignación y sesión

Un Administrador activo asigna Barra a una cuenta/perfil ya registrado mediante la ruta existente:

```http
PATCH /api/perfiles/{id}/acceso
Authorization: Bearer TOKEN_ADMINISTRADOR
Content-Type: application/json

{ "rol": "Barra", "activo": true }
```

No crea cuentas de Supabase ni requiere contraseñas del empleado. La cuenta empieza como Cliente y se asigna explícitamente por Administración; el registro propio no concede privilegios. Barra no puede cambiar roles, activarse ni gestionar otros perfiles. Se conserva la protección que exige otro administrador para modificar el acceso propio del administrador.

`GET /api/usuarios/yo` devuelve `{ "id": "UUID", "rol": "Barra" }`; `GET /api/perfiles/yo` también devuelve el rol textual del perfil. La API vuelve a comprobar rol/estado en cada solicitud: degradar/desactivar un perfil retira el acceso operativo con el mismo JWT. Frontend debe refrescar perfil/permisos y manejar 403; no usar metadatos de Supabase como autoridad de roles ni considerar logout como única forma de revocar acceso.

## Permisos de trabajo

| Acción | Barra |
| --- | --- |
| GET `/api/administracion/ordenes-alimentos` y `/{id}` | Sí: bandeja y detalle operativo. |
| POST `/{id}/estado` (EnPreparacion/Listo) | Sí, respetando secuencia y versión. |
| POST `/{id}/entrega` | Sí, solo Listo con pago completo ya confirmado; no registra cobro. |
| POST `/{id}/no-recogido` | Sí, con todas las partidas/motivo/versión; merma o reintegración de A03. |
| POST `/api/administracion/ordenes-alimentos` | **No**: alta de mostrador conserva Administrador/Recepción. |
| POST `/{id}/cobro` | **No**: Administrador/Recepción registran el cobro. |
| Ajustar inventario o crear/editar/eliminar alimentos/productos/imágenes | **No**. Merma/reintegración solo mediante la resolución validada de una orden. |
| Pedidos generales, pagos, reservas de mostrador, directorio/roles de usuarios, configuración, reportes | **No** al acceso administrativo de esas áreas. |

Las rutas `/{id}` de la tabla pertenecen a `/api/administracion/ordenes-alimentos`. Administrador y Recepción conservan sus permisos previos. La nueva política **OperacionAlimentos** abre solo este controlador a los tres roles; alta de mostrador/cobro siguen requiriendo adicionalmente **OperacionPedidos**, que no incluye Barra. El servicio comprueba de nuevo el rol: saltarse el controlador o repetir una operación no habilita cobros/mostrador para Barra.

Las acciones personales existentes de cualquier perfil activo (su perfil, órdenes propias y consultas públicas) conservan sus reglas; no conceden capacidad de actuar por otros clientes. Por ejemplo, Barra puede hacer una compra para sí mediante la ruta personal, pero no un alta de mostrador para otra persona. El catálogo público sigue siendo público.

## Pago, datos y operación

La bandeja permite conocer total, estado del pago y método para coordinar la entrega, pero **`referenciaCobro` se devuelve null a Barra** en consultas, mutaciones y reintentos de creación. No habilita acceso a referencias bancarias ni a reportes de pagos. Los demás roles mantienen la respuesta previa.

Barra puede ver fecha/motivo/actor del cierre operativo A03. Su propia resolución queda atribuida a su perfil en el registro y auditoría. Entregar no cobra ni omite el pago: si no está confirmado responde 409 y debe intervenir Recepción/Administración. Versiones e idOperacion siguen siendo obligatorios para todas las mutaciones; conservar el cuerpo original y la clave al reintentar.

El módulo **sigue desactivado**: lecturas operativas autorizadas disponibles; mutaciones permitidas responden 503 hasta habilitarlo. Las acciones prohibidas de Barra permanecen 403 aunque el módulo esté apagado. Perfil inactivo o rol insuficiente: 403; sin sesión: 401. No se activó A01 ni se cambió Azure/User Secrets.

## Para Thiago

1. Incorporar `Barra` a los tipos y selector de roles administrativo, usando el PATCH existente para un perfil registrado.
2. Dirigir ese rol al tablero de pedidos de alimentos y permitir únicamente esa sección administrativa. Conservar gestión de sesión/perfil propio.
3. Mostrar preparación, Listo, entrega y resolución de no recogidos; ocultar alta de mostrador, cobro, edición de carta/inventario y menús de otras áreas.
4. Manejar 403 tras cambio de rol/desactivación, y 503 con el módulo apagado. No interpretar referenciaCobro null como falta de pago: usar estadoPago.
5. Conectar merma/reintegración según [A03](NO-RECOGIDOS-ALIMENTOS.md) y recargar versiones/saldos tras operar. El frontend no determina permisos del servidor ni genera movimientos de stock por separado.

**Frontend sin modificaciones en esta entrega.** Pendiente publicar API y comprobar con una cuenta real de Barra después de asignarla. No se creó ni reasignó una cuenta real para este desarrollo.

## Persistencia y límites

Migración **`20261201160747_RolBarraAlimentos` aplicada en Supabase**: amplía CK_Perfil_Rol a 0/1/2/3. Conserva valores anteriores y no asigna Barra automáticamente. No añade tablas, secretos, permisos de Storage ni cambios de JWT/JWKS. Las funciones/políticas de carga existentes mantienen sus roles previos; Barra no puede subir imágenes directamente. Para revertir la restricción antigua sería necesario reasignar explícitamente cualquier perfil con rol 3; no se degrada automáticamente a nadie.

Faltantes en órdenes aceptadas/pagadas, interpretación del horario, integración de pago online y validación conjunta/publicación conservan su estado pendiente. Tener el rol no equivale a dar por habilitado ni completo el módulo comercial de alimentos.
