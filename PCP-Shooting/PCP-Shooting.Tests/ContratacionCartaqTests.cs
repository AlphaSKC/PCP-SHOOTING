using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Models;
using Xunit;
namespace PCP_Shooting.Tests;

public sealed class ContratacionCartaqTests
{
    [Fact]
    public async Task WebhookConfirmaSinNavegadorAunqueSePauseLaContratacion()
    {
        using var app=App();var contrato=await Crear(app,Persona(app),Guid.NewGuid());var op=Guid.NewGuid();var remoto=Guid.NewGuid();var aprobado=false;string? callback=null;
        var opciones=app.Services.GetRequiredService<IOptions<ClipSandboxOptions>>().Value;
        opciones.WebhookEnabled=true;opciones.WebhookUrl="https://api.example.test/api/webhooks/clip";
        app.Handler.Responder=req=>{
            if(req.Method==HttpMethod.Post) { using var body=JsonDocument.Parse(req.Content!.ReadAsStringAsync().GetAwaiter().GetResult());callback=body.RootElement.GetProperty("webhook_url").GetString(); }
            return MercadoPagoApiTests.AppPago.Json(new {id=remoto,amount=12000,currency="MXN",external_reference=op.ToString(),status=aprobado?"approved":"pending",status_detail=new {code=aprobado?"AP-PAI01":"PE-3DS01"},affiliation=new {merchant_name="PCP SANDBOX"},approved_at=aprobado?(DateTimeOffset?)Reloj(app).Ahora:null});
        };
        using var cliente=app.Cliente("cliente");(await cliente.PostAsJsonAsync($"/api/cartaq/{contrato.Id}/checkout/clip",Datos(contrato,op))).EnsureSuccessStatusCode();
        app.Services.GetRequiredService<IOptions<ContratacionCartaqOptions>>().Value.Habilitada=false;aprobado=true;
        using var publico=app.Cliente(null);var uri=new Uri(callback!);
        (await publico.PostAsJsonAsync(uri.PathAndQuery,new {id=remoto,origin="payments-api",event_type="UPDATE"})).EnsureSuccessStatusCode();
        using var worker=ActivatorUtilities.CreateInstance<ClipWebhookWorker>(app.Services);await worker.ProcesarLoteAsync(default);
        Assert.Equal(EstadoPago.Confirmado,app.Leer(db=>db.Set<PagoCartaq>().Single().Estado));Assert.True(app.Leer(db=>db.IntentosPagoClip.Single().AplicadoEnUtc.HasValue));
        Assert.Equal(0,app.Leer(db=>db.Membresias.Count()));
    }

    [Fact]
    public async Task RenovacionQueCruzaVencimientoDurante3dsConservaCobroSinInventarPeriodo()
    {
        using var app=App();var persona=Persona(app);var alta=await Crear(app,persona,Guid.NewGuid());await Pagar(app,alta);
        Reloj(app).Ahora=DateTimeOffset.Parse("2027-12-10T04:59:00Z");
        var renovacion=await Crear(app,persona,Guid.NewGuid(),alta.Id);var op=Guid.NewGuid();var remoto=Guid.NewGuid();var aprobado=false;
        app.Handler.Responder=_=>MercadoPagoApiTests.AppPago.Json(new { id=remoto,amount=9000,currency="MXN",external_reference=op.ToString(),status=aprobado?"approved":"pending",status_detail=new {code=aprobado?"AP-PAI01":"PE-3DS01"},affiliation=new {merchant_name="PCP SANDBOX"},approved_at=aprobado?(DateTimeOffset?)Reloj(app).Ahora:null });
        using var cliente=app.Cliente("cliente");(await cliente.PostAsJsonAsync($"/api/cartaq/{renovacion.Id}/checkout/clip",Datos(renovacion,op))).EnsureSuccessStatusCode();
        Reloj(app).Ahora=Reloj(app).Ahora.AddMinutes(2);aprobado=true;
        (await cliente.GetAsync($"/api/pagos/clip/{op}")).EnsureSuccessStatusCode();
        var pagada=app.Leer(db=>db.Set<ContratacionCartaq>().Single(c=>c.Id==renovacion.Id));
        Assert.Equal(EstadoContratacionCartaq.PagadaPendienteDefinicion,pagada.Estado);Assert.Equal("RenovacionFueraDeVigencia",pagada.MotivoPendiente);
        Assert.Null(pagada.InicioPropuesto);Assert.NotNull(pagada.PagoConfirmadoEnUtc);Assert.True(app.Leer(db=>db.IntentosPagoClip.Single(i=>i.Id==op).AplicadoEnUtc.HasValue));
    }

