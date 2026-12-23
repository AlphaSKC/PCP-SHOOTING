using Microsoft.EntityFrameworkCore;
using PCP_Shooting.Persistence.Configurations;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence;

public sealed class PcpShootingDbContext(DbContextOptions<PcpShootingDbContext> options, IHttpContextAccessor? solicitud = null, TimeProvider? reloj = null) : DbContext(options)
{
    public DbSet<EliminacionProducto> EliminacionesProducto => Set<EliminacionProducto>();
    public DbSet<ArchivoProductoEliminado> ArchivosProductoEliminado => Set<ArchivoProductoEliminado>();
    public DbSet<MarcaAliada> MarcasAliadas => Set<MarcaAliada>();
    public DbSet<CargaImagenContenido> CargasImagenContenido => Set<CargaImagenContenido>();
    public DbSet<ConfiguracionAvisos> ConfiguracionAvisos => Set<ConfiguracionAvisos>();
    public DbSet<ReservaWeb> ReservasWeb => Set<ReservaWeb>();
    public DbSet<ParticipanteReserva> ParticipantesReserva => Set<ParticipanteReserva>();
    public DbSet<ConsumoReserva> ConsumosReserva => Set<ConsumoReserva>();
    public DbSet<Apartado> Apartados => Set<Apartado>();
    public DbSet<LineaApartado> LineasApartado => Set<LineaApartado>();
    public DbSet<Paquete> Paquetes => Set<Paquete>();
    public DbSet<ConsumiblePaquete> ConsumiblesPaquete => Set<ConsumiblePaquete>();
    public DbSet<ConfiguracionOperativa> ConfiguracionOperativa => Set<ConfiguracionOperativa>();
    public DbSet<HorarioOperacion> HorariosOperacion => Set<HorarioOperacion>();
    public DbSet<LineaTiro> LineasTiro => Set<LineaTiro>();
    public DbSet<BloqueoOperacion> BloqueosOperacion => Set<BloqueoOperacion>();
    public DbSet<ArticuloBlog> ArticulosBlog => Set<ArticuloBlog>();
    public DbSet<ImagenProducto> ImagenesProducto => Set<ImagenProducto>();
    public DbSet<EventoAuditoria> EventosAuditoria => Set<EventoAuditoria>();
    public DbSet<PerfilUsuario> PerfilesUsuario => Set<PerfilUsuario>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<DetallePedido> DetallesPedido => Set<DetallePedido>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<IntentoPagoClip> IntentosPagoClip => Set<IntentoPagoClip>();
    public DbSet<PagoReserva> PagosReserva => Set<PagoReserva>();
    public DbSet<MembresiaCartaq> Membresias => Set<MembresiaCartaq>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepararFechasProductos();
        var eventos = AuditoriaCambios.Preparar(this, solicitud?.HttpContext);
        try
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch
        {
            foreach (var evento in eventos) Entry(evento).State = EntityState.Detached;
            throw;
        }
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        PrepararFechasProductos();
        var eventos = AuditoriaCambios.Preparar(this, solicitud?.HttpContext);
        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }
        catch
        {
            foreach (var evento in eventos) Entry(evento).State = EntityState.Detached;
            throw;
        }
    }

    private void PrepararFechasProductos()
    {
        var ahora = (reloj ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        foreach (var entrada in ChangeTracker.Entries<Producto>().Where(e => e.State == EntityState.Added))
            entrada.Entity.CreadoEnUtc ??= ahora;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var contratacionCartaq=new ContratacionCartaqConfiguration();
        modelBuilder.ApplyConfiguration<ContratacionCartaq>(contratacionCartaq);
        modelBuilder.ApplyConfiguration<PagoCartaq>(contratacionCartaq);
        var operacionCartaq=new OperacionCartaqConfiguration();
        modelBuilder.ApplyConfiguration<RegularizacionCartaq>(operacionCartaq);
        var equipoCartaq = new EquipoCartaqConfiguration();
        modelBuilder.ApplyConfiguration<EquipoCartaq>(equipoCartaq);
        modelBuilder.ApplyConfiguration<RevisionEquipoCartaq>(equipoCartaq);
        modelBuilder.ApplyConfiguration<ConfiguracionCartaq>(operacionCartaq);
        var inscripcionesEventos=new InscripcionEventoConfiguration();
        modelBuilder.ApplyConfiguration<OperacionEvento>(inscripcionesEventos);
        modelBuilder.ApplyConfiguration<InscripcionEvento>(inscripcionesEventos);
        modelBuilder.ApplyConfiguration<ParticipanteEvento>(inscripcionesEventos);
        modelBuilder.ApplyConfiguration<PagoEvento>(inscripcionesEventos);
        modelBuilder.ApplyConfiguration<BloqueoEvento>(inscripcionesEventos);
        modelBuilder.ApplyConfiguration<MovimientoEvento>(inscripcionesEventos);
        var responsivas=new ResponsivasConfiguration();
        modelBuilder.ApplyConfiguration<DocumentoResponsiva>(responsivas);
        modelBuilder.ApplyConfiguration<ConfiguracionResponsivas>(responsivas);
        modelBuilder.ApplyConfiguration<ExpedienteResponsiva>(responsivas);
        modelBuilder.ApplyConfiguration<ResponsivaFirmada>(responsivas);
        modelBuilder.ApplyConfiguration<RevisionResponsiva>(responsivas);
        modelBuilder.ApplyConfiguration<CambioDocumentoResponsiva>(responsivas);
        modelBuilder.Entity<IntentoPagoClip>().Property(i => i.WebhookTokenHash).HasMaxLength(64);
        modelBuilder.Entity<IntentoPagoClip>().HasIndex(i => new { i.Entorno, i.WebhookProximaConsultaEnUtc, i.Id })
            .HasFilter("\"WebhookPendiente\"");
        modelBuilder.Entity<IntentoPagoClip>().ToTable(t => {
            t.HasCheckConstraint("CK_Clip_WebhookHash", "\"WebhookTokenHash\" IS NULL OR \"WebhookTokenHash\" ~ '^[A-F0-9]{64}$'");
            t.HasCheckConstraint("CK_Clip_WebhookPendiente", "\"WebhookFallos\" BETWEEN 0 AND 30 AND (NOT \"WebhookPendiente\" OR (\"WebhookTokenHash\" IS NOT NULL AND \"WebhookPaymentId\" IS NOT NULL AND \"WebhookVersion\" IS NOT NULL AND \"WebhookProximaConsultaEnUtc\" IS NOT NULL AND \"WebhookRecibidoEnUtc\" IS NOT NULL))");
        });
        modelBuilder.Entity<Producto>().Property(p => p.CreadoEnUtc).HasDefaultValueSql("CURRENT_TIMESTAMP");
        var clientes=new ClientePersonaConfiguration();
        modelBuilder.ApplyConfiguration<ClientePersona>(clientes);
        modelBuilder.ApplyConfiguration<OperacionClientePersona>(clientes);
        var fidelidad=new FidelidadConfiguration();
        modelBuilder.Entity<OperacionAsistencia>().ToTable("OperacionesAsistencia");
        modelBuilder.Entity<OperacionAsistencia>().Property(o=>o.Id).ValueGeneratedNever();
        modelBuilder.Entity<OperacionAsistencia>().Property(o=>o.SolicitudHash).HasMaxLength(64);
        modelBuilder.Entity<OperacionAsistencia>().Property(o=>o.Resultado).HasColumnType("jsonb");
        modelBuilder.Entity<OperacionAsistencia>().HasOne<ReservaWeb>().WithMany().HasForeignKey(o=>o.ReservaId);
        modelBuilder.Entity<OperacionAsistencia>().HasOne<PerfilUsuario>().WithMany().HasForeignKey(o=>o.ActorId);
        modelBuilder.Entity<MovimientoInventario>().HasOne<ConsumoReserva>().WithMany().HasForeignKey(m=>m.ConsumoReservaId);
        modelBuilder.Entity<MovimientoInventario>().HasIndex(m=>m.ConsumoReservaId).IsUnique().HasFilter("\"ConsumoReservaId\" IS NOT NULL");
        modelBuilder.Entity<MovimientoInventario>().ToTable(t=>t.HasCheckConstraint("CK_Movimiento_ConsumoReserva","\"ConsumoReservaId\" IS NULL OR (\"Talla\" IS NULL AND \"OpcionId\" IS NULL AND \"DetallePedidoId\" IS NULL AND \"DetalleOrdenAlimentosId\" IS NULL AND \"Tipo\"=1)"));
        modelBuilder.ApplyConfiguration<ConfiguracionFidelidad>(fidelidad);
        modelBuilder.ApplyConfiguration<TarjetaFidelidad>(fidelidad);
        modelBuilder.ApplyConfiguration<MovimientoFidelidad>(fidelidad);
        modelBuilder.ApplyConfiguration<RecompensaFidelidad>(fidelidad);
        modelBuilder.ApplyConfiguration<OperacionFidelidad>(fidelidad);
        modelBuilder.Entity<LoteImportacionProductos>().ToTable("LotesImportacionProductos");
        modelBuilder.Entity<LoteImportacionProductos>().Property(l=>l.Id).ValueGeneratedNever();
        modelBuilder.Entity<LoteImportacionProductos>().Property(l=>l.SolicitudHash).HasMaxLength(64);
        modelBuilder.Entity<LoteImportacionProductos>().Property(l=>l.Resultado).HasColumnType("jsonb");
        modelBuilder.Entity<LoteImportacionProductos>().HasOne<PerfilUsuario>().WithMany().HasForeignKey(l=>l.ActorId);
        modelBuilder.Entity<LoteImportacionProductos>().HasIndex(l=>new{l.ActorId,l.CreadoEnUtc});
        modelBuilder.ApplyConfiguration(new OpcionProductoConfiguration());
        modelBuilder.Entity<Producto>().Property(p => p.Seccion).HasMaxLength(60);
        modelBuilder.Entity<Producto>().ToTable(t => t.HasCheckConstraint("CK_Producto_Carta",
            "\"Categoria\" = 1 OR (\"Seccion\" IS NULL AND \"OrdenCarta\" IS NULL AND NOT \"SoloMayores\")"));
        modelBuilder.Entity<Producto>().Property(p=>p.NombreOpcion).HasMaxLength(40);
        modelBuilder.Entity<Producto>().Property(p=>p.VersionOpciones).IsConcurrencyToken().HasDefaultValueSql("gen_random_uuid()");
        modelBuilder.Entity<Producto>().ToTable(t=>t.HasCheckConstraint("CK_Producto_Opciones","\"NombreOpcion\" IS NULL OR (NOT \"UsaTallas\" AND \"Categoria\" IN (0,2,3) AND length(trim(\"NombreOpcion\"))>0)"));
        modelBuilder.Entity<MovimientoInventario>().HasOne<OpcionProducto>().WithMany().HasForeignKey(m=>new{m.ProductoId,m.OpcionId}).HasPrincipalKey(o=>new{o.ProductoId,o.Id});
        modelBuilder.Entity<DetallePedido>().HasOne<OpcionProducto>().WithMany().HasForeignKey(d=>new{d.ProductoId,d.OpcionId}).HasPrincipalKey(o=>new{o.ProductoId,o.Id});
        modelBuilder.Entity<MovimientoInventario>().HasIndex(m=>new{m.ProductoId,m.OpcionId,m.RegistradoEnUtc});
        modelBuilder.Entity<MovimientoInventario>().ToTable(t=>t.HasCheckConstraint("CK_Movimiento_Opcion","\"OpcionId\" IS NULL OR (\"Talla\" IS NULL AND \"DetalleOrdenAlimentosId\" IS NULL)"));
        modelBuilder.Entity<DetallePedido>().ToTable(t=>t.HasCheckConstraint("CK_Detalle_Opcion","\"OpcionId\" IS NULL OR (\"Talla\" IS NULL AND \"OpcionSku\" IS NOT NULL AND \"OpcionValor\" IS NOT NULL AND \"NombreOpcion\" IS NOT NULL)"));
        modelBuilder.Entity<DetallePedido>().Property(d=>d.OpcionSku).HasMaxLength(80);
        modelBuilder.Entity<DetallePedido>().Property(d=>d.OpcionValor).HasMaxLength(60);
        modelBuilder.Entity<DetallePedido>().Property(d=>d.NombreOpcion).HasMaxLength(40);
        var alimentos=new OrdenesAlimentosConfiguration();
        modelBuilder.ApplyConfiguration<OrdenAlimentos>(alimentos);
        modelBuilder.ApplyConfiguration<DetalleOrdenAlimentos>(alimentos);
        modelBuilder.ApplyConfiguration<OperacionOrdenAlimentos>(alimentos);
        modelBuilder.ApplyConfiguration<FaltanteOrdenAlimentos>(alimentos);
        modelBuilder.Entity<MovimientoInventario>().HasOne<DetalleOrdenAlimentos>().WithMany().HasForeignKey(m=>m.DetalleOrdenAlimentosId);
        modelBuilder.Entity<MovimientoInventario>().HasIndex(m=>m.DetalleOrdenAlimentosId).IsUnique().HasFilter("\"DetalleOrdenAlimentosId\" IS NOT NULL");
        modelBuilder.Entity<FotoProducto>().ToTable("FotosProducto", t => t.HasCheckConstraint("CK_FotoProducto_Orden", "\"Orden\" BETWEEN 0 AND 7"));
        modelBuilder.Entity<FotoProducto>().Property(f => f.Url).HasMaxLength(2048);
        modelBuilder.Entity<FotoProducto>().HasOne<Producto>().WithMany(p => p.Fotos).HasForeignKey(f => f.ProductoId);
        modelBuilder.Entity<FotoProducto>().HasIndex(f => new { f.ProductoId, f.Orden });
        modelBuilder.Entity<EliminacionProducto>().HasMany(e => e.Archivos).WithOne().HasForeignKey(a => a.EliminacionId);
        modelBuilder.Entity<EliminacionProducto>().HasIndex(e => e.CompletadaEnUtc);
        modelBuilder.Entity<ArchivoProductoEliminado>().Property(a => a.Ruta).HasMaxLength(200);
        modelBuilder.Entity<ArchivoProductoEliminado>().HasIndex(a => a.Ruta).IsUnique();
        modelBuilder.ApplyConfiguration(new AvisoPublicoConfiguration());
        modelBuilder.ApplyConfiguration(new CategoriaTiendaConfiguration());
        var portadas = new PortadaPaginaConfiguration();
        modelBuilder.ApplyConfiguration<PortadaPagina>(portadas);
        modelBuilder.ApplyConfiguration<CargaPortadaPagina>(portadas);
        modelBuilder.Entity<Producto>().HasOne(p => p.CategoriaTienda).WithMany().HasForeignKey(p => p.CategoriaTiendaId);
        modelBuilder.Entity<Producto>().HasOne(p => p.Marca).WithMany().HasForeignKey(p => p.MarcaId);
        modelBuilder.ApplyConfiguration(new EventoConfiguration());
        modelBuilder.Entity<ExtraPaquete>(e =>
        {
            e.ToTable("ExtrasPaquete", t => t.HasCheckConstraint("CK_Extra_Precio", "\"Precio\" >= 0"));
            e.Property(x => x.Precio).HasPrecision(12, 2);
            e.HasOne<Paquete>().WithMany(p => p.Extras).HasForeignKey(x => x.PaqueteId);
            e.HasOne<Producto>().WithMany().HasForeignKey(x => x.ProductoId);
        });
        modelBuilder.Entity<ExtraReserva>(e =>
        {
            e.ToTable("ExtrasReserva", t => t.HasCheckConstraint("CK_ExtraReserva_Valores", "\"Cantidad\" > 0 AND \"Precio\" >= 0"));
            e.Property(x => x.Precio).HasPrecision(12, 2);
            e.HasOne(x => x.Participante).WithMany(p => p.Extras).HasForeignKey(x => x.ParticipanteId);
            e.HasIndex(x => x.ProductoId);
        });
        modelBuilder.Entity<ParticipanteReserva>().Navigation(p => p.Extras).AutoInclude();
        modelBuilder.ApplyConfiguration(new SolicitudContactoConfiguration());
        modelBuilder.ApplyConfiguration(new ConfiguracionContenidoSitioConfiguration());
        var galeria = new GaleriaConfiguration();
        modelBuilder.ApplyConfiguration<AlbumGaleria>(galeria);
        modelBuilder.ApplyConfiguration<FotoGaleria>(galeria);
        modelBuilder.ApplyConfiguration<CargaFotoGaleria>(galeria);
        var contenido = new ContenidoConfiguration();
        modelBuilder.ApplyConfiguration<MarcaAliada>(contenido);
        modelBuilder.ApplyConfiguration<CargaImagenContenido>(contenido);
        modelBuilder.ApplyConfiguration(new ConfiguracionAvisosConfiguration());
        modelBuilder.ApplyConfiguration(new CorreoReservaPagadaConfiguration());
        var reservas = new ReservaWebConfiguration();
        modelBuilder.ApplyConfiguration(new PCP_Shooting.Persistence.Configurations.BeneficiariosReservaConfiguration());
        var sellosPaquetes = new PCP_Shooting.Persistence.Configurations.SellosPaquetesConfiguration();
        modelBuilder.Entity<ConfiguracionPremiosPaquetes>(e =>
        {
            e.ToTable("ConfiguracionPremiosPaquetes", t =>
            {
                t.HasCheckConstraint("CK_ConfiguracionPremios_Unica", "\"Id\" = 'bc3016a4-3d3b-46fd-9a6c-350000000001'::uuid");
                t.HasCheckConstraint("CK_ConfiguracionPremios_Sellos", "\"SellosRequeridos\" > 0");
            });
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).ValueGeneratedNever();
            e.Property(c => c.Version).IsConcurrencyToken();
            e.Property(c => c.TextoPremio).HasMaxLength(120);
            e.HasOne<Paquete>().WithMany().HasForeignKey(c => c.PaquetePremioId).OnDelete(DeleteBehavior.Restrict);
        });
        var premiosPaquetes = new PremiosPaquetesConfiguration();
        modelBuilder.ApplyConfiguration<PremioPaquete>(premiosPaquetes);
        modelBuilder.ApplyConfiguration<ConsumoSellosPremio>(premiosPaquetes);
        modelBuilder.ApplyConfiguration<CanjePremioPaquete>(premiosPaquetes);
        modelBuilder.ApplyConfiguration<AcreditacionSellosPaquete>(sellosPaquetes);
        modelBuilder.ApplyConfiguration<LoteSellosPaquete>(sellosPaquetes);
        modelBuilder.Entity<PagoReserva>().Property(p => p.EsPrueba).HasDefaultValue(true);
        modelBuilder.ApplyConfiguration<ReservaWeb>(reservas);
        modelBuilder.ApplyConfiguration<ParticipanteReserva>(reservas);
        modelBuilder.ApplyConfiguration<ConsumoReserva>(reservas);
        var apartados = new ApartadoConfiguration();
        modelBuilder.ApplyConfiguration<Apartado>(apartados);
        modelBuilder.ApplyConfiguration<LineaApartado>(apartados);
        modelBuilder.ApplyConfiguration(new ArticuloBlogConfiguration());
        var categoriasBlog = modelBuilder.Entity<CategoriaArticuloBlog>();
        categoriasBlog.ToTable("CategoriasBlog");
        categoriasBlog.Property(c => c.Nombre).HasMaxLength(100);
        categoriasBlog.Property(c => c.Slug).HasMaxLength(120);
        categoriasBlog.HasIndex(c => c.Slug).IsUnique();
        categoriasBlog.Property(c => c.Version).IsConcurrencyToken();
        string[] nombres = ["Guías", "Técnica", "Eventos", "Club"];
        foreach (var categoria in Enum.GetValues<CategoriaBlog>())
        {
            var id = CategoriaArticuloBlog.Inicial(categoria);
            categoriasBlog.HasData(new CategoriaArticuloBlog { Id = id, Version = id, Nombre = nombres[(int)categoria],
                Slug = categoria.ToString().ToLowerInvariant(), Orden = (int)categoria });
        }
        modelBuilder.Entity<ArticuloBlog>().HasOne(a => a.Clasificacion).WithMany()
            .HasForeignKey(a => a.CategoriaId).OnDelete(DeleteBehavior.Restrict);
        var paquetes = new PaqueteConfiguration();
        modelBuilder.ApplyConfiguration<Paquete>(paquetes);
        modelBuilder.ApplyConfiguration<ConsumiblePaquete>(paquetes);
        var operacion = new OperacionConfiguration();
        modelBuilder.ApplyConfiguration<ConfiguracionOperativa>(operacion);
        modelBuilder.ApplyConfiguration<HorarioOperacion>(operacion);
        modelBuilder.ApplyConfiguration<LineaTiro>(operacion);
        modelBuilder.ApplyConfiguration<BloqueoOperacion>(operacion);
        modelBuilder.Entity<ImagenProducto>().HasIndex(i => i.Ruta).IsUnique();
        modelBuilder.Entity<ImagenProducto>().Property(i => i.Ruta).HasMaxLength(200);
        modelBuilder.Entity<ImagenProducto>().Property(i => i.Sha256).HasMaxLength(64);
        modelBuilder.Entity<ImagenProducto>().Property(i => i.TipoContenido).HasMaxLength(30);
        modelBuilder.Entity<ImagenProducto>().HasOne(i => i.Producto).WithMany(p => p.Imagenes).HasForeignKey(i => i.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ImagenProducto>().ToTable(table =>
            table.HasCheckConstraint("CK_Imagen_Tamano", "\"Tamano\" > 0 AND \"Tamano\" <= 5242880"));
        modelBuilder.Entity<EventoAuditoria>().HasIndex(e => new { e.EntidadId, e.FechaUtc });
        modelBuilder.Entity<EventoAuditoria>().HasIndex(e => new { e.ActorId, e.FechaUtc });
        modelBuilder.Entity<EventoAuditoria>().HasIndex(e => e.FechaUtc);
        modelBuilder.Entity<PerfilUsuario>().Property(p => p.Nombre).HasMaxLength(150).IsRequired();
        modelBuilder.Entity<PerfilUsuario>().Property(p => p.Telefono).HasMaxLength(30);
        modelBuilder.Entity<PerfilUsuario>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_Perfil_Rol", "\"Rol\" IN (0, 1, 2, 3)");
            table.HasCheckConstraint("CK_Perfil_Nombre", "length(trim(\"Nombre\")) > 0");
        });
        modelBuilder.Entity<Producto>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_Producto_Precio", "\"Precio\" IS NULL OR \"Precio\" >= 0");
            table.HasCheckConstraint("CK_Producto_Vendible", "NOT \"EsVendible\" OR \"Precio\" IS NOT NULL");
        });
        modelBuilder.Entity<DetallePedido>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_Detalle_Cantidad", "\"Cantidad\" > 0");
            table.HasCheckConstraint("CK_Detalle_Precio", "\"PrecioUnitario\" >= 0");
        });
        modelBuilder.Entity<Pago>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_Pago_Importe", "\"Importe\" > 0");
            table.HasCheckConstraint("CK_Pago_Estado", "\"Estado\" IN (0, 1, 2, 3)");
            table.HasCheckConstraint("CK_Pago_Confirmacion", "\"Estado\" <> 1 OR \"ConfirmadoEnUtc\" IS NOT NULL");
        });
        modelBuilder.Entity<MembresiaCartaq>().ToTable(table =>
            table.HasCheckConstraint("CK_Membresia_Vigencia", "\"FinVigenciaExclusivo\" > \"InicioVigencia\""));
        modelBuilder.Entity<MovimientoInventario>().ToTable(table =>
            table.HasCheckConstraint("CK_Movimiento_Variacion",
                "(\"Tipo\" = 0 AND \"VariacionCantidad\" > 0) OR (\"Tipo\" = 1 AND \"VariacionCantidad\" < 0) OR (\"Tipo\" = 2 AND \"VariacionCantidad\" <> 0)"));
        modelBuilder.Entity<Pedido>().ToTable(table =>
            table.HasCheckConstraint("CK_Pedido_Estado", "\"Estado\" IN (0, 1, 2, 3)"));

        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(entity => entity.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
        modelBuilder.Entity<Producto>().Property(p => p.ImagenUrl).HasMaxLength(2048);
        modelBuilder.Entity<Producto>().Property(p => p.NotasMarkdown).HasMaxLength(10000);
        modelBuilder.Entity<Producto>().Property(p => p.Categoria).HasDefaultValue(CategoriaProducto.SinClasificar);
        modelBuilder.Entity<Producto>().HasIndex(p => new { p.Categoria, p.Activo });
        modelBuilder.Entity<Producto>().ToTable(table =>
            table.HasCheckConstraint("CK_Producto_Categoria", "\"Categoria\" IN (0, 1, 2, 3, 4)"));
        modelBuilder.Entity<Producto>().Property(p => p.Activo).HasDefaultValue(true);
        modelBuilder.Entity<Producto>().Property(p => p.UsaTallas).HasDefaultValue(false);
        modelBuilder.Entity<Producto>().ToTable(t => t.HasCheckConstraint("CK_Producto_Tallas", "NOT \"UsaTallas\" OR \"Categoria\" = 2"));
        modelBuilder.Entity<DetallePedido>().ToTable(t => t.HasCheckConstraint("CK_Detalle_Talla", "\"Talla\" IS NULL OR \"Talla\" IN (0,1,2,3)"));
        modelBuilder.Entity<MovimientoInventario>().ToTable(t => t.HasCheckConstraint("CK_Movimiento_Talla", "\"Talla\" IS NULL OR \"Talla\" IN (0,1,2,3)"));
        modelBuilder.Entity<MovimientoInventario>().HasIndex(m => new { m.ProductoId, m.Talla, m.RegistradoEnUtc });
        modelBuilder.Entity<Producto>().HasIndex(p => new { p.Activo, p.Nombre });
        modelBuilder.Entity<Producto>().ToTable(table =>
            table.HasCheckConstraint("CK_Producto_StockMinimo", "\"StockMinimo\" IS NULL OR \"StockMinimo\" >= 0"));
        modelBuilder.Entity<Producto>().HasIndex(producto => producto.Sku).IsUnique();
        modelBuilder.Entity<Producto>().Property(producto => producto.EspecificacionesTecnicas).HasColumnType("jsonb");
        modelBuilder.Entity<Producto>().ToTable(table => table.HasCheckConstraint("CK_Producto_Consumible", "\"Categoria\" <> 4 OR NOT \"EsVendible\""));
        modelBuilder.Entity<Producto>().Property(producto => producto.Precio).HasPrecision(12, 2);
        modelBuilder.Entity<DetallePedido>().Property(detalle => detalle.PrecioUnitario).HasPrecision(12, 2);
        modelBuilder.ApplyConfiguration(new PCP_Shooting.Persistence.Configurations.IntentoPagoClipConfiguration());
        modelBuilder.Entity<Pago>().Property(pago => pago.Importe).HasPrecision(12, 2);
        modelBuilder.Entity<Pago>().Property(p => p.EsMercadoPago).HasDefaultValue(false);
        modelBuilder.Entity<Pago>().Property(p => p.PaginaConciliacion).HasDefaultValue(1);
        modelBuilder.Entity<PagoReserva>().Property(p => p.PaginaConciliacion).HasDefaultValue(1);
        modelBuilder.Entity<Pago>().HasIndex(p => new { p.EsMercadoPago, p.Estado, p.UltimaConciliacionEnUtc });
        modelBuilder.Entity<PagoReserva>().HasIndex(p => new { p.Estado, p.UltimaConciliacionEnUtc });
        modelBuilder.Entity<Pago>().ToTable(t => t.HasCheckConstraint("CK_Pago_PaginaConciliacion", "\"PaginaConciliacion\" BETWEEN 0 AND 10000"));
        modelBuilder.Entity<PagoReserva>().ToTable(t => t.HasCheckConstraint("CK_PagoReserva_PaginaConciliacion", "\"PaginaConciliacion\" BETWEEN 0 AND 10000"));
        modelBuilder.Entity<Pago>().HasIndex(pago => pago.ReferenciaExterna).IsUnique();
        modelBuilder.Entity<Pago>().HasIndex(pago => pago.PreferenciaMercadoPagoId).IsUnique()
            .HasFilter("\"PreferenciaMercadoPagoId\" IS NOT NULL");
        modelBuilder.Entity<Pago>().Property(pago => pago.PreferenciaMercadoPagoId).HasMaxLength(100);
        modelBuilder.Entity<Pago>().Property(pago => pago.CheckoutUrl).HasMaxLength(2048);
        modelBuilder.Entity<PagoReserva>().HasKey(pago => pago.Id);
        modelBuilder.Entity<PagoReserva>().Property(pago => pago.Id).ValueGeneratedNever();
        modelBuilder.Entity<PagoReserva>().Property(pago => pago.Importe).HasPrecision(12, 2);
        modelBuilder.Entity<PagoReserva>().Property(pago => pago.PreferenciaMercadoPagoId).HasMaxLength(100);
        modelBuilder.Entity<PagoReserva>().Property(pago => pago.CheckoutUrl).HasMaxLength(2048);
        modelBuilder.Entity<PagoReserva>().Property(pago => pago.ReferenciaExterna).HasMaxLength(100);
        modelBuilder.Entity<PagoReserva>().HasIndex(pago => pago.ReferenciaExterna).IsUnique();
        modelBuilder.Entity<PagoReserva>().HasIndex(pago => pago.PreferenciaMercadoPagoId).IsUnique()
            .HasFilter("\"PreferenciaMercadoPagoId\" IS NOT NULL");
        modelBuilder.Entity<PagoReserva>().HasIndex(pago => pago.ReservaId).IsUnique();
        modelBuilder.Entity<PagoReserva>().HasOne(pago => pago.Reserva).WithMany(reserva => reserva.Pagos)
            .HasForeignKey(pago => pago.ReservaId);
        modelBuilder.Entity<PagoReserva>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_PagoReserva_Importe", "\"Importe\" > 0");
            table.HasCheckConstraint("CK_PagoReserva_Estado", "\"Estado\" IN (0, 1, 2, 3)");
            table.HasCheckConstraint("CK_PagoReserva_Confirmacion", "\"Estado\" <> 1 OR \"ConfirmadoEnUtc\" IS NOT NULL");
        });
        modelBuilder.Entity<ReservaWeb>().HasIndex(reserva => reserva.PagoConfirmadoEnUtc);
        modelBuilder.Entity<MembresiaCartaq>().HasIndex(m => m.PagoId).IsUnique();
        modelBuilder.Entity<MovimientoInventario>().HasIndex(m => m.DetallePedidoId)
            .IsUnique().HasFilter("\"DetallePedidoId\" IS NOT NULL");
        modelBuilder.Entity<Pedido>().HasIndex(pedido => new { pedido.UsuarioId, pedido.CreadoEnUtc });
        modelBuilder.Entity<MembresiaCartaq>().HasIndex(membresia => new { membresia.UsuarioId, membresia.InicioVigencia });
        modelBuilder.Entity<MovimientoInventario>().HasIndex(movimiento => new { movimiento.ProductoId, movimiento.RegistradoEnUtc });
    }
}

