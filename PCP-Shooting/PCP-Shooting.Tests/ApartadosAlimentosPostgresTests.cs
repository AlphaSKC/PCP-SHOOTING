using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ApartadosAlimentosPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionYEntregaUsanApartadoPropioSinConsumirElDeOtraOrden()
    {
        using var origen=new OperacionesFactory(fixture);
        using var app=origen.WithWebHostBuilder(b=>b.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{["Alimentos:OrdenesHabilitadas"]="true",["Alimentos:PagoEnLinea"]="false"})));
        using var admin=app.CreateClient(); admin.DefaultRequestHeaders.Add("X-Usuario-Prueba",OperacionesFactory.AdminId.ToString());
        using var cliente=app.CreateClient(); cliente.DefaultRequestHeaders.Add("X-Usuario-Prueba",OperacionesFactory.ClienteId.ToString());
        Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync("/api/usuarios/yo")).StatusCode);
        var producto=Guid.NewGuid(); var anterior=OrdenesAlimentosReporteTests.Orden(OperacionesFactory.AdminId,OperacionesFactory.ClienteId,producto,1,false);
        await using(var db=fixture.CrearContext())
        {
            Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            db.Add(new Producto{Id=producto,Sku="APARTADO-PG",Nombre="Agua",Categoria=CategoriaProducto.Alimento,EsVendible=true,Activo=true,Precio=25m});
            db.Add(new MovimientoInventario{Id=Guid.NewGuid(),ProductoId=producto,Tipo=TipoMovimientoInventario.Entrada,VariacionCantidad=2,RegistradoEnUtc=DateTime.UtcNow}); db.Add(anterior); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"DetallesOrdenAlimentos\" DROP COLUMN \"CantidadApartada\"; CREATE INDEX \"IX_DetallesOrdenAlimentos_ProductoId\" ON \"DetallesOrdenAlimentos\"(\"ProductoId\")");
            foreach(var cmd in db.GetService<IMigrationsSqlGenerator>().Generate(new ApartadosInventarioAlimentos().UpOperations,db.Model)) await db.Database.ExecuteSqlRawAsync(cmd.CommandText);
            Assert.Equal(0,(await db.Set<DetalleOrdenAlimentos>().SingleAsync()).CantidadApartada);
        }
        var ids=new[]{Guid.NewGuid(),Guid.NewGuid()};
        foreach(var id in ids)
        {
            var datos=new{idOperacion=id,partidas=new[]{new{productoId=producto,cantidad=1}}};
            await Leer(await cliente.PostAsJsonAsync("/api/ordenes-alimentos",datos)); await Leer(await cliente.PostAsJsonAsync("/api/ordenes-alimentos",datos));
        }
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync($"/api/administracion/ordenes-alimentos/{anterior.Id}/estado",new{idOperacion=Guid.NewGuid(),version=anterior.Version,estado="EnPreparacion"})).StatusCode);
        var ruta=$"/api/administracion/ordenes-alimentos/{ids[0]}";
        var orden=await admin.GetFromJsonAsync<JsonElement>(ruta);
        foreach(var estado in new[]{"EnPreparacion","Listo"}) orden=await Leer(await admin.PostAsJsonAsync(ruta+"/estado",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),estado}));
        orden=await Leer(await admin.PostAsJsonAsync(ruta+"/cobro",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),metodo="Tarjeta",referencia="PRUEBA",importe=25m}));
        var entrega=new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid()};
        await Leer(await admin.PostAsJsonAsync(ruta+"/entrega",entrega)); await Leer(await admin.PostAsJsonAsync(ruta+"/entrega",entrega));
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync($"/api/inventario/{producto}/movimientos",new{idOperacion=Guid.NewGuid(),tipo=1,variacionCantidad=-1,motivo="Salida"})).StatusCode);
        var inventario=await admin.GetFromJsonAsync<JsonElement>("/api/inventario"); var p=Assert.Single(inventario.GetProperty("elementos").EnumerateArray());
        Assert.Equal(1,p.GetProperty("existencia").GetInt64());Assert.Equal(1,p.GetProperty("apartada").GetInt64());Assert.Equal(0,p.GetProperty("disponible").GetInt64());
        var carta=await admin.GetFromJsonAsync<JsonElement>("/api/alimentos/APARTADO-PG");Assert.Equal(0,carta.GetProperty("existencia").GetInt64());
        await using(var db=fixture.CrearContext())
        {
            Assert.Single(await db.MovimientosInventario.Where(m=>m.DetalleOrdenAlimentosId!=null).ToListAsync());
            Assert.Equal(1,await db.Set<DetalleOrdenAlimentos>().SumAsync(d=>d.CantidadApartada));
            Assert.True(await db.EventosAuditoria.AnyAsync(e=>e.Entidad==nameof(DetalleOrdenAlimentos) && e.Campos.Contains("CantidadApartada")));
        }
    }
    private static async Task<JsonElement> Leer(HttpResponseMessage r)
    {Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());return await r.Content.ReadFromJsonAsync<JsonElement>();}
}
