using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Services;
using PCP_Shooting.Persistence.Migrations;
using PCP_Shooting.Persistence.Models;
using PCP_Shooting.Persistence.Services;
using Xunit;

namespace PCP_Shooting.Tests;

public sealed class LlegadasPostgresTests(PostgresEscriturasFixture fixture) : IClassFixture<PostgresEscriturasFixture>
{
    [PostgresFact]
    public async Task MigracionPrivadaYLlegadaAtomicaConRollbackInventarioFidelidadYCanje()
    {
        await using var db=fixture.CrearContext();
        Assert.Matches("^pcp_test_[a-f0-9]{32}$",await db.Database.SqlQueryRaw<string>("SELECT current_schema() AS \"Value\"").SingleAsync());
        // Reconstrucción solo en el esquema temporal verificado, todavía sin reservas.
        var generador=db.GetService<IMigrationsSqlGenerator>();
        foreach(var comando in generador.Generate(new LlegadasYFidelidad().DownOperations,db.Model))await db.Database.ExecuteSqlRawAsync(comando.CommandText);
        foreach(var comando in generador.Generate(new LlegadasYFidelidad().UpOperations,db.Model))await db.Database.ExecuteSqlRawAsync(comando.CommandText);
        Assert.Equal(1,await db.Database.SqlQueryRaw<int>("""
            SELECT count(*)::int AS "Value" FROM pg_class c JOIN pg_namespace n ON n.oid=c.relnamespace
            WHERE n.nspname=current_schema() AND c.relname='OperacionesAsistencia' AND c.relrowsecurity
            AND NOT has_table_privilege('anon',c.oid,'SELECT') AND NOT has_table_privilege('authenticated',c.oid,'SELECT')
            """).SingleAsync());
        var actor=Guid.NewGuid();var usuario=Guid.NewGuid();
        db.PerfilesUsuario.AddRange(new PerfilUsuario{Id=actor,Nombre="Operador",Rol=RolUsuario.Administrador},new PerfilUsuario{Id=usuario,Nombre="Cliente"});
        var cfg=await db.Set<ConfiguracionFidelidad>().SingleAsync();cfg.Activa=true;cfg.VisitasRequeridas=2;cfg.Recompensa="Detalle";
        await db.SaveChangesAsync();
        var reloj=new RelojDisponibilidad(new DateTimeOffset(2026,12,2,17,0,0,TimeSpan.Zero));
        var firmas=new LlegadasTests.Firmadas();var tx=new TransaccionesPersistence(db);var fidelidad=new FidelidadService(db,tx,reloj,firmas);
        var equipos = new EquipoCartaqService(db, tx, reloj, Microsoft.Extensions.Options.Options.Create(new ClipSandboxOptions()));
        var servicio=new LlegadasService(db,tx,reloj,new EphemeralDataProtectionProvider(),firmas,fidelidad,equipos);
        await fidelidad.AjustarAsync(actor,usuario,new(){IdOperacion=Guid.NewGuid(),Cambio=1,Motivo="Saldo inicial"},default);
        async Task<ReservaWeb> Crear()
        {
            var inicio=reloj.Ahora.UtcDateTime;var r=new ReservaWeb{Id=Guid.NewGuid(),UsuarioId=usuario,CreadoPorId=actor,PaqueteId=Guid.NewGuid(),CodigoPaquete="PRUEBA",NombrePaquete="Actividad",IncluyeMarkdown="Actividad",SolicitudHash="prueba",ZonaHoraria="America/Cancun",Fecha=new(2026,12,2),Hora=new(12,0),InicioUtc=inicio,FinActividadUtc=inicio.AddMinutes(10),FinOcupacionUtc=inicio.AddMinutes(15),CreadoEnUtc=inicio.AddHours(-2),VencePagoEnUtc=inicio.AddHours(-1),PagoConfirmadoEnUtc=inicio.AddHours(-1),PrecioPorPersona=100,Total=100};
            var producto=new Producto{Id=Guid.NewGuid(),Sku=Guid.NewGuid().ToString("N"),Nombre="Consumible",Categoria=CategoriaProducto.Consumible};db.Add(producto);
            r.Participantes.Add(new(){Id=Guid.NewGuid(),LineaId=await db.LineasTiro.Select(l=>l.Id).FirstAsync(),Nombre="Cliente",Nacimiento=new(2000,1,1)});
            r.Consumibles.Add(new(){Id=Guid.NewGuid(),ProductoId=producto.Id,Sku=producto.Sku,Nombre=producto.Nombre,CantidadPorPersona=2,CantidadTotal=2});db.Add(r);
            db.MovimientosInventario.Add(new(){Id=Guid.NewGuid(),ProductoId=producto.Id,Tipo=TipoMovimientoInventario.Entrada,VariacionCantidad=5,RegistradoEnUtc=inicio});await db.SaveChangesAsync();return r;
        }
        var reserva=await Crear();var qr=await servicio.QrAsync(usuario,reserva.Id,default);var datos=new RegistrarAsistencia(Guid.NewGuid(),reserva.VersionAsistencia,qr.Contenido);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE FUNCTION pcp_fallo_llegada() RETURNS trigger LANGUAGE plpgsql AS $fn$
            BEGIN RAISE EXCEPTION 'Fallo simulado' USING ERRCODE='23505'; END $fn$;
            CREATE TRIGGER pcp_fallo_llegada BEFORE INSERT ON "OperacionesAsistencia" FOR EACH ROW EXECUTE FUNCTION pcp_fallo_llegada();
            """);
        var fallo=await Assert.ThrowsAsync<OperacionException>(()=>servicio.RegistrarAsync(actor,reserva.Id,datos,false,default));Assert.Equal(409,fallo.Status);
        Assert.Equal(EstadoAsistenciaReserva.Pendiente,(await db.ReservasWeb.SingleAsync()).EstadoAsistencia);
        Assert.Empty(await db.MovimientosInventario.Where(m=>m.Tipo==TipoMovimientoInventario.Salida).ToListAsync());Assert.Empty(await db.Set<RecompensaFidelidad>().ToListAsync());Assert.Equal(1,(await db.Set<TarjetaFidelidad>().SingleAsync()).Sellos);
        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER pcp_fallo_llegada ON \"OperacionesAsistencia\"; DROP FUNCTION pcp_fallo_llegada()");
        var resultado=await servicio.RegistrarAsync(actor,reserva.Id,datos,false,default);Assert.Equal(EstadoAsistenciaReserva.Utilizada,resultado.EstadoAsistencia);Assert.True(resultado.Fidelidad!.SelloAgregado);Assert.Equal(0,resultado.Fidelidad.RecompensasCanjeables);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(resultado),System.Text.Json.JsonSerializer.Serialize(await servicio.RegistrarAsync(actor,reserva.Id,datos,false,default)));
        Assert.Equal(409,(await Assert.ThrowsAsync<OperacionException>(()=>fidelidad.CanjearAsync(actor,usuario,new(Guid.NewGuid()),default))).Status);
        reloj.Ahora=reloj.Ahora.AddMinutes(15);var siguiente=await Crear();var qr2=await servicio.QrAsync(usuario,siguiente.Id,default);
        var segunda=await servicio.RegistrarAsync(actor,siguiente.Id,new(Guid.NewGuid(),siguiente.VersionAsistencia,qr2.Contenido),false,default);
        Assert.False(segunda.Fidelidad!.SelloAgregado);Assert.Equal(1,segunda.Fidelidad.RecompensasCanjeables);
        var canje=new CanjearFidelidad(Guid.NewGuid());var tarjeta=await fidelidad.CanjearAsync(actor,usuario,canje,default);Assert.Equal(0,tarjeta.RecompensasPendientes);
        Assert.Equal(tarjeta.Sellos,(await fidelidad.CanjearAsync(actor,usuario,canje,default)).Sellos);
        Assert.Equal(2,await db.MovimientosInventario.CountAsync(m=>m.Tipo==TipoMovimientoInventario.Salida));Assert.Single(await db.Set<MovimientoFidelidad>().Where(m=>m.Tipo==TipoMovimientoFidelidad.Sello).ToListAsync());Assert.Single(await db.Set<MovimientoFidelidad>().Where(m=>m.Tipo==TipoMovimientoFidelidad.Canje).ToListAsync());
        Assert.Equal(2,await db.Set<OperacionAsistencia>().CountAsync());Assert.Equal(2,(await db.Set<TarjetaFidelidad>().SingleAsync()).TotalVisitas);
    }
}
