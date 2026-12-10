using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Persistence.Services;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class FechaAltaProductosPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionRecuperaAltaRealConservaDesconocidosYProtegeFecha()
    {
        await using var db = fixture.CrearContext();
        Assert.Matches("^pcp_test_[a-f0-9]{32}$", await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
        var conocido = new Producto { Id = Guid.NewGuid(), Sku = "F33-ANTERIOR", Nombre = "Anterior" };
        var desconocido = new Producto { Id = Guid.NewGuid(), Sku = "F33-SIN-FECHA", Nombre = "Sin fecha" };
        db.Productos.AddRange(conocido, desconocido); await db.SaveChangesAsync();
        var fecha = DateTimeOffset.Parse("2026-11-01T12:34:56Z").UtcDateTime;
        (await db.EventosAuditoria.SingleAsync(e => e.EntidadId == conocido.Id && e.Accion == "Added")).FechaUtc = fecha;
        db.EventosAuditoria.Add(new EventoAuditoria { Id = Guid.NewGuid(), Entidad = "Producto", EntidadId = conocido.Id, Accion = "Added", Campos = "Nombre", FechaUtc = fecha.AddDays(1) });
        db.EventosAuditoria.RemoveRange(await db.EventosAuditoria.Where(e => e.EntidadId == desconocido.Id).ToListAsync());
        await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        await db.Database.OpenConnectionAsync();
        async Task Sql(string sql) { await using var c = db.Database.GetDbConnection().CreateCommand(); c.CommandText = sql; await c.ExecuteNonQueryAsync(); }
        await Sql("ALTER TABLE \"Productos\" DROP COLUMN \"CreadoEnUtc\";");
        // Simular las restricciones diferidas del catálogo que existen en Supabase.
        await Sql("CREATE FUNCTION validar_producto_diferido() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RETURN NULL; END $$; CREATE CONSTRAINT TRIGGER producto_diferido AFTER UPDATE ON \"Productos\" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION validar_producto_diferido();");
        await using (var transaccion = await db.Database.BeginTransactionAsync()) {
            foreach (var c in db.GetService<IMigrationsSqlGenerator>().Generate(new FechaAltaProductos().UpOperations, db.Model)) {
                await using var comando = db.Database.GetDbConnection().CreateCommand(); comando.Transaction = transaccion.GetDbTransaction(); comando.CommandText = c.CommandText; await comando.ExecuteNonQueryAsync();
            }
            await transaccion.CommitAsync();
        }
        Assert.Equal(fecha, (await db.Productos.SingleAsync(p => p.Id == conocido.Id)).CreadoEnUtc);
        Assert.Null((await db.Productos.SingleAsync(p => p.Id == desconocido.Id)).CreadoEnUtc);
        var nuevo = new Producto { Id = Guid.NewGuid(), Sku = "F33-NUEVO", Nombre = "Nuevo" };
        db.Productos.Add(nuevo); var antes = DateTime.UtcNow; db.SaveChanges();
        Assert.InRange(nuevo.CreadoEnUtc!.Value, antes, DateTime.UtcNow);
        var catalogo = await new ProductosPersistence(db).ListarCatalogoAsync(new FiltroProductos(), default);
        Assert.Equal(fecha, catalogo.Elementos.Single(p => p.Id == conocido.Id).CreadoEnUtc);
        Assert.Null(catalogo.Elementos.Single(p => p.Id == desconocido.Id).CreadoEnUtc);
        var anterior = await db.Productos.SingleAsync(p => p.Id == conocido.Id); anterior.Nombre = "Editado";
        await db.SaveChangesAsync(); Assert.Equal(fecha, anterior.CreadoEnUtc);
        anterior.CreadoEnUtc = fecha.AddDays(1);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()); db.ChangeTracker.Clear();
        Assert.Equal(fecha, (await db.Productos.SingleAsync(p => p.Id == conocido.Id)).CreadoEnUtc);
    }
}
