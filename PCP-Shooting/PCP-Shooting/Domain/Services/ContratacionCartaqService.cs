using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class ContratacionCartaqService(PcpShootingDbContext db, ITransaccionesPersistence tx, TimeProvider reloj,
    IOptions<ContratacionCartaqOptions> options, IOptions<ClipSandboxOptions> clip) : IContratacionCartaqService
{
    public PlanCartaqConsulta Plan() => new("CARTAQ-ANUAL", 3000, 9000, 12000, 1, 50,
        options.Value.Habilitada, clip.Value.Environment == EntornoClip.Sandbox, "Revisión presencial por Recepción antes de pagar; activación al confirmar el pago.");

    public async Task<CotizacionCartaqConsulta> CotizarAsync(Guid actor, Guid persona, bool operativa, CancellationToken ct)
    {
        await Autorizar(actor, operativa, ct); var cliente = await Beneficiario(actor, persona, operativa, ct);
        return await Cotizacion(cliente, clip.Value.Environment, ct);
    }
    public async Task<ContratacionCartaqConsulta> CrearAsync(Guid actor, CrearContratacionCartaq datos, bool operativa, CancellationToken ct)
    {
        Validator.ValidateObject(datos, new ValidationContext(datos), true);
        Exigir(datos.IdOperacion != Guid.Empty && datos.ClientePersonaId != Guid.Empty, 400, "Indica operación y beneficiario válidos.");
        var hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { actor, operativa, datos.ClientePersonaId, datos.TipoEsperado, datos.ImporteEsperado, datos.ContratacionAnteriorId })));
        async Task<ContratacionCartaqConsulta> Crear()
        {
            await Autorizar(actor, operativa, ct);
            var anterior = await db.Set<ContratacionCartaq>().SingleOrDefaultAsync(c => c.Id == datos.IdOperacion, ct);
            if (anterior != null) { Exigir(anterior.CreadoPorId == actor && anterior.SolicitudHash == hash, 409, "IdOperacion usado para otra contratación."); return Consulta(anterior); }
            Habilitada(); var persona = await Beneficiario(actor, datos.ClientePersonaId, operativa, ct);
            var cotizacion = await Cotizacion(persona, clip.Value.Environment, ct);
            Exigir(cotizacion.Tipo == datos.TipoEsperado && cotizacion.Total == datos.ImporteEsperado && cotizacion.ContratacionAnteriorId == datos.ContratacionAnteriorId, 409, "La contratación cambió; consulta y confirma el importe antes de continuar.");
            Exigir(!await db.Set<ContratacionCartaq>().AnyAsync(c => c.ClientePersonaId == persona.Id && c.Entorno == cotizacion.Entorno && c.Estado == EstadoContratacionCartaq.PendientePago, ct), 409, "Ya existe una contratación pendiente; consulta su historial para retomarla.");
            var contrato = new ContratacionCartaq
            {
                Id = datos.IdOperacion,
                ClientePersonaId = persona.Id,
                UsuarioId = (persona.UsuarioId ?? persona.TutorUsuarioId)!.Value,
                CreadoPorId = actor,
                ContratacionAnteriorId = cotizacion.ContratacionAnteriorId,
                RegularizacionCartaqId = await db.Set<RegularizacionCartaq>().Where(r=>r.ClientePersonaId==persona.Id && r.Entorno==cotizacion.Entorno).Select(r=>(Guid?)r.Id).SingleOrDefaultAsync(ct),
                Tipo = cotizacion.Tipo,
                Entorno = cotizacion.Entorno,
                Inscripcion = cotizacion.Inscripcion,
                Anualidad = cotizacion.Anualidad,
                Total = cotizacion.Total,
                SolicitudHash = hash,
                CreadoEnUtc = Ahora()
            };
            db.Add(contrato); return Consulta(contrato);
        }
        try { return await Escribir(Crear, ct); }
        catch (OperacionException e) when (e.Status == 409)
        {
            await Autorizar(actor, operativa, ct);
            var anterior = await db.Set<ContratacionCartaq>().AsNoTracking().SingleOrDefaultAsync(c => c.Id == datos.IdOperacion && c.CreadoPorId == actor && c.SolicitudHash == hash, ct);
            if (anterior != null) return Consulta(anterior); throw;
        }
    }

    public async Task<ContratacionCartaqConsulta> ConsultarAsync(Guid actor, Guid id, bool operativa, CancellationToken ct)
    {
        await Autorizar(actor, operativa, ct);
        var contrato = await db.Set<ContratacionCartaq>().AsNoTracking().SingleOrDefaultAsync(c => c.Id == id && (operativa || c.UsuarioId == actor), ct);
        Exigir(contrato != null, 404, "Contratación inexistente."); return Consulta(contrato!);
    }
    public async Task<PaginaConsulta<ContratacionCartaqConsulta>> ListarAsync(Guid actor, Guid? persona, bool operativa, FiltroPagina filtro, CancellationToken ct)
    {
        await Autorizar(actor, operativa, ct); Validator.ValidateObject(filtro, new ValidationContext(filtro), true);
        Exigir(!operativa || persona.HasValue, 400, "Indica el perfil personal a consultar.");
        return await PaginacionConsulta.CrearAsync(db.Set<ContratacionCartaq>().AsNoTracking()
            .Where(c => (operativa || c.UsuarioId == actor) && (!persona.HasValue || c.ClientePersonaId == persona.Value))
            .OrderByDescending(c => c.CreadoEnUtc).ThenByDescending(c => c.Id).Select(c => new ContratacionCartaqConsulta(c.Id, c.UsuarioId, c.ClientePersonaId,
                c.Tipo, c.Estado, c.Inscripcion, c.Anualidad, c.Total, c.Entorno, c.Version, c.CreadoEnUtc, c.PagoConfirmadoEnUtc, c.InicioPropuesto, c.FinPropuestoExclusivo, c.PagoEfectuadoEnUtc, c.MotivoPendiente,c.RevisionAprobadaEnUtc,c.RevisadoPorId)), filtro, ct);
    }

    // Estos dos métodos participan en la transacción de Clip, sin abrir otra ni llamar al proveedor.
    public async Task<decimal> PrepararPagoAsync(Guid usuario, Guid contrato, EntornoClip entorno, decimal? importe, Guid? version, CancellationToken ct)
    {
        Habilitada(); ExigirTransaccion(); await Autorizar(usuario, false, ct);
        var c = await db.Set<ContratacionCartaq>().SingleOrDefaultAsync(c => c.Id == contrato && c.UsuarioId == usuario, ct);
        Exigir(c != null, 404, "Contratación inexistente.");
        Exigir(c!.Entorno == entorno && c.Estado == EstadoContratacionCartaq.PendientePago, 409, "La contratación cambió de entorno o ya está pagada.");
        Exigir(c.RevisionAprobadaEnUtc.HasValue,409,"Recepción debe aprobar la revisión presencial de documentos antes del pago.");
        Exigir(importe == c.Total && version == c.Version, 409, "Confirma el importe y la versión actual de CARTAQ antes de pagar.");
        var persona = await Beneficiario(usuario, c.ClientePersonaId, false, ct); var actual = await Cotizacion(persona, entorno, ct);
        Exigir(actual.ContratacionAnteriorId == c.ContratacionAnteriorId && actual.Total == c.Total && actual.Tipo == c.Tipo, 409, "La situación del socio cambió; revisa la contratación antes de pagar.");
        var pago = await db.Set<PagoCartaq>().SingleOrDefaultAsync(p => p.ContratacionId == c.Id, ct);
        if (pago == null) db.Add(new PagoCartaq { Id = Guid.NewGuid(), ContratacionId = c.Id, Importe = c.Total, Entorno = entorno, CreadoEnUtc = Ahora() });
        else { Exigir(pago.Estado == EstadoPago.Rechazado, 409, "Hay un pago de CARTAQ en curso; consulta el intento existente."); pago.Estado = EstadoPago.Pendiente; pago.ReferenciaExterna = null; pago.CreadoEnUtc = Ahora(); }
        return c.Total;
    }

    public async Task<DateTime?> ActualizarPagoAsync(Guid contrato, Guid paymentId, bool aprobado, bool rechazado, DateTime? fechaPago, CancellationToken ct)
    {
        ExigirTransaccion();
        var c = await db.Set<ContratacionCartaq>().SingleAsync(c => c.Id == contrato, ct);
        var pago = await db.Set<PagoCartaq>().SingleAsync(p => p.ContratacionId == contrato, ct);
        Exigir(pago.Importe == c.Total && pago.Entorno == c.Entorno, 409, "El pago no corresponde a la contratación.");
        if (pago.Estado == EstadoPago.Confirmado) return pago.ConfirmadoEnUtc;
        pago.ReferenciaExterna = "clip:" + paymentId;
        if (aprobado)
        {
            Exigir(c.Estado == EstadoContratacionCartaq.PendientePago, 409, "La contratación ya cambió de estado.");
            var ahora = Ahora(); var fechaValida = fechaPago.HasValue && fechaPago >= c.CreadoEnUtc.AddMinutes(-5) && fechaPago <= ahora.AddMinutes(5); DateOnly? inicio = fechaValida ? Dia(fechaPago!.Value) : null; var dia = inicio;
            if (c.ContratacionAnteriorId.HasValue)
            {
                var anterior = await db.Set<ContratacionCartaq>().AsNoTracking().SingleAsync(a => a.Id == c.ContratacionAnteriorId, ct);
                Exigir(anterior.ClientePersonaId == c.ClientePersonaId && anterior.Entorno == c.Entorno && anterior.PagoConfirmadoEnUtc.HasValue, 409, "La renovación no corresponde al titular.");
                inicio = dia.HasValue && anterior.FinPropuestoExclusivo > dia ? anterior.FinPropuestoExclusivo : dia;
            }
            else if(c.RegularizacionCartaqId.HasValue && inicio.HasValue) {
                var regularizada=await db.Set<RegularizacionCartaq>().AsNoTracking().SingleAsync(r=>r.Id==c.RegularizacionCartaqId,ct);
                Exigir(regularizada.ClientePersonaId==c.ClientePersonaId && regularizada.Entorno==c.Entorno,409,"Regularización incompatible.");
                if(regularizada.FinVigenciaExclusivo>inicio)inicio=regularizada.FinVigenciaExclusivo;
            }
            pago.Estado = EstadoPago.Confirmado; pago.ConfirmadoEnUtc = ahora;
            c.PagoConfirmadoEnUtc = ahora; c.PagoEfectuadoEnUtc = fechaValida ? fechaPago : null; c.MotivoPendiente = !inicio.HasValue ? "FechaPagoNoDisponible" : c.RevisionAprobadaEnUtc.HasValue ? "" : "RevisionPresencialPendiente"; c.InicioPropuesto = inicio; c.FinPropuestoExclusivo = inicio?.AddYears(1);
            c.Estado = !inicio.HasValue ? EstadoContratacionCartaq.PagadaPendienteDefinicion : c.RevisionAprobadaEnUtc.HasValue ? EstadoContratacionCartaq.Activada : EstadoContratacionCartaq.PagadaPendienteActivacion;
            c.Version = Guid.NewGuid(); return ahora;
        }
        if (rechazado) pago.Estado = EstadoPago.Rechazado;
        return null;
    }

    private async Task<CotizacionCartaqConsulta> Cotizacion(ClientePersona persona, EntornoClip entorno, CancellationToken ct)
    {
        var regularizada=await db.Set<RegularizacionCartaq>().AsNoTracking().SingleOrDefaultAsync(r=>r.ClientePersonaId==persona.Id && r.Entorno==entorno,ct);
        if (persona.UsuarioId.HasValue) Exigir(regularizada!=null || !await db.Membresias.AnyAsync(m => m.UsuarioId == persona.UsuarioId, ct), 409, "El Administrador debe regularizar la inscripción anterior antes de contratar.");
        var pagadas = db.Set<ContratacionCartaq>().AsNoTracking().Where(c => c.ClientePersonaId == persona.Id && c.Entorno == entorno && c.PagoConfirmadoEnUtc != null);
        Exigir(!await pagadas.AnyAsync(c => c.Estado == EstadoContratacionCartaq.PagadaPendienteDefinicion, ct), 409, "La contratación anterior requiere definir su periodo antes de renovar.");
        Exigir(!await pagadas.AnyAsync(c=>c.Estado==EstadoContratacionCartaq.PagadaPendienteActivacion,ct),409,"Completa la revisión presencial del pago anterior antes de renovar.");
        var anterior = await pagadas.OrderByDescending(c => c.FinPropuestoExclusivo).ThenByDescending(c => c.Id).FirstOrDefaultAsync(ct);
        var inscripcion = anterior == null && regularizada?.InscripcionCubierta!=true ? 3000m : 0m;
        return new(persona.Id, persona.NumeroCliente, inscripcion>0 ? TipoContratacionCartaq.Alta : TipoContratacionCartaq.Renovacion, inscripcion, 9000, inscripcion + 9000, entorno, anterior?.Id);
    }
    private async Task<ClientePersona> Beneficiario(Guid actor, Guid id, bool operativa, CancellationToken ct)
    {
        var persona = await db.Set<ClientePersona>().AsNoTracking().Include(p => p.Usuario).Include(p => p.Tutor)
            .SingleOrDefaultAsync(p => p.Id == id && (operativa || p.UsuarioId == actor || p.TutorUsuarioId == actor), ct);
        Exigir(persona != null, 404, "Perfil personal inexistente.");
        Exigir(persona!.Activo && (persona.Usuario?.Activo == true || persona.Tutor?.Activo == true), 409, "El beneficiario requiere una cuenta activa.");
        return persona;
    }
    private async Task Autorizar(Guid actor, bool operativa, CancellationToken ct) => Exigir(await db.PerfilesUsuario.AsNoTracking().AnyAsync(p => p.Id == actor && p.Activo &&
        (!operativa || p.Rol == RolUsuario.Administrador || p.Rol == RolUsuario.Recepcion), ct), 403, "No tienes permiso para esta contratación.");
    private void Habilitada() { Exigir(options.Value.Habilitada, 503, "La contratación CARTAQ no está habilitada."); }
    private void ExigirTransaccion() { if (db.Database.IsRelational() && db.Database.CurrentTransaction == null) throw new InvalidOperationException("El pago CARTAQ requiere la transacción de Clip."); }
    private async Task<T> Escribir<T>(Func<Task<T>> op, CancellationToken ct) { if (db.Database.IsRelational()) return await tx.EjecutarAsync(op, ct); var r = await op(); await db.SaveChangesAsync(ct); return r; }
    private DateTime Ahora() => reloj.GetUtcNow().UtcDateTime;
    private static DateOnly Dia(DateTime fecha) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(fecha, TimeZoneInfo.FindSystemTimeZoneById("America/Cancun")));
    private static ContratacionCartaqConsulta Consulta(ContratacionCartaq c) => new(c.Id, c.UsuarioId, c.ClientePersonaId, c.Tipo, c.Estado, c.Inscripcion, c.Anualidad, c.Total, c.Entorno, c.Version, c.CreadoEnUtc, c.PagoConfirmadoEnUtc, c.InicioPropuesto, c.FinPropuestoExclusivo, c.PagoEfectuadoEnUtc, c.MotivoPendiente,c.RevisionAprobadaEnUtc,c.RevisadoPorId);
    private static void Exigir(bool ok, int status, string mensaje) { if (!ok) throw new OperacionException(status, mensaje); }
}
