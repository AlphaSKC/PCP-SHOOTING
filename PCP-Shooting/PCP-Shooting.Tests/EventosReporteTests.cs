using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class EventosReporteTests
{
    [Fact]
    public async Task CsvAdmiteDiezMilYRechazaExcesoSinTruncar()
    {
        using var app=new ContenidoImagenesApiTests.App();using var admin=app.Cliente("admin");
        using(var scope=app.Services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
            db.AddRange(Enumerable.Range(0,10001).Select(i=>{var e=Evento(i);e.Estado=i==10000?EstadoEvento.Archivado:EstadoEvento.Publicado;return e;}));await db.SaveChangesAsync();
        }
        var r=await admin.GetAsync(Ruta+"?formato=csv&estado=Publicado");Assert.Equal(HttpStatusCode.OK,r.StatusCode);Assert.Equal(10001,(await r.Content.ReadAsStringAsync()).TrimEnd().Split("\r\n").Length);
        r=await admin.GetAsync(Ruta+"?formato=csv");Assert.Equal(HttpStatusCode.BadRequest,r.StatusCode);Assert.Equal("application/problem+json",r.Content.Headers.ContentType?.MediaType);
    }

    internal const string Ruta="/api/reportes/eventos";
    internal static readonly DateTime Inicio=new(2026,12,2,12,0,0,DateTimeKind.Utc);
    internal static Evento Evento(int i)=>new(){Id=Guid.NewGuid(),Titulo="=Encuentro, especial",Slug="reporte-evento-"+i,Resumen="Encuentro",DescripcionMarkdown="Programa",InicioUtc=Inicio.AddHours(i-1),FinUtc=Inicio.AddHours(i+1),Estado=(EstadoEvento)(i%3),Version=Guid.NewGuid(),CreadoEnUtc=Inicio,ActualizadoEnUtc=Inicio};

    [Fact]
    public async Task IncluyeEstadosConRangoDeInicioCupoNuloPaginacionYCsvCompleto()
    {
        using var app=new ContenidoImagenesApiTests.App();using var admin=app.Cliente("admin");
        using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();db.AddRange(Enumerable.Range(0,5).Select(Evento));await db.SaveChangesAsync();}
        var ruta=Ruta+"?desdeUtc=2026-12-02T07:00:00-05:00&hastaUtc=2026-12-02T15:00:00Z";
        var r=await admin.GetAsync(ruta+"&tamanoPagina=1");Assert.Equal(HttpStatusCode.OK,r.StatusCode);Assert.True(r.Headers.CacheControl?.NoStore);
        var reporte=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(3,reporte.GetProperty("datos").GetProperty("total").GetInt32());Assert.Equal(JsonValueKind.Null,reporte.GetProperty("importeConfirmado").ValueKind);
        var fila=Assert.Single(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());Assert.Equal("Borrador",fila.GetProperty("estado").GetString());Assert.Equal(JsonValueKind.Null,fila.GetProperty("cupo").ValueKind);Assert.False(fila.TryGetProperty("inscritos",out _));
        var csv=await admin.GetAsync(ruta+"&formato=csv&tamanoPagina=1&pagina=999");Assert.Equal(HttpStatusCode.OK,csv.StatusCode);var texto=await csv.Content.ReadAsStringAsync();Assert.Equal(4,texto.TrimEnd().Split("\r\n").Length);Assert.Contains("'=Encuentro, especial",texto);Assert.Equal("reporte-eventos.csv",csv.Content.Headers.ContentDisposition?.FileNameStar);
        reporte=await admin.GetFromJsonAsync<JsonElement>(ruta+"&estado=Publicado");Assert.Equal(1,reporte.GetProperty("datos").GetProperty("total").GetInt32());
        reporte=await admin.GetFromJsonAsync<JsonElement>(ruta+"&pagina=999");Assert.Empty(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());Assert.Equal(3,reporte.GetProperty("datos").GetProperty("total").GetInt32());
        reporte=await admin.GetFromJsonAsync<JsonElement>(Ruta+"?desdeUtc=2030-01-01T00:00:00Z");Assert.Equal(0,reporte.GetProperty("datos").GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData(null,HttpStatusCode.Unauthorized)]
    [InlineData("cliente",HttpStatusCode.Forbidden)]
    [InlineData("recepcion",HttpStatusCode.Forbidden)]
    [InlineData("barra",HttpStatusCode.Forbidden)]
    [InlineData("inactivo",HttpStatusCode.Forbidden)]
    public async Task SoloAdministradorActivo(string? actor,HttpStatusCode esperado)
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente(actor);if(actor=="barra")await RolBarraTests.AgregarBarra(app);
        Assert.Equal(esperado,(await c.GetAsync(Ruta)).StatusCode);Assert.Equal(esperado,(await c.GetAsync(Ruta+"?formato=csv")).StatusCode);
    }

    [Theory]
    [InlineData("estado=99")]
    [InlineData("estado=Otro")]
    [InlineData("pagina=0")]
    [InlineData("tamanoPagina=101")]
    [InlineData("desdeUtc=invalido")]
    [InlineData("desdeUtc=2026-12-02T00:00:00Z&hastaUtc=2026-12-01T00:00:00Z")]
    [InlineData("formato=pdf")]
    public async Task ValidaFiltros(string filtro)
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente("admin");Assert.Equal(HttpStatusCode.BadRequest,(await c.GetAsync(Ruta+"?"+filtro)).StatusCode);
    }
}
