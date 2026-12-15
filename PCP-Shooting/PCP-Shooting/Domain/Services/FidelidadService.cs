using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;
using Microsoft.Extensions.Options;

namespace PCP_Shooting.Domain.Services;

public sealed class FidelidadService(PcpShootingDbContext db,ITransaccionesPersistence tx,TimeProvider reloj,IResponsivasReserva responsivas,
    IOptions<SellosPaquetesOptions>? sellosPaquetes = null) : IFidelidadService
{
    private bool ModoPaquetes => sellosPaquetes?.Value.ModoPaquetes == true || sellosPaquetes?.Value.Habilitado == true;
    private void ExigirModoAnterior() => Exigir(!ModoPaquetes, 409, "El programa por paquetes está seleccionado; no se admiten ajustes o canjes del sistema anterior.");
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    public async Task<ConfiguracionFidelidadConsulta> ConfiguracionAsync(Guid actor,CancellationToken ct)
    {await Autorizar(actor,false,ct);return Dto(await Config(ct));}

    public async Task<ConfiguracionFidelidadConsulta> GuardarConfiguracionAsync(Guid actor,GuardarConfiguracionFidelidad datos,CancellationToken ct)
    {
        ExigirModoAnterior();
        Validator.ValidateObject(datos,new(datos),true);
        try{return await tx.EjecutarAsync(async()=>
        {
            await Autorizar(actor,false,ct);var cfg=await Config(ct);
            Exigir(cfg.Version==datos.Version && cfg.Version<9007199254740991L,409,"La configuración cambió; recarga antes de guardar.");
            cfg.Activa=datos.Activa;cfg.VisitasRequeridas=datos.VisitasRequeridas;cfg.Recompensa=datos.Recompensa?.Trim()??"";
            cfg.Version++;cfg.ActualizadoEnUtc=Ahora();
            foreach(var tarjeta in await db.Set<TarjetaFidelidad>().Where(t=>t.Sellos>=cfg.VisitasRequeridas).ToListAsync(ct))
                Completar(tarjeta,cfg,actor,"Tarjeta completada al cambiar la configuración");
            return Dto(cfg);
        },ct);}catch(DbUpdateConcurrencyException){throw new OperacionException(409,"La configuración o una tarjeta cambió; recarga antes de guardar.");}
    }

    public async Task<TarjetaFidelidadConsulta> ConsultarAsync(Guid actor,Guid usuario,bool operativa,CancellationToken ct)
    {
        if(operativa)await Autorizar(actor,true,ct);else Exigir(actor==usuario,403,"Solo puedes consultar tu tarjeta.");
        await Cliente(usuario,!operativa,ct);return await Leer(usuario,operativa,ct);
    }

    public async Task<TarjetaFidelidadConsulta> AjustarAsync(Guid actor,Guid usuario,AjustarFidelidad datos,CancellationToken ct)
    {
        ExigirModoAnterior();
        Validator.ValidateObject(datos,new(datos),true);
        Exigir(datos.IdOperacion!=Guid.Empty && datos.Cambio!=0 && datos.Motivo.Trim().Length>=3,400,"Indica operación válida, cambio distinto de cero y motivo de al menos tres caracteres.");
        var hash=Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new{usuario,datos.Cambio,motivo=datos.Motivo.Trim()},Json)));
        try{return await tx.EjecutarAsync(async()=>
        {
            await Autorizar(actor,false,ct);
            var anterior=await Recuperar(actor,usuario,datos.IdOperacion,hash,ct);if(anterior is not null)return anterior;
            await Cliente(usuario,true,ct);var cfg=await Config(ct);Exigir(cfg.Activa,409,"La tarjeta está desactivada; actívala antes de ajustar sellos.");
            var tarjeta=await db.Set<TarjetaFidelidad>().SingleOrDefaultAsync(t=>t.Id==usuario,ct);
            Exigir((tarjeta?.Sellos??0)+datos.Cambio>=0,400,"El ajuste dejaría sellos negativos.");
            if(tarjeta is null){tarjeta=new(){Id=usuario};db.Add(tarjeta);}
            tarjeta.Sellos+=datos.Cambio;Movimiento(tarjeta,actor,TipoMovimientoFidelidad.Ajuste,datos.Cambio,datos.Motivo.Trim());
            Completar(tarjeta,cfg,actor,"Tarjeta completada por ajuste administrativo");tarjeta.Version=Guid.NewGuid();
            // Lectura del resultado dentro de esta misma transacción, después de persistir los movimientos.
            await db.SaveChangesAsync(ct);var resultado=await Leer(usuario,true,ct);
            db.Add(new OperacionFidelidad{Id=datos.IdOperacion,UsuarioId=usuario,ActorId=actor,SolicitudHash=hash,FechaUtc=Ahora(),Resultado=JsonSerializer.SerializeToElement(resultado,Json)});
            return resultado;
        },ct);}
        catch(OperacionException e)when(e.Status==409)
        {await Autorizar(actor,false,ct);var anterior=await Recuperar(actor,usuario,datos.IdOperacion,hash,ct);if(anterior is not null)return anterior;throw;}
        catch(DbUpdateConcurrencyException){throw new OperacionException(409,"La tarjeta cambió; reintenta con el mismo IdOperacion.");}
    }

    public async Task RegistrarVisitaAsync(Guid actor,ReservaWeb reserva,CancellationToken ct)
    {
        if (ModoPaquetes || reserva.EsCanjePremio) return;
        await Autorizar(actor,true,ct);
        Exigir(reserva.EstadoAsistencia==EstadoAsistenciaReserva.Utilizada,409,"La reserva todavía no está utilizada.");
        if(!await db.PerfilesUsuario.AnyAsync(p=>p.Id==reserva.UsuarioId && p.Rol==RolUsuario.Cliente,ct))return;
        var cfg=await Config(ct);
        var tarjeta=await db.Set<TarjetaFidelidad>().SingleOrDefaultAsync(t=>t.Id==reserva.UsuarioId,ct);
        if(tarjeta is null){tarjeta=new(){Id=reserva.UsuarioId};db.Add(tarjeta);}
        tarjeta.TotalVisitas++;
        // Solo premios existentes ANTES de esta llegada QR; el premio ganado ahora espera otra visita.
        if(reserva.LlegadaConQr)
            foreach(var premio in await db.Set<RecompensaFidelidad>().Where(r=>r.UsuarioId==reserva.UsuarioId && r.EntregadaEnUtc==null && r.HabilitadaEnReservaId==null).ToListAsync(ct))
                premio.HabilitadaEnReservaId=reserva.Id;
        var dia=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(Ahora(),TimeZoneInfo.FindSystemTimeZoneById("America/Cancun")));
        if(cfg.Activa && reserva.LlegadaConQr && tarjeta.UltimoDiaSello!=dia)
        {
            tarjeta.UltimoDiaSello=dia;tarjeta.Sellos++;
            Movimiento(tarjeta,actor,TipoMovimientoFidelidad.Sello,1,"Visita registrada con QR",reserva.Id);
            Completar(tarjeta,cfg,actor,"Tarjeta completada por visita");
        }
        tarjeta.Version=Guid.NewGuid();
    }

    public async Task<TarjetaFidelidadConsulta> CanjearAsync(Guid actor,Guid usuario,CanjearFidelidad datos,CancellationToken ct)
    {
        ExigirModoAnterior();
        Exigir(datos.IdOperacion!=Guid.Empty,400,"Se requiere un IdOperacion válido.");
        var hash=Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new{usuario,accion="canje"},Json)));
        try{return await tx.EjecutarAsync(async()=>
        {
            await Autorizar(actor,true,ct);var anterior=await Recuperar(actor,usuario,datos.IdOperacion,hash,ct);if(anterior is not null)return anterior;
            await Cliente(usuario,true,ct);
            var premio=await db.Set<RecompensaFidelidad>().Where(r=>r.UsuarioId==usuario && r.EntregadaEnUtc==null && r.HabilitadaEnReservaId!=null)
                .OrderBy(r=>r.GeneradaEnUtc).ThenBy(r=>r.Id).FirstOrDefaultAsync(ct);
            Exigir(premio is not null,409,"No hay recompensas canjeables: se requiere la siguiente visita registrada con QR.");
            var visita=await db.ReservasWeb.SingleAsync(r=>r.Id==premio!.HabilitadaEnReservaId,ct);
            Exigir(visita.UsuarioId==usuario && visita.EstadoAsistencia==EstadoAsistenciaReserva.Utilizada && visita.LlegadaConQr,409,"La visita QR que habilita el premio no es válida.");
            var tarjeta=await db.Set<TarjetaFidelidad>().SingleAsync(t=>t.Id==usuario,ct);
            premio!.EntregadaEnUtc=Ahora();premio.EntregadaPorId=actor;tarjeta.Version=Guid.NewGuid();
            Movimiento(tarjeta,actor,TipoMovimientoFidelidad.Canje,0,"Recompensa entregada",visita.Id);
            await db.SaveChangesAsync(ct);var resultado=(await Leer(usuario,true,ct)) with{RecompensaEntregada=new(premio.Id,premio.Descripcion,premio.VisitasRequeridas,visita.Id,premio.EntregadaEnUtc.Value)};
            db.Add(new OperacionFidelidad{Id=datos.IdOperacion,UsuarioId=usuario,ActorId=actor,SolicitudHash=hash,FechaUtc=Ahora(),Resultado=JsonSerializer.SerializeToElement(resultado,Json)});
            return resultado;
        },ct);}
        catch(OperacionException e)when(e.Status==409){await Autorizar(actor,true,ct);var anterior=await Recuperar(actor,usuario,datos.IdOperacion,hash,ct);if(anterior is not null)return anterior;throw;}
        catch(DbUpdateConcurrencyException){throw new OperacionException(409,"La tarjeta cambió; reintenta con el mismo IdOperacion.");}
    }

    private async Task<TarjetaFidelidadConsulta?> Recuperar(Guid actor,Guid usuario,Guid op,string hash,CancellationToken ct)
    {
        var anterior=await db.Set<OperacionFidelidad>().AsNoTracking().SingleOrDefaultAsync(o=>o.Id==op,ct);if(anterior is null)return null;
        Exigir(anterior.ActorId==actor && anterior.UsuarioId==usuario && anterior.SolicitudHash==hash,409,"El IdOperacion corresponde a otro ajuste o usuario.");
        return anterior.Resultado.Deserialize<TarjetaFidelidadConsulta>(Json)!;
    }
    private void Completar(TarjetaFidelidad t,ConfiguracionFidelidad c,Guid actor,string motivo)
    {
        while(t.Sellos>=c.VisitasRequeridas)
        {
            t.Sellos-=c.VisitasRequeridas;
            db.Add(new RecompensaFidelidad{Id=Guid.NewGuid(),UsuarioId=t.Id,Descripcion=c.Recompensa,VisitasRequeridas=c.VisitasRequeridas,GeneradaEnUtc=Ahora()});
            Movimiento(t,actor,TipoMovimientoFidelidad.Recompensa,-c.VisitasRequeridas,motivo);
        }
        t.Version=Guid.NewGuid();
    }
    private void Movimiento(TarjetaFidelidad t,Guid actor,TipoMovimientoFidelidad tipo,int cambio,string motivo,Guid? reservaId=null)
    {t.Secuencia++;db.Add(new MovimientoFidelidad{Id=Guid.NewGuid(),UsuarioId=t.Id,ActorId=actor,Tipo=tipo,ReservaId=reservaId,Cambio=cambio,Motivo=motivo,FechaUtc=Ahora(),Secuencia=t.Secuencia});}
    private async Task<TarjetaFidelidadConsulta> Leer(Guid usuario,bool operativa,CancellationToken ct)
    {
        await using var lectura=db.Database.IsRelational() && db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct) : null;
        var cfg=await db.Set<ConfiguracionFidelidad>().AsNoTracking().SingleAsync(ct);
        var t=await db.Set<TarjetaFidelidad>().AsNoTracking().SingleOrDefaultAsync(t=>t.Id==usuario,ct);
        var historial=await db.Set<MovimientoFidelidad>().AsNoTracking().Where(m=>m.UsuarioId==usuario).OrderByDescending(m=>m.Secuencia).Take(20)
            .Select(m=>new MovimientoFidelidadConsulta(m.Id,m.Tipo,m.FechaUtc,m.ReservaId,null,m.Cambio,m.Motivo,operativa?(Guid?)m.ActorId:null)).ToListAsync(ct);
        return new(cfg.Activa && !ModoPaquetes,cfg.VisitasRequeridas,cfg.Recompensa,t?.Sellos??0,await db.Set<RecompensaFidelidad>().CountAsync(r=>r.UsuarioId==usuario && r.EntregadaEnUtc==null,ct),t?.TotalVisitas??0,historial,await responsivas.DisponibleAsync(ct) && !ModoPaquetes,ModoPaquetes ? 0 : await db.Set<RecompensaFidelidad>().CountAsync(r=>r.UsuarioId==usuario && r.EntregadaEnUtc==null && r.HabilitadaEnReservaId!=null,ct));
    }
    private Task<ConfiguracionFidelidad> Config(CancellationToken ct)=>db.Set<ConfiguracionFidelidad>().SingleAsync(ct);
    private async Task Autorizar(Guid actor,bool recepcion,CancellationToken ct)
    {Exigir(await db.PerfilesUsuario.AsNoTracking().AnyAsync(p=>p.Id==actor && p.Activo && (p.Rol==RolUsuario.Administrador || recepcion && p.Rol==RolUsuario.Recepcion),ct),403,"No tienes permiso para gestionar fidelidad.");}
    private async Task Cliente(Guid usuario,bool activo,CancellationToken ct)
    {
        var p=await db.PerfilesUsuario.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==usuario && p.Rol==RolUsuario.Cliente,ct);
        Exigir(p is not null,404,"Cliente inexistente.");Exigir(!activo || p!.Activo,409,"El cliente está inactivo.");
    }
    private DateTime Ahora()=>reloj.GetUtcNow().UtcDateTime;
    private ConfiguracionFidelidadConsulta Dto(ConfiguracionFidelidad c)=>new(c.Activa && !ModoPaquetes,c.VisitasRequeridas,c.Recompensa,c.Version,c.ActualizadoEnUtc);
    private static void Exigir(bool condicion,int status,string mensaje){if(!condicion)throw new OperacionException(status,mensaje);}
}
