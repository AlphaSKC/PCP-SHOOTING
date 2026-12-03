# F32.3.1 · Matrículas y perfiles personales · 3 dic 2026

## Estado y alcance

Implementada la base de identidad personal: matrícula aleatoria y permanente para cada cuenta existente/nueva y para cada menor registrado por su tutor; perfiles privados de menores sin crear correos, contraseñas o usuarios de Supabase Auth. **Pendiente publicar API e integrar por Thiago; frontend sin cambios.**

Esta entrega **no** asigna todavía paquetes a estos beneficiarios ni adapta sellos/premios. El código anterior de fidelidad aún usa UsuarioId, QR y límite diario; F32.3.2 y siguientes deberán sustituirlo conforme a [las definiciones del 3 dic](FIDELIDAD.md). Registrar un menor no crea automáticamente su tarjeta de sellos actual ni acredita compras. No se amplían roles ni se habilita la admisión sin responsiva R06.3.

## Tres identificadores distintos

| Identificador | Uso |
| --- | --- |
| usuarioId | UUID de Supabase Auth/PerfilUsuario; identifica cuenta, sesión y permisos. Un menor vinculado no tiene este usuario propio. |
| id / clienteId | UUID de ClientePersona, distinto del UUID de cuenta; identifica al beneficiario adulto o menor. |
| numeroCliente | Matrícula **string de nueve dígitos**, por ejemplo `583194726`; primer dígito 1–9, sin secuencia visible. Sirve para localizar al beneficiario, no para autenticarlo ni autorizar gestiones. |

No enviar clienteId ni matrícula a rutas antiguas que requieren UsuarioId. Su adaptación es un bloque posterior. Cambiar nombre, rol o estado no cambia la matrícula; tampoco se vuelve a usar la de una persona desactivada. No hay endpoint para editar el número, transferir un menor entre tutores o borrar su identidad.

## Registro de adultos y tutor

La migración crea una identidad personal por cada PerfilUsuario existente, incluidos desactivados y personal, **sin inventar fechas de nacimiento**. Un trigger hace lo mismo al insertar nuevos perfiles por el flujo normal de registro, en la misma operación de base de datos. No crea cuentas Auth adicionales ni cambia sus roles. Los perfiles de personal pueden tener identidad personal sin recibir privilegios distintos.

GET `/api/perfiles/yo`, la consulta administrativa, listado y respuestas de edición de acceso añaden `numeroCliente` y `clienteId`; conservan los campos anteriores. No incluyen nacimiento ni menores. La consulta de identidad propia contiene el dato de nacimiento privado; antes de gestionar menores, el tutor debe completarlo y ser mayor de edad según la fecha local de **America/Cancun**. Es una fecha declarada por la cuenta, no una certificación de identidad ni una comprobación documental de tutela.

Cada menor tiene nombre, fecha de nacimiento, vínculo inmutable con TutorUsuarioId, matrícula/UUID propios, activo y versión. Su nombre y nacimiento se guardan en el perfil personal, sus futuros sellos se separarán de los del tutor. El vínculo no equivale a una responsiva firmada ni sustituye la evidencia legal pendiente. Crear un perfil de menor tampoco permite reservar por debajo de la edad mínima existente de actividad; esa regla permanece en reservas.

## Rutas personales

Todas exigen sesión y PerfilActivo, también comprobado en servicio; no-store. GET no crea registros. Nunca se confía en un TutorUsuarioId enviado en el cuerpo de una ruta personal: se usa el usuario de la sesión.

| Método/ruta | Uso |
| --- | --- |
| GET `/api/clientes/yo` | Datos de la identidad propia. 404 si aún no existe; con migración y registro normal se provisiona automáticamente. |
| PUT `/api/clientes/yo` | Completar/actualizar nacimiento adulto: idOperacion, version actual, nacimiento. Si aún no existe identidad, version=null; requiere PerfilUsuario activo previo. |
| GET `/api/clientes/yo/menores` | Lista propia paginada, incluidos desactivados, orden por nombre/UUID. pagina/tamanoPagina comunes; fuera de rango conserva total y devuelve elementos vacíos. |
| GET `/api/clientes/yo/menores/{id}` | Detalle de menor vinculado a esa cuenta; ajeno/inexistente devuelve 404, incluso si quien usa esta ruta personal es Administrador. |
| POST `/api/clientes/yo/menores` | Alta de menor con idOperacion, nombre y nacimiento. Tutor con fecha adulta previamente registrada. Responde 201. |
| PUT `/api/clientes/yo/menores/{id}` | Edita nombre/nacimiento y activo; exige idOperacion y version. No modifica matrícula ni tutor. |
| GET `/api/clientes/beneficiarios/{numero}` | Localización exacta por matrícula; solo datos mínimos de confirmación y únicamente beneficiarios activos con cuenta/tutor activos. |

Ejemplo de alta de menor:

```json
{ "idOperacion": "UUID nuevo", "nombre": "Nombre del menor", "nacimiento": "2020-06-01" }
```

Ejemplo de actualización:

```json
{ "idOperacion": "UUID nuevo", "version": "UUID de la consulta", "nombre": "Nombre corregido", "nacimiento": "2020-06-01", "activo": false }
```

Respuesta privada: `{ id, numeroCliente, tipo, nombre, nacimiento, usuarioId, tutorUsuarioId, activo, version, creadoEnUtc }`. Tipo textual Adulto/Menor; UsuarioId null para menor y TutorUsuarioId null para adulto. Nombre del adulto se obtiene de su perfil de cuenta actual. Activo combina el estado personal con el de la cuenta/tutor; desactivar al tutor oculta también a sus menores de la búsqueda de beneficiarios, sin borrar identidades.

