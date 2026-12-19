using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Domain.Services;

public sealed class InscripcionesEventosService(PcpShootingDbContext db,ITransaccionesPersistence tx,TimeProvider reloj,IOptions<ClipSandboxOptions> clip,IDataProtectionProvider protection) : IInscripcionesEventosService
{
    private readonly IDataProtector protector=protection.CreateProtector("PCP.Eventos.Asistencia.v1");
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    private DateTime Ahora()=>reloj.GetUtcNow().UtcDateTime;
    private IQueryable<InscripcionEvento> Ocupadas(Guid evento,EntornoClip entorno)=>db.Set<InscripcionEvento>().Where(i=>i.EventoId==evento && i.Entorno==entorno &&
        (i.PagoConfirmadoEnUtc!=null || i.VenceEnUtc>Ahora() || db.IntentosPagoClip.Any(p=>p.InscripcionEventoId==i.Id && p.Estado!=EstadoIntentoClip.Rechazado && p.AplicadoEnUtc==null)));

    public async Task<OperacionEventoConsulta> ConsultarOperacionAsync(Guid evento,bool gestion,CancellationToken ct)
    {
        var e=await Evento(evento,gestion,ct);var cfg=await Configuracion(evento,ct);
        var ocupadas=Ocupadas(evento,clip.Value.Environment);
        var pagadas=await ocupadas.Where(i=>i.PagoConfirmadoEnUtc!=null).SumAsync(i=>(int?)i.Cantidad,ct)??0;
        var apartadas=await ocupadas.Where(i=>i.PagoConfirmadoEnUtc==null).SumAsync(i=>(int?)i.Cantidad,ct)??0;
        var importe=await db.Set<PagoEvento>().Where(p=>p.Entorno==clip.Value.Environment && p.Estado==EstadoPago.Confirmado && db.Set<InscripcionEvento>().Any(i=>i.Id==p.InscripcionId && i.EventoOriginalId==evento)).SumAsync(p=>(decimal?)p.Importe,ct)??0;
        var asistencias=await db.Set<ParticipanteEvento>().CountAsync(p=>p.AsistenciaEnUtc!=null && ocupadas.Any(i=>i.Id==p.InscripcionId && i.PagoConfirmadoEnUtc!=null),ct);
        var lineas=await db.Set<BloqueoEvento>().Where(b=>b.EventoId==evento).Join(db.BloqueosOperacion.Where(b=>b.Activo),b=>b.BloqueoId,b=>b.Id,(x,b)=>b.LineaId!.Value).OrderBy(id=>id).ToArrayAsync(ct);
        return new(evento,cfg.Version,cfg.Cupo,cfg.PrecioPorPersona,cfg.EdadMinima,cfg.AceptaMenores,cfg.LimiteGrupo,cfg.ApartadoMinutos,cfg.InscripcionesAbiertas && !cfg.Cancelado && e.InicioUtc>Ahora(),cfg.Cancelado,Math.Max(0,cfg.Cupo-pagadas-apartadas),pagadas,apartadas,asistencias,importe,clip.Value.Environment,lineas,e.Titulo,e.InicioUtc,e.FinUtc);
    }

