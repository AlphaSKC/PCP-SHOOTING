using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class LlegadasService(PcpShootingDbContext db,ITransaccionesPersistence tx,TimeProvider reloj,
    IDataProtectionProvider proteccion,IResponsivasReserva responsivas,IFidelidadService fidelidad,EquipoCartaqService equipos) : ILlegadasService
{
    private readonly IDataProtector protector=proteccion.CreateProtector("PCP.Reservas.Llegada.v1");
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);

    public async Task<QrReservaConsulta> QrAsync(Guid usuario,Guid reserva,CancellationToken ct)
    {
        var r=await db.ReservasWeb.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==reserva && r.UsuarioId==usuario,ct);
        Exigir(r is not null,404,"Reserva inexistente.");Exigir(r!.PagoConfirmadoEnUtc is not null,409,"La reserva requiere pago confirmado.");
        return new(reserva,protector.Protect(reserva.ToString("D")));
    }
    public async Task<LlegadaConsulta> ConsultarAsync(Guid actor,Guid reserva,CancellationToken ct)
    {await Autorizar(actor,ct);return await Consulta(await Reserva(reserva,ct),ct);}
    public Task<LlegadaConsulta> LeerQrAsync(Guid actor,string qr,CancellationToken ct)=>ConsultarAsync(actor,Leer(qr),ct);

    public async Task<LlegadaConsulta> RegistrarAsync(Guid actor,Guid reserva,RegistrarAsistencia datos,bool ausencia,CancellationToken ct)
    {
        Exigir(datos.IdOperacion!=Guid.Empty && datos.Version!=Guid.Empty,400,"Indica IdOperacion y versión válidos.");
        Exigir(datos.Qr is null || datos.Qr.Length<=2048,400,"QR inválido.");
        if(datos.Qr is not null)Exigir(!ausencia && Leer(datos.Qr)==reserva,400,"El QR no corresponde a esta reserva.");
        // El texto cifrado puede variar al solicitar el mismo QR; la identidad validada de la reserva es estable.
        var hash=Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new{reserva,datos.Version,ausencia,conQr=datos.Qr is not null},Json)));
        try{return await tx.EjecutarAsync(async()=>
        {
            await Autorizar(actor,ct);var anterior=await Recuperar(actor,reserva,datos.IdOperacion,hash,ct);if(anterior is not null)return anterior;
            var r=await db.ReservasWeb.Include(r=>r.Consumibles).SingleOrDefaultAsync(r=>r.Id==reserva,ct);
            Exigir(r is not null,404,"Reserva inexistente.");
            Exigir(r!.VersionAsistencia==datos.Version && r.EstadoAsistencia==EstadoAsistenciaReserva.Pendiente,409,"La asistencia cambió; recarga la reserva.");
            Exigir(r.PagoConfirmadoEnUtc is not null,409,"La reserva requiere pago completo confirmado.");
            var cfg=await db.ConfiguracionOperativa.SingleAsync(ct);var ahora=reloj.GetUtcNow().UtcDateTime;
            if(ausencia)Exigir(ahora>r.InicioUtc.AddMinutes(cfg.ToleranciaLlegadaMinutos),409,"Todavía no termina la tolerancia de llegada.");
            else
            {
                Exigir(ahora>=r.InicioUtc.AddMinutes(-cfg.LlegadaAnticipadaMinutos) && ahora<=r.InicioUtc.AddMinutes(cfg.ToleranciaLlegadaMinutos),409,"Fuera de la ventana de llegada.");
                Exigir(await responsivas.CompletasAsync(reserva,ct),409,"Faltan responsivas oficiales firmadas y revisadas de todos los participantes.");
                Exigir(!await equipos.BloqueaLlegadaAsync(reserva,ct),409,"Falta aprobar la revisión del equipo propio CARTAQ.");
                Exigir(await db.ParticipantesReserva.AnyAsync(p=>p.ReservaId==reserva,ct),409,"La reserva no tiene participantes.");
                foreach(var consumo in r.Consumibles)
                {
                    var fisica=await db.MovimientosInventario.Where(m=>m.ProductoId==consumo.ProductoId && m.Talla==null && m.OpcionId==null).SumAsync(m=>(long?)m.VariacionCantidad,ct)??0;
                    var apartada=await db.Set<DetalleOrdenAlimentos>().Where(d=>d.ProductoId==consumo.ProductoId).SumAsync(d=>(long?)d.CantidadApartada,ct)??0;
                    Exigir(fisica-apartada>=consumo.CantidadTotal,409,$"Inventario insuficiente para {consumo.Nombre}.");
                }
                foreach(var consumo in r.Consumibles)db.MovimientosInventario.Add(new MovimientoInventario{Id=Guid.NewGuid(),ProductoId=consumo.ProductoId,ConsumoReservaId=consumo.Id,Tipo=TipoMovimientoInventario.Salida,VariacionCantidad=-consumo.CantidadTotal,RegistradoEnUtc=ahora,Motivo="Reserva utilizada"});
            }
            r.EstadoAsistencia=ausencia?EstadoAsistenciaReserva.NoAsistio:EstadoAsistenciaReserva.Utilizada;
            r.AsistenciaRegistradaEnUtc=ahora;r.AsistenciaRegistradaPorId=actor;r.LlegadaConQr=datos.Qr is not null;r.VersionAsistencia=Guid.NewGuid();
            if(!ausencia)await fidelidad.RegistrarVisitaAsync(actor,r,ct);
            await db.SaveChangesAsync(ct);var resultado=await Consulta(r,ct);
            if(!ausencia && await db.PerfilesUsuario.AnyAsync(p=>p.Id==r.UsuarioId && p.Rol==RolUsuario.Cliente,ct))
                resultado=resultado with{Fidelidad=(await fidelidad.ConsultarAsync(actor,r.UsuarioId,true,ct)) with{SelloAgregado=await db.Set<MovimientoFidelidad>().AnyAsync(m=>m.ReservaId==reserva && m.Tipo==TipoMovimientoFidelidad.Sello,ct)}};
            db.Add(new OperacionAsistencia{Id=datos.IdOperacion,ReservaId=reserva,ActorId=actor,SolicitudHash=hash,Resultado=JsonSerializer.SerializeToElement(resultado,Json)});
            return resultado;
        },ct);}
        catch(OperacionException e)when(e.Status==409){await Autorizar(actor,ct);var anterior=await Recuperar(actor,reserva,datos.IdOperacion,hash,ct);if(anterior is not null)return anterior;throw;}
        catch(DbUpdateConcurrencyException){throw new OperacionException(409,"La reserva cambió; reintenta con el mismo IdOperacion.");}
    }
    private async Task<LlegadaConsulta?> Recuperar(Guid actor,Guid reserva,Guid id,string hash,CancellationToken ct)
    {
        var op=await db.Set<OperacionAsistencia>().AsNoTracking().SingleOrDefaultAsync(o=>o.Id==id,ct);if(op is null)return null;
        Exigir(op.ActorId==actor && op.ReservaId==reserva && op.SolicitudHash==hash,409,"IdOperacion utilizado en otra operación.");return op.Resultado.Deserialize<LlegadaConsulta>(Json)!;
    }
    private async Task<LlegadaConsulta> Consulta(ReservaWeb r,CancellationToken ct)
    {
        var cfg=await db.ConfiguracionOperativa.AsNoTracking().SingleAsync(ct);var firmadas=await responsivas.CompletasAsync(r.Id,ct);
        var equipoCompleto = !await equipos.BloqueaLlegadaAsync(r.Id,ct);
        var bloqueo = !firmadas ? "Responsivas pendientes" : !equipoCompleto ? "Revisión de equipo propio pendiente o rechazada" : null;
        return new(r.Id,r.VersionAsistencia,r.EstadoAsistencia,r.PagoConfirmadoEnUtc is not null,r.InicioUtc,r.InicioUtc.AddMinutes(-cfg.LlegadaAnticipadaMinutos),r.InicioUtc.AddMinutes(cfg.ToleranciaLlegadaMinutos),firmadas,bloqueo,r.AsistenciaRegistradaEnUtc,r.LlegadaConQr, EquipoPropioCompleto: equipoCompleto);
    }
    private Guid Leer(string qr)
    {try{Exigir(!string.IsNullOrWhiteSpace(qr) && qr.Length<=2048,400,"QR inválido.");return Guid.Parse(protector.Unprotect(qr));}catch(Exception e)when(e is CryptographicException or FormatException or ArgumentException){throw new OperacionException(400,"QR de reserva inválido.");}}
    private async Task<ReservaWeb> Reserva(Guid id,CancellationToken ct)=>await db.ReservasWeb.AsNoTracking().SingleOrDefaultAsync(r=>r.Id==id,ct)??throw new OperacionException(404,"Reserva inexistente.");
    private async Task Autorizar(Guid actor,CancellationToken ct)=>Exigir(await db.PerfilesUsuario.AsNoTracking().AnyAsync(p=>p.Id==actor && p.Activo && (p.Rol==RolUsuario.Administrador || p.Rol==RolUsuario.Recepcion),ct),403,"No tienes permiso para registrar llegadas.");
    private static void Exigir(bool condicion,int status,string mensaje){if(!condicion)throw new OperacionException(status,mensaje);}
}
