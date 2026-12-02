using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class ReservasAsistenciaReportePostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task AgregadosFiltrosAsistenciaYCsvSeConsultanEnPostgresSinModificarDatos()
    {
        using var app=new OperacionesFactory(fixture);using var admin=app.Cliente(OperacionesFactory.AdminId);using var cliente=app.Cliente(OperacionesFactory.ClienteId);
        Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync("/api/usuarios/yo")).StatusCode);int auditoria;
        await using(var db=fixture.CrearContext())
        {
            var filas=ReservasAsistenciaReporteTests.Lote(OperacionesFactory.ClienteId,OperacionesFactory.AdminId);
            var lineas=await db.LineasTiro.OrderBy(l=>l.Numero).Take(2).Select(l=>l.Id).ToListAsync();
            foreach(var linea in lineas)filas[0].Participantes.Add(new(){Id=Guid.NewGuid(),LineaId=linea,Nombre="Participante privado",Nacimiento=new(2000,1,1)});
            db.AddRange(filas);db.Add(ReservasAsistenciaReporteTests.Reserva(6,OperacionesFactory.OtroId,OperacionesFactory.AdminId,EstadoAsistenciaReserva.NoAsistio));await db.SaveChangesAsync();auditoria=await db.EventosAuditoria.CountAsync();
        }
        var ruta=ReservasAsistenciaReporteTests.Ruta+ReservasAsistenciaReporteTests.Filtro(OperacionesFactory.ClienteId);
        var r=await admin.GetAsync(ruta+"&tamanoPagina=1");Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());Assert.True(r.Headers.CacheControl?.NoStore);
        var reporte=await r.Content.ReadFromJsonAsync<JsonElement>();ReservasAsistenciaReporteTests.VerResumen(reporte,4,601.50m,2,1,1);
        var fila=Assert.Single(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());Assert.Equal(2,fila.GetProperty("cantidadParticipantes").GetInt32());Assert.Equal("Utilizada",fila.GetProperty("estadoAsistencia").GetString());Assert.Equal(OperacionesFactory.AdminId,fila.GetProperty("asistenciaRegistradaPorId").GetGuid());Assert.True(fila.GetProperty("llegadaConQr").GetBoolean());
        reporte=await admin.GetFromJsonAsync<JsonElement>(ruta+"&estadoAsistencia=NoAsistio&estado=Pagada");ReservasAsistenciaReporteTests.VerResumen(reporte,1,200.50m,0,0,1);fila=Assert.Single(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());Assert.Equal("Pagada",fila.GetProperty("estado").GetString());Assert.Equal(ReservasAsistenciaReporteTests.Inicio.AddMinutes(4),fila.GetProperty("asistenciaRegistradaEnUtc").GetDateTime());
        reporte=await admin.GetFromJsonAsync<JsonElement>(ruta+"&pagina=999&tamanoPagina=1");ReservasAsistenciaReporteTests.VerResumen(reporte,4,601.50m,2,1,1);Assert.Empty(reporte.GetProperty("datos").GetProperty("elementos").EnumerateArray());
        reporte=await admin.GetFromJsonAsync<JsonElement>(ruta+"&estadoAsistencia=Utilizada&estado=Vencida");ReservasAsistenciaReporteTests.VerResumen(reporte,0,0,0,0,0);
        var csv=await admin.GetStringAsync(ruta+"&formato=csv&pagina=999&tamanoPagina=1");Assert.Equal(5,csv.TrimEnd().Split("\r\n").Length);Assert.Contains("AsistenciaRegistradaEnUtc",csv);Assert.Contains("\"'=Actividad, \"\"Especial\"\"\"",csv);Assert.DoesNotContain("Participante privado",csv);Assert.DoesNotContain("Nacimiento",csv);
        csv=await admin.GetStringAsync(ruta+"&formato=csv&estadoAsistencia=NoAsistio");Assert.Equal(2,csv.TrimEnd().Split("\r\n").Length);
        Assert.Equal(HttpStatusCode.Forbidden,(await cliente.GetAsync(ruta)).StatusCode);
        await using(var db=fixture.CrearContext())
        {
            Assert.Equal(7,await db.ReservasWeb.CountAsync());Assert.Equal(auditoria,await db.EventosAuditoria.CountAsync());Assert.Empty(await db.MovimientosInventario.ToListAsync());Assert.Empty(await db.Set<OperacionAsistencia>().ToListAsync());Assert.Empty(await db.Set<MovimientoFidelidad>().ToListAsync());
        }
    }
}
