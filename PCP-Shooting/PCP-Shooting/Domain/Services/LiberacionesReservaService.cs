using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class LiberacionesReservaService(PcpShootingDbContext db, ITransaccionesPersistence tx, TimeProvider reloj)
{
    public Task<LiberacionReservaConsulta> LiberarApartadoAsync(Guid usuario, Guid id, CancellationToken ct) =>
        EjecutarAsync(async () =>
        {
            var apartado = await db.Apartados.SingleOrDefaultAsync(a => a.Id == id && a.UsuarioId == usuario, ct)
                ?? throw new OperacionException(404, "Apartado inexistente.");
            var reserva = await db.ReservasWeb.SingleOrDefaultAsync(r => r.ApartadoId == id, ct);
            if (reserva is not null && reserva.UsuarioId != usuario)
                throw new OperacionException(409, "El apartado está asociado a otra cuenta.");
            return await LiberarAsync(apartado, reserva, ct);
        }, ct);

    public Task<LiberacionReservaConsulta> LiberarReservaAsync(Guid usuario, Guid id, CancellationToken ct) =>
        EjecutarAsync(async () =>
        {
            var reserva = await db.ReservasWeb.SingleOrDefaultAsync(r => r.Id == id && r.UsuarioId == usuario, ct)
                ?? throw new OperacionException(404, "Reserva inexistente.");
            var apartado = reserva.ApartadoId is Guid apartadoId
                ? await db.Apartados.SingleAsync(a => a.Id == apartadoId, ct) : null;
            if (apartado is not null && apartado.UsuarioId != usuario)
                throw new OperacionException(409, "La reserva está asociada a un apartado de otra cuenta.");
            return await LiberarAsync(apartado, reserva, ct);
        }, ct);

    private async Task<LiberacionReservaConsulta> LiberarAsync(Apartado? apartado, ReservaWeb? reserva, CancellationToken ct)
    {
        if (reserva is not null && (reserva.PagoConfirmadoEnUtc.HasValue || reserva.EsCanjePremio
                || reserva.EstadoAsistencia != EstadoAsistenciaReserva.Pendiente
                || await db.PagosReserva.AnyAsync(p => p.ReservaId == reserva.Id, ct)
                || await db.IntentosPagoClip.AnyAsync(i => i.ReservaId == reserva.Id, ct)))
            throw new OperacionException(409, "La reserva ya tiene un pago o intento iniciado. No se puede liberar anticipadamente.");

        var anterior = reserva?.LiberadoEnUtc ?? apartado?.LiberadoEnUtc;
        if (anterior.HasValue) return new(apartado?.Id, reserva?.Id, anterior.Value);

        var ahora = reloj.GetUtcNow().UtcDateTime;
        // PostgreSQL conserva microsegundos. El resultado de un reintento debe tener la misma marca temporal.
        ahora = ahora.AddTicks(-(ahora.Ticks % 10));
        if ((reserva is not null && (reserva.VencePagoEnUtc <= ahora || reserva.InicioUtc <= ahora))
            || (apartado is not null && (apartado.VenceEnUtc <= ahora || apartado.InicioUtc <= ahora)))
            throw new OperacionException(409, "El plazo del apartado terminó.");

        if (apartado is not null) apartado.LiberadoEnUtc = ahora;
        if (reserva is not null)
        {
            reserva.LiberadoEnUtc = ahora;
            reserva.VersionBeneficiarios = Guid.NewGuid();
        }
        return new(apartado?.Id, reserva?.Id, ahora);
    }

    private async Task<LiberacionReservaConsulta> EjecutarAsync(Func<Task<LiberacionReservaConsulta>> operacion, CancellationToken ct)
    {
        try
        {
            if (db.Database.IsRelational()) return await tx.EjecutarAsync(operacion, ct);
            var resultado = await operacion();
            await db.SaveChangesAsync(ct);
            return resultado;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new OperacionException(409, "La selección cambió. Consulta su estado antes de continuar.");
        }
    }
}
