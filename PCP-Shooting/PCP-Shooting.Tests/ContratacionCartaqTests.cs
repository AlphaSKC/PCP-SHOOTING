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
    public async Task CobroAnteriorPendienteSeActivaSoloAlRevisarSinCrearOtroPago()
    {
        using var app=App();var c=await Crear(app,Persona(app),Guid.NewGuid());await Pagar(app,c);
        // Simula un contrato de la entrega anterior: cobrado, periodo conocido, sin revisión presencial.
        app.Leer(db=>{var anterior=db.Set<ContratacionCartaq>().Single();anterior.Estado=EstadoContratacionCartaq.PagadaPendienteActivacion;anterior.RevisionAprobadaEnUtc=null;anterior.RevisadoPorId=null;return db.SaveChanges();});
        using var cliente=app.Cliente("cliente");Assert.Equal(HttpStatusCode.NotFound,(await cliente.GetAsync("/api/membresias/vigente?fechaLocal=2026-12-10")).StatusCode);
        var actual=(await cliente.GetFromJsonAsync<ContratacionCartaqConsulta>($"/api/cartaq/contrataciones/{c.Id}"))!;var llamadas=app.Handler.Llamadas;
        var activada=await Aprobar(app,actual);Assert.Equal(EstadoContratacionCartaq.Activada,activada.Estado);Assert.Equal(new DateOnly(2027,12,10),activada.FinPropuestoExclusivo);
        Assert.Equal(llamadas,app.Handler.Llamadas);Assert.Single(app.Leer(db=>db.Set<PagoCartaq>().ToList()));
    }

    [Theory]
    [InlineData(true,9000)]
    [InlineData(false,12000)]
    public async Task RegularizacionConservaVigenciaYLaInscripcionDeclarada(bool cubierta,int total)
    {
        using var app=App();var persona=Persona(app);var legado=Guid.NewGuid();
        app.Leer(db=>{var pedido=new Pedido {Id=Guid.NewGuid(),UsuarioId=PerfilesFactory.ClienteId,Estado=EstadoPedido.Pagado};db.Pedidos.Add(pedido);var pago=new Pago {Id=Guid.NewGuid(),PedidoId=pedido.Id,Importe=100,Estado=EstadoPago.Confirmado,ConfirmadoEnUtc=Reloj(app).Ahora.UtcDateTime};db.Pagos.Add(pago);db.Membresias.Add(new MembresiaCartaq {Id=legado,UsuarioId=PerfilesFactory.ClienteId,PagoId=pago.Id,InicioVigencia=new(2026,1,1),FinVigenciaExclusivo=new(2027,1,1)});return db.SaveChanges();});
        using var admin=app.Cliente("admin");using var recepcion=app.Cliente("recepcion");using var cliente=app.Cliente("cliente");
        var body=new {idOperacion=Guid.NewGuid(),inscripcionCubierta=cubierta,motivo="Verificado en expediente presencial"};var ruta=$"/api/administracion/cartaq/clientes/{persona}/regularizacion";
        Assert.Equal(HttpStatusCode.Forbidden,(await recepcion.PostAsJsonAsync(ruta,body)).StatusCode);
        (await admin.PostAsJsonAsync(ruta,body)).EnsureSuccessStatusCode();(await admin.PostAsJsonAsync(ruta,body)).EnsureSuccessStatusCode();
        var cot=await cliente.GetFromJsonAsync<CotizacionCartaqConsulta>($"/api/cartaq/cotizacion/{persona}");Assert.Equal(total,cot!.Total);
        var r=await cliente.PostAsJsonAsync("/api/cartaq/contrataciones",new {idOperacion=Guid.NewGuid(),clientePersonaId=persona,tipoEsperado=cot.Tipo,importeEsperado=cot.Total});r.EnsureSuccessStatusCode();var contrato=(await r.Content.ReadFromJsonAsync<ContratacionCartaqConsulta>())!;
        await Pagar(app,contrato);var pagada=app.Leer(db=>db.Set<ContratacionCartaq>().Single());Assert.Equal(new DateOnly(2027,1,1),pagada.InicioPropuesto);Assert.Equal(new DateOnly(2028,1,1),pagada.FinPropuestoExclusivo);
        Assert.Equal(new DateOnly(2027,1,1),app.Leer(db=>db.Membresias.Single().FinVigenciaExclusivo));Assert.Single(app.Leer(db=>db.Set<RegularizacionCartaq>().ToList()));
    }

    [Fact]
    public async Task TarifaRecargaOpcionalSeConfiguraSoloPorAdministradorSinCobrar()
    {
        using var app=App();using var publico=app.Cliente(null);using var admin=app.Cliente("admin");using var recepcion=app.Cliente("recepcion");
        var inicial=await publico.GetFromJsonAsync<ConfiguracionCartaqConsulta>("/api/cartaq/recargas");Assert.Null(inicial!.TarifaSocioRecarga);
        var datos=new {version=inicial.Version,tarifaBaseRecarga=101.01m,unidadRecarga="Por carga"};
        Assert.Equal(HttpStatusCode.Forbidden,(await recepcion.PutAsJsonAsync("/api/administracion/cartaq/recargas",datos)).StatusCode);
        var r=await admin.PutAsJsonAsync("/api/administracion/cartaq/recargas",datos);r.EnsureSuccessStatusCode();var c=(await r.Content.ReadFromJsonAsync<ConfiguracionCartaqConsulta>())!;Assert.Equal(50.51m,c.TarifaSocioRecarga);Assert.False(c.CobroEnLinea);
        Assert.Equal(HttpStatusCode.Conflict,(await admin.PutAsJsonAsync("/api/administracion/cartaq/recargas",datos)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PutAsJsonAsync("/api/administracion/cartaq/recargas",new {version=c.Version,tarifaBaseRecarga=100})).StatusCode);Assert.Equal(0,app.Handler.Llamadas);
    }

    [Fact]
    public async Task SocioMenorNoActivaAlTutorYUnPagoSandboxNoActivaProduccion()
    {
        using var app=App();var persona=Persona(app,true);var c=await Crear(app,persona,Guid.NewGuid());await Pagar(app,c);using var tutor=app.Cliente("cliente");
        Assert.Equal(HttpStatusCode.OK,(await tutor.GetAsync($"/api/cartaq/beneficiarios/{persona}/vigencia")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await tutor.GetAsync("/api/membresias/vigente?fechaLocal=2026-12-10")).StatusCode);
        app.Services.GetRequiredService<IOptions<ClipSandboxOptions>>().Value.Environment=EntornoClip.Production;
        Assert.Equal(HttpStatusCode.NoContent,(await tutor.GetAsync($"/api/cartaq/beneficiarios/{persona}/vigencia")).StatusCode);
    }

    [Fact]
    public async Task RevisionPresencialEsObligatoriaYSoloElPersonalPuedeAprobarla()
    {
        using var app=App();var c=await Crear(app,Persona(app),Guid.NewGuid(),revisar:false);using var cliente=app.Cliente("cliente");
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync($"/api/cartaq/{c.Id}/checkout/clip",Datos(c,Guid.NewGuid()))).StatusCode);
        Assert.Equal(0,app.Handler.Llamadas);
        Assert.Equal(HttpStatusCode.Forbidden,(await cliente.PostAsJsonAsync($"/api/administracion/cartaq/contrataciones/{c.Id}/revision",new {version=c.Version})).StatusCode);
        using var recepcion=app.Cliente("recepcion");var r=await recepcion.PostAsJsonAsync($"/api/administracion/cartaq/contrataciones/{c.Id}/revision",new {version=c.Version});r.EnsureSuccessStatusCode();
        var revisada=(await r.Content.ReadFromJsonAsync<ContratacionCartaqConsulta>())!;await Pagar(app,revisada);
        var vigente=await cliente.GetAsync("/api/membresias/vigente?fechaLocal=2026-12-10");Assert.Equal(HttpStatusCode.OK,vigente.StatusCode);
    }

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
        Assert.Equal(EstadoContratacionCartaq.Activada,pagada.Estado);Assert.Equal("",pagada.MotivoPendiente);
        Assert.Equal(new DateOnly(2027,12,10),pagada.InicioPropuesto);Assert.NotNull(pagada.PagoConfirmadoEnUtc);Assert.True(app.Leer(db=>db.IntentosPagoClip.Single(i=>i.Id==op).AplicadoEnUtc.HasValue));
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
        Assert.Equal(c.Id,repetido.Id);Assert.Equal(EstadoContratacionCartaq.Activada,repetido.Estado);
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
        Assert.Equal(HttpStatusCode.OK,(await cliente.GetAsync($"/api/cartaq/cotizacion/{persona}")).StatusCode);
        var llamadas=app.Handler.Llamadas;
        var renovada=await Crear(app,persona,Guid.NewGuid(),alta.Id);await Pagar(app,renovada);
        Assert.Equal(new DateOnly(2027,12,10),app.Leer(db=>db.Set<ContratacionCartaq>().Single(c=>c.Id==renovada.Id).InicioPropuesto));
        Assert.True(app.Handler.Llamadas>llamadas);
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
        Assert.Equal(HttpStatusCode.OK,(await cliente.PostAsJsonAsync("/api/cartaq/contrataciones",body)).StatusCode);Assert.Equal(0,app.Handler.Llamadas);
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
    private static async Task<ContratacionCartaqConsulta> Crear(MercadoPagoApiTests.AppPago app,Guid persona,Guid op,Guid? anterior=null,bool revisar=true) {
        using var cliente=app.Cliente("cliente");var r=await cliente.PostAsJsonAsync("/api/cartaq/contrataciones",new { idOperacion=op,clientePersonaId=persona,
            tipoEsperado=anterior.HasValue?"Renovacion":"Alta",importeEsperado=anterior.HasValue?9000:12000,contratacionAnteriorId=anterior });r.EnsureSuccessStatusCode();var c=(await r.Content.ReadFromJsonAsync<ContratacionCartaqConsulta>())!;return revisar?await Aprobar(app,c):c;
    }
    private static async Task<ContratacionCartaqConsulta> Aprobar(MercadoPagoApiTests.AppPago app,ContratacionCartaqConsulta c) { using var recepcion=app.Cliente("recepcion");var r=await recepcion.PostAsJsonAsync($"/api/administracion/cartaq/contrataciones/{c.Id}/revision",new {version=c.Version});r.EnsureSuccessStatusCode();return (await r.Content.ReadFromJsonAsync<ContratacionCartaqConsulta>())!; }
    private static object Datos(ContratacionCartaqConsulta c,Guid op)=>new { idOperacion=op,cardToken=Guid.NewGuid(),email="test@example.test",telefono="5555555555",importeEsperado=c.Total,versionCartaq=c.Version };
    private static async Task Pagar(MercadoPagoApiTests.AppPago app,ContratacionCartaqConsulta c,bool sinFecha=false) {
        c=await Aprobar(app,c);var op=Guid.NewGuid();var remoto=Guid.NewGuid();app.Handler.Responder=_=>MercadoPagoApiTests.AppPago.Json(new { id=remoto,amount=c.Total,currency="MXN",external_reference=op.ToString(),status="approved",status_detail=new {code="AP-PAI01"},
            affiliation=new {merchant_name="PCP SANDBOX"},approved_at=sinFecha?(DateTimeOffset?)null:Reloj(app).Ahora });
        using var cliente=app.Cliente("cliente");var datos=Datos(c,op);var r=await cliente.PostAsJsonAsync($"/api/cartaq/{c.Id}/checkout/clip",datos);r.EnsureSuccessStatusCode();
        Assert.True((await r.Content.ReadFromJsonAsync<EstadoPagoClip>())!.Aplicado);
        (await cliente.PostAsJsonAsync($"/api/cartaq/{c.Id}/checkout/clip",datos)).EnsureSuccessStatusCode();
    }
}
