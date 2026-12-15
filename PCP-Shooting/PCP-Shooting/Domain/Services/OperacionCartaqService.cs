using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Domain.Services;

public sealed class OperacionCartaqService(PcpShootingDbContext db,ITransaccionesPersistence tx,TimeProvider reloj,IOptions<ClipSandboxOptions> clip)
{
    public async Task<MembresiaVigente?> VigenteAsync(Guid actor,Guid persona,CancellationToken ct)
    {
        var perfil=await db.PerfilesUsuario.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==actor && p.Activo,ct);
        Exigir(perfil!=null,403,"La cuenta requiere estar activa.");
        var p=await db.Set<ClientePersona>().AsNoTracking().SingleOrDefaultAsync(p=>p.Id==persona && p.Activo && (p.UsuarioId==actor || p.TutorUsuarioId==actor || perfil!.Rol==RolUsuario.Administrador || perfil.Rol==RolUsuario.Recepcion),ct);
        Exigir(p!=null,404,"Perfil personal inexistente.");
        var hoy=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(reloj.GetUtcNow(),TimeZoneInfo.FindSystemTimeZoneById("America/Cancun")).DateTime);
        var vigente=await db.Set<ContratacionCartaq>().AsNoTracking().Where(c=>c.ClientePersonaId==persona && c.Entorno==clip.Value.Environment && c.Estado==EstadoContratacionCartaq.Activada && c.InicioPropuesto<=hoy && c.FinPropuestoExclusivo>hoy)
            .OrderByDescending(c=>c.InicioPropuesto).Select(c=>new MembresiaVigente(c.Id,c.InicioPropuesto!.Value,c.FinPropuestoExclusivo!.Value)).FirstOrDefaultAsync(ct);
        if(vigente!=null || p!.UsuarioId==null)return vigente;
        return await db.Membresias.AsNoTracking().Where(m=>m.UsuarioId==p.UsuarioId && m.Pago.Estado==EstadoPago.Confirmado && m.InicioVigencia<=hoy && m.FinVigenciaExclusivo>hoy)
            .OrderByDescending(m=>m.InicioVigencia).Select(m=>new MembresiaVigente(m.Id,m.InicioVigencia,m.FinVigenciaExclusivo)).FirstOrDefaultAsync(ct);
    }
    public async Task<ContratacionCartaqConsulta> AprobarAsync(Guid actor,Guid id,AprobarRevisionCartaq datos,CancellationToken ct)
    {
        await Escribir(async()=>{
            await Personal(actor,false,ct);
            var c=await db.Set<ContratacionCartaq>().SingleOrDefaultAsync(c=>c.Id==id,ct)??throw new OperacionException(404,"Contratación inexistente.");
            Exigir(c.Entorno==clip.Value.Environment,409,"La contratación pertenece a otro entorno.");
            if(c.RevisionAprobadaEnUtc.HasValue)return true;
            Exigir(c.Version==datos.Version,409,"Actualiza la contratación antes de revisar.");
            Exigir(c.Estado is EstadoContratacionCartaq.PendientePago or EstadoContratacionCartaq.PagadaPendienteActivacion,409,"La contratación necesita resolver su periodo antes de aprobar.");
            c.RevisionAprobadaEnUtc=reloj.GetUtcNow().UtcDateTime;c.RevisadoPorId=actor;c.Version=Guid.NewGuid();
            if(c.Estado==EstadoContratacionCartaq.PagadaPendienteActivacion) {
                Exigir(await db.Set<PagoCartaq>().AnyAsync(p=>p.ContratacionId==id && p.Estado==EstadoPago.Confirmado && p.Entorno==c.Entorno && p.Importe==c.Total,ct),409,"No existe un pago completo confirmado.");
                c.Estado=EstadoContratacionCartaq.Activada;c.MotivoPendiente="";
            }
            return true;
        },ct);
        var c=await db.Set<ContratacionCartaq>().AsNoTracking().SingleAsync(c=>c.Id==id,ct);
        return new(c.Id,c.UsuarioId,c.ClientePersonaId,c.Tipo,c.Estado,c.Inscripcion,c.Anualidad,c.Total,c.Entorno,c.Version,c.CreadoEnUtc,c.PagoConfirmadoEnUtc,c.InicioPropuesto,c.FinPropuestoExclusivo,c.PagoEfectuadoEnUtc,c.MotivoPendiente,c.RevisionAprobadaEnUtc,c.RevisadoPorId);
    }

    public Task<RegularizacionCartaq> RegularizarAsync(Guid actor,Guid persona,RegularizarCartaq datos,CancellationToken ct)
    {
        Validator.ValidateObject(datos,new ValidationContext(datos),true);
        Exigir(datos.IdOperacion!=Guid.Empty && !string.IsNullOrWhiteSpace(datos.Motivo),400,"Indica operación y motivo de regularización.");
        return Escribir(async()=>{
            await Personal(actor,true,ct);
            var existente=await db.Set<RegularizacionCartaq>().AsNoTracking().SingleOrDefaultAsync(r=>r.Id==datos.IdOperacion,ct);
            if(existente!=null) {Exigir(existente.ActorId==actor && existente.ClientePersonaId==persona && existente.Entorno==clip.Value.Environment && existente.InscripcionCubierta==datos.InscripcionCubierta && existente.Motivo==datos.Motivo.Trim(),409,"Operación usada para otra regularización.");return existente;}
            var p=await db.Set<ClientePersona>().AsNoTracking().SingleOrDefaultAsync(p=>p.Id==persona && p.Activo,ct);
            Exigir(p?.UsuarioId!=null,409,"La regularización requiere al titular de una membresía anterior.");
            Exigir(!await db.Set<ContratacionCartaq>().AnyAsync(c=>c.ClientePersonaId==persona && c.Entorno==clip.Value.Environment,ct),409,"Ya hay contrataciones; no se puede cambiar su base de inscripción.");
            Exigir(!await db.Set<RegularizacionCartaq>().AnyAsync(r=>r.ClientePersonaId==persona && r.Entorno==clip.Value.Environment,ct),409,"El titular ya fue regularizado.");
            var anterior=await db.Membresias.AsNoTracking().Where(m=>m.UsuarioId==p!.UsuarioId && m.Pago.Estado==EstadoPago.Confirmado).OrderByDescending(m=>m.FinVigenciaExclusivo).ThenBy(m=>m.Id).FirstOrDefaultAsync(ct);
            Exigir(anterior!=null,409,"No hay membresía anterior con pago confirmado.");
            var r=new RegularizacionCartaq {Id=datos.IdOperacion,ClientePersonaId=persona,MembresiaAnteriorId=anterior!.Id,Entorno=clip.Value.Environment,InscripcionCubierta=datos.InscripcionCubierta,ActorId=actor,RegistradoEnUtc=reloj.GetUtcNow().UtcDateTime,InicioVigencia=anterior.InicioVigencia,FinVigenciaExclusivo=anterior.FinVigenciaExclusivo,Motivo=datos.Motivo.Trim()};
            db.Add(r);return r;
        },ct);
    }
    public async Task<ConfiguracionCartaqConsulta> ConfiguracionAsync(CancellationToken ct)
    {
        var c=await db.Set<ConfiguracionCartaq>().AsNoTracking().SingleOrDefaultAsync(ct);
        return new(c?.Version??Guid.Empty,c?.TarifaBaseRecarga,c?.UnidadRecarga,c?.TarifaBaseRecarga is decimal tarifa?decimal.Round(tarifa*0.5m,2,MidpointRounding.AwayFromZero):null);
    }
    public async Task<ConfiguracionCartaqConsulta> GuardarAsync(Guid actor,GuardarConfiguracionCartaq datos,CancellationToken ct)
    {
        Validator.ValidateObject(datos,new ValidationContext(datos),true);
        var unidad=string.IsNullOrWhiteSpace(datos.UnidadRecarga)?null:datos.UnidadRecarga.Trim();
        Exigir(datos.TarifaBaseRecarga.HasValue==(unidad!=null) && (!datos.TarifaBaseRecarga.HasValue || decimal.Round(datos.TarifaBaseRecarga.Value,2)==datos.TarifaBaseRecarga),400,"Indica tarifa con dos decimales y unidad, o deja ambas vacías.");
        await Escribir(async()=>{
            await Personal(actor,true,ct);var c=await db.Set<ConfiguracionCartaq>().SingleOrDefaultAsync(ct);
            Exigir((c?.Version??Guid.Empty)==datos.Version,409,"La configuración cambió; actualiza antes de guardar.");
            if(c==null){c=new();db.Add(c);}c.TarifaBaseRecarga=datos.TarifaBaseRecarga;c.UnidadRecarga=unidad;c.Version=Guid.NewGuid();c.ActualizadoPorId=actor;c.ActualizadoEnUtc=reloj.GetUtcNow().UtcDateTime;return true;
        },ct);
        return await ConfiguracionAsync(ct);
    }
    private async Task Personal(Guid actor,bool soloAdmin,CancellationToken ct)=>Exigir(await db.PerfilesUsuario.AsNoTracking().AnyAsync(p=>p.Id==actor && p.Activo && (p.Rol==RolUsuario.Administrador || !soloAdmin && p.Rol==RolUsuario.Recepcion),ct),403,"No tienes permiso para gestionar CARTAQ.");
    private async Task<T> Escribir<T>(Func<Task<T>> op,CancellationToken ct){if(db.Database.IsRelational())return await tx.EjecutarAsync(op,ct);var r=await op();await db.SaveChangesAsync(ct);return r;}
    private static void Exigir(bool ok,int estado,string mensaje){if(!ok)throw new OperacionException(estado,mensaje);}
}