    public async Task<OperacionEventoConsulta> ConfigurarAsync(Guid actor,Guid evento,ConfigurarOperacionEvento datos,CancellationToken ct)
    {
        Validar(datos);Exigir(datos.LineasIds.Distinct().Count()==datos.LineasIds.Length && datos.LineasIds.All(id=>id!=Guid.Empty),400,"Indica líneas distintas y válidas.");
        Exigir(decimal.Round(datos.PrecioPorPersona,2)==datos.PrecioPorPersona && datos.LimiteGrupo<=datos.Cupo,400,"Indica precio con dos decimales y límite no mayor al cupo.");
        await Escribir(async()=>{
            await Personal(actor,true,ct);var e=await Evento(evento,true,ct);Exigir(e.InicioUtc>Ahora(),409,"No se puede configurar una venta iniciada.");
            var cfg=await db.Set<OperacionEvento>().SingleOrDefaultAsync(c=>c.EventoId==evento,ct);
            Exigir((cfg?.Version??Guid.Empty)==datos.Version,409,"La configuración cambió; vuelve a consultarla.");
            Exigir(cfg?.Cancelado!=true,409,"No se puede reabrir un evento cancelado.");
            var comprometido=await db.Set<InscripcionEvento>().AnyAsync(i=>i.EventoId==evento && (i.PagoConfirmadoEnUtc!=null || i.VenceEnUtc>Ahora() || db.IntentosPagoClip.Any(p=>p.InscripcionEventoId==i.Id && p.Estado!=EstadoIntentoClip.Rechazado && p.AplicadoEnUtc==null)),ct);
            if(comprometido) {
                var actuales=await db.Set<BloqueoEvento>().Where(b=>b.EventoId==evento).Join(db.BloqueosOperacion.Where(b=>b.Activo),b=>b.BloqueoId,b=>b.Id,(x,b)=>b.LineaId!.Value).ToArrayAsync(ct);
                Exigir(cfg!=null && cfg.Cupo==datos.Cupo && cfg.PrecioPorPersona==datos.PrecioPorPersona && cfg.EdadMinima==datos.EdadMinima && cfg.AceptaMenores==datos.AceptaMenores && cfg.LimiteGrupo==datos.LimiteGrupo && cfg.ApartadoMinutos==datos.ApartadoMinutos && actuales.OrderBy(id=>id).SequenceEqual(datos.LineasIds.OrderBy(id=>id)),409,"Hay cupos o pagos comprometidos; solo puedes abrir/cerrar nuevas inscripciones, sin cambiar condiciones ni líneas.");
            } else await BloquearLineas(e,datos.LineasIds,actor,ct);
            if(cfg==null){cfg=new(){Id=Guid.NewGuid(),EventoId=evento};db.Add(cfg);}
            cfg.Cupo=datos.Cupo;cfg.PrecioPorPersona=datos.PrecioPorPersona;cfg.EdadMinima=datos.EdadMinima;cfg.AceptaMenores=datos.AceptaMenores;cfg.LimiteGrupo=datos.LimiteGrupo;cfg.ApartadoMinutos=datos.ApartadoMinutos;cfg.InscripcionesAbiertas=datos.InscripcionesAbiertas;cfg.Version=Guid.NewGuid();
            e.Version=Guid.NewGuid();e.ActualizadoEnUtc=Ahora();return true;
        },ct);
        return await ConsultarOperacionAsync(evento,true,ct);
    }

