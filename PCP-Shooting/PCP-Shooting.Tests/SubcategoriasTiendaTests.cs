using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class SubcategoriasTiendaTests
{
    internal const string Ruta="/api/administracion/tienda/categorias";
    internal static object Datos(string slug,Guid? padre=null,Guid? version=null,bool activa=true)=>
        new{nombre=slug,slug,categoriaPadreId=padre,version,activa,orden=0};

    [Fact]
    public async Task TiposConMismoSlugEnPadresDistintosFiltranSinMezclarYHeredanOcultacion()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        var a=await Crear(admin,"decorativos"); var b=await Crear(admin,"ropa");
        var padre=a.GetProperty("id").GetGuid(); var otro=b.GetProperty("id").GetGuid();
        var hija=await Crear(admin,"coleccion",padre); var hijaOtra=await Crear(admin,"coleccion",otro);
        var idHija=hija.GetProperty("id").GetGuid(); var idOtra=hijaOtra.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync("/api/productos",new{sku="DEC-01",nombre="Objeto decorativo",categoria=3,esVendible=true,precio=25m,categoriaTiendaId=idHija})).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync("/api/productos",new{sku="ROP-01",nombre="Playera",categoria=2,esVendible=true,precio=30m,categoriaTiendaId=idOtra})).StatusCode);
        var pagina=await admin.GetFromJsonAsync<JsonElement>("/api/productos?categoriaTienda=decorativos&subcategoria=coleccion");
        var producto=Assert.Single(pagina.GetProperty("elementos").EnumerateArray());
        Assert.Equal("DEC-01",producto.GetProperty("sku").GetString());
        Assert.Equal("decorativos",producto.GetProperty("categoriaTienda").GetProperty("padre").GetProperty("slug").GetString());
        Assert.Equal(1,(await admin.GetFromJsonAsync<JsonElement>("/api/productos?categoriaTienda=decorativos")).GetProperty("total").GetInt32());
        var categorias=await admin.GetFromJsonAsync<JsonElement>("/api/tienda/categorias");
        Assert.Equal(1,categorias.EnumerateArray().Single(c=>c.GetProperty("id").GetGuid()==padre).GetProperty("cantidadProductos").GetInt32());
        Assert.Equal(HttpStatusCode.OK,(await admin.PutAsJsonAsync(Ruta+"/"+padre,Datos("decorativos",version:a.GetProperty("version").GetGuid(),activa:false))).StatusCode);
        categorias=await admin.GetFromJsonAsync<JsonElement>("/api/tienda/categorias");
        Assert.DoesNotContain(categorias.EnumerateArray(),c=>c.GetProperty("id").GetGuid()==idHija);
        Assert.Equal(0,(await admin.GetFromJsonAsync<JsonElement>("/api/productos?categoriaTienda=decorativos&subcategoria=coleccion")).GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.GetAsync("/api/productos?subcategoria=coleccion")).StatusCode);
        var privada=await admin.GetFromJsonAsync<JsonElement>(Ruta);
        var oculta=privada.EnumerateArray().Single(c=>c.GetProperty("id").GetGuid()==idHija);
        Assert.True(oculta.GetProperty("activa").GetBoolean()); Assert.False(oculta.GetProperty("visible").GetBoolean());
        Assert.Equal(1,(await admin.GetFromJsonAsync<JsonElement>("/api/administracion/productos?categoriaTienda=decorativos&subcategoria=coleccion")).GetProperty("total").GetInt32());
        Assert.Equal(JsonValueKind.Null,(await admin.GetFromJsonAsync<JsonElement>("/api/productos/DEC-01")).GetProperty("categoriaTienda").ValueKind);
    }

    [Fact]
    public async Task RechazaNietasCiclosPadresConProductosYProductosEnRamas()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        var raiz=await Crear(admin,"decorativos"); var otra=await Crear(admin,"ropa"); var a=raiz.GetProperty("id").GetGuid(); var b=otra.GetProperty("id").GetGuid();
        var hija=await Crear(admin,"coleccion",a); var h=hija.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync(Ruta,Datos("nieta",h))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(Ruta,Datos("coleccion",a))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync(Ruta,Datos("inexistente",Guid.NewGuid()))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PutAsJsonAsync(Ruta+"/"+h,Datos("coleccion",h,hija.GetProperty("version").GetGuid()))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync(Ruta+"/"+a,Datos("decorativos",b,raiz.GetProperty("version").GetGuid()))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.DeleteAsync(Ruta+"/"+a)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync("/api/productos",new{sku="EN-RAMA",nombre="Adorno",categoria=3,esVendible=true,precio=25m,categoriaTiendaId=a})).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync("/api/productos",new{sku="EN-HOJA",nombre="Playera",categoria=2,esVendible=true,precio=25m,categoriaTiendaId=b})).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(Ruta,Datos("tipo",b))).StatusCode);
    }

    [Fact]
    public async Task PutAnteriorSinCampoPadreLoConservaYReparentarRespetaSlugsYVersiones()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        var raiz=await Crear(admin,"decorativos"); var a=raiz.GetProperty("id").GetGuid(); var hija=await Crear(admin,"coleccion",a); var h=hija.GetProperty("id").GetGuid();
        var r=await admin.PutAsJsonAsync(Ruta+"/"+h,new{nombre="Colección editada",slug="coleccion",activa=true,version=hija.GetProperty("version").GetGuid()});
        Assert.Equal(HttpStatusCode.OK,r.StatusCode); hija=await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(a,hija.GetProperty("categoriaPadreId").GetGuid());
        var version=hija.GetProperty("version").GetGuid();
        await Crear(admin,"coleccion");
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync(Ruta+"/"+h,Datos("coleccion",version:version))).StatusCode);
        r=await admin.PutAsJsonAsync(Ruta+"/"+h,Datos("nueva-raiz",version:version));
        Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        Assert.Equal(JsonValueKind.Null,(await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("categoriaPadreId").ValueKind);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync(Ruta+"/"+h,Datos("otra",version:version))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await admin.DeleteAsync(Ruta+"/"+a)).StatusCode);
    }

    internal static async Task<JsonElement> Crear(HttpClient admin,string slug,Guid? padre=null)
    {
        var respuesta=await admin.PostAsJsonAsync(Ruta,Datos(slug,padre));
        Assert.Equal(HttpStatusCode.Created,respuesta.StatusCode); return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }
}
