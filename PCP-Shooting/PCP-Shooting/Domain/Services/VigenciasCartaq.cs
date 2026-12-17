using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

internal static class VigenciasCartaq
{
    public static async Task<HashSet<Guid>> BuscarAsync(PcpShootingDbContext db, Guid[] ids,
        DateOnly fecha, EntornoClip entorno, CancellationToken ct)
    {
        var socios = (await db.Set<ContratacionCartaq>().AsNoTracking()
            .Where(c => ids.Contains(c.ClientePersonaId) && c.Entorno == entorno && c.Estado == EstadoContratacionCartaq.Activada
                && c.InicioPropuesto <= fecha && c.FinPropuestoExclusivo > fecha)
            .Select(c => c.ClientePersonaId).Distinct().ToListAsync(ct)).ToHashSet();
        var pendientes = ids.Where(id => !socios.Contains(id)).ToArray();
        if (pendientes.Length == 0) return socios;
        // La regularización identifica el entorno de una vigencia histórica.
        var regularizados = await db.Set<RegularizacionCartaq>().AsNoTracking()
            .Where(r => pendientes.Contains(r.ClientePersonaId) && r.Entorno == entorno
                && r.InicioVigencia <= fecha && r.FinVigenciaExclusivo > fecha)
            .Select(r => r.ClientePersonaId).Distinct().ToListAsync(ct);
        socios.UnionWith(regularizados);
        return socios;
    }
}
