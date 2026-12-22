using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Domain.Services;

public sealed class ResponsivasService(PcpShootingDbContext db,ITransaccionesPersistence tx,TimeProvider reloj,IOptions<ResponsivasOptions> opciones) : IResponsivasReserva
{
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    private bool ExigirAdultos => opciones.Value.AdultosRequierenResponsiva;
    public bool Disponible=>true;
    public Task<bool> DisponibleAsync(CancellationToken ct)=>db.Set<ConfiguracionResponsivas>().AsNoTracking().AnyAsync(c=>db.Set<DocumentoResponsiva>().Any(d=>((ExigirAdultos && d.Id==c.DocumentoActivoId) || d.Id==c.DocumentoMenoresId) && d.EsOficial),ct);
    private DateTime Ahora(){var t=reloj.GetUtcNow().UtcDateTime;return new(t.Ticks-t.Ticks%10,DateTimeKind.Utc);}

    public async Task<DocumentoResponsivaGestion> CrearDocumentoAsync(Guid actor,CrearDocumentoResponsiva datos,CancellationToken ct)
    {
        Validar(datos);Exigir(datos.IdOperacion!=Guid.Empty && !string.IsNullOrWhiteSpace(datos.CodigoVersion) && !string.IsNullOrWhiteSpace(datos.Titulo) && !string.IsNullOrWhiteSpace(datos.TextoMarkdown),400,"Indica operación, versión y contenido válidos.");
        Exigir(!datos.EsOficial || !string.IsNullOrWhiteSpace(datos.ReferenciaAprobacionCliente),400,"Un documento oficial requiere la referencia de aprobación del cliente.");
        var texto=datos.TextoMarkdown.Replace("\r\n","\n").Replace("\r","\n").Trim();
        var hash=Hash(new{actor,codigo=datos.CodigoVersion.Trim(),titulo=datos.Titulo.Trim(),texto,datos.EsOficial,referencia=datos.ReferenciaAprobacionCliente?.Trim()});
        var lugar=string.IsNullOrWhiteSpace(datos.Lugar)?null:datos.Lugar.Trim();
        Exigir(datos.AplicaA!="General" || lugar==null,400,"Selecciona Adultos o Menores para definir el lugar.");
        if(datos.AplicaA!="General") hash=Hash(new{hash,datos.AplicaA,lugar});
        return await Escribir(async()=>{
            await Personal(actor,true,ct);var d=await db.Set<DocumentoResponsiva>().SingleOrDefaultAsync(d=>d.Id==datos.IdOperacion,ct);
            if(d!=null){Exigir(d.CreadoPorId==actor && d.SolicitudHash==hash,409,"Operación utilizada para otro documento.");return Gestion(d);}
            Exigir(!await db.Set<DocumentoResponsiva>().AnyAsync(d=>d.CodigoVersion==datos.CodigoVersion.Trim(),ct),409,"El código de versión ya existe; crea otra versión.");
            d=new(){Id=datos.IdOperacion,AplicaA=datos.AplicaA,Lugar=lugar,CodigoVersion=datos.CodigoVersion.Trim(),Titulo=datos.Titulo.Trim(),TextoMarkdown=texto,TextoHash=HashTexto(texto),EsOficial=datos.EsOficial,ReferenciaAprobacionCliente=string.IsNullOrWhiteSpace(datos.ReferenciaAprobacionCliente)?null:datos.ReferenciaAprobacionCliente.Trim(),CreadoPorId=actor,CreadoEnUtc=Ahora(),SolicitudHash=hash};db.Add(d);return Gestion(d);
        },ct);
    }
    public async Task<PaginaConsulta<DocumentoResponsivaGestion>> DocumentosAsync(Guid actor,FiltroPagina filtro,CancellationToken ct)
    {
        await Personal(actor,true,ct);Validar(filtro);
        return await PaginacionConsulta.CrearAsync(db.Set<DocumentoResponsiva>().AsNoTracking().OrderByDescending(d=>d.CreadoEnUtc).ThenByDescending(d=>d.Id)
            .Select(d=>new DocumentoResponsivaGestion(new DocumentoResponsivaConsulta(d.Id,d.CodigoVersion,d.Titulo,d.TextoMarkdown,d.TextoHash,d.EsOficial,d.AplicaA,d.Lugar),d.ReferenciaAprobacionCliente,d.CreadoEnUtc,d.CreadoPorId)),filtro,ct);
    }
    public async Task<DocumentoActivoResponsivaConsulta> ActivoAsync(CancellationToken ct)
    {
        var cfg=await db.Set<ConfiguracionResponsivas>().AsNoTracking().SingleOrDefaultAsync(ct);
        var adultos=await BuscarDocumento(cfg?.DocumentoActivoId,ct);
        var menores=cfg?.DocumentoMenoresId==cfg?.DocumentoActivoId?adultos:await BuscarDocumento(cfg?.DocumentoMenoresId,ct);
        return new(cfg?.Version??Guid.Empty,adultos?.Id==menores?.Id?adultos:null,adultos,menores,ExigirAdultos);
    }