    public async Task<InscripcionEventoConsulta> CrearAsync(Guid usuario,Guid evento,CrearInscripcionEvento datos,CancellationToken ct)
    {
        Validar(datos);Exigir(datos.IdOperacion!=Guid.Empty && datos.VersionEvento!=Guid.Empty && datos.NumerosCliente.All(n=>n!=null && System.Text.RegularExpressions.Regex.IsMatch(n,"^[1-9][0-9]{8}$")) && datos.NumerosCliente.Distinct().Count()==datos.NumerosCliente.Length,400,"Indica operación, versión y matrículas distintas de nueve dígitos.");
        var hash=Hash(new{usuario,evento,datos.VersionEvento,datos.ImporteEsperado,datos.NumerosCliente});
        await Escribir(async()=>{
            await Cuenta(usuario,ct);
            var existente=await db.Set<InscripcionEvento>().AsNoTracking().SingleOrDefaultAsync(i=>i.Id==datos.IdOperacion,ct);
            if(existente!=null){Exigir(existente.UsuarioId==usuario && existente.EventoOriginalId==evento && existente.SolicitudHash==hash && existente.Entorno==clip.Value.Environment,409,"IdOperacion ya usado para otra inscripción.");return true;}
            var e=await Evento(evento,false,ct);var cfg=await Configuracion(evento,ct);Abierto(e,cfg);
            Exigir(cfg.Version==datos.VersionEvento && datos.NumerosCliente.Length<=cfg.LimiteGrupo && cfg.PrecioPorPersona*datos.NumerosCliente.Length==datos.ImporteEsperado,409,"Confirma condiciones, grupo e importe antes de apartar.");
            var personas=await db.Set<ClientePersona>().Include(p=>p.Usuario).Include(p=>p.Tutor).Where(p=>datos.NumerosCliente.Contains(p.NumeroCliente)).ToListAsync(ct);
            Exigir(personas.Count==datos.NumerosCliente.Length && personas.All(p=>p.Activo && p.Nacimiento.HasValue && (p.Usuario?.Activo==true || p.TutorUsuarioId==usuario && p.Tutor?.Activo==true)),409,"Cada participante requiere perfil activo, nacimiento y cuenta propia o ser menor de tu familia.");
            foreach(var p in personas) ValidarEdad(p.Nacimiento!.Value,p.TutorUsuarioId,cfg,e.InicioUtc);
            await Capacidad(evento,cfg,datos.NumerosCliente.Length,personas.Select(p=>p.Id).ToArray(),clip.Value.Environment,ct);
            var ahora=Ahora();var vence=ahora.AddMinutes(cfg.ApartadoMinutos);if(vence>e.InicioUtc)vence=e.InicioUtc;
            var i=new InscripcionEvento {Id=datos.IdOperacion,EventoId=evento,EventoOriginalId=evento,UsuarioId=usuario,Entorno=clip.Value.Environment,Cantidad=personas.Count,PrecioPorPersona=cfg.PrecioPorPersona,Total=cfg.PrecioPorPersona*personas.Count,CreadoEnUtc=ahora,VenceEnUtc=vence,SolicitudHash=hash};db.Add(i);
            foreach(var p in personas)db.Add(new ParticipanteEvento {Id=Guid.NewGuid(),InscripcionId=i.Id,ClientePersonaId=p.Id,NumeroCliente=p.NumeroCliente,Nombre=p.Usuario?.Nombre??p.NombreMenor!,Nacimiento=p.Nacimiento!.Value,TutorUsuarioId=p.TutorUsuarioId});
            return true;
        },ct);
        return await ConsultarAsync(usuario,datos.IdOperacion,false,ct);
    }

