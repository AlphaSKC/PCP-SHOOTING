using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Persistence.Configurations;

public sealed class PremiosPaquetesConfiguration : IEntityTypeConfiguration<PremioPaquete>, IEntityTypeConfiguration<ConsumoSellosPremio>, IEntityTypeConfiguration<CanjePremioPaquete>
{
    public void Configure(EntityTypeBuilder<PremioPaquete> b)
    {
        b.ToTable("PremiosPaquetes", t => t.HasCheckConstraint("CK_PremioPaquete_Sellos", "\"SellosRequeridos\" = 10"));
        b.HasKey(p => p.Id); b.Property(p => p.Id).ValueGeneratedNever();
        b.Property(p => p.Version).IsConcurrencyToken();
        b.Property(p => p.CodigoPaquete).HasMaxLength(80); b.Property(p => p.NombrePaquete).HasMaxLength(200);
        b.HasOne<ClientePersona>().WithMany().HasForeignKey(p => p.ClientePersonaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Paquete>().WithMany().HasForeignKey(p => p.PaqueteId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(p => new { p.ClientePersonaId, p.GeneradoEnUtc });
    }
    public void Configure(EntityTypeBuilder<ConsumoSellosPremio> b)
    {
        b.ToTable("ConsumosSellosPremios", t => t.HasCheckConstraint("CK_ConsumoSellosPremio_Cantidad", "\"Cantidad\" BETWEEN 1 AND 10"));
        b.HasKey(c => c.Id); b.Property(c => c.Id).ValueGeneratedNever();
        b.HasIndex(c => new { c.PremioId, c.LoteId }).IsUnique();
        b.HasOne(c => c.Premio).WithMany().HasForeignKey(c => c.PremioId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<LoteSellosPaquete>().WithMany().HasForeignKey(c => c.LoteId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<CanjePremioPaquete> b)
    {
        b.ToTable("CanjesPremiosPaquetes"); b.HasKey(c => c.Id); b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.SolicitudHash).HasMaxLength(64); b.Property(c => c.Resultado).HasColumnType("jsonb");
        b.HasOne<PremioPaquete>().WithOne(p => p.Canje).HasForeignKey<CanjePremioPaquete>(c => c.PremioId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ReservaWeb>().WithOne().HasForeignKey<CanjePremioPaquete>(c => c.ReservaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(c => c.ActorId).OnDelete(DeleteBehavior.Restrict);
    }
}
