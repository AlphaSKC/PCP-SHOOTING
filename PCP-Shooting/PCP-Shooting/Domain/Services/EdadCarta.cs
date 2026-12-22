using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

internal static class EdadCarta
{
    internal static async Task ValidarAsync(PcpShootingDbContext db, Guid usuario, DateTime ahoraUtc, CancellationToken ct)
    {
        var nacimiento = await db.Set<ClientePersona>()
            .Where(p => p.UsuarioId == usuario && p.Activo)
            .Select(p => p.Nacimiento).SingleOrDefaultAsync(ct);
        var hoy = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(ahoraUtc, TimeZoneInfo.FindSystemTimeZoneById("America/Cancun")));
        if (nacimiento is null || nacimiento.Value > hoy.AddYears(-18))
            throw new OperacionException(409, "Para pedir este producto necesitas una fecha de nacimiento registrada y tener al menos 18 años.");
    }
}