Alta de menor exige nacimiento no futuro y edad inferior a 18; nombre 1–150 caracteres después de recortar espacios. Las edades usan el día del club. Cumplir 18 no elimina ni renumera al perfil. Un reintento de un alta ya confirmada devuelve su recibo incluso si se cumplió 18 entre solicitudes; un alta nueva de adulto como menor se rechaza. La transición a cuenta propia conservando identidad es trabajo posterior, no automática en este bloque.

## Búsqueda mínima y operación asistida

Buscar por matrícula devuelve solo `{ id, numeroCliente, tipo, nombre }`, sin nacimiento, correo, teléfono, tutor, roles ni historial. No existe búsqueda pública por nombre de menores ni un directorio abierto:

- Cualquier cuenta activa puede confirmar un adulto activo por matrícula exacta para la futura selección de beneficiarios.
- Para un menor, la búsqueda solo responde al tutor vinculado o Administrador/Recepción. Otro cliente o Barra recibe 404 aunque conozca la matrícula.
- El personal tiene que seguir usando su sesión y permisos para las gestiones; conocer el número no autoriza canjear premios ni editar personas.

Administrador y Recepción pueden ayudar desde rutas específicas, revalidadas en servicio. Barra no tiene estos permisos operativos; conserva únicamente las mismas acciones personales que cualquier titular sobre su propia familia.

| Método/ruta | Uso |
| --- | --- |
| GET `/api/clientes/administracion/tutores/{usuarioId}/menores` | Lista paginada del tutor indicado. |
| GET `/api/clientes/administracion/menores/{id}` | Consulta privada asistida. |
| POST `/api/clientes/administracion/tutores/{usuarioId}/menores` | Alta asistida para ese tutor existente y activo, con nacimiento adulto completado. |
| PUT `/api/clientes/administracion/menores/{id}` | Corrección/desactivación asistida, con la misma versión e idempotencia. |

Recepción no crea usuarios Auth con estas rutas ni modifica su acceso. Para un tutor nuevo, usar el registro de cuenta existente y que complete sus datos desde su sesión. Esta entrega no verifica documentos de tutela ni permite cambiar el tutor por un cuerpo de edición.

## Errores y reintentos

- 400: datos/formato inválidos, matrícula distinta de nueve dígitos, nombre vacío, nacimiento nulo/futuro o edad incorrecta, operación/versión vacíos cuando corresponda.
- 401/403: sin sesión o sin perfil/permisos activos.
- 404: identidad o menor inexistente/no accesible, beneficiario inactivo/no accesible.
- 409: versión antigua, clave reutilizada con otro cuerpo/actor o tutor sin datos adultos/cuenta activa.
- 503: no se pudo generar una matrícula única tras los intentos acotados; reintentar con la misma operación.

Cada escritura guarda un recibo JSONB con actor, destino, hash normalizado y resultado. Repetir el mismo idOperacion/cuerpo/actor devuelve **el resultado original**, aunque el perfil luego se haya editado. Otra acción/destino/cuerpo o actor con esa clave: 409. Usar GET para consultar el estado más reciente después de un replay.

Persona, versión, auditoría y recibo se guardan en una transacción Serializable; un fallo final revierte todo y no consume la clave. La matrícula usa aleatoriedad criptográfica y un índice único común para adultos/menores. Se prueba otro valor si está ocupado y se recupera también de una colisión detectada al guardar. La base impide modificar número, UUID o vínculos de una identidad existente; no se reciclan números mediante desactivación.

## Migración y límites de integración

**Migración `20261203214519_ClientesPersonalesYMenores` aplicada en Supabase.** Crea ClientesPersonas y OperacionesClientesPersonas privadas, con RLS y revocación de acceso directo anon/authenticated, índices únicos y FK Restrict. Incluye asignación de matrículas a cuentas anteriores y creación automática al registrar futuros perfiles, con funciones privadas y protección de permanencia. No añade menores reales ni inventa fechas de nacimiento, compras, tarjetas o sellos.

En identidades de cuentas previas, creadoEnUtc conserva la fecha del perfil original; **no usarla como fecha de lanzamiento de fidelidad ni para acreditar compras anteriores**. El lanzamiento y la transición de sellos se definirán por separado.

Thiago debe mostrar la matrícula como texto inmutable, permitir completar el nacimiento adulto y gestionar la familia con versiones/idOperacion estables. Esta base permite localizar futuros beneficiarios, pero **las rutas actuales de reservar/comprar aún no aceptan ese clienteId como nueva asignación de paquete**. No adaptar el frontend por inferencia hasta documentar el siguiente contrato de paquetes.

## Verificación

637 pruebas locales aprobadas, cero fallidas; 87 PostgreSQL omitidas en la suite general. Diecisiete casos nuevos cubren datos, colisión de matrícula, propiedad, privacidad, personal autorizado, desactivaciones, formato, versiones/reintentos y cumpleaños en hora del club. Una prueba PostgreSQL de migración, backfill/registro automático, RLS/funciones privadas, unicidad/permanencia, actualización de nombre y rollback del alta de menor al fallar el recibo, además de auditoría y ausencia de visitas/sellos. Solo usa esquema temporal verificado; no modifica menores ni compras reales. Concurrencia omitida por indicación de Kevin.
