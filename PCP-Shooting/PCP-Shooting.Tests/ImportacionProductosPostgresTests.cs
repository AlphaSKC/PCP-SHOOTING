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

public sealed class ImportacionProductosPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task LoteRealConJerarquiaOpcionesReintentoYAjustesSeRevierteCompletoAnteFallo()
    {
        using var app=new OperacionesFactory(fixture); using var admin=app.Cliente(OperacionesFactory.AdminId);
        var padre=Guid.NewGuid(); var existente=Guid.NewGuid();
        await using(var db=fixture.CrearContext())
        {
            Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            // El fixture crea el modelo actual; aplicar el DDL propio de migraciones también en este esquema.
            await db.Database.ExecuteSqlRawAsync(SubcategoriasTienda.ProteccionJerarquia);
            await db.Database.ExecuteSqlRawAsync(OpcionesProductos.ProteccionSku);
            await db.Database.ExecuteSqlRawAsync("DROP TABLE \"LotesImportacionProductos\"");
            foreach(var cmd in db.GetService<IMigrationsSqlGenerator>().Generate(new ImportacionMasivaProductos().UpOperations,db.Model)) await db.Database.ExecuteSqlRawAsync(cmd.CommandText);
            db.Add(new CategoriaTienda{Id=padre,Nombre="Adornos lote",Slug="adornos-lote",Activa=true,Version=Guid.NewGuid(),ActualizadoEnUtc=DateTime.UtcNow});
            db.Add(new Producto{Id=existente,Sku="PG-LOTE-EXISTENTE",Nombre="Adorno antiguo",Categoria=CategoriaProducto.ReplicaDecorativa,CategoriaTiendaId=padre,Precio=10m,EsVendible=true,ImagenUrl="https://ejemplo.test/existente.png"});
            await db.SaveChangesAsync();
        }
        var datos=new object[]{
            new{sku="PG-LOTE-EXISTENTE",nombre="Adorno editado",categoria="adornos-lote",subcategoria="Colección",existencia=3},
            new{sku="PG-LOTE-NUEVO",nombre="Ropa",categoriaProducto=2,categoria="Ropa lote",subcategoria="Casual",marca="Marca importada PG",nombreOpcion="Talla",opciones=new[]{new{sku="PG-LOTE-S",valor="S",precio=50m,existencia=4},new{sku="PG-LOTE-M",valor="M",precio=60m,existencia=2}}}
        };
        var preview=await admin.PostAsJsonAsync(ImportacionProductosTests.Ruta,datos);
        Assert.Equal(HttpStatusCode.OK,preview.StatusCode); Assert.True((await preview.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("valido").GetBoolean());
        await using(var db=fixture.CrearContext()) Assert.False(await db.Productos.AnyAsync(p=>p.Sku=="PG-LOTE-NUEVO"));
        // Fallo al insertar el último saldo: las fases previas ya intentaron guardar categorías/productos/opciones.
        await using(var db=fixture.CrearContext())
            await db.Database.ExecuteSqlRawAsync("""
                CREATE FUNCTION pcp_fallar_importacion_prueba() RETURNS trigger LANGUAGE plpgsql AS $fn$
                BEGIN RAISE EXCEPTION 'Fallo simulado' USING ERRCODE='23514'; END $fn$;
                CREATE TRIGGER pcp_fallar_importacion_prueba BEFORE INSERT ON "MovimientosInventario"
                    FOR EACH ROW EXECUTE FUNCTION pcp_fallar_importacion_prueba();
                """);
        var key=Guid.NewGuid(); admin.DefaultRequestHeaders.Add("Idempotency-Key",key.ToString());
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(ImportacionProductosTests.Ruta+"?soloValidar=false",datos)).StatusCode);
        await using(var db=fixture.CrearContext())
        {
            var p=await db.Productos.SingleAsync(p=>p.Id==existente); Assert.Equal(padre,p.CategoriaTiendaId); Assert.Equal("Adorno antiguo",p.Nombre);
            Assert.False(await db.Productos.AnyAsync(p=>p.Sku=="PG-LOTE-NUEVO"));
            Assert.False(await db.MarcasAliadas.AnyAsync(m=>m.Nombre=="Marca importada PG"));
            Assert.False(await db.Set<CategoriaTienda>().AnyAsync(c=>c.CategoriaPadreId==padre));
            Assert.False(await db.Set<LoteImportacionProductos>().AnyAsync(l=>l.Id==key));
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER pcp_fallar_importacion_prueba ON \"MovimientosInventario\"; DROP FUNCTION pcp_fallar_importacion_prueba()");
        }
        var aplicado=await admin.PostAsJsonAsync(ImportacionProductosTests.Ruta+"?soloValidar=false",datos);
        Assert.True(aplicado.IsSuccessStatusCode,await aplicado.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync(ImportacionProductosTests.Ruta+"?soloValidar=false",datos)).StatusCode);
        await using(var db=fixture.CrearContext())
        {
            var p=await db.Productos.SingleAsync(p=>p.Id==existente); Assert.NotEqual(padre,p.CategoriaTiendaId); Assert.Equal("https://ejemplo.test/existente.png",p.ImagenUrl);
            var nuevo=await db.Productos.Include(p=>p.Opciones).SingleAsync(p=>p.Sku=="PG-LOTE-NUEVO"); Assert.Equal(2,nuevo.Opciones.Count);
            Assert.Equal(3,await db.MovimientosInventario.CountAsync(m=>m.ProductoId==existente || m.ProductoId==nuevo.Id));
            Assert.Equal(9,await db.MovimientosInventario.Where(m=>m.ProductoId==existente || m.ProductoId==nuevo.Id).SumAsync(m=>m.VariacionCantidad));
            Assert.False((await db.MarcasAliadas.SingleAsync(m=>m.Nombre=="Marca importada PG")).VisibleEnCarrusel);
            Assert.True(await db.EventosAuditoria.AnyAsync(e=>e.Entidad==nameof(LoteImportacionProductos) && e.ActorId==OperacionesFactory.AdminId));
        }
    }

    [PostgresFact]
    public async Task ProvisionRealMantieneRecibosPrivados()
    {
        await using var db=fixture.CrearContext();
        Assert.True(await db.Database.SqlQueryRaw<bool>("""
            SELECT c.relrowsecurity AND NOT has_table_privilege('anon',c.oid,'SELECT')
                AND NOT has_table_privilege('authenticated',c.oid,'SELECT') AS "Value"
            FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname='public' AND c.relname='LotesImportacionProductos'
            """).SingleAsync());
    }
}
