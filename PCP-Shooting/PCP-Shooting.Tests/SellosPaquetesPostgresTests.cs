using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Persistence.Services;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class SellosPaquetesPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task PagoYAcreditacionSonAtomicosYElHistorialEsPrivadoEInmutable()
    {
        await using var db = fixture.CrearContext();
        Assert.Matches("^pcp_test_[a-f0-9]{32}$", await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
        await db.Database.OpenConnectionAsync();
        async Task Sql(string sql) { await using var c = db.Database.GetDbConnection().CreateCommand(); c.CommandText = sql; await c.ExecuteNonQueryAsync(); }
        await Sql("ALTER TABLE \"ConsumosSellosPremios\" DROP CONSTRAINT \"FK_ConsumosSellosPremios_LotesSellosPaquetes_LoteId\";");
        await Sql("DROP TABLE \"LotesSellosPaquetes\", \"AcreditacionesSellosPaquetes\"; ALTER TABLE \"PagosReserva\" DROP COLUMN \"EsPrueba\", DROP COLUMN \"AcreditaSellosPaquetes\";");
        var migration = new LibroSellosPaquetes();
        foreach (var c in db.GetService<IMigrationsSqlGenerator>().Generate(migration.UpOperations, db.Model)) await Sql(c.CommandText);
        await Sql("ALTER TABLE \"ConsumosSellosPremios\" ADD CONSTRAINT \"FK_ConsumosSellosPremios_LotesSellosPaquetes_LoteId\" FOREIGN KEY (\"LoteId\") REFERENCES \"LotesSellosPaquetes\" (\"Id\") ON DELETE RESTRICT;");
        var ahora = DateTime.UtcNow;
        var usuario = new PerfilUsuario { Id = Guid.NewGuid(), Nombre = "Titular" };
        var persona = new ClientePersona { Id = Guid.NewGuid(), Usuario = usuario, NumeroCliente = "824716953", Nacimiento = new(2000,1,1), CreadoEnUtc = ahora };
        var linea = await db.LineasTiro.FirstAsync();
        var reserva = new ReservaWeb { Id = Guid.NewGuid(), Usuario = usuario, CreadoPor = usuario, CodigoPaquete = "PG", NombrePaquete = "Actividad", IncluyeMarkdown = "Actividad",
            SolicitudHash = new string('A',64), ZonaHoraria = "America/Cancun", PrecioPorPersona = 100, Total = 300, CreadoEnUtc = ahora,
            VencePagoEnUtc = ahora.AddMinutes(10), Fecha = DateOnly.FromDateTime(ahora.AddHours(1)), Hora = new(13,0), InicioUtc = ahora.AddHours(1),
            FinActividadUtc = ahora.AddHours(1).AddMinutes(10), FinOcupacionUtc = ahora.AddHours(1).AddMinutes(15) };
        reserva.Participantes.Add(new ParticipanteReserva { Id = Guid.NewGuid(), LineaId = linea.Id, Nombre = "Titular", Nacimiento = new(2000,1,1),
            ClientePersonaId = persona.Id, NumeroCliente = persona.NumeroCliente, CantidadPaquetes = 3 });
        db.Set<ClientePersona>().Add(persona); db.ReservasWeb.Add(reserva); await db.SaveChangesAsync();
        var pagoId = Guid.NewGuid();
        db.PagosReserva.Add(new PagoReserva { Id = pagoId, ReservaId = reserva.Id, Importe = 300, EsPrueba = false, AcreditaSellosPaquetes = true, CreadoEnUtc = ahora });
        await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        Assert.False((await db.PagosReserva.AsNoTracking().SingleAsync()).EsPrueba);
        var tx = new TransaccionesPersistence(db);
        var service = new SellosPaquetesService(db, tx, Options.Create(new SellosPaquetesOptions { ModoPaquetes = true, Habilitado = true, InicioUtc = ahora.AddMinutes(-1) }), TimeProvider.System);
        async Task<bool> Confirmar() {
            var pago = await db.PagosReserva.SingleAsync(p => p.Id == pagoId);
            pago.Estado = EstadoPago.Confirmado; pago.ConfirmadoEnUtc = ahora;
            (await db.ReservasWeb.SingleAsync(r => r.Id == reserva.Id)).PagoConfirmadoEnUtc = ahora;
            await service.AcreditarPagoAsync(pago, default); return true;
        }
        await Sql("CREATE FUNCTION fallar_sellos() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Fallo de prueba'; END $$; CREATE TRIGGER fallar_sellos BEFORE INSERT ON \"LotesSellosPaquetes\" FOR EACH ROW EXECUTE FUNCTION fallar_sellos();");
        await Assert.ThrowsAsync<DbUpdateException>(() => tx.EjecutarAsync(Confirmar, default));
        db.ChangeTracker.Clear(); Assert.NotEqual(EstadoPago.Confirmado, (await db.PagosReserva.SingleAsync()).Estado);
        Assert.Null((await db.ReservasWeb.SingleAsync()).PagoConfirmadoEnUtc);
        Assert.Empty(await db.Set<AcreditacionSellosPaquete>().ToListAsync());
        await Sql("DROP TRIGGER fallar_sellos ON \"LotesSellosPaquetes\"; DROP FUNCTION fallar_sellos();");
        await tx.EjecutarAsync(Confirmar, default); await tx.EjecutarAsync(Confirmar, default);
        db.ChangeTracker.Clear(); Assert.Single(await db.Set<AcreditacionSellosPaquete>().ToListAsync());
        Assert.Equal(3, (await db.Set<LoteSellosPaquete>().SingleAsync()).Cantidad);
        (await db.Set<LoteSellosPaquete>().SingleAsync()).VenceEnUtc = ahora.AddYears(1);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()); db.ChangeTracker.Clear();
        Assert.Equal(2, await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname=current_schema() AND c.relname IN ('AcreditacionesSellosPaquetes','LotesSellosPaquetes') AND c.relrowsecurity
            """).SingleAsync());
        var saldo = await service.PropioAsync(usuario.Id, new FiltroPagina(), default);
        Assert.Equal(3, saldo.Vigentes);
    }
}