    private async Task<DocumentoResponsivaConsulta?> BuscarDocumento(Guid? id,CancellationToken ct)
    {
        if(id==null)return null;
        var d=await db.Set<DocumentoResponsiva>().AsNoTracking().SingleOrDefaultAsync(d=>d.Id==id,ct);
        return d==null?null:Documento(d);
    }
    public async Task<DocumentoActivoResponsivaConsulta> ActivarAsync(Guid actor,ActivarDocumentoResponsiva datos,CancellationToken ct)
    {
        await Escribir(async()=>{
            await Personal(actor,true,ct);var cfg=await db.Set<ConfiguracionResponsivas>().SingleOrDefaultAsync(ct);
            Exigir((cfg?.Version??Guid.Empty)==datos.Version,409,"La selección cambió; vuelve a consultarla.");
            var doc=await BuscarDocumento(datos.DocumentoId,ct);
            Exigir(datos.DocumentoId==null || doc!=null,404,"Documento inexistente.");
            var tipo=datos.AplicaA??doc?.AplicaA??"General";
            Exigir(tipo is "General" or "Adultos" or "Menores",400,"Tipo de documento inválido.");
            Exigir(doc==null || doc.AplicaA==tipo,409,"La versión corresponde a otro tipo de participante.");
            if(cfg==null){cfg=new();db.Add(cfg);}
            Exigir(tipo!="General" || cfg.DocumentoActivoId==cfg.DocumentoMenoresId,409,"Indica el tipo de participante.");
            if(tipo!="Menores")cfg.DocumentoActivoId=datos.DocumentoId;
            if(tipo!="Adultos")cfg.DocumentoMenoresId=datos.DocumentoId;
            cfg.Version=Guid.NewGuid();cfg.ActualizadoPorId=actor;cfg.ActualizadoEnUtc=Ahora();return true;
        },ct);
        return await ActivoAsync(ct);
    }

    public async Task<EstadoResponsivasReserva> PasarAOficialAsync(Guid actor,Guid reserva,CambiarDocumentoResponsiva datos,CancellationToken ct)
    {
        Exigir(datos.IdOperacion!=Guid.Empty && datos.DocumentoId!=Guid.Empty,400,"Indica operación y documento oficial.");var hash=Hash(new{actor,reserva,datos.DocumentoId});
        await Escribir(async()=>{
            await Personal(actor,true,ct);var anterior=await db.Set<CambioDocumentoResponsiva>().AsNoTracking().SingleOrDefaultAsync(c=>c.Id==datos.IdOperacion,ct);
            if(anterior!=null){Exigir(anterior.ActorId==actor && anterior.ReservaId==reserva && anterior.SolicitudHash==hash,409,"Operación usada en otro cambio de documento.");return true;}
            var r=await Reserva(reserva,ct);Exigir(r.PagoConfirmadoEnUtc!=null && r.EstadoAsistencia==EstadoAsistenciaReserva.Pendiente && Ahora()<=r.FinActividadUtc,409,"La reserva ya no admite cambio previo a llegada.");
            var expediente=await db.Set<ExpedienteResponsiva>().SingleOrDefaultAsync(e=>e.Id==reserva,ct)??throw new OperacionException(404,"La reserva no tiene expediente de prueba.");

            var nuevo=await db.Set<DocumentoResponsiva>().AsNoTracking().SingleOrDefaultAsync(d=>d.Id==datos.DocumentoId && d.EsOficial,ct);
            var activo=await ActivoAsync(ct);
            var adultos=nuevo?.AplicaA!="Menores";
            var menores=nuevo?.AplicaA!="Adultos";
            var anteriorId=adultos?expediente.DocumentoId:expediente.DocumentoMenoresId;
            if(nuevo?.AplicaA=="General") anteriorId??=expediente.DocumentoMenoresId;
            var previo=await BuscarDocumento(anteriorId,ct);
            Exigir(previo is {EsOficial:false} && nuevo!=null &&
                (!adultos || activo.Adultos?.Id==nuevo.Id) && (!menores || activo.Menores?.Id==nuevo.Id) &&
                (!adultos || expediente.DocumentoId==null || expediente.DocumentoId==anteriorId) &&
                (!menores || expediente.DocumentoMenoresId==null || expediente.DocumentoMenoresId==anteriorId),
                409,"Solo se permite pasar de prueba al documento oficial activo del mismo tipo.");

            db.Add(new CambioDocumentoResponsiva {Id=datos.IdOperacion,ReservaId=reserva,DocumentoAnteriorId=previo!.Id,DocumentoNuevoId=datos.DocumentoId,ActorId=actor,RegistradoEnUtc=Ahora(),SolicitudHash=hash});
            if(adultos) expediente.DocumentoId=datos.DocumentoId;
            if(menores) expediente.DocumentoMenoresId=datos.DocumentoId;
            return true;
        },ct);
        return await EstadoAsync(actor,reserva,ct);
    }