    [Fact]
    public async Task RechazoPermiteOtroIntentoSinDuplicarContratacionNiPago()
    {
        using var app=App();var contrato=await Crear(app,Persona(app),Guid.NewGuid());var op=Guid.NewGuid();var remoto=Guid.NewGuid();
        app.Handler.Responder=_=>MercadoPagoApiTests.AppPago.Json(new { id=remoto,amount=12000,currency="MXN",external_reference=op.ToString(),status="rejected",status_detail=new {code="RE-TEST"},affiliation=new {merchant_name="PCP SANDBOX"} });
        using var cliente=app.Cliente("cliente");(await cliente.PostAsJsonAsync($"/api/cartaq/{contrato.Id}/checkout/clip",Datos(contrato,op))).EnsureSuccessStatusCode();
        Assert.Equal(EstadoPago.Rechazado,app.Leer(db=>db.Set<PagoCartaq>().Single().Estado));
        await Pagar(app,contrato);Assert.Equal(1,app.Leer(db=>db.Set<PagoCartaq>().Count()));Assert.Equal(2,app.Leer(db=>db.IntentosPagoClip.Count()));
    }

    [Fact]
    public async Task AltaPagadaConClipEsIdempotenteYNoActivaBeneficiosNiAfectaTienda()
    {
        using var app=App(); var persona=Persona(app); var op=Guid.NewGuid();
        var c=await Crear(app,persona,op); Assert.Equal(12000,c.Total);Assert.Equal(3000,c.Inscripcion);
        await Pagar(app,c); var repetido=await Crear(app,persona,op);
        Assert.Equal(c.Id,repetido.Id);Assert.Equal(EstadoContratacionCartaq.PagadaPendienteActivacion,repetido.Estado);
        Assert.Equal(new DateOnly(2026,12,10),repetido.InicioPropuesto);Assert.Equal(new DateOnly(2027,12,10),repetido.FinPropuestoExclusivo);
        Assert.Equal(0,app.Leer(db=>db.Membresias.Count()));Assert.Equal(0,app.Leer(db=>db.Pedidos.Count()));Assert.Equal(0,app.Leer(db=>db.MovimientosInventario.Count()));
        Assert.Equal(1,app.Leer(db=>db.Set<PagoCartaq>().Count()));Assert.Equal(1,app.Leer(db=>db.Set<ContratacionCartaq>().Count()));
        Assert.Equal(0,app.Leer(db=>db.Set<LoteSellosPaquete>().Count()));
    }

    [Fact]
    public async Task RenovacionAnticipadaCobraSoloAnualidadYContinuaPeriodoAnterior()
    {
        using var app=App();var persona=Persona(app);var alta=await Crear(app,persona,Guid.NewGuid());await Pagar(app,alta);
        Reloj(app).Ahora=Reloj(app).Ahora.AddMonths(1);
        var renovacion=await Crear(app,persona,Guid.NewGuid(),alta.Id); Assert.Equal(9000,renovacion.Total);Assert.Equal(0,renovacion.Inscripcion);
        await Pagar(app,renovacion);
        using var cliente=app.Cliente("cliente");var pagada=await cliente.GetFromJsonAsync<ContratacionCartaqConsulta>($"/api/cartaq/contrataciones/{renovacion.Id}");
        Assert.Equal(new DateOnly(2027,12,10),pagada!.InicioPropuesto);Assert.Equal(new DateOnly(2028,12,10),pagada.FinPropuestoExclusivo);
    }

