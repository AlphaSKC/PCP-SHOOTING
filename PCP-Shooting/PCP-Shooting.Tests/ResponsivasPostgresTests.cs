using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Persistence.Services;
using Xunit;
namespace PCP_Shooting.Tests;

public sealed class ResponsivasPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task EvidenciaJsonbInmutableTransicionOficialYRevisionSeConservanConRollback()
    {
        await using var db=fixture.CrearContext();Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
        await db.Database.OpenConnectionAsync();async Task Sql(string sql){await using var c=db.Database.GetDbConnection().CreateCommand();c.CommandText=sql;await c.ExecuteNonQueryAsync();}
        var migracion=new BaseResponsivasReservas();foreach(var c in db.GetService<IMigrationsSqlGenerator>().Generate(migracion.DownOperations,db.Model))await Sql(c.CommandText);foreach(var c in db.GetService<IMigrationsSqlGenerator>().Generate(migracion.UpOperations,db.Model))await Sql(c.CommandText);
        var f38 = new F38ResponsivasPorTipo();
        foreach(var c in db.GetService<IMigrationsSqlGenerator>().Generate(f38.UpOperations,db.Model)) await Sql(c.CommandText);
        foreach(var operaciones in new[]{f38.DownOperations,f38.UpOperations})
            foreach(var c in db.GetService<IMigrationsSqlGenerator>().Generate(operaciones,db.Model))await Sql(c.CommandText);
        var reloj=new RelojDisponibilidad(DateTimeOffset.UtcNow);var admin=new PerfilUsuario {Id=Guid.NewGuid(),Nombre="Personal",Rol=RolUsuario.Administrador};var usuario=new PerfilUsuario {Id=Guid.NewGuid(),Nombre="Firmante"};db.AddRange(admin,usuario);
        var persona=new ClientePersona {Id=Guid.NewGuid(),UsuarioId=usuario.Id,NumeroCliente="926418357",Nacimiento=new(2000,1,1),CreadoEnUtc=reloj.Ahora.UtcDateTime};db.Add(persona);
        var paquete=new Paquete {Id=Guid.NewGuid(),Codigo="RESP-PG",Nombre="Actividad",IncluyeMarkdown="Actividad",Activo=true,PrecioPorPersona=100,Version=Guid.NewGuid(),CreadoEnUtc=reloj.Ahora.UtcDateTime,ActualizadoEnUtc=reloj.Ahora.UtcDateTime};db.Add(paquete);
        var inicio=reloj.Ahora.AddHours(1);var local=TimeZoneInfo.ConvertTime(inicio,TimeZoneInfo.FindSystemTimeZoneById("America/Cancun")).DateTime;
        var r=new ReservaWeb {Id=Guid.NewGuid(),UsuarioId=usuario.Id,CreadoPorId=usuario.Id,PaqueteId=paquete.Id,PaqueteVersion=paquete.Version,CodigoPaquete=paquete.Codigo,NombrePaquete=paquete.Nombre,IncluyeMarkdown="Actividad",SolicitudHash="HASH",ZonaHoraria="America/Cancun",Fecha=DateOnly.FromDateTime(local),Hora=TimeOnly.FromDateTime(local),InicioUtc=inicio.UtcDateTime,FinActividadUtc=inicio.AddMinutes(10).UtcDateTime,FinOcupacionUtc=inicio.AddMinutes(15).UtcDateTime,CreadoEnUtc=reloj.Ahora.UtcDateTime,VencePagoEnUtc=inicio.UtcDateTime,PrecioPorPersona=100,Total=100,PagoConfirmadoEnUtc=reloj.Ahora.UtcDateTime};
        var p=new ParticipanteReserva {Id=Guid.NewGuid(),LineaId=await db.LineasTiro.Select(l=>l.Id).FirstAsync(),Nombre=usuario.Nombre,Nacimiento=persona.Nacimiento.Value,ClientePersonaId=persona.Id,NumeroCliente=persona.NumeroCliente};r.Participantes.Add(p);db.Add(r);db.PagosReserva.Add(new PagoReserva {Id=Guid.NewGuid(),ReservaId=r.Id,Importe=100,Estado=EstadoPago.Confirmado,ConfirmadoEnUtc=reloj.Ahora.UtcDateTime,CreadoEnUtc=reloj.Ahora.UtcDateTime});await db.SaveChangesAsync();db.ChangeTracker.Clear();
        var servicio=new ResponsivasService(db,new TransaccionesPersistence(db),reloj,Microsoft.Extensions.Options.Options.Create(new ResponsivasOptions {AdultosRequierenResponsiva=true}));
        async Task<Guid> Crear(bool oficial,string codigo){var d=await servicio.CrearDocumentoAsync(admin.Id,new CrearDocumentoResponsiva {IdOperacion=Guid.NewGuid(),AplicaA="Adultos",Lugar="Sede de prueba",CodigoVersion=codigo,Titulo="Responsiva",TextoMarkdown="Texto de prueba: aceptación, información y revisión.",EsOficial=oficial,ReferenciaAprobacionCliente=oficial?"Referencia ficticia de prueba aislada":null},default);await servicio.ActivarAsync(admin.Id,new ActivarDocumentoResponsiva {Version=(await servicio.ActivoAsync(default)).Version,DocumentoId=d.Id},default);return d.Id;}
        FirmarResponsiva Datos(Guid doc)=>new(){IdOperacion=Guid.NewGuid(),DocumentoId=doc,Acepto=true,Trazos=[[new(){X=10.00m,Y=20.50m},new(){X=100.25m,Y=70.00m}]]};
        var demo=await Crear(false,"demo-pg");var anterior=await servicio.FirmarAsync(usuario.Id,r.Id,p.Id,Datos(demo),default);await servicio.RevisarAsync(admin.Id,anterior.Id,new(){IdOperacion=Guid.NewGuid(),Aprobada=true},default);Assert.False(await servicio.CompletasAsync(r.Id,default));
        var oficial=await Crear(true,"oficial-pg");await servicio.PasarAOficialAsync(admin.Id,r.Id,new(){IdOperacion=Guid.NewGuid(),DocumentoId=oficial},default);
        Assert.Equal(demo,(await servicio.ConsultarFirmaAsync(usuario.Id,anterior.Id,default)).Documento.Id);
        var firma=await servicio.FirmarAsync(usuario.Id,r.Id,p.Id,Datos(oficial),default);Assert.Equal(2,firma.Secuencia);Assert.Equal("Sede de prueba",firma.Datos!.Lugar);
        await Sql("CREATE FUNCTION fallo_revision_responsiva() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'Fallo de prueba'; END $$; CREATE TRIGGER fallo_revision_responsiva BEFORE INSERT ON \"RevisionesResponsiva\" FOR EACH ROW EXECUTE FUNCTION fallo_revision_responsiva();");
        var datosRevision=new RevisarResponsiva {IdOperacion=Guid.NewGuid(),Aprobada=true};await Assert.ThrowsAsync<DbUpdateException>(()=>servicio.RevisarAsync(admin.Id,firma.Id,datosRevision,default));db.ChangeTracker.Clear();Assert.False(await servicio.CompletasAsync(r.Id,default));
        await Sql("DROP TRIGGER fallo_revision_responsiva ON \"RevisionesResponsiva\"; DROP FUNCTION fallo_revision_responsiva();");await servicio.RevisarAsync(admin.Id,firma.Id,datosRevision,default);Assert.True(await servicio.CompletasAsync(r.Id,default));
        Assert.NotEmpty(await servicio.DescargarAsync(usuario.Id,firma.Id,default));
        Assert.Equal(2,(await servicio.HistorialAsync(usuario.Id,r.Id,new FiltroPagina(),default)).Total);

        var hijo = new ClientePersona { Id=Guid.NewGuid(), TutorUsuarioId=usuario.Id, NombreMenor="Menor",
            NumeroCliente="983271654", Nacimiento=r.Fecha.AddYears(-12), CreadoEnUtc=reloj.Ahora.UtcDateTime };
        var menor = new ParticipanteReserva { Id=Guid.NewGuid(), ReservaId=r.Id, Nombre=hijo.NombreMenor,
            Nacimiento=hijo.Nacimiento.Value, ClientePersonaId=hijo.Id, NumeroCliente=hijo.NumeroCliente,
            TutorNombre=usuario.Nombre, TutorNacimiento=persona.Nacimiento,
            LineaId=await db.LineasTiro.Where(l=>l.Id!=p.LineaId).Select(l=>l.Id).FirstAsync() };
        db.AddRange(hijo,menor);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        Assert.False(await servicio.CompletasAsync(r.Id,default));
        var carta=await servicio.CrearDocumentoAsync(admin.Id,new CrearDocumentoResponsiva {
            IdOperacion=Guid.NewGuid(), AplicaA="Menores", CodigoVersion="menor-pg", Titulo="Menor",
            TextoMarkdown="Ejemplo para verificación en PostgreSQL.",EsOficial=true,
            ReferenciaAprobacionCliente="Simulada en esquema de prueba" },default);
        await servicio.ActivarAsync(admin.Id,new() { Version=(await servicio.ActivoAsync(default)).Version,DocumentoId=carta.Id },default);
        var evidencia=await servicio.FirmarAsync(usuario.Id,r.Id,menor.Id,new FirmarResponsiva {
            IdOperacion=Guid.NewGuid(), DocumentoId=carta.Id,Acepto=true,Trazos=Datos(carta.Id).Trazos,
            Datos=new("Sede","Ninguna","Padre","5551234567","INE","E001",new("Contacto","5550000000","Tía")) },default);
        db.ChangeTracker.Clear();
        var soloMenores = new ResponsivasService(db,new TransaccionesPersistence(db),reloj,Microsoft.Extensions.Options.Options.Create(new ResponsivasOptions()));
        Assert.Equal(menor.Id,Assert.Single((await soloMenores.PendientesAsync(usuario.Id,new FiltroPagina(),default)).Elementos).ParticipanteId);
        Assert.Equal("Tía",(await servicio.ConsultarFirmaAsync(admin.Id,evidencia.Id,default)).Datos!.ContactoEmergencia!.Parentesco);
        await servicio.RevisarAsync(admin.Id,evidencia.Id,new(){IdOperacion=Guid.NewGuid(),Aprobada=true},default);
        Assert.True(await servicio.CompletasAsync(r.Id,default));
        await Assert.ThrowsAsync<Npgsql.PostgresException>(()=>Sql(f38.DownOperations.OfType<SqlOperation>().First().Sql));
        (await db.Set<DocumentoResponsiva>().SingleAsync(d=>d.Id==oficial)).Titulo="Alterado";await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());db.ChangeTracker.Clear();
        Assert.Equal(6,await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname=current_schema() AND c.relname IN ('DocumentosResponsiva','ConfiguracionResponsivas','ExpedientesResponsiva','ResponsivasFirmadas','RevisionesResponsiva','CambiosDocumentoResponsiva') AND c.relrowsecurity
              AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
            """).SingleAsync());
        await Assert.ThrowsAsync<Npgsql.PostgresException>(()=>Sql(migracion.DownOperations.OfType<SqlOperation>().First().Sql));
    }
}
