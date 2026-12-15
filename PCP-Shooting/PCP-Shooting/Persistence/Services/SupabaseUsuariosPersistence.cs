using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Persistence.Interfaces;

namespace PCP_Shooting.Persistence.Services;

public sealed class SupabaseUsuariosPersistence(PcpShootingDbContext db) : ISupabaseUsuariosPersistence
{
    public async Task<IReadOnlyDictionary<Guid,string>> ConsultarCorreosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if(ids.Count==0)return new Dictionary<Guid,string>();
        var identificadores=ids.Distinct().ToArray();
        var filas=await db.Database.SqlQuery<CuentaCorreo>($"""
            SELECT id AS "Id", email AS "Correo" FROM auth.users
            WHERE id = ANY({identificadores}) AND deleted_at IS NULL AND email IS NOT NULL
            """).ToListAsync(ct);
        return filas.ToDictionary(c=>c.Id,c=>c.Correo);
    }

    private sealed class CuentaCorreo
    {
        public Guid Id {get;set;}
        public string Correo {get;set;}="";
    }

    public Task<string?> ConsultarCorreoAsync(Guid id, CancellationToken ct) => db.Database.SqlQuery<string>($"""
        SELECT email AS "Value" FROM auth.users
        WHERE id = {id} AND deleted_at IS NULL AND email IS NOT NULL
        """).SingleOrDefaultAsync(ct);

    public async Task<Guid?> BuscarCuentaConfirmadaAsync(string correo, CancellationToken ct)
    {
        var id = await db.Database.SqlQuery<Guid>($"""
            SELECT id AS "Value" FROM auth.users
            WHERE lower(email) = lower({correo})
                AND email_confirmed_at IS NOT NULL
                AND deleted_at IS NULL
                AND (banned_until IS NULL OR banned_until <= now())
            """).SingleOrDefaultAsync(ct);
        return id == Guid.Empty ? null : id;
    }
}
