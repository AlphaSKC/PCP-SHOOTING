using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence.Configurations;

public sealed class EquipoCartaqConfiguration : IEntityTypeConfiguration<EquipoCartaq>, IEntityTypeConfiguration<RevisionEquipoCartaq>
{
    public void Configure(EntityTypeBuilder<EquipoCartaq> e)
    {
        e.ToTable("EquiposCartaq");
        e.Property(x => x.Identificador).HasMaxLength(80).IsRequired();
        e.Property(x => x.Descripcion).HasMaxLength(200).IsRequired();
        e.HasIndex(x => new { x.ClientePersonaId, x.Identificador }).IsUnique();
        e.HasOne<ClientePersona>().WithMany().HasForeignKey(x => x.ClientePersonaId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<PerfilUsuario>().WithMany().HasForeignKey(x => x.RegistradoPorId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<RevisionEquipoCartaq> e)
    {
        e.ToTable("RevisionesEquipoCartaq", t =>
        {
            t.HasCheckConstraint("CK_RevisionEquipo_Secuencia", "\"Secuencia\" > 0");
            t.HasCheckConstraint("CK_RevisionEquipo_Comprobaciones", "(\"Coincide\" IS NULL) = (\"CumpleCondicion\" IS NULL)");
        });
        e.HasIndex(x => new { x.ParticipanteId, x.Secuencia }).IsUnique();
        e.HasOne<ParticipanteReserva>().WithMany().HasForeignKey(x => x.ParticipanteId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<EquipoCartaq>().WithMany().HasForeignKey(x => x.EquipoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<PerfilUsuario>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
    }
}
