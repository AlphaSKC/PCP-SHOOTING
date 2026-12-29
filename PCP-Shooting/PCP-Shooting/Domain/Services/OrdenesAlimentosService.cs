using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class OrdenesAlimentosService(PcpShootingDbContext db,ITransaccionesPersistence tx,
    IOptions<OrdenesAlimentosOptions> opciones,TimeProvider reloj, IOptions<ClipSandboxOptions> clip) : IOrdenesAlimentosService
{
    public Task<OrdenAlimentosConsulta> CrearAsync(Guid actor,CrearOrdenAlimentos datos,bool mostrador,CancellationToken ct) =>
        tx.EjecutarAsync(async ()=>
        {
            var perfil=await Autorizar(actor,mostrador,ct); Habilitada(); Validar(datos); Id(datos.IdOperacion);
            Exigir(datos.Partidas is {Count: >0 and <=50} && datos.Partidas.All(p=>p is not null && p.ProductoId!=Guid.Empty && p.Cantidad is >=1 and <=100),400,"Envía entre 1 y 50 partidas de 1 a 100 unidades.");
            Exigir(datos.Partidas.Select(p=>p.ProductoId).Distinct().Count()==datos.Partidas.Count,400,"Agrupa las cantidades por producto.");
            Exigir(mostrador || datos.ClienteId is null || datos.ClienteId==actor,403,"Solo puedes crear tus propias órdenes.");
            var clienteId=mostrador ? datos.ClienteId : actor;
            if(clienteId.HasValue) Id(clienteId.Value);
            var hash=Hash(new {mostrador,clienteId,nombre=datos.NombreRecogida?.Trim(),notas=datos.Notas?.Trim(),
                partidas=datos.Partidas.OrderBy(p=>p.ProductoId).ToArray()});
            var anterior=await Consulta().SingleOrDefaultAsync(o=>o.Id==datos.IdOperacion,ct);
            if(anterior is not null)
            {
                Exigir(anterior.CreadaPorId==actor && anterior.SolicitudHash==hash,409,"El IdOperacion corresponde a otra solicitud.");
                return Dto(anterior,ocultarReferencia:perfil.Rol==RolUsuario.Barra);
            }
            PerfilUsuario? cliente=clienteId==actor ? perfil : clienteId.HasValue
                ? await db.PerfilesUsuario.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==clienteId && p.Activo,ct) : null;
            Exigir(!clienteId.HasValue || cliente is not null,400,"Cliente inexistente o inactivo.");
            var nombre=cliente?.Nombre ?? datos.NombreRecogida?.Trim();
            Exigir(!string.IsNullOrWhiteSpace(nombre),400,"Indica el nombre de recogida para una orden de mostrador sin cuenta.");
            var ahora=Ahora();
            var orden=new OrdenAlimentos {Id=datos.IdOperacion,ClienteId=clienteId,CreadaPorId=actor,EsMostrador=mostrador,
                NombreRecogida=nombre!,Notas=datos.Notas?.Trim(),SolicitudHash=hash,Version=Guid.NewGuid(),CreadaEnUtc=ahora,ActualizadaEnUtc=ahora};
            if (opciones.Value.PagoEnLinea)
            {
                if (!mostrador)
                {
                    Exigir(clip.Value.Enabled && clip.Value.CheckoutEnabled, 503, "Pago de alimentos no disponible.");
                    clip.Value.ValidarCredenciales();
                    orden.EntornoPago = clip.Value.Environment;
                }
                orden.Estado = EstadoOrdenAlimentos.PendientePago;
                orden.VencePagoEnUtc = ahora.AddMinutes(opciones.Value.MinutosPago);
            }
            foreach(var partida in datos.Partidas.OrderBy(p=>p.ProductoId))
            {
                var producto=await db.Productos.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==partida.ProductoId,ct);
                Exigir(producto is {Activo:true,EsVendible:true,Categoria:CategoriaProducto.Alimento,UsaTallas:false} &&
                    producto.Precio is >0 and <=9999999999.99m && decimal.Round(producto.Precio.Value,2)==producto.Precio,409,"Solo se pueden pedir alimentos disponibles con precio válido.");
                if (!mostrador && producto!.SoloMayores)
                    await EdadCarta.ValidarAsync(db, actor, ahora, ct);
                Exigir(await Stock(partida.ProductoId,ct)>=partida.Cantidad,409,"Existencias insuficientes para solicitar uno de los alimentos.");
                orden.Detalles.Add(new DetalleOrdenAlimentos {Id=Guid.NewGuid(),OrdenId=orden.Id,ProductoId=producto!.Id,
                    Sku=producto.Sku,Nombre=producto.Nombre,Cantidad=partida.Cantidad,CantidadApartada=partida.Cantidad,PrecioUnitario=producto.Precio!.Value});
            }
            orden.Total=orden.Detalles.Sum(d=>d.Cantidad*d.PrecioUnitario);
            Exigir(orden.Total<=9999999999.99m,400,"El importe de la orden excede el máximo permitido.");
            db.Add(orden); return Dto(orden,ocultarReferencia:perfil.Rol==RolUsuario.Barra);
        },ct);

    public async Task<OrdenAlimentosConsulta> ConsultarAsync(Guid actor,Guid id,bool operativa,CancellationToken ct)
    {
        var perfil=await Autorizar(actor,operativa,ct,operativa);
        var orden=await Consulta().AsNoTracking().SingleOrDefaultAsync(o=>o.Id==id && (operativa || o.ClienteId==actor),ct);
        if (perfil.Rol == RolUsuario.Barra && orden?.Estado is EstadoOrdenAlimentos.PendientePago or EstadoOrdenAlimentos.Vencida)
            throw new OperacionException(404, "Orden inexistente.");
        return orden is null ? throw new OperacionException(404,"Orden inexistente.") : Dto(orden,operativa,perfil.Rol==RolUsuario.Barra);
    }

    public async Task<PaginaConsulta<OrdenAlimentosConsulta>> ListarAsync(Guid actor,FiltroOrdenesAlimentos filtro,bool operativa,CancellationToken ct)
    {
        var perfil=await Autorizar(actor,operativa,ct,operativa); Validar(filtro);
        var consulta=Consulta().AsNoTracking().Where(o=>operativa || o.ClienteId==actor);
        if (perfil.Rol == RolUsuario.Barra)
            consulta = consulta.Where(o => o.Estado != EstadoOrdenAlimentos.PendientePago && o.Estado != EstadoOrdenAlimentos.Vencida);
        if(filtro.Estado.HasValue) consulta=consulta.Where(o=>o.Estado==filtro.Estado);
        if(filtro.Pagada.HasValue) consulta=consulta.Where(o=>(o.PagoConfirmadoEnUtc!=null)==filtro.Pagada);
        if(filtro.DesdeUtc.HasValue) consulta=consulta.Where(o=>o.CreadaEnUtc>=filtro.DesdeUtc.Value.UtcDateTime);
        if(filtro.HastaUtc.HasValue) consulta=consulta.Where(o=>o.CreadaEnUtc<filtro.HastaUtc.Value.UtcDateTime);
        await using var lectura=db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct) : null;
        var pagina=await PaginacionConsulta.CrearAsync(consulta.OrderByDescending(o=>o.CreadaEnUtc).ThenBy(o=>o.Id),filtro,ct);
        return new(pagina.Elementos.Select(o=>Dto(o,operativa,perfil.Rol==RolUsuario.Barra)).ToArray(),pagina.Total,pagina.Pagina,pagina.TamanoPagina);
    }

    public Task<OrdenAlimentosConsulta> CambiarEstadoAsync(Guid actor,Guid id,CambiarEstadoOrdenAlimentos datos,CancellationToken ct)
    {
        Exigir(datos.Estado is EstadoOrdenAlimentos.EnPreparacion or EstadoOrdenAlimentos.Listo,400,"Usa EnPreparacion o Listo; la entrega tiene su propia operación.");
        return Mutar(actor,id,datos,datos.Estado.ToString(),Hash(new{datos.Version,datos.Estado}),async orden=>
        {
            Exigir((int)datos.Estado==(int)orden.Estado+1,409,"El estado debe avanzar de Recibido a EnPreparacion y después a Listo.");
            if (datos.Estado == EstadoOrdenAlimentos.Listo) SinFaltantesAbiertos(orden);
            await AsegurarApartado(orden,ct);
            orden.Estado=datos.Estado;
            if(datos.Estado==EstadoOrdenAlimentos.EnPreparacion) orden.EnPreparacionEnUtc=Ahora();
            else orden.ListaEnUtc=Ahora();
            await Task.CompletedTask;
        },ct);
    }

    public Task<OrdenAlimentosConsulta> CobrarAsync(Guid actor,Guid id,RegistrarCobroAlimentos datos,CancellationToken ct)
    {
        Validar(datos);
        Exigir(datos.Metodo == MetodoCobroAlimentos.Tarjeta && !string.IsNullOrWhiteSpace(datos.Referencia),400,"Indica tarjeta y una referencia de cobro.");
        return Mutar(actor,id,datos,"Cobro",Hash(new{datos.Version,datos.Metodo,referencia=datos.Referencia.Trim(),datos.Importe}),async orden=>
        {
            Exigir(orden.PagoConfirmadoEnUtc is null, 409, "La orden ya fue pagada.");
            if (orden.VencePagoEnUtc.HasValue)
            {
                Exigir(orden.EsMostrador && orden.Estado == EstadoOrdenAlimentos.PendientePago && orden.VencePagoEnUtc > Ahora(),
                    409, "Solo se admite el prepago local de una orden vigente de mostrador.");
                orden.Estado = EstadoOrdenAlimentos.Recibido;
            }
            else Exigir(orden.Estado == EstadoOrdenAlimentos.Listo, 409, "La orden anterior debe estar lista para cobrar.");
            SinFaltantesAbiertos(orden);
            Exigir(datos.Importe==orden.Total,400,"El cobro debe cubrir exactamente el total de la orden.");
            await AsegurarApartado(orden,ct);
            orden.MetodoCobro=datos.Metodo; orden.ReferenciaCobro=datos.Referencia.Trim();
            orden.ImporteConfirmado=orden.Total; orden.PagoConfirmadoEnUtc=Ahora();
            await Task.CompletedTask;
        },ct);
    }

    public Task<OrdenAlimentosConsulta> EntregarAsync(Guid actor,Guid id,MutacionOrdenAlimentos datos,CancellationToken ct) =>
        Mutar(actor,id,datos,"Entrega",Hash(new{datos.Version}),async orden=>
        {
            Exigir(orden.Estado==EstadoOrdenAlimentos.Listo && orden.PagoConfirmadoEnUtc.HasValue && orden.ImporteConfirmado==orden.Total,
                409,"Para entregar, la orden debe estar Lista y tener el pago completo confirmado.");
            SinFaltantesAbiertos(orden);
            await AsegurarApartado(orden,ct);
            var ahora=Ahora();
            foreach(var partida in orden.Detalles)
            {
                partida.CantidadApartada=0;
                db.MovimientosInventario.Add(new MovimientoInventario {Id=Guid.NewGuid(),ProductoId=partida.ProductoId,
                    DetalleOrdenAlimentosId=partida.Id,Tipo=TipoMovimientoInventario.Salida,VariacionCantidad=-partida.Cantidad,
                    RegistradoEnUtc=ahora,Motivo=$"Entrega de orden de alimentos {orden.Id}"});
            }
            orden.Estado=EstadoOrdenAlimentos.Entregado; orden.EntregadaEnUtc=ahora;
        },ct);

    private async Task<OrdenAlimentosConsulta> Mutar(Guid actor,Guid id,MutacionOrdenAlimentos datos,string tipo,string hash,
        Func<OrdenAlimentos,Task> aplicar,CancellationToken ct)
    {
        try
        {
            return await tx.EjecutarAsync(async ()=>
            {
                var perfil=await Autorizar(actor,true,ct,tipo is "EnPreparacion" or "Listo" or "Entrega" or "NoRecogido" or "ReportarFaltante"); Habilitada(); Id(datos.IdOperacion); Id(datos.Version);
                var anterior=await db.Set<OperacionOrdenAlimentos>().AsNoTracking().SingleOrDefaultAsync(o=>o.Id==datos.IdOperacion,ct);
                if(anterior is not null)
                    Exigir(anterior.OrdenId==id && anterior.ActorId==actor && anterior.Tipo==tipo && anterior.SolicitudHash==hash,409,"El IdOperacion corresponde a otra operación.");
                var orden=await Consulta().SingleOrDefaultAsync(o=>o.Id==id,ct) ?? throw new OperacionException(404,"Orden inexistente.");
                if(anterior is not null) return Dto(orden,true,perfil.Rol==RolUsuario.Barra);
                Exigir(orden.Version==datos.Version,409,"La orden cambió; recarga antes de continuar.");
                await aplicar(orden);
                orden.Version=Guid.NewGuid(); orden.ActualizadaEnUtc=Ahora();
                db.Add(new OperacionOrdenAlimentos {Id=datos.IdOperacion,OrdenId=id,ActorId=actor,Tipo=tipo,SolicitudHash=hash,CreadaEnUtc=Ahora()});
                return Dto(orden,true,perfil.Rol==RolUsuario.Barra);
            },ct);
        }
        catch(DbUpdateConcurrencyException) { throw new OperacionException(409,"La orden cambió; recarga antes de continuar."); }
    }

    private IQueryable<OrdenAlimentos> Consulta()=>db.Set<OrdenAlimentos>().Include(o=>o.Detalles).Include(o=>o.Faltantes).AsSplitQuery();

    public Task<OrdenAlimentosConsulta> ReportarFaltanteAsync(Guid actor, Guid id, ReportarFaltanteAlimentos datos, CancellationToken ct)
    {
        Validar(datos); Id(datos.DetalleId);
        var motivo = MotivoValido(datos.Motivo);
        return Mutar(actor, id, datos, "ReportarFaltante", Hash(new { datos.Version, datos.DetalleId, datos.Cantidad, motivo }), orden =>
        {
            Exigir(OrdenAbierta(orden), 409, "Solo se permite reportar faltantes en órdenes abiertas.");
            var detalle = orden.Detalles.SingleOrDefault(d => d.Id == datos.DetalleId);
            Exigir(detalle is not null && datos.Cantidad <= detalle.Cantidad, 400, "La partida o cantidad faltante no corresponde a esta orden.");
            Exigir(!orden.Faltantes.Any(f => f.DetalleId == datos.DetalleId && f.ResueltoEnUtc is null), 409, "La partida ya tiene un faltante abierto.");
            db.Add(new FaltanteOrdenAlimentos
            {
                Id = datos.IdOperacion, OrdenId = id, DetalleId = datos.DetalleId, Cantidad = datos.Cantidad,
                ReportadoPorId = actor, ReportadoEnUtc = Ahora(), Motivo = motivo
            });
            return Task.CompletedTask;
        }, ct);
    }

    public Task<OrdenAlimentosConsulta> ResolverFaltanteAsync(Guid actor, Guid id, Guid faltanteId, ResolverFaltanteAlimentos datos, CancellationToken ct)
    {
        Validar(datos); Id(faltanteId);
        var motivo = MotivoValido(datos.Motivo);
        return Mutar(actor, id, datos, "ResolverFaltante", Hash(new { datos.Version, faltanteId, motivo }), async orden =>
        {
            Exigir(OrdenAbierta(orden), 409, "Solo se permite resolver faltantes en órdenes abiertas.");
            var faltante = orden.Faltantes.SingleOrDefault(f => f.Id == faltanteId)
                ?? throw new OperacionException(404, "Faltante inexistente en esta orden.");
            Exigir(faltante.ResueltoEnUtc is null, 409, "El faltante ya fue resuelto.");
            var detalle = orden.Detalles.Single(d => d.Id == faltante.DetalleId);
            Exigir(await Stock(detalle.ProductoId, ct, orden.Id) >= detalle.Cantidad, 409, "La reposición todavía no cubre la partida.");
            detalle.CantidadApartada = detalle.Cantidad;
            Resolver(faltante, actor, Ahora(), motivo, false);
        }, ct);
    }

    public Task<OrdenAlimentosConsulta> CerrarPorFaltanteAsync(Guid actor, Guid id, CerrarPorFaltanteAlimentos datos, CancellationToken ct)
    {
        Validar(datos);
        var motivo = MotivoValido(datos.Motivo);
        Exigir(datos.Partidas.All(p => p is not null && p.DetalleId != Guid.Empty && p.CantidadMerma is >= 0 and <= 100
            && p.CantidadReintegrada is >= 0 and <= 100 && p.CantidadSinExistencia is >= 0 and <= 100), 400, "Indica cantidades válidas para cada partida.");
        var partidas = datos.Partidas.OrderBy(p => p.DetalleId).ToArray();
        Exigir(partidas.Select(p => p.DetalleId).Distinct().Count() == partidas.Length, 400, "No repitas partidas.");
        return Mutar(actor, id, datos, "CierrePorFaltante", Hash(new { datos.Version, motivo, partidas }), async orden =>
        {
            Exigir(OrdenAbierta(orden) && orden.PagoConfirmadoEnUtc is null && orden.ImporteConfirmado == 0,
                409, "Solo se cierra por faltante una orden abierta sin cobro confirmado.");
            var abiertos = orden.Faltantes.Where(f => f.ResueltoEnUtc is null).ToArray();
            Exigir(abiertos.Length > 0, 409, "Reporta el faltante antes de cerrar la orden.");
            Exigir(partidas.Length == orden.Detalles.Count && orden.Detalles.All(d => partidas.Any(p => p.DetalleId == d.Id
                && p.CantidadMerma + p.CantidadReintegrada + p.CantidadSinExistencia == d.Cantidad)), 400,
                "Incluye todas las partidas y distribuye exactamente cada cantidad.");
            var detallesConFaltantes = abiertos.Select(f => f.DetalleId).ToHashSet();
            Exigir(partidas.Any(p => detallesConFaltantes.Contains(p.DetalleId) && p.CantidadMerma + p.CantidadSinExistencia > 0),
                409, "Si se recuperaron todas las unidades reportadas, resuelve los faltantes para continuar.");
            foreach (var p in partidas)
            {
                var d = orden.Detalles.Single(d => d.Id == p.DetalleId);
                var stock = Math.Max(0, await Stock(d.ProductoId, ct, orden.Id));
                Exigir(p.CantidadSinExistencia == Math.Max(0, d.Cantidad - stock), 409,
                    "La cantidad sin existencia debe coincidir con el faltante registrado en inventario; no se cerró la orden.");
            }
            var ahora = Ahora();
            foreach (var p in partidas)
                LiberarPartida(orden.Detalles.Single(d => d.Id == p.DetalleId), p.CantidadMerma, p.CantidadReintegrada,
                    p.CantidadSinExistencia, ahora, $"Merma por cierre de orden con faltante {orden.Id}");
            foreach (var faltante in abiertos) Resolver(faltante, actor, ahora, motivo, true);
            orden.Estado = EstadoOrdenAlimentos.CerradaPorFaltante;
            orden.CerradaPorFaltanteEnUtc = ahora;
            orden.ResueltoPorId = actor;
            orden.MotivoCierreFaltante = motivo;
        }, ct);
    }

    private static bool OrdenAbierta(OrdenAlimentos orden) =>
        orden.Estado is EstadoOrdenAlimentos.Recibido or EstadoOrdenAlimentos.EnPreparacion or EstadoOrdenAlimentos.Listo;

    private static void SinFaltantesAbiertos(OrdenAlimentos orden) =>
        Exigir(!orden.Faltantes.Any(f => f.ResueltoEnUtc is null), 409, "La orden tiene faltantes abiertos.");

    private static string MotivoValido(string motivo)
    {
        Exigir(!string.IsNullOrWhiteSpace(motivo), 400, "Indica el motivo.");
        return motivo.Trim();
    }

    private static void Resolver(FaltanteOrdenAlimentos faltante, Guid actor, DateTime ahora, string motivo, bool cerradoConOrden)
    {
        faltante.ResueltoEnUtc = ahora;
        faltante.ResueltoPorId = actor;
        faltante.MotivoResolucion = motivo;
        faltante.CerradoConOrden = cerradoConOrden;
    }

    private void LiberarPartida(DetalleOrdenAlimentos detalle, int merma, int reintegrada, int sinExistencia, DateTime ahora, string motivo)
    {
        detalle.CantidadApartada = 0;
        detalle.CantidadMerma = merma;
        detalle.CantidadReintegrada = reintegrada;
        detalle.CantidadSinExistencia = sinExistencia;
        if (merma > 0)
            db.Add(new MovimientoInventario { Id = Guid.NewGuid(), ProductoId = detalle.ProductoId, DetalleOrdenAlimentosId = detalle.Id,
                Tipo = TipoMovimientoInventario.Salida, VariacionCantidad = -merma, RegistradoEnUtc = ahora, Motivo = motivo });
    }

    public Task<OrdenAlimentosConsulta> ResolverNoRecogidoAsync(Guid actor,Guid id,ResolverNoRecogidoAlimentos datos,CancellationToken ct)
    {
        Validar(datos);
        Exigir(!string.IsNullOrWhiteSpace(datos.Motivo) && datos.Partidas is {Count: >0 and <=50} &&
            datos.Partidas.All(p=>p is not null && p.DetalleId!=Guid.Empty && p.CantidadMerma is >=0 and <=100 && p.CantidadReintegrada is >=0 and <=100),400,"Indica motivo y cantidades válidas para cada partida.");
        Exigir(datos.Partidas.Select(p=>p.DetalleId).Distinct().Count()==datos.Partidas.Count,400,"No repitas partidas.");
        var hash=Hash(new{datos.Version,motivo=datos.Motivo.Trim(),partidas=datos.Partidas.OrderBy(p=>p.DetalleId).ToArray()});
        return Mutar(actor,id,datos,"NoRecogido",hash,async orden=>
        {
            Exigir(OrdenAbierta(orden),409,"Solo se resuelven como no recogidas órdenes abiertas.");
            SinFaltantesAbiertos(orden);
            Exigir(datos.Partidas.Count==orden.Detalles.Count && orden.Detalles.All(d=>datos.Partidas.Any(p=>p.DetalleId==d.Id && p.CantidadMerma+p.CantidadReintegrada==d.Cantidad)),400,"Incluye todas las partidas de esta orden y distribuye exactamente cada cantidad entre merma y reintegración.");
            foreach(var p in datos.Partidas.Where(p=>p.CantidadMerma>0))
            {
                var d=orden.Detalles.Single(d=>d.Id==p.DetalleId);
                Exigir(await Stock(d.ProductoId,ct,orden.Id)>=p.CantidadMerma,409,"La merma consumiría stock inexistente o apartado para otra orden. Requiere revisión; no se resolvió ninguna partida.");
            }
            var ahora=Ahora();
            foreach(var p in datos.Partidas)
                LiberarPartida(orden.Detalles.Single(d=>d.Id==p.DetalleId), p.CantidadMerma, p.CantidadReintegrada,
                    0, ahora, $"Merma por orden no recogida {orden.Id}");
            orden.Estado=EstadoOrdenAlimentos.NoRecogido;orden.NoRecogidoEnUtc=ahora;orden.ResueltoPorId=actor;orden.MotivoNoRecogido=datos.Motivo.Trim();
        },ct);
    }
    private async Task<long> Stock(Guid id,CancellationToken ct,Guid? excluirOrden=null)=>
        (await db.MovimientosInventario.Where(m=>m.ProductoId==id).SumAsync(m=>(long?)m.VariacionCantidad,ct)??0)-
        (await db.Set<DetalleOrdenAlimentos>().Where(d=>d.ProductoId==id && (!excluirOrden.HasValue || d.OrdenId!=excluirOrden)).SumAsync(d=>(long?)d.CantidadApartada,ct)??0);
    private async Task AsegurarApartado(OrdenAlimentos orden,CancellationToken ct)
    {
        // Incluye el apartado propio; valida todas las partidas antes de modificar cualquiera.
        foreach(var d in orden.Detalles)
            Exigir(await Stock(d.ProductoId,ct,orden.Id)>=d.Cantidad,409,"Existencias insuficientes para mantener el apartado. Requiere revisión de Recepción; no se cambió la orden.");
        foreach(var d in orden.Detalles) d.CantidadApartada=d.Cantidad;
    }
    private async Task<PerfilUsuario> Autorizar(Guid id,bool personal,CancellationToken ct,bool permitirBarra=false)
    {
        var perfil=await db.PerfilesUsuario.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==id && p.Activo,ct);
        Exigir(perfil is not null && (!personal || perfil.Rol is RolUsuario.Administrador or RolUsuario.Recepcion || permitirBarra && perfil.Rol==RolUsuario.Barra),403,"No tienes permiso para esta operación."); return perfil!;
    }
    private void Habilitada()=>Exigir(opciones.Value.OrdenesHabilitadas,503,"Las órdenes de alimentos todavía no están habilitadas para operación.");
    private DateTime Ahora()=>reloj.GetUtcNow().UtcDateTime;
    private static void Id(Guid id)=>Exigir(id!=Guid.Empty,400,"Se requiere un UUID válido para la operación y la versión.");
    private static void Validar(object datos)=>Validator.ValidateObject(datos,new ValidationContext(datos),true);
    private static void Exigir(bool cumple,int estado,string mensaje) { if(!cumple) throw new OperacionException(estado,mensaje); }
    private static string Hash(object datos)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(datos)))).ToLowerInvariant();
    private static OrdenAlimentosConsulta Dto(OrdenAlimentos o,bool operativa=false,bool ocultarReferencia=false)=>new(o.Id,o.ClienteId,o.EsMostrador,o.NombreRecogida,o.Notas,o.Estado.ToString(),o.Total,
        o.PagoConfirmadoEnUtc.HasValue?"Confirmado":o.Estado==EstadoOrdenAlimentos.Vencida?"Vencido":"Pendiente",o.ImporteConfirmado,o.MetodoCobro,ocultarReferencia?null:o.ReferenciaCobro,o.CreadaEnUtc,o.ActualizadaEnUtc,
        o.EnPreparacionEnUtc,o.ListaEnUtc,o.PagoConfirmadoEnUtc,o.EntregadaEnUtc,o.Version,
        o.Detalles.OrderBy(d=>d.Sku).ThenBy(d=>d.Id).Select(d=>new PartidaOrdenAlimentosConsulta(d.Id,d.ProductoId,d.Sku,d.Nombre,d.Cantidad,d.PrecioUnitario,d.CantidadApartada,d.CantidadMerma,d.CantidadReintegrada,d.CantidadSinExistencia)).ToArray(),
        o.NoRecogidoEnUtc,operativa?o.ResueltoPorId:null,operativa?o.MotivoNoRecogido:null,
        o.Faltantes.Any(f=>f.ResueltoEnUtc is null), operativa ? o.Faltantes.OrderByDescending(f=>f.ReportadoEnUtc).ThenBy(f=>f.Id)
            .Select(f=>new FaltanteOrdenAlimentosConsulta(f.Id,f.DetalleId,f.Cantidad,f.ReportadoPorId,f.ReportadoEnUtc,f.Motivo,
                f.ResueltoPorId,f.ResueltoEnUtc,f.MotivoResolucion,f.CerradoConOrden)).ToArray() : null,
        o.CerradaPorFaltanteEnUtc,operativa?o.MotivoCierreFaltante:null,o.VencePagoEnUtc,o.EntornoPago);
}
