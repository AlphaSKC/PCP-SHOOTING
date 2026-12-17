using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class CartaqHistorialTests
{
    [Fact]
    public async Task IdentificaEntornoHistoricoSoloConLaEvidenciaDeClipSinSumarloAlReporte()
    {
        using var app = new MercadoPagoApiTests.AppPago();
        using var admin = app.Cliente("admin");
        var pedido = Guid.NewGuid();
        var remoto = Guid.NewGuid();
        var pago = Guid.NewGuid();
        app.Leer(db =>
        {
            db.Add(new Pedido { Id = pedido, UsuarioId = PerfilesFactory.ClienteId, CreadoEnUtc = DateTime.UtcNow });
            db.Add(new Pago { Id = pago, PedidoId = pedido, Importe = 100, Estado = EstadoPago.Confirmado, EsClip = true,
                ConfirmadoEnUtc = DateTime.UtcNow, ReferenciaExterna = "clip:" + remoto });
            db.Add(new MembresiaCartaq { Id = Guid.NewGuid(), UsuarioId = PerfilesFactory.ClienteId, PagoId = pago,
                InicioVigencia = new(2026, 12, 15), FinVigenciaExclusivo = new(2027, 12, 15) });
            db.Add(new IntentoPagoClip { Id = Guid.NewGuid(), Entorno = EntornoClip.Sandbox, UsuarioId = PerfilesFactory.ClienteId,
                PedidoId = pedido, PaymentId = remoto, Importe = 100, Estado = EstadoIntentoClip.Aprobado, SolicitudHash = "fixture" });
            return db.SaveChanges();
        });
        var reporte = await admin.GetFromJsonAsync<JsonElement>("/api/reportes/cartaq?entorno=Sandbox");
        var fila = Assert.Single(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());
        Assert.Equal("Sandbox", fila.GetProperty("entorno").GetString());
        Assert.Equal("Historica", fila.GetProperty("origen").GetString());
        Assert.Equal(0m, reporte.GetProperty("importeConfirmadoSandbox").GetDecimal());
    }

    [Fact]
    public async Task UneOrigenesYSeparaImportesConfirmadosPorEntornoSinContarTienda()
    {
        using var app = new MercadoPagoApiTests.AppPago();
        using var admin = app.Cliente("admin");
        using var cliente = app.Cliente("cliente");
        using var recepcion = app.Cliente("recepcion");
        var adulto = Guid.NewGuid();
        var menor = Guid.NewGuid();
        var membresia = Guid.NewGuid();
        var regularizacion = Guid.NewGuid();
        var pedido = Guid.NewGuid();
        var pago = Guid.NewGuid();
        var fecha = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        app.Leer(db =>
        {
            db.Add(new ClientePersona { Id = adulto, NumeroCliente = "812345678", UsuarioId = PerfilesFactory.ClienteId, Activo = true });
            db.Add(new ClientePersona { Id = menor, NumeroCliente = "912345678", TutorUsuarioId = PerfilesFactory.ClienteId, NombreMenor = "Beneficiario", Activo = true });
            db.Add(new Pedido { Id = pedido, UsuarioId = PerfilesFactory.ClienteId, CreadoEnUtc = fecha });
            db.Add(new Pago { Id = pago, PedidoId = pedido, Importe = 5000m, Estado = EstadoPago.Confirmado, ConfirmadoEnUtc = fecha });
            db.Add(new MembresiaCartaq { Id = membresia, UsuarioId = PerfilesFactory.ClienteId, PagoId = pago, InicioVigencia = new(2026, 12, 15), FinVigenciaExclusivo = new(2027, 12, 15) });
            db.Add(new RegularizacionCartaq { Id = regularizacion, MembresiaAnteriorId = membresia, ClientePersonaId = adulto, Entorno = EntornoClip.Production });
            void Agregar(Guid beneficiario, Guid usuario, EntornoClip entorno, EstadoPago estado, decimal importe)
            {
                var id = Guid.NewGuid();
                db.Add(new ContratacionCartaq { Id = id, ClientePersonaId = beneficiario, UsuarioId = usuario, Entorno = entorno,
                    Estado = beneficiario == adulto ? EstadoContratacionCartaq.Activada : EstadoContratacionCartaq.PagadaPendienteActivacion,
                    InicioPropuesto = new(2026, 12, 15), FinPropuestoExclusivo = new(2027, 12, 15),
                    CreadoEnUtc = fecha, Total = importe, RegularizacionCartaqId = beneficiario == adulto ? regularizacion : null });
                db.Add(new PagoCartaq { Id = Guid.NewGuid(), ContratacionId = id, Entorno = entorno, Estado = estado,
                    Importe = importe, ConfirmadoEnUtc = estado == EstadoPago.Confirmado ? fecha : null });
            }
            Agregar(adulto, PerfilesFactory.ClienteId, EntornoClip.Production, EstadoPago.Confirmado, 9000m);
            Agregar(menor, PerfilesFactory.ClienteId, EntornoClip.Sandbox, EstadoPago.Confirmado, 12000m);
            Agregar(menor, PerfilesFactory.ClienteId, EntornoClip.Production, EstadoPago.Rechazado, 12000m);
            return db.SaveChanges();
        });

        const string reporte = "/api/reportes/cartaq";
        Assert.Equal(HttpStatusCode.Forbidden, (await recepcion.GetAsync(reporte)).StatusCode);
        var pagina = await admin.GetFromJsonAsync<JsonElement>(reporte + "?tamanoPagina=1");
        Assert.Equal(9000m, pagina.GetProperty("importeConfirmadoProduction").GetDecimal());
        Assert.Equal(12000m, pagina.GetProperty("importeConfirmadoSandbox").GetDecimal());
        Assert.Equal(4, pagina.GetProperty("datos").GetProperty("total").GetInt32());
        var historial = await cliente.GetFromJsonAsync<JsonElement>("/api/cartaq/historial");
        var filas = historial.GetProperty("elementos").EnumerateArray().ToArray();
        var anterior = Assert.Single(filas, f => f.GetProperty("origen").GetString() == "Historica");
        Assert.Equal(pedido, anterior.GetProperty("pedidoId").GetGuid());
        Assert.Equal(JsonValueKind.Null, anterior.GetProperty("entorno").ValueKind);
        Assert.True(anterior.GetProperty("regularizadaEnProduction").GetBoolean());
        Assert.Equal(membresia, Assert.Single(filas, f => f.GetProperty("origen").GetString() == "ContratacionV1" &&
            f.GetProperty("beneficiarioId").GetGuid() == adulto).GetProperty("membresiaAnteriorId").GetGuid());
        Assert.Equal(2, filas.Count(f => f.GetProperty("beneficiarioId").GetGuid() == menor));
        Assert.All(filas.Where(f => f.GetProperty("beneficiarioId").GetGuid() == menor),
            f => Assert.Equal(JsonValueKind.Null, f.GetProperty("inicioVigencia").ValueKind));
        var ajeno = await recepcion.GetFromJsonAsync<JsonElement>("/api/cartaq/historial?beneficiarioId=" + adulto);
        Assert.Empty(ajeno.GetProperty("elementos").EnumerateArray());
        var csv = await admin.GetStringAsync(reporte + "?origen=Historica&formato=csv");
        Assert.Contains(pedido.ToString(), csv, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("12000", csv);
    }
}
