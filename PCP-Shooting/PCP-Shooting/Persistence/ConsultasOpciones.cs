using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence;

internal static class ConsultasOpciones
{
    public static async Task<Dictionary<Guid,IReadOnlyList<OpcionProductoConsulta>>> CargarAsync(PcpShootingDbContext db,Guid[] ids,bool incluirInactivas,CancellationToken ct)
    {
        var filas=await db.Set<OpcionProducto>().AsNoTracking().Where(o=>ids.Contains(o.ProductoId) && (incluirInactivas || o.Activa))
            .OrderBy(o=>o.Orden).ThenBy(o=>o.Id).Select(o=>new {o.ProductoId, Opcion=new OpcionProductoConsulta(o.Id,o.Sku,o.Valor,o.Precio,o.Orden,o.Activa,
                db.MovimientosInventario.Where(m=>m.OpcionId==o.Id).Sum(m=>(long?)m.VariacionCantidad)??0,
                (db.MovimientosInventario.Where(m=>m.OpcionId==o.Id).Sum(m=>(long?)m.VariacionCantidad)??0)<=0)}).ToArrayAsync(ct);
        return filas.GroupBy(f=>f.ProductoId).ToDictionary(g=>g.Key,g=>(IReadOnlyList<OpcionProductoConsulta>)g.Select(f=>f.Opcion).ToArray());
    }
}
