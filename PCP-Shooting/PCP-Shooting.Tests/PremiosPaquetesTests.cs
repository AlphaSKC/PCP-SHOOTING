using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class PremiosPaquetesTests
{
    [Fact]
    public async Task ConfiguracionPremiosCambiaUmbralSinModificarPremiosAnteriores()
    {
        var paquete = Guid.NewGuid(); using var app = App(paquete);
        var (persona, pago, _) = Preparar(app, paquete, 16);
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente");
        const string ruta = "/api/administracion/fidelidad/configuracion";
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync(ruta)).StatusCode);
        var inicial = await admin.GetFromJsonAsync<ConfiguracionPremiosConsulta>(ruta);
        Assert.Equal(10, inicial!.SellosRequeridos);
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        var nuevoPaquete = Guid.NewGuid();
        app.Leer(db => { db.Paquetes.Add(new Paquete { Id = nuevoPaquete, Codigo = "NUEVO", Nombre = "Nuevo premio", IncluyeMarkdown = "Paquete", Activo = true }); return db.SaveChanges(); });
        var datos = new ActualizarConfiguracionPremios(3, nuevoPaquete, true, false, inicial.Version);
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PutAsJsonAsync(ruta, datos)).StatusCode);
        var actualizado = await admin.PutAsJsonAsync(ruta, datos);
        Assert.True(actualizado.IsSuccessStatusCode, await actualizado.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(ruta, datos)).StatusCode);
        var tarjeta = await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/yo");
        Assert.Equal(3, tarjeta.GetProperty("sellosRequeridos").GetInt32());
        Assert.Equal(nuevoPaquete, tarjeta.GetProperty("paquetePremioId").GetGuid());
        Assert.Equal("Nuevo premio", tarjeta.GetProperty("nombrePaquetePremio").GetString());
        Assert.False(tarjeta.GetProperty("canjesHabilitados").GetBoolean());
        Assert.Equal(6, tarjeta.GetProperty("vigentes").GetInt64());
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/clientes/{persona}/premios/generacion", null)).EnsureSuccessStatusCode();
        var premios = app.Leer(db => db.Set<PremioPaquete>().ToArray());
        Assert.Single(premios, p => p.PaqueteId == paquete && p.SellosRequeridos == 10);
        Assert.Equal(2, premios.Count(p => p.PaqueteId == nuevoPaquete && p.SellosRequeridos == 3));
        Assert.Equal(16, app.Leer(db => db.Set<LoteSellosPaquete>().Single().Consumidos));
    }
    [Fact]
    public async Task GeneracionConsumePrimeroSellosAntiguosYElPremioNoDesapareceAlVencerSuOrigen()
    {
        var paquete = Guid.NewGuid(); using var app = App(paquete); var (persona, pago, _) = Preparar(app, paquete, 7);
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente");
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        var (_, segundoPago, _) = Preparar(app, paquete, 4);
        app.Leer(db => { var p = db.PagosReserva.Single(p => p.Id == segundoPago); p.ConfirmadoEnUtc = p.ConfirmadoEnUtc!.Value.AddMinutes(30);
            db.ReservasWeb.Single(r => r.Id == p.ReservaId).PagoConfirmadoEnUtc = p.ConfirmadoEnUtc; return db.SaveChanges(); });
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{segundoPago}/conciliacion", null)).EnsureSuccessStatusCode();
        var lotes = app.Leer(db => db.Set<LoteSellosPaquete>().OrderBy(l => l.ObtenidoEnUtc).ToArray());
        Assert.Equal(7, lotes[0].Consumidos); Assert.Equal(3, lotes[1].Consumidos);
        ((RelojDisponibilidad)app.Services.GetRequiredService<TimeProvider>()).Ahora = DateTimeOffset.Parse("2027-07-10T15:00:00Z");
        Assert.Equal(1, (await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/premios/yo")).GetProperty("total").GetInt32());
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/clientes/{persona}/premios/generacion", null)).EnsureSuccessStatusCode();
        Assert.Equal(1, app.Leer(db => db.Set<PremioPaquete>().Count()));
    }

    [Fact]
    public async Task RecepcionPuedeCanjearTurnoProximoAunqueNoCumplaAnticipacionWeb()
    {
        var paquete = Guid.NewGuid(); using var app = App(paquete); var (_, pago, linea) = Preparar(app, paquete, 10);
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente"); using var recepcion = app.Cliente("recepcion");
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        ((RelojDisponibilidad)app.Services.GetRequiredService<TimeProvider>()).Ahora = DateTimeOffset.Parse("2026-12-10T16:55:00Z");
        app.Leer(db => { db.ConfiguracionOperativa.Single().AnticipacionMinimaMinutos = 120; return db.SaveChanges(); });
        var premio = app.Leer(db => db.Set<PremioPaquete>().Single());
        var datos = new { idOperacion = Guid.NewGuid(), version = premio.Version, lineaId = linea, fecha = "2026-12-10", hora = "12:00:00", nacimiento = "2000-01-01" };
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync($"/api/fidelidad/paquetes/premios/{premio.Id}/canje", datos)).StatusCode);
        (await recepcion.PostAsJsonAsync($"/api/administracion/fidelidad/paquetes/premios/{premio.Id}/canje", datos)).EnsureSuccessStatusCode();
        Assert.Equal(PerfilesFactory.RecepcionId, app.Leer(db => db.ReservasWeb.Single(r => r.EsCanjePremio).CreadoPorId));
    }

    [Fact]
    public async Task TutorCanjeaPremioPersonalDelMenorSinTransferirloAlAdulto()
    {
        var paquete = Guid.NewGuid(); using var app = App(paquete); var (_, pago, linea) = Preparar(app, paquete, 10); var menor = Guid.NewGuid();
        app.Leer(db => { db.Set<ClientePersona>().Add(new ClientePersona { Id = menor, NumeroCliente = "695184237", NombreMenor = "Hijo", Nacimiento = new(2014,1,1), TutorUsuarioId = PerfilesFactory.ClienteId });
            var p = db.ParticipantesReserva.Single(); p.ClientePersonaId = menor; p.NumeroCliente = "695184237"; p.Nombre = "Hijo"; p.Nacimiento = new(2014,1,1); return db.SaveChanges(); });
        using var admin = app.Cliente("admin"); using var tutor = app.Cliente("cliente");
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/fidelidad/paquetes/premios/menores/{menor}")).StatusCode);
        Assert.Equal(1, (await tutor.GetFromJsonAsync<JsonElement>($"/api/fidelidad/paquetes/premios/menores/{menor}")).GetProperty("total").GetInt32());
        var premio = app.Leer(db => db.Set<PremioPaquete>().Single());
        (await tutor.PostAsJsonAsync($"/api/fidelidad/paquetes/premios/{premio.Id}/canje", new { idOperacion = Guid.NewGuid(), version = premio.Version,
            lineaId = linea, fecha = "2026-12-11", hora = "11:00:00", nacimiento = "2014-01-01", tutorNacimiento = "2000-01-01" })).EnsureSuccessStatusCode();
        var reserva = app.Leer(db => db.ReservasWeb.Single(r => r.EsCanjePremio));
        Assert.Equal(menor, app.Leer(db => db.ParticipantesReserva.Single(p => p.ReservaId == reserva.Id).ClientePersonaId));
    }

    [Fact]
    public async Task SellosVencidosNoGeneranPremiosYConsultarNoLosGenera()
    {
        var paquete = Guid.NewGuid(); using var app = App(paquete); var (persona, pago, _) = Preparar(app, paquete, 10);
        var options = app.Services.GetRequiredService<IOptions<SellosPaquetesOptions>>().Value; options.PremiosHabilitados = false;
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente");
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        Assert.Equal(0, (await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/premios/yo")).GetProperty("total").GetInt32());
        ((RelojDisponibilidad)app.Services.GetRequiredService<TimeProvider>()).Ahora = DateTimeOffset.Parse("2027-07-10T15:00:00Z");
        options.PremiosHabilitados = true;
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/clientes/{persona}/premios/generacion", null)).EnsureSuccessStatusCode();
        Assert.Equal(0, app.Leer(db => db.Set<PremioPaquete>().Count())); Assert.Equal(0, app.Leer(db => db.Set<LoteSellosPaquete>().Single().Consumidos));
    }

    [Fact]
    public async Task CuentaDePersonalTambienPuedeCanjearSuPremioPersonal()
    {
        var paquete = Guid.NewGuid(); using var app = App(paquete); var (_, pago, linea) = Preparar(app, paquete, 10);
        app.Leer(db => { db.PerfilesUsuario.Single(p => p.Id == PerfilesFactory.ClienteId).Rol = PCP_Shooting.Domain.Interfaces.RolUsuario.Administrador; return db.SaveChanges(); });
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente");
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        var premio = app.Leer(db => db.Set<PremioPaquete>().Single());
        (await cliente.PostAsJsonAsync($"/api/fidelidad/paquetes/premios/{premio.Id}/canje", new { idOperacion = Guid.NewGuid(), version = premio.Version,
            lineaId = linea, fecha = "2026-12-11", hora = "11:00:00", nacimiento = "2000-01-01" })).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task PagoGeneraPremiosConDiezSellosYConservaSobrantesSinDuplicar()
    {
        var paquete = Guid.NewGuid(); using var app = App(paquete); var (persona, pago, _) = Preparar(app, paquete, 23);
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente");
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        Assert.Equal(2, app.Leer(db => db.Set<PremioPaquete>().Count()));
        Assert.Equal(20, app.Leer(db => db.Set<LoteSellosPaquete>().Single().Consumidos));
        var premios = await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/premios/yo");
        Assert.Equal(2, premios.GetProperty("total").GetInt32());
        Assert.Equal(persona, premios.GetProperty("elementos")[0].GetProperty("clientePersonaId").GetGuid());
        Assert.Equal(3, (await cliente.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/yo")).GetProperty("vigentes").GetInt64());
    }
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task CanjeReservaGratisConBeneficiarioSinCargoNiSellosYReplayUnico(bool mostrador, bool exclusivo)
    {
        var paquete = Guid.NewGuid(); using var app = App(paquete); var (_, pago, linea) = Preparar(app, paquete, 10);
        using var admin = app.Cliente("admin");
        if (exclusivo)
        {
            const string gestion = "/api/administracion/paquetes";
            var productoId = app.Leer(db => db.Paquetes.Where(p => p.Id == paquete).SelectMany(p => p.Consumibles).Single().ProductoId);
            var datosPaquete = new { consumibles = new[] { new { productoId, cantidadPorPersona = 1 } }, codigo = "SOLO", nombre = "Cortesía", incluyeMarkdown = "Sesión", activo = true, soloPremio = true, precioPorPersona = 0 };
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(gestion, datosPaquete with { precioPorPersona = 10 })).StatusCode);
            var alta = await admin.PostAsJsonAsync(gestion, datosPaquete);
            alta.EnsureSuccessStatusCode();
            var oculto = await alta.Content.ReadFromJsonAsync<PaqueteGestion>();
            Assert.True(oculto!.SoloPremio);
            Assert.False(oculto.VisibleEnCatalogo);
            Assert.Equal(0m, oculto.PrecioPorPersona);
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/paquetes/{oculto.Id}")).StatusCode);
            const string rutaCfg = "/api/administracion/fidelidad/configuracion";
            var cfg = new ActualizarConfiguracionPremios(10, oculto.Id, true, true, Guid.Empty, "  Sesión VIP  ");
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(rutaCfg, cfg with { TextoPremio = new string('x', 121) })).StatusCode);
            (await admin.PutAsJsonAsync(rutaCfg, cfg)).EnsureSuccessStatusCode();
            Assert.Equal("Sesión VIP", (await admin.GetFromJsonAsync<ConfiguracionPremiosConsulta>(rutaCfg))!.TextoPremio);
            using var titular = app.Cliente("cliente");
            var tarjeta = await titular.GetFromJsonAsync<JsonElement>("/api/fidelidad/paquetes/yo");
            Assert.Equal("Sesión VIP", tarjeta.GetProperty("textoPremio").GetString());
            var turno = new { idOperacion = Guid.NewGuid(), paqueteId = oculto.Id, fecha = "2026-12-11", hora = "11:00:00", lineas = new[] { linea } };
            Assert.Equal(HttpStatusCode.NotFound, (await titular.PostAsJsonAsync("/api/apartados", turno)).StatusCode);
            var venta = new { turno.idOperacion, turno.paqueteId, turno.fecha, turno.hora, aceptaReglamento = true, clienteId = PerfilesFactory.ClienteId,
                participantes = new[] { new { lineaId = linea, nombre = "Titular", nacimiento = "2000-01-01" } } };
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/reservas/mostrador", venta)).StatusCode);
            var vigente = await admin.GetFromJsonAsync<ConfiguracionPremiosConsulta>(rutaCfg);
            var limpiar = await admin.PutAsJsonAsync(rutaCfg, cfg with { Version = vigente!.Version, TextoPremio = " " });
            limpiar.EnsureSuccessStatusCode();
            Assert.Null((await limpiar.Content.ReadFromJsonAsync<ConfiguracionPremiosConsulta>())!.TextoPremio);
        }
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        var premio = app.Leer(db => db.Set<PremioPaquete>().Single());
        using var cliente = app.Cliente(mostrador ? "recepcion" : "cliente");
        var datos = new { idOperacion = Guid.NewGuid(), version = premio.Version, lineaId = linea, fecha = "2026-12-11", hora = "11:00:00", nacimiento = "2000-01-01" };
        var ruta = mostrador ? $"/api/administracion/fidelidad/paquetes/premios/{premio.Id}/canje" : $"/api/fidelidad/paquetes/premios/{premio.Id}/canje";
        var response = await cliente.PostAsJsonAsync(ruta, datos); response.EnsureSuccessStatusCode();
        var replay = await cliente.PostAsJsonAsync(ruta, datos); replay.EnsureSuccessStatusCode();
        Assert.Equal(await response.Content.ReadAsStringAsync(), await replay.Content.ReadAsStringAsync());
        var reserva = app.Leer(db => db.ReservasWeb.Single(r => r.EsCanjePremio));
        if (exclusivo) Assert.Equal(0m, reserva.PrecioPorPersona);
        Assert.Equal(0, reserva.Total); Assert.NotNull(reserva.PagoConfirmadoEnUtc); Assert.Equal(mostrador, reserva.EsMostrador);
        Assert.Equal(PerfilesFactory.ClienteId, reserva.UsuarioId);
        Assert.Equal(premio.ClientePersonaId, app.Leer(db => db.ParticipantesReserva.Single(p => p.ReservaId == reserva.Id).ClientePersonaId));
        Assert.Equal(1, app.Leer(db => db.PagosReserva.Count())); Assert.Equal(1, app.Leer(db => db.Set<LoteSellosPaquete>().Count()));
        Assert.Equal(1, app.Leer(db => db.ConsumosReserva.Single(c => c.ReservaId == reserva.Id).CantidadTotal));
        Assert.Equal(0, app.Handler.Llamadas);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync(ruta, datos with { idOperacion = Guid.NewGuid() })).StatusCode);
    }

    [Fact]
    public async Task LineaOcupadaNoConsumePremioYAjenoNoPuedeCanjear()
    {
        var paquete = Guid.NewGuid(); using var app = App(paquete); var (_, pago, linea) = Preparar(app, paquete, 20);
        using var admin = app.Cliente("admin"); using var cliente = app.Cliente("cliente");
        (await admin.PostAsync($"/api/administracion/fidelidad/paquetes/pagos/{pago}/conciliacion", null)).EnsureSuccessStatusCode();
        var premios = app.Leer(db => db.Set<PremioPaquete>().ToArray());
        object Datos(PremioPaquete p) => new { idOperacion = Guid.NewGuid(), version = p.Version, lineaId = linea, fecha = "2026-12-11", hora = "11:00:00", nacimiento = "2000-01-01" };
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync($"/api/fidelidad/paquetes/premios/{premios[0].Id}/canje", Datos(premios[0]))).StatusCode);
        (await cliente.PostAsJsonAsync($"/api/fidelidad/paquetes/premios/{premios[0].Id}/canje", Datos(premios[0]))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync($"/api/fidelidad/paquetes/premios/{premios[1].Id}/canje", Datos(premios[1]))).StatusCode);
        Assert.Equal(1, app.Leer(db => db.Set<CanjePremioPaquete>().Count()));
    }
    [Fact]
    public async Task ConsultarPremiosRequiereSesionYNoCreaPremiosAlLeer()
    {
        using var app = new MercadoPagoApiTests.AppPago();
        using var publico = app.Cliente(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await publico.GetAsync("/api/fidelidad/paquetes/premios/yo")).StatusCode);
        using var cliente = app.Cliente("cliente");
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/api/fidelidad/paquetes/premios/yo")).StatusCode);
    }

    private static MercadoPagoApiTests.AppPago App(Guid paquete) => new(s => {
        s.RemoveAll<TimeProvider>(); s.AddSingleton<TimeProvider>(new RelojDisponibilidad(DateTimeOffset.Parse("2026-12-10T15:00:00Z")));
        s.Configure<SellosPaquetesOptions>(o => { o.ModoPaquetes = true; o.Habilitado = true; o.InicioUtc = DateTimeOffset.Parse("2026-01-01T00:00:00Z");
            o.PremiosHabilitados = true; o.CanjesHabilitados = true; o.PaquetePremioId = paquete; });
    });
    private static (Guid Persona, Guid Pago, Guid Linea) Preparar(MercadoPagoApiTests.AppPago app, Guid paquete, int unidades)
    {
        var reserva = app.Reserva(false); var persona = app.Leer(db => db.Set<ClientePersona>().FirstOrDefault(p => p.UsuarioId == PerfilesFactory.ClienteId)?.Id) ?? Guid.NewGuid(); var pago = Guid.NewGuid();
        return app.Leer(db => {
            var ahora = DateTime.Parse("2026-12-10T14:00:00Z").ToUniversalTime();
            if (!db.Paquetes.Any(p => p.Id == paquete)) {
            var producto = new Producto { Id = Guid.NewGuid(), Sku = "CONSUMIBLE-PREMIO", Nombre = "Consumible", Categoria = CategoriaProducto.Consumible, Activo = true };
            var p = new Paquete { Id = paquete, Codigo = "BASICO30", Nombre = "Básico 30", IncluyeMarkdown = "Paquete", Activo = true, PrecioPorPersona = 100 };
            p.Consumibles.Add(new ConsumiblePaquete { Id = Guid.NewGuid(), Producto = producto, CantidadPorPersona = 1 }); db.Paquetes.Add(p);
            }
            if (!db.Set<ClientePersona>().Any(p => p.Id == persona))
            db.Set<ClientePersona>().Add(new ClientePersona { Id = persona, UsuarioId = PerfilesFactory.ClienteId, NumeroCliente = "824716953", Nacimiento = new(2000,1,1), CreadoEnUtc = ahora });
            var r = db.ReservasWeb.Single(r => r.Id == reserva); r.Total = 100 * unidades; r.PagoConfirmadoEnUtc = ahora;
            var participante = db.ParticipantesReserva.Single(p => p.ReservaId == reserva); participante.CantidadPaquetes = unidades; participante.ClientePersonaId = persona; participante.NumeroCliente = "824716953";
            db.PagosReserva.Add(new PagoReserva { Id = pago, ReservaId = reserva, Importe = r.Total, Estado = EstadoPago.Confirmado,
                ConfirmadoEnUtc = ahora, EsPrueba = false, AcreditaSellosPaquetes = true });
            db.SaveChanges(); return (persona, pago, participante.LineaId);
        });
    }
}
