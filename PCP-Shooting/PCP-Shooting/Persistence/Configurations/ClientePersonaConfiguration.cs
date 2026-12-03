using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PCP_Shooting.Persistence.Models;
namespace PCP_Shooting.Persistence.Configurations;

public sealed class ClientePersonaConfiguration : IEntityTypeConfiguration<ClientePersona>,IEntityTypeConfiguration<OperacionClientePersona>
{
    public void Configure(EntityTypeBuilder<ClientePersona> b)
    {
        b.ToTable("ClientesPersonas",t=>
        {
            t.HasCheckConstraint("CK_ClientePersona_Numero","\"NumeroCliente\" ~ '^[1-9][0-9]{8}$'");
            t.HasCheckConstraint("CK_ClientePersona_Identidad","(\"UsuarioId\" IS NOT NULL AND \"TutorUsuarioId\" IS NULL AND \"NombreMenor\" IS NULL) OR (\"UsuarioId\" IS NULL AND \"TutorUsuarioId\" IS NOT NULL AND \"NombreMenor\" IS NOT NULL AND length(trim(\"NombreMenor\"))>0 AND \"Nacimiento\" IS NOT NULL)");
        });
        b.Property(p=>p.Id).ValueGeneratedNever();b.Property(p=>p.NumeroCliente).HasMaxLength(9).IsRequired();
        b.Property(p=>p.NombreMenor).HasMaxLength(150);b.Property(p=>p.Version).IsConcurrencyToken();
        b.HasIndex(p=>p.NumeroCliente).IsUnique();b.HasIndex(p=>p.UsuarioId).IsUnique().HasFilter("\"UsuarioId\" IS NOT NULL");
        b.HasIndex(p=>new{p.TutorUsuarioId,p.Activo,p.Id});
        b.HasOne(p=>p.Usuario).WithOne(p=>p.Cliente).HasForeignKey<ClientePersona>(p=>p.UsuarioId);
        b.HasOne(p=>p.Tutor).WithMany().HasForeignKey(p=>p.TutorUsuarioId);
    }
    public void Configure(EntityTypeBuilder<OperacionClientePersona> b)
    {
        b.ToTable("OperacionesClientesPersonas");b.Property(o=>o.Id).ValueGeneratedNever();b.Property(o=>o.SolicitudHash).HasMaxLength(64);
        b.Property(o=>o.Resultado).HasColumnType("jsonb");b.HasOne<ClientePersona>().WithMany().HasForeignKey(o=>o.ClienteId);
        b.HasOne<PerfilUsuario>().WithMany().HasForeignKey(o=>o.ActorId);b.HasIndex(o=>new{o.ClienteId,o.FechaUtc});
    }
}
