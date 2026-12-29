using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class RolBarraPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionAsignacionYPermisosOperativosConAuditoriaEnPostgres()
    {
        using var origen=new OperacionesFactory(fixture);using var app=origen.WithWebHostBuilder(b=>b.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{["Alimentos:OrdenesHabilitadas"]="true",["Alimentos:PagoEnLinea"]="false"})));
        using var admin=app.CreateClient();admin.DefaultRequestHeaders.Add("X-Usuario-Prueba",OperacionesFactory.AdminId.ToString());
        using var barra=app.CreateClient();barra.DefaultRequestHeaders.Add("X-Usuario-Prueba",OperacionesFactory.OtroId.ToString());
        await admin.GetAsync("/api/usuarios/yo");var producto=Guid.NewGuid();
        await using(var db=fixture.CrearContext())
        {
            Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
            db.Add(new PerfilUsuario{Id=Guid.NewGuid(),Nombre="Recepción previa",Rol=RolUsuario.Recepcion});
            db.Add(new Producto{Id=producto,Sku="BAR-PG",Nombre="Bebida",Categoria=CategoriaProducto.Alimento,EsVendible=true,Activo=true,Precio=25m});
            db.Add(new MovimientoInventario{Id=Guid.NewGuid(),ProductoId=producto,Tipo=TipoMovimientoInventario.Entrada,VariacionCantidad=2,RegistradoEnUtc=DateTime.UtcNow});await db.SaveChangesAsync();
            var roles=await db.PerfilesUsuario.AsNoTracking().OrderBy(p=>p.Id).Select(p=>p.Rol).ToListAsync();
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"PerfilesUsuario\" DROP CONSTRAINT \"CK_Perfil_Rol\";ALTER TABLE \"PerfilesUsuario\" ADD CONSTRAINT \"CK_Perfil_Rol\" CHECK (\"Rol\" IN (0,1,2))");
            foreach(var cmd in db.GetService<IMigrationsSqlGenerator>().Generate(new RolBarraAlimentos().UpOperations,db.Model))await db.Database.ExecuteSqlRawAsync(cmd.CommandText);
            Assert.Equal(roles,await db.PerfilesUsuario.AsNoTracking().OrderBy(p=>p.Id).Select(p=>p.Rol).ToListAsync());
        }
        var r=await admin.PatchAsJsonAsync($"/api/perfiles/{OperacionesFactory.OtroId}/acceso",new{rol="Barra",activo=true});Assert.Equal(HttpStatusCode.OK,r.StatusCode);Assert.Equal("Barra",(await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("rol").GetString());
        var id=Guid.NewGuid();var datos=new{idOperacion=id,partidas=new[]{new{productoId=producto,cantidad=1}}};
        var orden=await Leer(await admin.PostAsJsonAsync("/api/ordenes-alimentos",datos));var ruta=$"/api/administracion/ordenes-alimentos/{id}";
        Assert.Equal(HttpStatusCode.OK,(await barra.GetAsync("/api/administracion/ordenes-alimentos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await barra.PostAsJsonAsync("/api/administracion/ordenes-alimentos",new{idOperacion=Guid.NewGuid(),nombreRecogida="Visita",partidas=datos.partidas})).StatusCode);
        foreach(var estado in new[]{"EnPreparacion","Listo"})orden=await Leer(await barra.PostAsJsonAsync(ruta+"/estado",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),estado}));
        var cobro=new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),metodo="Tarjeta",referencia="TICKET PRIVADO",importe=25m};
        Assert.Equal(HttpStatusCode.Forbidden,(await barra.PostAsJsonAsync(ruta+"/cobro",cobro)).StatusCode);
        orden=await Leer(await admin.PostAsJsonAsync(ruta+"/cobro",cobro));var vista=await barra.GetFromJsonAsync<JsonElement>(ruta);Assert.Equal(JsonValueKind.Null,vista.GetProperty("referenciaCobro").ValueKind);
        var entrega=new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid()};await Leer(await barra.PostAsJsonAsync(ruta+"/entrega",entrega));await Leer(await barra.PostAsJsonAsync(ruta+"/entrega",entrega));
        var segunda=Guid.NewGuid();orden=await Leer(await admin.PostAsJsonAsync("/api/ordenes-alimentos",new{idOperacion=segunda,partidas=datos.partidas}));
        await Leer(await barra.PostAsJsonAsync($"/api/administracion/ordenes-alimentos/{segunda}/no-recogido",new{idOperacion=Guid.NewGuid(),version=orden.GetProperty("version").GetGuid(),motivo="No acudió",partidas=new[]{new{detalleId=orden.GetProperty("partidas")[0].GetProperty("id").GetGuid(),cantidadMerma=0,cantidadReintegrada=1}}}));
        foreach(var consulta in new[]{"/api/perfiles","/api/administracion/pedidos","/api/inventario","/api/reportes/ordenes-alimentos"})Assert.Equal(HttpStatusCode.Forbidden,(await barra.GetAsync(consulta)).StatusCode);
        await using(var db=fixture.CrearContext())
        {
            Assert.Equal(OperacionesFactory.OtroId,(await db.Set<OrdenAlimentos>().SingleAsync(o=>o.Id==segunda)).ResueltoPorId);
            Assert.Equal(1,await db.MovimientosInventario.Where(m=>m.ProductoId==producto).SumAsync(m=>m.VariacionCantidad));
            Assert.True(await db.EventosAuditoria.AnyAsync(e=>e.ActorId==OperacionesFactory.OtroId && e.Entidad==nameof(OperacionOrdenAlimentos)));
        }
        Assert.Equal(HttpStatusCode.OK,(await admin.PatchAsJsonAsync($"/api/perfiles/{OperacionesFactory.OtroId}/acceso",new{rol="Barra",activo=false})).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await barra.GetAsync(ruta)).StatusCode);
    }
    private static async Task<JsonElement> Leer(HttpResponseMessage r){Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());return await r.Content.ReadFromJsonAsync<JsonElement>();}
}
