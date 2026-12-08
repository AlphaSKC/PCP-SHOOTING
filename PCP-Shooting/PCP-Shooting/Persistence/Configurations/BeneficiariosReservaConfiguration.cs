using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence.Configurations;

public sealed class BeneficiariosReservaConfiguration : IEntityTypeConfiguration<OperacionBeneficiariosReserva>
{
    public void Configure(EntityTypeBuilder<OperacionBeneficiariosReserva> b)
    {
        b.ToTable("OperacionesBeneficiariosReserva"); b.HasKey(p => p.Id); b.Property(p => p.Id).ValueGeneratedNever();
        b.Property(p => p.SolicitudHash).HasMaxLength(64); b.Property(p => p.Resultado).HasColumnType("jsonb");
        b.HasOne<ReservaWeb>().WithMany().HasForeignKey(p => p.ReservaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(p => p.ActorId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(p => new { p.ReservaId, p.FechaUtc });
    }
}
