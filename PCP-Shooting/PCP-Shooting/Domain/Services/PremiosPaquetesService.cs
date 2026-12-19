using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class PremiosPaquetesService(PcpShootingDbContext db, ITransaccionesPersistence tx, IOptions<SellosPaquetesOptions> options,
    TimeProvider reloj, ReservasWebService reservas) : IPremiosPaquetesService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public async Task GenerarAsync(Guid persona, CancellationToken ct)
    {
        var cfg = await ConfiguracionPremiosService.LeerAsync(db, options.Value, ct);
        if (!options.Value.ModoPaquetes || !cfg.PremiosHabilitados) return;
        Exigir(!db.Database.IsRelational() || db.Database.CurrentTransaction != null, 409, "La generación requiere una transacción.");
        var paquete = await db.Paquetes.AsNoTracking().SingleOrDefaultAsync(p => p.Id == cfg.PaquetePremioId, ct);
        Exigir(paquete != null, 409, "Configura el paquete básico 30 antes de generar premios.");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var lotes = await db.Set<LoteSellosPaquete>().Include(l => l.Acreditacion)
            .Where(l => l.ClientePersonaId == persona && l.VenceEnUtc > ahora && l.Consumidos < l.Cantidad)
            .OrderBy(l => l.ObtenidoEnUtc).ThenBy(l => l.Id).ToListAsync(ct);
        // Las pruebas nunca completan una recompensa real mezclándose con pagos comerciales.
        foreach (var grupo in lotes.GroupBy(l => l.Acreditacion.EsPrueba))
        {
            if (grupo.Key && !options.Value.PermitirSandbox) continue;
            var pendientes = grupo.ToList();
            var cantidad = Math.Min(100, pendientes.Sum(l => (long)l.Cantidad - l.Consumidos) / cfg.SellosRequeridos);
            for (var n = 0; n < cantidad; n++)
            {
                var premio = new PremioPaquete { Id = Guid.NewGuid(), ClientePersonaId = persona, PaqueteId = paquete!.Id,
                    CodigoPaquete = paquete.Codigo, NombrePaquete = paquete.Nombre, GeneradoEnUtc = ahora, EsPrueba = grupo.Key, SellosRequeridos = cfg.SellosRequeridos };
                db.Add(premio); var faltan = cfg.SellosRequeridos;
                foreach (var lote in pendientes.Where(l => l.Consumidos < l.Cantidad))
                {
                    var tomar = Math.Min(faltan, lote.Cantidad - lote.Consumidos); lote.Consumidos += tomar; faltan -= tomar;
                    db.Add(new ConsumoSellosPremio { Premio = premio, LoteId = lote.Id, Cantidad = tomar });
                    if (faltan == 0) break;
                }
            }
        }
    }

    public async Task<int> GenerarAdministrativoAsync(Guid actor, Guid persona, CancellationToken ct)
    {
        await Autorizar(actor, true, ct, true);
        return await Escribir(async () => {
            await Autorizar(actor, true, ct, true);
            Exigir(await db.Set<ClientePersona>().AnyAsync(p => p.Id == persona, ct), 404, "Perfil personal inexistente.");
            var antes = await db.Set<PremioPaquete>().CountAsync(p => p.ClientePersonaId == persona, ct);
            await GenerarAsync(persona, ct); await db.SaveChangesAsync(ct);
            return await db.Set<PremioPaquete>().CountAsync(p => p.ClientePersonaId == persona, ct) - antes;
        }, ct);
    }

    public async Task<PaginaConsulta<PremioPaqueteConsulta>> ListarAsync(Guid actor, Guid? persona, bool operativa, FiltroPagina filtro, CancellationToken ct)
    {
        await Autorizar(actor, operativa, ct);
        Validator.ValidateObject(filtro, new ValidationContext(filtro), true);
        var cliente = await db.Set<ClientePersona>().AsNoTracking().SingleOrDefaultAsync(p => persona.HasValue ? p.Id == persona.Value
            && (operativa || p.UsuarioId == actor || p.TutorUsuarioId == actor) : p.UsuarioId == actor, ct);
        Exigir(cliente != null, 404, "Perfil personal inexistente.");
        return await PaginacionConsulta.CrearAsync(db.Set<PremioPaquete>().AsNoTracking().Where(p => p.ClientePersonaId == cliente!.Id)
            .OrderByDescending(p => p.GeneradoEnUtc).ThenBy(p => p.Id).Select(p => new PremioPaqueteConsulta(p.Id, p.ClientePersonaId,
                p.PaqueteId, p.CodigoPaquete, p.NombrePaquete, p.SellosRequeridos, p.EsPrueba, p.GeneradoEnUtc, p.Version,
                p.Canje == null ? null : p.Canje.ReservaId, p.Canje == null ? null : p.Canje.CreadoEnUtc)), filtro, ct);
    }

    public async Task<CanjePremioConsulta> CanjearAsync(Guid actor, Guid premioId, bool operativa, CanjearPremioPaquete datos, CancellationToken ct)
    {
        Validator.ValidateObject(datos, new ValidationContext(datos), true);
        Exigir(datos.IdOperacion != Guid.Empty && datos.Version != Guid.Empty && datos.LineaId != Guid.Empty, 400, "Indica operación, versión y línea válidas.");
        var hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { premioId, operativa, datos }, Json)));
        await Autorizar(actor, operativa, ct);
        try {
            return await Escribir(async () => {
                await Autorizar(actor, operativa, ct);
                var premio = await db.Set<PremioPaquete>().Include(p => p.Canje).SingleOrDefaultAsync(p => p.Id == premioId, ct);
                Exigir(premio != null, 404, "Premio inexistente.");
                var persona = await db.Set<ClientePersona>().Include(p => p.Usuario).Include(p => p.Tutor)
                    .SingleAsync(p => p.Id == premio!.ClientePersonaId, ct);
                Exigir(operativa || persona.UsuarioId == actor || persona.TutorUsuarioId == actor, 404, "Premio inexistente.");
                var anterior = await Recuperar(actor, premioId, datos.IdOperacion, hash, ct);
                if (anterior != null) return anterior;
                Exigir(options.Value.ModoPaquetes && (await ConfiguracionPremiosService.LeerAsync(db, options.Value, ct)).CanjesHabilitados, 409, "El canje de premios no está habilitado.");
                Exigir(!premio!.EsPrueba || options.Value.PermitirSandbox, 409, "Este premio solo puede canjearse en pruebas habilitadas.");
                Exigir(premio.Canje == null && premio.Version == datos.Version, 409, "El premio ya fue canjeado o cambió; actualiza la tarjeta.");
                var titular = persona.UsuarioId ?? persona.TutorUsuarioId;
                var cuenta = persona.Usuario ?? persona.Tutor;
                Exigir(persona.Activo && cuenta != null && cuenta.Activo && titular.HasValue, 409, "El beneficiario o su cuenta no están disponibles.");
                Exigir(!persona.Nacimiento.HasValue || persona.Nacimiento == datos.Nacimiento, 409, "El nacimiento no coincide con el beneficiario.");
                var participante = new ParticipanteReservaDatos { LineaId = datos.LineaId, Nombre = persona.UsuarioId.HasValue ? cuenta!.Nombre : persona.NombreMenor!,
                    Nacimiento = datos.Nacimiento, TutorNombre = persona.UsuarioId == null ? cuenta!.Nombre : null,
                    TutorNacimiento = persona.UsuarioId == null ? datos.TutorNacimiento : null };
                if (persona.UsuarioId == null) {
                    var tutor = await db.Set<ClientePersona>().AsNoTracking().SingleOrDefaultAsync(p => p.UsuarioId == titular, ct);
                    Exigir(tutor != null && tutor.Nacimiento.HasValue && tutor.Nacimiento == datos.TutorNacimiento, 409, "El nacimiento del tutor no coincide con su perfil.");
                }
                var reserva = await reservas.CrearCanjeAsync(actor, new CrearReservaMostrador { IdOperacion = datos.IdOperacion,
                    ClienteId = titular!.Value, PaqueteId = premio.PaqueteId, Fecha = datos.Fecha, Hora = datos.Hora, Participantes = new() { participante } }, hash, persona, operativa, ct);
                premio.Version = Guid.NewGuid();
                var resultado = new CanjePremioConsulta(premioId, reserva);
                db.Add(new CanjePremioPaquete { Id = datos.IdOperacion, PremioId = premioId, ReservaId = reserva.Id, ActorId = actor,
                    SolicitudHash = hash, CreadoEnUtc = reloj.GetUtcNow().UtcDateTime, Resultado = JsonSerializer.SerializeToElement(resultado, Json) });
                return resultado;
            }, ct);
        }
        catch (DbUpdateConcurrencyException) { throw new OperacionException(409, "El premio cambió; reintenta con el mismo IdOperacion."); }
        catch (OperacionException e) when (e.Status == 409) {
            // La autorización de titular se repite antes de revelar cualquier recibo.
            await Autorizar(actor, operativa, ct);
            var anterior = await Recuperar(actor, premioId, datos.IdOperacion, hash, ct);
            if (anterior != null) return anterior; throw;
        }
    }
    private async Task<CanjePremioConsulta?> Recuperar(Guid actor, Guid premio, Guid id, string hash, CancellationToken ct)
    {
        var anterior = await db.Set<CanjePremioPaquete>().AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);
        if (anterior == null) return null;
        Exigir(anterior.ActorId == actor && anterior.PremioId == premio && anterior.SolicitudHash == hash, 409, "IdOperacion usado con otros datos.");
        return anterior.Resultado.Deserialize<CanjePremioConsulta>(Json)!;
    }
    private async Task<T> Escribir<T>(Func<Task<T>> operacion, CancellationToken ct)
    {
        if (db.Database.IsRelational()) return await tx.EjecutarAsync(operacion, ct);
        var resultado = await operacion(); await db.SaveChangesAsync(ct); return resultado;
    }
    private async Task Autorizar(Guid actor, bool operativa, CancellationToken ct, bool soloAdmin = false) => Exigir(await db.PerfilesUsuario.AsNoTracking()
        .AnyAsync(p => p.Id == actor && p.Activo && (!operativa || p.Rol == RolUsuario.Administrador || !soloAdmin && p.Rol == RolUsuario.Recepcion), ct), 403, "No tienes permiso para esta operación.");
    private static void Exigir(bool condicion, int status, string mensaje) { if (!condicion) throw new OperacionException(status, mensaje); }
}
