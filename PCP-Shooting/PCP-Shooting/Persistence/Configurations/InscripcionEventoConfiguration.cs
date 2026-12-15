using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Persistence.Configurations;

public sealed class InscripcionEventoConfiguration : IEntityTypeConfiguration<OperacionEvento>,IEntityTypeConfiguration<BloqueoEvento>,IEntityTypeConfiguration<InscripcionEvento>,IEntityTypeConfiguration<ParticipanteEvento>,IEntityTypeConfiguration<PagoEvento>,IEntityTypeConfiguration<MovimientoEvento>
{
    public void Configure(EntityTypeBuilder<OperacionEvento> b)
    {
        b.ToTable("OperacionesEventos",t=>t.HasCheckConstraint("CK_OperacionEvento_Datos","\"Cupo\" BETWEEN 1 AND 100000 AND \"PrecioPorPersona\">0 AND \"EdadMinima\" BETWEEN 0 AND 120 AND \"LimiteGrupo\" BETWEEN 1 AND 100 AND \"ApartadoMinutos\" BETWEEN 1 AND 9"));
        b.HasKey(e=>e.Id);b.Property(e=>e.Id).ValueGeneratedNever();b.HasIndex(e=>e.EventoId).IsUnique();b.Property(e=>e.Version).IsConcurrencyToken();b.Property(e=>e.PrecioPorPersona).HasPrecision(12,2);b.HasOne<Evento>().WithOne().HasForeignKey<OperacionEvento>(e=>e.EventoId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<BloqueoEvento> b)
    {
        b.ToTable("BloqueosEventos");b.HasKey(e=>e.Id);b.Property(e=>e.Id).ValueGeneratedNever();b.HasIndex(e=>e.BloqueoId).IsUnique();b.HasOne<Evento>().WithMany().HasForeignKey(e=>e.EventoId).OnDelete(DeleteBehavior.Restrict);b.HasOne<BloqueoOperacion>().WithMany().HasForeignKey(e=>e.BloqueoId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<InscripcionEvento> b)
    {
        b.ToTable("InscripcionesEventos",t=>t.HasCheckConstraint("CK_InscripcionEvento_Datos","\"Entorno\" IN (0,1) AND \"Cantidad\" BETWEEN 1 AND 100 AND \"PrecioPorPersona\">0 AND \"Total\"=\"Cantidad\"*\"PrecioPorPersona\" AND \"VenceEnUtc\">\"CreadoEnUtc\""));
        b.HasKey(e=>e.Id);b.Property(e=>e.Id).ValueGeneratedNever();b.Property(e=>e.Version).IsConcurrencyToken();b.Property(e=>e.SolicitudHash).HasMaxLength(64);b.Property(e=>e.PrecioPorPersona).HasPrecision(12,2);b.Property(e=>e.Total).HasPrecision(12,2);
        b.HasIndex(e=>new{e.EventoId,e.Entorno,e.VenceEnUtc});b.HasIndex(e=>new{e.UsuarioId,e.CreadoEnUtc,e.Id});
        b.HasOne<Evento>().WithMany().HasForeignKey(e=>e.EventoId).OnDelete(DeleteBehavior.Restrict);b.HasOne<Evento>().WithMany().HasForeignKey(e=>e.EventoOriginalId).OnDelete(DeleteBehavior.Restrict);b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(e=>e.UsuarioId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<ParticipanteEvento> b)
    {
        b.ToTable("ParticipantesEventos",t=>t.HasCheckConstraint("CK_ParticipanteEvento_Asistencia","(\"AsistenciaEnUtc\" IS NULL)=(\"RegistradoPorId\" IS NULL)"));b.HasKey(e=>e.Id);b.Property(e=>e.Id).ValueGeneratedNever();b.Property(e=>e.NumeroCliente).HasMaxLength(9);b.Property(e=>e.Nombre).HasMaxLength(150);b.HasIndex(e=>new{e.InscripcionId,e.ClientePersonaId}).IsUnique();
        b.HasOne<InscripcionEvento>().WithMany().HasForeignKey(e=>e.InscripcionId).OnDelete(DeleteBehavior.Restrict);b.HasOne<ClientePersona>().WithMany().HasForeignKey(e=>e.ClientePersonaId).OnDelete(DeleteBehavior.Restrict);b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(e=>e.TutorUsuarioId).OnDelete(DeleteBehavior.Restrict);b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(e=>e.RegistradoPorId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<PagoEvento> b)
    {
        b.ToTable("PagosEventos",t=>t.HasCheckConstraint("CK_PagoEvento_Datos","\"Importe\">0 AND \"Entorno\" IN (0,1) AND \"Estado\" BETWEEN 0 AND 3 AND (\"Estado\"<>1 OR \"ConfirmadoEnUtc\" IS NOT NULL)"));b.HasKey(e=>e.Id);b.Property(e=>e.Id).ValueGeneratedNever();b.Property(e=>e.Importe).HasPrecision(12,2);b.Property(e=>e.ReferenciaExterna).HasMaxLength(80);b.HasOne<InscripcionEvento>().WithOne().HasForeignKey<PagoEvento>(e=>e.InscripcionId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<MovimientoEvento> b)
    {
        b.ToTable("MovimientosEventos");b.HasKey(e=>e.Id);b.Property(e=>e.Id).ValueGeneratedNever();b.Property(e=>e.SolicitudHash).HasMaxLength(64);b.Property(e=>e.Accion).HasMaxLength(40);b.Property(e=>e.Motivo).HasMaxLength(500);b.Property(e=>e.Resultado).HasColumnType("jsonb");b.HasOne<Evento>().WithMany().HasForeignKey(e=>e.EventoId).OnDelete(DeleteBehavior.Restrict);b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(e=>e.ActorId).OnDelete(DeleteBehavior.Restrict);
    }
}
