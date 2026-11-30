using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Persistence;

public sealed class CategoriaTiendaConfiguration : IEntityTypeConfiguration<CategoriaTienda>
{
    public void Configure(EntityTypeBuilder<CategoriaTienda> b)
    {
        b.ToTable("CategoriasTienda", t => {
            t.HasCheckConstraint("CK_CategoriaTienda_Nombre", "length(trim(\"Nombre\")) > 0");
            t.HasCheckConstraint("CK_CategoriaTienda_Slug", "\"Slug\" ~ '^[a-z0-9]+(-[a-z0-9]+)*$' AND \"Slug\" NOT IN ('carrito','checkout','pedido','producto')");
            t.HasCheckConstraint("CK_CategoriaTienda_Orden", "\"Orden\" >= 0");
            t.HasCheckConstraint("CK_CategoriaTienda_Padre", "\"CategoriaPadreId\" IS NULL OR \"CategoriaPadreId\"<>\"Id\"");
        });
        b.HasKey(c => c.Id); b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.Nombre).HasMaxLength(60).IsRequired(); b.Property(c => c.Slug).HasMaxLength(60).IsRequired();
        b.Property(c => c.Descripcion).HasMaxLength(300); b.Property(c => c.ImagenUrl).HasMaxLength(2048);
        b.Property(c => c.Version).IsConcurrencyToken();
        b.HasOne(c=>c.CategoriaPadre).WithMany(c=>c.Subcategorias).HasForeignKey(c=>c.CategoriaPadreId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(c => c.Slug).IsUnique().HasFilter("\"CategoriaPadreId\" IS NULL");
        b.HasIndex(c=>new{c.CategoriaPadreId,c.Slug}).IsUnique().HasFilter("\"CategoriaPadreId\" IS NOT NULL");
        b.HasIndex(c => new { c.Activa, c.Orden });
    }
}
