using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EquipoPropioCartaq : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EquiposCartaq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientePersonaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Identificador = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RegistradoPorId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistradoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquiposCartaq", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EquiposCartaq_ClientesPersonas_ClientePersonaId",
                        column: x => x.ClientePersonaId,
                        principalTable: "ClientesPersonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EquiposCartaq_PerfilesUsuario_RegistradoPorId",
                        column: x => x.RegistradoPorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RevisionesEquipoCartaq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipanteId = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionAnterior = table.Column<Guid>(type: "uuid", nullable: true),
                    Secuencia = table.Column<int>(type: "integer", nullable: false),
                    FechaUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Entorno = table.Column<int>(type: "integer", nullable: false),
                    Coincide = table.Column<bool>(type: "boolean", nullable: true),
                    CumpleCondicion = table.Column<bool>(type: "boolean", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RevisionesEquipoCartaq", x => x.Id);
                    table.CheckConstraint("CK_RevisionEquipo_Comprobaciones", "(\"Coincide\" IS NULL) = (\"CumpleCondicion\" IS NULL)");
                    table.CheckConstraint("CK_RevisionEquipo_Secuencia", "\"Secuencia\" > 0");
                    table.ForeignKey(
                        name: "FK_RevisionesEquipoCartaq_EquiposCartaq_EquipoId",
                        column: x => x.EquipoId,
                        principalTable: "EquiposCartaq",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RevisionesEquipoCartaq_ParticipantesReserva_ParticipanteId",
                        column: x => x.ParticipanteId,
                        principalTable: "ParticipantesReserva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RevisionesEquipoCartaq_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EquiposCartaq_ClientePersonaId_Identificador",
                table: "EquiposCartaq",
                columns: new[] { "ClientePersonaId", "Identificador" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EquiposCartaq_RegistradoPorId",
                table: "EquiposCartaq",
                column: "RegistradoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_RevisionesEquipoCartaq_ActorId",
                table: "RevisionesEquipoCartaq",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_RevisionesEquipoCartaq_EquipoId",
                table: "RevisionesEquipoCartaq",
                column: "EquipoId");

            migrationBuilder.CreateIndex(
                name: "IX_RevisionesEquipoCartaq_ParticipanteId_Secuencia",
                table: "RevisionesEquipoCartaq",
                columns: new[] { "ParticipanteId", "Secuencia" },
                unique: true);

            migrationBuilder.Sql("""
                DO $$ DECLARE tabla text; rol text; BEGIN
                  FOREACH tabla IN ARRAY ARRAY['EquiposCartaq','RevisionesEquipoCartaq'] LOOP
                    EXECUTE format('ALTER TABLE %I ENABLE ROW LEVEL SECURITY', tabla);
                    FOREACH rol IN ARRAY ARRAY['anon','authenticated'] LOOP
                      IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = rol) THEN
                        EXECUTE format('REVOKE ALL ON TABLE %I FROM %I', tabla, rol);
                      END IF;
                    END LOOP;
                  END LOOP;
                END $$;
                CREATE FUNCTION pcp_equipo_cartaq_inmutable() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  RAISE EXCEPTION 'El registro y las revisiones de equipo CARTAQ son evidencia inmutable' USING ERRCODE='23514';
                END $$;
                CREATE TRIGGER equipo_cartaq_inmutable BEFORE UPDATE OR DELETE ON "EquiposCartaq"
                  FOR EACH ROW EXECUTE FUNCTION pcp_equipo_cartaq_inmutable();
                CREATE TRIGGER revision_equipo_cartaq_inmutable BEFORE UPDATE OR DELETE ON "RevisionesEquipoCartaq"
                  FOR EACH ROW EXECUTE FUNCTION pcp_equipo_cartaq_inmutable();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RevisionesEquipoCartaq");

            migrationBuilder.DropTable(
                name: "EquiposCartaq");

            migrationBuilder.Sql("DROP FUNCTION pcp_equipo_cartaq_inmutable();");
        }
    }
}
