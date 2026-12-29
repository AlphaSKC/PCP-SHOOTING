using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class EstadoOrdenesAlimentosTests
{
    [Theory]
    [InlineData(false,null)]
    [InlineData(true,null)]
    [InlineData(false,"cliente")]
    [InlineData(true,"cliente")]
    [InlineData(false,"recepcion")]
    [InlineData(true,"admin")]
    public async Task LecturaPublicaReflejaConfiguracionSinCrearOrdenesNiMovimientos(bool habilitada,string? actor)
    {
        using var app=new ContenidoImagenesApiTests.App(habilitada); using var c=app.Cliente(actor);
        if(actor is null) c.DefaultRequestHeaders.Authorization=null;
        using var scope=app.Services.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        var ordenes=await db.Set<PCP_Shooting.Persistence.Models.OrdenAlimentos>().CountAsync();
        var movimientos=await db.MovimientosInventario.CountAsync(); var auditoria=await db.EventosAuditoria.CountAsync();
        var r=await c.GetAsync("/api/ordenes-alimentos/estado"); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var json=await r.Content.ReadFromJsonAsync<JsonElement>(); Assert.False(json.GetProperty("pagoEnLinea").GetBoolean());
        Assert.Equal(habilitada,json.GetProperty("habilitadas").GetBoolean()); Assert.True(r.Headers.CacheControl?.NoStore);
        Assert.Equal(ordenes,await db.Set<PCP_Shooting.Persistence.Models.OrdenAlimentos>().CountAsync());
        Assert.Equal(movimientos,await db.MovimientosInventario.CountAsync()); Assert.Equal(auditoria,await db.EventosAuditoria.CountAsync());
    }
}
