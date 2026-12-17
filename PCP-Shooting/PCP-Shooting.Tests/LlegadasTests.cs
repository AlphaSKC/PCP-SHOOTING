using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class LlegadasTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EquipoDeclaradoExigeRevisionAprobadaAntesDeRegistrarLlegada(bool conQr)
    {
        var inicio = DateTimeOffset.UtcNow;
        var reloj = new RelojDisponibilidad(inicio);
        using var app = new ContenidoImagenesApiTests.App(configurar: s =>
        {
            s.RemoveAll<IResponsivasReserva>();
            s.AddScoped<IResponsivasReserva, Firmadas>();
            s.RemoveAll<TimeProvider>();
            s.AddSingleton<TimeProvider>(reloj);
            s.RemoveAll<IDataProtectionProvider>();
            s.AddSingleton<IDataProtectionProvider, EphemeralDataProtectionProvider>();
        });
        var reserva = Sembrar(app, inicio.UtcDateTime);
        AgregarParticipanteYStock(app, reserva);
        var persona = Guid.NewGuid();
        Guid participante;
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
            var p = db.ParticipantesReserva.Single();
            participante = p.Id;
            p.ClientePersonaId = persona;
            p.NumeroCliente = "824716953";
            db.Add(new ClientePersona { Id = persona, UsuarioId = PerfilesFactory.ClienteId, NumeroCliente = p.NumeroCliente, Activo = true });
            var fecha = db.ReservasWeb.Single().Fecha;
            db.Add(new ContratacionCartaq
            {
                Id = Guid.NewGuid(), ClientePersonaId = persona, Entorno = EntornoClip.Sandbox,
                Estado = EstadoContratacionCartaq.Activada, InicioPropuesto = fecha, FinPropuestoExclusivo = fecha.AddDays(1)
            });
            db.SaveChanges();
        }
        using var recepcion = app.Cliente("recepcion");
        using var cliente = app.Cliente("cliente");
        var catalogo = $"/api/administracion/cartaq/beneficiarios/{persona}/equipos";
        var equipoId = Guid.NewGuid();
        var equipo = new { idOperacion = equipoId, identificador = "REG-01", descripcion = "Equipo registrado" };
        Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsJsonAsync(catalogo, equipo)).StatusCode);
        (await recepcion.PostAsJsonAsync(catalogo, equipo)).EnsureSuccessStatusCode();
        var qr = conQr ? (await cliente.GetFromJsonAsync<JsonElement>($"/api/reservas/{reserva}/qr")).GetProperty("contenido").GetString() : null;

        var visita = $"/api/reservas/administracion/{reserva}/participantes/{participante}/equipo";
        var declaracion = Guid.NewGuid();
        var declarar = new { idOperacion = declaracion, equipoId };
        (await recepcion.PostAsJsonAsync(visita, declarar)).EnsureSuccessStatusCode();
        (await recepcion.PostAsJsonAsync(visita, declarar)).EnsureSuccessStatusCode();

        async Task<HttpStatusCode> Llegar()
        {
            var consulta = await recepcion.GetFromJsonAsync<JsonElement>(Ruta(reserva));
            return (await recepcion.PostAsJsonAsync(Ruta(reserva),
                new { idOperacion = Guid.NewGuid(), version = consulta.GetProperty("version").GetGuid(), qr })).StatusCode;
        }
        Assert.Equal(HttpStatusCode.Conflict, await Llegar());
        var pendiente = await recepcion.GetFromJsonAsync<JsonElement>(Ruta(reserva));
        Assert.False(pendiente.GetProperty("equipoPropioCompleto").GetBoolean());
        var rechazo = await recepcion.PostAsJsonAsync(visita + "/revision",
            new { idOperacion = Guid.NewGuid(), version = declaracion, coincide = false, cumpleCondicion = false });
        rechazo.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, await Llegar());
        var version = (await rechazo.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("version").GetGuid();
        var aprobar = new { idOperacion = Guid.NewGuid(), version, coincide = true, cumpleCondicion = true };
        reloj.Ahora = inicio.AddMinutes(-60);
        var fueraDeVentana = await recepcion.PostAsJsonAsync(visita + "/revision", aprobar);
        Assert.Equal(HttpStatusCode.Conflict, fueraDeVentana.StatusCode);
        Assert.Contains("ventana de llegada", await fueraDeVentana.Content.ReadAsStringAsync());
        reloj.Ahora = inicio;
        void CambiarEntorno(EntornoClip entorno)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
            db.Set<ContratacionCartaq>().Single().Entorno = entorno;
            Assert.DoesNotContain(db.MovimientosInventario, m => m.Tipo == TipoMovimientoInventario.Salida);
            db.SaveChanges();
        }
        CambiarEntorno(EntornoClip.Production);
        Assert.Equal(HttpStatusCode.Conflict, (await recepcion.PostAsJsonAsync(visita + "/revision", aprobar)).StatusCode);
        CambiarEntorno(EntornoClip.Sandbox);
        (await recepcion.PostAsJsonAsync(visita + "/revision", aprobar)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, await Llegar());
        (await recepcion.PostAsJsonAsync(visita + "/revision", aprobar)).EnsureSuccessStatusCode();
        var historial = await recepcion.GetFromJsonAsync<JsonElement[]>(visita);
        Assert.Equal(new[] { "Aprobada", "Rechazada", "Pendiente" }, historial!.Select(x => x.GetProperty("estado").GetString()));
        Assert.Equal(HttpStatusCode.Conflict, (await recepcion.PostAsJsonAsync(visita,
            new { idOperacion = Guid.NewGuid(), equipoId, version = aprobar.idOperacion })).StatusCode);
    }

    [Theory]
    [InlineData(-181,false)]
    [InlineData(-180,true)]
    [InlineData(180,true)]
    [InlineData(181,false)]
    public async Task LlegadaRespetaLimitesInclusivosEnSegundos(int segundos,bool permitida)
    {
        var inicio=new DateTimeOffset(2026,12,2,17,0,0,TimeSpan.Zero);var reloj=new RelojDisponibilidad(inicio.AddSeconds(segundos));
        using var app=new ContenidoImagenesApiTests.App(configurar:s=>{s.RemoveAll<IResponsivasReserva>();s.AddScoped<IResponsivasReserva,Firmadas>();s.RemoveAll<TimeProvider>();s.AddSingleton<TimeProvider>(reloj);});
        var id=Sembrar(app,inicio.UtcDateTime);AgregarParticipanteYStock(app,id);using var admin=app.Cliente("admin");
        var consulta=await admin.GetFromJsonAsync<JsonElement>(Ruta(id));var r=await admin.PostAsJsonAsync(Ruta(id),new{idOperacion=Guid.NewGuid(),version=consulta.GetProperty("version").GetGuid()});
        Assert.Equal(permitida?HttpStatusCode.OK:HttpStatusCode.Conflict,r.StatusCode);
        var ficha=await admin.GetFromJsonAsync<JsonElement>("/api/administracion/usuarios/"+PerfilesFactory.ClienteId+"/historial");
        Assert.Equal(permitida?JsonValueKind.String:JsonValueKind.Null,ficha.GetProperty("ultimaVisitaEnUtc").ValueKind);
        // La llegada manual no genera sellos ni habilita premios QR.
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();Assert.Empty(db.Set<MovimientoFidelidad>());
    }

    [Fact]
    public async Task SinStockNoMarcaLlegadaNiConsumeParcialmente()
    {
        using var app=new ContenidoImagenesApiTests.App(configurar:s=>{s.RemoveAll<IResponsivasReserva>();s.AddScoped<IResponsivasReserva,Firmadas>();});var id=Sembrar(app,DateTime.UtcNow);
        AgregarParticipanteYStock(app,id,1);using var c=app.Cliente("recepcion");var consulta=await c.GetFromJsonAsync<JsonElement>(Ruta(id));
        Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync(Ruta(id),new{idOperacion=Guid.NewGuid(),version=consulta.GetProperty("version").GetGuid()})).StatusCode);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();Assert.Equal(EstadoAsistenciaReserva.Pendiente,db.ReservasWeb.Single().EstadoAsistencia);Assert.Single(db.MovimientosInventario);Assert.Empty(db.Set<TarjetaFidelidad>());
    }

    [Fact]
    public async Task BarraNoGestionaQrLlegadaNiAusencia()
    {
        using var app=new ContenidoImagenesApiTests.App();await RolBarraTests.AgregarBarra(app);using var c=app.Cliente("barra");var id=Sembrar(app,DateTime.UtcNow);
        Assert.Equal(HttpStatusCode.Forbidden,(await c.GetAsync(Ruta(id))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await c.PostAsJsonAsync(Ruta(id),new{idOperacion=Guid.NewGuid(),version=Guid.NewGuid()})).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await c.PostAsJsonAsync(Ruta(id)+"/no-asistio",new{idOperacion=Guid.NewGuid(),version=Guid.NewGuid()})).StatusCode);
    }
    [Fact]
    public async Task QrNoEsComprobanteYSeValidaIdentidadDelTitular()
    {
        using var app=new ContenidoImagenesApiTests.App();var id=Sembrar(app,DateTime.UtcNow);var impaga=Sembrar(app,DateTime.UtcNow,false);
        using var titular=app.Cliente("cliente");using var otro=app.Cliente("recepcion");
        Assert.Equal(HttpStatusCode.NotFound,(await otro.GetAsync($"/api/reservas/{id}/qr")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await titular.GetAsync($"/api/reservas/{impaga}/qr")).StatusCode);
        var qr=(await titular.GetFromJsonAsync<JsonElement>($"/api/reservas/{id}/qr")).GetProperty("contenido").GetString();
        Assert.Equal(HttpStatusCode.OK,(await otro.PostAsJsonAsync("/api/reservas/administracion/leer-qr",new{qr})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await otro.PostAsJsonAsync("/api/reservas/administracion/leer-qr",new{qr="checkout-mercadopago"})).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await titular.PostAsJsonAsync("/api/reservas/administracion/leer-qr",new{qr})).StatusCode);
    }

    // Doble del futuro repositorio de firmas: solo se registra en este host de pruebas.
    internal sealed class Firmadas : IResponsivasReserva
    {public bool Disponible=>true;public Task<bool> CompletasAsync(Guid reserva,CancellationToken ct)=>Task.FromResult(true);}

    [Fact]
    public async Task VisitaQrConsumeUnaVezYCanjeSoloEnSiguienteVisitaSinSegundoSelloDelDia()
    {
        var reloj=new RelojDisponibilidad(DateTimeOffset.UtcNow);
        using var app=new ContenidoImagenesApiTests.App(configurar:s=>{s.RemoveAll<IResponsivasReserva>();s.AddScoped<IResponsivasReserva,Firmadas>();s.RemoveAll<TimeProvider>();s.AddSingleton<TimeProvider>(reloj);});
        using var admin=app.Cliente("admin");using var cliente=app.Cliente("cliente");
        Assert.Equal(HttpStatusCode.OK,(await admin.PutAsJsonAsync(FidelidadTests.Config,new{activa=true,visitasRequeridas=2,recompensa="Detalle",version=1})).StatusCode);
        var ruta=FidelidadTests.Cliente(PerfilesFactory.ClienteId);
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync(ruta+"/ajustes",new{idOperacion=Guid.NewGuid(),cambio=1,motivo="Saldo inicial"})).StatusCode);
        var id=Sembrar(app,reloj.Ahora.UtcDateTime);AgregarParticipanteYStock(app,id);
        async Task<JsonElement> Llegar(Guid reserva)
        {
            var qr=(await cliente.GetFromJsonAsync<JsonElement>($"/api/reservas/{reserva}/qr")).GetProperty("contenido").GetString();
            var datos=await admin.GetFromJsonAsync<JsonElement>(Ruta(reserva));var body=new{idOperacion=Guid.NewGuid(),version=datos.GetProperty("version").GetGuid(),qr};
            var r=await admin.PostAsJsonAsync(Ruta(reserva),body);Assert.True(r.IsSuccessStatusCode,await r.Content.ReadAsStringAsync());
            var resultado=await r.Content.ReadFromJsonAsync<JsonElement>();var replay=await admin.PostAsJsonAsync(Ruta(reserva),body);Assert.Equal(HttpStatusCode.OK,replay.StatusCode);Assert.Equal(resultado.GetRawText(),(await replay.Content.ReadFromJsonAsync<JsonElement>()).GetRawText());return resultado;
        }
        var primera=await Llegar(id);Assert.Equal("Utilizada",primera.GetProperty("estadoAsistencia").GetString());
        var tarjeta=primera.GetProperty("fidelidad");Assert.Equal(0,tarjeta.GetProperty("sellos").GetInt32());Assert.Equal(1,tarjeta.GetProperty("recompensasPendientes").GetInt32());Assert.Equal(0,tarjeta.GetProperty("recompensasCanjeables").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(ruta+"/canjes",new{idOperacion=Guid.NewGuid()})).StatusCode);
        reloj.Ahora=reloj.Ahora.AddMinutes(15);var segundo=Sembrar(app,reloj.Ahora.UtcDateTime);AgregarParticipanteYStock(app,segundo);
        tarjeta=(await Llegar(segundo)).GetProperty("fidelidad");Assert.Equal(0,tarjeta.GetProperty("sellos").GetInt32());Assert.Equal(2,tarjeta.GetProperty("totalVisitas").GetInt64());Assert.Equal(1,tarjeta.GetProperty("recompensasCanjeables").GetInt32());
        var cfg=await admin.GetFromJsonAsync<JsonElement>(FidelidadTests.Config);
        Assert.Equal(HttpStatusCode.OK,(await admin.PutAsJsonAsync(FidelidadTests.Config,new{activa=true,visitasRequeridas=2,recompensa="Otro beneficio",version=cfg.GetProperty("version").GetInt64()})).StatusCode);
        var op=new{idOperacion=Guid.NewGuid()};var canje=await admin.PostAsJsonAsync(ruta+"/canjes",op);Assert.Equal(HttpStatusCode.OK,canje.StatusCode);
        Assert.Equal("Detalle",(await canje.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("recompensaEntregada").GetProperty("descripcion").GetString());
        Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync(ruta+"/canjes",op)).StatusCode);
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();Assert.Equal(2,db.MovimientosInventario.Count(m=>m.Tipo==TipoMovimientoInventario.Salida));Assert.Single(db.Set<MovimientoFidelidad>().Where(m=>m.Tipo==TipoMovimientoFidelidad.Sello));Assert.Single(db.Set<MovimientoFidelidad>().Where(m=>m.Tipo==TipoMovimientoFidelidad.Canje));Assert.NotNull(db.Set<RecompensaFidelidad>().Single().EntregadaEnUtc);
    }

    internal static void AgregarParticipanteYStock(ContenidoImagenesApiTests.App app,Guid id,int stock=5)
    {
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        var linea=db.LineasTiro.First();var producto=new Producto{Id=Guid.NewGuid(),Sku=Guid.NewGuid().ToString("N"),Nombre="Consumible",Categoria=CategoriaProducto.Consumible};db.Add(producto);
        db.ParticipantesReserva.Add(new(){Id=Guid.NewGuid(),ReservaId=id,LineaId=linea.Id,Nombre="Participante",Nacimiento=new DateOnly(2000,1,1)});
        db.ConsumosReserva.Add(new(){Id=Guid.NewGuid(),ReservaId=id,ProductoId=producto.Id,Sku=producto.Sku,Nombre=producto.Nombre,CantidadPorPersona=2,CantidadTotal=2});
        if(stock>0)db.MovimientosInventario.Add(new(){Id=Guid.NewGuid(),ProductoId=producto.Id,Tipo=TipoMovimientoInventario.Entrada,VariacionCantidad=stock,RegistradoEnUtc=DateTime.UtcNow});db.SaveChanges();
    }
    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("cliente", HttpStatusCode.Forbidden)]
    [InlineData("inactivo", HttpStatusCode.Forbidden)]
    public async Task SoloPersonalActivoGestionaLlegadas(string? actor,HttpStatusCode esperado)
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente(actor);
        Assert.Equal(esperado,(await c.GetAsync($"/api/reservas/administracion/{Guid.NewGuid()}/llegada")).StatusCode);
    }

    [Fact]
    public async Task ResponsivaPendienteBloqueaUsoSinInventarioNiSellos()
    {
        using var app=new ContenidoImagenesApiTests.App();var id=Sembrar(app,DateTime.UtcNow);
        using var c=app.Cliente("recepcion");
        var consulta=await c.GetAsync(Ruta(id));Assert.Equal(HttpStatusCode.OK,consulta.StatusCode);Assert.True(consulta.Headers.CacheControl?.NoStore);
        var datos=await consulta.Content.ReadFromJsonAsync<JsonElement>();Assert.False(datos.GetProperty("responsivasCompletas").GetBoolean());
        var r=await c.PostAsJsonAsync(Ruta(id),new{idOperacion=Guid.NewGuid(),version=datos.GetProperty("version").GetGuid()});
        Assert.Equal(HttpStatusCode.Conflict,r.StatusCode);Assert.Contains("responsiva",await r.Content.ReadAsStringAsync());
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();
        Assert.Empty(db.MovimientosInventario);Assert.Empty(db.Set<MovimientoFidelidad>());
    }

    [Fact]
    public async Task AusenciaConservaCobroSinConsumoYRepiteResultadoOriginal()
    {
        using var app=new ContenidoImagenesApiTests.App();var id=Sembrar(app,DateTime.UtcNow.AddHours(-1));using var c=app.Cliente("admin");
        var datos=await c.GetFromJsonAsync<JsonElement>(Ruta(id));var op=Guid.NewGuid();var body=new{idOperacion=op,version=datos.GetProperty("version").GetGuid()};
        var r=await c.PostAsJsonAsync(Ruta(id)+"/no-asistio",body);Assert.Equal(HttpStatusCode.OK,r.StatusCode);
        var salida=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal("NoAsistio",salida.GetProperty("estadoAsistencia").GetString());Assert.True(salida.GetProperty("pagada").GetBoolean());
        var replay=await c.PostAsJsonAsync(Ruta(id)+"/no-asistio",body);Assert.Equal(HttpStatusCode.OK,replay.StatusCode);Assert.Equal(salida.GetRawText(),(await replay.Content.ReadFromJsonAsync<JsonElement>()).GetRawText());
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();Assert.NotNull(db.ReservasWeb.Single().PagoConfirmadoEnUtc);Assert.Empty(db.MovimientosInventario);
    }

    [Fact]
    public async Task AusenciaRechazaAntesDeToleranciaYSinPago()
    {
        using var app=new ContenidoImagenesApiTests.App();using var c=app.Cliente("recepcion");
        foreach(var (inicio,pagada) in new[]{(DateTime.UtcNow,true),(DateTime.UtcNow.AddHours(-1),false)})
        {
            var id=Sembrar(app,inicio,pagada);var consulta=await c.GetFromJsonAsync<JsonElement>(Ruta(id));
            Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync(Ruta(id)+"/no-asistio",new{idOperacion=Guid.NewGuid(),version=consulta.GetProperty("version").GetGuid()})).StatusCode);
        }
    }

    internal static string Ruta(Guid id)=>$"/api/reservas/administracion/{id}/llegada";
    internal static Guid Sembrar(ContenidoImagenesApiTests.App app,DateTime inicio,bool pagada=true)
    {
        using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PcpShootingDbContext>();var id=Guid.NewGuid();
        db.ReservasWeb.Add(new ReservaWeb{Id=id,UsuarioId=PerfilesFactory.ClienteId,CreadoPorId=PerfilesFactory.AdminId,PaqueteId=Guid.NewGuid(),CodigoPaquete="PRUEBA",NombrePaquete="Actividad",IncluyeMarkdown="Actividad",SolicitudHash="prueba",ZonaHoraria="America/Cancun",Fecha=DateOnly.FromDateTime(inicio.AddHours(-5)),Hora=TimeOnly.FromDateTime(inicio.AddHours(-5)),InicioUtc=inicio,FinActividadUtc=inicio.AddMinutes(10),FinOcupacionUtc=inicio.AddMinutes(15),CreadoEnUtc=inicio.AddHours(-2),VencePagoEnUtc=inicio.AddHours(-1),PagoConfirmadoEnUtc=pagada?inicio.AddHours(-1):null,PrecioPorPersona=100,Total=100});db.SaveChanges();return id;
    }
}
