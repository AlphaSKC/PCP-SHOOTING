using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence.Configurations;

public sealed class OrdenesAlimentosConfiguration : IEntityTypeConfiguration<OrdenAlimentos>,
    IEntityTypeConfiguration<DetalleOrdenAlimentos>,IEntityTypeConfiguration<OperacionOrdenAlimentos>,IEntityTypeConfiguration<FaltanteOrdenAlimentos>
{
    public void Configure(EntityTypeBuilder<OrdenAlimentos> b)
    {
        b.ToTable("OrdenesAlimentos",t=>
        {
            t.HasCheckConstraint("CK_OrdenAlimentos_Estado","\"Estado\" IN (0,1,2,3,4,5,6,7)");
            t.HasCheckConstraint("CK_OrdenAlimentos_NoRecogido","(\"Estado\"=4 AND \"NoRecogidoEnUtc\" IS NOT NULL AND \"MotivoNoRecogido\" IS NOT NULL AND length(trim(\"MotivoNoRecogido\"))>0) OR (\"Estado\"<>4 AND \"NoRecogidoEnUtc\" IS NULL AND \"MotivoNoRecogido\" IS NULL)");
            t.HasCheckConstraint("CK_OrdenAlimentos_CierreFaltante","(\"Estado\"=5 AND \"CerradaPorFaltanteEnUtc\" IS NOT NULL AND \"MotivoCierreFaltante\" IS NOT NULL AND length(trim(\"MotivoCierreFaltante\"))>0 AND \"PagoConfirmadoEnUtc\" IS NULL) OR (\"Estado\"<>5 AND \"CerradaPorFaltanteEnUtc\" IS NULL AND \"MotivoCierreFaltante\" IS NULL)");
            t.HasCheckConstraint("CK_OrdenAlimentos_Resolutor","(\"Estado\" IN (4,5)) = (\"ResueltoPorId\" IS NOT NULL)");
            t.HasCheckConstraint("CK_OrdenAlimentos_Prepago",
                "(\"VencePagoEnUtc\" IS NULL AND \"Estado\" NOT IN (6,7) AND \"EntornoPago\" IS NULL) OR " +
                "(\"VencePagoEnUtc\" IS NOT NULL AND ((\"Estado\" IN (6,7) AND \"PagoConfirmadoEnUtc\" IS NULL) OR " +
                "(\"Estado\" BETWEEN 0 AND 4 AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND \"MetodoCobro\"=0)) " +
                "AND ((\"EsMostrador\" AND \"EntornoPago\" IS NULL) OR (NOT \"EsMostrador\" AND \"EntornoPago\" IS NOT NULL AND \"EntornoPago\" IN (0,1))))");
            t.HasCheckConstraint("CK_OrdenAlimentos_Total","\"Total\" > 0 AND \"ImporteConfirmado\" >= 0 AND \"ImporteConfirmado\" <= \"Total\"");
            t.HasCheckConstraint("CK_OrdenAlimentos_Pago","(\"PagoConfirmadoEnUtc\" IS NULL AND \"ImporteConfirmado\"=0 AND \"MetodoCobro\" IS NULL AND \"ReferenciaCobro\" IS NULL) OR (\"PagoConfirmadoEnUtc\" IS NOT NULL AND \"ImporteConfirmado\"=\"Total\" AND \"MetodoCobro\" IN (0,1) AND \"MetodoCobro\" IS NOT NULL AND length(trim(\"ReferenciaCobro\"))>0 AND \"ReferenciaCobro\" IS NOT NULL)");
            t.HasCheckConstraint("CK_OrdenAlimentos_Entrega","(\"Estado\"=3 AND \"EntregadaEnUtc\" IS NOT NULL AND \"PagoConfirmadoEnUtc\" IS NOT NULL) OR (\"Estado\"<>3 AND \"EntregadaEnUtc\" IS NULL)");
            t.HasCheckConstraint("CK_OrdenAlimentos_Cliente","\"EsMostrador\" OR \"ClienteId\" IS NOT NULL");
            t.HasCheckConstraint("CK_OrdenAlimentos_Nombre","length(trim(\"NombreRecogida\"))>0");
        });
        b.Property(o=>o.NombreRecogida).HasMaxLength(150); b.Property(o=>o.Notas).HasMaxLength(500);
        b.Property(o=>o.SolicitudHash).HasMaxLength(64); b.Property(o=>o.ReferenciaCobro).HasMaxLength(150);
        b.Property(o=>o.Total).HasPrecision(12,2); b.Property(o=>o.ImporteConfirmado).HasPrecision(12,2);
        b.HasIndex(o => o.VencePagoEnUtc).HasFilter("\"Estado\"=6");
        b.Property(o=>o.Version).IsConcurrencyToken();
        b.Property(o=>o.MotivoNoRecogido).HasMaxLength(500);
        b.Property(o=>o.MotivoCierreFaltante).HasMaxLength(500);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(o=>o.ResueltoPorId);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(o=>o.ClienteId);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(o=>o.CreadaPorId);
        b.HasMany(o=>o.Detalles).WithOne().HasForeignKey(d=>d.OrdenId);
        b.HasMany(o=>o.Faltantes).WithOne().HasForeignKey(f=>f.OrdenId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(o=>new{o.ClienteId,o.CreadaEnUtc}); b.HasIndex(o=>new{o.Estado,o.CreadaEnUtc});
    }
    public void Configure(EntityTypeBuilder<DetalleOrdenAlimentos> b)
    {
        b.ToTable("DetallesOrdenAlimentos",t=>
        {
            t.HasCheckConstraint("CK_DetalleAlimentos_Cantidad","\"Cantidad\" BETWEEN 1 AND 100");
            t.HasCheckConstraint("CK_DetalleAlimentos_Precio","\"PrecioUnitario\">0");
            t.HasCheckConstraint("CK_DetalleAlimentos_Apartada","\"CantidadApartada\" BETWEEN 0 AND \"Cantidad\"");
            t.HasCheckConstraint("CK_DetalleAlimentos_Resolucion","\"CantidadMerma\">=0 AND \"CantidadReintegrada\">=0 AND \"CantidadSinExistencia\">=0 AND (\"CantidadMerma\"::bigint+\"CantidadReintegrada\"+\"CantidadSinExistencia\" IN (0,\"Cantidad\")) AND (\"CantidadMerma\"::bigint+\"CantidadReintegrada\"+\"CantidadSinExistencia\"=0 OR \"CantidadApartada\"=0)");
        });
        b.Property(d=>d.Sku).HasMaxLength(80); b.Property(d=>d.Nombre).HasMaxLength(200);
        b.Property(d=>d.PrecioUnitario).HasPrecision(12,2);
        b.Property(d=>d.CantidadApartada).HasDefaultValue(0);
        b.Property(d=>d.CantidadMerma).HasDefaultValue(0); b.Property(d=>d.CantidadReintegrada).HasDefaultValue(0);
        b.Property(d=>d.CantidadSinExistencia).HasDefaultValue(0);
        b.HasIndex(d=>d.ProductoId).HasFilter("\"CantidadApartada\">0").HasDatabaseName("IX_DetallesAlimentos_ProductoApartado");
        b.HasOne<Producto>().WithMany().HasForeignKey(d=>d.ProductoId);
        b.HasIndex(d=>new{d.OrdenId,d.ProductoId}).IsUnique();
    }
    public void Configure(EntityTypeBuilder<OperacionOrdenAlimentos> b)
    {
        b.ToTable("OperacionesOrdenAlimentos",t=>t.HasCheckConstraint("CK_OperacionAlimentos_Tipo","\"Tipo\" IN ('EnPreparacion','Listo','Cobro','Entrega','NoRecogido','ReportarFaltante','ResolverFaltante','CierrePorFaltante')"));
        b.Property(o=>o.Tipo).HasMaxLength(20); b.Property(o=>o.SolicitudHash).HasMaxLength(64);
        b.HasOne<OrdenAlimentos>().WithMany().HasForeignKey(o=>o.OrdenId);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(o=>o.ActorId);
        b.HasIndex(o=>new{o.OrdenId,o.CreadaEnUtc});
    }
    public void Configure(EntityTypeBuilder<FaltanteOrdenAlimentos> b)
    {
        b.ToTable("FaltantesOrdenAlimentos", t =>
        {
            t.HasCheckConstraint("CK_FaltanteAlimentos_Datos", "\"Cantidad\" BETWEEN 1 AND 100 AND length(trim(\"Motivo\"))>0");
            t.HasCheckConstraint("CK_FaltanteAlimentos_Resolucion",
                "(\"ResueltoEnUtc\" IS NULL AND \"ResueltoPorId\" IS NULL AND \"MotivoResolucion\" IS NULL AND NOT \"CerradoConOrden\") OR " +
                "(\"ResueltoEnUtc\" IS NOT NULL AND \"ResueltoPorId\" IS NOT NULL AND \"MotivoResolucion\" IS NOT NULL AND length(trim(\"MotivoResolucion\"))>0)");
        });
        b.Property(f=>f.Motivo).HasMaxLength(500);
        b.Property(f=>f.MotivoResolucion).HasMaxLength(500);
        b.HasIndex(f=>f.DetalleId).IsUnique().HasFilter("\"ResueltoEnUtc\" IS NULL");
        b.HasOne<DetalleOrdenAlimentos>().WithMany().HasForeignKey(f=>new{f.OrdenId,f.DetalleId})
            .HasPrincipalKey(d=>new{d.OrdenId,d.Id}).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(f=>f.ReportadoPorId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(f=>f.ResueltoPorId).OnDelete(DeleteBehavior.Restrict);
    }
}
