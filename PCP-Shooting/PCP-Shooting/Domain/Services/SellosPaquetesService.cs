using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class SellosPaquetesService(PcpShootingDbContext db, ITransaccionesPersistence tx,
    IOptions<SellosPaquetesOptions> options, TimeProvider reloj, IPremiosPaquetesService? premios = null) : ISellosPaquetesService
{
    private bool Elegible(bool prueba, DateTime fecha) => options.Value.ModoPaquetes && options.Value.Habilitado && options.Value.InicioUtc.HasValue
        && fecha >= options.Value.InicioUtc.Value.UtcDateTime && (!prueba || options.Value.PermitirSandbox);

    public async Task<bool> ValidarAntesPagoAsync(ReservaWeb reserva, bool esPrueba, CancellationToken ct)
    {
        if (!Elegible(esPrueba, reloj.GetUtcNow().UtcDateTime)) return false;
        Exigir(reserva.Participantes.Count > 0 && reserva.Participantes.All(p => p.ClientePersonaId.HasValue), 409,
            "Selecciona el beneficiario de cada paquete antes de pagar.");
        var ids = reserva.Participantes.Select(p => p.ClientePersonaId!.Value).Distinct().ToArray();
        var disponibles = await db.Set<ClientePersona>().AsNoTracking().Where(p => ids.Contains(p.Id) && p.Activo &&
            (p.UsuarioId != null && p.Usuario!.Activo || p.TutorUsuarioId == reserva.UsuarioId && p.Tutor!.Activo)).CountAsync(ct);
        Exigir(disponibles == ids.Length, 409, "Algún beneficiario dejó de estar disponible. Revisa la selección antes de pagar.");
        return true;
    }

    public async Task AcreditarPagoAsync(PagoReserva pago, CancellationToken ct)
    {
        if (!options.Value.Habilitado || !pago.AcreditaSellosPaquetes) return;
        Exigir(options.Value.ModoPaquetes, 503, "Selecciona el programa por paquetes antes de habilitar su acreditación.");
        Exigir(options.Value.InicioUtc.HasValue, 503, "Configura el lanzamiento antes de habilitar sellos por paquetes.");
        Exigir(pago.Estado == EstadoPago.Confirmado && pago.ConfirmadoEnUtc.HasValue, 409, "La acreditación requiere pago completo confirmado.");
        if (!Elegible(pago.EsPrueba, pago.ConfirmadoEnUtc!.Value)) return;
        if (db.Database.IsRelational() && db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("La acreditación debe compartir la transacción del pago.");
        var anterior = await db.Set<AcreditacionSellosPaquete>().SingleOrDefaultAsync(a => a.Id == pago.Id, ct);
        if (anterior is not null) { Exigir(anterior.ReservaId == pago.ReservaId, 409, "La acreditación corresponde a otra reserva."); return; }
        var reserva = await db.ReservasWeb.Include(r => r.Participantes).SingleAsync(r => r.Id == pago.ReservaId, ct);
        Exigir(reserva.PagoConfirmadoEnUtc.HasValue && reserva.Total == pago.Importe && pago.Importe > 0
            && reserva.Participantes.Count > 0 && reserva.Participantes.All(p => p.ClientePersonaId.HasValue && p.NumeroCliente != null),
            409, "El pago o las asignaciones no permiten acreditar paquetes.");
        var unidades = UnidadesReserva.Contar(reserva.Participantes.Select(p => p.CantidadPaquetes));
        Exigir(UnidadesReserva.ImporteCotizado(reserva) == pago.Importe, 409, "Las unidades no coinciden con el pago completo.");
        var ids = reserva.Participantes.Select(p => p.ClientePersonaId!.Value).Distinct().ToArray();
        var personas = await db.Set<ClientePersona>().AsNoTracking().Where(p => ids.Contains(p.Id)).ToListAsync(ct);
        Exigir(reserva.Participantes.All(p => personas.Any(c => c.Id == p.ClientePersonaId && c.NumeroCliente == p.NumeroCliente
            && (c.UsuarioId.HasValue || c.TutorUsuarioId == reserva.UsuarioId))), 409, "Las identidades no corresponden a la compra pagada.");
        var obtenido = pago.ConfirmadoEnUtc.Value;
        Exigir(obtenido <= reloj.GetUtcNow().UtcDateTime, 409, "La fecha de pago no puede ser futura.");
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Cancun");
        var vence = TimeZoneInfo.ConvertTimeToUtc(TimeZoneInfo.ConvertTimeFromUtc(obtenido, zona).AddMonths(6), zona);
        var acreditacion = new AcreditacionSellosPaquete { Id = pago.Id, ReservaId = reserva.Id, Unidades = unidades,
            PagoConfirmadoEnUtc = obtenido, AcreditadoEnUtc = reloj.GetUtcNow().UtcDateTime, EsPrueba = pago.EsPrueba };
        db.Add(acreditacion);
        foreach (var participante in reserva.Participantes) db.Add(new LoteSellosPaquete {
            Id = Guid.NewGuid(), Acreditacion = acreditacion, ParticipanteReservaId = participante.Id,
            ClientePersonaId = participante.ClientePersonaId!.Value, NumeroCliente = participante.NumeroCliente!,
            PaqueteId = reserva.PaqueteId, CodigoPaquete = reserva.CodigoPaquete, NombrePaquete = reserva.NombrePaquete,
            Cantidad = participante.CantidadPaquetes, ObtenidoEnUtc = obtenido, VenceEnUtc = vence
        });
        if (premios is not null && (await ConfiguracionPremiosService.LeerAsync(db, options.Value, ct)).PremiosHabilitados) {
            await db.SaveChangesAsync(ct);
            foreach (var persona in ids) await premios.GenerarAsync(persona, ct);
        }
    }

    public async Task<AcreditacionSellosConsulta> ConciliarAsync(Guid actor, Guid pagoId, CancellationToken ct)
    {
        async Task<AcreditacionSellosConsulta> Operacion()
        {
            await Autorizar(actor, true, ct, soloAdmin: true);
            var pago = await db.PagosReserva.SingleOrDefaultAsync(p => p.Id == pagoId, ct) ?? throw new OperacionException(404, "Pago inexistente.");
            Exigir(pago.Estado == EstadoPago.Confirmado && pago.ConfirmadoEnUtc.HasValue, 409, "El pago no está confirmado.");
            await AcreditarPagoAsync(pago, ct); await db.SaveChangesAsync(ct);
            var registro = await db.Set<AcreditacionSellosPaquete>().AsNoTracking().SingleOrDefaultAsync(a => a.Id == pagoId, ct);
            return new(pagoId, registro is not null, registro?.Unidades ?? 0);
        }
        if (db.Database.IsRelational()) return await tx.EjecutarAsync(Operacion, ct);
        return await Operacion();
    }

    public async Task<SaldoSellosPaquetesConsulta> PropioAsync(Guid actor, FiltroPagina filtro, CancellationToken ct)
    {
        await Autorizar(actor, false, ct);
        var persona = await db.Set<ClientePersona>().AsNoTracking().SingleOrDefaultAsync(p => p.UsuarioId == actor, ct)
            ?? throw new OperacionException(404, "Perfil personal inexistente.");
        return await Leer(persona, filtro, ct);
    }
    public async Task<SaldoSellosPaquetesConsulta> ConsultarAsync(Guid actor, Guid persona, bool operativa, FiltroPagina filtro, CancellationToken ct)
    {
        await Autorizar(actor, operativa, ct);
        var cliente = await db.Set<ClientePersona>().AsNoTracking().SingleOrDefaultAsync(p => p.Id == persona
            && (operativa || p.UsuarioId == null && p.TutorUsuarioId == actor), ct) ?? throw new OperacionException(404, "Perfil personal inexistente.");
        return await Leer(cliente, filtro, ct);
    }

    private async Task<SaldoSellosPaquetesConsulta> Leer(ClientePersona persona, FiltroPagina filtro, CancellationToken ct)
    {
        Validator.ValidateObject(filtro, new ValidationContext(filtro), true);
        await using var lectura = db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct) : null;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var lotes = db.Set<LoteSellosPaquete>().AsNoTracking().Where(l => l.ClientePersonaId == persona.Id);
        var total = await lotes.SumAsync(l => (long?)l.Cantidad, ct) ?? 0;
        var usados = await lotes.SumAsync(l => (long?)l.Consumidos, ct) ?? 0;
        var vigentes = await lotes.Where(l => l.VenceEnUtc > ahora).SumAsync(l => (long?)(l.Cantidad - l.Consumidos), ct) ?? 0;
        var vencidos = await lotes.Where(l => l.VenceEnUtc <= ahora).SumAsync(l => (long?)(l.Cantidad - l.Consumidos), ct) ?? 0;
        var historial = await PaginacionConsulta.CrearAsync(lotes.OrderByDescending(l => l.ObtenidoEnUtc).ThenByDescending(l => l.Id)
            .Select(l => new LoteSellosConsulta(l.Id, l.Acreditacion.ReservaId, l.AcreditacionId, l.PaqueteId, l.CodigoPaquete, l.NombrePaquete,
                l.Cantidad, l.Consumidos, l.Cantidad - l.Consumidos, l.ObtenidoEnUtc, l.VenceEnUtc,
                l.Consumidos == l.Cantidad ? "Consumido" : l.VenceEnUtc <= ahora ? "Vencido" : "Vigente")), filtro, ct);
        var cfg = await ConfiguracionPremiosService.LeerAsync(db, options.Value, ct);
        return new(persona.Id, persona.NumeroCliente, options.Value.Habilitado, total, vigentes, vencidos, usados, historial,
            options.Value.ModoPaquetes && cfg.PremiosHabilitados,
            options.Value.ModoPaquetes && cfg.CanjesHabilitados, cfg.SellosRequeridos, cfg.PaquetePremioId, cfg.NombrePaquetePremio, cfg.TextoPremio);
    }

    private async Task Autorizar(Guid actor, bool operativa, CancellationToken ct, bool soloAdmin = false) => Exigir(await db.PerfilesUsuario.AsNoTracking().AnyAsync(p => p.Id == actor && p.Activo
        && (!operativa || p.Rol == RolUsuario.Administrador || !soloAdmin && p.Rol == RolUsuario.Recepcion), ct), 403, "No tienes permiso para consultar o conciliar estos sellos.");
    private static void Exigir(bool condicion, int status, string mensaje) { if (!condicion) throw new OperacionException(status, mensaje); }
}
