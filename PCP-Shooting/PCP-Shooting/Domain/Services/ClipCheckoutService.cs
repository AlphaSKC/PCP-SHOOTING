using System.ComponentModel.DataAnnotations;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PCP_Shooting.Domain.Interfaces;
using PCP_Shooting.Domain.Models;
using PCP_Shooting.Persistence;
using PCP_Shooting.Persistence.Interfaces;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Domain.Services;

public sealed class CrearPagoClip
{
    public decimal? ImporteEsperado { get; set; }
    public Guid? VersionReserva { get; set; }
    public Guid? VersionCartaq { get; set; }
    public Guid? VersionOrden { get; set; }
    public Guid? VersionInscripcion {get;set;}
    public EntornoClip Entorno { get; set; } = EntornoClip.Sandbox;
    public Guid IdOperacion { get; set; }
    [Required, RegularExpression(@"^[a-fA-F0-9-]{36}$")] public string CardToken { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [Required, RegularExpression(@"^[0-9]{10}$")] public string Telefono { get; set; } = "";
}
public sealed record EstadoPagoClip(Guid Id, Guid? PaymentId, decimal Importe, string Estado, string Codigo,
    string? AutenticacionUrl, bool Aplicado, bool RequiereRevision);

/// <summary>Conserva un intento durable y su entorno antes del único POST al proveedor.</summary>
public sealed class ClipCheckoutService(PcpShootingDbContext db, ITransaccionesPersistence tx,
    IHttpClientFactory clients, IOptions<ClipSandboxOptions> options, ClipSandboxService clip,
    IEscriturasService escrituras, TimeProvider reloj, ISellosPaquetesService? sellos = null, IContratacionCartaqService? cartaq = null, IInscripcionesEventosService? eventos=null,
    IOptions<CorreoReservaOptions>? correo = null, IOptions<OrdenesAlimentosOptions>? alimentos = null)
{
    private IQueryable<IntentoPagoClip> Intentos(string tipo, Guid destino) => tipo switch
    {
        "pedidos" => db.IntentosPagoClip.Where(i => i.PedidoId == destino),
        "reservas" => db.IntentosPagoClip.Where(i => i.ReservaId == destino),
        "cartaq" => db.IntentosPagoClip.Where(i => i.ContratacionCartaqId == destino),
        "inscripciones-eventos" => db.IntentosPagoClip.Where(i => i.InscripcionEventoId == destino),
        "ordenes-alimentos" => db.IntentosPagoClip.Where(i => i.OrdenAlimentosId == destino),
        _ => throw new OperacionException(404, "Destino inexistente.")
    };

    private void Habilitado()
    {
        if (!options.Value.Enabled || !options.Value.CheckoutEnabled) throw new OperacionException(404, "Checkout Clip no habilitado.");
        options.Value.ValidarCredenciales();
    }

    public async Task<EstadoPagoClip> CrearAsync(Guid usuario, string tipo, Guid destino, CrearPagoClip datos, CancellationToken ct)
    {
        Habilitado();
        if (datos.Entorno != options.Value.Environment) throw new OperacionException(409, "El entorno del checkout no coincide con el backend. Recarga la página antes de pagar.");
        if (tipo is not ("pedidos" or "reservas" or "cartaq" or "inscripciones-eventos" or "ordenes-alimentos") || datos.IdOperacion == Guid.Empty || !Guid.TryParse(datos.CardToken, out var token) || token == Guid.Empty)
            throw new OperacionException(400, "Destino, operación o token de Clip inválidos.");
        Validator.ValidateObject(datos, new ValidationContext(datos), true);
        var webhookToken = options.Value.WebhookEnabled ? Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant() : null;
        var contenidoHash = JsonSerializer.Serialize(new { datos.CardToken, datos.Email, datos.Telefono });
        if (datos.ImporteEsperado.HasValue || datos.VersionReserva.HasValue)
            contenidoHash += "|cotizacion:" + JsonSerializer.Serialize(new { datos.ImporteEsperado, datos.VersionReserva });
        if(datos.VersionCartaq.HasValue)contenidoHash+="|cartaq:"+datos.VersionCartaq;
        if (datos.VersionOrden.HasValue) contenidoHash += "|orden:" + datos.VersionOrden;
        if(datos.VersionInscripcion.HasValue)contenidoHash+="|evento:"+datos.VersionInscripcion;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(contenidoHash)));
        var creado = await tx.EjecutarAsync(async () => {
            var anterior = await db.IntentosPagoClip.SingleOrDefaultAsync(i => i.Id == datos.IdOperacion, ct);
            if (anterior is not null) {
                if (anterior.Entorno != options.Value.Environment || anterior.UsuarioId != usuario || anterior.PedidoId != (tipo == "pedidos" ? destino : (Guid?)null)
                    || anterior.ReservaId != (tipo == "reservas" ? destino : (Guid?)null)
                    || anterior.ContratacionCartaqId != (tipo == "cartaq" ? destino : (Guid?)null)
                    || anterior.OrdenAlimentosId != (tipo == "ordenes-alimentos" ? destino : (Guid?)null)
                    || anterior.InscripcionEventoId != (tipo=="inscripciones-eventos" ? destino : (Guid?)null) || anterior.SolicitudHash != hash)
                    throw new OperacionException(409, "El IdOperacion ya pertenece a otro intento de pago.");
                return false;
            }
            decimal total;
            if (tipo == "pedidos") {
                var pedido = await db.Pedidos.Include(p => p.Detalles).Include(p => p.Pagos)
                    .SingleOrDefaultAsync(p => p.Id == destino && p.UsuarioId == usuario, ct) ?? throw new OperacionException(404, "Pedido inexistente.");
                if (pedido.Estado != EstadoPedido.PendientePago || pedido.Pagos.Any(p => !p.EsClip))
                    throw new OperacionException(409, "El pedido ya tiene otro pago o proveedor.");
                total = pedido.Detalles.Sum(d => d.Cantidad * d.PrecioUnitario);
                if (datos.ImporteEsperado.HasValue && datos.ImporteEsperado.Value != total)
                    throw new OperacionException(409, "El importe cambió. Recarga el pedido antes de pagar.");
                foreach (var detalle in pedido.Detalles) {
                    var stock = await db.MovimientosInventario.Where(m => m.ProductoId == detalle.ProductoId && m.Talla == detalle.Talla && m.OpcionId == detalle.OpcionId)
                        .SumAsync(m => (long?)m.VariacionCantidad, ct) ?? 0;
                    if (detalle.Talla is null && detalle.OpcionId is null)
                        stock -= await db.Set<DetalleOrdenAlimentos>().Where(d => d.ProductoId == detalle.ProductoId).SumAsync(d => (long?)d.CantidadApartada, ct) ?? 0;
                    if (stock < detalle.Cantidad) throw new OperacionException(409, "Existencias insuficientes para pagar el pedido.");
                }
                var pago = pedido.Pagos.SingleOrDefault(p => p.EsClip);
                if (pago is null) db.Pagos.Add(new Pago { Id = Guid.NewGuid(), PedidoId = destino, Importe = total, EsClip = true });
                else { if (pago.Estado != EstadoPago.Rechazado) throw new OperacionException(409, "Consulta el intento de Clip existente antes de volver a pagar."); pago.Estado = EstadoPago.Pendiente; pago.ReferenciaExterna = null; }
            } else if(tipo=="reservas") {
                var reserva = await db.ReservasWeb.Include(r => r.Pagos).Include(r => r.Participantes)
                    .SingleOrDefaultAsync(r => r.Id == destino && r.UsuarioId == usuario, ct) ?? throw new OperacionException(404, "Reserva inexistente.");
                if (reserva.LiberadoEnUtc != null || reserva.PagoConfirmadoEnUtc != null || reserva.VencePagoEnUtc <= reloj.GetUtcNow().UtcDateTime || reserva.EstadoAsistencia != EstadoAsistenciaReserva.Pendiente)
                    throw new OperacionException(409, "La reserva ya está pagada, venció o cambió de estado.");
                total = reserva.Total;
                UnidadesReserva.ValidarCotizacion(reserva, datos.VersionReserva, datos.ImporteEsperado);
                if (reserva.EntornoTarifaCartaq is EntornoClip entornoTarifa && entornoTarifa != datos.Entorno)
                    throw new OperacionException(409, "La tarifa CARTAQ pertenece a otro entorno. Confirma de nuevo los beneficiarios.");
                var pago = reserva.Pagos.SingleOrDefault();
                var acreditaSellos = sellos is not null && (pago is null || pago.AcreditaSellosPaquetes)
                    && await sellos.ValidarAntesPagoAsync(reserva, options.Value.Environment == EntornoClip.Sandbox, ct);
                if (pago is not null && (!pago.EsClip || pago.Estado != EstadoPago.Rechazado))
                    throw new OperacionException(409, "La reserva tiene un pago en curso u otro proveedor.");
                if (pago is null) db.PagosReserva.Add(new PagoReserva { Id = Guid.NewGuid(), ReservaId = destino, Importe = total, EsClip = true,
                    EsPrueba = options.Value.Environment == EntornoClip.Sandbox, AcreditaSellosPaquetes = acreditaSellos, CreadoEnUtc = reloj.GetUtcNow().UtcDateTime });
                else { pago.Estado = EstadoPago.Pendiente; pago.ReferenciaExterna = null; pago.CreadoEnUtc = reloj.GetUtcNow().UtcDateTime;
                    pago.EsPrueba = options.Value.Environment == EntornoClip.Sandbox; pago.AcreditaSellosPaquetes = acreditaSellos; }
            }
            else if (tipo == "ordenes-alimentos")
            {
                if (alimentos?.Value is not { OrdenesHabilitadas: true, PagoEnLinea: true })
                    throw new OperacionException(503, "El pago de alimentos está deshabilitado.");
                var orden = await db.Set<OrdenAlimentos>().SingleOrDefaultAsync(o => o.Id == destino &&
                    !o.EsMostrador && o.ClienteId == usuario, ct) ?? throw new OperacionException(404, "Orden inexistente.");
                var ahora = reloj.GetUtcNow().UtcDateTime;
                if (orden.Estado != EstadoOrdenAlimentos.PendientePago || orden.VencePagoEnUtc is null ||
                    orden.VencePagoEnUtc <= ahora || orden.EntornoPago != options.Value.Environment ||
                    orden.Version != datos.VersionOrden || orden.Total != datos.ImporteEsperado)
                    throw new OperacionException(409, "Verifica vigencia, versión, entorno e importe de la orden antes de pagar.");
                total = orden.Total;
                orden.Version = Guid.NewGuid();
                orden.ActualizadaEnUtc = ahora;
            }
            else if(tipo=="cartaq") total=await (cartaq??throw new OperacionException(503,"Contratación CARTAQ no disponible.")).PrepararPagoAsync(usuario,destino,options.Value.Environment,datos.ImporteEsperado,datos.VersionCartaq,ct);
            else total=await (eventos??throw new OperacionException(503,"Inscripciones de eventos no disponibles.")).PrepararPagoAsync(usuario,destino,options.Value.Environment,datos.ImporteEsperado,datos.VersionInscripcion,ct);
            if (total <= 0) throw new OperacionException(409, "El importe no es válido.");
            if (await Intentos(tipo, destino).AnyAsync(i => i.Estado != EstadoIntentoClip.Rechazado, ct))
                throw new OperacionException(409, "Existe un intento de Clip; consulta su resultado antes de volver a pagar.");
            db.IntentosPagoClip.Add(new IntentoPagoClip { Id = datos.IdOperacion, UsuarioId = usuario,
                Entorno = options.Value.Environment,
                WebhookTokenHash = webhookToken == null ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(webhookToken))),
                ContratacionCartaqId=tipo=="cartaq" ? destino : null,
                OrdenAlimentosId = tipo == "ordenes-alimentos" ? destino : null,
                InscripcionEventoId=tipo=="inscripciones-eventos" ? destino : null,
                PedidoId = tipo == "pedidos" ? destino : null, ReservaId = tipo == "reservas" ? destino : null,
                Importe = total, SolicitudHash = hash, CreadoEnUtc = reloj.GetUtcNow().UtcDateTime });
            return true;
        }, ct);
        if (!creado) return await ConsultarAsync(usuario, datos.IdOperacion, false, ct);
        var intento = await db.IntentosPagoClip.AsNoTracking().SingleAsync(i => i.Id == datos.IdOperacion, ct);
        try {
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.payclip.com/payments");
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(options.Value.ApiKey + ":" + options.Value.SecretKey)));
            var payload = new Dictionary<string, object> {
                ["amount"] = intento.Importe, ["currency"] = "MXN", ["description"] = "PCP Shooting - " + tipo,
                ["external_reference"] = intento.Id.ToString("D"), ["payment_method"] = new { token = datos.CardToken },
                ["customer"] = new { email = datos.Email, phone = datos.Telefono }
            };
            if (webhookToken != null) payload["webhook_url"] = options.Value.WebhookUrl.TrimEnd('/') + "/" + intento.Id.ToString("D") + "?token=" + webhookToken;
            request.Content = JsonContent.Create(payload);
            using var response = await clients.CreateClient("ClipSandbox").SendAsync(request, ct);
            if (!response.IsSuccessStatusCode) throw new OperacionException(502, "Clip no confirmó la creación del pago. No vuelvas a pagar; consulta el intento o solicita su revisión.");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var paymentId = json.RootElement.GetProperty("id").GetGuid();
            if (paymentId == Guid.Empty) throw new JsonException();
            // Persistir el ID incluso si el navegador se desconecta después del cargo.
            db.ChangeTracker.Clear();
            await tx.EjecutarAsync(async () => {
                var actual = await db.IntentosPagoClip.SingleAsync(i => i.Id == intento.Id, CancellationToken.None);
                if (actual.PaymentId.HasValue && actual.PaymentId != paymentId) throw new OperacionException(409, "El intento tiene otro pago asociado; requiere revisión.");
                actual.PaymentId = paymentId;
                if (actual.Estado == EstadoIntentoClip.Creando) actual.Estado = EstadoIntentoClip.Pendiente;
                return true;
            }, CancellationToken.None);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException or FormatException or InvalidOperationException or OperacionException) {
            db.ChangeTracker.Clear();
            await tx.EjecutarAsync(async () => {
                var actual = await db.IntentosPagoClip.SingleAsync(i => i.Id == intento.Id, CancellationToken.None);
                if (actual.PaymentId == null && actual.AplicadoEnUtc == null && actual.Estado == EstadoIntentoClip.Creando)
                    actual.Estado = EstadoIntentoClip.Revision;
                return true;
            }, CancellationToken.None);
            if (e is OperationCanceledException && ct.IsCancellationRequested) throw;
            throw new OperacionException(502, "Clip no confirmó la creación del pago. No vuelvas a pagar; el intento requiere revisión.");
        }
        return await ConsultarAsync(usuario, intento.Id, false, ct);
    }

    public async Task<EstadoPagoClip?> ActualAsync(Guid usuario, string tipo, Guid destino, CancellationToken ct)
    {
        Habilitado();

        var intento = await Intentos(tipo, destino).AsNoTracking().Where(i => i.UsuarioId == usuario)
            .OrderByDescending(i => i.Estado != EstadoIntentoClip.Rechazado).ThenByDescending(i => i.CreadoEnUtc).ThenByDescending(i => i.Id).FirstOrDefaultAsync(ct);
        return intento is null ? null : await ConsultarAsync(usuario, intento.Id, false, ct);
    }

    public async Task<EstadoPagoClip> ConsultarAsync(Guid usuario, Guid id, bool administrador, CancellationToken ct, Guid? recuperarPaymentId = null)
    {
        Habilitado();
        var intento = await db.IntentosPagoClip.AsNoTracking().SingleOrDefaultAsync(i => i.Id == id && (administrador || i.UsuarioId == usuario), ct)
            ?? throw new OperacionException(404, "Intento de Clip inexistente.");
        if (intento.Entorno != options.Value.Environment) throw new OperacionException(409, "El intento pertenece a otro entorno de Clip.");
        if (intento.Estado == EstadoIntentoClip.Rechazado || intento.AplicadoEnUtc != null) return Resultado(intento);
        var remoteId = recuperarPaymentId ?? intento.PaymentId;
        if (recuperarPaymentId.HasValue && (!administrador || (intento.PaymentId.HasValue && intento.PaymentId != recuperarPaymentId)))
            throw new OperacionException(409, "El intento ya tiene otro identificador de Clip.");
        if (remoteId is null) return Resultado(intento);
        // Rotar también los intentos que fallen en Clip; no deben monopolizar los lotes de conciliación.
        db.ChangeTracker.Clear();
        await tx.EjecutarAsync(async () => {
            var actual = await db.IntentosPagoClip.SingleAsync(i => i.Id == id, ct);
            actual.UltimaConsultaEnUtc = reloj.GetUtcNow().UtcDateTime; return true;
        }, ct);
        var remoto = await clip.ConsultarPagoAsync(remoteId.Value, ct);
        if (remoto.Importe != intento.Importe || remoto.Moneda != "MXN" || remoto.ReferenciaExterna != intento.Id.ToString("D"))
            throw new OperacionException(502, "El pago de Clip no coincide en importe, moneda o referencia con este intento.");
        db.ChangeTracker.Clear();
        await tx.EjecutarAsync(async () => {
            var actual = await db.IntentosPagoClip.SingleAsync(i => i.Id == id, ct);
            if (actual.AplicadoEnUtc != null || actual.Estado == EstadoIntentoClip.Rechazado) return true;
            if (actual.PaymentId.HasValue && actual.PaymentId != remoto.Id)
                throw new OperacionException(409, "El intento ya está asociado a otro pago de Clip.");
            actual.PaymentId = remoto.Id; actual.UltimaConsultaEnUtc = reloj.GetUtcNow().UtcDateTime;
            if (actual.Estado == EstadoIntentoClip.Aprobado && !remoto.Aprobado) {
                actual.Estado = EstadoIntentoClip.Revision; actual.Codigo = remoto.Codigo; actual.AutenticacionUrl = null;
            } else {
                actual.Estado = remoto.Aprobado ? EstadoIntentoClip.Aprobado : remoto.Estado is "rejected" or "cancelled" ? EstadoIntentoClip.Rechazado
                    : remoto.Estado is "refunded" or "approved" ? EstadoIntentoClip.Revision : EstadoIntentoClip.Pendiente;
                actual.Codigo = remoto.Codigo; actual.AutenticacionUrl = remoto.AutenticacionUrl;
            }
            if (actual.OrdenAlimentosId is Guid ordenId)
            {
                if (actual.Estado == EstadoIntentoClip.Aprobado)
                {
                    var orden = await db.Set<OrdenAlimentos>().SingleAsync(o => o.Id == ordenId, ct);
                    if (orden.EsMostrador || orden.Estado != EstadoOrdenAlimentos.PendientePago ||
                        orden.ClienteId != actual.UsuarioId || orden.EntornoPago != actual.Entorno || orden.Total != actual.Importe)
                        throw new OperacionException(409, "El cobro no corresponde a una orden pendiente. Requiere revisión.");
                    // Un intento iniciado a tiempo puede confirmarse después del plazo.
                    var ahora = reloj.GetUtcNow().UtcDateTime;
                    orden.Estado = EstadoOrdenAlimentos.Recibido;
                    orden.MetodoCobro = MetodoCobroAlimentos.Tarjeta;
                    orden.ReferenciaCobro = remoto.Id.ToString("D");
                    orden.ImporteConfirmado = actual.Importe;
                    orden.PagoConfirmadoEnUtc = actual.AplicadoEnUtc = ahora;
                    orden.ActualizadaEnUtc = ahora;
                    orden.Version = Guid.NewGuid();
                    actual.AutenticacionUrl = null;
                }
            }
            else if(actual.InscripcionEventoId.HasValue) {
                var confirmado=await (eventos??throw new OperacionException(503,"Inscripciones de eventos no disponibles.")).ActualizarPagoAsync(actual.InscripcionEventoId.Value,remoto.Id,actual.Estado==EstadoIntentoClip.Aprobado,actual.Estado==EstadoIntentoClip.Rechazado,ct);
                if(confirmado.HasValue){actual.AplicadoEnUtc=confirmado;actual.AutenticacionUrl=null;}
            } else if(actual.ContratacionCartaqId.HasValue) {
                var confirmado=await (cartaq??throw new OperacionException(503,"Contratación CARTAQ no disponible.")).ActualizarPagoAsync(actual.ContratacionCartaqId.Value,remoto.Id,actual.Estado==EstadoIntentoClip.Aprobado,actual.Estado==EstadoIntentoClip.Rechazado,remoto.AprobadoEnUtc,ct);
                if(confirmado.HasValue) { actual.AplicadoEnUtc=confirmado;actual.AutenticacionUrl=null; }
            } else if (actual.ReservaId.HasValue) {
                var pago = await db.PagosReserva.SingleAsync(p => p.ReservaId == actual.ReservaId && p.EsClip, ct);
                pago.ReferenciaExterna = "clip:" + remoto.Id;
                if (actual.Estado == EstadoIntentoClip.Aprobado) {
                    var reserva = await db.ReservasWeb.SingleAsync(r => r.Id == actual.ReservaId, ct);
                    if (reserva.EstadoAsistencia != EstadoAsistenciaReserva.Pendiente) { actual.Estado = EstadoIntentoClip.Revision; return true; }
                    pago.Estado = EstadoPago.Confirmado; pago.ConfirmadoEnUtc ??= reloj.GetUtcNow().UtcDateTime;
                    if (actual.Entorno == EntornoClip.Sandbox && pago.EsPrueba)
                    {
                        if (correo?.Value is { Habilitado: true, ModoPruebas: true } pruebas && pruebas.ConfiguracionValida())
                            CorreoReservaService.Encolar(db, reserva, pago, sandbox: true);
                    }
                    else if (actual.Entorno == EntornoClip.Production && !pago.EsPrueba)
                        CorreoReservaService.Encolar(db, reserva, pago);
                    reserva.PagoConfirmadoEnUtc ??= pago.ConfirmadoEnUtc;
                    if (sellos is not null) await sellos.AcreditarPagoAsync(pago, ct);
                    actual.AplicadoEnUtc = pago.ConfirmadoEnUtc; actual.AutenticacionUrl = null;
                } else if (actual.Estado == EstadoIntentoClip.Rechazado) pago.Estado = EstadoPago.Rechazado;
            } else {
                var pago = await db.Pagos.SingleAsync(p => p.PedidoId == actual.PedidoId && p.EsClip, ct);
                pago.ReferenciaExterna = "clip:" + remoto.Id;
                if (actual.Estado == EstadoIntentoClip.Rechazado) pago.Estado = EstadoPago.Rechazado;
            }
            return true;
        }, ct);
        var actualizado = await db.IntentosPagoClip.AsNoTracking().SingleAsync(i => i.Id == id, ct);
        if (actualizado.PedidoId.HasValue && actualizado.Estado == EstadoIntentoClip.Aprobado && actualizado.AplicadoEnUtc == null) {
            var pagoId = await db.Pagos.Where(p => p.PedidoId == actualizado.PedidoId && p.EsClip).Select(p => p.Id).SingleAsync(ct);
            try {
                await escrituras.ConfirmarPagoClipAsync(pagoId, ct);
                await tx.EjecutarAsync(async () => {
                    var actual = await db.IntentosPagoClip.SingleAsync(i => i.Id == id, ct);
                    actual.AplicadoEnUtc ??= reloj.GetUtcNow().UtcDateTime; actual.AutenticacionUrl = null; return true;
                }, ct);
            } catch (OperacionException e) when (e.Status == 409) { /* Cobro recibido: mantenerlo para conciliación, jamás volver a cobrar. */ }
        }
        return Resultado(await db.IntentosPagoClip.AsNoTracking().SingleAsync(i => i.Id == id, ct));
    }

    private static EstadoPagoClip Resultado(IntentoPagoClip i) => new(i.Id, i.PaymentId, i.Importe, i.Estado.ToString(), i.Codigo,
        i.AutenticacionUrl, i.AplicadoEnUtc.HasValue, i.Estado is EstadoIntentoClip.Revision or EstadoIntentoClip.Creando || i.Estado == EstadoIntentoClip.Aprobado && i.AplicadoEnUtc == null);
}
