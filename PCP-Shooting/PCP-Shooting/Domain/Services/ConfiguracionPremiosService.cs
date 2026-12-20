using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class ConfiguracionPremiosService(PcpShootingDbContext db, IOptions<SellosPaquetesOptions> options,
    ITransaccionesPersistence tx)
{
    public static async Task<ConfiguracionPremiosConsulta> LeerAsync(PcpShootingDbContext db, SellosPaquetesOptions defaults, CancellationToken ct)
    {
        var row = await db.Set<ConfiguracionPremiosPaquetes>().AsNoTracking().SingleOrDefaultAsync(ct);
        var paqueteId = row is null ? defaults.PaquetePremioId : row.PaquetePremioId;
        var nombre = await db.Paquetes.AsNoTracking().Where(p => p.Id == paqueteId).Select(p => p.Nombre).SingleOrDefaultAsync(ct);
        return new(row?.SellosRequeridos ?? 10, paqueteId, nombre, row?.PremiosHabilitados ?? defaults.PremiosHabilitados,
            row?.CanjesHabilitados ?? defaults.CanjesHabilitados, row?.Version ?? Guid.Empty, row?.TextoPremio);
    }

    public Task<ConfiguracionPremiosConsulta> LeerAsync(CancellationToken ct) => LeerAsync(db, options.Value, ct);

    public async Task<ConfiguracionPremiosConsulta> ActualizarAsync(ActualizarConfiguracionPremios datos, CancellationToken ct)
    {
        var texto = datos.TextoPremio?.Trim();
        if (texto?.Length > 120)
            throw new OperacionException(400, "El nombre del premio admite hasta 120 caracteres.");
        if (datos.SellosRequeridos <= 0 || datos.PaquetePremioId == Guid.Empty ||
            (datos.PremiosHabilitados && datos.PaquetePremioId is null))
            throw new OperacionException(400, "Indica sellos positivos y un paquete válido al habilitar premios.");
        if ((datos.PremiosHabilitados || datos.CanjesHabilitados) && !options.Value.ModoPaquetes)
            throw new OperacionException(409, "Selecciona el programa por paquetes antes de habilitar premios o canjes.");

        async Task<ConfiguracionPremiosConsulta> Guardar()
        {
            var row = await db.Set<ConfiguracionPremiosPaquetes>().SingleOrDefaultAsync(ct);
            if ((row?.Version ?? Guid.Empty) != datos.Version)
                throw new OperacionException(409, "La configuración cambió. Recarga antes de guardar.");
            var paquete = datos.PaquetePremioId.HasValue
                ? await db.Paquetes.AsNoTracking().SingleOrDefaultAsync(p => p.Id == datos.PaquetePremioId && p.Activo, ct)
                : null;
            if (datos.PaquetePremioId.HasValue && paquete is null)
                throw new OperacionException(400, "Selecciona un paquete activo.");
            if (row is null)
            {
                row = new ConfiguracionPremiosPaquetes();
                db.Add(row);
            }
            row.SellosRequeridos = datos.SellosRequeridos;
            row.TextoPremio = string.IsNullOrEmpty(texto) ? null : texto;
            row.PaquetePremioId = datos.PaquetePremioId;
            row.PremiosHabilitados = datos.PremiosHabilitados;
            row.CanjesHabilitados = datos.CanjesHabilitados;
            row.Version = Guid.NewGuid();
            await db.SaveChangesAsync(ct);
            return new(row.SellosRequeridos, row.PaquetePremioId, paquete?.Nombre, row.PremiosHabilitados, row.CanjesHabilitados, row.Version, row.TextoPremio);
        }

        try { return db.Database.IsRelational() ? await tx.EjecutarAsync(Guardar, ct) : await Guardar(); }
        catch (DbUpdateConcurrencyException) { throw new OperacionException(409, "La configuración cambió. Recarga antes de guardar."); }
    }
}
