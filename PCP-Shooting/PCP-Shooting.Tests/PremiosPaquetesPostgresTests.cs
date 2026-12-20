using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Persistence.Services;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class PremiosPaquetesPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task PremiosYReservaDeCanjeSonAtomicosPrivadosYConOrigenVerificable()
    {
        await using var db = fixture.CrearContext();
        Assert.Matches("^pcp_test_[a-f0-9]{32}$", await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
        await db.Database.OpenConnectionAsync();
        async Task Sql(string sql) { await using var c = db.Database.GetDbConnection().CreateCommand(); c.CommandText = sql; await c.ExecuteNonQueryAsync(); }
        await Sql("DROP TABLE \"CanjesPremiosPaquetes\", \"ConsumosSellosPremios\", \"PremiosPaquetes\"; ALTER TABLE \"ReservasWeb\" DROP CONSTRAINT \"CK_ReservaWeb_Precios\", DROP COLUMN \"EsCanjePremio\";");
        await Sql("ALTER TABLE \"ReservasWeb\" ADD CONSTRAINT \"CK_ReservaWeb_Precios\" CHECK (\"PrecioPorPersona\">0 AND \"Total\">0);");
        foreach (var c in db.GetService<IMigrationsSqlGenerator>().Generate(new PremiosYCanjesPaquetes().UpOperations, db.Model)) await Sql(c.CommandText);
        foreach (var sql in new LibroSellosPaquetes().UpOperations.OfType<SqlOperation>()) await Sql(sql.Sql);
        var f37 = new F37PaquetesSoloPremio();
        foreach (var operaciones in new[] { f37.DownOperations, f37.UpOperations })
            foreach (var comando in db.GetService<IMigrationsSqlGenerator>().Generate(operaciones, db.Model))
                await Sql(comando.CommandText);
        var reloj = new RelojDisponibilidad(DateTimeOffset.Parse("2026-12-10T15:00:00Z")); var ahora = reloj.GetUtcNow().UtcDateTime;
        var usuario = new PerfilUsuario { Id = Guid.NewGuid(), Nombre = "Titular" };
        var admin = new PerfilUsuario { Id = Guid.NewGuid(), Nombre = "Administrador", Rol = RolUsuario.Administrador };
        var persona = new ClientePersona { Id = Guid.NewGuid(), Usuario = usuario, NumeroCliente = "824716953", Nacimiento = new(2000,1,1), CreadoEnUtc = ahora };
        var producto = new Producto { Id = Guid.NewGuid(), Sku = "PG-PREMIO", Nombre = "Consumible", Categoria = CategoriaProducto.Consumible };
        var paquete = new Paquete { Id = Guid.NewGuid(), Codigo = "B30", Nombre = "Básico 30", IncluyeMarkdown = "Incluye", Activo = true, PrecioPorPersona = 100 };
        paquete.Consumibles.Add(new ConsumiblePaquete { Id = Guid.NewGuid(), Producto = producto, CantidadPorPersona = 1 });
        var linea = await db.LineasTiro.FirstAsync();
        var original = new ReservaWeb { Id = Guid.NewGuid(), Usuario = usuario, CreadoPor = usuario, PaqueteId = paquete.Id,
            CodigoPaquete = "PG", NombrePaquete = "Pagado", IncluyeMarkdown = "Incluye", SolicitudHash = new string('A',64), ZonaHoraria = "America/Cancun",
            PrecioPorPersona = 100, Total = 1000, CreadoEnUtc = ahora, VencePagoEnUtc = ahora.AddMinutes(10), Fecha = new(2026,12,11), Hora = new(10,0),
            InicioUtc = ahora.AddDays(1), FinActividadUtc = ahora.AddDays(1).AddMinutes(10), FinOcupacionUtc = ahora.AddDays(1).AddMinutes(15) };
        original.Participantes.Add(new ParticipanteReserva { Id = Guid.NewGuid(), LineaId = linea.Id, Nombre = usuario.Nombre, Nacimiento = new(2000,1,1),
            ClientePersonaId = persona.Id, NumeroCliente = persona.NumeroCliente, CantidadPaquetes = 10 });
        var pago = new PagoReserva { Id = Guid.NewGuid(), Reserva = original, Importe = 1000, EsPrueba = false, AcreditaSellosPaquetes = true, CreadoEnUtc = ahora };
        db.Set<ClientePersona>().Add(persona); db.PerfilesUsuario.Add(admin); db.Paquetes.Add(paquete); db.PagosReserva.Add(pago); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        var tx = new TransaccionesPersistence(db); var operacion = new OperacionService(db, reloj);
        var reservas = new ReservasWebService(db, tx, reloj, new DisponibilidadService(db, operacion, new PaquetesService(db,reloj,tx), reloj), operacion, new SupabaseUsuariosPersistence(db));
        var options = Options.Create(new SellosPaquetesOptions { ModoPaquetes = true, Habilitado = true, InicioUtc = ahora.AddDays(-1), PremiosHabilitados = true, CanjesHabilitados = true, PaquetePremioId = paquete.Id });
        var premios = new PremiosPaquetesService(db, tx, options, reloj, reservas);
        var sellos = new SellosPaquetesService(db, tx, options, reloj, premios);
        async Task<bool> Confirmar() {
            var p = await db.PagosReserva.SingleAsync(); p.Estado = EstadoPago.Confirmado; p.ConfirmadoEnUtc = ahora;
            (await db.ReservasWeb.SingleAsync()).PagoConfirmadoEnUtc = ahora; await sellos.AcreditarPagoAsync(p, default); return true;
        }
        await Sql("CREATE FUNCTION fallo_premio() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Fallo de prueba'; END $$; CREATE TRIGGER fallo_premio BEFORE INSERT ON \"ConsumosSellosPremios\" FOR EACH ROW EXECUTE FUNCTION fallo_premio();");
        await Assert.ThrowsAsync<DbUpdateException>(() => tx.EjecutarAsync(Confirmar, default)); db.ChangeTracker.Clear();
        Assert.NotEqual(EstadoPago.Confirmado, (await db.PagosReserva.SingleAsync()).Estado); Assert.Empty(await db.Set<LoteSellosPaquete>().ToListAsync());
        await Sql("DROP TRIGGER fallo_premio ON \"ConsumosSellosPremios\";");
        await tx.EjecutarAsync(Confirmar, default); db.ChangeTracker.Clear();
        var premio = await db.Set<PremioPaquete>().SingleAsync(); Assert.Equal(10, (await db.Set<LoteSellosPaquete>().SingleAsync()).Consumidos);
        await db.Paquetes.Where(p => p.Id == paquete.Id).ExecuteUpdateAsync(s => s
            .SetProperty(p => p.SoloPremio, true).SetProperty(p => p.PrecioPorPersona, 0m));
        var datos = new CanjearPremioPaquete { IdOperacion = Guid.NewGuid(), Version = premio.Version, LineaId = linea.Id, Fecha = new(2026,12,11), Hora = new(11,0), Nacimiento = new(2000,1,1) };
        await Sql("CREATE TRIGGER fallo_canje BEFORE INSERT ON \"CanjesPremiosPaquetes\" FOR EACH ROW EXECUTE FUNCTION fallo_premio();");
        await Assert.ThrowsAsync<DbUpdateException>(() => premios.CanjearAsync(usuario.Id, premio.Id, false, datos, default)); db.ChangeTracker.Clear();
        Assert.Single(await db.ReservasWeb.ToListAsync()); Assert.Empty(await db.Set<CanjePremioPaquete>().ToListAsync());
        await Sql("DROP TRIGGER fallo_canje ON \"CanjesPremiosPaquetes\"; DROP FUNCTION fallo_premio();");
        var canje = await premios.CanjearAsync(usuario.Id, premio.Id, false, datos, default);
        Assert.Equal(0m, (await db.ReservasWeb.SingleAsync(r => r.EsCanjePremio)).PrecioPorPersona);
        Assert.Equal(canje.Reserva.Id, (await premios.CanjearAsync(usuario.Id, premio.Id, false, datos, default)).Reserva.Id);
        Assert.Equal(0, canje.Reserva.Total); Assert.True(canje.Reserva.EsCanjePremio); Assert.Equal(2, await db.ReservasWeb.CountAsync());
        Assert.Single(await db.PagosReserva.ToListAsync()); Assert.Single(await db.Set<PremioPaquete>().ToListAsync());
        db.ChangeTracker.Clear();
        (await db.ParticipantesReserva.SingleAsync(p => p.ReservaId == canje.Reserva.Id)).Nombre = "Otro beneficiario";
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync()); db.ChangeTracker.Clear();
        // Reproducir la actualización sobre un premio histórico ya canjeado.
        var generador = db.GetService<IMigrationsSqlGenerator>();
        var cambioF35 = new ImagenEventosYConfiguracionPremios().UpOperations
            .Where(op => op is AddCheckConstraintOperation or DropCheckConstraintOperation)
            .Where(op => ((ITableMigrationOperation)op).Table == "PremiosPaquetes").ToArray();
        foreach (var comando in generador.Generate(cambioF35, db.Model)) await Sql(comando.CommandText);
        var correccion = new ConsumosPremioConfigurables();
        foreach (var comando in generador.Generate(correccion.UpOperations, db.Model)) await Sql(comando.CommandText);

        var configuracion = new ConfiguracionPremiosService(db, options, tx);
        var version = Guid.Empty;
        foreach (var umbral in new[] { 5, 15 })
        {
            var nueva = await configuracion.ActualizarAsync(new(umbral, paquete.Id, true, true, version), default);
            version = nueva.Version;
            var reserva = new ReservaWeb
            {
                Id = Guid.NewGuid(), UsuarioId = usuario.Id, CreadoPorId = usuario.Id, PaqueteId = paquete.Id,
                CodigoPaquete = original.CodigoPaquete, NombrePaquete = original.NombrePaquete, IncluyeMarkdown = "Incluye",
                SolicitudHash = new string('B', 64), ZonaHoraria = original.ZonaHoraria, PrecioPorPersona = 100,
                Total = 100 * umbral, CreadoEnUtc = ahora, VencePagoEnUtc = ahora.AddMinutes(10),
                Fecha = original.Fecha.AddDays(umbral), Hora = original.Hora, InicioUtc = original.InicioUtc.AddDays(umbral),
                FinActividadUtc = original.FinActividadUtc.AddDays(umbral), FinOcupacionUtc = original.FinOcupacionUtc.AddDays(umbral)
            };
            reserva.Participantes.Add(new ParticipanteReserva
            {
                Id = Guid.NewGuid(), LineaId = linea.Id, Nombre = usuario.Nombre, Nacimiento = new(2000,1,1),
                ClientePersonaId = persona.Id, NumeroCliente = persona.NumeroCliente, CantidadPaquetes = umbral
            });
            var nuevoPago = new PagoReserva { Id = Guid.NewGuid(), Reserva = reserva, Importe = reserva.Total,
                EsPrueba = false, AcreditaSellosPaquetes = true, CreadoEnUtc = ahora };
            db.Add(nuevoPago);
            await db.SaveChangesAsync();
            await tx.EjecutarAsync(async () =>
            {
                nuevoPago.Estado = EstadoPago.Confirmado;
                nuevoPago.ConfirmadoEnUtc = reserva.PagoConfirmadoEnUtc = ahora;
                await sellos.AcreditarPagoAsync(nuevoPago, default);
                return true;
            }, default);
            db.ChangeTracker.Clear();
            Assert.True(await db.Set<ConsumoSellosPremio>().AnyAsync(c => c.Cantidad == umbral && c.Premio.SellosRequeridos == umbral));
        }
        Assert.Equal(new[] { 5, 10, 15 }, await db.Set<PremioPaquete>().OrderBy(p => p.SellosRequeridos).Select(p => p.SellosRequeridos).ToArrayAsync());
        Assert.True(await db.Set<CanjePremioPaquete>().AnyAsync(c => c.PremioId == premio.Id && c.ReservaId == canje.Reserva.Id));
        await Assert.ThrowsAsync<Npgsql.PostgresException>(() => Sql(generador.Generate(correccion.DownOperations, db.Model).First().CommandText));
        var retirar = new PremiosYCanjesPaquetes();
        var guardia = db.GetService<IMigrationsSqlGenerator>().Generate(retirar.DownOperations, db.Model).First().CommandText;
        await Assert.ThrowsAsync<Npgsql.PostgresException>(() => Sql(guardia));
        Assert.Equal(3, await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname=current_schema()
            AND c.relname IN ('PremiosPaquetes','ConsumosSellosPremios','CanjesPremiosPaquetes') AND c.relrowsecurity
            AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
            """).SingleAsync());
    }
}