    public async Task<ResponsivaFirmadaConsulta> FirmarAsync(Guid actor,Guid reserva,Guid participante,FirmarResponsiva datos,CancellationToken ct)
    {
        Validar(datos);Exigir(datos.IdOperacion!=Guid.Empty && datos.DocumentoId!=Guid.Empty && datos.Acepto,400,"Confirma la aceptación, documento y operación.");
        ValidarTrazos(datos.Trazos);var firmaHash=HashFirma(datos.Trazos);var hash=Hash(new{actor,reserva,participante,datos.DocumentoId,datos.Acepto,firmaHash});
        if(datos.Datos!=null) hash=Hash(new{hash,datos.Datos});
        await Escribir(async()=>{
            await Cuenta(actor,ct);var repetida=await db.Set<ResponsivaFirmada>().AsNoTracking().SingleOrDefaultAsync(f=>f.Id==datos.IdOperacion,ct);
            if(repetida!=null){Exigir(repetida.FirmanteId==actor && repetida.ExpedienteId==reserva && repetida.ParticipanteId==participante && repetida.SolicitudHash==hash,409,"IdOperacion utilizado para otra firma.");return true;}
            var r=await Reserva(reserva,ct);var p=r.Participantes.SingleOrDefault(p=>p.Id==participante);Exigir(p!=null,404,"Participante inexistente.");
            var firmante=await Firmante(actor,p!,r,ct);
            Exigir(ExigirAdultos || Edad(p!.Nacimiento,r.Fecha)<18,409,"Este participante adulto no requiere responsiva.");
            Exigir(r.PagoConfirmadoEnUtc!=null && r.EstadoAsistencia==EstadoAsistenciaReserva.Pendiente && Ahora()<=r.FinActividadUtc,409,"La firma requiere reserva pagada, pendiente de llegada y dentro de su vigencia.");
            var expediente=await db.Set<ExpedienteResponsiva>().SingleOrDefaultAsync(e=>e.Id==reserva,ct);
            var menor=Edad(p!.Nacimiento,r.Fecha)<18;
            if(expediente==null){expediente=new(){Id=reserva,CreadoEnUtc=Ahora()};db.Add(expediente);}
            var fijado=menor?expediente.DocumentoMenoresId:expediente.DocumentoId;
            if(fijado==null)
            {
                var cfg=await db.Set<ConfiguracionResponsivas>().AsNoTracking().SingleOrDefaultAsync(ct);
                fijado=menor?cfg?.DocumentoMenoresId:cfg?.DocumentoActivoId;
                if(menor) expediente.DocumentoMenoresId=fijado;
                else expediente.DocumentoId=fijado;
            }
            Exigir(fijado==datos.DocumentoId,409,"La reserva ya tiene otra versión de documento; vuelve a consultarla.");
            var d=await db.Set<DocumentoResponsiva>().AsNoTracking().SingleAsync(d=>d.Id==fijado,ct);Exigir(HashTexto(d.TextoMarkdown)==d.TextoHash,409,"El documento no supera la comprobación de integridad.");
            Exigir(d.AplicaA=="General" || d.AplicaA==(menor?"Menores":"Adultos"),409,"Documento incompatible con el participante.");
            var adicionales=FormularioResponsiva.Validar(d,datos.Datos);
            var vinculo=Vinculo(r,p!);var anterior=await db.Set<ResponsivaFirmada>().AsNoTracking().Where(f=>f.ParticipanteId==participante).OrderByDescending(f=>f.Secuencia).FirstOrDefaultAsync(ct);
            Exigir(anterior==null || anterior.DocumentoId!=d.Id || anterior.VinculoHash!=vinculo || await db.Set<RevisionResponsiva>().AnyAsync(v=>v.FirmaId==anterior.Id && !v.Aprobada,ct),409,"Ya existe una firma pendiente de revisión o aprobada para este participante.");
            var f=new ResponsivaFirmada {Id=datos.IdOperacion,DocumentoId=d.Id,ExpedienteId=reserva,ParticipanteId=participante,ClientePersonaId=p!.ClientePersonaId!.Value,FirmanteId=actor,Secuencia=(anterior?.Secuencia??0)+1,NumeroCliente=p.NumeroCliente!,NombreParticipante=p.Nombre,NacimientoParticipante=p.Nacimiento,EdadParticipante=Edad(p.Nacimiento,r.Fecha),NombreFirmante=firmante.Nombre,NacimientoFirmante=firmante.Cliente!.Nacimiento!.Value,EsTutor=Edad(p.Nacimiento,r.Fecha)<18,NombrePaquete=r.NombrePaquete,FechaReserva=r.Fecha,HoraReserva=r.Hora,ZonaHoraria=r.ZonaHoraria,FirmadoEnUtc=Ahora(),Trazos=JsonSerializer.SerializeToElement(datos.Trazos,Json),FirmaHash=firmaHash,VinculoHash=vinculo,SolicitudHash=hash};
            if(adicionales!=null) f.Datos=JsonSerializer.SerializeToElement(adicionales,Json);
            // El trigger de firma necesita ver el documento fijado en esta misma transacción.
            if(db.Database.IsRelational()) await db.SaveChangesAsync(ct);
            f.EvidenciaHash=Evidencia(f,d);db.Add(f);return true;
        },ct);
        return await ConsultarFirmaAsync(actor,datos.IdOperacion,ct);
    }

