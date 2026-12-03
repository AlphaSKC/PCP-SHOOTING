using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;

namespace PCP_Shooting.Persistence.Configurations;

public sealed class FidelidadConfiguration : IEntityTypeConfiguration<ConfiguracionFidelidad>,IEntityTypeConfiguration<TarjetaFidelidad>,
    IEntityTypeConfiguration<MovimientoFidelidad>,IEntityTypeConfiguration<RecompensaFidelidad>,IEntityTypeConfiguration<OperacionFidelidad>
{
    public void Configure(EntityTypeBuilder<ConfiguracionFidelidad> b)
    {
        b.ToTable("ConfiguracionFidelidad",t=>{
            t.HasCheckConstraint("CK_Fidelidad_Config","\"VisitasRequeridas\" BETWEEN 2 AND 30 AND \"Version\" BETWEEN 1 AND 9007199254740991");
            t.HasCheckConstraint("CK_Fidelidad_Unica",$"\"Id\"='{ConfiguracionFidelidad.IdUnico}'");});
        b.Property(c=>c.Id).ValueGeneratedNever();b.Property(c=>c.Recompensa).HasMaxLength(200);b.Property(c=>c.Version).IsConcurrencyToken();
        b.HasData(new ConfiguracionFidelidad{Id=ConfiguracionFidelidad.IdUnico,ActualizadoEnUtc=new DateTime(2026,12,2,0,0,0,DateTimeKind.Utc)});
    }
    public void Configure(EntityTypeBuilder<TarjetaFidelidad> b)
    {
        b.ToTable("TarjetasFidelidad",t=>t.HasCheckConstraint("CK_Fidelidad_Saldo","\"Sellos\" BETWEEN 0 AND 29 AND \"TotalVisitas\">=0 AND \"Secuencia\">=0"));
        b.Property(c=>c.Id).ValueGeneratedNever();b.Property(c=>c.Version).IsConcurrencyToken();b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(c=>c.Id);
    }
    public void Configure(EntityTypeBuilder<MovimientoFidelidad> b)
    {
        b.ToTable("MovimientosFidelidad",t=>t.HasCheckConstraint("CK_Fidelidad_Movimiento","\"Tipo\" IN (0,1,2,3) AND \"Cambio\" BETWEEN -30 AND 30 AND (\"Cambio\"<>0 OR \"Tipo\"=1) AND \"Secuencia\">0 AND (\"Tipo\"<>0 OR (\"Cambio\"=1 AND \"ReservaId\" IS NOT NULL))"));
        b.Property(m=>m.Id).ValueGeneratedNever();b.Property(m=>m.Motivo).HasMaxLength(200);
        b.HasOne<TarjetaFidelidad>().WithMany().HasForeignKey(m=>m.UsuarioId);b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(m=>m.ActorId);
        b.HasOne<ReservaWeb>().WithMany().HasForeignKey(m=>m.ReservaId);b.HasIndex(m=>new{m.UsuarioId,m.Secuencia}).IsUnique();
        b.HasIndex(m=>m.ReservaId).IsUnique().HasFilter("\"Tipo\"=0 AND \"ReservaId\" IS NOT NULL");
    }
    public void Configure(EntityTypeBuilder<RecompensaFidelidad> b)
    {
        b.ToTable("RecompensasFidelidad",t=>t.HasCheckConstraint("CK_Fidelidad_Recompensa","\"VisitasRequeridas\" BETWEEN 2 AND 30"));
        b.Property(r=>r.Id).ValueGeneratedNever();b.Property(r=>r.Descripcion).HasMaxLength(200);b.HasOne<TarjetaFidelidad>().WithMany().HasForeignKey(r=>r.UsuarioId);
        b.HasIndex(r=>new{r.UsuarioId,r.GeneradaEnUtc});
        b.HasOne<ReservaWeb>().WithMany().HasForeignKey(r=>r.HabilitadaEnReservaId);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(r=>r.EntregadaPorId);
        b.ToTable(t=>t.HasCheckConstraint("CK_Fidelidad_Entrega","(\"EntregadaEnUtc\" IS NULL AND \"EntregadaPorId\" IS NULL) OR (\"EntregadaEnUtc\" IS NOT NULL AND \"EntregadaPorId\" IS NOT NULL AND \"HabilitadaEnReservaId\" IS NOT NULL)"));
    }
    public void Configure(EntityTypeBuilder<OperacionFidelidad> b)
    {
        b.ToTable("OperacionesFidelidad");b.Property(o=>o.Id).ValueGeneratedNever();b.Property(o=>o.SolicitudHash).HasMaxLength(64);
        b.Property(o=>o.Resultado).HasColumnType("jsonb");b.HasOne<TarjetaFidelidad>().WithMany().HasForeignKey(o=>o.UsuarioId);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(o=>o.ActorId);b.HasIndex(o=>new{o.UsuarioId,o.FechaUtc});
    }
}
