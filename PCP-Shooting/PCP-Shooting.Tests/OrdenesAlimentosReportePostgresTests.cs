using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class OrdenesAlimentosReportePostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task ConsultaRealFiltraPartidasHistoricasYSumaSinMultiplicarOrdenNiPagina()
    {
        using var app=new OperacionesFactory(fixture); using var admin=app.Cliente(OperacionesFactory.AdminId);
        Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync("/api/usuarios/yo")).StatusCode);
        var a=Guid.NewGuid(); var b=Guid.NewGuid(); int auditoria;
        await using(var db=fixture.CrearContext())
        {
            db.AddRange(new Producto{Id=a,Sku="BEBIDA-F27",Nombre="Nombre nuevo",Categoria=CategoriaProducto.Alimento,Activo=false,Precio=999m},
                new Producto{Id=b,Sku="OTRO-F27",Nombre="Otro alimento",Categoria=CategoriaProducto.Alimento});
            var cobrada=OrdenesAlimentosReporteTests.Orden(OperacionesFactory.AdminId,OperacionesFactory.ClienteId,a,2,true);
            cobrada.Detalles.Add(new(){Id=Guid.NewGuid(),ProductoId=b,Sku="OTRO-HIST",Nombre="Snack histórico",Cantidad=2,PrecioUnitario=5m});
            cobrada.Total+=10m; cobrada.ImporteConfirmado=cobrada.Total;
            db.AddRange(cobrada,OrdenesAlimentosReporteTests.Orden(OperacionesFactory.AdminId,null,a,3,true,true),OrdenesAlimentosReporteTests.Orden(OperacionesFactory.AdminId,OperacionesFactory.ClienteId,a,1,false));
            await db.SaveChangesAsync(); auditoria=await db.EventosAuditoria.CountAsync();
        }
        var ruta=OrdenesAlimentosReporteTests.Ruta;
        var r=await admin.GetAsync(ruta+"?tamanoPagina=1"); Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());
        var datos=await r.Content.ReadFromJsonAsync<JsonElement>(); Assert.Equal(4,datos.GetProperty("datos").GetProperty("total").GetInt32());
        Assert.Equal(61.25m,datos.GetProperty("importeConfirmado").GetDecimal()); Assert.Equal(30.75m,datos.GetProperty("importeEntregado").GetDecimal()); Assert.Equal(10.25m,datos.GetProperty("importePendiente").GetDecimal());
        datos=await admin.GetFromJsonAsync<JsonElement>(ruta+"?productoId="+a);
        Assert.Equal(51.25m,datos.GetProperty("importeConfirmado").GetDecimal()); Assert.Equal(3,datos.GetProperty("datos").GetProperty("total").GetInt32());
        datos=await admin.GetFromJsonAsync<JsonElement>(ruta+"?usuarioId="+OperacionesFactory.ClienteId+"&pagada=true&metodoCobro=Tarjeta&estado=Listo");
        Assert.Equal(2,datos.GetProperty("datos").GetProperty("total").GetInt32()); Assert.Equal(30.5m,datos.GetProperty("importeConfirmado").GetDecimal());
        datos=await admin.GetFromJsonAsync<JsonElement>(ruta+"?fecha=Cobro&desdeUtc=2026-12-02T12:00:00Z&hastaUtc=2026-12-02T13:00:00Z");
        Assert.Equal(3,datos.GetProperty("datos").GetProperty("total").GetInt32());
        datos=await admin.GetFromJsonAsync<JsonElement>(ruta+"?fecha=Entrega&desdeUtc=2026-12-02T13:00:00Z&hastaUtc=2026-12-02T14:00:00Z");
        var entrega=Assert.Single(datos.GetProperty("datos").GetProperty("elementos").EnumerateArray()); Assert.Equal(JsonValueKind.Null,entrega.GetProperty("clienteId").ValueKind);
        Assert.Equal("=Bebida, histórica",entrega.GetProperty("nombreProducto").GetString()); Assert.Equal(10.25m,entrega.GetProperty("precioUnitario").GetDecimal());
        datos=await admin.GetFromJsonAsync<JsonElement>(ruta+"?fecha=Cobro&hastaUtc=2026-12-02T12:00:00Z"); Assert.Equal(0,datos.GetProperty("datos").GetProperty("total").GetInt32());
        var csv=await admin.GetStringAsync(ruta+"?formato=csv&pagina=999&tamanoPagina=1"); Assert.Equal(5,csv.TrimEnd().Split("\r\n").Length); Assert.Contains("'=Bebida, histórica",csv); Assert.DoesNotContain("Nombre nuevo",csv);
        await using(var db=fixture.CrearContext()) { Assert.Equal(auditoria,await db.EventosAuditoria.CountAsync()); Assert.Empty(await db.MovimientosInventario.ToListAsync()); }
    }
}