    public async Task<RevisionResponsivaConsulta> RevisarAsync(Guid actor,Guid firma,RevisarResponsiva datos,CancellationToken ct)
    {
        Validar(datos);Exigir(datos.IdOperacion!=Guid.Empty && (datos.Aprobada || !string.IsNullOrWhiteSpace(datos.Motivo)),400,"Indica operación y motivo al rechazar una firma.");var motivo=string.IsNullOrWhiteSpace(datos.Motivo)?null:datos.Motivo.Trim();var hash=Hash(new{actor,firma,datos.Aprobada,motivo});
        return await Escribir(async()=>{
            await Personal(actor,false,ct);var previa=await db.Set<RevisionResponsiva>().AsNoTracking().SingleOrDefaultAsync(v=>v.Id==datos.IdOperacion,ct);
            if(previa!=null){Exigir(previa.ActorId==actor && previa.FirmaId==firma && previa.SolicitudHash==hash,409,"Operación usada para otra revisión.");return Revision(previa);}
            var f=await db.Set<ResponsivaFirmada>().AsNoTracking().SingleOrDefaultAsync(f=>f.Id==firma,ct)??throw new OperacionException(404,"Firma inexistente.");
            var r=await Reserva(f.ExpedienteId,ct);var p=r.Participantes.Single(p=>p.Id==f.ParticipanteId);
            Exigir(r.PagoConfirmadoEnUtc!=null && r.EstadoAsistencia==EstadoAsistenciaReserva.Pendiente && Ahora()<=r.FinActividadUtc,409,"La reserva ya no admite revisión previa de llegada.");
            Exigir(!await db.Set<ResponsivaFirmada>().AnyAsync(a=>a.ParticipanteId==f.ParticipanteId && a.Secuencia>f.Secuencia,ct) && f.VinculoHash==Vinculo(r,p),409,"La firma fue sustituida o los datos cambiaron; consulta la reserva.");
            Exigir(!await db.Set<RevisionResponsiva>().AnyAsync(v=>v.FirmaId==firma,ct),409,"La firma ya fue revisada; una corrección requiere otro intento de firma.");
            var expediente=await db.Set<ExpedienteResponsiva>().AsNoTracking().SingleAsync(e=>e.Id==f.ExpedienteId,ct);var d=await db.Set<DocumentoResponsiva>().AsNoTracking().SingleAsync(d=>d.Id==f.DocumentoId,ct);
            Exigir(f.DocumentoId==(f.EsTutor?expediente.DocumentoMenoresId:expediente.DocumentoId),409,"La reserva pasó al documento oficial; necesita una firma nueva.");
            Exigir(Integridad(f,d),409,"La evidencia no supera la comprobación de integridad.");
            var revision=new RevisionResponsiva {Id=datos.IdOperacion,FirmaId=firma,ActorId=actor,Aprobada=datos.Aprobada,Motivo=motivo,RevisadoEnUtc=Ahora(),SolicitudHash=hash};db.Add(revision);return Revision(revision);
        },ct);
    }

    public async Task<ResponsivaFirmadaConsulta> ConsultarFirmaAsync(Guid actor,Guid id,CancellationToken ct)
    {
        var perfil=await Cuenta(actor,ct);var personal=EsPersonal(perfil);
        var f=await db.Set<ResponsivaFirmada>().AsNoTracking().SingleOrDefaultAsync(f=>f.Id==id && (f.FirmanteId==actor || personal),ct)??throw new OperacionException(404,"Firma inexistente.");
        var d=await db.Set<DocumentoResponsiva>().AsNoTracking().SingleAsync(d=>d.Id==f.DocumentoId,ct);
        Exigir(Integridad(f,d),409,"La evidencia no supera la comprobación de integridad.");
        var rev=await db.Set<RevisionResponsiva>().AsNoTracking().SingleOrDefaultAsync(v=>v.FirmaId==id,ct);
        return new(f.Id,f.ExpedienteId,f.ParticipanteId,f.Secuencia,f.NombreParticipante,f.NacimientoParticipante,f.EdadParticipante,f.NumeroCliente,f.NombreFirmante,f.NacimientoFirmante,f.EsTutor,f.NombrePaquete,f.FechaReserva,f.HoraReserva,f.ZonaHoraria,f.FirmadoEnUtc,Documento(d),f.Trazos,f.FirmaHash,f.EvidenciaHash,rev==null?null:Revision(rev),f.Datos?.Deserialize<DatosResponsiva>(Json));
    }

