using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BeneficiariosReserva : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "VersionBeneficiarios",
                table: "ReservasWeb",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<Guid>(
                name: "ClientePersonaId",
                table: "ParticipantesReserva",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NumeroCliente",
                table: "ParticipantesReserva",
                type: "character varying(9)",
                maxLength: 9,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OperacionesBeneficiariosReserva",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservaId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Resultado = table.Column<JsonElement>(type: "jsonb", nullable: false),
                    FechaUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperacionesBeneficiariosReserva", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperacionesBeneficiariosReserva_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionesBeneficiariosReserva_ReservasWeb_ReservaId",
                        column: x => x.ReservaId,
                        principalTable: "ReservasWeb",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ParticipantesReserva_ClientePersonaId",
                table: "ParticipantesReserva",
                column: "ClientePersonaId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Participante_Beneficiario",
                table: "ParticipantesReserva",
                sql: "(\"ClientePersonaId\" IS NULL AND \"NumeroCliente\" IS NULL) OR (\"ClientePersonaId\" IS NOT NULL AND \"NumeroCliente\" IS NOT NULL AND \"NumeroCliente\" ~ '^[1-9][0-9]{8}$')");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesBeneficiariosReserva_ActorId",
                table: "OperacionesBeneficiariosReserva",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesBeneficiariosReserva_ReservaId_FechaUtc",
                table: "OperacionesBeneficiariosReserva",
                columns: new[] { "ReservaId", "FechaUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_ParticipantesReserva_ClientesPersonas_ClientePersonaId",
                table: "ParticipantesReserva",
                column: "ClientePersonaId",
                principalTable: "ClientesPersonas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                ALTER TABLE "OperacionesBeneficiariosReserva" ENABLE ROW LEVEL SECURITY;
                DO $$ DECLARE rol text; BEGIN
                  FOR rol IN SELECT rolname FROM pg_roles WHERE rolname IN ('anon','authenticated') LOOP
                    EXECUTE format('REVOKE ALL ON TABLE %I FROM %I','OperacionesBeneficiariosReserva',rol);
                  END LOOP;
                END $$;
                CREATE FUNCTION pcp_proteger_beneficiarios_reserva() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                  IF ((TG_OP = 'INSERT' AND NEW."ClientePersonaId" IS NOT NULL) OR
                      (TG_OP = 'UPDATE' AND (NEW."ClientePersonaId" IS DISTINCT FROM OLD."ClientePersonaId" OR NEW."NumeroCliente" IS DISTINCT FROM OLD."NumeroCliente")))
                     AND EXISTS (SELECT 1 FROM "PagosReserva" WHERE "ReservaId" = NEW."ReservaId") THEN
                    RAISE EXCEPTION 'No se puede reasignar un beneficiario despues de iniciar el pago' USING ERRCODE='23514';
                  END IF;
                  IF NEW."ClientePersonaId" IS NOT NULL AND NOT EXISTS
                     (SELECT 1 FROM "ClientesPersonas" WHERE "Id"=NEW."ClientePersonaId" AND "NumeroCliente"=NEW."NumeroCliente") THEN
                    RAISE EXCEPTION 'La matricula no corresponde al beneficiario' USING ERRCODE='23514';
                  END IF;
                  RETURN NEW;
                END $$;
                CREATE TRIGGER pcp_beneficiarios_reserva BEFORE INSERT OR UPDATE OF "ClientePersonaId", "NumeroCliente"
                ON "ParticipantesReserva" FOR EACH ROW EXECUTE FUNCTION pcp_proteger_beneficiarios_reserva();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS pcp_beneficiarios_reserva ON \"ParticipantesReserva\"; DROP FUNCTION IF EXISTS pcp_proteger_beneficiarios_reserva();");
            migrationBuilder.DropForeignKey(
                name: "FK_ParticipantesReserva_ClientesPersonas_ClientePersonaId",
                table: "ParticipantesReserva");

            migrationBuilder.DropTable(
                name: "OperacionesBeneficiariosReserva");

            migrationBuilder.DropIndex(
                name: "IX_ParticipantesReserva_ClientePersonaId",
                table: "ParticipantesReserva");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Participante_Beneficiario",
                table: "ParticipantesReserva");

            migrationBuilder.DropColumn(
                name: "VersionBeneficiarios",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "ClientePersonaId",
                table: "ParticipantesReserva");

            migrationBuilder.DropColumn(
                name: "NumeroCliente",
                table: "ParticipantesReserva");
        }
    }
}
