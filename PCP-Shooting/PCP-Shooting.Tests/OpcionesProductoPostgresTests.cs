using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class OpcionesProductoPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task ProvisionRealTieneSkuCompartidoYTablasPrivadas()
    {
        await using var db=fixture.CrearContext();
        Assert.Equal(2,await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname='public' AND c.relname IN ('OpcionesProducto','SkuCatalogo') AND c.relrowsecurity
                AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
            """).SingleAsync());
        Assert.False(await db.Database.SqlQueryRaw<bool>("""
            SELECT EXISTS(SELECT 1 FROM public."Productos" p WHERE NOT EXISTS(SELECT 1 FROM public."SkuCatalogo" s
                WHERE s."Sku"=p."Sku" AND s."Entidad"='Producto' AND s."EntidadId"=p."Id"))
                OR EXISTS(SELECT 1 FROM public."OpcionesProducto" o WHERE NOT EXISTS(SELECT 1 FROM public."SkuCatalogo" s
                WHERE s."Sku"=o."Sku" AND s."Entidad"='Opcion' AND s."EntidadId"=o."Id")) AS "Value"
            """).SingleAsync());
    }

    [PostgresFact]
    public async Task MigracionSkuGlobalLecturasPrecioSnapshotYPagoConStockReal()
    {
        await using(var db=fixture.CrearContext())
        {
            Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE "DetallesPedido" DROP COLUMN "OpcionId", DROP COLUMN "OpcionSku", DROP COLUMN "OpcionValor", DROP COLUMN "NombreOpcion";
                ALTER TABLE "MovimientosInventario" DROP COLUMN "OpcionId";
                DROP TABLE "OpcionesProducto";
                ALTER TABLE "Productos" DROP COLUMN "NombreOpcion", DROP COLUMN "VersionOpciones";
                CREATE INDEX "IX_DetallesPedido_ProductoId" ON "DetallesPedido"("ProductoId");
                """);
            foreach(var cmd in db.GetService<IMigrationsSqlGenerator>().Generate(new OpcionesProductos().UpOperations,db.Model))
                await db.Database.ExecuteSqlRawAsync(cmd.CommandText);
        }
        using var app=new OperacionesFactory(fixture); using var admin=app.Cliente(OperacionesFactory.AdminId); using var cliente=app.Cliente(OperacionesFactory.ClienteId);
        var id=Guid.NewGuid(); await using(var db=fixture.CrearContext())
        {
            db.Productos.Add(new Producto{Id=id,Sku=id.ToString(),Nombre="Adorno inerte",Categoria=CategoriaProducto.ReplicaDecorativa,EsVendible=true,Precio=10m}); await db.SaveChangesAsync();
        }
        var datos=await Leer(await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",new{nombreOpcion="Acabado",opciones=new[]{new{sku="DECO-PG-A",valor="Mate",precio=25m}}}));
        var opcion=datos.GetProperty("opciones")[0].GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync($"/api/inventario/{id}/movimientos",new{idOperacion=Guid.NewGuid(),opcionId=opcion,tipo=0,variacionCantidad=3,motivo="Carga"})).StatusCode);
        foreach(var ruta in new[]{"/api/productos?precioMinimo=24&busqueda=DECO-PG-A","/api/administracion/productos"})
        {
            var pagina=await admin.GetFromJsonAsync<JsonElement>(ruta); var p=Assert.Single(pagina.GetProperty("elementos").EnumerateArray());
            Assert.Equal(opcion,p.GetProperty("opciones")[0].GetProperty("id").GetGuid());
        }
        var ficha=await cliente.GetFromJsonAsync<JsonElement>($"/api/productos/{id}"); Assert.Equal(25m,ficha.GetProperty("precio").GetDecimal());
        var pedido=Guid.NewGuid();
        await Leer(await cliente.PostAsJsonAsync("/api/pedidos",new{idOperacion=pedido,partidas=new[]{new{productoId=id,opcionId=opcion,cantidad=2}}}));
        var pago=Guid.NewGuid(); await Leer(await admin.PostAsJsonAsync($"/api/pedidos/{pedido}/pagos",new{idOperacion=pago,referenciaExterna=pago.ToString()}));
        await Leer(await admin.PostAsync($"/api/pagos/{pago}/confirmacion",null)); await Leer(await admin.PostAsync($"/api/pagos/{pago}/confirmacion",null));
        var inventario=await admin.GetFromJsonAsync<JsonElement>($"/api/inventario/{id}/opciones"); Assert.Equal(1,inventario[0].GetProperty("existencia").GetInt64());
        var detalle=await cliente.GetFromJsonAsync<JsonElement>($"/api/pedidos/{pedido}"); Assert.Equal("DECO-PG-A",detalle.GetProperty("detalles")[0].GetProperty("opcionSku").GetString());
        var reporte=await admin.GetFromJsonAsync<JsonElement>("/api/reportes/pedidos?busqueda=DECO-PG-A");
        Assert.Equal(1,reporte.GetProperty("datos").GetProperty("total").GetInt32());
        Assert.Contains("Mate",reporte.GetProperty("datos").GetProperty("elementos")[0].GetProperty("productos")[0].GetString());
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync($"/api/productos/{id}/opciones",new{version=datos.GetProperty("version").GetGuid(),nombreOpcion=(string?)null,opciones=Array.Empty<object>()})).StatusCode);
        await using(var db=fixture.CrearContext())
        {
            db.Productos.Add(new Producto{Id=Guid.NewGuid(),Sku="DECO-PG-A",Nombre="Duplicado"});
            var error=await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync()); Assert.Equal("23505",Assert.IsType<Npgsql.PostgresException>(error.InnerException).SqlState);
        }
        await using(var db=fixture.CrearContext())
        {
            Assert.Single(await db.MovimientosInventario.Where(m=>m.OpcionId==opcion && m.DetallePedidoId!=null).ToListAsync());
            Assert.Contains(await db.EventosAuditoria.ToListAsync(),e=>e.Entidad=="OpcionProducto" && e.ActorId==OperacionesFactory.AdminId);
            Assert.True(await db.Database.SqlQueryRaw<bool>("""
                SELECT c.relrowsecurity AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT') AS "Value"
                FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname=current_schema() AND c.relname='OpcionesProducto'
                """).SingleAsync());
        }
        await using(var db=fixture.CrearContext())
        {
            var ajeno=Guid.NewGuid(); db.Productos.Add(new Producto{Id=ajeno,Sku=ajeno.ToString(),Nombre="Otra decoración"});
            db.MovimientosInventario.Add(new MovimientoInventario{Id=Guid.NewGuid(),ProductoId=ajeno,OpcionId=opcion,Tipo=TipoMovimientoInventario.Entrada,VariacionCantidad=1,RegistradoEnUtc=DateTime.UtcNow});
            var error=await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync()); Assert.Equal("23503",Assert.IsType<Npgsql.PostgresException>(error.InnerException).SqlState);
        }
        var temporal=Guid.NewGuid();
        await using(var db=fixture.CrearContext()) { db.Productos.Add(new Producto{Id=temporal,Sku=temporal.ToString(),Nombre="Decoración creada por error",Categoria=CategoriaProducto.ReplicaDecorativa}); await db.SaveChangesAsync(); }
        await Leer(await admin.PutAsJsonAsync($"/api/productos/{temporal}/opciones",new{nombreOpcion="Acabado",opciones=new[]{new{sku="DEC-LIBERABLE",valor="Mate",precio=20m}}}));
        Assert.Equal(HttpStatusCode.NoContent,(await admin.DeleteAsync($"/api/productos/{temporal}")).StatusCode);
        await using(var db=fixture.CrearContext())
        {
            Assert.False(await db.Set<OpcionProducto>().AnyAsync(o=>o.ProductoId==temporal));
            db.Productos.Add(new Producto{Id=Guid.NewGuid(),Sku="DEC-LIBERABLE",Nombre="SKU disponible de nuevo"}); await db.SaveChangesAsync();
        }
    }
    private static async Task<JsonElement> Leer(HttpResponseMessage respuesta)
    { Assert.Equal(HttpStatusCode.OK,respuesta.StatusCode); return await respuesta.Content.ReadFromJsonAsync<JsonElement>(); }
}
