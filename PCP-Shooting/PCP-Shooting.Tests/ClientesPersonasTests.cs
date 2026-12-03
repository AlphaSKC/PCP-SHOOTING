using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ClientesPersonasTests
{
    [Fact]
    public async Task ReintentoAlCumplirDieciochoConservaReciboYMatricula()
    {
        var reloj=new RelojDisponibilidad(new DateTimeOffset(2026,12,3,4,59,0,TimeSpan.Zero));
        using var app=new ContenidoImagenesApiTests.App(configurar:s=>{s.RemoveAll<TimeProvider>();s.AddSingleton<TimeProvider>(reloj);});using var c=app.Cliente("cliente");await Propio(c);
        var datos=new{idOperacion=Guid.NewGuid(),nombre="Menor",nacimiento="2008-12-03"};var r=await c.PostAsJsonAsync(Ruta+"/yo/menores",datos);Assert.Equal(HttpStatusCode.Created,r.StatusCode);var primera=await r.Content.ReadFromJsonAsync<JsonElement>();
        reloj.Ahora=reloj.Ahora.AddMinutes(2);r=await c.PostAsJsonAsync(Ruta+"/yo/menores",datos);Assert.Equal(HttpStatusCode.Created,r.StatusCode);Assert.Equal(primera.GetRawText(),(await r.Content.ReadFromJsonAsync<JsonElement>()).GetRawText());
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync(Ruta+"/yo/menores",new{idOperacion=Guid.NewGuid(),datos.nombre,datos.nacimiento})).StatusCode);
    }
    private sealed class MatriculasRepetidas : IMatriculasClientes
    {
        private readonly Queue<string> numeros=new(["123456789","123456789","987654321"]);
        public string Generar()=>numeros.Dequeue();
    }
    [Fact]
    public async Task ColisionDeMatriculaGeneraOtraSinDuplicarPersona()
    {
        using var app=new ContenidoImagenesApiTests.App(configurar:s=>{s.RemoveAll<IMatriculasClientes>();s.AddSingleton<IMatriculasClientes,MatriculasRepetidas>();});using var c=app.Cliente("cliente");
        var adulto=await Propio(c);var r=await c.PostAsJsonAsync(Ruta+"/yo/menores",new{idOperacion=Guid.NewGuid(),nombre="Menor",nacimiento="2020-01-01"});Assert.Equal(HttpStatusCode.Created,r.StatusCode);
        var menor=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal("123456789",adulto.GetProperty("numeroCliente").GetString());Assert.Equal("987654321",menor.GetProperty("numeroCliente").GetString());
    }

    [Fact]
    public async Task RecepcionAsisteATutorPeroNoPuedeInventarTutorSinDatosAdultos()
    {
        using var app=new ContenidoImagenesApiTests.App();using var recepcion=app.Cliente("recepcion");using var tutor=app.Cliente("cliente");var ruta=Ruta+"/administracion/tutores/"+PerfilesFactory.ClienteId+"/menores";
        var datos=new{idOperacion=Guid.NewGuid(),nombre="Menor asistido",nacimiento="2020-01-01"};Assert.Equal(HttpStatusCode.Conflict,(await recepcion.PostAsJsonAsync(ruta,datos)).StatusCode);
        await Propio(tutor);var r=await recepcion.PostAsJsonAsync(ruta,datos);Assert.Equal(HttpStatusCode.Created,r.StatusCode);var menor=await r.Content.ReadFromJsonAsync<JsonElement>();var id=menor.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK,(await tutor.GetAsync(Ruta+"/yo/menores/"+id)).StatusCode);
        var lista=await recepcion.GetFromJsonAsync<JsonElement>(ruta+"?pagina=999&tamanoPagina=1");Assert.Equal(1,lista.GetProperty("total").GetInt32());Assert.Empty(lista.GetProperty("elementos").EnumerateArray());
        Assert.Equal(HttpStatusCode.Forbidden,(await tutor.GetAsync(ruta)).StatusCode);
        using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();db.PerfilesUsuario.Single(p=>p.Id==PerfilesFactory.ClienteId).Activo=false;db.SaveChanges();}
        Assert.Equal(HttpStatusCode.NotFound,(await recepcion.GetAsync(Ruta+"/beneficiarios/"+menor.GetProperty("numeroCliente").GetString())).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await recepcion.PutAsJsonAsync(Ruta+"/administracion/menores/"+id,new{idOperacion=Guid.NewGuid(),version=menor.GetProperty("version").GetGuid(),nombre="Cambio",datos.nacimiento,activo=true})).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await tutor.GetAsync(Ruta+"/yo/menores")).StatusCode);
    }

    [Theory]
    [InlineData("2020-01-01")]
    [InlineData("2030-01-01")]
    [InlineData(null)]
    public async Task DatosPropiosRequierenNacimientoAdulto(string? nacimiento)
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente("cliente");Assert.Equal(HttpStatusCode.BadRequest,(await c.PutAsJsonAsync(Ruta+"/yo",new{idOperacion=Guid.NewGuid(),nacimiento})).StatusCode);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("012345678")]
    [InlineData("1234567890")]
    [InlineData("ABCDEFGHI")]
    public async Task RechazaMatriculaInvalida(string numero)
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente("cliente");Assert.Equal(HttpStatusCode.BadRequest,(await c.GetAsync(Ruta+"/beneficiarios/"+numero)).StatusCode);
    }

    internal const string Ruta="/api/clientes";
    internal static async Task<JsonElement> Propio(HttpClient c,string nacimiento="1990-01-01")
    {
        var anterior=await c.GetAsync(Ruta+"/yo");Guid? version=anterior.IsSuccessStatusCode?(await anterior.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetGuid():null;
        var r=await c.PutAsJsonAsync(Ruta+"/yo",new{idOperacion=Guid.NewGuid(),version,nacimiento});Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());return await r.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task AdultoYMenorTienenMatriculasPropiasPermanentesYSinCuentaExtra()
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente("cliente");
        var adulto=await Propio(c);Assert.Matches("^[1-9][0-9]{8}$",adulto.GetProperty("numeroCliente").GetString()!);
        var body=new{idOperacion=Guid.NewGuid(),nombre="  Menor prueba  ",nacimiento="2020-06-01"};var r=await c.PostAsJsonAsync(Ruta+"/yo/menores",body);Assert.Equal(HttpStatusCode.Created,r.StatusCode);var menor=await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Menor",menor.GetProperty("tipo").GetString());Assert.Equal("Menor prueba",menor.GetProperty("nombre").GetString());Assert.Equal(PerfilesFactory.ClienteId,menor.GetProperty("tutorUsuarioId").GetGuid());Assert.Equal(JsonValueKind.Null,menor.GetProperty("usuarioId").ValueKind);
        Assert.Matches("^[1-9][0-9]{8}$",menor.GetProperty("numeroCliente").GetString()!);Assert.NotEqual(adulto.GetProperty("numeroCliente").GetString(),menor.GetProperty("numeroCliente").GetString());
        r=await c.PostAsJsonAsync(Ruta+"/yo/menores",body);Assert.Equal(HttpStatusCode.Created,r.StatusCode);Assert.Equal(menor.GetRawText(),(await r.Content.ReadFromJsonAsync<JsonElement>()).GetRawText());
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync(Ruta+"/yo/menores",new{body.idOperacion,nombre="Otro",body.nacimiento})).StatusCode);
        var id=menor.GetProperty("id").GetGuid();var editar=new{idOperacion=Guid.NewGuid(),version=menor.GetProperty("version").GetGuid(),nombre="Nombre corregido",nacimiento=body.nacimiento,activo=false};
        r=await c.PutAsJsonAsync(Ruta+"/yo/menores/"+id,editar);Assert.Equal(HttpStatusCode.OK,r.StatusCode);var editado=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(menor.GetProperty("numeroCliente").GetString(),editado.GetProperty("numeroCliente").GetString());Assert.False(editado.GetProperty("activo").GetBoolean());
        Assert.Equal(HttpStatusCode.OK,(await c.PutAsJsonAsync(Ruta+"/yo/menores/"+id,editar)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await c.PutAsJsonAsync(Ruta+"/yo/menores/"+id,new{idOperacion=Guid.NewGuid(),editar.version,editar.nombre,editar.nacimiento,activo=true})).StatusCode);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();Assert.Equal(4,db.PerfilesUsuario.Count());Assert.False(db.PerfilesUsuario.Any(p=>p.Id==id));
        var perfil=await c.GetFromJsonAsync<JsonElement>("/api/perfiles/yo");Assert.Equal(adulto.GetProperty("numeroCliente").GetString(),perfil.GetProperty("numeroCliente").GetString());
        r=await c.PostAsJsonAsync(Ruta+"/yo/menores",body);Assert.Equal(menor.GetRawText(),(await r.Content.ReadFromJsonAsync<JsonElement>()).GetRawText());
    }

    [Fact]
    public async Task MatriculaNoDaAccesoALosDatosDeMenoresAjenos()
    {
        using var app=new ContenidoImagenesApiTests.App();using var tutor=app.Cliente("cliente");using var otro=app.Cliente("admin");using var recepcion=app.Cliente("recepcion");await Propio(tutor);await Propio(otro);
        var r=await tutor.PostAsJsonAsync(Ruta+"/yo/menores",new{idOperacion=Guid.NewGuid(),nombre="Hija",nacimiento="2020-01-01"});Assert.Equal(HttpStatusCode.Created,r.StatusCode);var menor=await r.Content.ReadFromJsonAsync<JsonElement>();var id=menor.GetProperty("id").GetGuid();var numero=menor.GetProperty("numeroCliente").GetString();
        Assert.Equal(HttpStatusCode.NotFound,(await otro.GetAsync(Ruta+"/yo/menores/"+id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await otro.PutAsJsonAsync(Ruta+"/yo/menores/"+id,new{idOperacion=Guid.NewGuid(),version=menor.GetProperty("version").GetGuid(),nombre="Cambio",nacimiento="2020-01-01",activo=true})).StatusCode);
        // Aunque sea Admin, la ruta personal no permite operar con menores ajenos.
        var lista=await otro.GetFromJsonAsync<JsonElement>(Ruta+"/yo/menores");Assert.Equal(0,lista.GetProperty("total").GetInt32());
        var minimal=await recepcion.GetFromJsonAsync<JsonElement>(Ruta+"/beneficiarios/"+numero);Assert.Equal(id,minimal.GetProperty("id").GetGuid());Assert.False(minimal.TryGetProperty("nacimiento",out _));Assert.False(minimal.TryGetProperty("tutorUsuarioId",out _));Assert.False(minimal.TryGetProperty("telefono",out _));
        using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();db.PerfilesUsuario.Single(p=>p.Id==PerfilesFactory.InactivoId).Activo=true;db.SaveChanges();}
        using var ajeno=app.Cliente("inactivo");Assert.Equal(HttpStatusCode.NotFound,(await ajeno.GetAsync(Ruta+"/beneficiarios/"+numero)).StatusCode);Assert.Equal(HttpStatusCode.NotFound,(await ajeno.GetAsync(Ruta+"/yo/menores/"+id)).StatusCode);
        var adulto=await ajeno.GetFromJsonAsync<JsonElement>(Ruta+"/beneficiarios/"+(await tutor.GetFromJsonAsync<JsonElement>(Ruta+"/yo")).GetProperty("numeroCliente").GetString());Assert.False(adulto.TryGetProperty("nacimiento",out _));
        await RolBarraTests.AgregarBarra(app);using var barra=app.Cliente("barra");Assert.Equal(HttpStatusCode.NotFound,(await barra.GetAsync(Ruta+"/beneficiarios/"+numero)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await barra.GetAsync(Ruta+"/administracion/tutores/"+PerfilesFactory.ClienteId+"/menores")).StatusCode);
    }

    [Theory]
    [InlineData("2030-01-01")]
    [InlineData("2000-01-01")]
    [InlineData(null)]
    public async Task AltaMenorRechazaFechaInvalida(string? nacimiento)
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente("cliente");await Propio(c);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.PostAsJsonAsync(Ruta+"/yo/menores",new{idOperacion=Guid.NewGuid(),nombre="Menor",nacimiento})).StatusCode);
    }

    [Theory]
    [InlineData(null,HttpStatusCode.Unauthorized)]
    [InlineData("inactivo",HttpStatusCode.Forbidden)]
    public async Task RequiereSesionYPerfilActivo(string? actor,HttpStatusCode esperado)
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente(actor);Assert.Equal(esperado,(await c.GetAsync(Ruta+"/yo")).StatusCode);Assert.Equal(esperado,(await c.PostAsJsonAsync(Ruta+"/yo/menores",new{idOperacion=Guid.NewGuid(),nombre="Menor",nacimiento="2020-01-01"})).StatusCode);
    }
}
