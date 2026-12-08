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

public sealed class BeneficiariosReservaPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionLoteAtomicoYProteccionPosteriorAlPagoConSnapshots()
    {
        await using var db = fixture.CrearContext();
        var esquema = await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync();
        Assert.Matches("^pcp_test_[a-f0-9]{32}$", esquema);
        await db.Database.OpenConnectionAsync();
        async Task Sql(string value) { await using var command = db.Database.GetDbConnection().CreateCommand(); command.CommandText = value; await command.ExecuteNonQueryAsync(); }
        await Sql("DROP TABLE \"OperacionesBeneficiariosReserva\"; ALTER TABLE \"ParticipantesReserva\" DROP COLUMN \"ClientePersonaId\", DROP COLUMN \"NumeroCliente\"; ALTER TABLE \"ReservasWeb\" DROP COLUMN \"VersionBeneficiarios\";");
        foreach (var command in db.GetService<IMigrationsSqlGenerator>().Generate(new BeneficiariosReserva().UpOperations, db.Model)) await Sql(command.CommandText);
        Assert.True(await db.Database.SqlQueryRaw<bool>("SELECT relrowsecurity AS \"Value\" FROM pg_class WHERE oid='\"OperacionesBeneficiariosReserva\"'::regclass").SingleAsync());

        var ahora = DateTime.UtcNow; var usuario = new PerfilUsuario { Id = Guid.NewGuid(), Nombre = "Titular" };
        var linea = await db.LineasTiro.FirstAsync();
        var reserva = new ReservaWeb { Id = Guid.NewGuid(), Usuario = usuario, CreadoPor = usuario, CodigoPaquete = "PG", NombrePaquete = "Actividad",
            IncluyeMarkdown = "Actividad", SolicitudHash = new string('A',64), ZonaHoraria = "America/Cancun", PrecioPorPersona = 100.25m, Total = 100.25m,
            CreadoEnUtc = ahora, VencePagoEnUtc = ahora.AddMinutes(10), Fecha = DateOnly.FromDateTime(ahora.AddHours(1)), Hora = new(13,0),
            InicioUtc = ahora.AddHours(1), FinActividadUtc = ahora.AddHours(1).AddMinutes(10), FinOcupacionUtc = ahora.AddHours(1).AddMinutes(15) };
        reserva.Participantes.Add(new ParticipanteReserva { Id = Guid.NewGuid(), LineaId = linea.Id, Nombre = "Titular", Nacimiento = new(2000,1,1) });
        var persona = new ClientePersona { Id = Guid.NewGuid(), Usuario = usuario, NumeroCliente = "824716953", Nacimiento = new(2000,1,1), CreadoEnUtc = ahora };
        db.ReservasWeb.Add(reserva); db.Set<ClientePersona>().Add(persona); await db.SaveChangesAsync();
        var servicio = new BeneficiariosReservaService(db, new TransaccionesPersistence(db), TimeProvider.System);
        var datos = new AsignarBeneficiariosReserva { IdOperacion = Guid.NewGuid(), Version = reserva.VersionBeneficiarios,
            Asignaciones = new() { new() { LineaId = linea.Id, NumeroCliente = persona.NumeroCliente } } };
        // Forzar un fallo al guardar el recibo: no debe sobrevivir una asignación parcial.
        await Sql("CREATE FUNCTION fallar_recibo_beneficiario() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Fallo de prueba'; END $$; CREATE TRIGGER fallar_recibo BEFORE INSERT ON \"OperacionesBeneficiariosReserva\" FOR EACH ROW EXECUTE FUNCTION fallar_recibo_beneficiario();");
        await Assert.ThrowsAsync<DbUpdateException>(() => servicio.AsignarAsync(usuario.Id, reserva.Id, false, datos, default));
        db.ChangeTracker.Clear();
        Assert.Null((await db.ParticipantesReserva.SingleAsync(p => p.ReservaId == reserva.Id)).ClientePersonaId);
        Assert.Empty(await db.Set<OperacionBeneficiariosReserva>().ToListAsync());
        await Sql("DROP TRIGGER fallar_recibo ON \"OperacionesBeneficiariosReserva\"; DROP FUNCTION fallar_recibo_beneficiario();");
        var r = await servicio.AsignarAsync(usuario.Id, reserva.Id, false, datos, default);
        Assert.True(r.Completos); Assert.Equal(r.Version, (await servicio.AsignarAsync(usuario.Id, reserva.Id, false, datos, default)).Version);
        db.PagosReserva.Add(new PagoReserva { Id = Guid.NewGuid(), ReservaId = reserva.Id, Importe = 100.25m, CreadoEnUtc = ahora }); await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var participante = await db.ParticipantesReserva.SingleAsync(p => p.ReservaId == reserva.Id); participante.NumeroCliente = "999999999";
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()); db.ChangeTracker.Clear();
        Assert.Equal("824716953", (await servicio.ConsultarAsync(usuario.Id, reserva.Id, false, default)).Asignaciones.Single().NumeroCliente);
        Assert.Empty(await db.MovimientosInventario.ToListAsync());
    }
}
