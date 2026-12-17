using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class HistorialCartaqService(PcpShootingDbContext db)
{
    public async Task<PaginaConsulta<FilaHistorialCartaq>> ConsultarAsync(Guid? usuario, FiltroHistorialCartaq filtro, CancellationToken ct)
    {
        await using var lectura = await AbrirLecturaAsync(db, ct);
        return await PaginacionConsulta.CrearAsync(Consulta(db, usuario, filtro), filtro, ct);
    }

    internal static async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> AbrirLecturaAsync(PcpShootingDbContext db, CancellationToken ct) =>
        db.Database.IsRelational() && db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct)
            : null;

    internal static IQueryable<FilaHistorialCartaq> Consulta(PcpShootingDbContext db, Guid? usuario, FiltroHistorialCartaq filtro)
    {
        Validator.ValidateObject(filtro, new ValidationContext(filtro), true);
        var personas = db.Set<ClientePersona>().AsNoTracking();
        var anteriores =
            from m in db.Membresias.AsNoTracking()
            where !usuario.HasValue || m.UsuarioId == usuario
            join u in db.PerfilesUsuario on m.UsuarioId equals u.Id
            join persona in personas on (Guid?)m.UsuarioId equals persona.UsuarioId into asignadas
            from p in asignadas.DefaultIfEmpty()
            select new FilaHistorialCartaq
            {
                Id = m.Id, Origen = OrigenCartaq.Historica, UsuarioId = m.UsuarioId,
                BeneficiarioId = p == null ? null : p.Id, NombreBeneficiario = u.Nombre,
                NumeroCliente = p == null ? null : p.NumeroCliente,
                Entorno = m.Pago.EsClip && m.Pago.Estado == EstadoPago.Confirmado
                    ? db.IntentosPagoClip.Where(i => i.PedidoId == m.Pago.PedidoId && i.Estado == EstadoIntentoClip.Aprobado
                            && i.PaymentId != null && m.Pago.ReferenciaExterna == "clip:" + i.PaymentId.ToString() && i.Importe == m.Pago.Importe)
                        .Select(i => (EntornoClip?)i.Entorno).FirstOrDefault()
                    : null,
                FechaReferenciaUtc = m.Pago.ConfirmadoEnUtc ?? m.Pago.Pedido.CreadoEnUtc,
                InicioVigencia = m.InicioVigencia, FinVigenciaExclusivo = m.FinVigenciaExclusivo,
                TipoContratacion = null, EstadoContratacion = null, TotalContratado = null,
                PagoId = m.PagoId, PedidoId = m.Pago.PedidoId, EstadoPago = m.Pago.Estado,
                ImportePago = m.Pago.Importe, PagoConfirmadoEnUtc = m.Pago.ConfirmadoEnUtc,
                MembresiaAnteriorId = null, RegularizacionId = null,
                RegularizadaEnProduction = db.Set<RegularizacionCartaq>().Any(r => r.MembresiaAnteriorId == m.Id && r.Entorno == EntornoClip.Production),
                RegularizadaEnSandbox = db.Set<RegularizacionCartaq>().Any(r => r.MembresiaAnteriorId == m.Id && r.Entorno == EntornoClip.Sandbox)
            };
        var actuales =
            from c in db.Set<ContratacionCartaq>().AsNoTracking()
            where !usuario.HasValue || c.UsuarioId == usuario
            join p in personas on c.ClientePersonaId equals p.Id
            join pago in db.Set<PagoCartaq>() on new { Id = c.Id, c.Entorno }
                equals new { Id = pago.ContratacionId, pago.Entorno } into pagos
            from pago in pagos.DefaultIfEmpty()
            join r in db.Set<RegularizacionCartaq>() on c.RegularizacionCartaqId equals (Guid?)r.Id into regularizaciones
            from r in regularizaciones.DefaultIfEmpty()
            select new FilaHistorialCartaq
            {
                Id = c.Id, Origen = OrigenCartaq.ContratacionV1, UsuarioId = c.UsuarioId,
                BeneficiarioId = p.Id, NombreBeneficiario = p.UsuarioId != null ? p.Usuario!.Nombre : p.NombreMenor,
                NumeroCliente = p.NumeroCliente, Entorno = c.Entorno,
                FechaReferenciaUtc = c.PagoEfectuadoEnUtc ?? c.PagoConfirmadoEnUtc ?? c.CreadoEnUtc,
                InicioVigencia = c.Estado == EstadoContratacionCartaq.Activada ? c.InicioPropuesto : null,
                FinVigenciaExclusivo = c.Estado == EstadoContratacionCartaq.Activada ? c.FinPropuestoExclusivo : null,
                TipoContratacion = c.Tipo, EstadoContratacion = c.Estado, TotalContratado = c.Total,
                PagoId = pago == null ? null : pago.Id, PedidoId = null, EstadoPago = pago == null ? null : pago.Estado,
                ImportePago = pago == null ? null : pago.Importe, PagoConfirmadoEnUtc = pago == null ? null : pago.ConfirmadoEnUtc,
                MembresiaAnteriorId = r == null ? null : r.MembresiaAnteriorId, RegularizacionId = c.RegularizacionCartaqId,
                RegularizadaEnProduction = false, RegularizadaEnSandbox = false
            };

        var filas = anteriores.Concat(actuales);
        if (filtro.BeneficiarioId.HasValue) filas = filas.Where(f => f.BeneficiarioId == filtro.BeneficiarioId);
        if (filtro.Origen.HasValue) filas = filas.Where(f => f.Origen == filtro.Origen);
        if (filtro.Entorno.HasValue) filas = filas.Where(f => f.Entorno == filtro.Entorno);
        if (filtro.EstadoPago.HasValue) filas = filas.Where(f => f.EstadoPago == filtro.EstadoPago);
        if (filtro.DesdeUtc.HasValue) filas = filas.Where(f => f.FechaReferenciaUtc >= filtro.DesdeUtc.Value.UtcDateTime);
        if (filtro.HastaUtc.HasValue) filas = filas.Where(f => f.FechaReferenciaUtc < filtro.HastaUtc.Value.UtcDateTime);
        return filas.OrderByDescending(f => f.FechaReferenciaUtc).ThenBy(f => f.Id).ThenBy(f => f.Origen);
    }
}
