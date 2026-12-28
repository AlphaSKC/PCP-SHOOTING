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

public sealed class BeneficiariosReservaService(PcpShootingDbContext db, ITransaccionesPersistence tx, TimeProvider reloj,
    IOptions<ClipSandboxOptions>? clip = null) : IBeneficiariosReservaService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<BeneficiariosReservaConsulta> ConsultarAsync(Guid actor, Guid reservaId, bool administracion, CancellationToken ct)
    {
        await Autorizar(actor, administracion, ct);
        var reserva = await db.ReservasWeb.AsNoTracking().Include(r => r.Participantes)
            .SingleOrDefaultAsync(r => r.Id == reservaId && (administracion || r.UsuarioId == actor), ct)
            ?? throw new OperacionException(404, "Reserva inexistente.");
        return Consulta(reserva);
    }

    public async Task<BeneficiariosReservaConsulta> AsignarAsync(Guid actor, Guid reservaId, bool administracion, AsignarBeneficiariosReserva datos, CancellationToken ct)
    {
        Validator.ValidateObject(datos, new ValidationContext(datos), true);
        Exigir(datos.IdOperacion != Guid.Empty && datos.Asignaciones.All(a => a is not null && a.LineaId != Guid.Empty), 400, "Indica operación y asignaciones válidas.");
        foreach (var a in datos.Asignaciones) Validator.ValidateObject(a, new ValidationContext(a), true);
        Exigir(datos.Asignaciones.Select(a => a.LineaId).Distinct().Count() == datos.Asignaciones.Count, 400, "Cada línea requiere una sola asignación.");
        var contenidoHash = JsonSerializer.Serialize(new {
            reservaId, actor, administracion, datos.Version,
            asignaciones = datos.Asignaciones.OrderBy(a => a.LineaId).Select(a => new { a.LineaId, a.NumeroCliente })
        }, Json);
        if (datos.Asignaciones.Any(a => a.CantidadPaquetes.HasValue))
            contenidoHash += "|unidades:" + JsonSerializer.Serialize(datos.Asignaciones.OrderBy(a => a.LineaId).Select(a => new { a.LineaId, a.CantidadPaquetes }), Json);
        if (datos.Asignaciones.Any(a => a.ClientePersonaId.HasValue))
            contenidoHash += "|personas:" + JsonSerializer.Serialize(datos.Asignaciones.OrderBy(a => a.LineaId).Select(a => new { a.LineaId, a.ClientePersonaId }), Json);
        var hash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(contenidoHash)));

        async Task<BeneficiariosReservaConsulta> Operacion()
        {
            await Autorizar(actor, administracion, ct);
            var reserva = await db.ReservasWeb.Include(r => r.Participantes).Include(r => r.Pagos).Include(r => r.Consumibles).AsSplitQuery()
                .SingleOrDefaultAsync(r => r.Id == reservaId && (administracion || r.UsuarioId == actor), ct)
                ?? throw new OperacionException(404, "Reserva inexistente.");
            var recibo = await db.Set<OperacionBeneficiariosReserva>().SingleOrDefaultAsync(o => o.Id == datos.IdOperacion, ct);
            if (recibo is not null) {
                Exigir(recibo.ActorId == actor && recibo.ReservaId == reservaId && recibo.SolicitudHash == hash, 409, "El IdOperacion pertenece a otra asignación.");
                return recibo.Resultado.Deserialize<BeneficiariosReservaConsulta>(Json)!;
            }
            Exigir(reserva.VersionBeneficiarios == datos.Version, 409, "La asignación cambió. Recarga la reserva.");
            Exigir(await db.PerfilesUsuario.AnyAsync(p => p.Id == reserva.UsuarioId && p.Activo, ct), 409, "El titular requiere un perfil activo.");
            Exigir(reserva.PagoConfirmadoEnUtc is null && reserva.Pagos.Count == 0 && reserva.EstadoAsistencia == EstadoAsistenciaReserva.Pendiente
                && reserva.LiberadoEnUtc == null && reserva.VencePagoEnUtc > reloj.GetUtcNow().UtcDateTime && reserva.InicioUtc > reloj.GetUtcNow().UtcDateTime,
                409, "Los beneficiarios solo se pueden asignar antes de iniciar el pago de una reserva vigente.");
            Exigir(reserva.Participantes.Count == datos.Asignaciones.Count && reserva.Participantes.All(p => datos.Asignaciones.Any(a => a.LineaId == p.LineaId)),
                400, "Asigna un beneficiario a cada participante de la reserva.");
            await AplicarAsync(db, reserva, datos.Asignaciones, clip?.Value.Environment ?? EntornoClip.Sandbox, ct);
            // Tocar la reserva serializa el cambio con los servicios que abren su pago.
            reserva.VersionBeneficiarios = Guid.NewGuid();
            var resultado = Consulta(reserva);
            db.Set<OperacionBeneficiariosReserva>().Add(new OperacionBeneficiariosReserva {
                Id = datos.IdOperacion, ReservaId = reservaId, ActorId = actor, SolicitudHash = hash,
                FechaUtc = reloj.GetUtcNow().UtcDateTime, Resultado = JsonSerializer.SerializeToElement(resultado, Json)
            });
            return resultado;
        }
        try {
            if (db.Database.IsRelational()) return await tx.EjecutarAsync(Operacion, ct);
            var local = await Operacion(); await db.SaveChangesAsync(ct); return local;
        } catch (DbUpdateConcurrencyException) { db.ChangeTracker.Clear(); throw new OperacionException(409, "La reserva cambió; recarga su asignación."); }
        catch (OperacionException e) when (e.Status == 409) {
            db.ChangeTracker.Clear();
            var recibo = await db.Set<OperacionBeneficiariosReserva>().AsNoTracking().SingleOrDefaultAsync(o => o.Id == datos.IdOperacion && o.ActorId == actor && o.ReservaId == reservaId && o.SolicitudHash == hash, ct);
            if (recibo is not null) { await Autorizar(actor, administracion, ct); return recibo.Resultado.Deserialize<BeneficiariosReservaConsulta>(Json)!; }
            throw;
        }
    }

    private async Task Autorizar(Guid actor, bool administracion, CancellationToken ct) => Exigir(await db.PerfilesUsuario.AsNoTracking().AnyAsync(p => p.Id == actor && p.Activo
        && (!administracion || p.Rol == RolUsuario.Administrador || p.Rol == RolUsuario.Recepcion), ct), 403, "No tienes permiso para gestionar esta asignación.");
    internal static async Task AplicarAsync(PcpShootingDbContext db, ReservaWeb reserva,
        IReadOnlyList<AsignacionBeneficiarioReserva> asignaciones, EntornoClip entorno, CancellationToken ct)
    {
        const string duplicado = "Una persona solo puede ocupar una línea por reserva. Usa cantidadPaquetes para agregar paquetes.";
        Exigir(asignaciones.All(a => a.ClientePersonaId != Guid.Empty &&
            (a.NumeroCliente == null || a.NumeroCliente.Length == 9) &&
            (a.ClientePersonaId.HasValue || a.NumeroCliente != null)), 400, "Identifica a cada participante por matrícula o UUID.");
        var numeros = asignaciones.Where(a => a.NumeroCliente != null).Select(a => a.NumeroCliente!).ToArray();
        var ids = asignaciones.Where(a => a.ClientePersonaId.HasValue).Select(a => a.ClientePersonaId!.Value).ToArray();
        Exigir(numeros.Distinct().Count() == numeros.Length && ids.Distinct().Count() == ids.Length, 400, duplicado);
        var personas = await db.Set<ClientePersona>().AsNoTracking().Include(p => p.Usuario).Include(p => p.Tutor)
            .Where(p => (numeros.Contains(p.NumeroCliente) || ids.Contains(p.Id)) && p.Activo &&
                (p.UsuarioId != null && p.Usuario!.Activo || p.TutorUsuarioId == reserva.UsuarioId && p.Tutor!.Activo)).ToListAsync(ct);
        var porLinea = new Dictionary<Guid, ClientePersona>();
        var usados = new HashSet<Guid>();
        foreach (var a in asignaciones)
        {
            var persona = personas.SingleOrDefault(p => (!a.ClientePersonaId.HasValue || a.ClientePersonaId == p.Id)
                && (a.NumeroCliente == null || a.NumeroCliente == p.NumeroCliente))
                ?? throw new OperacionException(404, "Algún beneficiario no está disponible para esta reserva.");
            Exigir(usados.Add(persona.Id), 400, duplicado);
            porLinea.Add(a.LineaId, persona);
        }
        foreach (var participante in reserva.Participantes)
        {
            var persona = porLinea[participante.LineaId];
            var nombre = persona.UsuarioId.HasValue ? persona.Usuario!.Nombre : persona.NombreMenor!;
            var edad = reserva.Fecha.Year - participante.Nacimiento.Year - (participante.Nacimiento.AddYears(reserva.Fecha.Year - participante.Nacimiento.Year) > reserva.Fecha ? 1 : 0);
            Exigir(string.Equals(nombre.Trim(), participante.Nombre.Trim(), StringComparison.OrdinalIgnoreCase)
                && (!persona.Nacimiento.HasValue || persona.Nacimiento.Value == participante.Nacimiento)
                && (persona.UsuarioId.HasValue ? edad >= 18 : edad < 18), 409,
                "La identidad del beneficiario no coincide con los datos del participante.");
        }
        var cantidades = reserva.Participantes.ToDictionary(p => p.LineaId,
            p => asignaciones.Single(a => a.LineaId == p.LineaId).CantidadPaquetes ?? p.CantidadPaquetes);
        var unidades = UnidadesReserva.Contar(cantidades.Values);
        var cambiaUnidades = asignaciones.Any(a => a.CantidadPaquetes.HasValue);
        var consumos = cambiaUnidades ? reserva.Consumibles.ToDictionary(c => c.Id, c => UnidadesReserva.Consumo(c.CantidadPorPersona, unidades)) : null;

        var socios = reserva.PrecioSocioInformativo.HasValue
            ? await VigenciasCartaq.BuscarAsync(db, porLinea.Values.Select(p => p.Id).ToArray(), reserva.Fecha, entorno, ct)
            : [];
        foreach (var participante in reserva.Participantes) {
            var persona = porLinea[participante.LineaId];
            participante.ClientePersonaId = persona.Id;
            participante.NumeroCliente = persona.NumeroCliente;
            Exigir(!participante.Extras.Any() || participante.CantidadPaquetes == cantidades[participante.LineaId],
                409, "Para cambiar unidades con extras vuelve a seleccionar el paquete.");
            participante.CantidadPaquetes = cantidades[participante.LineaId];
            participante.PrecioUnitarioCartaq = socios.Contains(persona.Id) ? reserva.PrecioSocioInformativo : null;
        }
        reserva.EntornoTarifaCartaq = socios.Count > 0 ? entorno : null;
        reserva.Total = UnidadesReserva.ImporteCotizado(reserva);
        if (consumos is not null) foreach (var consumo in reserva.Consumibles) consumo.CantidadTotal = consumos[consumo.Id];
    }

    private static BeneficiariosReservaConsulta Consulta(ReservaWeb r) => new(r.Id, r.VersionBeneficiarios,
        r.Participantes.Count > 0 && r.Participantes.All(p => p.ClientePersonaId.HasValue),
        r.Participantes.OrderBy(p => p.LineaId).Select(p =>
        {
            var precio = r.EsCanjePremio ? 0m : p.PrecioUnitarioCartaq ?? r.PrecioPorPersona;
            return new BeneficiarioReservaConsulta(p.LineaId, p.ClientePersonaId, p.NumeroCliente, p.CantidadPaquetes,
                precio, precio * p.CantidadPaquetes + p.Extras.Sum(e => e.Precio * e.Cantidad), p.PrecioUnitarioCartaq.HasValue);
        }).ToArray(), r.Total);
    private static void Exigir(bool condicion, int status, string mensaje) { if (!condicion) throw new OperacionException(status, mensaje); }
}
