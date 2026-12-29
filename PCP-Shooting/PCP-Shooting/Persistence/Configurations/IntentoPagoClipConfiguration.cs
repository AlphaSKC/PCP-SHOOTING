using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence.Configurations;

public sealed class IntentoPagoClipConfiguration : IEntityTypeConfiguration<IntentoPagoClip>
{
    public void Configure(EntityTypeBuilder<IntentoPagoClip> b)
    {
        b.ToTable("IntentosPagoClip", t => {
            t.HasCheckConstraint("CK_Clip_Destino", "num_nonnulls(\"PedidoId\",\"ReservaId\",\"ContratacionCartaqId\",\"InscripcionEventoId\",\"OrdenAlimentosId\")=1");
            t.HasCheckConstraint("CK_Clip_Importe", "\"Importe\" > 0");
            t.HasCheckConstraint("CK_Clip_Estado", "\"Estado\" BETWEEN 0 AND 4");
            t.HasCheckConstraint("CK_Clip_Entorno", "\"Entorno\" IN (0, 1)");
        });
        b.HasKey(p => p.Id); b.Property(p => p.Id).ValueGeneratedNever();
        b.Property(p => p.Importe).HasPrecision(12, 2);
        b.Property(p => p.SolicitudHash).HasMaxLength(64); b.Property(p => p.Codigo).HasMaxLength(32);
        b.Property(p => p.AutenticacionUrl).HasMaxLength(2048);
        b.HasIndex(p => p.PaymentId).IsUnique();
        b.HasIndex(p => p.PedidoId).IsUnique().HasFilter("\"Estado\" <> 3 AND \"PedidoId\" IS NOT NULL");
        b.HasIndex(p => p.ReservaId).IsUnique().HasFilter("\"Estado\" <> 3 AND \"ReservaId\" IS NOT NULL");
        b.HasIndex(p=>p.ContratacionCartaqId).IsUnique().HasFilter("\"Estado\" <> 3 AND \"ContratacionCartaqId\" IS NOT NULL");
        b.HasOne<ContratacionCartaq>().WithMany().HasForeignKey(p=>p.ContratacionCartaqId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(p=>p.InscripcionEventoId).IsUnique().HasFilter("\"Estado\" <> 3 AND \"InscripcionEventoId\" IS NOT NULL");
        b.HasOne<InscripcionEvento>().WithMany().HasForeignKey(p=>p.InscripcionEventoId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(p => p.OrdenAlimentosId).IsUnique().HasFilter("\"Estado\" <> 3 AND \"OrdenAlimentosId\" IS NOT NULL");
        b.HasOne<OrdenAlimentos>().WithMany().HasForeignKey(p => p.OrdenAlimentosId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(p => new { p.Estado, p.UltimaConsultaEnUtc });
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(p => p.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Pedido>().WithMany().HasForeignKey(p => p.PedidoId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ReservaWeb>().WithMany().HasForeignKey(p => p.ReservaId).OnDelete(DeleteBehavior.Restrict);
    }
}
