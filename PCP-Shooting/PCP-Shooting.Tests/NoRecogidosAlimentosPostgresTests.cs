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

public sealed class NoRecogidosAlimentosPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionCierreMixtoAtomicoPagoHistorialYReporteEnPostgres()
    {
        using var origen=new OperacionesFactory(fixture);using var app=origen.WithWebHostBuilder(b=>b.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{["Alimentos:OrdenesHabilitadas"]="true",["Alimentos:PagoEnLinea"]="false"})));
        using var admin=app.CreateClient();admin.DefaultRequestHeaders.Add("X-Usuario-Prueba",OperacionesFactory.AdminId.ToString());
        var a=Guid.NewGuid();var b=Guid.NewGuid();var id=Guid.NewGuid();
        await admin.GetAsync("/api/usuarios/yo");
        await using(var db=fixture.CrearContext())
        {
            foreach(var p in new[]{a,b})
            {db.Add(new Producto{Id=p,Sku=p.ToString(),Nombre="Bebida",Categoria=CategoriaProducto.Alimento,EsVendible=true,Activo=true,Precio=25m});db.Add(new MovimientoInventario{Id=Guid.NewGuid(),ProductoId=p,Tipo=TipoMovimientoInventario.Entrada,VariacionCantidad=p==a?4:2,RegistradoEnUtc=DateTime.UtcNow});}
            await db.SaveChangesAsync();
        }
        var orden=await Leer(await admin.PostAsJsonAsync("/api/ordenes-alimentos",new{idOperacion=id,partidas=new[]{new{productoId=a,cantidad=3},new{productoId=b,cantidad=1}}}));
        await Leer(await admin.PostAsJsonAsync("/api/ordenes-alimentos",new{idOperacion=Guid.NewGuid(),partidas=new[]{new{productoId=a,cantidad=1}}}));
        await using(var db=fixture.CrearContext())
        {
            Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE "OrdenesAlimentos" DROP COLUMN "MotivoNoRecogido",DROP COLUMN "NoRecogidoEnUtc",DROP COLUMN "ResueltoPorId";
                ALTER TABLE "DetallesOrdenAlimentos" DROP COLUMN "CantidadMerma",DROP COLUMN "CantidadReintegrada";
                """);
            foreach(var cmd in db.GetService<IMigrationsSqlGenerator>().Generate(new NoRecogidosAlimentos().UpOperations,db.Model))await db.Database.ExecuteSqlRawAsync(cmd.CommandText);
            Assert.Equal(5,await db.Set<DetalleOrdenAlimentos>().SumAsync(d=>d.CantidadApartada));Assert.Equal(0,await db.Set<DetalleOrdenAlimentos>().SumAsync(d=>d.CantidadMerma));
        }
        var ruta=$"/api/administracion/ordenes-alimentos/{id}";
        foreach(var estado in new[]{"EnPreparacion","Listo"})orden=await Leer(await admin.PostAsJsonAsync(ruta+"/estado",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),estado}));
        orden=await Leer(await admin.PostAsJsonAsync(ruta+"/cobro",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),metodo="Tarjeta",referencia="PRUEBA",importe=100m}));
        var partidas=orden.GetProperty("partidas").EnumerateArray().Select(p=>new{detalleId=p.GetProperty("id").GetGuid(),cantidadMerma=p.GetProperty("productoId").GetGuid()==a?1:0,cantidadReintegrada=p.GetProperty("productoId").GetGuid()==a?2:1}).ToArray();
        var op=Guid.NewGuid();var datos=new{idOperacion=op,version=orden.GetProperty("version").GetGuid(),motivo="No acudió",partidas};
        await using(var db=fixture.CrearContext())await db.Database.ExecuteSqlRawAsync("""
            CREATE FUNCTION pcp_fallo_merma_prueba() RETURNS trigger LANGUAGE plpgsql AS $fn$
            BEGIN RAISE EXCEPTION 'Fallo simulado' USING ERRCODE='23505'; END $fn$;
            CREATE TRIGGER pcp_fallo_merma_prueba BEFORE INSERT ON "MovimientosInventario" FOR EACH ROW EXECUTE FUNCTION pcp_fallo_merma_prueba();
            """);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(ruta+"/no-recogido",datos)).StatusCode);
        await using(var db=fixture.CrearContext())
        {
            Assert.Equal(5,await db.Set<DetalleOrdenAlimentos>().SumAsync(d=>d.CantidadApartada));Assert.False(await db.Set<OperacionOrdenAlimentos>().AnyAsync(o=>o.Id==op));
            Assert.Equal(EstadoOrdenAlimentos.Listo,(await db.Set<OrdenAlimentos>().SingleAsync(o=>o.Id==id)).Estado);
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER pcp_fallo_merma_prueba ON \"MovimientosInventario\";DROP FUNCTION pcp_fallo_merma_prueba()");
        }
        orden=await Leer(await admin.PostAsJsonAsync(ruta+"/no-recogido",datos));await Leer(await admin.PostAsJsonAsync(ruta+"/no-recogido",datos));
        Assert.Equal("NoRecogido",orden.GetProperty("estado").GetString());Assert.Equal(100m,orden.GetProperty("importeConfirmado").GetDecimal());Assert.Equal(OperacionesFactory.AdminId,orden.GetProperty("resueltoPorId").GetGuid());
        var reporte=await admin.GetFromJsonAsync<JsonElement>("/api/reportes/ordenes-alimentos?fecha=NoRecogido");
        Assert.Equal(100m,reporte.GetProperty("importeConfirmado").GetDecimal());Assert.Equal(0m,reporte.GetProperty("importePendiente").GetDecimal());Assert.Equal(1,reporte.GetProperty("unidadesMerma").GetInt64());Assert.Equal(3,reporte.GetProperty("unidadesReintegradas").GetInt64());
        await using(var db=fixture.CrearContext())
        {
            Assert.Equal(3,await db.MovimientosInventario.Where(m=>m.ProductoId==a).SumAsync(m=>m.VariacionCantidad));Assert.Equal(2,await db.MovimientosInventario.Where(m=>m.ProductoId==b).SumAsync(m=>m.VariacionCantidad));
            Assert.Equal(1,await db.Set<DetalleOrdenAlimentos>().SumAsync(d=>d.CantidadApartada));Assert.Single(await db.MovimientosInventario.Where(m=>m.DetalleOrdenAlimentosId!=null).ToListAsync());
            Assert.True(await db.EventosAuditoria.AnyAsync(e=>e.EntidadId==id && e.ActorId==OperacionesFactory.AdminId && e.Campos.Contains("NoRecogidoEnUtc")));
            var d=await db.Set<DetalleOrdenAlimentos>().FirstAsync(d=>d.OrdenId==id);d.CantidadReintegrada=99;
            var ex=await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());Assert.Equal("CK_DetalleAlimentos_Resolucion",Assert.IsType<Npgsql.PostgresException>(ex.InnerException).ConstraintName);
        }
    }
    private static async Task<JsonElement> Leer(HttpResponseMessage r){Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());return await r.Content.ReadFromJsonAsync<JsonElement>();}
}
