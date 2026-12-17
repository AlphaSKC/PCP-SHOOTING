# CARTAQ · primera versión · 15 dic 2026

Reglas propuestas por el equipo y **autorizadas por Kevin el 15 dic**, para entregar una primera versión sin esperar nuevas respuestas. No se atribuyen al cliente. Esta guía sustituye las limitaciones de activación/Sandbox/renovación vencida del [contrato inicial](CARTAQ-CONTRATACION.md); conserva sus rutas de contratación/pago e idempotencia.

## Reglas vigentes

- Plan personal anual. Alta: inscripción única $3,000 + anualidad $9,000 = $12,000 MXN. Renovación: $9,000; no vuelve a cobrar inscripción cubierta.
- Documentos revisados **presencialmente**, según la lista del intro CARTAQ. Administrador o Recepción aprueba cada contratación con fecha y actor; no se suben fotografías, INE ni antecedentes al sitio. La aprobación es inmutable. Antes de aprobar se deben verificar los documentos completos y, para menores, la representación del tutor.
- Se puede crear la contratación antes de la visita, pero **no iniciar un cargo nuevo sin revisión aprobada**. El pago confirmado por consulta privada de Clip activa el contrato (`Activada`). Rechazos y pendientes no activan beneficios; webhook y conciliación mantienen el mismo flujo.
- Alta: desde el día local de aprobación del pago (America/Cancun), por un año calendario, fin exclusivo. Renovación anticipada: desde el fin anterior. Si ya venció, desde el nuevo pago; sin cobro de periodos vencidos ni inscripción repetida.
- Un menor es beneficiario personal, su tutor paga. La membresía del menor no activa una membresía para el tutor ni para hermanos. Sin beneficios para acompañantes: utilizan paquetes ordinarios; no se aplica el importe ambiguo de $250.
- Recarga: socio paga 50% de la tarifa base configurada. Base y unidad inicialmente vacías; no se inventa tarifa ni se ofrecen cargos en línea. Administrador puede configurar o vaciar ambos campos juntos. Precio socio redondeado a dos decimales, mitades hacia arriba.
- Sin débitos recurrentes, cambios de inventario ni sellos de fidelidad por pagar CARTAQ. Las tarifas ordinarias de paquetes y el registro técnico del equipo propio no se cambian automáticamente en este bloque.

## Flujo para Thiago

