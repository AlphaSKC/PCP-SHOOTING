using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class MembresiasService(IMembresiasPersistence membresias,PcpShootingDbContext db,IOptions<ClipSandboxOptions> clip) : IMembresiasService
{
    public async Task<MembresiaVigente?> ConsultarVigenteAsync(
        Guid usuarioId, DateOnly fechaLocal, CancellationToken cancellationToken = default)
    {
        var actual=await db.Set<ContratacionCartaq>().AsNoTracking().Where(c=>c.UsuarioId==usuarioId && c.Entorno==clip.Value.Environment && c.Estado==EstadoContratacionCartaq.Activada
            && c.InicioPropuesto<=fechaLocal && c.FinPropuestoExclusivo>fechaLocal
            && db.Set<ClientePersona>().Any(p=>p.Id==c.ClientePersonaId && p.UsuarioId==usuarioId && p.Activo))
            .OrderByDescending(c=>c.InicioPropuesto).Select(c=>new MembresiaVigente(c.Id,c.InicioPropuesto!.Value,c.FinPropuestoExclusivo!.Value)).FirstOrDefaultAsync(cancellationToken);
        if(actual!=null)return actual;
        var membresia = await membresias.BuscarVigenteAsync(usuarioId, fechaLocal, cancellationToken);
        return membresia is null
            ? null
            : new MembresiaVigente(membresia.Id, membresia.InicioVigencia, membresia.FinVigenciaExclusivo);
    }
}