    public async Task<InscripcionEventoConsulta> ConsultarAsync(Guid actor,Guid id,bool gestion,CancellationToken ct)
    {
        if(gestion)await Personal(actor,false,ct);else await Cuenta(actor,ct);
        var i=await db.Set<InscripcionEvento>().AsNoTracking().SingleOrDefaultAsync(i=>i.Id==id && i.Entorno==clip.Value.Environment && (gestion || i.UsuarioId==actor),ct);
        Exigir(i!=null,404,"Inscripción inexistente.");return await Consulta(i!,ct,gestion);
    }
    public async Task<PaginaConsulta<InscripcionEventoConsulta>> ListarAsync(Guid actor,Guid? evento,bool gestion,FiltroPagina filtro,CancellationToken ct)
    {
        if(gestion)await Personal(actor,false,ct);else await Cuenta(actor,ct);Validar(filtro);
        var pagina=await PaginacionConsulta.CrearAsync(db.Set<InscripcionEvento>().AsNoTracking().Where(i=>i.Entorno==clip.Value.Environment && (gestion || i.UsuarioId==actor) && (!evento.HasValue || i.EventoId==evento)).OrderByDescending(i=>i.CreadoEnUtc).ThenByDescending(i=>i.Id),filtro,ct);
        var resultados=await Consultas(pagina.Elementos,ct,gestion);
        return new(resultados,pagina.Total,pagina.Pagina,pagina.TamanoPagina);
    }
    private async Task<InscripcionEventoConsulta> Consulta(InscripcionEvento i,CancellationToken ct,bool gestion=false)=>(await Consultas([i],ct,gestion)).Single();
    private async Task<IReadOnlyList<InscripcionEventoConsulta>> Consultas(IReadOnlyList<InscripcionEvento> inscripciones,CancellationToken ct,bool gestion)
    {
        if(inscripciones.Count==0)return [];
        var ids=inscripciones.Select(i=>i.Id).ToArray();var eventos=inscripciones.Select(i=>i.EventoId).Distinct().ToArray();var usuarios=inscripciones.Select(i=>i.UsuarioId).Distinct().ToArray();
        var participantes=await db.Set<ParticipanteEvento>().AsNoTracking().Where(p=>ids.Contains(p.InscripcionId)).OrderBy(p=>p.Id).ToListAsync(ct);
        var propias=gestion?[]:await db.Set<ClientePersona>().AsNoTracking().Where(p=>p.UsuarioId.HasValue && usuarios.Contains(p.UsuarioId.Value) || p.TutorUsuarioId.HasValue && usuarios.Contains(p.TutorUsuarioId.Value)).ToArrayAsync(ct);
        var pendientes=await db.IntentosPagoClip.Where(p=>p.InscripcionEventoId!=null && ids.Contains(p.InscripcionEventoId.Value) && p.Estado!=EstadoIntentoClip.Rechazado && p.AplicadoEnUtc==null).Select(p=>p.InscripcionEventoId!.Value).ToArrayAsync(ct);
        var cancelados=await db.Set<OperacionEvento>().Where(e=>eventos.Contains(e.EventoId) && e.Cancelado).Select(e=>e.EventoId).ToArrayAsync(ct);
        var fichas=await db.Set<Evento>().AsNoTracking().Where(e=>eventos.Contains(e.Id)).ToDictionaryAsync(e=>e.Id,ct);
        return inscripciones.Select(i=>new InscripcionEventoConsulta(i.Id,i.EventoId,i.EventoOriginalId,i.UsuarioId,i.Entorno,i.Version,i.Total,i.Cantidad,i.CreadoEnUtc,i.VenceEnUtc,i.PagoConfirmadoEnUtc,
            i.PagoConfirmadoEnUtc.HasValue?(cancelados.Contains(i.EventoId)?"PagadaEventoCancelado":"Pagada"):pendientes.Contains(i.Id)?"PagoEnProceso":i.VenceEnUtc>Ahora() && !cancelados.Contains(i.EventoId)?"Apartada":"Vencida",
            participantes.Where(p=>p.InscripcionId==i.Id).Select(p=>new ParticipanteEventoConsulta(p.Id,p.NumeroCliente,gestion || propias.Any(c=>c.Id==p.ClientePersonaId && (c.UsuarioId==i.UsuarioId || c.TutorUsuarioId==i.UsuarioId))?p.Nombre:"Participante invitado",p.AsistenciaEnUtc)).ToArray(),fichas[i.EventoId].Titulo,fichas[i.EventoId].InicioUtc,fichas[i.EventoId].FinUtc)).ToArray();
    }

    public async Task<decimal> PrepararPagoAsync(Guid usuario,Guid id,EntornoClip entorno,decimal? importe,Guid? version,CancellationToken ct)
    {
        Transaccion();await Cuenta(usuario,ct);var i=await db.Set<InscripcionEvento>().SingleOrDefaultAsync(i=>i.Id==id && i.UsuarioId==usuario,ct);
        Exigir(i!=null,404,"Inscripción inexistente.");Exigir(i!.Entorno==entorno && !i.PagoConfirmadoEnUtc.HasValue && i.VenceEnUtc>Ahora() && i.Version==version && i.Total==importe,409,"Confirma importe/versión; la inscripción debe seguir apartada y sin pago.");
        var e=await Evento(i.EventoId,false,ct);var cfg=await Configuracion(i.EventoId,ct);Exigir(!cfg.Cancelado && e.InicioUtc>Ahora(),409,"El evento fue cancelado o ya comenzó.");
        var pago=await db.Set<PagoEvento>().SingleOrDefaultAsync(p=>p.InscripcionId==id,ct);
        if(pago==null)db.Add(new PagoEvento {Id=Guid.NewGuid(),InscripcionId=id,Entorno=entorno,Importe=i.Total,CreadoEnUtc=Ahora()});
        else {Exigir(pago.Estado==EstadoPago.Rechazado,409,"Consulta el intento en curso antes de volver a pagar.");pago.Estado=EstadoPago.Pendiente;pago.ReferenciaExterna=null;}
        return i.Total;
    }
    public async Task<DateTime?> ActualizarPagoAsync(Guid id,Guid paymentId,bool aprobado,bool rechazado,CancellationToken ct)
    {
        Transaccion();var i=await db.Set<InscripcionEvento>().SingleAsync(i=>i.Id==id,ct);var pago=await db.Set<PagoEvento>().SingleAsync(p=>p.InscripcionId==id,ct);
        Exigir(pago.Importe==i.Total && pago.Entorno==i.Entorno,409,"Pago incompatible con la inscripción.");if(pago.Estado==EstadoPago.Confirmado)return pago.ConfirmadoEnUtc;
        pago.ReferenciaExterna="clip:"+paymentId;
        if(aprobado){pago.Estado=EstadoPago.Confirmado;pago.ConfirmadoEnUtc=Ahora();i.PagoConfirmadoEnUtc=pago.ConfirmadoEnUtc;i.Version=Guid.NewGuid();return pago.ConfirmadoEnUtc;}
        if(rechazado)pago.Estado=EstadoPago.Rechazado;return null;
    }

