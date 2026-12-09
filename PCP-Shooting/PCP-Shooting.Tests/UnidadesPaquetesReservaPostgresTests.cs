using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Persistence.Services;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class UnidadesPaquetesReservaPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionUnidadesImportesYConsumosAtomicosConProteccionDePago()
    {
        await using var db = fixture.CrearContext();
        Assert.Matches("^pcp_test_[a-f0-9]{32}$", await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
        await db.Database.OpenConnectionAsync();
        async Task Sql(string value) { await using var c = db.Database.GetDbConnection().CreateCommand(); c.CommandText = value; await c.ExecuteNonQueryAsync(); }
        await Sql("ALTER TABLE \"ParticipantesReserva\" DROP COLUMN \"CantidadPaquetes\";");
        var migration = new UnidadesPaquetesReserva();
        async Task Aplicar(IEnumerable<Microsoft.EntityFrameworkCore.Migrations.Operations.MigrationOperation> operaciones) {
            foreach (var c in db.GetService<IMigrationsSqlGenerator>().Generate(operaciones.ToArray(), db.Model)) await Sql(c.CommandText);
        }
        await Aplicar(migration.UpOperations);
        var ahora = DateTime.UtcNow; var usuario = new PerfilUsuario { Id = Guid.NewGuid(), Nombre = "Titular" };
        var persona = new ClientePersona { Id = Guid.NewGuid(), Usuario = usuario, NumeroCliente = "824716953", Nacimiento = new(2000,1,1), CreadoEnUtc = ahora };
        var producto = new Producto { Id = Guid.NewGuid(), Sku = "UNIDADES-CONSUMO", Nombre = "Consumible", Categoria = CategoriaProducto.Consumible };
        var linea = await db.LineasTiro.FirstAsync();
        var reserva = new ReservaWeb { Id = Guid.NewGuid(), Usuario = usuario, CreadoPor = usuario, CodigoPaquete = "PG", NombrePaquete = "Actividad", IncluyeMarkdown = "Actividad",
            SolicitudHash = new string('A',64), ZonaHoraria = "America/Cancun", PrecioPorPersona = 100.25m, Total = 100.25m, CreadoEnUtc = ahora,
            VencePagoEnUtc = ahora.AddMinutes(10), Fecha = DateOnly.FromDateTime(ahora.AddHours(1)), Hora = new(13,0), InicioUtc = ahora.AddHours(1),
            FinActividadUtc = ahora.AddHours(1).AddMinutes(10), FinOcupacionUtc = ahora.AddHours(1).AddMinutes(15) };
        reserva.Participantes.Add(new ParticipanteReserva { Id = Guid.NewGuid(), LineaId = linea.Id, Nombre = "Titular", Nacimiento = new(2000,1,1) });
        reserva.Consumibles.Add(new ConsumoReserva { Id = Guid.NewGuid(), ProductoId = producto.Id, Sku = producto.Sku, Nombre = producto.Nombre, CantidadPorPersona = 5, CantidadTotal = 5 });
        db.Productos.Add(producto); db.Set<ClientePersona>().Add(persona); db.ReservasWeb.Add(reserva); await db.SaveChangesAsync();
        await Aplicar(migration.DownOperations); await Aplicar(migration.UpOperations); db.ChangeTracker.Clear();
        Assert.Equal(1, (await db.ParticipantesReserva.SingleAsync(p => p.ReservaId == reserva.Id)).CantidadPaquetes);
        var servicio = new BeneficiariosReservaService(db, new TransaccionesPersistence(db), TimeProvider.System);
        var datos = new AsignarBeneficiariosReserva { IdOperacion = Guid.NewGuid(), Version = reserva.VersionBeneficiarios,
            Asignaciones = new() { new() { LineaId = linea.Id, NumeroCliente = persona.NumeroCliente, CantidadPaquetes = 3 } } };
        await Sql("CREATE FUNCTION fallar_unidades() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Fallo de prueba'; END $$; CREATE TRIGGER fallar_unidades BEFORE INSERT ON \"OperacionesBeneficiariosReserva\" FOR EACH ROW EXECUTE FUNCTION fallar_unidades();");
        await Assert.ThrowsAsync<DbUpdateException>(() => servicio.AsignarAsync(usuario.Id, reserva.Id, false, datos, default));
        db.ChangeTracker.Clear(); Assert.Equal(100.25m, (await db.ReservasWeb.SingleAsync(r => r.Id == reserva.Id)).Total);
        Assert.Equal(1, (await db.ParticipantesReserva.SingleAsync()).CantidadPaquetes); Assert.Equal(5, (await db.ConsumosReserva.SingleAsync()).CantidadTotal);
        await Sql("DROP TRIGGER fallar_unidades ON \"OperacionesBeneficiariosReserva\"; DROP FUNCTION fallar_unidades();");
        await servicio.AsignarAsync(usuario.Id, reserva.Id, false, datos, default);
        await servicio.AsignarAsync(usuario.Id, reserva.Id, false, datos, default);
        db.ChangeTracker.Clear(); Assert.Equal(300.75m, (await db.ReservasWeb.SingleAsync(r => r.Id == reserva.Id)).Total);
        Assert.Equal(3, (await db.ParticipantesReserva.SingleAsync()).CantidadPaquetes); Assert.Equal(15, (await db.ConsumosReserva.SingleAsync()).CantidadTotal);
        db.PagosReserva.Add(new PagoReserva { Id = Guid.NewGuid(), ReservaId = reserva.Id, Importe = 300.75m, CreadoEnUtc = ahora }); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        (await db.ParticipantesReserva.SingleAsync()).CantidadPaquetes = 1;
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()); db.ChangeTracker.Clear();
        (await db.ReservasWeb.SingleAsync(r => r.Id == reserva.Id)).Total = 100.25m;
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()); db.ChangeTracker.Clear();
        (await db.ConsumosReserva.SingleAsync()).CantidadTotal = 5;
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()); db.ChangeTracker.Clear();
        Assert.Empty(await db.MovimientosInventario.ToListAsync());
        // No se permite perder cantidades históricas mediante una reversión de esquema.
        var rechazo = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => Aplicar(migration.DownOperations));
        Assert.Contains("No se puede retirar unidades", rechazo.Message);
    }
}
