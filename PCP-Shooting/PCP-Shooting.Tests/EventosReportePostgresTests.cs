using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class EventosReportePostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task ReporteEnPostgresFiltraInicioIncluyeArchivadosYNoModificaDatos()
    {
        using var app=new OperacionesFactory(fixture);using var admin=app.Cliente(OperacionesFactory.AdminId);using var cliente=app.Cliente(OperacionesFactory.ClienteId);
        Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync("/api/usuarios/yo")).StatusCode);int auditoria;
        await using(var db=fixture.CrearContext()) {db.AddRange(Enumerable.Range(0,5).Select(EventosReporteTests.Evento));await db.SaveChangesAsync();auditoria=await db.EventosAuditoria.CountAsync();}
        var ruta=EventosReporteTests.Ruta+"?desdeUtc=2026-12-02T07:00:00-05:00&hastaUtc=2026-12-02T15:00:00Z";
        var r=await admin.GetAsync(ruta+"&tamanoPagina=1");Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());var reporte=await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3,reporte.GetProperty("datos").GetProperty("total").GetInt32());var fila=Assert.Single(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());Assert.Equal("Borrador",fila.GetProperty("estado").GetString());Assert.Equal(JsonValueKind.Null,fila.GetProperty("cupo").ValueKind);Assert.Equal(JsonValueKind.Null,reporte.GetProperty("importeConfirmado").ValueKind);
        reporte=await admin.GetFromJsonAsync<JsonElement>(ruta+"&estado=Archivado");Assert.Equal(1,reporte.GetProperty("datos").GetProperty("total").GetInt32());
        var csv=await admin.GetStringAsync(ruta+"&formato=csv&pagina=999&tamanoPagina=1");Assert.Equal(4,csv.TrimEnd().Split("\r\n").Length);Assert.Contains("'=Encuentro, especial",csv);
        Assert.Equal(HttpStatusCode.Forbidden,(await cliente.GetAsync(ruta)).StatusCode);
        await using(var db=fixture.CrearContext()) {Assert.Equal(5,await db.Set<Evento>().CountAsync());Assert.Equal(auditoria,await db.EventosAuditoria.CountAsync());}
    }
}