    public async Task<IReadOnlyList<QrEventoConsulta>> QrAsync(Guid usuario,Guid id,CancellationToken ct)
    {
        var i=await ConsultarAsync(usuario,id,false,ct);Exigir(i.PagoConfirmadoEnUtc.HasValue && i.Estado=="Pagada",409,"El QR requiere inscripción pagada y evento no cancelado.");
        return i.Participantes.Select(p=>new QrEventoConsulta(p.Id,protector.Protect(p.Id.ToString("D")))).ToArray();
    }
    public Task<InscripcionEventoConsulta> AsistenciaAsync(Guid actor,Guid evento,AsistenciaEventoDatos datos,CancellationToken ct)
    {
        Validar(datos);Guid persona;try{persona=Guid.Parse(protector.Unprotect(datos.Qr));}catch(Exception ex)when(ex is CryptographicException or FormatException or ArgumentException){throw new OperacionException(400,"QR de evento inválido.");}
        return Ejecutar(actor,evento,datos.IdOperacion,"Asistencia",new{persona},"Registro de presencia en evento",false,async()=>{
            var p=await db.Set<ParticipanteEvento>().SingleOrDefaultAsync(p=>p.Id==persona,ct);Exigir(p!=null,404,"Participante inexistente.");
            var i=await db.Set<InscripcionEvento>().SingleAsync(i=>i.Id==p!.InscripcionId,ct);var e=await Evento(evento,true,ct);var cfg=await Configuracion(evento,ct);
            Exigir(i.EventoId==evento && i.Entorno==clip.Value.Environment && i.PagoConfirmadoEnUtc.HasValue && !cfg.Cancelado,409,"El pase no corresponde a un evento pagado vigente.");
            if(!p!.AsistenciaEnUtc.HasValue){Exigir(Ahora()>=e.InicioUtc && Ahora()<=e.FinUtc,409,"El registro de asistencia se realiza durante el horario del evento.");p.AsistenciaEnUtc=Ahora();p.RegistradoPorId=actor;i.Version=Guid.NewGuid();await db.SaveChangesAsync(ct);}
            return await Consulta(i,ct,true);
        },ct);
    }

