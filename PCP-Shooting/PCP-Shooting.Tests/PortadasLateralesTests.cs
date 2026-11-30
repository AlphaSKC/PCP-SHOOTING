using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class PortadasLateralesTests
{
    internal const string Ruta="/api/administracion/portadas";
    internal static async Task<HttpResponseMessage> Subir(HttpClient c,Guid op,string pagina="tienda",bool lateral=true,byte[]? bytes=null)
    {
        using var form=new MultipartFormDataContent(); form.Add(new StringContent(op.ToString()),"idOperacion");
        var archivo=new ByteArrayContent(bytes??ImagenesTests.Png); archivo.Headers.ContentType=new("image/png"); form.Add(archivo,"archivo","foto.png");
        return await c.PostAsync($"{Ruta}/{pagina}/"+(lateral?"imagen-lateral":"imagen"),form);
    }
    [Fact]
    public async Task LateralSinFondoReintentaConservaCompatibilidadYSeQuitaConVersion()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin"); using var publico=app.Cliente(null);
        var op=Guid.NewGuid(); var r=await Subir(admin,op); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var imagen=await r.Content.ReadFromJsonAsync<JsonElement>(); var url=imagen.GetProperty("imagenLateralUrl").GetString();
        Assert.Contains("portadas/tienda/lateral/",url); Assert.Equal(HttpStatusCode.OK,(await Subir(admin,op)).StatusCode); Assert.Equal(1,app.Storage.Intentos);
        Assert.Equal(HttpStatusCode.Conflict,(await Subir(admin,op,lateral:false)).StatusCode);
        var p=Assert.Single((await publico.GetFromJsonAsync<JsonElement>("/api/portadas")).EnumerateArray());
        Assert.False(p.GetProperty("activa").GetBoolean()); Assert.Equal(JsonValueKind.Null,p.GetProperty("imagenUrl").ValueKind);
        Assert.Equal(url,p.GetProperty("imagenLateralUrl").GetString()); Assert.False(p.TryGetProperty("version",out _));
        r=await admin.PutAsJsonAsync(Ruta+"/tienda",PortadasApiTests.Datos(imagen.GetProperty("version").GetGuid())); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        p=await r.Content.ReadFromJsonAsync<JsonElement>(); Assert.Equal(url,p.GetProperty("imagenLateralUrl").GetString());
        r=await admin.PutAsJsonAsync(Ruta+"/tienda",new{activa=true,imagenUrl="/img/hero-tirador.webp",imagenLateralUrl=(string?)null,version=p.GetProperty("version").GetGuid()});
        Assert.Equal(HttpStatusCode.OK,r.StatusCode); p=await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null,p.GetProperty("imagenLateralUrl").ValueKind); Assert.True(p.GetProperty("activa").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict,(await Subir(admin,op)).StatusCode); Assert.Equal(1,app.Storage.Intentos);
    }

    [Fact]
    public async Task FalloDelFondoInicialNoImpideConfigurarSoloLateral()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        var principal=Guid.NewGuid(); app.Storage.Fallar=true;
        Assert.Equal(HttpStatusCode.BadGateway,(await Subir(admin,principal,lateral:false)).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await Subir(admin,Guid.NewGuid())).StatusCode);
        var portada=Assert.Single((await admin.GetFromJsonAsync<JsonElement>(Ruta)).EnumerateArray());
        Assert.False(portada.GetProperty("activa").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict,(await Subir(admin,principal,lateral:false)).StatusCode);
    }

    [Theory]
    [InlineData("cliente",HttpStatusCode.Forbidden)]
    [InlineData("recepcion",HttpStatusCode.Forbidden)]
    [InlineData("inactivo",HttpStatusCode.Forbidden)]
    [InlineData(null,HttpStatusCode.Unauthorized)]
    public async Task LateralExigeAdministrador(string? actor,HttpStatusCode esperado)
    {
        using var app=new ContenidoImagenesApiTests.App(); using var c=app.Cliente(actor);
        Assert.Equal(esperado,(await Subir(c,Guid.NewGuid())).StatusCode); Assert.Equal(0,app.Storage.Intentos);
    }

    [Fact]
    public async Task CambioLateralNoModificaFondoYReservaFallidaNoPisaEdicion()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        var r=await admin.PutAsJsonAsync(Ruta+"/tienda",PortadasApiTests.Datos()); var inicial=await r.Content.ReadFromJsonAsync<JsonElement>();
        var op=Guid.NewGuid(); app.Storage.Fallar=true; Assert.Equal(HttpStatusCode.BadGateway,(await Subir(admin,op)).StatusCode);
        r=await admin.PutAsJsonAsync(Ruta+"/tienda",new{activa=true,imagenUrl="/img/otro.webp",imagenLateralUrl="/img/lateral.webp",version=inicial.GetProperty("version").GetGuid()});
        Assert.Equal(HttpStatusCode.OK,r.StatusCode); Assert.Equal(HttpStatusCode.Conflict,(await Subir(admin,op)).StatusCode);
        var nueva=Guid.NewGuid(); r=await Subir(admin,nueva); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var p=Assert.Single((await admin.GetFromJsonAsync<JsonElement>(Ruta)).EnumerateArray());
        Assert.Equal("/img/otro.webp",p.GetProperty("imagenUrl").GetString()); Assert.True(p.GetProperty("activa").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict,(await Subir(admin,nueva,"inicio")).StatusCode);
        r=await admin.PutAsJsonAsync(Ruta+"/tienda",new{activa=true,imagenUrl="/img/otro.webp",imagenLateralUrl="https://ajeno.test/foto.jpg",version=p.GetProperty("version").GetGuid()});
        Assert.Equal(HttpStatusCode.BadRequest,r.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await Subir(admin,Guid.NewGuid(),"blog")).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await Subir(admin,Guid.NewGuid(),"contacto")).StatusCode);
    }

    [Theory]
    [InlineData(8388608,HttpStatusCode.OK)]
    [InlineData(8388609,HttpStatusCode.RequestEntityTooLarge)]
    public async Task LateralRespetaOchoMib(int longitud,HttpStatusCode esperado)
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        var contenido=new byte[longitud]; ImagenesTests.Png.CopyTo(contenido,0);
        Array.Copy(ImagenesTests.Png,ImagenesTests.Png.Length-12,contenido,longitud-12,12);
        Assert.Equal(esperado,(await Subir(admin,Guid.NewGuid(),bytes:contenido)).StatusCode);
    }
}
