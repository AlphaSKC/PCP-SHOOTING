using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Persistence.Configurations;

public sealed class SellosPaquetesConfiguration : IEntityTypeConfiguration<AcreditacionSellosPaquete>, IEntityTypeConfiguration<LoteSellosPaquete>
{
    public void Configure(EntityTypeBuilder<AcreditacionSellosPaquete> b)
    {
        b.ToTable("AcreditacionesSellosPaquetes", t => t.HasCheckConstraint("CK_Acreditacion_Unidades", "\"Unidades\" > 0"));
        b.HasKey(a => a.Id); b.Property(a => a.Id).ValueGeneratedNever();
        b.HasOne<PagoReserva>().WithOne().HasForeignKey<AcreditacionSellosPaquete>(a => a.Id).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ReservaWeb>().WithMany().HasForeignKey(a => a.ReservaId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(a => a.ReservaId).IsUnique();
    }
    public void Configure(EntityTypeBuilder<LoteSellosPaquete> b)
    {
        b.ToTable("LotesSellosPaquetes", t => {
            t.HasCheckConstraint("CK_LoteSellos_Cantidad", "\"Cantidad\" > 0 AND \"Consumidos\" BETWEEN 0 AND \"Cantidad\"");
            t.HasCheckConstraint("CK_LoteSellos_Fechas", "\"VenceEnUtc\" > \"ObtenidoEnUtc\"");
            t.HasCheckConstraint("CK_LoteSellos_Numero", "\"NumeroCliente\" ~ '^[1-9][0-9]{8}$'");
        });
        b.HasKey(l => l.Id); b.Property(l => l.Id).ValueGeneratedNever();
        b.Property(l => l.Consumidos).IsConcurrencyToken();
        b.Property(l => l.NumeroCliente).HasMaxLength(9); b.Property(l => l.CodigoPaquete).HasMaxLength(80);
        b.Property(l => l.NombrePaquete).HasMaxLength(200); b.Property(l => l.ZonaHoraria).HasMaxLength(80);
        b.HasOne(l => l.Acreditacion).WithMany().HasForeignKey(l => l.AcreditacionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ParticipanteReserva>().WithMany().HasForeignKey(l => l.ParticipanteReservaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ClientePersona>().WithMany().HasForeignKey(l => l.ClientePersonaId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(l => l.ParticipanteReservaId).IsUnique();
        b.HasIndex(l => new { l.ClientePersonaId, l.VenceEnUtc, l.ObtenidoEnUtc });
    }
}
