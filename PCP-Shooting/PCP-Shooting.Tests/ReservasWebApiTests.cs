using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ReservasWebApiTests
{
    [Fact]
    public async Task ExtrasCotizanPorUnidadYElCobroEnClubSeRegistraUnaVez()
    {
        using var app = new DisponibilidadTestApp();
        using var admin = app.ClientePara("admin");
        using var cliente = app.ClientePara("cliente");
        var ruta = $"/api/administracion/paquetes/{app.PaqueteId}/extras";
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync(ruta)).StatusCode);
        var doc = await admin.GetFromJsonAsync<JsonElement>(ruta);
        var cambios = new { version = doc.GetProperty("version"), extras = new object[] {
            new { nombre = "Base", precio = 0, activo = true, grupo = "Modelo", porDefecto = true },
            new { nombre = "Especial", precio = 50, activo = true, grupo = "Modelo", orden = 1 },
            new { nombre = "Accesorio", precio = 25, activo = true, orden = 2 }
        }};
        var guardado = await admin.PutAsJsonAsync(ruta, cambios);
        Assert.True(guardado.IsSuccessStatusCode, await guardado.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(ruta, cambios)).StatusCode);
        var opciones = (await guardado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("extras");
        var apartadoId = await Apartar(app, cliente);
        var idOperacion = Guid.NewGuid();
        object DatosExtra(int cantidad) => new { idOperacion, aceptaReglamento = true, apartadoId, participantes = new[] {
            new { lineaId = Linea(app), nombre = "Ana", nacimiento = "2000-01-01", cantidadPaquetes = 2,
                extras = new[] { new { extraId = opciones[1].GetProperty("id"), cantidad } } }
        }};
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync("/api/reservas", DatosExtra(3))).StatusCode);
        var creada = await cliente.PostAsJsonAsync("/api/reservas", DatosExtra(1));
        Assert.True(creada.IsSuccessStatusCode, await creada.Content.ReadAsStringAsync());
        var detalle = await creada.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(250, detalle.GetProperty("total").GetDecimal());
        Assert.Equal(2, detalle.GetProperty("participantes")[0].GetProperty("extras").GetArrayLength());
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync("/api/reservas", DatosExtra(2))).StatusCode);
        var cobro = new { idOperacion = Guid.NewGuid(), participanteId = app.Leer(db => db.ParticipantesReserva.Single().Id),
            extraId = opciones[2].GetProperty("id"), cantidad = 1, metodo = "Tarjeta", referencia = "folio" };
        var panel = $"/api/reservas/administracion/{idOperacion}";
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync(panel + "/extras", cobro)).StatusCode);
        app.Modificar(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc = app.Reloj.Ahora.UtcDateTime);
        (await admin.PostAsJsonAsync(panel + "/extras", cobro)).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync(panel + "/extras", cobro)).EnsureSuccessStatusCode();
        Assert.Equal(250, app.Leer(db => db.ReservasWeb.Single().Total));
        Assert.Equal(275, (await admin.GetFromJsonAsync<JsonElement>(panel)).GetProperty("total").GetDecimal());
        var reporte = await admin.GetFromJsonAsync<JsonElement>("/api/reportes/reservas");
        Assert.Equal(275, reporte.GetProperty("importeConfirmado").GetDecimal());
    }

    [Fact]
    public async Task ExtrasCompartenExistenciasSinConsumirInventario()
    {
        using var app = new DisponibilidadTestApp();
        using var cliente = app.ClientePara("cliente");
        var producto = Guid.NewGuid();
        var extra = Guid.NewGuid();
        app.Modificar(db =>
        {
            db.Add(new PCP_Shooting.Persistence.Models.Producto { Id = producto, Sku = "EXTRA", Nombre = "Accesorio" });
            db.Add(new PCP_Shooting.Persistence.Models.MovimientoInventario { Id = Guid.NewGuid(), ProductoId = producto, VariacionCantidad = 1 });
            db.Add(new PCP_Shooting.Persistence.Models.ExtraPaquete { Id = extra, PaqueteId = app.PaqueteId,
                ProductoId = producto, Activo = true, Nombre = "Accesorio", Precio = 10 });
        });
        async Task<int> Libres()
        {
            var dia = await cliente.GetFromJsonAsync<JsonElement>(app.Ruta() + "&hora=13:00:00");
            return dia.GetProperty("horarios")[0].GetProperty("extras")[0].GetProperty("disponibles").GetInt32();
        }
        Assert.Equal(1, await Libres());
        var apartadoId = await Apartar(app, cliente);
        object Solicitud(int cantidad) => new { idOperacion = Guid.NewGuid(), aceptaReglamento = true, apartadoId, participantes = new[] {
            new { lineaId = Linea(app), nombre = "Ana", nacimiento = "2000-01-01", cantidadPaquetes = 2,
                extras = new[] { new { extraId = extra, cantidad } } }
        }};
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync("/api/reservas", Solicitud(2))).StatusCode);
        (await cliente.PostAsJsonAsync("/api/reservas", Solicitud(1))).EnsureSuccessStatusCode();
        Assert.Equal(0, await Libres());
        Assert.Equal(1, app.Leer(db => db.MovimientosInventario.Count()));
        app.Reloj.Ahora = app.Reloj.Ahora.AddMinutes(11);
        Assert.Equal(1, await Libres());
    }

    private static Guid Linea(DisponibilidadTestApp app) => app.Leer(db => db.LineasTiro.Single(l => l.Numero == 1).Id);
    private static async Task<Guid> Apartar(DisponibilidadTestApp app, HttpClient cliente)
    {
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Created, (await cliente.PostAsJsonAsync("/api/apartados", new { idOperacion = id, paqueteId = app.PaqueteId,
            fecha = "2026-11-20", hora = "13:00:00", lineas = new[] { Linea(app) } })).StatusCode);
        return id;
    }
    private static object Datos(DisponibilidadTestApp app, Guid id, Guid apartado, string nacimiento = "2000-01-01", string? tutor = null, string? nacimientoTutor = null) =>
        new { idOperacion = id, aceptaReglamento = true, apartadoId = apartado, participantes = new[] { new { lineaId = Linea(app), nombre = "Participante", nacimiento, tutorNombre = tutor, tutorNacimiento = nacimientoTutor } } };

    [Theory]
    [InlineData(null)]
    [InlineData("https://club.example/reglas")]
    public async Task ReglamentoObligatorioYRegistroEstableEnReintentos(string? url)
    {
        using var app = new DisponibilidadTestApp(services =>
        {
            if (url != null) services.Configure<PCP_Shooting.Domain.Services.ReglamentoOpciones>(o => o.UrlReglamento = url);
        });
        using var cliente = app.ClientePara("cliente");
        using var admin = app.ClientePara("admin");
        var apartadoId = await Apartar(app, cliente);
        var idOperacion = Guid.NewGuid();
        var participantes = new[] { new { lineaId = Linea(app), nombre = "Adulto", nacimiento = "2000-01-01" } };
        const string ruta = "/api/reservas";
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(ruta, new { idOperacion, apartadoId, participantes })).StatusCode);
        var orden = new { idOperacion, apartadoId, participantes, aceptaReglamento = true };
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync(ruta, orden with { aceptaReglamento = false })).StatusCode);
        var ahora = app.Reloj.Ahora.UtcDateTime;
        (await cliente.PostAsJsonAsync(ruta, orden)).EnsureSuccessStatusCode();
        app.Reloj.Ahora = app.Reloj.Ahora.AddMinutes(1);
        (await cliente.PostAsJsonAsync(ruta, orden)).EnsureSuccessStatusCode();
        var detalle = await admin.GetFromJsonAsync<JsonElement>($"{ruta}/administracion/{idOperacion}");
        Assert.Equal(PerfilesFactory.ClienteId, detalle.GetProperty("reglamentoAceptadoPorId").GetGuid());
        Assert.Equal(ahora, detalle.GetProperty("reglamentoAceptadoEnUtc").GetDateTime());
        Assert.Equal(url ?? "https://pcp-shooting.vercel.app/reglamento", detalle.GetProperty("reglamentoUrl").GetString());
    }

    [Fact]
    public async Task CreaPendienteConPlazoOriginalYConservaSnapshotSinCobrar()
    {
        using var app = new DisponibilidadTestApp();
        using var cliente = app.ClientePara("cliente");
        var apartado = await Apartar(app, cliente);
        app.Reloj.Ahora = app.Reloj.Ahora.AddMinutes(3);
        var id = Guid.NewGuid();
        var respuesta = await cliente.PostAsJsonAsync("/api/reservas", Datos(app, id, apartado));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var reserva = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("PendientePago", reserva.GetProperty("estado").GetString());
        Assert.Equal(100m, reserva.GetProperty("total").GetDecimal());
        Assert.Equal(DateTimeOffset.Parse("2026-11-20T15:10:00Z").UtcDateTime, reserva.GetProperty("vencePagoEnUtc").GetDateTime());
        app.Modificar(db => { var p = db.Paquetes.Single(p => p.Id == app.PaqueteId); p.Nombre = "Otro nombre"; p.PrecioPorPersona = 500m; });
        var detalle = await cliente.GetFromJsonAsync<JsonElement>("/api/reservas/" + id);
        Assert.Equal("Actividad", detalle.GetProperty("nombrePaquete").GetString());
        Assert.Equal(100m, detalle.GetProperty("total").GetDecimal());
        Assert.Equal(0, app.Leer(db => db.Pagos.Count()));
        Assert.Equal(0, app.Leer(db => db.MovimientosInventario.Count()));
        using var otro = app.ClientePara("admin");
        Assert.Equal(HttpStatusCode.NotFound, (await otro.GetAsync("/api/reservas/" + id)).StatusCode);
        app.Reloj.Ahora = DateTimeOffset.Parse("2026-11-20T15:10:00Z");
        Assert.Equal("Vencida", (await cliente.GetFromJsonAsync<JsonElement>("/api/reservas/" + id)).GetProperty("estado").GetString());
    }

    [Fact]
    public async Task ReintentoEsEstableYUnApartadoNoCreaDosReservas()
    {
        using var app = new DisponibilidadTestApp();
        using var cliente = app.ClientePara("cliente");
        var apartado = await Apartar(app, cliente);
        var id = Guid.NewGuid();
        var datos = Datos(app, id, apartado);
        Assert.Equal(HttpStatusCode.Created, (await cliente.PostAsJsonAsync("/api/reservas", datos)).StatusCode);
        app.Reloj.Ahora = app.Reloj.Ahora.AddMinutes(10);
        Assert.Equal(HttpStatusCode.Created, (await cliente.PostAsJsonAsync("/api/reservas", datos)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync("/api/reservas", Datos(app, Guid.NewGuid(), apartado))).StatusCode);
        var lista = await cliente.GetFromJsonAsync<JsonElement>("/api/reservas");
        Assert.Equal(1, lista.GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("2018-01-01", null, null, HttpStatusCode.BadRequest)]
    [InlineData("2017-11-20", null, null, HttpStatusCode.BadRequest)]
    [InlineData("2017-11-20", "Tutor", "2010-01-01", HttpStatusCode.BadRequest)]
    [InlineData("2017-11-20", "Tutor", "2000-01-01", HttpStatusCode.Created)]
    public async Task ValidaEdadMinimaYTutorAdulto(string nacimiento, string? tutor, string? nacimientoTutor, HttpStatusCode esperado)
    {
        using var app = new DisponibilidadTestApp();
        using var cliente = app.ClientePara("cliente");
        var apartado = await Apartar(app, cliente);
        Assert.Equal(esperado, (await cliente.PostAsJsonAsync("/api/reservas", Datos(app, Guid.NewGuid(), apartado, nacimiento, tutor, nacimientoTutor))).StatusCode);
    }

    [Fact]
    public async Task NoUsaApartadoAjenoNiVencido()
    {
        using var app = new DisponibilidadTestApp();
        using var cliente = app.ClientePara("cliente");
        using var otro = app.ClientePara("admin");
        var apartado = await Apartar(app, cliente);
        Assert.Equal(HttpStatusCode.NotFound, (await otro.PostAsJsonAsync("/api/reservas", Datos(app, Guid.NewGuid(), apartado))).StatusCode);
        app.Reloj.Ahora = app.Reloj.Ahora.AddMinutes(10);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync("/api/reservas", Datos(app, Guid.NewGuid(), apartado))).StatusCode);
    }

    [Theory]
    [InlineData("paquete")]
    [InlineData("linea")]
    [InlineData("bloqueo")]
    public async Task RevalidaCambiosAntesDeGuardarSinCrearReserva(string cambio)
    {
        using var app = new DisponibilidadTestApp();
        using var cliente = app.ClientePara("cliente");
        var apartado = await Apartar(app, cliente);
        if (cambio == "paquete") app.Modificar(db => db.Paquetes.Single().Version = Guid.NewGuid());
        if (cambio == "linea") app.Modificar(db => db.LineasTiro.Single(l => l.Numero == 1).Activa = false);
        if (cambio == "bloqueo") app.Bloquear(1, "2026-11-20T18:00:00Z", "2026-11-20T18:15:00Z");
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync("/api/reservas", Datos(app, Guid.NewGuid(), apartado))).StatusCode);
        Assert.Equal(0, app.Leer(db => db.ReservasWeb.Count()));
    }

    [Fact]
    public async Task ExigeSesionYCorrespondenciaDeLineasYRechazaCambioEnReintento()
    {
        using var app = new DisponibilidadTestApp();
        using var cliente = app.ClientePara("cliente");
        var apartado = await Apartar(app, cliente);
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.Cliente.PostAsJsonAsync("/api/reservas", Datos(app, id, apartado))).StatusCode);
        var lineaAjena = app.Leer(db => db.LineasTiro.Single(l => l.Numero == 2).Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await cliente.PostAsJsonAsync("/api/reservas", new { idOperacion = id, aceptaReglamento = true, apartadoId = apartado,
            participantes = new[] { new { lineaId = lineaAjena, nombre = "Adulto", nacimiento = "2000-01-01" } } })).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await cliente.PostAsJsonAsync("/api/reservas", Datos(app, id, apartado))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PostAsJsonAsync("/api/reservas", Datos(app, id, apartado, "1990-01-01"))).StatusCode);
    }
}
