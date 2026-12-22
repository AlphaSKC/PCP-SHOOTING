using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using B051CorreoClipSandbox = PCP_Shooting.Persistence.Migrations.B051CorreoClipSandbox;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class CorreoReservaPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionConservaElOrigenYProtegeAvisosPendientes()
    {
        await using var db = fixture.CrearContext();
        await db.Database.OpenConnectionAsync();
        Assert.Matches("^pcp_test_[a-f0-9]{32}$", await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
        var cambio = new B051CorreoClipSandbox();
        var sql = db.GetService<IMigrationsSqlGenerator>();
        // Copia temporal sin claves externas para simular una fila de la versión anterior.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TEMP TABLE "CorreosReservasPagadas" AS SELECT * FROM "CorreosReservasPagadas" WITH NO DATA
            """);
        foreach (var comando in sql.Generate(cambio.DownOperations, db.Model))
            await db.Database.ExecuteSqlRawAsync(comando.CommandText);
        var id = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "CorreosReservasPagadas" ("ReservaId") VALUES ({id})
            """);
        foreach (var comando in sql.Generate(cambio.UpOperations, db.Model))
            await db.Database.ExecuteSqlRawAsync(comando.CommandText);
        var avisos = db.Set<CorreoReservaPagada>();
        Assert.False(await avisos.Select(c => c.EsPrueba).SingleAsync());
        await avisos.ExecuteUpdateAsync(s => s.SetProperty(c => c.EsPrueba, true));
        var error = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync(sql.Generate(cambio.DownOperations, db.Model).First().CommandText));
        Assert.Contains("Sandbox", error.MessageText);
    }
}
