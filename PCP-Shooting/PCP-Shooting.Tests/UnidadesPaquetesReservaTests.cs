using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PCP_Shooting.Persistence.Models;
using Xunit;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace PCP_Shooting.Tests;

public sealed class UnidadesPaquetesReservaTests
{
    [Fact]
    public async Task SolicitudesYRecibosAnterioresMantienenHashYUnaUnidad()
    {
        using var app = new DisponibilidadTestApp(); using var c = app.ClientePara("cliente");
        var id = Guid.NewGuid(); var solicitud = JsonSerializer.SerializeToElement(await Preparar(app, c, id, 1))
            .Deserialize<CrearReservaWeb>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var contenidoAnterior = JsonSerializer.Serialize(new {
            solicitud.ApartadoId, Participantes = solicitud.Participantes.OrderBy(p => p.LineaId).Select(p => new {
                p.LineaId, Nombre = p.Nombre.Trim(), p.Nacimiento, TutorNombre = p.TutorNombre?.Trim(), p.TutorNacimiento
            })
        });
        var hashAnterior = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(contenidoAnterior)));
        (await c.PostAsJsonAsync("/api/reservas", new { idOperacion = id, aceptaReglamento = true, apartadoId = solicitud.ApartadoId,
            participantes = solicitud.Participantes.Select(p => new { lineaId = p.LineaId, nombre = p.Nombre, nacimiento = p.Nacimiento }) })).EnsureSuccessStatusCode();
        Assert.Equal(hashAnterior, app.Leer(db => db.ReservasWeb.Single().SolicitudHash));
        app.Modificar(db => {
            db.PerfilesUsuario.Single(p => p.Id == PerfilesFactory.ClienteId).Nombre = "Participante";
            db.Set<ClientePersona>().Add(new ClientePersona { Id = Guid.NewGuid(), UsuarioId = PerfilesFactory.ClienteId, NumeroCliente = "824716953", CreadoEnUtc = app.Reloj.Ahora.UtcDateTime });
        });
        var datos = new { idOperacion = Guid.NewGuid(), version = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios),
            asignaciones = new[] { new { lineaId = solicitud.Participantes.Single().LineaId, numeroCliente = "824716953" } } };
        var ruta = $"/api/reservas/{id}/beneficiarios";
        (await c.PutAsJsonAsync(ruta, datos)).EnsureSuccessStatusCode();
        app.Modificar(db => {
            var recibo = db.Set<OperacionBeneficiariosReserva>().Single(); var node = JsonNode.Parse(recibo.Resultado.GetRawText())!;
            foreach (var item in node["asignaciones"]!.AsArray()) item!.AsObject().Remove("cantidadPaquetes");
            recibo.Resultado = JsonSerializer.SerializeToElement(node);
        });
        var replay = await (await c.PutAsJsonAsync(ruta, datos)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, replay.GetProperty("asignaciones")[0].GetProperty("cantidadPaquetes").GetInt32());
    }

    [Fact]
    public async Task MercadoPagoNoCobraSiLasUnidadesCambianAntesDeAbrirElPago()
    {
        using var app = new MercadoPagoApiTests.AppPago(s => s.AddScoped<ITransaccionesPersistence, CambioAntesDePago>());
        var id = app.Reserva(false);
        using var c = app.Cliente("cliente");
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/reservas/{id}/checkout", null)).StatusCode);
        Assert.Equal(0, app.Handler.Llamadas); Assert.Equal(0, app.Leer(db => db.PagosReserva.Count()));
    }
    private sealed class CambioAntesDePago(PcpShootingDbContext db) : ITransaccionesPersistence
    {
        private bool aplicado;
        public async Task<T> EjecutarAsync<T>(Func<Task<T>> operacion, CancellationToken ct)
        {
            if (!aplicado) {
                aplicado = true; (await db.ReservasWeb.SingleAsync(ct)).Total = 300;
                (await db.ParticipantesReserva.SingleAsync(ct)).CantidadPaquetes = 3;
                await db.SaveChangesAsync(ct); db.ChangeTracker.Clear();
            }
            var resultado = await operacion(); await db.SaveChangesAsync(ct); return resultado;
        }
    }

    [Fact]
    public async Task ClipYMercadoPagoRecibenElTotalDeUnidadesDelServidor()
    {
        foreach (var proveedor in new[] { "clip", "mercadopago" }) {
            using var app = new MercadoPagoApiTests.AppPago(s => s.Configure<ClipSandboxOptions>(o => { o.Enabled = true; o.CheckoutEnabled = true; o.ApiKey = "test_public"; o.SecretKey = "private-test"; }));
            var reserva = app.Reserva(false); var intento = Guid.NewGuid(); var remoto = Guid.NewGuid();
            app.Leer(db => { var r = db.ReservasWeb.Single(); r.Total = 300; db.ParticipantesReserva.Single().CantidadPaquetes = 3; return db.SaveChanges(); });
            app.Handler.Responder = req => {
                if (req.Method == HttpMethod.Post) {
                    var payload = JsonDocument.Parse(req.Content!.ReadAsStringAsync().Result).RootElement;
                    if (proveedor == "clip") Assert.Equal(300, payload.GetProperty("amount").GetDecimal());
                    else { Assert.Equal(3, payload.GetProperty("items")[0].GetProperty("quantity").GetInt32()); Assert.Equal(100, payload.GetProperty("items")[0].GetProperty("unit_price").GetDecimal()); }
                }
                return proveedor == "clip" ? MercadoPagoApiTests.AppPago.Json(new { id = remoto, amount = 300, currency = "MXN", external_reference = intento.ToString(),
                    status = "approved", status_detail = new { code = "AP-PAI01" }, affiliation = new { merchant_name = "PCP SANDBOX" } })
                    : MercadoPagoApiTests.AppPago.Json(new { id = "pref", sandbox_init_point = "https://sandbox.example.test" });
            };
            using var c = app.Cliente("cliente");
            if (proveedor == "clip") {
                (await c.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", new { idOperacion = intento, cardToken = Guid.NewGuid(), email = "test@example.test", telefono = "5555555555",
                    importeEsperado = 300, versionReserva = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios) })).EnsureSuccessStatusCode();
                Assert.NotNull(app.Leer(db => db.ReservasWeb.Single().PagoConfirmadoEnUtc));
            } else (await c.PostAsync($"/api/reservas/{reserva}/checkout?importeEsperado=300&versionReserva={app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios)}", null)).EnsureSuccessStatusCode();
            Assert.Equal(300, app.Leer(db => db.PagosReserva.Single().Importe));
        }
    }

    [Theory]
    [InlineData("clip")]
    [InlineData("mercadopago")]
    public async Task UnaCotizacionAnteriorNoSeCobraDespuesDeModificarUnidades(string proveedor)
    {
        using var app = new MercadoPagoApiTests.AppPago(s => s.Configure<ClipSandboxOptions>(o => { o.Enabled = true; o.CheckoutEnabled = true; o.ApiKey = "test_public"; o.SecretKey = "private-test"; }));
        var reserva = app.Reserva(false); var anterior = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios);
        app.Leer(db => { var r = db.ReservasWeb.Single(); r.Total = 300; r.VersionBeneficiarios = Guid.NewGuid(); db.ParticipantesReserva.Single().CantidadPaquetes = 3; return db.SaveChanges(); });
        using var c = app.Cliente("cliente");
        var response = proveedor == "clip" ? await c.PostAsJsonAsync($"/api/reservas/{reserva}/checkout/clip", new {
            idOperacion = Guid.NewGuid(), cardToken = Guid.NewGuid(), email = "test@example.test", telefono = "5555555555", importeEsperado = 100, versionReserva = anterior
        }) : await c.PostAsync($"/api/reservas/{reserva}/checkout?importeEsperado=100&versionReserva={anterior}", null);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(0, app.Handler.Llamadas);
        Assert.Equal(0, app.Leer(db => db.PagosReserva.Count()));
    }

    [Fact]
    public async Task RecepcionPuedeCrearTresPaquetesEnUnaSolaLinea()
    {
        using var app = new DisponibilidadTestApp(); using var c = app.ClientePara("recepcion");
        var linea = app.Leer(db => db.LineasTiro.Single(l => l.Numero == 1).Id);
        var r = await c.PostAsJsonAsync("/api/reservas/mostrador", new { idOperacion = Guid.NewGuid(), aceptaReglamento = true, clienteId = PerfilesFactory.ClienteId, paqueteId = app.PaqueteId,
            fecha = "2026-11-20", hora = "11:00:00", participantes = new[] { new { lineaId = linea, nombre = "Participante", nacimiento = "2000-01-01", cantidadPaquetes = 3 } } });
        r.EnsureSuccessStatusCode(); var json = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3, Assert.Single(json.GetProperty("participantes").EnumerateArray()).GetProperty("cantidadPaquetes").GetInt32());
        Assert.Equal(json.GetProperty("precioPorPersona").GetDecimal() * 3, json.GetProperty("total").GetDecimal());
        Assert.Equal(1, app.Leer(db => db.ParticipantesReserva.Count()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task UnParticipanteMantieneUnaLineaYMultiplicaPrecioYConsumos(int unidades)
    {
        using var app = new DisponibilidadTestApp(); using var c = app.ClientePara("cliente");
        var id = Guid.NewGuid(); var datos = await Preparar(app, c, id, unidades);
        var r = await c.PostAsJsonAsync("/api/reservas", datos); r.EnsureSuccessStatusCode();
        var json = await r.Content.ReadFromJsonAsync<JsonElement>();
        var participante = Assert.Single(json.GetProperty("participantes").EnumerateArray());
        Assert.Equal(unidades, participante.GetProperty("cantidadPaquetes").GetInt32());
        Assert.Equal(json.GetProperty("precioPorPersona").GetDecimal() * unidades, json.GetProperty("total").GetDecimal());
        foreach (var consumo in json.GetProperty("consumibles").EnumerateArray())
            Assert.Equal(consumo.GetProperty("cantidadPorPersona").GetInt32() * unidades, consumo.GetProperty("cantidadTotal").GetInt32());
        var fecha = json.GetProperty("finOcupacionUtc").GetString();
        r = await c.PostAsJsonAsync("/api/reservas", datos); r.EnsureSuccessStatusCode();
        Assert.Equal(fecha, (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("finOcupacionUtc").GetString());
        var otro = await c.PostAsJsonAsync("/api/reservas", new { idOperacion = id, aceptaReglamento = true, apartadoId = json.GetProperty("apartadoId").GetGuid(), participantes = new[] {
            new { lineaId = participante.GetProperty("lineaId").GetGuid(), nombre = "Participante", nacimiento = "2000-01-01", cantidadPaquetes = unidades + 1 }
        } });
        Assert.Equal(HttpStatusCode.Conflict, otro.StatusCode);
        Assert.Equal(1, app.Leer(db => db.ParticipantesReserva.Count()));
        Assert.Equal(0, app.Leer(db => db.PagosReserva.Count()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public async Task CantidadesInvalidasNoCreanReserva(int unidades)
    {
        using var app = new DisponibilidadTestApp(); using var c = app.ClientePara("cliente");
        var r = await c.PostAsJsonAsync("/api/reservas", await Preparar(app, c, Guid.NewGuid(), unidades));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(0, app.Leer(db => db.ReservasWeb.Count()));
    }

    [Fact]
    public async Task LoteBeneficiariosActualizaUnidadesAtomicamenteYBodyAnteriorLasConserva()
    {
        using var app = new DisponibilidadTestApp(); using var c = app.ClientePara("cliente");
        app.Modificar(db => {
            db.PerfilesUsuario.Single(p => p.Id == PerfilesFactory.ClienteId).Nombre = "Participante";
            db.Set<ClientePersona>().Add(new ClientePersona { Id = Guid.NewGuid(), UsuarioId = PerfilesFactory.ClienteId,
                NumeroCliente = "824716953", Nacimiento = new(2000,1,1), CreadoEnUtc = app.Reloj.Ahora.UtcDateTime });
        });
        var id = Guid.NewGuid(); (await c.PostAsJsonAsync("/api/reservas", await Preparar(app, c, id, 1))).EnsureSuccessStatusCode();
        var linea = app.Leer(db => db.ParticipantesReserva.Single().LineaId);
        var version = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios);
        var datos = new { idOperacion = Guid.NewGuid(), version, asignaciones = new[] { new { lineaId = linea, numeroCliente = "824716953", cantidadPaquetes = 3 } } };
        var ruta = $"/api/reservas/{id}/beneficiarios";
        (await c.PutAsJsonAsync(ruta, datos)).EnsureSuccessStatusCode();
        var total = app.Leer(db => db.ReservasWeb.Single().Total);
        Assert.Equal(app.Leer(db => db.ReservasWeb.Single().PrecioPorPersona) * 3, total);
        (await c.PutAsJsonAsync(ruta, datos)).EnsureSuccessStatusCode();
        Assert.Equal(total, app.Leer(db => db.ReservasWeb.Single().Total));
        (await c.PutAsJsonAsync(ruta, new { idOperacion = Guid.NewGuid(), version = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios),
            asignaciones = new[] { new { lineaId = linea, numeroCliente = "824716953" } } })).EnsureSuccessStatusCode();
        Assert.Equal(3, app.Leer(db => db.ParticipantesReserva.Single().CantidadPaquetes));
        app.Modificar(db => db.PagosReserva.Add(new PagoReserva { Id = Guid.NewGuid(), ReservaId = id, Importe = total, CreadoEnUtc = app.Reloj.Ahora.UtcDateTime }));
        Assert.Equal(HttpStatusCode.Conflict, (await c.PutAsJsonAsync(ruta, new { idOperacion = Guid.NewGuid(), version = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios),
            asignaciones = new[] { new { lineaId = linea, numeroCliente = "824716953", cantidadPaquetes = 1 } } })).StatusCode);
    }

    private static async Task<object> Preparar(DisponibilidadTestApp app, HttpClient c, Guid id, int cantidad)
    {
        var apartado = Guid.NewGuid(); var linea = app.Leer(db => db.LineasTiro.Single(l => l.Numero == 1).Id);
        (await c.PostAsJsonAsync("/api/apartados", new { idOperacion = apartado, paqueteId = app.PaqueteId, fecha = "2026-11-20", hora = "13:00:00", lineas = new[] { linea } })).EnsureSuccessStatusCode();
        return new { idOperacion = id, aceptaReglamento = true, apartadoId = apartado, participantes = new[] { new { lineaId = linea, nombre = "Participante", nacimiento = "2000-01-01", cantidadPaquetes = cantidad } } };
    }
}