    public Task<OperacionEventoConsulta> CambiarAsync(Guid actor,Guid evento,CambiarEvento datos,bool cancelar,CancellationToken ct)
    {
        Validar(datos);Exigir(datos.Version!=Guid.Empty && !string.IsNullOrWhiteSpace(datos.Motivo),400,"Indica versión y motivo.");
        if(!cancelar)Exigir(datos.InicioUtc.HasValue && datos.FinUtc>datos.InicioUtc && datos.InicioUtc.Value.UtcDateTime>Ahora(),400,"Indica un nuevo intervalo futuro válido.");
        return Ejecutar(actor,evento,datos.IdOperacion,cancelar?"Cancelar":"Reprogramar",datos,datos.Motivo,true,async()=>{
            var e=await Evento(evento,true,ct);var cfg=await Configuracion(evento,ct);Exigir(cfg.Version==datos.Version && !cfg.Cancelado && e.InicioUtc>Ahora(),409,"El evento cambió, fue cancelado o ya comenzó.");
            Exigir(!await db.IntentosPagoClip.AnyAsync(p=>p.InscripcionEventoId!=null && p.Estado!=EstadoIntentoClip.Rechazado && p.AplicadoEnUtc==null && db.Set<InscripcionEvento>().Any(i=>i.Id==p.InscripcionEventoId && i.EventoId==evento),ct),409,"Hay pagos sin resolver; concílialos antes de cambiar el evento.");
            var lineas=await db.Set<BloqueoEvento>().Where(b=>b.EventoId==evento).Join(db.BloqueosOperacion.Where(b=>b.Activo),b=>b.BloqueoId,b=>b.Id,(x,b)=>b.LineaId!.Value).ToArrayAsync(ct);
            if(cancelar){cfg.Cancelado=true;cfg.InscripcionesAbiertas=false;await BloquearLineas(e,[],actor,ct);}
            else {
                var comprometidos=await db.Set<ParticipanteEvento>().Where(p=>db.Set<InscripcionEvento>().Any(i=>i.Id==p.InscripcionId && i.EventoId==evento && (i.PagoConfirmadoEnUtc!=null || i.VenceEnUtc>Ahora()))).ToListAsync(ct);
                foreach(var p in comprometidos)ValidarEdad(p.Nacimiento,p.TutorUsuarioId,cfg,datos.InicioUtc!.Value.UtcDateTime);
                e.InicioUtc=datos.InicioUtc!.Value.UtcDateTime;e.FinUtc=datos.FinUtc!.Value.UtcDateTime;e.Version=Guid.NewGuid();e.ActualizadoEnUtc=Ahora();await BloquearLineas(e,lineas,actor,ct);
            }
            cfg.Version=Guid.NewGuid();await db.SaveChangesAsync(ct);return await ConsultarOperacionAsync(evento,true,ct);
        },ct);
    }
    public Task<InscripcionEventoConsulta> TrasladarAsync(Guid actor,Guid id,TrasladarInscripcionEvento datos,CancellationToken ct)
    {
        Validar(datos);Exigir(datos.EventoDestinoId!=Guid.Empty && datos.VersionDestino!=Guid.Empty && datos.Version!=Guid.Empty && !string.IsNullOrWhiteSpace(datos.Motivo),400,"Indica destino, versiones y motivo.");
        return Ejecutar(actor,datos.EventoDestinoId,datos.IdOperacion,"Trasladar",new{id,datos},datos.Motivo,true,async()=>{
            var i=await db.Set<InscripcionEvento>().SingleOrDefaultAsync(i=>i.Id==id && i.Entorno==clip.Value.Environment,ct);Exigir(i!=null,404,"Inscripción inexistente.");
            var origen=await Configuracion(i!.EventoId,ct);Exigir(origen.Cancelado && i.PagoConfirmadoEnUtc.HasValue && i.Version==datos.Version && i.EventoId!=datos.EventoDestinoId,409,"Solo se traslada una inscripción pagada de un evento cancelado.");
            var e=await Evento(datos.EventoDestinoId,false,ct);var cfg=await Configuracion(e.Id,ct);Abierto(e,cfg);
            Exigir(cfg.Version==datos.VersionDestino && cfg.PrecioPorPersona==i.PrecioPorPersona && i.Cantidad<=cfg.LimiteGrupo,409,"Destino incompatible; V1 solo permite mismo precio por persona y grupo permitido.");
            var personas=await db.Set<ParticipanteEvento>().Where(p=>p.InscripcionId==id).ToListAsync(ct);Exigir(personas.All(p=>p.AsistenciaEnUtc==null),409,"No se puede trasladar un pase ya utilizado.");
            foreach(var p in personas)ValidarEdad(p.Nacimiento,p.TutorUsuarioId,cfg,e.InicioUtc);
            await Capacidad(e.Id,cfg,i.Cantidad,personas.Select(p=>p.ClientePersonaId).ToArray(),i.Entorno,ct);
            i.EventoId=e.Id;i.Version=Guid.NewGuid();await db.SaveChangesAsync(ct);return await Consulta(i,ct,true);
        },ct);
    }

