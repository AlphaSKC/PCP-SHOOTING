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

public sealed class SubcategoriasTiendaPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task ProvisionRealTieneIndicesPorAmbitoYControlPrivado()
    {
        await using var db=fixture.CrearContext();
        Assert.True(await db.Database.SqlQueryRaw<bool>("""
            SELECT EXISTS(SELECT 1 FROM pg_indexes WHERE schemaname='public' AND indexname='IX_CategoriasTienda_Slug'
                AND indexdef LIKE '%UNIQUE%' AND indexdef LIKE '%IS NULL%')
                AND EXISTS(SELECT 1 FROM pg_indexes WHERE schemaname='public' AND indexname='IX_CategoriasTienda_CategoriaPadreId_Slug'
                AND indexdef LIKE '%UNIQUE%' AND indexdef LIKE '%IS NOT NULL%') AS "Value"
            """).SingleAsync());
        Assert.True(await db.Database.SqlQueryRaw<bool>("""
            SELECT c.relrowsecurity AND NOT has_table_privilege('anon',c.oid,'SELECT')
                AND NOT has_table_privilege('authenticated',c.oid,'SELECT') AS "Value"
            FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='public' AND c.relname='ControlJerarquiaTienda'
            """).SingleAsync());
        Assert.True(await db.Database.SqlQueryRaw<bool>("SELECT count(*)=1 AND min(\"Revision\")>=0 AS \"Value\" FROM public.\"ControlJerarquiaTienda\"").SingleAsync());
    }

    [PostgresFact]
    public async Task MigracionRaicesTiposLecturasRealesYRestriccionesDeHoja()
    {
        await using(var db=fixture.CrearContext())
        {
            Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE "CategoriasTienda" DROP COLUMN "CategoriaPadreId";
                CREATE UNIQUE INDEX "IX_CategoriasTienda_Slug" ON "CategoriasTienda"("Slug");
                """);
            // Inserción con SQL anterior al campo nuevo, igual que una API antigua durante el despliegue.
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"CategoriasTienda\" (\"Id\",\"Nombre\",\"Slug\",\"Orden\",\"Activa\",\"Version\",\"ActualizadoEnUtc\") VALUES ({Guid.NewGuid()},'Existente','existente',0,true,{Guid.NewGuid()},{DateTime.UtcNow})");
            foreach(var cmd in db.GetService<IMigrationsSqlGenerator>().Generate(new SubcategoriasTienda().UpOperations,db.Model)) await db.Database.ExecuteSqlRawAsync(cmd.CommandText);
            Assert.Null((await db.Set<CategoriaTienda>().SingleAsync()).CategoriaPadreId);
        }
        using var app=new OperacionesFactory(fixture); using var admin=app.Cliente(OperacionesFactory.AdminId);
        var a=await SubcategoriasTiendaTests.Crear(admin,"decorativos"); var b=await SubcategoriasTiendaTests.Crear(admin,"ropa");
        var padre=a.GetProperty("id").GetGuid(); var otro=b.GetProperty("id").GetGuid();
        var hija=await SubcategoriasTiendaTests.Crear(admin,"coleccion",padre); await SubcategoriasTiendaTests.Crear(admin,"coleccion",otro);
        var idHija=hija.GetProperty("id").GetGuid();
        var r=await admin.PostAsJsonAsync("/api/productos",new{sku="DECO-F28-PG",nombre="Objeto decorativo",categoria=3,esVendible=true,precio=25m,categoriaTiendaId=idHija});
        Assert.Equal(HttpStatusCode.OK,r.StatusCode); var productoId=(await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var pagina=await admin.GetFromJsonAsync<JsonElement>("/api/productos?categoriaTienda=decorativos&subcategoria=coleccion");
        Assert.Equal(1,pagina.GetProperty("total").GetInt32());
        Assert.Equal(padre,pagina.GetProperty("elementos")[0].GetProperty("categoriaTienda").GetProperty("padre").GetProperty("id").GetGuid());
        Assert.Equal(padre,(await admin.GetFromJsonAsync<JsonElement>("/api/productos/DECO-F28-PG")).GetProperty("categoriaTienda").GetProperty("padre").GetProperty("id").GetGuid());
        var categorias=await admin.GetFromJsonAsync<JsonElement>("/api/tienda/categorias");
        Assert.Equal(1,categorias.EnumerateArray().Single(c=>c.GetProperty("id").GetGuid()==padre).GetProperty("cantidadProductos").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict,(await admin.DeleteAsync(SubcategoriasTiendaTests.Ruta+"/"+padre)).StatusCode);
        // También SQL directo del servidor queda protegido, fuera de los validadores del servicio.
        await using(var db=fixture.CrearContext())
        {
            var producto=await db.Productos.SingleAsync(p=>p.Id==productoId); producto.CategoriaTiendaId=padre;
            var ex=await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());
            Assert.Equal("CK_CategoriaTienda_Hoja",Assert.IsType<Npgsql.PostgresException>(ex.InnerException).ConstraintName);
        }
        await using(var db=fixture.CrearContext())
        {
            db.Set<CategoriaTienda>().Add(new CategoriaTienda{Id=Guid.NewGuid(),Nombre="Nieta",Slug="nieta",CategoriaPadreId=idHija,Version=Guid.NewGuid(),ActualizadoEnUtc=DateTime.UtcNow});
            var ex=await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());
            Assert.Equal("CK_CategoriaTienda_Jerarquia",Assert.IsType<Npgsql.PostgresException>(ex.InnerException).ConstraintName);
        }
        Assert.Equal(HttpStatusCode.OK,(await admin.PutAsJsonAsync(SubcategoriasTiendaTests.Ruta+"/"+padre,SubcategoriasTiendaTests.Datos("decorativos",version:a.GetProperty("version").GetGuid(),activa:false))).StatusCode);
        Assert.Equal(0,(await admin.GetFromJsonAsync<JsonElement>("/api/productos?categoriaTienda=decorativos&subcategoria=coleccion")).GetProperty("total").GetInt32());
        Assert.Equal(1,(await admin.GetFromJsonAsync<JsonElement>("/api/administracion/productos?categoriaTienda=decorativos&subcategoria=coleccion")).GetProperty("total").GetInt32());
        await using(var db=fixture.CrearContext())
            Assert.Contains(await db.EventosAuditoria.ToListAsync(),e=>e.Entidad=="CategoriaTienda" && e.ActorId==OperacionesFactory.AdminId && e.Accion=="Added");
    }
}
