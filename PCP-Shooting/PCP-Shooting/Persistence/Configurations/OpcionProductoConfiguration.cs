using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence.Configurations;

public sealed class OpcionProductoConfiguration : IEntityTypeConfiguration<OpcionProducto>
{
    public void Configure(EntityTypeBuilder<OpcionProducto> b)
    {
        b.ToTable("OpcionesProducto",t=>
        {
            t.HasCheckConstraint("CK_Opcion_Precio","\"Precio\">0");
            t.HasCheckConstraint("CK_Opcion_Orden","\"Orden\" BETWEEN 0 AND 99");
            t.HasCheckConstraint("CK_Opcion_Textos","length(trim(\"Sku\"))>0 AND length(trim(\"Valor\"))>0");
        });
        b.Property(o=>o.Sku).HasMaxLength(80); b.Property(o=>o.Valor).HasMaxLength(60);
        b.Property(o=>o.Precio).HasPrecision(12,2);
        b.HasIndex(o=>o.Sku).IsUnique(); b.HasIndex(o=>new{o.ProductoId,o.Valor});
        b.HasOne<Producto>().WithMany(p=>p.Opciones).HasForeignKey(o=>o.ProductoId);
        b.HasAlternateKey(o=>new{o.ProductoId,o.Id});
    }
}
