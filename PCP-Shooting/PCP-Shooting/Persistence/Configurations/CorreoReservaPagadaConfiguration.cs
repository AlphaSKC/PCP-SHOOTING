using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence.Configurations;

public sealed class CorreoReservaPagadaConfiguration : IEntityTypeConfiguration<CorreoReservaPagada>
{
    public void Configure(EntityTypeBuilder<CorreoReservaPagada> e)
    {
        e.ToTable("CorreosReservasPagadas");
        e.HasKey(c => c.Id);
        e.Property(c => c.Id).HasColumnName("ReservaId");
        e.HasOne(c => c.Reserva).WithOne().HasForeignKey<CorreoReservaPagada>(c => c.Id).OnDelete(DeleteBehavior.Restrict);
        e.Property(c => c.Version).IsConcurrencyToken();
        e.HasIndex(c => c.ProximoIntentoEnUtc).HasFilter("\"Resultado\" IS NULL");
    }
}
