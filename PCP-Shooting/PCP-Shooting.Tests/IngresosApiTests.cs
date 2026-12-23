using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class IngresosApiTests
{
    [Fact]
    public async Task PagoYExtrasSeSeparanPorDiaYEntorno()
    {
        using var factory = new PerfilesFactory();
        using var admin = factory.CrearCliente("admin");
        using var cliente = factory.CrearCliente("cliente");
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync("/api/reportes/ingresos")).StatusCode);
        var dia = new DateTime(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        var reserva = new ReservaWeb { UsuarioId = PerfilesFactory.ClienteId, CodigoPaquete = "A", NombrePaquete = "A",
            IncluyeMarkdown = "Texto", SolicitudHash = "hash", ZonaHoraria = "UTC", InicioUtc = dia.AddDays(13),
            PagoConfirmadoEnUtc = dia, Total = 100 };
        reserva.Pagos.Add(new PagoReserva { Importe = 100, EsPrueba = true, Estado = EstadoPago.Confirmado, ConfirmadoEnUtc = dia });
        reserva.Participantes.Add(new ParticipanteReserva { Nombre = "Cliente", Extras =
        {
            new ExtraReserva { EnClub = true, Precio = 10, Cantidad = 2, CreadoEnUtc = dia.AddDays(1) },
            new ExtraReserva { EnClub = false, Precio = 15, Cantidad = 1, CreadoEnUtc = dia }
        } });
        db.Add(reserva);
        db.Add(new PagoEvento { Importe = 30, Entorno = EntornoClip.Production, Estado = EstadoPago.Confirmado, ConfirmadoEnUtc = dia });
        db.Add(new PagoCartaq { Importe = 40, Entorno = EntornoClip.Sandbox, Estado = EstadoPago.Confirmado, ConfirmadoEnUtc = dia });
        db.Add(new OrdenAlimentos { ImporteConfirmado = 50, PagoConfirmadoEnUtc = dia, NombreRecogida = "Juan", SolicitudHash = "orden" });
        db.Add(new Pago { Importe = 60, Estado = EstadoPago.Confirmado, EsMercadoPago = true, ConfirmadoEnUtc = dia });
        await db.SaveChangesAsync();
        const string rango = "?desdeUtc=2026-12-23T00:00:00Z&hastaUtc=2026-12-24T00:00:00Z";
        const string ruta = "/api/reportes/reservas";
        var pago = await admin.GetFromJsonAsync<JsonElement>(ruta + rango + "&fecha=Pago");
        Assert.Equal(100, pago.GetProperty("importeConfirmado").GetDecimal());
        Assert.Equal(0, pago.GetProperty("importeExtrasClub").GetDecimal());
        var otro = await admin.GetFromJsonAsync<JsonElement>(ruta + "?fecha=Pago&desdeUtc=2026-12-24T00:00:00Z");
        Assert.Equal(0, otro.GetProperty("importeConfirmado").GetDecimal());
        Assert.Equal(20, otro.GetProperty("importeExtrasClub").GetDecimal());
        Assert.Equal(120, (await admin.GetFromJsonAsync<JsonElement>(ruta)).GetProperty("importeConfirmado").GetDecimal());
        var total = await admin.GetFromJsonAsync<JsonElement>("/api/reportes/ingresos" + rango);
        Assert.Equal(80, total.GetProperty("importeConfirmado").GetDecimal());
        Assert.Equal(140, total.GetProperty("importeSandbox").GetDecimal());
        Assert.Equal(60, total.GetProperty("importeSinClasificar").GetDecimal());
    }
}