    public async Task<EstadoResponsivasReserva> EstadoAsync(Guid actor,Guid reserva,CancellationToken ct)
    {
        var perfil=await Cuenta(actor,ct);var r=await Reserva(reserva,ct);var personal=EsPersonal(perfil);
        var propias=await db.Set<ClientePersona>().AsNoTracking().Where(p=>p.UsuarioId==actor || p.TutorUsuarioId==actor).ToArrayAsync(ct);var propiasIds=propias.Select(p=>p.Id).ToArray();
        var hoy=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(reloj.GetUtcNow(),TimeZoneInfo.FindSystemTimeZoneById("America/Cancun")).DateTime);
        var adulto=propias.SingleOrDefault(p=>p.UsuarioId==actor && p.Activo && p.Nacimiento.HasValue && Edad(p.Nacimiento.Value,hoy)>=18);
        Exigir(personal || r.UsuarioId==actor || r.Participantes.Any(p=>p.ClientePersonaId.HasValue && propiasIds.Contains(p.ClientePersonaId.Value)),404,"Reserva inexistente.");
        var expediente=await db.Set<ExpedienteResponsiva>().AsNoTracking().SingleOrDefaultAsync(e=>e.Id==reserva,ct);
        var activos=await ActivoAsync(ct);
        var adultos=await BuscarDocumento(expediente?.DocumentoId,ct)??activos.Adultos;
        var menores=await BuscarDocumento(expediente?.DocumentoMenoresId,ct)??activos.Menores;
        var firmas=await db.Set<ResponsivaFirmada>().AsNoTracking().Where(f=>f.ExpedienteId==reserva).ToListAsync(ct);var ids=firmas.Select(f=>f.Id).ToArray();var revisiones=await db.Set<RevisionResponsiva>().AsNoTracking().Where(v=>ids.Contains(v.FirmaId)).ToListAsync(ct);
        var estados=r.Participantes.Where(p=>personal || r.UsuarioId==actor || p.ClientePersonaId.HasValue && propiasIds.Contains(p.ClientePersonaId.Value)).Select(p=>{
            var f=firmas.Where(f=>f.ParticipanteId==p.Id).MaxBy(f=>f.Secuencia);var rev=f==null?null:revisiones.SingleOrDefault(v=>v.FirmaId==f.Id);
            if(!ExigirAdultos && Edad(p.Nacimiento,r.Fecha)>=18)
                return new EstadoResponsivaParticipante(p.Id,p.Nombre,p.NumeroCliente,"NoRequiere",false,false,null,null,[]);
            var documento=Edad(p.Nacimiento,r.Fecha)<18?menores:adultos;
            var cambiado=f!=null && (f.VinculoHash!=Vinculo(r,p) || f.DocumentoId!=documento?.Id);var puedeConsultar=f!=null && (personal || f.FirmanteId==actor);var identidad=propias.SingleOrDefault(c=>c.Id==p.ClientePersonaId);var menor=Edad(p.Nacimiento,r.Fecha)<18;
            var propia=identidad?.Activo==true && (menor?identidad.UsuarioId==null && identidad.TutorUsuarioId==actor:identidad.UsuarioId==actor);
            var puedeFirmar=propia && adulto!=null && identidad!.Nacimiento==p.Nacimiento && identidad.NumeroCliente==p.NumeroCliente && documento!=null && r.PagoConfirmadoEnUtc!=null && r.EstadoAsistencia==EstadoAsistenciaReserva.Pendiente && Ahora()<=r.FinActividadUtc && (f==null || cambiado || rev?.Aprobada==false);
            return new EstadoResponsivaParticipante(p.Id,p.Nombre,p.NumeroCliente,f==null?"Pendiente":cambiado?"DatosCambiados":rev==null?"Firmada":rev.Aprobada?"Revisada":"Rechazada",puedeFirmar,puedeConsultar,puedeConsultar?f!.Id:null,documento,FormularioResponsiva.Campos(documento));
        }).ToArray();
        var completas=await CompletasAsync(reserva,ct);
        var requeridos=estados.Where(e=>e.Estado!="NoRequiere").ToArray();
        var comun=requeridos.Select(e=>e.Documento).Distinct().ToArray();
        return new(reserva,comun.Length==1?comun[0]:null,completas,completas?null:
            requeridos.Any(e=>e.Documento==null)?(ExigirAdultos?"Falta configurar el texto oficial para algún participante.":"Falta configurar la carta oficial para menores."):
            requeridos.Any(e=>!e.Documento!.EsOficial)?"Documento de prueba: falta el texto oficial aprobado del cliente.":
            "Faltan firmas válidas o revisión de Recepción.",estados);
    }
    public async Task<PaginaConsulta<PendienteResponsivaConsulta>> PendientesAsync(Guid actor,FiltroPagina filtro,CancellationToken ct)
    {
        await Cuenta(actor,ct);Validar(filtro);var ahora=Ahora();
        return await PaginacionConsulta.CrearAsync(db.ParticipantesReserva.AsNoTracking()
            .Where(p=>ExigirAdultos || p.Nacimiento.AddYears(18)>p.Reserva.Fecha)
            .Where(p=>p.Reserva.PagoConfirmadoEnUtc!=null && p.Reserva.EstadoAsistencia==EstadoAsistenciaReserva.Pendiente && p.Reserva.FinActividadUtc>=ahora && db.Set<ClientePersona>().Any(c=>c.Id==p.ClientePersonaId && c.Activo && (c.UsuarioId==actor || c.TutorUsuarioId==actor)))
            .OrderBy(p=>p.Reserva.InicioUtc).ThenBy(p=>p.Id).Select(p=>new PendienteResponsivaConsulta(p.ReservaId,p.Id,p.Reserva.NombrePaquete,p.Reserva.Fecha,p.Reserva.Hora)),filtro,ct);
    }
    public async Task<PaginaConsulta<HistorialFirmaResponsivaConsulta>> HistorialAsync(Guid actor,Guid reserva,FiltroPagina filtro,CancellationToken ct)
    {
        var perfil=await Cuenta(actor,ct);Validar(filtro);var personal=EsPersonal(perfil);
        return await PaginacionConsulta.CrearAsync(db.Set<ResponsivaFirmada>().AsNoTracking().Where(f=>f.ExpedienteId==reserva && (personal || f.FirmanteId==actor))
            .Join(db.Set<DocumentoResponsiva>(),f=>f.DocumentoId,d=>d.Id,(f,d)=>new{f,d}).OrderByDescending(x=>x.f.FirmadoEnUtc).ThenByDescending(x=>x.f.Secuencia).ThenByDescending(x=>x.f.Id)
            .Select(x=>new HistorialFirmaResponsivaConsulta(x.f.Id,x.f.ExpedienteId,x.f.ParticipanteId,x.f.Secuencia,x.d.Id,x.d.CodigoVersion,x.d.EsOficial,x.f.FirmadoEnUtc,db.Set<RevisionResponsiva>().Where(v=>v.FirmaId==x.f.Id).Select(v=>(bool?)v.Aprobada).SingleOrDefault())),filtro,ct);
    }
    public async Task<bool> CompletasAsync(Guid reserva,CancellationToken ct)
    {
        var r=await db.ReservasWeb.AsNoTracking().Include(r=>r.Participantes).SingleOrDefaultAsync(r=>r.Id==reserva,ct);
        if(r==null || r.PagoConfirmadoEnUtc==null || r.Participantes.Count==0)return false;
        var requeridos=r.Participantes.Where(p=>ExigirAdultos || Edad(p.Nacimiento,r.Fecha)<18).ToArray();
        if(requeridos.Length==0)return true;
        var expediente=await db.Set<ExpedienteResponsiva>().AsNoTracking().SingleOrDefaultAsync(e=>e.Id==reserva,ct);if(expediente==null)return false;
        var documentos=await db.Set<DocumentoResponsiva>().AsNoTracking()
            .Where(d=>d.Id==expediente.DocumentoId || d.Id==expediente.DocumentoMenoresId).ToListAsync(ct);
        var firmas=await db.Set<ResponsivaFirmada>().AsNoTracking().Where(f=>f.ExpedienteId==reserva).ToListAsync(ct);var ids=firmas.Select(f=>f.Id).ToArray();var revisadas=await db.Set<RevisionResponsiva>().AsNoTracking().Where(v=>ids.Contains(v.FirmaId) && v.Aprobada).Select(v=>v.FirmaId).ToArrayAsync(ct);
        var personas=await db.Set<ClientePersona>().AsNoTracking().Include(p=>p.Usuario).Include(p=>p.Tutor).Where(c=>r.Participantes.Select(p=>p.ClientePersonaId).Contains(c.Id)).ToListAsync(ct);
        return requeridos.All(p=>{
            var f=firmas.Where(f=>f.ParticipanteId==p.Id).MaxBy(f=>f.Secuencia);var persona=personas.SingleOrDefault(c=>c.Id==p.ClientePersonaId);var menor=Edad(p.Nacimiento,r.Fecha)<18;
            var d=documentos.SingleOrDefault(x=>x.Id==(menor?expediente.DocumentoMenoresId:expediente.DocumentoId));
            if(d==null || !d.EsOficial || (d.AplicaA!="General" && d.AplicaA!=(menor?"Menores":"Adultos")))return false;
            var responsable=menor?persona?.TutorUsuarioId:persona?.UsuarioId;var cuenta=menor?persona?.Tutor:persona?.Usuario;
            return persona?.Activo==true && cuenta?.Activo==true && persona.Nacimiento==p.Nacimiento && f!=null && f.DocumentoId==d.Id && f.FirmanteId==responsable && f.EsTutor==menor && revisadas.Contains(f.Id) && f.VinculoHash==Vinculo(r,p) && Integridad(f,d);
        });
    }

    public async Task<byte[]> DescargarAsync(Guid actor,Guid id,CancellationToken ct)
    {
        var f=await ConsultarFirmaAsync(actor,id,ct);string E(string? valor)=>WebUtility.HtmlEncode(valor??"");
        var trazos=f.Trazos.Deserialize<PuntoFirma[][]>(Json)!;var svg=new StringBuilder();
        foreach(var trazo in trazos){svg.Append("<polyline fill=\"none\" stroke=\"black\" stroke-width=\"2\" points=\"");foreach(var p in trazo)svg.Append(p.X.ToString("G29",CultureInfo.InvariantCulture)).Append(',').Append(p.Y.ToString("G29",CultureInfo.InvariantCulture)).Append(' ');svg.Append("\"/>");}
        var html=$$"""
            <!doctype html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'"><title>{{E(f.Documento.Titulo)}}</title>
            <style>body{font:16px Arial,sans-serif;max-width:900px;margin:32px auto;padding:16px;color:#111}pre{white-space:pre-wrap;font:inherit}svg{border:1px solid #888;width:100%;max-width:600px}.hash{font:12px monospace;overflow-wrap:anywhere}@media print{body{margin:0;max-width:none} }</style></head><body>
            <h1>{{E(f.Documento.Titulo)}}</h1><p>{{(f.Documento.EsOficial?"Documento oficial registrado":"DOCUMENTO DE PRUEBA — NO HABILITA ADMISIÓN")}}</p>
            <p>Versión: {{E(f.Documento.CodigoVersion)}} · Reserva: {{f.ReservaId:D}} · Participante: {{f.ParticipanteId:D}}</p><pre>{{E(f.Documento.TextoMarkdown)}}</pre>
            {{FormularioResponsiva.Html(f.Datos)}}
            <h2>Aceptación y firma</h2><p>El firmante registró su aceptación expresa de esta versión.</p>
            <p>Participante: {{E(f.NombreParticipante)}} · Matrícula: {{E(f.NumeroCliente)}} · Nacimiento: {{f.NacimientoParticipante:yyyy-MM-dd}} · Edad en la reserva: {{f.EdadParticipante}}</p>
            <p>Firmante {{(f.EsTutor?"(tutor)":"(titular)")}}: {{E(f.NombreFirmante)}} · Nacimiento: {{f.NacimientoFirmante:yyyy-MM-dd}}</p>
            <p>Actividad: {{E(f.NombrePaquete)}} · {{f.FechaReserva:yyyy-MM-dd}} {{f.HoraReserva:HH:mm}} · {{E(f.ZonaHoraria)}}</p>
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 600 200" role="img" aria-label="Firma dibujada">{{svg}}</svg>
            <p>Firmado: {{f.FirmadoEnUtc:O}} (UTC) · Revisión: {{E(f.Revision==null?"Pendiente":f.Revision.Aprobada?"Aprobada":"Rechazada")}}</p>
            <p class="hash">SHA-256 del texto: {{f.Documento.TextoHash}}<br>SHA-256 de la firma: {{f.FirmaHash}}<br>SHA-256 de la evidencia: {{f.EvidenciaHash}}</p>
            </body></html>
            """;
        return Encoding.UTF8.GetBytes(html);
    }

    private async Task<PerfilUsuario> Firmante(Guid actor,ParticipanteReserva p,ReservaWeb r,CancellationToken ct)
    {
        var persona=await db.Set<ClientePersona>().AsNoTracking().Include(c=>c.Usuario).Include(c=>c.Tutor).SingleOrDefaultAsync(c=>c.Id==p.ClientePersonaId && c.Activo,ct);
        var menor=Edad(p.Nacimiento,r.Fecha)<18;Exigir(persona!=null && (menor?persona.UsuarioId==null && persona.TutorUsuarioId==actor:persona.UsuarioId==actor),404,"El participante debe firmar desde su propia cuenta o mediante su tutor.");
        Exigir(persona!.Nacimiento==p.Nacimiento && persona.NumeroCliente==p.NumeroCliente && string.Equals((persona.Usuario?.Nombre??persona.NombreMenor)?.Trim(),p.Nombre.Trim(),StringComparison.OrdinalIgnoreCase),409,"La identidad del participante debe coincidir con su perfil y reserva.");
        var perfil=await db.PerfilesUsuario.AsNoTracking().Include(u=>u.Cliente).SingleAsync(u=>u.Id==actor,ct);
        var hoy=DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(reloj.GetUtcNow(),TimeZoneInfo.FindSystemTimeZoneById("America/Cancun")).DateTime);
        Exigir(perfil.Activo && perfil.Cliente?.Activo==true && perfil.Cliente.Nacimiento.HasValue && Edad(perfil.Cliente.Nacimiento.Value,hoy)>=18,409,"El firmante necesita perfil personal adulto, activo y con nacimiento registrado.");return perfil;
    }
    private async Task<PerfilUsuario> Cuenta(Guid actor,CancellationToken ct)=>await db.PerfilesUsuario.AsNoTracking().SingleOrDefaultAsync(p=>p.Id==actor && p.Activo,ct)??throw new OperacionException(403,"La cuenta requiere estar activa.");
    private async Task Personal(Guid actor,bool admin,CancellationToken ct){var p=await Cuenta(actor,ct);Exigir(p.Rol==RolUsuario.Administrador || !admin && p.Rol==RolUsuario.Recepcion,403,"No tienes permiso para gestionar responsivas.");}
    private static bool EsPersonal(PerfilUsuario p)=>p.Rol is RolUsuario.Administrador or RolUsuario.Recepcion;
    private async Task<ReservaWeb> Reserva(Guid id,CancellationToken ct)=>await db.ReservasWeb.AsNoTracking().Include(r=>r.Participantes).SingleOrDefaultAsync(r=>r.Id==id,ct)??throw new OperacionException(404,"Reserva inexistente.");
    private async Task<T> Escribir<T>(Func<Task<T>> accion,CancellationToken ct)
    {
        try{if(db.Database.IsRelational())return await tx.EjecutarAsync(accion,ct);var r=await accion();await db.SaveChangesAsync(ct);return r;}
        catch(DbUpdateConcurrencyException){db.ChangeTracker.Clear();throw new OperacionException(409,"Los datos cambiaron; recarga y reintenta con el mismo IdOperacion.");}
    }
    private static int Edad(DateOnly nacimiento,DateOnly fecha){var edad=fecha.Year-nacimiento.Year;return nacimiento.AddYears(edad)>fecha?edad-1:edad;}
    private static string Vinculo(ReservaWeb r,ParticipanteReserva p)=>Hash(new{ReservaId=r.Id,r.Fecha,r.Hora,r.ZonaHoraria,r.InicioUtc,r.FinActividadUtc,r.NombrePaquete,ParticipanteId=p.Id,p.Nombre,p.Nacimiento,p.TutorNombre,p.TutorNacimiento,p.LineaId,p.ClientePersonaId,p.NumeroCliente,p.CantidadPaquetes});
    private static string Evidencia(ResponsivaFirmada f,DocumentoResponsiva d)
    {
        var original=Hash(new{f.Id,f.ExpedienteId,f.ParticipanteId,f.ClientePersonaId,f.FirmanteId,f.Secuencia,f.NumeroCliente,f.NombreParticipante,f.NacimientoParticipante,f.EdadParticipante,f.NombreFirmante,f.NacimientoFirmante,f.EsTutor,f.NombrePaquete,f.FechaReserva,f.HoraReserva,f.ZonaHoraria,f.FirmadoEnUtc,f.FirmaHash,f.VinculoHash,DocumentoId=d.Id,d.TextoHash});
        if(d.AplicaA=="General" && f.Datos==null)return original;
        return Hash(new{original,d.AplicaA,d.Lugar,datos=f.Datos?.Deserialize<DatosResponsiva>(Json)});
    }
    private static bool Integridad(ResponsivaFirmada f,DocumentoResponsiva d)
    {
        try{return f.DocumentoId==d.Id && HashTexto(d.TextoMarkdown)==d.TextoHash && HashFirma(f.Trazos.Deserialize<PuntoFirma[][]>(Json)!)==f.FirmaHash && Evidencia(f,d)==f.EvidenciaHash;}catch(Exception e)when(e is JsonException or ArgumentException or NullReferenceException){return false;}
    }
    private static string HashFirma(PuntoFirma[][] trazos)=>HashTexto(string.Join("|",trazos.Select(t=>string.Join(";",t.Select(p=>p.X.ToString("G29",CultureInfo.InvariantCulture)+","+p.Y.ToString("G29",CultureInfo.InvariantCulture))))));
    private static void ValidarTrazos(PuntoFirma[][] trazos)
    {
        Exigir(trazos is {Length:>=1 and <=32} && trazos.All(t=>t is {Length:>=2 and <=512}) && trazos.Sum(t=>t.Length)<=4096,400,"Envía entre 1 y 32 trazos, máximo 4096 puntos, en un lienzo de 600×200.");
        foreach(var t in trazos)foreach(var p in t){Exigir(p!=null,400,"Punto de firma inválido.");Validar(p!);}
        Exigir(trazos.SelectMany(t=>t).Select(p=>(p.X,p.Y)).Distinct().Count()>=2,400,"La firma debe contener un trazo visible.");
    }
    private static DocumentoResponsivaConsulta Documento(DocumentoResponsiva d)=>new(d.Id,d.CodigoVersion,d.Titulo,d.TextoMarkdown,d.TextoHash,d.EsOficial,d.AplicaA,d.Lugar);
    private static DocumentoResponsivaGestion Gestion(DocumentoResponsiva d)=>new(Documento(d),d.ReferenciaAprobacionCliente,d.CreadoEnUtc,d.CreadoPorId);
    private static RevisionResponsivaConsulta Revision(RevisionResponsiva r)=>new(r.Id,r.Aprobada,r.Motivo,r.RevisadoEnUtc,r.ActorId);
    private static string Hash(object valor)=>HashTexto(JsonSerializer.Serialize(valor,Json));
    private static string HashTexto(string texto)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
    private static void Validar(object datos)=>Validator.ValidateObject(datos,new ValidationContext(datos),true);
    private static void Exigir(bool ok,int status,string mensaje){if(!ok)throw new OperacionException(status,mensaje);}
}
