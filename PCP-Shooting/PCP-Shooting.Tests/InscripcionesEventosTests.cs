using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Domain.Models;
using Xunit;
namespace PCP_Shooting.Tests;

public sealed class InscripcionesEventosTests
{
    [Fact]
    public async Task ReprogramarAntesDelCumpleanosNoInvalidaLaEdadDeUnPasePagado()
    {
        using var app=App();var evento=Evento(app);app.Leer(db=>{db.Set<ClientePersona>().Single().Nacimiento=new(2008,12,16);return db.SaveChanges();});var cfg=await Abrir(app,evento);var i=await Inscribir(app,evento);await Pagar(app,i);using var admin=app.Cliente("admin");
        var nuevoInicio=Reloj(app).Ahora.AddHours(1);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync($"/api/administracion/eventos/{evento}/reprogramacion",new {idOperacion=Guid.NewGuid(),version=cfg.Version,motivo="Mover a una fecha anterior",inicioUtc=nuevoInicio,finUtc=nuevoInicio.AddHours(1)})).StatusCode);
        Assert.Equal(Reloj(app).Ahora.AddDays(1).UtcDateTime,app.Leer(db=>db.Set<Evento>().Single().InicioUtc));
    }

    [Fact]
    public async Task CerrarVentasNoCambiaElPrecioNiImpidePagarUnApartadoVigente()
    {
        using var app=App();var evento=Evento(app);var cfg=await Abrir(app,evento);var i=await Inscribir(app,evento);using var admin=app.Cliente("admin");
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync($"/api/administracion/eventos/{evento}/operacion",new {version=cfg.Version,cupo=1,precioPorPersona=200,edadMinima=18,aceptaMenores=false,limiteGrupo=1,apartadoMinutos=5,inscripcionesAbiertas=false,lineasIds=Array.Empty<Guid>()})).StatusCode);
        (await admin.PutAsJsonAsync($"/api/administracion/eventos/{evento}/operacion",new {version=cfg.Version,cupo=1,precioPorPersona=100,edadMinima=18,aceptaMenores=false,limiteGrupo=1,apartadoMinutos=5,inscripcionesAbiertas=false,lineasIds=Array.Empty<Guid>()})).EnsureSuccessStatusCode();
        await Pagar(app,i);Assert.Equal(EstadoPago.Confirmado,app.Leer(db=>db.Set<PagoEvento>().Single().Estado));
    }
    [Fact]
    public async Task MenoresRequierenReglasDelEventoYSerDeLaFamiliaDelComprador()
    {
        using var app=App();var evento=Evento(app);var cfg=await Abrir(app,evento);
        app.Leer(db=>{db.Set<ClientePersona>().AddRange(new ClientePersona {Id=Guid.NewGuid(),NumeroCliente="695184237",TutorUsuarioId=PerfilesFactory.ClienteId,NombreMenor="Menor propio",Nacimiento=new(2014,1,1),CreadoEnUtc=Reloj(app).Ahora.UtcDateTime},new ClientePersona {Id=Guid.NewGuid(),NumeroCliente="764182953",TutorUsuarioId=PerfilesFactory.AdminId,NombreMenor="Menor ajeno",Nacimiento=new(2014,1,1),CreadoEnUtc=Reloj(app).Ahora.UtcDateTime});return db.SaveChanges();});
        using var cliente=app.Cliente("cliente");using var admin=app.Cliente("admin");
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync($"/api/eventos/{evento}/inscripciones",new {idOperacion=Guid.NewGuid(),versionEvento=cfg.Version,importeEsperado=100,numerosCliente=new[]{"695184237"}})).StatusCode);
        var r=await admin.PutAsJsonAsync($"/api/administracion/eventos/{evento}/operacion",new {version=cfg.Version,cupo=2,precioPorPersona=100,edadMinima=6,aceptaMenores=true,limiteGrupo=2,apartadoMinutos=5,inscripcionesAbiertas=true,lineasIds=Array.Empty<Guid>()});r.EnsureSuccessStatusCode();cfg=(await r.Content.ReadFromJsonAsync<OperacionEventoConsulta>())!;
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync($"/api/eventos/{evento}/inscripciones",new {idOperacion=Guid.NewGuid(),versionEvento=cfg.Version,importeEsperado=100,numerosCliente=new[]{"764182953"}})).StatusCode);
        var grupo=await Inscribir(app,evento,["824716953","695184237"]);Assert.Equal(2,grupo.Cantidad);Assert.Equal(200,grupo.Total);
    }

    [Fact]
    public async Task RechazoTrasVencimientoLiberaCupoSinPermitirCobrarElApartadoViejo()
    {
        using var app=App();var evento=Evento(app);await Abrir(app,evento);var i=await Inscribir(app,evento);var op=await Pagar(app,i,false);var remoto=app.Leer(db=>db.IntentosPagoClip.Single().PaymentId!.Value);
        Reloj(app).Ahora=Reloj(app).Ahora.AddMinutes(6);app.Handler.Responder=_=>MercadoPagoApiTests.AppPago.Json(new {id=remoto,amount=100,currency="MXN",external_reference=op.ToString(),status="rejected",status_detail=new {code="RE-TEST"},affiliation=new {merchant_name="PCP SANDBOX"}});
        using var cliente=app.Cliente("cliente");(await cliente.GetAsync($"/api/pagos/clip/{op}")).EnsureSuccessStatusCode();
        var cfg=await cliente.GetFromJsonAsync<JsonElement>($"/api/eventos/{evento}/operacion");Assert.Equal(1,cfg.GetProperty("disponibles").GetInt32());
        var llamadas=app.Handler.Llamadas;Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync($"/api/inscripciones-eventos/{i.Id}/checkout/clip",new {idOperacion=Guid.NewGuid(),cardToken=Guid.NewGuid(),email="test@example.test",telefono="5555555555",importeEsperado=i.Total,versionInscripcion=i.Version})).StatusCode);Assert.Equal(llamadas,app.Handler.Llamadas);
        var nueva=await Inscribir(app,evento);Assert.NotEqual(i.Id,nueva.Id);
    }

    [Fact]
    public async Task DosEventosNoCompartenLineaYCancelarLiberaSoloSusBloqueos()
    {
        using var app=App();var primero=Evento(app);var segundo=Evento(app);var linea=app.Leer(db=>db.LineasTiro.First().Id);var cfg=await Abrir(app,primero,[linea]);using var admin=app.Cliente("admin");
        var datos=new {version=Guid.Empty,cupo=1,precioPorPersona=100,edadMinima=18,aceptaMenores=false,limiteGrupo=1,apartadoMinutos=5,inscripcionesAbiertas=true,lineasIds=new[]{linea}};
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync($"/api/administracion/eventos/{segundo}/operacion",datos)).StatusCode);Assert.Equal(1,app.Leer(db=>db.BloqueosOperacion.Count(b=>b.Activo)));
        (await admin.PostAsJsonAsync($"/api/administracion/eventos/{primero}/cancelacion",new {idOperacion=Guid.NewGuid(),version=cfg.Version,motivo="Cancelación del organizador"})).EnsureSuccessStatusCode();
        (await admin.PutAsJsonAsync($"/api/administracion/eventos/{segundo}/operacion",datos)).EnsureSuccessStatusCode();Assert.Equal(1,app.Leer(db=>db.BloqueosOperacion.Count(b=>b.Activo)));
    }

    [Fact]
    public async Task WebhookVerificadoConfirmaEventoSinNavegadorYNoCreeElEstadoDelAviso()
    {
        using var app=App();var evento=Evento(app);await Abrir(app,evento);var i=await Inscribir(app,evento);var cfg=app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<PCP_Shooting.Domain.Services.ClipSandboxOptions>>().Value;cfg.WebhookEnabled=true;cfg.WebhookUrl="https://api.example.test/api/webhooks/clip";
        var op=Guid.NewGuid();var remoto=Guid.NewGuid();var aprobado=false;string? callback=null;var posts=0;
        app.Handler.Responder=req=>{if(req.Method==HttpMethod.Post){posts++;using var body=JsonDocument.Parse(req.Content!.ReadAsStringAsync().GetAwaiter().GetResult());callback=body.RootElement.GetProperty("webhook_url").GetString();}return MercadoPagoApiTests.AppPago.Json(new {id=remoto,amount=100,currency="MXN",external_reference=op.ToString(),status=aprobado?"approved":"pending",status_detail=new {code=aprobado?"AP-PAI01":"PE-3DS01"},affiliation=new {merchant_name="PCP SANDBOX"}});};
        using var cliente=app.Cliente("cliente");(await cliente.PostAsJsonAsync($"/api/inscripciones-eventos/{i.Id}/checkout/clip",new {idOperacion=op,cardToken=Guid.NewGuid(),email="test@example.test",telefono="5555555555",importeEsperado=100,versionInscripcion=i.Version})).EnsureSuccessStatusCode();
        using var publico=app.Cliente(null);(await publico.PostAsJsonAsync(new Uri(callback!).PathAndQuery,new {id=remoto,origin="payments-api",event_type="UPDATE",status="approved"})).EnsureSuccessStatusCode();Assert.Null(app.Leer(db=>db.Set<InscripcionEvento>().Single().PagoConfirmadoEnUtc));
        aprobado=true;using var worker=ActivatorUtilities.CreateInstance<PCP_Shooting.Domain.Services.ClipWebhookWorker>(app.Services);await worker.ProcesarLoteAsync(default);
        Assert.NotNull(app.Leer(db=>db.Set<InscripcionEvento>().Single().PagoConfirmadoEnUtc));Assert.Equal(1,posts);
    }
    [Fact]
    public async Task PagoPendienteConservaCupoTrasVencerYPagoVerificadoNoTocaReservasInventarioOSellos()
    {
        using var app=App();var evento=Evento(app);await Abrir(app,evento);var i=await Inscribir(app,evento);var op=await Pagar(app,i,false);
        Reloj(app).Ahora=Reloj(app).Ahora.AddMinutes(6);using var cliente=app.Cliente("cliente");using var admin=app.Cliente("admin");
        var cfg=await cliente.GetFromJsonAsync<JsonElement>($"/api/eventos/{evento}/operacion");Assert.Equal(0,cfg.GetProperty("disponibles").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync($"/api/administracion/eventos/{evento}/cancelacion",new {idOperacion=Guid.NewGuid(),version=cfg.GetProperty("version").GetGuid(),motivo="Suspensión"})).StatusCode);
        var remoto=app.Leer(db=>db.IntentosPagoClip.Single().PaymentId!.Value);
        app.Handler.Responder=_=>MercadoPagoApiTests.AppPago.Json(new {id=remoto,amount=100,currency="MXN",external_reference=op.ToString(),status="approved",status_detail=new {code="AP-PAI01"},affiliation=new {merchant_name="PCP SANDBOX"}});
        var pago=await cliente.GetFromJsonAsync<PCP_Shooting.Domain.Services.EstadoPagoClip>($"/api/pagos/clip/{op}");Assert.True(pago!.Aplicado);
        (await cliente.GetAsync($"/api/pagos/clip/{op}")).EnsureSuccessStatusCode();
        Assert.Equal(EstadoPago.Confirmado,app.Leer(db=>db.Set<PagoEvento>().Single().Estado));Assert.Empty(app.Leer(db=>db.ReservasWeb.ToList()));Assert.Empty(app.Leer(db=>db.MovimientosInventario.ToList()));Assert.Empty(app.Leer(db=>db.Set<LoteSellosPaquete>().ToList()));
    }

    [Fact]
    public async Task PaseQrPorParticipanteRegistraPresenciaUnaSolaVezYProtegePermisos()
    {
        using var app=App();var evento=Evento(app);await Abrir(app,evento);var i=await Inscribir(app,evento);using var cliente=app.Cliente("cliente");using var recepcion=app.Cliente("recepcion");
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.GetAsync($"/api/inscripciones-eventos/{i.Id}/qr")).StatusCode);await Pagar(app,i);
        var pases=(await cliente.GetFromJsonAsync<QrEventoConsulta[]>($"/api/inscripciones-eventos/{i.Id}/qr"))!;
        var datos=new {idOperacion=Guid.NewGuid(),qr=pases.Single().Qr};var ruta=$"/api/administracion/eventos/{evento}/asistencia";
        Assert.Equal(HttpStatusCode.Forbidden,(await cliente.PostAsJsonAsync(ruta,datos)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await recepcion.PostAsJsonAsync(ruta,datos)).StatusCode);
        Reloj(app).Ahora=Reloj(app).Ahora.AddDays(1).AddMinutes(1);
        (await recepcion.PostAsJsonAsync(ruta,datos)).EnsureSuccessStatusCode();(await recepcion.PostAsJsonAsync(ruta,datos)).EnsureSuccessStatusCode();
        Assert.Equal(1,app.Leer(db=>db.Set<ParticipanteEvento>().Count(p=>p.AsistenciaEnUtc!=null)));
        Assert.Equal(HttpStatusCode.BadRequest,(await recepcion.PostAsJsonAsync(ruta,new {idOperacion=Guid.NewGuid(),qr="incorrecto"})).StatusCode);
        using var ajeno=app.Cliente("admin");Assert.Equal(HttpStatusCode.NotFound,(await ajeno.GetAsync($"/api/inscripciones-eventos/{i.Id}")).StatusCode);
    }

    [Fact]
    public async Task CancelacionConservaPagoYTrasladoAdministrativoRespetaPrecioYCupoSinVolverACobrar()
    {
        using var app=App();var origen=Evento(app);var destino=Evento(app);await Abrir(app,origen);var cfgDestino=await Abrir(app,destino);var i=await Inscribir(app,origen);await Pagar(app,i);
        using var admin=app.Cliente("admin");using var cliente=app.Cliente("cliente");var cfg=(await cliente.GetFromJsonAsync<JsonElement>($"/api/eventos/{origen}/operacion"));
        var cancelar=new {idOperacion=Guid.NewGuid(),version=cfg.GetProperty("version").GetGuid(),motivo="Evento cancelado por organizador"};
        (await admin.PostAsJsonAsync($"/api/administracion/eventos/{origen}/cancelacion",cancelar)).EnsureSuccessStatusCode();
        var pagada=(await cliente.GetFromJsonAsync<InscripcionEventoConsulta>($"/api/inscripciones-eventos/{i.Id}"))!;
        var traslado=new {idOperacion=Guid.NewGuid(),version=pagada.Version,eventoDestinoId=destino,versionDestino=cfgDestino.Version,motivo="Pase a encuentro equivalente"};var ruta=$"/api/administracion/inscripciones-eventos/{i.Id}/traslado";
        Assert.Equal(HttpStatusCode.Forbidden,(await cliente.PostAsJsonAsync(ruta,traslado)).StatusCode);
        var llamadas=app.Handler.Llamadas;var r=await admin.PostAsJsonAsync(ruta,traslado);r.EnsureSuccessStatusCode();(await admin.PostAsJsonAsync(ruta,traslado)).EnsureSuccessStatusCode();
        var movida=(await r.Content.ReadFromJsonAsync<InscripcionEventoConsulta>())!;Assert.Equal(destino,movida.EventoId);Assert.Equal(origen,movida.EventoOriginalId);Assert.NotNull(movida.PagoConfirmadoEnUtc);
        Assert.Equal(llamadas,app.Handler.Llamadas);Assert.Equal(1,app.Leer(db=>db.Set<PagoEvento>().Count()));
        var estadistica=await admin.GetFromJsonAsync<OperacionEventoConsulta>($"/api/administracion/eventos/{origen}/operacion");Assert.Equal(100,estadistica!.ImporteCobrado);
    }

    [Fact]
    public async Task LineasDelEventoSeBloqueanYReprogramacionMueveIntervalosSinAlterarPago()
    {
        using var app=App();var evento=Evento(app);var linea=app.Leer(db=>db.LineasTiro.First().Id);var cfg=await Abrir(app,evento,[linea]);var i=await Inscribir(app,evento);await Pagar(app,i);
        Assert.Equal(1,app.Leer(db=>db.BloqueosOperacion.Count(b=>b.Activo)));
        using var admin=app.Cliente("admin");var inicio=Reloj(app).Ahora.AddDays(2);var datos=new {idOperacion=Guid.NewGuid(),version=cfg.Version,motivo="Cambio de fecha",inicioUtc=inicio,finUtc=inicio.AddHours(2)};
        (await admin.PostAsJsonAsync($"/api/administracion/eventos/{evento}/reprogramacion",datos)).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync($"/api/administracion/eventos/{evento}/reprogramacion",datos)).EnsureSuccessStatusCode();
        Assert.Equal(inicio.UtcDateTime,app.Leer(db=>db.BloqueosOperacion.Single(b=>b.Activo).InicioUtc));Assert.Equal(inicio.UtcDateTime,app.Leer(db=>db.Set<Evento>().Single().InicioUtc));Assert.Equal(EstadoPago.Confirmado,app.Leer(db=>db.Set<PagoEvento>().Single().Estado));
    }

    [Fact]
    public async Task MatriculaDeOtroAdultoNoRevelaNacimientoNiNombreAlComprador()
    {
        using var app=App();var evento=Evento(app);await Abrir(app,evento);app.Leer(db=>{db.Set<ClientePersona>().Add(new ClientePersona {Id=Guid.NewGuid(),UsuarioId=PerfilesFactory.AdminId,NumeroCliente="695184237",Nacimiento=new(1980,1,1),CreadoEnUtc=Reloj(app).Ahora.UtcDateTime});return db.SaveChanges();});
        var i=await Inscribir(app,evento,["695184237"]);Assert.Equal("Participante invitado",i.Participantes.Single().Nombre);
        using var cliente=app.Cliente("cliente");var json=await cliente.GetFromJsonAsync<JsonElement>($"/api/inscripciones-eventos/{i.Id}");Assert.False(json.GetProperty("participantes")[0].TryGetProperty("nacimiento",out _));
        var publico=await cliente.GetFromJsonAsync<JsonElement>($"/api/eventos/{evento}/operacion");Assert.False(publico.TryGetProperty("importeCobrado",out _));Assert.False(publico.TryGetProperty("lineasIds",out _));
        using var admin=app.Cliente("admin");var detalle=await admin.GetFromJsonAsync<InscripcionEventoConsulta>($"/api/administracion/inscripciones-eventos/{i.Id}");Assert.Equal("Administrador",detalle!.Participantes.Single().Nombre);
    }
    [Fact]
    public async Task ApartadoEsIdempotenteYElCupoVuelveAlVencerSinPago()
    {
        using var app=App();var evento=Evento(app);using var admin=app.Cliente("admin");using var cliente=app.Cliente("cliente");
        var r=await admin.PutAsJsonAsync($"/api/administracion/eventos/{evento}/operacion",Configuracion());r.EnsureSuccessStatusCode();
        var config=await r.Content.ReadFromJsonAsync<JsonElement>();var op=Guid.NewGuid();var datos=new {idOperacion=op,versionEvento=config.GetProperty("version").GetGuid(),importeEsperado=100,numerosCliente=new[]{"824716953"}};
        var ruta=$"/api/eventos/{evento}/inscripciones";
        (await cliente.PostAsJsonAsync(ruta,datos)).EnsureSuccessStatusCode();(await cliente.PostAsJsonAsync(ruta,datos)).EnsureSuccessStatusCode();
        var disponibles=await cliente.GetFromJsonAsync<JsonElement>($"/api/eventos/{evento}/operacion");Assert.Equal(0,disponibles.GetProperty("disponibles").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync(ruta,new {idOperacion=Guid.NewGuid(),datos.versionEvento,datos.importeEsperado,datos.numerosCliente})).StatusCode);
        Reloj(app).Ahora=Reloj(app).Ahora.AddMinutes(6);
        disponibles=await cliente.GetFromJsonAsync<JsonElement>($"/api/eventos/{evento}/operacion");Assert.Equal(1,disponibles.GetProperty("disponibles").GetInt32());
    }

    private static MercadoPagoApiTests.AppPago App()=>new(s=>{s.RemoveAll<TimeProvider>();s.AddSingleton<TimeProvider>(new RelojDisponibilidad(DateTimeOffset.Parse("2026-12-15T15:00:00Z")));s.Configure<PCP_Shooting.Domain.Services.ClipSandboxOptions>(o=>{o.Enabled=true;o.CheckoutEnabled=true;o.ApiKey="test_public";o.SecretKey="private-test";});});
    private static RelojDisponibilidad Reloj(MercadoPagoApiTests.AppPago app)=>(RelojDisponibilidad)app.Services.GetRequiredService<TimeProvider>();
    private static Guid Evento(MercadoPagoApiTests.AppPago app){var id=Guid.NewGuid();app.Leer(db=>{db.Set<Evento>().Add(new Evento {Id=id,Slug="evento-"+id.ToString("N"),Titulo="Encuentro",Resumen="Programa",DescripcionMarkdown="Encuentro del club",InicioUtc=Reloj(app).Ahora.AddDays(1).UtcDateTime,FinUtc=Reloj(app).Ahora.AddDays(1).AddHours(2).UtcDateTime,Estado=EstadoEvento.Publicado,Version=Guid.NewGuid(),CreadoEnUtc=Reloj(app).Ahora.UtcDateTime,ActualizadoEnUtc=Reloj(app).Ahora.UtcDateTime});if(!db.Set<ClientePersona>().Any(p=>p.UsuarioId==PerfilesFactory.ClienteId))db.Set<ClientePersona>().Add(new ClientePersona {Id=Guid.NewGuid(),NumeroCliente="824716953",UsuarioId=PerfilesFactory.ClienteId,Nacimiento=new(2000,1,1),CreadoEnUtc=Reloj(app).Ahora.UtcDateTime});return db.SaveChanges();});return id;}
    private static object Configuracion(Guid version=default)=>new {version,cupo=1,precioPorPersona=100,edadMinima=18,aceptaMenores=false,limiteGrupo=1,apartadoMinutos=5,inscripcionesAbiertas=true,lineasIds=Array.Empty<Guid>()};
    private static async Task<OperacionEventoConsulta> Abrir(MercadoPagoApiTests.AppPago app,Guid evento,Guid[]? lineas=null){using var admin=app.Cliente("admin");var r=await admin.PutAsJsonAsync($"/api/administracion/eventos/{evento}/operacion",new {version=Guid.Empty,cupo=1,precioPorPersona=100,edadMinima=18,aceptaMenores=false,limiteGrupo=1,apartadoMinutos=5,inscripcionesAbiertas=true,lineasIds=lineas??[]});r.EnsureSuccessStatusCode();return (await r.Content.ReadFromJsonAsync<OperacionEventoConsulta>())!;}
    private static async Task<InscripcionEventoConsulta> Inscribir(MercadoPagoApiTests.AppPago app,Guid evento,string[]? numeros=null){using var cliente=app.Cliente("cliente");var cfg=await cliente.GetFromJsonAsync<JsonElement>($"/api/eventos/{evento}/operacion");var r=await cliente.PostAsJsonAsync($"/api/eventos/{evento}/inscripciones",new {idOperacion=Guid.NewGuid(),versionEvento=cfg.GetProperty("version").GetGuid(),importeEsperado=100*(numeros?.Length??1),numerosCliente=numeros??["824716953"]});r.EnsureSuccessStatusCode();return (await r.Content.ReadFromJsonAsync<InscripcionEventoConsulta>())!;}
    private static async Task<Guid> Pagar(MercadoPagoApiTests.AppPago app,InscripcionEventoConsulta i,bool aprobado=true){var op=Guid.NewGuid();var remoto=Guid.NewGuid();app.Handler.Responder=_=>MercadoPagoApiTests.AppPago.Json(new {id=remoto,amount=i.Total,currency="MXN",external_reference=op.ToString(),status=aprobado?"approved":"pending",status_detail=new {code=aprobado?"AP-PAI01":"PE-3DS01"},affiliation=new {merchant_name="PCP SANDBOX"}});using var cliente=app.Cliente("cliente");var r=await cliente.PostAsJsonAsync($"/api/inscripciones-eventos/{i.Id}/checkout/clip",new {idOperacion=op,cardToken=Guid.NewGuid(),email="test@example.test",telefono="5555555555",importeEsperado=i.Total,versionInscripcion=i.Version});r.EnsureSuccessStatusCode();return op;}
}
