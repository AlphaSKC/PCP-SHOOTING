using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Persistence.Configurations;

public sealed class ContratacionCartaqConfiguration : IEntityTypeConfiguration<ContratacionCartaq>, IEntityTypeConfiguration<PagoCartaq>
{
    public void Configure(EntityTypeBuilder<ContratacionCartaq> b)
    {
        b.ToTable("ContratacionesCartaq", t =>
        {
            t.HasCheckConstraint("CK_ContratoCartaq_Importes", "\"Anualidad\">0 AND \"Inscripcion\">=0 AND \"Total\"=\"Anualidad\"+\"Inscripcion\" AND ((\"Tipo\"=0 AND \"Inscripcion\">0 AND \"ContratacionAnteriorId\" IS NULL) OR (\"Tipo\"=1 AND \"Inscripcion\"=0 AND (\"ContratacionAnteriorId\" IS NOT NULL OR \"RegularizacionCartaqId\" IS NOT NULL)))");
            t.HasCheckConstraint("CK_ContratoCartaq_Estado", "\"Entorno\" IN (0,1) AND ((\"Estado\"=0 AND \"PagoConfirmadoEnUtc\" IS NULL AND \"InicioPropuesto\" IS NULL AND \"FinPropuestoExclusivo\" IS NULL) OR (\"Estado\" IN (1,3) AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND \"PagoEfectuadoEnUtc\" IS NOT NULL AND \"InicioPropuesto\" IS NOT NULL AND \"FinPropuestoExclusivo\" IS NOT NULL AND \"FinPropuestoExclusivo\">\"InicioPropuesto\") OR (\"Estado\"=2 AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND \"InicioPropuesto\" IS NULL AND \"FinPropuestoExclusivo\" IS NULL)) AND (\"Estado\"<>3 OR \"RevisionAprobadaEnUtc\" IS NOT NULL)");
            t.HasCheckConstraint("CK_ContratoCartaq_Revision","(\"RevisionAprobadaEnUtc\" IS NULL)=(\"RevisadoPorId\" IS NULL)");
        });
        b.HasKey(c => c.Id); b.Property(c => c.Id).ValueGeneratedNever(); b.Property(c => c.Version).IsConcurrencyToken();
        b.Property(c => c.SolicitudHash).HasMaxLength(64);
        b.Property(c => c.MotivoPendiente).HasMaxLength(100);
        b.Property(c => c.Inscripcion).HasPrecision(12, 2); b.Property(c => c.Anualidad).HasPrecision(12, 2); b.Property(c => c.Total).HasPrecision(12, 2);
        b.HasOne<ClientePersona>().WithMany().HasForeignKey(c => c.ClientePersonaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(c => c.CreadoPorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ContratacionCartaq>().WithMany().HasForeignKey(c => c.ContratacionAnteriorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<RegularizacionCartaq>().WithMany().HasForeignKey(c=>c.RegularizacionCartaqId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(c=>c.RevisadoPorId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(c => new { c.ClientePersonaId, c.Entorno }).IsUnique().HasFilter("\"Estado\"=0");
        b.HasIndex(c => new { c.UsuarioId, c.CreadoEnUtc, c.Id });
    }
    public void Configure(EntityTypeBuilder<PagoCartaq> b)
    {
        b.ToTable("PagosCartaq", t => t.HasCheckConstraint("CK_PagoCartaq_Datos", "\"Importe\">0 AND \"Estado\" BETWEEN 0 AND 3 AND \"Entorno\" IN (0,1) AND (\"Estado\"<>1 OR \"ConfirmadoEnUtc\" IS NOT NULL)"));
        b.HasKey(p => p.Id); b.Property(p => p.Id).ValueGeneratedNever(); b.Property(p => p.Importe).HasPrecision(12, 2);
        b.Property(p => p.ReferenciaExterna).HasMaxLength(80);
        b.HasOne<ContratacionCartaq>().WithOne().HasForeignKey<PagoCartaq>(p => p.ContratacionId).OnDelete(DeleteBehavior.Restrict);
    }
}
