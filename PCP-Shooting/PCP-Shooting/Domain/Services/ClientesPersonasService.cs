using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class ClientesPersonasService(PcpShootingDbContext db,ITransaccionesPersistence tx,TimeProvider reloj,
    IMatriculasClientes matriculas) : IClientesPersonasService
{
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    private string? numeroIntentado;
    private static readonly Expression<Func<ClientePersona,ClientePersonaConsulta>> Proyectar=p=>new(p.Id,p.NumeroCliente,
        p.UsuarioId!=null?TipoClientePersona.Adulto:TipoClientePersona.Menor,p.UsuarioId!=null?p.Usuario!.Nombre:p.NombreMenor!,p.Nacimiento,
        p.UsuarioId,p.TutorUsuarioId,p.Activo && (p.UsuarioId!=null?p.Usuario!.Activo:p.Tutor!.Activo),p.Version,p.CreadoEnUtc);

    public async Task<ClientePersonaConsulta?> PropioAsync(Guid actor,CancellationToken ct)
    {
        await Autorizar(actor,false,ct);
        return await db.Set<ClientePersona>().AsNoTracking().Where(p=>p.UsuarioId==actor).Select(Proyectar).SingleOrDefaultAsync(ct);
    }

    public Task<ClientePersonaConsulta> GuardarPropioAsync(Guid actor,GuardarClientePropio datos,CancellationToken ct)
    {
        Validar(datos);Exigir(datos.Nacimiento!.Value<=Hoy().AddYears(-18),400,"La cuenta del adulto/tutor requiere una fecha de nacimiento de mayor de edad.");
        return Escribir(actor,false,datos.IdOperacion,Hash(new{accion="propio",actor,datos.Version,datos.Nacimiento}),async()=>
        {
            var p=await db.Set<ClientePersona>().SingleOrDefaultAsync(p=>p.UsuarioId==actor,ct);
            if(p is null)
            {
                Exigir(datos.Version is null,409,"El perfil personal no existe; recarga antes de guardar.");
                p=new(){Id=Guid.NewGuid(),UsuarioId=actor,NumeroCliente=await Numero(ct),CreadoEnUtc=Ahora()};db.Add(p);
            }
            else Exigir(datos.Version==p.Version,409,"Los datos personales cambiaron; recarga antes de guardar.");
            p.Nacimiento=datos.Nacimiento;p.Version=Guid.NewGuid();return p;
        },ct);
    }

    public async Task<PaginaConsulta<ClientePersonaConsulta>> MenoresAsync(Guid actor,Guid tutor,bool administracion,FiltroPagina filtro,CancellationToken ct)
    {
        Validar(filtro);await Autorizar(actor,administracion,ct);Exigir(administracion || actor==tutor,403,"Solo puedes consultar tus menores vinculados.");
        return await PaginacionConsulta.CrearAsync(db.Set<ClientePersona>().AsNoTracking().Where(p=>p.TutorUsuarioId==tutor)
            .OrderBy(p=>p.NombreMenor).ThenBy(p=>p.Id).Select(Proyectar),filtro,ct);
    }

    public async Task<ClientePersonaConsulta?> MenorAsync(Guid actor,Guid menor,bool administracion,CancellationToken ct)
    {
        await Autorizar(actor,administracion,ct);
        return await db.Set<ClientePersona>().AsNoTracking().Where(p=>p.Id==menor && p.TutorUsuarioId!=null && (administracion || p.TutorUsuarioId==actor)).Select(Proyectar).SingleOrDefaultAsync(ct);
    }

    public Task<ClientePersonaConsulta> CrearMenorAsync(Guid actor,Guid tutor,bool administracion,CrearMenorCliente datos,CancellationToken ct)
    {
        Validar(datos);Nombre(datos.Nombre);
        return Escribir(actor,administracion,datos.IdOperacion,Hash(new{accion="alta-menor",tutor,nombre=datos.Nombre.Trim(),datos.Nacimiento}),async()=>
        {
            Exigir(administracion || actor==tutor,403,"Solo puedes registrar menores vinculados a tu cuenta.");
            NacimientoMenor(datos.Nacimiento!.Value);await Tutor(tutor,ct);
            var p=new ClientePersona{Id=Guid.NewGuid(),TutorUsuarioId=tutor,NombreMenor=datos.Nombre.Trim(),Nacimiento=datos.Nacimiento,
                NumeroCliente=await Numero(ct),CreadoEnUtc=Ahora()};db.Add(p);return p;
        },ct);
    }

    public Task<ClientePersonaConsulta> EditarMenorAsync(Guid actor,Guid menor,bool administracion,EditarMenorCliente datos,CancellationToken ct)
    {
        Validar(datos);Nombre(datos.Nombre);Exigir(datos.Version!=Guid.Empty,400,"Indica una versión válida.");
        Exigir(datos.Nacimiento!.Value<=Hoy(),400,"La fecha de nacimiento no puede ser futura.");
        return Escribir(actor,administracion,datos.IdOperacion,Hash(new{accion="editar-menor",menor,datos.Version,nombre=datos.Nombre.Trim(),datos.Nacimiento,datos.Activo}),async()=>
        {
            var p=await db.Set<ClientePersona>().SingleOrDefaultAsync(p=>p.Id==menor && p.TutorUsuarioId!=null && (administracion || p.TutorUsuarioId==actor),ct);
            Exigir(p is not null,404,"Menor inexistente o no vinculado a tu cuenta.");await Tutor(p!.TutorUsuarioId!.Value,ct);
            Exigir(p.Version==datos.Version,409,"El perfil cambió; recarga antes de guardar.");
            // Cumplir 18 no elimina la identidad ni cambia la matrícula. La transición a cuenta propia es otra operación.
            if(datos.Nacimiento!=p.Nacimiento)NacimientoMenor(datos.Nacimiento.Value);
            p.NombreMenor=datos.Nombre.Trim();p.Nacimiento=datos.Nacimiento;p.Activo=datos.Activo;p.Version=Guid.NewGuid();return p;
        },ct);
    }

    public async Task<BeneficiarioClienteConsulta?> BeneficiarioAsync(Guid actor,string numero,CancellationToken ct)
    {
        Exigir(Regex.IsMatch(numero??"","^[1-9][0-9]{8}$"),400,"La matrícula debe tener nueve dígitos, sin cero inicial.");
        await Autorizar(actor,false,ct);
        var operador=await db.PerfilesUsuario.AnyAsync(p=>p.Id==actor && (p.Rol==RolUsuario.Administrador || p.Rol==RolUsuario.Recepcion),ct);
        return await db.Set<ClientePersona>().AsNoTracking().Where(p=>p.NumeroCliente==numero && p.Activo &&
            (p.UsuarioId!=null && p.Usuario!.Activo || p.TutorUsuarioId!=null && p.Tutor!.Activo && (p.TutorUsuarioId==actor || operador)))
            .Select(p=>new BeneficiarioClienteConsulta(p.Id,p.NumeroCliente,p.UsuarioId!=null?TipoClientePersona.Adulto:TipoClientePersona.Menor,
                p.UsuarioId!=null?p.Usuario!.Nombre:p.NombreMenor!)).SingleOrDefaultAsync(ct);
    }

    private async Task<ClientePersonaConsulta> Escribir(Guid actor,bool administracion,Guid operacion,string hash,
        Func<Task<ClientePersona>> cambiar,CancellationToken ct)
    {
        Exigir(operacion!=Guid.Empty,400,"Indica un IdOperacion válido.");
        for(var intento=0;intento<5;intento++)
        {
            numeroIntentado=null;
            try{return await tx.EjecutarAsync(async()=>
            {
                await Autorizar(actor,administracion,ct);var anterior=await Recuperar(actor,operacion,hash,ct);if(anterior is not null)return anterior;
                var p=await cambiar();await db.SaveChangesAsync(ct);
                var resultado=await db.Set<ClientePersona>().AsNoTracking().Where(c=>c.Id==p.Id).Select(Proyectar).SingleAsync(ct);
                db.Add(new OperacionClientePersona{Id=operacion,ActorId=actor,ClienteId=p.Id,SolicitudHash=hash,Resultado=JsonSerializer.SerializeToElement(resultado,Json),FechaUtc=Ahora()});return resultado;
            },ct);}
            catch(OperacionException e)when(e.Status==409)
            {
                await Autorizar(actor,administracion,ct);var anterior=await Recuperar(actor,operacion,hash,ct);if(anterior is not null)return anterior;
                if(numeroIntentado is not null && await db.Set<ClientePersona>().AsNoTracking().AnyAsync(p=>p.NumeroCliente==numeroIntentado,ct))continue;
                throw;
            }
            catch(DbUpdateConcurrencyException){throw new OperacionException(409,"El perfil cambió; reintenta con el mismo IdOperacion.");}
        }
        throw new OperacionException(503,"No se pudo asignar una matrícula única; reintenta con el mismo IdOperacion.");
    }

    private async Task<string> Numero(CancellationToken ct)
    {
        for(var i=0;i<10;i++)
        {
            var numero=matriculas.Generar();Exigir(Regex.IsMatch(numero,"^[1-9][0-9]{8}$"),503,"No se pudo generar una matrícula válida.");
            if(!await db.Set<ClientePersona>().AnyAsync(p=>p.NumeroCliente==numero,ct)){numeroIntentado=numero;return numero;}
        }
        throw new OperacionException(503,"No se pudo asignar una matrícula única; reintenta con el mismo IdOperacion.");
    }
    private async Task<ClientePersonaConsulta?> Recuperar(Guid actor,Guid op,string hash,CancellationToken ct)
    {
        var o=await db.Set<OperacionClientePersona>().AsNoTracking().SingleOrDefaultAsync(o=>o.Id==op,ct);if(o is null)return null;
        Exigir(o.ActorId==actor && o.SolicitudHash==hash,409,"El IdOperacion ya pertenece a otra operación o usuario.");return o.Resultado.Deserialize<ClientePersonaConsulta>(Json)!;
    }
    private async Task Tutor(Guid id,CancellationToken ct)
    {
        var t=await db.Set<ClientePersona>().AsNoTracking().Where(p=>p.UsuarioId==id && p.Activo && p.Usuario!.Activo).SingleOrDefaultAsync(ct);
        Exigir(t is not null && t.Nacimiento.HasValue && t.Nacimiento.Value<=Hoy().AddYears(-18),409,"El tutor debe tener cuenta activa y completar su fecha de nacimiento de mayor de edad.");
    }
    private async Task Autorizar(Guid actor,bool administracion,CancellationToken ct)=>Exigir(await db.PerfilesUsuario.AsNoTracking().AnyAsync(p=>p.Id==actor && p.Activo && (!administracion || p.Rol==RolUsuario.Administrador || p.Rol==RolUsuario.Recepcion),ct),403,"No tienes permiso para gestionar estos perfiles.");
    private DateTime Ahora()=>reloj.GetUtcNow().UtcDateTime;
    private DateOnly Hoy()=>DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(Ahora(),TimeZoneInfo.FindSystemTimeZoneById("America/Cancun")));
    private void NacimientoMenor(DateOnly fecha)=>Exigir(fecha<=Hoy() && fecha>Hoy().AddYears(-18),400,"Indica la fecha de nacimiento válida de un menor de edad.");
    private static void Nombre(string nombre)=>Exigir(nombre.Trim().Length>0,400,"El nombre es obligatorio.");
    private static string Hash(object datos)=>Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(datos,Json)));
    private static void Validar(object datos)=>Validator.ValidateObject(datos,new(datos),true);
    private static void Exigir(bool condicion,int status,string mensaje){if(!condicion)throw new OperacionException(status,mensaje);}
}