La [tarifa CARTAQ de reservas B01](UNIDADES-PAQUETES.md#tarifa-cartaq-por-beneficiario) se aplica al asignar cada beneficiario según la fecha local de la actividad y el entorno de Clip. Las vigencias históricas requieren regularización en ese entorno para aplicar la tarifa en reservas.

El flujo [B02 de equipo propio](EQUIPO-PROPIO-CARTAQ.md) requiere aprobación presencial por visita cuando se declara equipo y utiliza el mismo criterio de vigencia que B01.

El [historial unificado B04](REPORTES-CARTAQ.md) reúne las vigencias históricas y las contrataciones V1 de la cuenta. El reporte administrativo identifica los vínculos con regularizaciones y distingue los cobros V1 confirmados de los pagos históricos relacionados con tienda.

1. Cotizar y crear contratación como en [el contrato inicial](CARTAQ-CONTRATACION.md).
2. Mostrar «Pendiente de revisión presencial» si `revisionAprobadaEnUtc` es `null`; ocultar o deshabilitar pago. El backend devuelve 409 si se intenta cobrar sin revisión.
3. Personal revisa documentos y llama `POST /api/administracion/cartaq/contrataciones/{id}/revision` con `{ "version": "VERSION_ACTUAL" }`. Responde la contratación con `revisionAprobadaEnUtc`, `revisadoPorId` y **una versión nueva**. Usar esa versión en el pago.
4. Titular/tutor paga en `/api/cartaq/{id}/checkout/clip`, reutilizando SDK/3DS/polling. La aprobación privada del proveedor actualiza pago, contrato y vigencia en una transacción.
5. Refrescar contrato después de `aplicado=true`. `estado="Activada"` confirma la activación; los campos `inicioPropuesto` y `finPropuestoExclusivo` conservan sus nombres por compatibilidad, pero en este estado son las fechas efectivas del periodo. Una renovación anticipada puede tener comienzo futuro: no indicar «vigente hoy» solo por el estado Activada.
6. Consultar vigencia del beneficiario mediante `GET /api/cartaq/beneficiarios/{clientePersonaId}/vigencia`. Titular/tutor, Administrador y Recepción autorizados; perfil ajeno/inactivo 404. Usa el día actual del club; responde `{ id, inicioVigencia, finVigenciaExclusivo }` o 204 sin vigencia. La consulta anterior `GET /api/membresias/vigente?fechaLocal=AAAA-MM-DD` incorpora contrataciones activadas del adulto, sin confundir las de sus menores.

`revisionAprobadaEnUtc` no significa pago recibido. `PagadaPendienteActivacion` sigue representando contratos de la entrega anterior sin revisión. El personal puede revisarlos por la misma ruta: activa el periodo ya cobrado sin cobrar de nuevo ni reiniciar fechas. `PagadaPendienteDefinicion` se conserva para cobros sin fecha válida de aprobación; necesita revisión técnica y no se activa inventando una fecha. Es un caso excepcional, no una definición pendiente del cliente.

## Regularizar membresías anteriores

Solo Administrador:

```http
POST /api/administracion/cartaq/clientes/{clientePersonaId}/regularizacion
```

```json
{
  "idOperacion": "UUID_ESTABLE",
  "inscripcionCubierta": true,
  "motivo": "Inscripción verificada en expediente presencial"
}
```

Se requiere una membresía anterior del adulto con pago confirmado. El servidor elige la de mayor fin de vigencia y guarda copia de su ID/fechas, actor y declaración sobre inscripción. No se aceptan fechas inventadas, no se mueve la vigencia original y no se fabrica un pago. Un registro inmutable por beneficiario/entorno; repetir el UUID con los mismos datos devuelve el registro, cambiar contenido devuelve 409.

`inscripcionCubierta=true` permite renovar por $9,000. Si se declara `false`, el siguiente contrato incluye los $3,000 no cubiertos; después del pago se consideran cubiertos. En ambos casos se respeta el vencimiento previo si todavía está vigente. La regularización no aprueba automáticamente documentos ni cobra nada.

No regularizar después de crear contrataciones del nuevo flujo. Una vez regularizado o con contratos nuevos, se bloquea registrar vigencias adicionales mediante el endpoint anterior ligado a pagos de tienda, para evitar dos fuentes de renovación. Los historiales/reportes históricos de `MembresiasCartaq` conservan esos registros; los contratos nuevos se consultan en las rutas CARTAQ y no se presentan como pagos de tienda en esos reportes.

## Configuración de recargas

- `GET /api/cartaq/recargas`: público, devuelve `version`, `tarifaBaseRecarga`, `unidadRecarga`, `tarifaSocioRecarga`, `cobroEnLinea=false`. Inicialmente tarifas/unidad `null`, versión Guid vacío.
- `PUT /api/administracion/cartaq/recargas`: solo Administrador, con versión actual. Ejemplo:

```json
{
  "version": "VERSION_ACTUAL",
  "tarifaBaseRecarga": 100.00,
  "unidadRecarga": "Por carga"
}
```

Es un ejemplo de configuración, no precio aprobado por el cliente. Ambos campos deben informarse o vaciarse juntos; importe positivo con máximo dos decimales. La versión cambia al guardar; versión desactualizada da 409. Configurar una tarifa no genera cargos.

## Entornos, migración y entrega

`Cartaq__Habilitada` sigue controlando nuevos contratos/cargos. Ahora se admiten Sandbox y Production según la configuración efectiva de Clip; se eliminó el bloqueo comercial específico de CARTAQ porque existe un flujo de revisión y activación. No se cambiaron credenciales, variables de Azure/Vercel ni se hicieron cargos reales. No habilitar Production para probar con tarjetas reales por esta entrega.

Contratos, pagos y regularizaciones se separan por entorno. Una membresía Sandbox no se considera vigente por el flujo nuevo cuando el backend usa Production. Las vigencias anteriores mantienen su comportamiento histórico. Sin variables adicionales para documentos o recargas.

Migración `20261215153039_ActivacionPresencialCartaq`: campos de revisión/regularización y estado Activada; tablas `RegularizacionesCartaq` y `ConfiguracionCartaq` privadas con RLS y permisos directos revocados. Restricciones de importes/periodos, revisión y regularización inmutables, periodo activado protegido. La reversión se bloquea si hay revisiones, regularizaciones o configuración. Sin activación retroactiva, cambios de periodos ni declaraciones automáticas de inscripción cubierta.

Migración aplicada en Supabase el 15 dic sin activación retroactiva ni cambios de credenciales. Verificación: 18 pruebas CARTAQ aprobadas (una PostgreSQL con migración, RLS y rollback del pago), 744 de regresión aprobadas/95 opt-in omitidas; EF sin diferencias. Concurrencia omitida por indicación de Kevin. Pendiente publicar API e integrar pantallas por Thiago. La operación ordinaria ya no espera respuestas de OQ-02; cualquier cambio del cliente a estas reglas se registrará como ajuste de alcance. Quedan fuera de esta primera versión almacenamiento digital de documentos, venta/cobro en línea de recargas, débitos recurrentes, registro técnico de equipos y unificación de reportes históricos con los contratos nuevos.