    [Fact]
    public async Task CotizacionYPagoExigenConfirmacionDeImporteVersionYAnterior()
    {
        using var app=App();var persona=Persona(app);using var cliente=app.Cliente("cliente");
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync("/api/cartaq/contrataciones",new { idOperacion=Guid.NewGuid(),clientePersonaId=persona,tipoEsperado="Alta",importeEsperado=1 })).StatusCode);
        var c=await Crear(app,persona,Guid.NewGuid());
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync($"/api/cartaq/{c.Id}/checkout/clip",new { idOperacion=Guid.NewGuid(),cardToken=Guid.NewGuid(),email="test@example.test",telefono="5555555555",importeEsperado=12000,versionCartaq=Guid.NewGuid() })).StatusCode);
        Assert.Equal(0,app.Handler.Llamadas);Assert.Equal(0,app.Leer(db=>db.Set<PagoCartaq>().Count()));
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync("/api/cartaq/contrataciones",new { idOperacion=Guid.NewGuid(),clientePersonaId=persona,tipoEsperado="Alta",importeEsperado=12000 })).StatusCode);
    }

    [Fact]
    public async Task RecepcionPreparaParaMenorYElTutorPagaSinAccesoAjeno()
    {
        using var app=App();var menor=Persona(app,true);using var recepcion=app.Cliente("recepcion");using var cliente=app.Cliente("cliente");using var ajeno=app.Cliente("admin");using var barra=app.Cliente("barra");
        var r=await recepcion.PostAsJsonAsync("/api/administracion/cartaq/contrataciones",new { idOperacion=Guid.NewGuid(),clientePersonaId=menor,tipoEsperado="Alta",importeEsperado=12000 });r.EnsureSuccessStatusCode();
        var c=(await r.Content.ReadFromJsonAsync<ContratacionCartaqConsulta>())!;
        Assert.Equal(PerfilesFactory.ClienteId,c.UsuarioId);
        Assert.Equal(HttpStatusCode.NotFound,(await ajeno.GetAsync($"/api/cartaq/contrataciones/{c.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await barra.GetAsync($"/api/administracion/cartaq/contrataciones/{c.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await recepcion.PostAsJsonAsync($"/api/cartaq/{c.Id}/checkout/clip",Datos(c,Guid.NewGuid()))).StatusCode);
        await Pagar(app,c);Assert.Equal(menor,app.Leer(db=>db.Set<ContratacionCartaq>().Single().ClientePersonaId));
    }

    [Fact]
    public async Task RenovacionVencidaYLegadoNoCobranSinDefinicion()
    {
        using var app=App();var persona=Persona(app);var alta=await Crear(app,persona,Guid.NewGuid());await Pagar(app,alta);
        Reloj(app).Ahora=DateTimeOffset.Parse("2027-12-10T05:00:00Z");using var cliente=app.Cliente("cliente");
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.GetAsync($"/api/cartaq/cotizacion/{persona}")).StatusCode);
        var llamadas=app.Handler.Llamadas;
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync("/api/cartaq/contrataciones",new { idOperacion=Guid.NewGuid(),clientePersonaId=persona,tipoEsperado="Renovacion",importeEsperado=9000,contratacionAnteriorId=alta.Id })).StatusCode);
        Assert.Equal(llamadas,app.Handler.Llamadas);
        using var legado=App();var titular=Persona(legado);legado.Leer(db=>{db.Membresias.Add(new MembresiaCartaq { Id=Guid.NewGuid(),UsuarioId=PerfilesFactory.ClienteId,PagoId=Guid.NewGuid(),InicioVigencia=new(2026,1,1),FinVigenciaExclusivo=new(2027,1,1) });return db.SaveChanges();});
        using var cuenta=legado.Cliente("cliente");Assert.Equal(HttpStatusCode.Conflict,(await cuenta.GetAsync($"/api/cartaq/cotizacion/{titular}")).StatusCode);
    }

    [Fact]
    public async Task FaltaFechaAprobadaNoInventaPeriodoPeroConservaCobro()
    {
        using var app=App();var c=await Crear(app,Persona(app),Guid.NewGuid());await Pagar(app,c,sinFecha:true);
        var pagada=app.Leer(db=>db.Set<ContratacionCartaq>().Single());
        Assert.Equal(EstadoContratacionCartaq.PagadaPendienteDefinicion,pagada.Estado);Assert.Null(pagada.InicioPropuesto);Assert.NotNull(pagada.PagoConfirmadoEnUtc);
        Assert.Equal("FechaPagoNoDisponible",pagada.MotivoPendiente);
    }

    [Fact]
    public async Task FlagApagadaYProduccionImpidenContratarSinContactarProveedor()
    {
        using var app=App();var persona=Persona(app);using var cliente=app.Cliente("cliente");
        app.Services.GetRequiredService<IOptions<ContratacionCartaqOptions>>().Value.Habilitada=false;
        var body=new { idOperacion=Guid.NewGuid(),clientePersonaId=persona,tipoEsperado="Alta",importeEsperado=12000 };
        Assert.Equal(HttpStatusCode.ServiceUnavailable,(await cliente.PostAsJsonAsync("/api/cartaq/contrataciones",body)).StatusCode);
        app.Services.GetRequiredService<IOptions<ContratacionCartaqOptions>>().Value.Habilitada=true;
        app.Services.GetRequiredService<IOptions<ClipSandboxOptions>>().Value.Environment=EntornoClip.Production;
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync("/api/cartaq/contrataciones",body)).StatusCode);Assert.Equal(0,app.Handler.Llamadas);
    }

    [Fact]
    public async Task PlanPublicoExponeCuotasDefinidasSinCrearVigencias()
    {
        using var app = new MercadoPagoApiTests.AppPago(); using var publico = app.Cliente(null);
        var r = await publico.GetAsync("/api/cartaq/plan"); r.EnsureSuccessStatusCode();
        var p = await r.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(3000m,p.GetProperty("inscripcion").GetDecimal()); Assert.Equal(9000m,p.GetProperty("anualidad").GetDecimal());
        Assert.Equal(12000m,p.GetProperty("importeAlta").GetDecimal()); Assert.Equal(50,p.GetProperty("porcentajePagoRecarga").GetInt32());
        Assert.Equal(0,app.Leer(db=>db.Membresias.Count()));
    }

    private static MercadoPagoApiTests.AppPago App()=>new(s=>{
        s.RemoveAll<TimeProvider>();s.AddSingleton<TimeProvider>(new RelojDisponibilidad(DateTimeOffset.Parse("2026-12-11T04:30:00Z")));
        s.Configure<ContratacionCartaqOptions>(o=>o.Habilitada=true);
        s.Configure<ClipSandboxOptions>(o=>{o.Enabled=true;o.CheckoutEnabled=true;o.ApiKey="test_public";o.SecretKey="private-test";});
    });
    private static RelojDisponibilidad Reloj(MercadoPagoApiTests.AppPago app)=>(RelojDisponibilidad)app.Services.GetRequiredService<TimeProvider>();
    private static Guid Persona(MercadoPagoApiTests.AppPago app,bool menor=false) {
        var id=Guid.NewGuid();app.Leer(db=>{db.Set<ClientePersona>().Add(new ClientePersona { Id=id,NumeroCliente="824716953",UsuarioId=menor?null:PerfilesFactory.ClienteId,
            TutorUsuarioId=menor?PerfilesFactory.ClienteId:null,NombreMenor=menor?"Hijo":null,Nacimiento=menor?new(2014,1,1):new(2000,1,1),CreadoEnUtc=Reloj(app).Ahora.UtcDateTime });return db.SaveChanges();});return id;
    }
    private static async Task<ContratacionCartaqConsulta> Crear(MercadoPagoApiTests.AppPago app,Guid persona,Guid op,Guid? anterior=null) {
        using var cliente=app.Cliente("cliente");var r=await cliente.PostAsJsonAsync("/api/cartaq/contrataciones",new { idOperacion=op,clientePersonaId=persona,
            tipoEsperado=anterior.HasValue?"Renovacion":"Alta",importeEsperado=anterior.HasValue?9000:12000,contratacionAnteriorId=anterior });r.EnsureSuccessStatusCode();return (await r.Content.ReadFromJsonAsync<ContratacionCartaqConsulta>())!;
    }
    private static object Datos(ContratacionCartaqConsulta c,Guid op)=>new { idOperacion=op,cardToken=Guid.NewGuid(),email="test@example.test",telefono="5555555555",importeEsperado=c.Total,versionCartaq=c.Version };
    private static async Task Pagar(MercadoPagoApiTests.AppPago app,ContratacionCartaqConsulta c,bool sinFecha=false) {
        var op=Guid.NewGuid();var remoto=Guid.NewGuid();app.Handler.Responder=_=>MercadoPagoApiTests.AppPago.Json(new { id=remoto,amount=c.Total,currency="MXN",external_reference=op.ToString(),status="approved",status_detail=new {code="AP-PAI01"},
            affiliation=new {merchant_name="PCP SANDBOX"},approved_at=sinFecha?(DateTimeOffset?)null:Reloj(app).Ahora });
        using var cliente=app.Cliente("cliente");var datos=Datos(c,op);var r=await cliente.PostAsJsonAsync($"/api/cartaq/{c.Id}/checkout/clip",datos);r.EnsureSuccessStatusCode();
        Assert.True((await r.Content.ReadFromJsonAsync<EstadoPagoClip>())!.Aplicado);
        (await cliente.PostAsJsonAsync($"/api/cartaq/{c.Id}/checkout/clip",datos)).EnsureSuccessStatusCode();
    }
}
