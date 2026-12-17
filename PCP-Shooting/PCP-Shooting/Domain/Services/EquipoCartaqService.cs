using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class EquipoCartaqService(PcpShootingDbContext db, ITransaccionesPersistence tx,
    TimeProvider reloj, IOptions<ClipSandboxOptions> clip)
{
    public async Task<IReadOnlyList<EquipoCartaqConsulta>> ListarAsync(Guid actor, Guid persona, CancellationToken ct)
    {
        await AutorizarAsync(actor, ct);
        await ValidarPersonaAsync(persona, ct);
        return (await db.Set<EquipoCartaq>().AsNoTracking().Where(e => e.ClientePersonaId == persona)
            .OrderBy(e => e.Identificador).ToListAsync(ct)).Select(Consulta).ToArray();
    }

    public Task<EquipoCartaqConsulta> RegistrarAsync(Guid actor, Guid persona, RegistrarEquipoCartaq datos, CancellationToken ct)
    {
        var identificador = datos.Identificador.Trim().ToUpperInvariant();
        var descripcion = datos.Descripcion.Trim();
        Exigir(datos.IdOperacion != Guid.Empty && identificador.Length is > 0 and <= 80 && descripcion.Length is > 0 and <= 200,
            400, "Indica una operación, un identificador y una descripción válidos.");
        return tx.EjecutarAsync(async () =>
        {
            await AutorizarAsync(actor, ct);
            var anterior = await db.Set<EquipoCartaq>().AsNoTracking().SingleOrDefaultAsync(e => e.Id == datos.IdOperacion, ct);
            if (anterior is not null)
            {
                Exigir(anterior.RegistradoPorId == actor && anterior.ClientePersonaId == persona &&
                    anterior.Identificador == identificador && anterior.Descripcion == descripcion, 409, "IdOperacion utilizado en otro registro.");
                return Consulta(anterior);
            }
            await ValidarPersonaAsync(persona, ct);
            Exigir(!await db.Set<EquipoCartaq>().AnyAsync(e => e.ClientePersonaId == persona && e.Identificador == identificador, ct),
                409, "El beneficiario ya tiene un equipo con ese identificador.");
            var equipo = new EquipoCartaq
            {
                Id = datos.IdOperacion, ClientePersonaId = persona, Identificador = identificador, Descripcion = descripcion,
                RegistradoPorId = actor, RegistradoEnUtc = reloj.GetUtcNow().UtcDateTime
            };
            db.Add(equipo);
            return Consulta(equipo);
        }, ct);
    }

    public async Task<IReadOnlyList<RevisionEquipoCartaqConsulta>> HistorialAsync(Guid actor, Guid reserva, Guid participante, CancellationToken ct)
    {
        await AutorizarAsync(actor, ct);
        Exigir(await db.ParticipantesReserva.AnyAsync(p => p.Id == participante && p.ReservaId == reserva, ct), 404, "Participante inexistente.");
        return (await db.Set<RevisionEquipoCartaq>().AsNoTracking().Where(x => x.ParticipanteId == participante)
            .OrderByDescending(x => x.Secuencia).ToListAsync(ct)).Select(Consulta).ToArray();
    }

    public Task<RevisionEquipoCartaqConsulta> DeclararAsync(Guid actor, Guid reserva, Guid participante, DeclararEquipoCartaq datos, CancellationToken ct)
    {
        Exigir(datos.EquipoId != Guid.Empty, 400, "Indica el equipo declarado.");
        return GuardarAsync(actor, reserva, participante, datos.IdOperacion, datos.Version, datos.EquipoId, null, null, ct);
    }

    public Task<RevisionEquipoCartaqConsulta> RevisarAsync(Guid actor, Guid reserva, Guid participante, RevisarEquipoCartaq datos, CancellationToken ct)
    {
        Exigir(datos.Version != Guid.Empty && datos.Coincide.HasValue && datos.CumpleCondicion.HasValue,
            400, "Indica la versión y confirma ambas comprobaciones de Recepción.");
        return GuardarAsync(actor, reserva, participante, datos.IdOperacion, datos.Version, null, datos.Coincide, datos.CumpleCondicion, ct);
    }

    public async Task<bool> BloqueaLlegadaAsync(Guid reserva, CancellationToken ct)
    {
        var entorno = clip.Value.Environment;
        var revisiones = db.Set<RevisionEquipoCartaq>().AsNoTracking();
        return await (from rev in revisiones
            join participante in db.ParticipantesReserva on rev.ParticipanteId equals participante.Id
            join equipo in db.Set<EquipoCartaq>() on rev.EquipoId equals equipo.Id
            where participante.ReservaId == reserva
                && !revisiones.Any(posterior => posterior.ParticipanteId == rev.ParticipanteId && posterior.Secuencia > rev.Secuencia)
                && (rev.Coincide != true || rev.CumpleCondicion != true || rev.Entorno != entorno || participante.ClientePersonaId != equipo.ClientePersonaId)
            select rev.Id).AnyAsync(ct);
    }

    private async Task<RevisionEquipoCartaqConsulta> GuardarAsync(Guid actor, Guid reserva, Guid participante,
        Guid operacion, Guid? version, Guid? equipoId, bool? coincide, bool? cumple, CancellationToken ct)
    {
        Exigir(operacion != Guid.Empty, 400, "Indica IdOperacion.");
        try
        {
            return await tx.EjecutarAsync(async () =>
            {
                await AutorizarAsync(actor, ct);
                var p = await db.ParticipantesReserva.Include(x => x.Reserva)
                    .SingleOrDefaultAsync(x => x.Id == participante && x.ReservaId == reserva, ct)
                    ?? throw new OperacionException(404, "Participante inexistente.");
                var revisiones = db.Set<RevisionEquipoCartaq>().AsNoTracking();
                var recibo = await revisiones.SingleOrDefaultAsync(x => x.Id == operacion, ct);
                if (recibo is not null)
                {
                    Exigir(recibo.ActorId == actor && recibo.ParticipanteId == participante && recibo.VersionAnterior == version
                        && (!equipoId.HasValue || recibo.EquipoId == equipoId) && recibo.Coincide == coincide && recibo.CumpleCondicion == cumple,
                        409, "IdOperacion utilizado en otra declaración o revisión.");
                    return Consulta(recibo);
                }
                Exigir(p.Reserva.EstadoAsistencia == EstadoAsistenciaReserva.Pendiente && p.Reserva.PagoConfirmadoEnUtc.HasValue,
                    409, "Solo se puede gestionar equipo de una reserva pagada y pendiente de llegada.");
                var anterior = await revisiones.Where(x => x.ParticipanteId == participante)
                    .OrderByDescending(x => x.Secuencia).FirstOrDefaultAsync(ct);
                Exigir(anterior?.Id == version, 409, "La declaración o revisión cambió. Recarga la visita.");
                var seleccionado = equipoId ?? anterior?.EquipoId
                    ?? throw new OperacionException(409, "Registra primero la declaración del equipo.");
                var equipo = await db.Set<EquipoCartaq>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == seleccionado, ct);
                Exigir(equipo is not null && equipo.ClientePersonaId == p.ClientePersonaId, 409, "El equipo no pertenece a este beneficiario.");
                var ahora = reloj.GetUtcNow().UtcDateTime;
                if (coincide.HasValue)
                {
                    var cfg = await db.ConfiguracionOperativa.AsNoTracking().SingleAsync(ct);
                    Exigir(ahora >= p.Reserva.InicioUtc.AddMinutes(-cfg.LlegadaAnticipadaMinutos)
                        && ahora <= p.Reserva.InicioUtc.AddMinutes(cfg.ToleranciaLlegadaMinutos),
                        409, "La revisión presencial requiere estar dentro de la ventana de llegada.");
                }
                var entorno = clip.Value.Environment;
                if (coincide == true && cumple == true)
                {
                    await ValidarPersonaAsync(equipo!.ClientePersonaId, ct);
                    var vigentes = await VigenciasCartaq.BuscarAsync(db, [equipo.ClientePersonaId], p.Reserva.Fecha, entorno, ct);
                    Exigir(vigentes.Contains(equipo.ClientePersonaId), 409, "El beneficiario requiere vigencia CARTAQ para la fecha de la visita.");
                }
                var revision = new RevisionEquipoCartaq
                {
                    Id = operacion, ParticipanteId = participante, EquipoId = seleccionado, ActorId = actor, VersionAnterior = version,
                    Secuencia = (anterior?.Secuencia ?? 0) + 1, Entorno = entorno, FechaUtc = ahora,
                    Coincide = coincide, CumpleCondicion = cumple
                };
                db.Add(revision);
                p.Reserva.VersionAsistencia = Guid.NewGuid();
                return Consulta(revision);
            }, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new OperacionException(409, "La asistencia cambió. Recarga la reserva y reintenta la operación.");
        }
    }

    private async Task ValidarPersonaAsync(Guid persona, CancellationToken ct) => Exigir(
        await db.Set<ClientePersona>().AnyAsync(p => p.Id == persona && p.Activo &&
            (p.UsuarioId != null && p.Usuario!.Activo || p.TutorUsuarioId != null && p.Tutor!.Activo), ct),
        404, "Beneficiario activo inexistente.");

    private async Task AutorizarAsync(Guid actor, CancellationToken ct) => Exigir(
        await db.PerfilesUsuario.AnyAsync(p => p.Id == actor && p.Activo && (p.Rol == RolUsuario.Administrador || p.Rol == RolUsuario.Recepcion), ct),
        403, "No tienes permiso para gestionar equipo propio.");

    private static EquipoCartaqConsulta Consulta(EquipoCartaq e) =>
        new(e.Id, e.Identificador, e.Descripcion, e.RegistradoPorId, e.RegistradoEnUtc);

    private static RevisionEquipoCartaqConsulta Consulta(RevisionEquipoCartaq r) =>
        new(r.Id, r.ParticipanteId, r.EquipoId, r.Coincide is null ? "Pendiente" : r.Coincide == true && r.CumpleCondicion == true ? "Aprobada" : "Rechazada",
            r.Coincide, r.CumpleCondicion, r.ActorId, r.FechaUtc);

    private static void Exigir(bool condicion, int status, string mensaje)
    {
        if (!condicion) throw new OperacionException(status, mensaje);
    }
}
