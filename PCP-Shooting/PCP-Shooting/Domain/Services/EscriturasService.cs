using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class EscriturasService(PcpShootingDbContext db, ITransaccionesPersistence transacciones)
    : IEscriturasService
{
    private const decimal ImporteMaximo = 9999999999.99m;

    public Task<EscrituraResultado> GuardarProductoAsync(Guid? id, GuardarProducto datos, CancellationToken ct)
    {
        Validar(datos);
        Exigir(datos.ImagenUrl is null ||
            Uri.TryCreate(datos.ImagenUrl, UriKind.Absolute, out var imagen) &&
            (imagen.Scheme == Uri.UriSchemeHttp || imagen.Scheme == Uri.UriSchemeHttps),
            400, "La imagen requiere una URL HTTP o HTTPS válida.");
        Exigir(!string.IsNullOrWhiteSpace(datos.Sku) && !string.IsNullOrWhiteSpace(datos.Nombre), 400, "SKU y nombre son obligatorios.");
        Exigir(datos.Precio is null || EsImporteValido(datos.Precio.Value), 400, "El precio debe tener hasta dos decimales y ser mayor o igual a cero.");
        Exigir(!datos.EsVendible || datos.Precio > 0, 400, "Un artículo vendible requiere un precio positivo.");
        Exigir(datos.Categoria != CategoriaProducto.Consumible || !datos.EsVendible, 400, "Los consumibles son internos y no se venden en la tienda.");
        Exigir(datos.EspecificacionesTecnicas is null || datos.EspecificacionesTecnicas.Value.ValueKind == JsonValueKind.Object,
            400, "Las especificaciones deben ser un objeto JSON.");
        return transacciones.EjecutarAsync(async () =>
        {
            var sku = datos.Sku.Trim();
            Exigir(!await db.Set<OpcionProducto>().AnyAsync(o=>o.Sku==sku,ct),409,"El SKU ya está asignado a una opción.");
            Exigir(datos.CategoriaTiendaId is null || await db.Set<CategoriaTienda>().AnyAsync(c => c.Id == datos.CategoriaTiendaId, ct), 400, "Categoría de tienda inexistente.");
            Exigir(datos.CategoriaTiendaId is null || !await db.Set<CategoriaTienda>().AnyAsync(c=>c.CategoriaPadreId==datos.CategoriaTiendaId,ct),409,"Asigna el producto a una categoría final; la seleccionada tiene subcategorías.");
            Exigir(datos.MarcaId is null || await db.MarcasAliadas.AnyAsync(m => m.Id == datos.MarcaId, ct), 400, "Marca inexistente.");
            Exigir(!await db.Productos.AnyAsync(p => p.Sku == sku && (!id.HasValue || p.Id != id.Value), ct),
                409, "El SKU ya está registrado.");
            var producto = id.HasValue
                ? await db.Productos.SingleOrDefaultAsync(p => p.Id == id.Value, ct)
                : new Producto { Id = Guid.NewGuid(), Sku = sku, Nombre = datos.Nombre.Trim() };
            Exigir(producto is not null, 404, "Producto inexistente.");
            if(producto!.Categoria!=datos.Categoria)
                Exigir(!await db.Set<DetalleOrdenAlimentos>().AnyAsync(d=>d.ProductoId==producto.Id &&
                    db.Set<OrdenAlimentos>().Any(o=>o.Id==d.OrdenId && o.Estado!=EstadoOrdenAlimentos.Entregado && o.Estado!=EstadoOrdenAlimentos.Vencida && o.Estado!=EstadoOrdenAlimentos.NoRecogido),ct),
                    409,"No se puede cambiar la categoría de un producto con órdenes de alimentos sin entregar.");
            Exigir(datos.Categoria == CategoriaProducto.Consumible || !await db.ConsumiblesPaquete.AnyAsync(c => c.ProductoId == producto!.Id, ct),
                409, "No se puede cambiar la categoría de un consumible asociado a paquetes.");
            var usaTallas = datos.UsaTallas ?? producto!.UsaTallas;
            Exigir(producto.NombreOpcion is null || !usaTallas && datos.Categoria is CategoriaProducto.SinClasificar or CategoriaProducto.Playera or CategoriaProducto.ReplicaDecorativa,400,"Un producto con opciones no puede usar tallas clásicas ni cambiar a alimentos/consumibles.");
            Exigir(!usaTallas || datos.Categoria == CategoriaProducto.Playera, 400, "Solo las playeras pueden usar tallas.");
            if (producto!.UsaTallas != usaTallas)
            {
                Exigir(!await db.MovimientosInventario.Where(m => m.ProductoId == producto.Id).GroupBy(m => m.Talla)
                    .AnyAsync(g => g.Sum(m => (long)m.VariacionCantidad) != 0, ct), 409,
                    "Para cambiar el uso de tallas, deja en cero cada existencia y registra después la distribución real.");
                Exigir(!await db.DetallesPedido.AnyAsync(d => d.ProductoId == producto.Id && d.Pedido.Estado == EstadoPedido.PendientePago, ct),
                    409, "No se puede cambiar el uso de tallas con pedidos pendientes de pago.");
            }
            producto!.Sku = sku;
            producto.UsaTallas = usaTallas;
            producto.Nombre = datos.Nombre.Trim();
            producto.Descripcion = datos.Descripcion?.Trim();
            producto.Categoria = datos.Categoria;
            producto.CategoriaTiendaId = datos.CategoriaTiendaId;
            producto.MarcaId = datos.MarcaId;
            await FotosProducto.Reemplazar(db,producto,datos.ImagenUrl,ct);
            producto.NotasMarkdown = datos.NotasMarkdown;
            producto.Precio = datos.Precio;
            if(producto.NombreOpcion is not null)
            {
                var opciones=await db.Set<OpcionProducto>().Where(o=>o.ProductoId==producto.Id).ToArrayAsync(ct);
                producto.Precio=opciones.Where(o=>o.Activa).Select(o=>o.Precio).DefaultIfEmpty(opciones.Min(o=>o.Precio)).Min();
            }
            var alimento = datos.Categoria == CategoriaProducto.Alimento;
            Exigir(alimento || (string.IsNullOrWhiteSpace(datos.Seccion) && datos.OrdenCarta == null && datos.SoloMayores != true),
                400, "Los campos de la carta solo se admiten para alimentos.");
            producto.Seccion = string.IsNullOrWhiteSpace(datos.Seccion) ? null : datos.Seccion.Trim();
            producto.OrdenCarta = datos.OrdenCarta;
            producto.SoloMayores = alimento && (datos.SoloMayores ?? producto.SoloMayores);
            producto.EsVendible = datos.EsVendible;
            producto.EspecificacionesTecnicas = datos.EspecificacionesTecnicas?.Clone();
            if (!id.HasValue) db.Productos.Add(producto);
            return new EscrituraResultado(producto.Id, "Guardado");
        }, ct);
    }

    public Task<EscrituraResultado> CrearPedidoAsync(Guid usuarioId, CrearPedido datos, CancellationToken ct)
    {
        Validar(datos);
        ValidarId(datos.IdOperacion);
        Exigir(datos.Partidas is { Count: > 0 }, 400, "El pedido requiere partidas.");
        foreach (var partida in datos.Partidas)
        {
            Exigir(partida is not null, 400, "La partida es obligatoria.");
            Validar(partida!);
            ValidarId(partida!.ProductoId);
        }
        Exigir(datos.Partidas.Select(p => new { p.ProductoId, p.Talla, p.OpcionId }).Distinct().Count() == datos.Partidas.Count,
            400, "Agrupa cada combinación de producto y talla en una sola partida.");
        return transacciones.EjecutarAsync(async () =>
        {
            var existente = await db.Pedidos.Include(p => p.Detalles).SingleOrDefaultAsync(p => p.Id == datos.IdOperacion, ct);
            if (existente is not null)
            {
                Exigir(existente.UsuarioId == usuarioId && existente.Detalles.Count == datos.Partidas.Count &&
                    existente.Detalles.All(d => datos.Partidas.Any(p => p.ProductoId == d.ProductoId && p.Talla == d.Talla && p.OpcionId==d.OpcionId && p.Cantidad == d.Cantidad)),
                    409, "El IdOperacion ya corresponde a otro pedido.");
                return new EscrituraResultado(existente.Id, existente.Estado.ToString());
            }
            Exigir(await db.PerfilesUsuario.AnyAsync(p => p.Id == usuarioId && p.Activo, ct), 403, "El perfil requiere estar activo.");
            var pedido = new Pedido { Id = datos.IdOperacion, UsuarioId = usuarioId, CreadoEnUtc = DateTime.UtcNow };
            foreach (var partida in datos.Partidas)
            {
                var producto = await db.Productos.SingleOrDefaultAsync(p => p.Id == partida.ProductoId, ct);
                Exigir(producto is not null, 404, "Producto inexistente.");
                Exigir(producto!.Activo && producto.EsVendible && producto.Precio > 0 && EsImporteValido(producto.Precio.Value),
                    409, "El producto requiere estar disponible para venta con un precio válido.");
                if (producto.SoloMayores)
                    await EdadCarta.ValidarAsync(db, usuarioId, pedido.CreadoEnUtc, ct);
                ValidarTalla(producto, partida.Talla);
                var opcion=await SeleccionarOpcion(producto,partida.OpcionId,ct,true);
                Exigir(await Existencia(producto.Id, ct, partida.Talla,partida.OpcionId) >= partida.Cantidad,
                    409, "Existencias insuficientes para crear el pedido.");
                pedido.Detalles.Add(new DetallePedido
                {
                    Id = Guid.NewGuid(), ProductoId = producto.Id, Talla = partida.Talla,
                    Cantidad = partida.Cantidad, PrecioUnitario = opcion?.Precio ?? producto.Precio!.Value,
                    OpcionId=opcion?.Id,OpcionSku=opcion?.Sku,OpcionValor=opcion?.Valor,NombreOpcion=opcion is null ? null : producto.NombreOpcion
                });
            }
            Total(pedido);
            db.Pedidos.Add(pedido);
            return new EscrituraResultado(pedido.Id, pedido.Estado.ToString());
        }, ct);
    }

    public Task<EscrituraResultado> RegistrarPagoAsync(Guid pedidoId, RegistrarPago datos, CancellationToken ct)
    {
        Validar(datos);
        ValidarId(datos.IdOperacion);
        Exigir(!string.IsNullOrWhiteSpace(datos.ReferenciaExterna), 400, "La referencia es obligatoria.");
        return transacciones.EjecutarAsync(async () =>
        {
            var referencia = datos.ReferenciaExterna.Trim();
            Exigir(!await db.Pagos.AnyAsync(p => p.PedidoId == pedidoId && p.EsClip, ct), 409, "El pedido utiliza Clip; no admite pagos manuales.");
            var existente = await db.Pagos.SingleOrDefaultAsync(p => p.Id == datos.IdOperacion || p.ReferenciaExterna == referencia, ct);
            if (existente is not null)
            {
                Exigir(existente.Id == datos.IdOperacion && existente.PedidoId == pedidoId && existente.ReferenciaExterna == referencia,
                    409, "El identificador o referencia ya corresponde a otro pago.");
                return new EscrituraResultado(existente.Id, existente.Estado.ToString());
            }
            var pedido = await CargarPedido(pedidoId, ct);
            Exigir(pedido.Estado == EstadoPedido.PendientePago, 409, "El pedido requiere estar pendiente de pago.");
            var pago = new Pago
            {
                Id = datos.IdOperacion, PedidoId = pedido.Id,
                Importe = Total(pedido), ReferenciaExterna = referencia
            };
            db.Pagos.Add(pago);
            return new EscrituraResultado(pago.Id, pago.Estado.ToString());
        }, ct);
    }

    public Task<EscrituraResultado> ConfirmarPagoAsync(Guid pagoId, CancellationToken ct) => ConfirmarPagoInternoAsync(pagoId, false, ct);
    public Task<EscrituraResultado> ConfirmarPagoClipAsync(Guid pagoId, CancellationToken ct) => ConfirmarPagoInternoAsync(pagoId, true, ct);
    private Task<EscrituraResultado> ConfirmarPagoInternoAsync(Guid pagoId, bool clip, CancellationToken ct) =>
        transacciones.EjecutarAsync(async () =>
        {
            var pago = await db.Pagos.SingleOrDefaultAsync(p => p.Id == pagoId, ct);
            Exigir(pago is not null, 404, "Pago inexistente.");
            Exigir(pago!.EsClip == clip, 409, "Este pago requiere confirmación verificada de su proveedor.");
            if (clip) Exigir(await db.IntentosPagoClip.AnyAsync(i => i.PedidoId == pago.PedidoId && i.Estado == EstadoIntentoClip.Aprobado
                && i.PaymentId != null && pago.ReferenciaExterna == "clip:" + i.PaymentId.ToString() && i.Importe == pago.Importe, ct),
                409, "Clip aún no confirmó este pago.");
            var pedido = await CargarPedido(pago!.PedidoId, ct);
            if (pago.Estado == EstadoPago.Confirmado)
                return new EscrituraResultado(pago.Id, pago.Estado.ToString());
            Exigir(pago.Estado == EstadoPago.Pendiente && pedido.Estado == EstadoPedido.PendientePago, 409, "El pago o pedido ya cambió de estado.");
            Exigir(pago.Importe == Total(pedido), 409, "El pago debe cubrir el total del pedido.");
            Exigir(!pedido.Pagos.Any(p => p.Estado == EstadoPago.Confirmado), 409, "El pedido ya tiene un pago confirmado.");
            foreach (var detalle in pedido.Detalles)
            {
                var existencia = await Existencia(detalle.ProductoId, ct, detalle.Talla,detalle.OpcionId);
                Exigir(existencia >= detalle.Cantidad, 409, "Existencias insuficientes para confirmar el pago.");
                db.MovimientosInventario.Add(new MovimientoInventario
                {
                    Id = Guid.NewGuid(), ProductoId = detalle.ProductoId, Talla = detalle.Talla, OpcionId=detalle.OpcionId, DetallePedidoId = detalle.Id,
                    Tipo = TipoMovimientoInventario.Salida, VariacionCantidad = -detalle.Cantidad,
                    RegistradoEnUtc = DateTime.UtcNow, Motivo = "Pedido pagado"
                });
            }
            pago.Estado = EstadoPago.Confirmado;
            pago.ConfirmadoEnUtc = DateTime.UtcNow;
            pedido.Estado = EstadoPedido.Pagado;
            return new EscrituraResultado(pago.Id, pago.Estado.ToString());
        }, ct);

    public Task<EscrituraResultado> RecogerPedidoAsync(Guid pedidoId, CancellationToken ct) =>
        transacciones.EjecutarAsync(async () =>
        {
            var pedido = await CargarPedido(pedidoId, ct);
            if (pedido.Estado == EstadoPedido.Recogido)
                return new EscrituraResultado(pedido.Id, pedido.Estado.ToString());
            Exigir(pedido.Estado == EstadoPedido.Pagado &&
                pedido.Pagos.Where(p => p.Estado == EstadoPago.Confirmado).Sum(p => p.Importe) == Total(pedido),
                409, "La recogida requiere el pago completo confirmado.");
            pedido.Estado = EstadoPedido.Recogido;
            pedido.RecogidoEnUtc = DateTime.UtcNow;
            return new EscrituraResultado(pedido.Id, pedido.Estado.ToString());
        }, ct);

    public Task<EscrituraResultado> RegistrarMovimientoAsync(Guid productoId, RegistrarMovimiento datos, CancellationToken ct)
    {
        Validar(datos);
        ValidarId(datos.IdOperacion);
        Exigir(!string.IsNullOrWhiteSpace(datos.Motivo), 400, "El motivo es obligatorio.");
        Exigir(datos.VariacionCantidad != 0 &&
            (datos.Tipo == TipoMovimientoInventario.Ajuste ||
             datos.Tipo == TipoMovimientoInventario.Entrada && datos.VariacionCantidad > 0 ||
             datos.Tipo == TipoMovimientoInventario.Salida && datos.VariacionCantidad < 0),
            400, "El signo de la cantidad debe corresponder al tipo de movimiento.");
        return transacciones.EjecutarAsync(async () =>
        {
            var existente = await db.MovimientosInventario.SingleOrDefaultAsync(m => m.Id == datos.IdOperacion, ct);
            if (existente is not null)
            {
                Exigir(existente.ProductoId == productoId && existente.Talla == datos.Talla && existente.OpcionId==datos.OpcionId && existente.Tipo == datos.Tipo &&
                    existente.VariacionCantidad == datos.VariacionCantidad && existente.Motivo == datos.Motivo.Trim() &&
                    existente.DetallePedidoId is null && existente.DetalleOrdenAlimentosId is null, 409, "El IdOperacion corresponde a otro movimiento.");
                return new EscrituraResultado(existente.Id, "Registrado");
            }
            var producto = await db.Productos.SingleOrDefaultAsync(p => p.Id == productoId, ct);
            Exigir(producto is not null, 404, "Producto inexistente.");
            ValidarTalla(producto!, datos.Talla);
            await SeleccionarOpcion(producto!,datos.OpcionId,ct,false);
            Exigir(await Existencia(productoId, ct, datos.Talla,datos.OpcionId) + datos.VariacionCantidad >= 0, 409, "El movimiento produciría existencias negativas en esa selección.");
            db.MovimientosInventario.Add(new MovimientoInventario
            {
                Id = datos.IdOperacion, ProductoId = productoId, Talla = datos.Talla, OpcionId=datos.OpcionId, Tipo = datos.Tipo,
                VariacionCantidad = datos.VariacionCantidad, Motivo = datos.Motivo.Trim(), RegistradoEnUtc = DateTime.UtcNow
            });
            return new EscrituraResultado(datos.IdOperacion, "Registrado");
        }, ct);
    }

    public Task<EscrituraResultado> RenovarMembresiaAsync(RenovarMembresia datos, CancellationToken ct)
    {
        ValidarId(datos.IdOperacion);
        ValidarId(datos.UsuarioId);
        ValidarId(datos.PagoId);
        Exigir(datos.InicioVigencia != default && datos.FinVigenciaExclusivo > datos.InicioVigencia, 400, "La vigencia requiere un inicio y un fin posterior.");
        return transacciones.EjecutarAsync(async () =>
        {
            var existente = await db.Membresias.SingleOrDefaultAsync(m => m.Id == datos.IdOperacion, ct);
            if (existente is not null)
            {
                Exigir(existente.UsuarioId == datos.UsuarioId && existente.PagoId == datos.PagoId &&
                    existente.InicioVigencia == datos.InicioVigencia && existente.FinVigenciaExclusivo == datos.FinVigenciaExclusivo,
                    409, "El IdOperacion corresponde a otra membresía.");
                return new EscrituraResultado(existente.Id, "Registrada");
            }
            Exigir(await db.PerfilesUsuario.AnyAsync(p => p.Id == datos.UsuarioId && p.Activo, ct), 409, "El usuario requiere un perfil activo.");
            Exigir(!await db.Set<RegularizacionCartaq>().AnyAsync(r=>db.Set<ClientePersona>().Any(p=>p.Id==r.ClientePersonaId && p.UsuarioId==datos.UsuarioId),ct)
                && !await db.Set<ContratacionCartaq>().AnyAsync(c=>db.Set<ClientePersona>().Any(p=>p.Id==c.ClientePersonaId && p.UsuarioId==datos.UsuarioId),ct),409,"El titular ya usa el flujo de contratación CARTAQ; no registres vigencias por pagos de tienda.");
            var pago = await db.Pagos.Include(p => p.Pedido).ThenInclude(p => p.Detalles)
                .SingleOrDefaultAsync(p => p.Id == datos.PagoId, ct);
            Exigir(pago is not null, 404, "Pago inexistente.");
            Exigir(pago!.Estado == EstadoPago.Confirmado && pago.Pedido.UsuarioId == datos.UsuarioId &&
                pago.Importe == Total(pago.Pedido), 409, "La membresía requiere un pago completo confirmado del mismo usuario.");
            Exigir(!await db.Membresias.AnyAsync(m => m.PagoId == datos.PagoId, ct), 409, "El pago ya fue utilizado para una membresía.");
            Exigir(!await db.Membresias.AnyAsync(m => m.UsuarioId == datos.UsuarioId &&
                m.InicioVigencia < datos.FinVigenciaExclusivo && datos.InicioVigencia < m.FinVigenciaExclusivo, ct),
                409, "La vigencia se superpone con otra membresía.");
            db.Membresias.Add(new MembresiaCartaq
            {
                Id = datos.IdOperacion, UsuarioId = datos.UsuarioId, PagoId = datos.PagoId,
                InicioVigencia = datos.InicioVigencia, FinVigenciaExclusivo = datos.FinVigenciaExclusivo
            });
            return new EscrituraResultado(datos.IdOperacion, "Registrada");
        }, ct);
    }

    public Task<EscrituraResultado> CancelarPedidoAsync(Guid actorId, Guid pedidoId, CancellationToken ct) =>
        transacciones.EjecutarAsync(async () =>
        {
            var actor = await db.PerfilesUsuario.AsNoTracking().SingleOrDefaultAsync(p => p.Id == actorId && p.Activo, ct);
            Exigir(actor is not null, 403, "El perfil requiere estar activo.");
            var pedido = await CargarPedido(pedidoId, ct);
            Exigir(pedido.UsuarioId == actorId || actor!.Rol is RolUsuario.Administrador or RolUsuario.Recepcion, 404, "Pedido inexistente.");
            Exigir(!await db.IntentosPagoClip.AnyAsync(i => i.PedidoId == pedidoId && i.Estado != EstadoIntentoClip.Rechazado, ct),
                409, "Hay un cobro de Clip en curso o confirmado; consulta su resultado antes de cancelar.");
            if (pedido.Estado == EstadoPedido.Cancelado)
                return new EscrituraResultado(pedido.Id, pedido.Estado.ToString());
            Exigir(pedido.Estado == EstadoPedido.PendientePago &&
                !pedido.Pagos.Any(p => p.Estado == EstadoPago.Confirmado),
                409, "Solo se pueden cancelar pedidos pendientes de pago.");
            pedido.Estado = EstadoPedido.Cancelado;
            foreach (var pago in pedido.Pagos.Where(p => p.Estado == EstadoPago.Pendiente))
                pago.Estado = EstadoPago.Cancelado;
            return new EscrituraResultado(pedido.Id, pedido.Estado.ToString());
        }, ct);

    private async Task<Pedido> CargarPedido(Guid id, CancellationToken ct)
    {
        var pedido = await db.Pedidos.Include(p => p.Detalles).Include(p => p.Pagos).SingleOrDefaultAsync(p => p.Id == id, ct);
        Exigir(pedido is not null, 404, "Pedido inexistente.");
        return pedido!;
    }

    private async Task<long> Existencia(Guid productoId, CancellationToken ct, TallaPlayera? talla = null,Guid? opcionId=null) =>
        (await db.MovimientosInventario.Where(m => m.ProductoId == productoId && m.Talla == talla && m.OpcionId==opcionId).SumAsync(m => (long?)m.VariacionCantidad, ct)??0)-
        (talla is null && opcionId is null ? await db.Set<DetalleOrdenAlimentos>().Where(d=>d.ProductoId==productoId).SumAsync(d=>(long?)d.CantidadApartada,ct)??0 : 0);

    private async Task<OpcionProducto?> SeleccionarOpcion(Producto producto,Guid? id,CancellationToken ct,bool venta)
    {
        Exigir((producto.NombreOpcion is not null)==id.HasValue,400,producto.NombreOpcion is null ? "El producto no usa opciones." : "Selecciona una opción del producto.");
        if(id is null) return null;
        var opcion=await db.Set<OpcionProducto>().SingleOrDefaultAsync(o=>o.Id==id && o.ProductoId==producto.Id,ct);
        Exigir(opcion is not null && (!venta || opcion.Activa),409,"Opción inexistente, ajena o no disponible para venta.");
        return opcion;
    }

    private static void ValidarTalla(Producto producto, TallaPlayera? talla) =>
        Exigir(producto.UsaTallas == talla.HasValue, 400,
            producto.UsaTallas ? "Selecciona una talla S, M, L o XL para esta playera." : "Este producto no usa tallas.");

    private static decimal Total(Pedido pedido)
    {
        var total = pedido.Detalles.Sum(d => d.Cantidad * d.PrecioUnitario);
        Exigir(pedido.Detalles.Count > 0 && pedido.Detalles.All(d => d.Cantidad > 0 && d.PrecioUnitario > 0) &&
            total > 0 && EsImporteValido(total), 409, "El pedido requiere partidas y un importe total válido.");
        return total;
    }

    private static bool EsImporteValido(decimal importe) =>
        importe >= 0 && importe <= ImporteMaximo && decimal.Round(importe, 2) == importe;

    private static void Validar(object datos) =>
        Validator.ValidateObject(datos, new ValidationContext(datos), validateAllProperties: true);

    private static void ValidarId(Guid id) =>
        Exigir(id != Guid.Empty, 400, "El identificador debe ser un UUID válido y distinto de cero.");

    private static void Exigir(bool condicion, int status, string mensaje)
    {
        if (!condicion) throw new OperacionException(status, mensaje);
    }
    public Task<EscrituraResultado> CambiarEstadoProductoAsync(Guid id, CambiarEstadoProducto datos, CancellationToken ct) =>
        transacciones.EjecutarAsync(async () =>
        {
            var producto = await db.Productos.SingleOrDefaultAsync(p => p.Id == id, ct);
            Exigir(producto is not null, 404, "Producto inexistente.");
            producto!.Activo = datos.Activo;
            return new EscrituraResultado(producto.Id, producto.Activo ? "Activo" : "Inactivo");
        }, ct);

    public Task<EscrituraResultado> ConfigurarStockMinimoAsync(Guid id, ConfigurarStockMinimo datos, CancellationToken ct)
    {
        Validar(datos);
        return transacciones.EjecutarAsync(async () =>
        {
            var producto = await db.Productos.SingleOrDefaultAsync(p => p.Id == id, ct);
            Exigir(producto is not null, 404, "Producto inexistente.");
            producto!.StockMinimo = datos.StockMinimo;
            return new EscrituraResultado(producto.Id, "Configurado");
        }, ct);
    }

}
