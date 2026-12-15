using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Persistence.Configurations;

public sealed class OperacionCartaqConfiguration : IEntityTypeConfiguration<RegularizacionCartaq>,IEntityTypeConfiguration<ConfiguracionCartaq>
{
    public void Configure(EntityTypeBuilder<RegularizacionCartaq> b)
    {
        b.ToTable("RegularizacionesCartaq",t=>t.HasCheckConstraint("CK_RegularizacionCartaq_Datos","\"Entorno\" IN (0,1) AND \"FinVigenciaExclusivo\">\"InicioVigencia\" AND length(trim(\"Motivo\"))>0"));
        b.HasKey(r=>r.Id);b.Property(r=>r.Id).ValueGeneratedNever();b.Property(r=>r.Motivo).HasMaxLength(500);
        b.HasIndex(r=>new{r.ClientePersonaId,r.Entorno}).IsUnique();
        b.HasOne<ClientePersona>().WithMany().HasForeignKey(r=>r.ClientePersonaId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(r=>r.ActorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<MembresiaCartaq>().WithMany().HasForeignKey(r=>r.MembresiaAnteriorId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<ConfiguracionCartaq> b)
    {
        b.ToTable("ConfiguracionCartaq",t=>t.HasCheckConstraint("CK_ConfiguracionCartaq_Datos","\"Id\"='c34fa293-073d-4903-bcd0-70cde0606b90'::uuid AND ((\"TarifaBaseRecarga\" IS NULL AND \"UnidadRecarga\" IS NULL) OR (\"TarifaBaseRecarga\" IS NOT NULL AND \"TarifaBaseRecarga\">0 AND \"UnidadRecarga\" IS NOT NULL AND length(trim(\"UnidadRecarga\"))>0))"));
        b.HasKey(c=>c.Id);b.Property(c=>c.Id).ValueGeneratedNever();b.Property(c=>c.TarifaBaseRecarga).HasPrecision(12,2);b.Property(c=>c.UnidadRecarga).HasMaxLength(100);b.Property(c=>c.Version).IsConcurrencyToken();
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(c=>c.ActualizadoPorId).OnDelete(DeleteBehavior.Restrict);
    }
}
