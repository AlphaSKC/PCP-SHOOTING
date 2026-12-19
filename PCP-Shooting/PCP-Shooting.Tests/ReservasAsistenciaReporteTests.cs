using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ReservasAsistenciaReporteTests
{
    [Fact]
    public async Task CsvPermiteDiezMilYRechazaExcesoSinArchivoParcial()
    {
        using var app=App();using var admin=app.Cliente("admin");
        using(var scope=app.Services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
            db.AddRange(Enumerable.Range(0,10001).Select(i=>Reserva(i,PerfilesFactory.ClienteId,PerfilesFactory.AdminId,i==10000?EstadoAsistenciaReserva.NoAsistio:EstadoAsistenciaReserva.Utilizada)));await db.SaveChangesAsync();
        }
        var r=await admin.GetAsync(Ruta+"?formato=csv&estadoAsistencia=Utilizada&pagina=999&tamanoPagina=1");Assert.Equal(HttpStatusCode.OK,r.StatusCode);Assert.Equal(10001,(await r.Content.ReadAsStringAsync()).TrimEnd().Split("\r\n").Length);
        r=await admin.GetAsync(Ruta+"?formato=csv");Assert.Equal(HttpStatusCode.BadRequest,r.StatusCode);Assert.Equal("application/problem+json",r.Content.Headers.ContentType?.MediaType);Assert.Contains("10000",await r.Content.ReadAsStringAsync());Assert.Null(r.Content.Headers.ContentDisposition);
    }
    internal const string Ruta="/api/reportes/reservas";
    internal static readonly DateTime Inicio=new(2026,12,2,17,0,0,DateTimeKind.Utc);
    internal static string Filtro(Guid usuario)=>$"?usuarioId={usuario}&desdeUtc=2026-12-02T12:00:00-05:00&hastaUtc=2026-12-02T18:00:00Z";
    internal static ReservaWeb Reserva(int numero,Guid usuario,Guid actor,EstadoAsistenciaReserva estado,bool pagada=true)
    {
        var r=new ReservaWeb{Id=new Guid(numero+1,0,0,new byte[8]),UsuarioId=usuario,CreadoPorId=actor,PaqueteId=Guid.NewGuid(),CodigoPaquete="REPORTE",NombrePaquete="=Actividad, \"Especial\"",IncluyeMarkdown="Actividad",SolicitudHash="reporte",ZonaHoraria="America/Cancun",Fecha=new(2026,12,2),Hora=new(12,0),InicioUtc=Inicio,FinActividadUtc=Inicio.AddMinutes(10),FinOcupacionUtc=Inicio.AddMinutes(15),CreadoEnUtc=Inicio.AddHours(-2),VencePagoEnUtc=Inicio.AddHours(-1),PagoConfirmadoEnUtc=pagada?Inicio.AddHours(-1):null,PrecioPorPersona=100.25m,Total=(numero+1)*100.25m,EstadoAsistencia=estado};
        if(estado!=EstadoAsistenciaReserva.Pendiente){r.AsistenciaRegistradaEnUtc=Inicio.AddMinutes(estado==EstadoAsistenciaReserva.Utilizada?1:4);r.AsistenciaRegistradaPorId=actor;r.LlegadaConQr=estado==EstadoAsistenciaReserva.Utilizada;}
        return r;
    }
    internal static ReservaWeb[] Lote(Guid usuario,Guid actor)
    {
        var filas=new[]{Reserva(0,usuario,actor,EstadoAsistenciaReserva.Utilizada),Reserva(1,usuario,actor,EstadoAsistenciaReserva.NoAsistio),Reserva(2,usuario,actor,EstadoAsistenciaReserva.Pendiente),Reserva(3,usuario,actor,EstadoAsistenciaReserva.Pendiente,false),Reserva(4,usuario,actor,EstadoAsistenciaReserva.Utilizada),Reserva(5,usuario,actor,EstadoAsistenciaReserva.NoAsistio)};
        filas[4].InicioUtc=Inicio.AddMinutes(-1);filas[5].InicioUtc=Inicio.AddHours(1);filas[5].FinActividadUtc=Inicio.AddHours(1).AddMinutes(10);filas[5].FinOcupacionUtc=Inicio.AddHours(1).AddMinutes(15);
        return filas;
    }
    private static ContenidoImagenesApiTests.App App()=>new(configurar:s=>{s.RemoveAll<TimeProvider>();s.AddSingleton<TimeProvider>(new RelojDisponibilidad(new DateTimeOffset(Inicio.AddHours(-4))));});

    [Fact]
    public async Task ResumenCompletoNoDependeDePaginaYSeparaAsistenciaDelCobro()
    {
        using var app=App();using var admin=app.Cliente("admin");
        using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();db.AddRange(Lote(PerfilesFactory.ClienteId,PerfilesFactory.AdminId));db.Add(Reserva(6,PerfilesFactory.InactivoId,PerfilesFactory.AdminId,EstadoAsistenciaReserva.NoAsistio));await db.SaveChangesAsync();}
        var ruta=Ruta+Filtro(PerfilesFactory.ClienteId);var r=await admin.GetAsync(ruta+"&tamanoPagina=1");Assert.Equal(HttpStatusCode.OK,r.StatusCode);Assert.True(r.Headers.CacheControl?.NoStore);
        var reporte=await r.Content.ReadFromJsonAsync<JsonElement>();VerResumen(reporte,4,601.50m,2,1,1);
        var fila=Assert.Single(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());Assert.Equal("Utilizada",fila.GetProperty("estadoAsistencia").GetString());Assert.Equal("Pagada",fila.GetProperty("estado").GetString());Assert.True(fila.GetProperty("llegadaConQr").GetBoolean());Assert.Equal(PerfilesFactory.AdminId,fila.GetProperty("asistenciaRegistradaPorId").GetGuid());Assert.Equal(Inicio.AddMinutes(1),fila.GetProperty("asistenciaRegistradaEnUtc").GetDateTime());
        reporte=await admin.GetFromJsonAsync<JsonElement>(ruta+"&pagina=999&tamanoPagina=1");VerResumen(reporte,4,601.50m,2,1,1);Assert.Empty(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());
        reporte=await admin.GetFromJsonAsync<JsonElement>(ruta+"&estadoAsistencia=NoAsistio&estado=Pagada");VerResumen(reporte,1,200.50m,0,0,1);fila=Assert.Single(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());Assert.Equal("Pagada",fila.GetProperty("estado").GetString());Assert.False(fila.GetProperty("llegadaConQr").GetBoolean());
        reporte=await admin.GetFromJsonAsync<JsonElement>(ruta+"&estadoAsistencia=Utilizada&estado=Vencida");VerResumen(reporte,0,0,0,0,0);
        reporte=await admin.GetFromJsonAsync<JsonElement>(ruta+"&estadoAsistencia=Pendiente&estado=PendientePago");VerResumen(reporte,1,0,1,0,0);fila=Assert.Single(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());Assert.Equal(JsonValueKind.Null,fila.GetProperty("asistenciaRegistradaEnUtc").ValueKind);Assert.Equal(JsonValueKind.Null,fila.GetProperty("asistenciaRegistradaPorId").ValueKind);
    }

    internal static void VerResumen(JsonElement reporte,int total,decimal confirmado,long pendientes,long utilizadas,long noAsistio)
    {
        Assert.Equal(total,reporte.GetProperty("datos").GetProperty("total").GetInt32());Assert.Equal(confirmado,reporte.GetProperty("importeConfirmado").GetDecimal());var a=reporte.GetProperty("asistencia");Assert.Equal(pendientes,a.GetProperty("pendientes").GetInt64());Assert.Equal(utilizadas,a.GetProperty("utilizadas").GetInt64());Assert.Equal(noAsistio,a.GetProperty("noAsistio").GetInt64());Assert.Equal(total,pendientes+utilizadas+noAsistio);
    }

    [Fact]
    public async Task CsvConservaColumnasAnterioresYAgregaAsistenciaSinPaginacionNiDatosDeParticipantes()
    {
        using var app=App();using var admin=app.Cliente("admin");
        using(var scope=app.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();db.AddRange(Lote(PerfilesFactory.ClienteId,PerfilesFactory.AdminId));await db.SaveChangesAsync();}
        var r=await admin.GetAsync(Ruta+Filtro(PerfilesFactory.ClienteId)+"&formato=csv&pagina=999&tamanoPagina=1");Assert.Equal(HttpStatusCode.OK,r.StatusCode);Assert.Equal("text/csv",r.Content.Headers.ContentType?.MediaType);Assert.Equal("reporte-reservas.csv",r.Content.Headers.ContentDisposition?.FileNameStar);
        var texto=await r.Content.ReadAsStringAsync();var filas=texto.TrimEnd().Split("\r\n");Assert.Equal(5,filas.Length);Assert.EndsWith("\"PagoConfirmadoEnUtc\",\"EstadoAsistencia\",\"AsistenciaRegistradaEnUtc\",\"AsistenciaRegistradaPorId\",\"LlegadaConQr\",\"LiberadoEnUtc\"",filas[0]);Assert.Contains("\"'=Actividad, \"\"Especial\"\"\"",texto);Assert.Contains("NoAsistio",texto);Assert.Contains("Utilizada",texto);Assert.DoesNotContain("Nacimiento",texto);Assert.DoesNotContain("Tutor",texto);
        texto=await admin.GetStringAsync(Ruta+Filtro(PerfilesFactory.ClienteId)+"&estadoAsistencia=NoAsistio&formato=csv");Assert.Equal(2,texto.TrimEnd().Split("\r\n").Length);Assert.DoesNotContain("\"Utilizada\"",texto);
    }

    [Theory]
    [InlineData("estadoAsistencia=99")]
    [InlineData("estadoAsistencia=Otro")]
    [InlineData("estadoAsistencia=-1")]
    public async Task RechazaEstadoAsistenciaInvalidoEnJsonYCsv(string filtro)
    {
        using var app=App();using var c=app.Cliente("admin");foreach(var formato in new[]{"json","csv"})Assert.Equal(HttpStatusCode.BadRequest,(await c.GetAsync(Ruta+"?"+filtro+"&formato="+formato)).StatusCode);
    }

    [Theory]
    [InlineData(null,HttpStatusCode.Unauthorized)]
    [InlineData("cliente",HttpStatusCode.Forbidden)]
    [InlineData("recepcion",HttpStatusCode.Forbidden)]
    [InlineData("barra",HttpStatusCode.Forbidden)]
    [InlineData("inactivo",HttpStatusCode.Forbidden)]
    public async Task ReporteSigueLimitadoAlAdministradorActivo(string? actor,HttpStatusCode esperado)
    {
        using var app=App();if(actor=="barra")await RolBarraTests.AgregarBarra(app);using var c=app.Cliente(actor);foreach(var formato in new[]{"json","csv"})Assert.Equal(esperado,(await c.GetAsync(Ruta+"?estadoAsistencia=NoAsistio&formato="+formato)).StatusCode);
    }

    [Fact]
    public async Task VacioDevuelveResumenCeroYCsvSoloEncabezados()
    {
        using var app=App();using var c=app.Cliente("admin");VerResumen(await c.GetFromJsonAsync<JsonElement>(Ruta),0,0,0,0,0);Assert.Single((await c.GetStringAsync(Ruta+"?formato=csv")).TrimEnd().Split("\r\n"));
    }
}
