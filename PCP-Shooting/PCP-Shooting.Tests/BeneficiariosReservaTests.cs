using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class BeneficiariosReservaTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnaPersonaPorLineaEnAltaYReasignacion(bool mostrador)
    {
        using var app = new DisponibilidadTestApp();
        using var cliente = app.ClientePara("cliente");
        using var personal = app.ClientePara("recepcion");
        var titular = Persona(app, "824716953");
        var invitado = Guid.NewGuid();
        app.Modificar(db =>
        {
            db.PerfilesUsuario.Single(p => p.Id == PerfilesFactory.AdminId).Nombre = "Participante";
            db.Add(new ClientePersona { Id = invitado, UsuarioId = PerfilesFactory.AdminId, NumeroCliente = "695184237", Activo = true });
        });
        var lineas = app.Leer(db => db.LineasTiro.OrderBy(l => l.Numero).Take(2).Select(l => l.Id).ToArray());
        var idOperacion = Guid.NewGuid();
        var apartadoId = Guid.NewGuid();
        var paqueteId = app.PaqueteId;
        const string fecha = "2026-11-20", hora = "13:00:00";
        if (!mostrador)
            (await cliente.PostAsJsonAsync("/api/apartados", new { idOperacion = apartadoId, paqueteId, fecha, hora, lineas })).EnsureSuccessStatusCode();

        Task<HttpResponseMessage> CrearCon(Guid otro)
        {
            object[] participantes = [
                new { lineaId = lineas[0], nombre = "Participante", nacimiento = "2000-01-01", numeroCliente = "824716953", cantidadPaquetes = 2 },
                new { lineaId = lineas[1], nombre = "Participante", nacimiento = "2000-01-01", clientePersonaId = otro }
            ];
            return mostrador ? personal.PostAsJsonAsync("/api/reservas/mostrador", new
                { idOperacion, aceptaReglamento = true, clienteId = PerfilesFactory.ClienteId, paqueteId, fecha, hora, participantes })
                : cliente.PostAsJsonAsync("/api/reservas", new { idOperacion, aceptaReglamento = true, apartadoId, participantes });
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await CrearCon(titular)).StatusCode);
        Assert.False(app.Leer(db => db.ReservasWeb.Any()));
        (await CrearCon(invitado)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await CrearCon(titular)).StatusCode);
        var version = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios);
        var ruta = mostrador ? "/api/reservas/administracion" : "/api/reservas";
        foreach (var duplicado in new object[] { new { lineaId = lineas[1], numeroCliente = "824716953" },
            new { lineaId = lineas[1], clientePersonaId = titular } })
        {
            var respuesta = await (mostrador ? personal : cliente).PutAsJsonAsync($"{ruta}/{idOperacion}/beneficiarios", new
            {
                idOperacion = Guid.NewGuid(), version,
                asignaciones = new object[] { new { lineaId = lineas[0], numeroCliente = "824716953" }, duplicado }
            });
            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }
        Assert.Equal(version, app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios));
        Assert.Equal(invitado, app.Leer(db => db.ParticipantesReserva.Single(p => p.LineaId == lineas[1]).ClientePersonaId));
    }

    [Theory]
    [InlineData(false, "2026-11-21", EntornoClip.Sandbox, 240)]
    [InlineData(true, "2026-11-21", EntornoClip.Sandbox, 240)]
    [InlineData(false, "2026-11-20", EntornoClip.Sandbox, 300)]
    [InlineData(false, "2026-11-21", EntornoClip.Production, 300)]
    public async Task CotizaGrupoMixtoPorUnidadesYVigenciaEnFechaDeActividad(bool mostrador, string fin, EntornoClip entorno, int total)
    {
        using var app = new DisponibilidadTestApp();
        using var cliente = app.ClientePara("cliente");
        using var recepcion = app.ClientePara("recepcion");
        var socio = Persona(app, "824716953");
        app.Modificar(db =>
        {
            db.Set<Paquete>().Single(p => p.Id == app.PaqueteId).PrecioSocioCartaq = 70m;
            db.PerfilesUsuario.Single(p => p.Id == PerfilesFactory.AdminId).Nombre = "Invitado";
            db.Add(new ClientePersona { Id = Guid.NewGuid(), UsuarioId = PerfilesFactory.AdminId, NumeroCliente = "695184237", Activo = true });
            db.Add(new ContratacionCartaq
            {
                Id = Guid.NewGuid(), ClientePersonaId = socio, Entorno = entorno, Estado = EstadoContratacionCartaq.Activada,
                InicioPropuesto = new(2026, 11, 20), FinPropuestoExclusivo = DateOnly.Parse(fin)
            });
        });
        var lineas = app.Leer(db => db.LineasTiro.OrderBy(l => l.Numero).Take(2).Select(l => l.Id).ToArray());
        var reserva = Guid.NewGuid();
        var participantes = new[]
        {
            new { lineaId = lineas[0], nombre = "Participante", nacimiento = "2000-01-01", cantidadPaquetes = 2 },
            new { lineaId = lineas[1], nombre = "Invitado", nacimiento = "2000-01-01", cantidadPaquetes = 1 }
        };
        if (mostrador)
        {
            (await recepcion.PostAsJsonAsync("/api/reservas/mostrador", new
            {
                idOperacion = reserva, aceptaReglamento = true, clienteId = PerfilesFactory.ClienteId, paqueteId = app.PaqueteId,
                fecha = "2026-11-20", hora = "13:00:00", participantes
            })).EnsureSuccessStatusCode();
        }
        else
        {
            var apartado = Guid.NewGuid();
            (await cliente.PostAsJsonAsync("/api/apartados", new { idOperacion = apartado, paqueteId = app.PaqueteId, fecha = "2026-11-20", hora = "13:00:00", lineas })).EnsureSuccessStatusCode();
            (await cliente.PostAsJsonAsync("/api/reservas", new { idOperacion = reserva, aceptaReglamento = true, apartadoId = apartado, participantes })).EnsureSuccessStatusCode();
        }
        var prefijo = mostrador ? "/api/reservas/administracion" : "/api/reservas";
        var version = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios);
        var respuesta = await (mostrador ? recepcion : cliente).PutAsJsonAsync($"{prefijo}/{reserva}/beneficiarios", new
        {
            idOperacion = Guid.NewGuid(), version,
            asignaciones = new[] { new { lineaId = lineas[0], numeroCliente = "824716953" }, new { lineaId = lineas[1], numeroCliente = "695184237" } }
        });
        respuesta.EnsureSuccessStatusCode();
        Assert.Equal((decimal)total, app.Leer(db => db.ReservasWeb.Single().Total));
        var cotizacion = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((decimal)total, cotizacion.GetProperty("total").GetDecimal());
        var detalle = cotizacion.GetProperty("asignaciones").EnumerateArray().Single(p => p.GetProperty("lineaId").GetGuid() == lineas[0]);
        Assert.Equal(total == 240 ? 70m : 100m, detalle.GetProperty("precioUnitario").GetDecimal());
        var reservaActual = await (mostrador ? recepcion : cliente).GetFromJsonAsync<JsonElement>($"{prefijo}/{reserva}");
        Assert.Equal((decimal)total, reservaActual.GetProperty("total").GetDecimal());
        Assert.Equal(total - 100m, reservaActual.GetProperty("participantes").EnumerateArray()
            .Single(p => p.GetProperty("lineaId").GetGuid() == lineas[0]).GetProperty("subtotal").GetDecimal());
    }

    [Fact]
    public async Task LoteConUnaMatriculaInvalidaNoDejaAsignacionParcial()
    {
        using var app = new DisponibilidadTestApp(); using var c = app.ClientePara("cliente"); Persona(app, "824716953");
        var lineas = app.Leer(db => db.LineasTiro.OrderBy(l => l.Numero).Take(2).Select(l => l.Id).ToArray());
        var apartado = Guid.NewGuid(); var reserva = Guid.NewGuid();
        (await c.PostAsJsonAsync("/api/apartados", new { idOperacion = apartado, paqueteId = app.PaqueteId, fecha = "2026-11-20", hora = "13:00:00", lineas })).EnsureSuccessStatusCode();
        (await c.PostAsJsonAsync("/api/reservas", new { idOperacion = reserva, aceptaReglamento = true, apartadoId = apartado,
            participantes = lineas.Select(l => new { lineaId = l, nombre = "Participante", nacimiento = "2000-01-01" }) })).EnsureSuccessStatusCode();
        var version = app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PutAsJsonAsync($"/api/reservas/{reserva}/beneficiarios", new {
            idOperacion = Guid.NewGuid(), version, asignaciones = new[] { new { lineaId = lineas[0], numeroCliente = "824716953" }, new { lineaId = lineas[1], numeroCliente = "999999999" } }
        })).StatusCode);
        Assert.Equal(0, app.Leer(db => db.ParticipantesReserva.Count(p => p.ClientePersonaId != null)));
        Assert.Equal(version, app.Leer(db => db.ReservasWeb.Single().VersionBeneficiarios));
    }
    [Theory]
    [InlineData(true, "2000-01-01", HttpStatusCode.OK)]
    [InlineData(true, null, HttpStatusCode.OK)]
    [InlineData(true, "1999-01-01", HttpStatusCode.Conflict)]
    [InlineData(false, "2000-01-01", HttpStatusCode.NotFound)]
    public async Task OtroAdultoPorMatriculaSinExponerDatosPrivados(bool activo, string? nacimiento, HttpStatusCode esperado)
    {
        using var app = new DisponibilidadTestApp(); using var cliente = app.ClientePara("cliente");
        var persona = Guid.NewGuid(); app.Modificar(db => {
            db.PerfilesUsuario.Single(p => p.Id == PerfilesFactory.AdminId).Nombre = "Participante";
            db.Set<ClientePersona>().Add(new ClientePersona { Id = persona, UsuarioId = PerfilesFactory.AdminId, NumeroCliente = "695184237", Activo = activo,
                Nacimiento = nacimiento is null ? null : DateOnly.Parse(nacimiento), CreadoEnUtc = app.Reloj.Ahora.UtcDateTime });
        });
        var reserva = await Crear(app, cliente);
        var r = await cliente.PutAsJsonAsync($"/api/reservas/{reserva}/beneficiarios", Datos(app, reserva, "695184237"));
        Assert.Equal(esperado, r.StatusCode);
        if (esperado == HttpStatusCode.OK) {
            var resultado = await r.Content.ReadAsStringAsync(); Assert.DoesNotContain("nacimiento", resultado); Assert.DoesNotContain("telefono", resultado);
            Assert.Equal(persona, app.Leer(db => db.ParticipantesReserva.Single().ClientePersonaId));
        } else Assert.Null(app.Leer(db => db.ParticipantesReserva.Single().ClientePersonaId));
    }

    [Theory]
    [InlineData("recepcion", HttpStatusCode.OK)]
    [InlineData("cliente", HttpStatusCode.Forbidden)]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    public async Task PermisosDeRutaAdministrativa(string? actor, HttpStatusCode esperado)
    {
        using var app = new DisponibilidadTestApp(); using var cliente = app.ClientePara("cliente");
        Persona(app, "824716953"); var reserva = await Crear(app, cliente);
        using var c = actor is null ? app.ClientePara("") : app.ClientePara(actor);
        Assert.Equal(esperado, (await c.PutAsJsonAsync($"/api/reservas/administracion/{reserva}/beneficiarios", Datos(app, reserva, "824716953"))).StatusCode);
    }
    [Fact]
    public async Task AsignaCompradorYConservaSnapshotEIdempotenciaSinCobrosNiSellos()
    {
        using var app = new DisponibilidadTestApp(); using var cliente = app.ClientePara("cliente");
        var clienteId = Persona(app, "824716953"); var reserva = await Crear(app, cliente);
        var datos = Datos(app, reserva, "824716953"); var ruta = $"/api/reservas/{reserva}/beneficiarios";
        var r = await cliente.PutAsJsonAsync(ruta, datos); r.EnsureSuccessStatusCode(); var primero = await r.Content.ReadAsStringAsync();
        Assert.Equal(primero, await (await cliente.PutAsJsonAsync(ruta, datos)).Content.ReadAsStringAsync());
        var detalle = await cliente.GetFromJsonAsync<JsonElement>($"/api/reservas/{reserva}");
        Assert.Equal(clienteId, detalle.GetProperty("participantes")[0].GetProperty("clientePersonaId").GetGuid());
        Assert.Equal("824716953", detalle.GetProperty("participantes")[0].GetProperty("numeroCliente").GetString());
        Assert.Equal(0, app.Leer(db => db.PagosReserva.Count()));
        app.Modificar(db => db.Set<ClientePersona>().Single(p => p.Id == clienteId).Activo = false);
        Assert.Equal(primero, await (await cliente.PutAsJsonAsync(ruta, datos)).Content.ReadAsStringAsync());
        Assert.Equal("824716953", (await cliente.GetFromJsonAsync<JsonElement>($"/api/reservas/{reserva}")).GetProperty("participantes")[0].GetProperty("numeroCliente").GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MenorSoloPuedePertenecerAlTutorTitularDeLaReserva(bool ajeno)
    {
        using var app = new DisponibilidadTestApp(); using var cliente = app.ClientePara("cliente");
        var persona = Persona(app, "735198264", true, ajeno); var reserva = await Crear(app, cliente, true);
        var r = await cliente.PutAsJsonAsync($"/api/reservas/{reserva}/beneficiarios", Datos(app, reserva, "735198264"));
        Assert.Equal(ajeno ? HttpStatusCode.NotFound : HttpStatusCode.OK, r.StatusCode);
        if (!ajeno) Assert.Equal(persona, app.Leer(db => db.ParticipantesReserva.Single().ClientePersonaId));
    }

    [Fact]
    public async Task PropietarioOPersonalAutorizadoSinBarraYBloqueoAlIniciarCobro()
    {
        using var app = new DisponibilidadTestApp(); using var cliente = app.ClientePara("cliente"); using var admin = app.ClientePara("admin");
        Persona(app, "824716953"); var reserva = await Crear(app, cliente);
        var datos = Datos(app, reserva, "824716953");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync($"/api/reservas/{reserva}/beneficiarios", datos)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/reservas/administracion/{reserva}/beneficiarios", datos)).StatusCode);
        app.Modificar(db => db.PagosReserva.Add(new PagoReserva { Id = Guid.NewGuid(), ReservaId = reserva, Importe = 100, CreadoEnUtc = app.Reloj.Ahora.UtcDateTime }));
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"/api/reservas/administracion/{reserva}/beneficiarios", datos)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PutAsJsonAsync($"/api/reservas/{reserva}/beneficiarios", Datos(app, reserva, "824716953"))).StatusCode);
    }

    [Fact]
    public async Task CambioDeDatosEnReplayOVersionAntiguaNoModificaAsignaciones()
    {
        using var app = new DisponibilidadTestApp(); using var cliente = app.ClientePara("cliente"); Persona(app, "824716953");
        var reserva = await Crear(app, cliente); var anterior = Datos(app, reserva, "824716953");
        var ruta = $"/api/reservas/{reserva}/beneficiarios";
        (await cliente.PutAsJsonAsync(ruta, anterior)).EnsureSuccessStatusCode();
        var body = JsonSerializer.SerializeToElement(anterior);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PutAsJsonAsync(ruta, new { idOperacion = Guid.NewGuid(), version = body.GetProperty("version").GetGuid(), asignaciones = body.GetProperty("asignaciones") })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await cliente.PutAsJsonAsync(ruta, new { idOperacion = body.GetProperty("idOperacion").GetGuid(), version = body.GetProperty("version").GetGuid(), asignaciones = new[] { new { lineaId = Linea(app), numeroCliente = "999999999" } } })).StatusCode);
    }

    private static Guid Persona(DisponibilidadTestApp app, string numero, bool menor = false, bool ajeno = false)
    {
        var id = Guid.NewGuid(); app.Modificar(db => {
            db.PerfilesUsuario.Single(p => p.Id == PerfilesFactory.ClienteId).Nombre = "Participante";
            db.Set<ClientePersona>().Add(new ClientePersona { Id = id, NumeroCliente = numero,
                UsuarioId = menor ? null : PerfilesFactory.ClienteId, TutorUsuarioId = menor ? (ajeno ? PerfilesFactory.AdminId : PerfilesFactory.ClienteId) : null,
                NombreMenor = menor ? "Participante" : null, Nacimiento = menor ? new(2014, 1, 1) : new(2000, 1, 1), CreadoEnUtc = app.Reloj.Ahora.UtcDateTime });
        }); return id;
    }
    private static Guid Linea(DisponibilidadTestApp app) => app.Leer(db => db.LineasTiro.Single(l => l.Numero == 1).Id);
    private static async Task<Guid> Crear(DisponibilidadTestApp app, HttpClient c, bool menor = false)
    {
        var apartado = Guid.NewGuid(); var id = Guid.NewGuid();
        (await c.PostAsJsonAsync("/api/apartados", new { idOperacion = apartado, paqueteId = app.PaqueteId, fecha = "2026-11-20", hora = "13:00:00", lineas = new[] { Linea(app) } })).EnsureSuccessStatusCode();
        (await c.PostAsJsonAsync("/api/reservas", new { idOperacion = id, aceptaReglamento = true, apartadoId = apartado, participantes = new[] { new {
            lineaId = Linea(app), nombre = "Participante", nacimiento = menor ? "2014-01-01" : "2000-01-01", tutorNombre = menor ? "Participante" : null, tutorNacimiento = menor ? "2000-01-01" : null
        } } })).EnsureSuccessStatusCode(); return id;
    }
    private static object Datos(DisponibilidadTestApp app, Guid id, string numero) => new {
        idOperacion = Guid.NewGuid(), version = app.Leer(db => db.ReservasWeb.Single(r => r.Id == id).VersionBeneficiarios),
        asignaciones = new[] { new { lineaId = Linea(app), numeroCliente = numero } }
    };
}