    private async Task Capacidad(Guid evento,OperacionEvento cfg,int cantidad,Guid[] personas,EntornoClip entorno,CancellationToken ct)
    {
        var ocupadas=Ocupadas(evento,entorno);var usadas=await ocupadas.SumAsync(i=>(int?)i.Cantidad,ct)??0;
        Exigir(usadas+cantidad<=cfg.Cupo,409,"No hay cupo suficiente para todo el grupo.");
        Exigir(!await db.Set<ParticipanteEvento>().AnyAsync(p=>personas.Contains(p.ClientePersonaId) && ocupadas.Any(i=>i.Id==p.InscripcionId),ct),409,"Un participante ya tiene lugar en este evento.");
    }
    private async Task BloquearLineas(Evento e,Guid[] lineas,Guid actor,CancellationToken ct)
    {
        var propios=await db.Set<BloqueoEvento>().Where(b=>b.EventoId==e.Id).Select(b=>b.BloqueoId).ToArrayAsync(ct);
        Exigir(await db.LineasTiro.CountAsync(l=>lineas.Contains(l.Id) && l.Activa,ct)==lineas.Length,409,"Hay líneas inexistentes o inactivas.");
        Exigir(!await db.BloqueosOperacion.AnyAsync(b=>b.Activo && !propios.Contains(b.Id) && (b.LineaId==null || lineas.Contains(b.LineaId.Value)) && b.InicioUtc<e.FinUtc && e.InicioUtc<b.FinUtc,ct) || lineas.Length==0,409,"Las líneas se cruzan con otro bloqueo.");
        Exigir(!await db.ParticipantesReserva.AnyAsync(p=>lineas.Contains(p.LineaId) && p.Reserva.EstadoAsistencia!=EstadoAsistenciaReserva.NoAsistio && p.Reserva.InicioUtc<e.FinUtc && p.Reserva.FinOcupacionUtc>e.InicioUtc && (p.Reserva.PagoConfirmadoEnUtc!=null || p.Reserva.LiberadoEnUtc == null && p.Reserva.VencePagoEnUtc>Ahora() || p.Reserva.Pagos.Any(pago=>pago.Estado==EstadoPago.Pendiente || pago.ConciliacionEnCurso)),ct),409,"Una línea ya tiene una reserva comprometida.");
        Exigir(!await db.LineasApartado.AnyAsync(l=>lineas.Contains(l.LineaId) && l.Apartado.InicioUtc<e.FinUtc && l.Apartado.FinOcupacionUtc>e.InicioUtc && (l.Apartado.LiberadoEnUtc == null && l.Apartado.VenceEnUtc>Ahora() || db.ReservasWeb.Any(r=>r.ApartadoId==l.ApartadoId && r.Pagos.Any(p=>p.Estado==EstadoPago.Pendiente || p.ConciliacionEnCurso))),ct),409,"Una línea ya tiene un apartado comprometido.");
        foreach(var b in await db.BloqueosOperacion.Where(b=>propios.Contains(b.Id) && b.Activo).ToListAsync(ct)){b.Activo=false;b.Version=Guid.NewGuid();b.ActualizadoEnUtc=Ahora();}
        foreach(var linea in lineas){var b=new BloqueoOperacion {Id=Guid.NewGuid(),LineaId=linea,InicioUtc=e.InicioUtc,FinUtc=e.FinUtc,Motivo="Evento: "+e.Titulo,Activo=true,CreadoPorId=actor,CreadoEnUtc=Ahora(),ActualizadoEnUtc=Ahora(),Version=Guid.NewGuid()};db.Add(b);db.Add(new BloqueoEvento {Id=Guid.NewGuid(),EventoId=e.Id,BloqueoId=b.Id});}
    }
    private async Task<T> Ejecutar<T>(Guid actor,Guid evento,Guid operacion,string accion,object contenido,string motivo,bool soloAdmin,Func<Task<T>> hacer,CancellationToken ct)
    {
        Exigir(operacion!=Guid.Empty,400,"Indica un IdOperacion válido.");var hash=Hash(new{evento,accion,contenido,entorno=clip.Value.Environment});
        return await Escribir(async()=>{
            await Personal(actor,soloAdmin,ct);var anterior=await db.Set<MovimientoEvento>().AsNoTracking().SingleOrDefaultAsync(m=>m.Id==operacion,ct);
            if(anterior!=null){Exigir(anterior.ActorId==actor && anterior.SolicitudHash==hash && anterior.Accion==accion,409,"Operación usada con otros datos.");return anterior.Resultado.Deserialize<T>(Json)!;}
            var resultado=await hacer();db.Add(new MovimientoEvento {Id=operacion,EventoId=evento,ActorId=actor,Accion=accion,SolicitudHash=hash,Motivo=motivo.Trim(),RegistradoEnUtc=Ahora(),Resultado=JsonSerializer.SerializeToElement(resultado,Json)});return resultado;
        },ct);
    }
    private async Task<Evento> Evento(Guid id,bool gestion,CancellationToken ct)=>await db.Set<Evento>().SingleOrDefaultAsync(e=>e.Id==id && (gestion || e.Estado==EstadoEvento.Publicado),ct)??throw new OperacionException(404,"Evento inexistente.");
    private async Task<OperacionEvento> Configuracion(Guid id,CancellationToken ct)=>await db.Set<OperacionEvento>().SingleOrDefaultAsync(c=>c.EventoId==id,ct)??throw new OperacionException(404,"Este evento todavía es informativo; falta configurar inscripciones.");
    private void Abierto(Evento e,OperacionEvento cfg)=>Exigir(cfg.InscripcionesAbiertas && !cfg.Cancelado && e.InicioUtc>Ahora(),409,"El evento no acepta nuevas inscripciones.");
    private static void ValidarEdad(DateOnly nacimiento,Guid? tutor,OperacionEvento cfg,DateTime inicio){var dia=DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(inicio,TimeZoneInfo.FindSystemTimeZoneById("America/Cancun")));var edad=dia.Year-nacimiento.Year;if(nacimiento.AddYears(edad)>dia)edad--;Exigir(edad>=cfg.EdadMinima && (edad>=18 || cfg.AceptaMenores && tutor.HasValue),409,"Un participante no cumple edad mínima o requiere perfil de menor con tutor.");}
    private async Task Cuenta(Guid actor,CancellationToken ct)=>Exigir(await db.PerfilesUsuario.AsNoTracking().AnyAsync(p=>p.Id==actor && p.Activo,ct),403,"La cuenta requiere estar activa.");
    private async Task Personal(Guid actor,bool soloAdmin,CancellationToken ct)=>Exigir(await db.PerfilesUsuario.AsNoTracking().AnyAsync(p=>p.Id==actor && p.Activo && (p.Rol==RolUsuario.Administrador || !soloAdmin && p.Rol==RolUsuario.Recepcion),ct),403,"No tienes permiso para gestionar eventos.");
    private void Transaccion(){if(db.Database.IsRelational() && db.Database.CurrentTransaction==null)throw new InvalidOperationException("El pago del evento requiere la transacción de Clip.");}
    private async Task<T> Escribir<T>(Func<Task<T>> hacer,CancellationToken ct)
    {
        try {if(db.Database.IsRelational())return await tx.EjecutarAsync(hacer,ct);var r=await hacer();await db.SaveChangesAsync(ct);return r;}
        catch(DbUpdateConcurrencyException){db.ChangeTracker.Clear();throw new OperacionException(409,"El evento cambió; vuelve a consultar y reintenta con el mismo IdOperacion.");}
    }
    private static string Hash(object valor)=>Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(valor,Json)));
    private static void Validar(object datos)=>Validator.ValidateObject(datos,new ValidationContext(datos),true);
    private static void Exigir(bool ok,int estado,string mensaje){if(!ok)throw new OperacionException(estado,mensaje);}
}
