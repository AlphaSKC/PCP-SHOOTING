using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class OrdenesAlimentosReporteTests
{
    internal const string Ruta="/api/reportes/ordenes-alimentos";
    internal static readonly DateTime Fecha=new(2026,12,1,12,0,0,DateTimeKind.Utc);
    internal static OrdenAlimentos Orden(Guid actor,Guid? cliente,Guid producto,int cantidad,bool pagada,bool entregada=false)=>new()
    {
        Id=Guid.NewGuid(),ClienteId=cliente,CreadaPorId=actor,EsMostrador=cliente is null,NombreRecogida="=Visita, prueba",SolicitudHash=new string('a',64),Version=Guid.NewGuid(),
        Estado=entregada?EstadoOrdenAlimentos.Entregado:pagada?EstadoOrdenAlimentos.Listo:EstadoOrdenAlimentos.Recibido,
        Total=cantidad*10.25m,ImporteConfirmado=pagada?cantidad*10.25m:0m,MetodoCobro=pagada?MetodoCobroAlimentos.Tarjeta:null,
        ReferenciaCobro=pagada?"Referencia":null,CreadaEnUtc=Fecha,ActualizadaEnUtc=Fecha.AddHours(2),
        EnPreparacionEnUtc=pagada?Fecha.AddMinutes(30):null,ListaEnUtc=pagada?Fecha.AddHours(1):null,
        PagoConfirmadoEnUtc=pagada?Fecha.AddDays(1):null,EntregadaEnUtc=entregada?Fecha.AddDays(1).AddHours(1):null,
        Detalles=new List<DetalleOrdenAlimentos>{new(){Id=Guid.NewGuid(),ProductoId=producto,Sku="HISTORICO",Nombre="=Bebida, histórica",Cantidad=cantidad,PrecioUnitario=10.25m}}
    };

    [Fact]
    public async Task IncluyeOrdenesSinDuplicarCobrosYEntregaConSnapshotsYVisitasSinCuenta()
    {
        using var app=new ContenidoImagenesApiTests.App(); using var admin=app.Cliente("admin");
        var producto=Guid.NewGuid();
        using(var scope=app.Services.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
            db.Add(new Producto{Id=producto,Sku="ACTUAL",Nombre="Nombre cambiado",Categoria=CategoriaProducto.Alimento,Precio=999m,Activo=false});
            db.AddRange(Orden(PerfilesFactory.AdminId,PerfilesFactory.ClienteId,producto,2,false),Orden(PerfilesFactory.AdminId,PerfilesFactory.ClienteId,producto,3,true),Orden(PerfilesFactory.AdminId,null,producto,4,true,true));
            var viejo=new Pedido{Id=Guid.NewGuid(),UsuarioId=PerfilesFactory.ClienteId,Estado=EstadoPedido.Pagado,CreadoEnUtc=Fecha};
            viejo.Detalles.Add(new(){Id=Guid.NewGuid(),ProductoId=producto,Cantidad=10,PrecioUnitario=10m}); db.Add(viejo); await db.SaveChangesAsync();
        }
        var r=await admin.GetAsync(Ruta+"?tamanoPagina=1"); Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var json=await r.Content.ReadFromJsonAsync<JsonElement>(); Assert.Equal(3,json.GetProperty("datos").GetProperty("total").GetInt32());
        Assert.Equal(71.75m,json.GetProperty("importeConfirmado").GetDecimal()); Assert.Equal(41m,json.GetProperty("importeEntregado").GetDecimal());
        Assert.Equal(20.5m,json.GetProperty("importePendiente").GetDecimal());
        var csv=await admin.GetStringAsync(Ruta+"?formato=csv&pagina=999&tamanoPagina=1");
        Assert.Equal(4,csv.TrimEnd().Split("\r\n").Length); Assert.Contains("'=Bebida, histórica",csv); Assert.DoesNotContain("Nombre cambiado",csv);
        json=await admin.GetFromJsonAsync<JsonElement>(Ruta+"?esMostrador=true&pagada=true");
        var fila=Assert.Single(json.GetProperty("datos").GetProperty("elementos").EnumerateArray()); Assert.Equal(JsonValueKind.Null,fila.GetProperty("clienteId").ValueKind);
        Assert.StartsWith("ALI-",fila.GetProperty("folioOrden").GetString()); Assert.Equal("Entregado",fila.GetProperty("estado").GetString());
        json=await admin.GetFromJsonAsync<JsonElement>(Ruta+"?fecha=Cobro&desdeUtc=2026-12-02T12:00:00Z&hastaUtc=2026-12-02T13:00:00Z");
        Assert.Equal(2,json.GetProperty("datos").GetProperty("total").GetInt32());
        json=await admin.GetFromJsonAsync<JsonElement>(Ruta+"?productoId="+Guid.NewGuid()); Assert.Equal(0m,json.GetProperty("importeConfirmado").GetDecimal());
        var anterior=await admin.GetFromJsonAsync<JsonElement>("/api/reportes/alimentos"); Assert.Equal(100m,anterior.GetProperty("importeConfirmado").GetDecimal());
    }

    [Theory]
    [InlineData(null,HttpStatusCode.Unauthorized)]
    [InlineData("cliente",HttpStatusCode.Forbidden)]
    [InlineData("recepcion",HttpStatusCode.Forbidden)]
    [InlineData("inactivo",HttpStatusCode.Forbidden)]
    public async Task SoloAdministradorActivo(string? actor,HttpStatusCode esperado)
    {
        using var app=new ContenidoImagenesApiTests.App(); using var c=app.Cliente(actor);
        Assert.Equal(esperado,(await c.GetAsync(Ruta)).StatusCode);
        Assert.Equal(esperado,(await c.GetAsync(Ruta+"?formato=csv")).StatusCode);
    }

    [Theory]
    [InlineData("estado=99")]
    [InlineData("fecha=99")]
    [InlineData("fecha=Otra")]
    [InlineData("metodoCobro=99")]
    [InlineData("usuarioId=no-uuid")]
    [InlineData("productoId=no-uuid")]
    [InlineData("pagada=talvez")]
    [InlineData("pagina=0")]
    [InlineData("desdeUtc=2026-12-03T00:00:00Z&hastaUtc=2026-12-02T00:00:00Z")]
    [InlineData("formato=pdf")]
    public async Task ValidaFiltros(string filtro)
    {
        using var app=new ContenidoImagenesApiTests.App(); using var c=app.Cliente("admin");
        Assert.Equal(HttpStatusCode.BadRequest,(await c.GetAsync(Ruta+"?"+filtro)).StatusCode);
    }
}
