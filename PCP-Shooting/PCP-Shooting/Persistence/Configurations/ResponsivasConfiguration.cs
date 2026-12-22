using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Persistence.Configurations;

public sealed class ResponsivasConfiguration : IEntityTypeConfiguration<DocumentoResponsiva>,IEntityTypeConfiguration<ConfiguracionResponsivas>,IEntityTypeConfiguration<ExpedienteResponsiva>,IEntityTypeConfiguration<ResponsivaFirmada>,IEntityTypeConfiguration<RevisionResponsiva>,IEntityTypeConfiguration<CambioDocumentoResponsiva>
{
    public void Configure(EntityTypeBuilder<DocumentoResponsiva> b)
    {
        b.ToTable("DocumentosResponsiva",t=>t.HasCheckConstraint("CK_DocumentoResponsiva_Oficial","NOT \"EsOficial\" OR (\"ReferenciaAprobacionCliente\" IS NOT NULL AND length(trim(\"ReferenciaAprobacionCliente\"))>0)"));
        b.ToTable(t=>t.HasCheckConstraint("CK_DocumentoResponsiva_Tipo","\"AplicaA\" IN ('General','Adultos','Menores')"));
        b.Property(d=>d.AplicaA).HasMaxLength(8).HasDefaultValue("General");
        b.Property(d=>d.Lugar).HasMaxLength(120);
        b.HasKey(d=>d.Id);b.Property(d=>d.Id).ValueGeneratedNever();b.Property(d=>d.CodigoVersion).HasMaxLength(80);b.HasIndex(d=>d.CodigoVersion).IsUnique();b.Property(d=>d.Titulo).HasMaxLength(200);b.Property(d=>d.TextoMarkdown).HasMaxLength(60000);b.Property(d=>d.TextoHash).HasMaxLength(64);b.Property(d=>d.SolicitudHash).HasMaxLength(64);b.Property(d=>d.ReferenciaAprobacionCliente).HasMaxLength(500);b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(d=>d.CreadoPorId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<ConfiguracionResponsivas> b)
    {
        b.ToTable("ConfiguracionResponsivas",t=>t.HasCheckConstraint("CK_ConfiguracionResponsivas_Id","\"Id\"='145d61dc-d138-413d-89e1-0fc6d41b4976'::uuid"));b.HasOne<DocumentoResponsiva>().WithMany().HasForeignKey(c=>c.DocumentoMenoresId).OnDelete(DeleteBehavior.Restrict);b.HasKey(c=>c.Id);b.Property(c=>c.Id).ValueGeneratedNever();b.Property(c=>c.Version).IsConcurrencyToken();b.HasOne<DocumentoResponsiva>().WithMany().HasForeignKey(c=>c.DocumentoActivoId).OnDelete(DeleteBehavior.Restrict);b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(c=>c.ActualizadoPorId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<ExpedienteResponsiva> b)
    {
        b.ToTable("ExpedientesResponsiva");b.HasOne<DocumentoResponsiva>().WithMany().HasForeignKey(e=>e.DocumentoMenoresId).OnDelete(DeleteBehavior.Restrict);b.Property(e=>e.DocumentoMenoresId).IsConcurrencyToken();b.HasKey(e=>e.Id);b.Property(e=>e.Id).ValueGeneratedNever();b.Property(e=>e.DocumentoId).IsConcurrencyToken();b.HasOne<ReservaWeb>().WithOne().HasForeignKey<ExpedienteResponsiva>(e=>e.Id).OnDelete(DeleteBehavior.Restrict);b.HasOne<DocumentoResponsiva>().WithMany().HasForeignKey(e=>e.DocumentoId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<ResponsivaFirmada> b)
    {
        b.ToTable("ResponsivasFirmadas",t=>t.HasCheckConstraint("CK_ResponsivaFirmada_Datos","\"Secuencia\">0 AND \"EdadParticipante\">=0 AND jsonb_typeof(\"Trazos\")='array'"));b.HasKey(f=>f.Id);b.Property(f=>f.Id).ValueGeneratedNever();b.HasIndex(f=>new{f.ParticipanteId,f.Secuencia}).IsUnique();b.HasIndex(f=>new{f.FirmanteId,f.FirmadoEnUtc,f.Id});
        b.Property(f=>f.NombreParticipante).HasMaxLength(150);b.Property(f=>f.NombreFirmante).HasMaxLength(150);b.Property(f=>f.NombrePaquete).HasMaxLength(200);b.Property(f=>f.NumeroCliente).HasMaxLength(9);b.Property(f=>f.ZonaHoraria).HasMaxLength(80);b.Property(f=>f.Datos).HasColumnType("jsonb");b.Property(f=>f.Trazos).HasColumnType("jsonb");b.Property(f=>f.FirmaHash).HasMaxLength(64);b.Property(f=>f.VinculoHash).HasMaxLength(64);b.Property(f=>f.EvidenciaHash).HasMaxLength(64);b.Property(f=>f.SolicitudHash).HasMaxLength(64);
        b.HasOne<ExpedienteResponsiva>().WithMany().HasForeignKey(f=>f.ExpedienteId).OnDelete(DeleteBehavior.Restrict);b.HasOne<ParticipanteReserva>().WithMany().HasForeignKey(f=>f.ParticipanteId).OnDelete(DeleteBehavior.Restrict);b.HasOne<ClientePersona>().WithMany().HasForeignKey(f=>f.ClientePersonaId).OnDelete(DeleteBehavior.Restrict);b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(f=>f.FirmanteId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DocumentoResponsiva>().WithMany().HasForeignKey(f=>f.DocumentoId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<RevisionResponsiva> b)
    {
        b.ToTable("RevisionesResponsiva",t=>t.HasCheckConstraint("CK_RevisionResponsiva_Motivo","\"Aprobada\" OR (\"Motivo\" IS NOT NULL AND length(trim(\"Motivo\"))>0)"));b.HasKey(r=>r.Id);b.Property(r=>r.Id).ValueGeneratedNever();b.Property(r=>r.Motivo).HasMaxLength(500);b.Property(r=>r.SolicitudHash).HasMaxLength(64);b.HasOne<ResponsivaFirmada>().WithOne().HasForeignKey<RevisionResponsiva>(r=>r.FirmaId).OnDelete(DeleteBehavior.Restrict);b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(r=>r.ActorId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<CambioDocumentoResponsiva> b)
    {
        b.ToTable("CambiosDocumentoResponsiva");b.HasKey(c=>c.Id);b.Property(c=>c.Id).ValueGeneratedNever();b.Property(c=>c.SolicitudHash).HasMaxLength(64);b.HasIndex(c=>new{c.ReservaId,c.DocumentoNuevoId}).IsUnique();b.HasOne<ExpedienteResponsiva>().WithMany().HasForeignKey(c=>c.ReservaId).OnDelete(DeleteBehavior.Restrict);b.HasOne<DocumentoResponsiva>().WithMany().HasForeignKey(c=>c.DocumentoAnteriorId).OnDelete(DeleteBehavior.Restrict);b.HasOne<DocumentoResponsiva>().WithMany().HasForeignKey(c=>c.DocumentoNuevoId).OnDelete(DeleteBehavior.Restrict);b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(c=>c.ActorId).OnDelete(DeleteBehavior.Restrict);
    }
}
