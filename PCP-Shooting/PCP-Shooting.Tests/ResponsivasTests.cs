using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Interfaces;
using Xunit;
namespace PCP_Shooting.Tests;

public sealed class ResponsivasTests
{
    [Fact]
    public async Task CambiarDatosDelParticipanteInvalidaLaFirmaParaLaLlegadaSinBorrarEvidencia()
    {
        using var app=App();var (reserva,p)=Reserva(app);var doc=await Documento(app,true);var f=await Firmar(app,reserva,p,doc);await Revisar(app,f.Id,true);
        app.Leer(db=>{db.ParticipantesReserva.Single(p=>p.ReservaId==reserva).CantidadPaquetes=2;return db.SaveChanges();});using var cliente=app.Cliente("cliente");
        var estado=await cliente.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas");Assert.False(estado!.Completas);Assert.Equal("DatosCambiados",estado.Participantes.Single().Estado);
        Assert.Equal(HttpStatusCode.OK,(await cliente.GetAsync($"/api/responsivas/firmas/{f.Id}/descarga")).StatusCode);
    }
    [Fact]
    public async Task PasarDeDemoAOficialConservaEvidenciasYExigeFirmarYRevisarDeNuevo()
    {
        using var app=App();var (reserva,p)=Reserva(app);var demo=await Documento(app,false);var anterior=await Firmar(app,reserva,p,demo);await Revisar(app,anterior.Id,true);
        var oficial=await Documento(app,true,"oficial-v1");using var admin=app.Cliente("admin");using var cliente=app.Cliente("cliente");
        var datos=new {idOperacion=Guid.NewGuid(),documentoId=oficial};var ruta=$"/api/administracion/responsivas/reservas/{reserva}/documento-oficial";
        Assert.Equal(HttpStatusCode.Forbidden,(await cliente.PostAsJsonAsync(ruta,datos)).StatusCode);
        var r=await admin.PostAsJsonAsync(ruta,datos);r.EnsureSuccessStatusCode();(await admin.PostAsJsonAsync(ruta,datos)).EnsureSuccessStatusCode();Assert.False((await r.Content.ReadFromJsonAsync<EstadoResponsivasReserva>())!.Completas);
        var nueva=await Firmar(app,reserva,p,oficial);await Revisar(app,nueva.Id,true);Assert.True((await cliente.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas"))!.Completas);
        var historica=await cliente.GetFromJsonAsync<ResponsivaFirmadaConsulta>($"/api/responsivas/firmas/{anterior.Id}");Assert.Equal(demo,historica!.Documento.Id);Assert.False(historica.Documento.EsOficial);
        Assert.Equal(2,app.Leer(db=>db.Set<ResponsivaFirmada>().Count()));Assert.Single(app.Leer(db=>db.Set<CambioDocumentoResponsiva>().ToList()));
        var siguiente=await Documento(app,true,"oficial-v2");Assert.Equal(HttpStatusCode.Conflict,(await admin.PostAsJsonAsync(ruta,new {idOperacion=Guid.NewGuid(),documentoId=siguiente})).StatusCode);
    }
    [Fact]
    public async Task OficialFirmadaRevisadaPermiteLlegadaYNoReutilizaFirmaEnOtraReserva()
    {
        using var app=App();var (reserva,participante)=Reserva(app);var doc=await Documento(app,true);var f=await Firmar(app,reserva,participante,doc);using var personal=app.Cliente("recepcion");
        var reloj=(RelojDisponibilidad)app.Services.GetRequiredService<TimeProvider>();reloj.Ahora=DateTimeOffset.Parse("2026-12-15T16:00:00Z");
        var estado=await personal.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas");Assert.False(estado!.Completas);
        var datos=new {idOperacion=Guid.NewGuid(),version=app.Leer(db=>db.ReservasWeb.Single(r=>r.Id==reserva).VersionAsistencia)};
        Assert.Equal(HttpStatusCode.Conflict,(await personal.PostAsJsonAsync($"/api/reservas/administracion/{reserva}/llegada",datos)).StatusCode);
        await Revisar(app,f.Id,true);estado=await personal.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas");Assert.True(estado!.Completas);
        (await personal.PostAsJsonAsync($"/api/reservas/administracion/{reserva}/llegada",datos)).EnsureSuccessStatusCode();
        Assert.Equal(EstadoAsistenciaReserva.Utilizada,app.Leer(db=>db.ReservasWeb.Single(r=>r.Id==reserva).EstadoAsistencia));
        var otra=app.Reserva(false);using var scope=app.Services.CreateScope();Assert.False(await scope.ServiceProvider.GetRequiredService<IResponsivasReserva>().CompletasAsync(otra,default));
    }

    [Fact]
    public async Task OrganizadorNoFirmaNiDescargaLaResponsivaDeOtroAdulto()
    {
        using var app=App();var (reserva,_)=Reserva(app);var otro=app.Leer(db=>{db.PerfilesUsuario.Single(u=>u.Id==PerfilesFactory.RecepcionId).Rol=RolUsuario.Cliente;var c=new ClientePersona {Id=Guid.NewGuid(),UsuarioId=PerfilesFactory.RecepcionId,NumeroCliente="695184237",Nacimiento=new(1980,1,1),CreadoEnUtc=DateTime.UtcNow};db.Add(c);var p=new ParticipanteReserva {Id=Guid.NewGuid(),ReservaId=reserva,LineaId=db.LineasTiro.Skip(1).First().Id,Nombre="Recepcion",Nacimiento=c.Nacimiento.Value,ClientePersonaId=c.Id,NumeroCliente=c.NumeroCliente};db.Add(p);db.SaveChanges();return p.Id;});
        var doc=await Documento(app,true);using var comprador=app.Cliente("cliente");using var adulto=app.Cliente("recepcion");
        var datos=new {idOperacion=Guid.NewGuid(),documentoId=doc,acepto=true,trazos=Trazo()};var ruta=$"/api/reservas/{reserva}/responsivas/{otro}/firmas";
        Assert.Equal(HttpStatusCode.NotFound,(await comprador.PostAsJsonAsync(ruta,datos)).StatusCode);var r=await adulto.PostAsJsonAsync(ruta,datos);r.EnsureSuccessStatusCode();var f=(await r.Content.ReadFromJsonAsync<ResponsivaFirmadaConsulta>())!;
        Assert.Equal(HttpStatusCode.NotFound,(await comprador.GetAsync($"/api/responsivas/firmas/{f.Id}")).StatusCode);Assert.Equal(HttpStatusCode.NotFound,(await comprador.GetAsync($"/api/responsivas/firmas/{f.Id}/descarga")).StatusCode);
        var estado=await comprador.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas");Assert.Null(estado!.Participantes.Single(p=>p.ParticipanteId==otro).FirmaId);Assert.False(estado.Participantes.Single(p=>p.ParticipanteId==otro).PuedeConsultar);
        var pendientes=await adulto.GetFromJsonAsync<PaginaConsulta<PendienteResponsivaConsulta>>("/api/responsivas/pendientes");Assert.Equal(otro,Assert.Single(pendientes!.Elementos).ParticipanteId);
    }

    [Fact]
    public async Task AdultoSinDocumentoPuedeLlegarYNoApareceEnPendientes()
    {
        using var app = App(false);
        var (reserva, participante) = Reserva(app);
        using var cliente = app.Cliente("cliente");
        using var personal = app.Cliente("recepcion");
        app.Leer(db => {
            var p = db.ParticipantesReserva.Single(x=>x.Id==participante);
            p.Nacimiento = new DateOnly(2008,12,15);
            db.Set<ClientePersona>().Single(x=>x.Id==p.ClientePersonaId).Nacimiento = p.Nacimiento;
            return db.SaveChanges();
        });
        var estado = (await cliente.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas"))!;
        Assert.True(estado.Completas);
        Assert.Null(estado.MotivoBloqueo);
        var adulto = Assert.Single(estado.Participantes);
        Assert.Equal("NoRequiere",adulto.Estado);
        Assert.False(adulto.PuedeFirmar);
        Assert.Empty(adulto.CamposRequeridos);
        var pendientes = await cliente.GetFromJsonAsync<JsonElement>("/api/responsivas/pendientes");
        Assert.Equal(0, pendientes.GetProperty("total").GetInt32());
        ((RelojDisponibilidad)app.Services.GetRequiredService<TimeProvider>()).Ahora=DateTimeOffset.Parse("2026-12-15T16:00:00Z");
        var datos=new {idOperacion=Guid.NewGuid(),version=app.Leer(db=>db.ReservasWeb.Single(r=>r.Id==reserva).VersionAsistencia)};
        (await personal.PostAsJsonAsync($"/api/reservas/administracion/{reserva}/llegada",datos)).EnsureSuccessStatusCode();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TutorFirmaPorMenorYLaReglaAdultaEsConfigurable(bool exigirAdultos)
    {
        using var app=App(exigirAdultos);var (reserva,adulto)=Reserva(app);var menor=app.Leer(db=>{var c=new ClientePersona {Id=Guid.NewGuid(),TutorUsuarioId=PerfilesFactory.ClienteId,NombreMenor="Hijo",NumeroCliente="695184237",Nacimiento=new(2014,1,1),CreadoEnUtc=DateTime.UtcNow};db.Add(c);var p=new ParticipanteReserva {Id=Guid.NewGuid(),ReservaId=reserva,LineaId=db.LineasTiro.Skip(1).First().Id,Nombre="Hijo",Nacimiento=c.Nacimiento.Value,ClientePersonaId=c.Id,NumeroCliente=c.NumeroCliente,TutorNombre="Cliente de prueba",TutorNacimiento=new(2000,1,1)};db.Add(p);db.SaveChanges();return p.Id;});
        var doc=await Documento(app,true);
        using var titular=app.Cliente("cliente");
        var pendientes=await titular.GetFromJsonAsync<JsonElement>("/api/responsivas/pendientes");
        Assert.Equal(exigirAdultos?2:1,pendientes.GetProperty("total").GetInt32());
        var f=await Firmar(app,reserva,menor,doc);
        Assert.False((await titular.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas"))!.Completas);Assert.True(f.EsTutor);Assert.Equal(12,f.EdadParticipante);Assert.Equal("Cliente de prueba",f.NombreFirmante);await Revisar(app,f.Id,true);
        using var recepcion=app.Cliente("recepcion");
        Assert.Equal(!exigirAdultos,(await recepcion.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas"))!.Completas);
        if(!exigirAdultos)
        {
            var solicitud=new { idOperacion=Guid.NewGuid(),documentoId=doc,acepto=true,trazos=Trazo() };
            Assert.Equal(HttpStatusCode.Conflict,(await titular.PostAsJsonAsync($"/api/reservas/{reserva}/responsivas/{adulto}/firmas",solicitud)).StatusCode);
            return;
        }
        var propia=await Firmar(app,reserva,adulto,doc);await Revisar(app,propia.Id,true);Assert.True((await recepcion.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas"))!.Completas);
    }

    [Fact]
    public async Task RechazoPermiteNuevaFirmaSinSobrescribirLaEvidenciaYConservaVersionDelTexto()
    {
        using var app=App();var (reserva,participante)=Reserva(app);var doc=await Documento(app,true);var primera=await Firmar(app,reserva,participante,doc);await Revisar(app,primera.Id,false,"Firma ilegible");
        await Documento(app,true,"v2");using var cliente=app.Cliente("cliente");var estado=await cliente.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas");Assert.Equal(doc,estado!.Documento!.Id);
        var nueva=await Firmar(app,reserva,participante,doc);Assert.Equal(2,nueva.Secuencia);Assert.NotEqual(primera.Id,nueva.Id);await Revisar(app,nueva.Id,true);Assert.True((await cliente.GetFromJsonAsync<EstadoResponsivasReserva>($"/api/reservas/{reserva}/responsivas"))!.Completas);
        var antigua=await cliente.GetFromJsonAsync<ResponsivaFirmadaConsulta>($"/api/responsivas/firmas/{primera.Id}");Assert.False(antigua!.Revision!.Aprobada);Assert.Equal(2,app.Leer(db=>db.Set<ResponsivaFirmada>().Count()));
        var historial=await cliente.GetFromJsonAsync<PaginaConsulta<HistorialFirmaResponsivaConsulta>>($"/api/reservas/{reserva}/responsivas/firmas");Assert.Equal(2,historial!.Total);Assert.Equal(nueva.Id,historial.Elementos[0].Id);
    }

    [Fact]
    public async Task DescargaPrivadaIncluyeFirmaTextoExactoYEscapaHtml()
    {
        using var app=App();var (reserva,participante)=Reserva(app);var doc=await Documento(app,false,texto:"Documento de prueba con acentos: aceptación. <script>alert('x')</script>");var f=await Firmar(app,reserva,participante,doc);using var cliente=app.Cliente("cliente");using var publico=app.Cliente(null);
        var r=await cliente.GetAsync($"/api/responsivas/firmas/{f.Id}/descarga");r.EnsureSuccessStatusCode();Assert.Equal("text/html",r.Content.Headers.ContentType!.MediaType);Assert.Equal("attachment",r.Content.Headers.ContentDisposition!.DispositionType);var texto=await r.Content.ReadAsStringAsync();Assert.Contains("<svg",texto);Assert.Contains("&lt;script&gt;",texto);Assert.DoesNotContain("<script>",texto);Assert.Contains(f.EvidenciaHash,texto);Assert.Contains("DOCUMENTO DE PRUEBA",texto);
        Assert.Equal(HttpStatusCode.Unauthorized,(await publico.GetAsync($"/api/responsivas/firmas/{f.Id}/descarga")).StatusCode);
    }

    [Fact]
    public async Task FirmaEsIdempotenteExigeAceptacionYTrazoYNoAdmiteDocumentosOficialesSinReferencia()
    {
        using var app=App();var (reserva,p)=Reserva(app);var doc=await Documento(app,false);using var cliente=app.Cliente("cliente");var ruta=$"/api/reservas/{reserva}/responsivas/{p}/firmas";
        Assert.Equal(HttpStatusCode.BadRequest,(await cliente.PostAsJsonAsync(ruta,new {idOperacion=Guid.NewGuid(),documentoId=doc,acepto=false,trazos=Trazo()})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await cliente.PostAsJsonAsync(ruta,new {idOperacion=Guid.NewGuid(),documentoId=doc,acepto=true,trazos=Array.Empty<object>()})).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await cliente.PostAsJsonAsync(ruta,new {idOperacion=Guid.NewGuid(),documentoId=doc,acepto=true,trazos=new[]{new[]{new{x=0,y=0},new{x=601,y=50}}}})).StatusCode);
        var datos=new {idOperacion=Guid.NewGuid(),documentoId=doc,acepto=true,trazos=Trazo()};(await cliente.PostAsJsonAsync(ruta,datos)).EnsureSuccessStatusCode();(await cliente.PostAsJsonAsync(ruta,datos)).EnsureSuccessStatusCode();Assert.Single(app.Leer(db=>db.Set<ResponsivaFirmada>().ToList()));
        using var admin=app.Cliente("admin");Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsJsonAsync("/api/administracion/responsivas/documentos",new {idOperacion=Guid.NewGuid(),codigoVersion="oficial-sin-referencia",titulo="Responsiva",textoMarkdown="Este texto todavía no tiene aprobación del cliente.",esOficial=true})).StatusCode);
    }
    [Fact]
    public async Task DocumentoDePruebaFirmadoYRevisadoNoHabilitaLlegada()
    {
        using var app=App();var (reserva,participante)=Reserva(app);using var admin=app.Cliente("admin");using var cliente=app.Cliente("cliente");using var recepcion=app.Cliente("recepcion");
        var r=await admin.PostAsJsonAsync("/api/administracion/responsivas/documentos",new {idOperacion=Guid.NewGuid(),codigoVersion="demo-1",titulo="Documento de prueba",textoMarkdown="Texto de demostración, pendiente de aprobación del cliente.",esOficial=false});r.EnsureSuccessStatusCode();
        var doc=(await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        (await admin.PutAsJsonAsync("/api/administracion/responsivas/documento-activo",new {version=Guid.Empty,documentoId=doc})).EnsureSuccessStatusCode();
        var firma=await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/responsivas/{participante}/firmas",new {idOperacion=Guid.NewGuid(),documentoId=doc,acepto=true,trazos=Trazo()});firma.EnsureSuccessStatusCode();var id=(await firma.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        (await recepcion.PostAsJsonAsync($"/api/administracion/responsivas/firmas/{id}/revision",new {idOperacion=Guid.NewGuid(),aprobada=true})).EnsureSuccessStatusCode();
        var estado=await recepcion.GetFromJsonAsync<JsonElement>($"/api/reservas/{reserva}/responsivas");Assert.False(estado.GetProperty("completas").GetBoolean());
    }
    [Fact]
    public async Task F38SeparaParticipantesYProtegeLosDatosDelMenor()
    {
        using var app = App();
        var (reserva, adulto) = Reserva(app);
        var menor = app.Leer(db =>
        {
            var hijo = new ClientePersona { Id=Guid.NewGuid(), TutorUsuarioId=PerfilesFactory.ClienteId,
                NombreMenor="Hijo", NumeroCliente="695184237", Nacimiento=new(2014,1,1), CreadoEnUtc=DateTime.UtcNow };
            db.Add(hijo);
            var p = new ParticipanteReserva { Id=Guid.NewGuid(), ReservaId=reserva, LineaId=db.LineasTiro.Skip(1).First().Id,
                Nombre="Hijo", Nacimiento=hijo.Nacimiento.Value, ClientePersonaId=hijo.Id, NumeroCliente=hijo.NumeroCliente,
                TutorNombre="Cliente de prueba", TutorNacimiento=new(2000,1,1) };
            db.Add(p);
            db.SaveChanges();
            return p.Id;
        });
        using var cliente = app.Cliente("cliente");
        using var admin = app.Cliente("admin");
        var baseUrl = $"/api/reservas/{reserva}/responsivas";
        var doc = await Documento(app,true,"M1",aplicaA:"Menores",lugar:"Sede Norte");
        var estado = (await cliente.GetFromJsonAsync<EstadoResponsivasReserva>(baseUrl))!;
        Assert.Null(estado.Documento);
        Assert.False(estado.Participantes.Single(p=>p.ParticipanteId==adulto).PuedeFirmar);
        var ficha = estado.Participantes.Single(p=>p.ParticipanteId==menor);
        Assert.Equal("Menores",ficha.Documento!.AplicaA);
        Assert.Equal(8,ficha.CamposRequeridos.Count);
        var datos = new DatosResponsiva(null,"<script>Privado</script>","Madre","5551234567","INE","F123",
            new("Contacto","5550000000","Tía"));
        var firma = new { idOperacion=Guid.NewGuid(), documentoId=doc, acepto=true, trazos=Trazo(), datos };
        var ruta = $"{baseUrl}/{menor}/firmas";
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync($"{baseUrl}/{adulto}/firmas",firma)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await cliente.PostAsJsonAsync(ruta,firma with { datos=datos with { Lugar="Otra" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await cliente.PostAsJsonAsync(ruta,firma with { datos=datos with { ContactoEmergencia=null } })).StatusCode);
        var respuesta = await cliente.PostAsJsonAsync(ruta,firma);
        respuesta.EnsureSuccessStatusCode();
        var evidencia = (await respuesta.Content.ReadFromJsonAsync<ResponsivaFirmadaConsulta>())!;
        Assert.Equal("Sede Norte",evidencia.Datos!.Lugar);
        (await cliente.PostAsJsonAsync(ruta,firma)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.PostAsJsonAsync(ruta,firma with { datos=datos with { Telefono="Otro" } })).StatusCode);
        Assert.DoesNotContain("Privado",await admin.GetStringAsync(baseUrl));
        var descarga = await admin.GetStringAsync($"/api/responsivas/firmas/{evidencia.Id}/descarga");
        Assert.Contains("&lt;script&gt;Privado",descarga);
        Assert.Contains("F123",descarga);
        await Revisar(app,evidencia.Id,true);
        await Documento(app,true,"M2",aplicaA:"Menores");
        var docAdulto = await Documento(app,true,"A1",aplicaA:"Adultos");
        estado = (await admin.GetFromJsonAsync<EstadoResponsivasReserva>(baseUrl))!;
        Assert.Equal(doc,estado.Participantes.Single(p=>p.ParticipanteId==menor).Documento!.Id);
        Assert.Equal("lugar",Assert.Single(estado.Participantes.Single(p=>p.ParticipanteId==adulto).CamposRequeridos).Clave);
        var respuestaAdulto = await cliente.PostAsJsonAsync($"{baseUrl}/{adulto}/firmas",firma with {
            idOperacion=Guid.NewGuid(), documentoId=docAdulto, datos=new DatosResponsiva("Sede Norte") });
        respuestaAdulto.EnsureSuccessStatusCode();
        Assert.False((await admin.GetFromJsonAsync<EstadoResponsivasReserva>(baseUrl))!.Completas);
        await Revisar(app,(await respuestaAdulto.Content.ReadFromJsonAsync<ResponsivaFirmadaConsulta>())!.Id,true);
        Assert.True((await admin.GetFromJsonAsync<EstadoResponsivasReserva>(baseUrl))!.Completas);
        app.Leer(db => {
            db.Set<ResponsivaFirmada>().Single(f=>f.Id==evidencia.Id).Datos=JsonSerializer.SerializeToElement(new DatosResponsiva("Alterado"));
            return db.SaveChanges();
        });
        Assert.False((await admin.GetFromJsonAsync<EstadoResponsivasReserva>(baseUrl))!.Completas);
        Assert.Equal(HttpStatusCode.Conflict,(await cliente.GetAsync($"/api/responsivas/firmas/{evidencia.Id}")).StatusCode);
    }

    private static MercadoPagoApiTests.AppPago App(bool exigirAdultos=true)=>new(s=>{s.Configure<ResponsivasOptions>(o=>o.AdultosRequierenResponsiva=exigirAdultos);s.RemoveAll<TimeProvider>();s.AddSingleton<TimeProvider>(new RelojDisponibilidad(DateTimeOffset.Parse("2026-12-15T15:00:00Z")));});
    private static object Trazo()=>new[]{new[]{new{x=10,y=10},new{x=70,y=80},new{x=100,y=20}}};
    private static async Task<Guid> Documento(MercadoPagoApiTests.AppPago app,bool oficial,string codigo="v1",string? texto=null,string aplicaA="General",string? lugar=null){using var admin=app.Cliente("admin");var r=await admin.PostAsJsonAsync("/api/administracion/responsivas/documentos",new {idOperacion=Guid.NewGuid(),codigoVersion=codigo,aplicaA,lugar,titulo="Responsiva de prueba",textoMarkdown=texto??"Texto usado solamente en las pruebas automatizadas.",esOficial=oficial,referenciaAprobacionCliente=oficial?"Referencia ficticia en prueba aislada":null});r.EnsureSuccessStatusCode();var id=(await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();var activa=(await admin.GetFromJsonAsync<DocumentoActivoResponsivaConsulta>("/api/responsivas/documento-activo"))!;(await admin.PutAsJsonAsync("/api/administracion/responsivas/documento-activo",new {version=activa.Version,documentoId=id})).EnsureSuccessStatusCode();return id;}
    private static async Task<ResponsivaFirmadaConsulta> Firmar(MercadoPagoApiTests.AppPago app,Guid reserva,Guid participante,Guid doc){using var cliente=app.Cliente("cliente");var r=await cliente.PostAsJsonAsync($"/api/reservas/{reserva}/responsivas/{participante}/firmas",new {idOperacion=Guid.NewGuid(),documentoId=doc,acepto=true,trazos=Trazo()});r.EnsureSuccessStatusCode();return (await r.Content.ReadFromJsonAsync<ResponsivaFirmadaConsulta>())!;}
    private static async Task Revisar(MercadoPagoApiTests.AppPago app,Guid firma,bool aprobada,string? motivo=null){using var admin=app.Cliente("admin");var datos=new {idOperacion=Guid.NewGuid(),aprobada,motivo};var ruta=$"/api/administracion/responsivas/firmas/{firma}/revision";(await admin.PostAsJsonAsync(ruta,datos)).EnsureSuccessStatusCode();(await admin.PostAsJsonAsync(ruta,datos)).EnsureSuccessStatusCode();}
    private static (Guid Reserva,Guid Participante) Reserva(MercadoPagoApiTests.AppPago app)
    {
        var id=app.Reserva(false);return app.Leer(db=>{var persona=new ClientePersona {Id=Guid.NewGuid(),NumeroCliente="824716953",UsuarioId=PerfilesFactory.ClienteId,Nacimiento=new(2000,1,1),CreadoEnUtc=DateTime.UtcNow};db.Add(persona);var r=db.ReservasWeb.Single(x=>x.Id==id);r.Fecha=new(2026,12,15);r.Hora=new(11,0);r.InicioUtc=DateTime.Parse("2026-12-15T16:00:00Z").ToUniversalTime();r.FinActividadUtc=r.InicioUtc.AddMinutes(10);r.FinOcupacionUtc=r.InicioUtc.AddMinutes(15);r.PagoConfirmadoEnUtc=DateTime.Parse("2026-12-15T15:00:00Z").ToUniversalTime();var p=db.ParticipantesReserva.Single(p=>p.ReservaId==id);p.Nombre="Cliente de prueba";p.ClientePersonaId=persona.Id;p.NumeroCliente=persona.NumeroCliente;db.PagosReserva.Add(new PagoReserva {Id=Guid.NewGuid(),ReservaId=id,Importe=100,Estado=EstadoPago.Confirmado,ConfirmadoEnUtc=r.PagoConfirmadoEnUtc,CreadoEnUtc=r.PagoConfirmadoEnUtc.Value});db.SaveChanges();return(id,p.Id);});
    }
}
