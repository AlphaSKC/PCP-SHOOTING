using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ActivacionPresencialCartaq : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ContratoCartaq_Estado",
                table: "ContratacionesCartaq");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ContratoCartaq_Importes",
                table: "ContratacionesCartaq");

            migrationBuilder.AddColumn<Guid>(
                name: "RegularizacionCartaqId",
                table: "ContratacionesCartaq",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevisadoPorId",
                table: "ContratacionesCartaq",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RevisionAprobadaEnUtc",
                table: "ContratacionesCartaq",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConfiguracionCartaq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TarifaBaseRecarga = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    UnidadRecarga = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    ActualizadoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActualizadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionCartaq", x => x.Id);
                    table.CheckConstraint("CK_ConfiguracionCartaq_Datos", "\"Id\"='c34fa293-073d-4903-bcd0-70cde0606b90'::uuid AND ((\"TarifaBaseRecarga\" IS NULL AND \"UnidadRecarga\" IS NULL) OR (\"TarifaBaseRecarga\" IS NOT NULL AND \"TarifaBaseRecarga\">0 AND \"UnidadRecarga\" IS NOT NULL AND length(trim(\"UnidadRecarga\"))>0))");
                    table.ForeignKey(
                        name: "FK_ConfiguracionCartaq_PerfilesUsuario_ActualizadoPorId",
                        column: x => x.ActualizadoPorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RegularizacionesCartaq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientePersonaId = table.Column<Guid>(type: "uuid", nullable: false),
                    MembresiaAnteriorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Entorno = table.Column<int>(type: "integer", nullable: false),
                    InscripcionCubierta = table.Column<bool>(type: "boolean", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistradoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    InicioVigencia = table.Column<DateOnly>(type: "date", nullable: false),
                    FinVigenciaExclusivo = table.Column<DateOnly>(type: "date", nullable: false),
                    Motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegularizacionesCartaq", x => x.Id);
                    table.CheckConstraint("CK_RegularizacionCartaq_Datos", "\"Entorno\" IN (0,1) AND \"FinVigenciaExclusivo\">\"InicioVigencia\" AND length(trim(\"Motivo\"))>0");
                    table.ForeignKey(
                        name: "FK_RegularizacionesCartaq_ClientesPersonas_ClientePersonaId",
                        column: x => x.ClientePersonaId,
                        principalTable: "ClientesPersonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegularizacionesCartaq_Membresias_MembresiaAnteriorId",
                        column: x => x.MembresiaAnteriorId,
                        principalTable: "Membresias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RegularizacionesCartaq_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContratacionesCartaq_RegularizacionCartaqId",
                table: "ContratacionesCartaq",
                column: "RegularizacionCartaqId");

            migrationBuilder.CreateIndex(
                name: "IX_ContratacionesCartaq_RevisadoPorId",
                table: "ContratacionesCartaq",
                column: "RevisadoPorId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ContratoCartaq_Estado",
                table: "ContratacionesCartaq",
                sql: "\"Entorno\" IN (0,1) AND ((\"Estado\"=0 AND \"PagoConfirmadoEnUtc\" IS NULL AND \"InicioPropuesto\" IS NULL AND \"FinPropuestoExclusivo\" IS NULL) OR (\"Estado\" IN (1,3) AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND \"PagoEfectuadoEnUtc\" IS NOT NULL AND \"InicioPropuesto\" IS NOT NULL AND \"FinPropuestoExclusivo\" IS NOT NULL AND \"FinPropuestoExclusivo\">\"InicioPropuesto\") OR (\"Estado\"=2 AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND \"InicioPropuesto\" IS NULL AND \"FinPropuestoExclusivo\" IS NULL)) AND (\"Estado\"<>3 OR \"RevisionAprobadaEnUtc\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ContratoCartaq_Importes",
                table: "ContratacionesCartaq",
                sql: "\"Anualidad\">0 AND \"Inscripcion\">=0 AND \"Total\"=\"Anualidad\"+\"Inscripcion\" AND ((\"Tipo\"=0 AND \"Inscripcion\">0 AND \"ContratacionAnteriorId\" IS NULL) OR (\"Tipo\"=1 AND \"Inscripcion\"=0 AND (\"ContratacionAnteriorId\" IS NOT NULL OR \"RegularizacionCartaqId\" IS NOT NULL)))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ContratoCartaq_Revision",
                table: "ContratacionesCartaq",
                sql: "(\"RevisionAprobadaEnUtc\" IS NULL)=(\"RevisadoPorId\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionCartaq_ActualizadoPorId",
                table: "ConfiguracionCartaq",
                column: "ActualizadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_RegularizacionesCartaq_ActorId",
                table: "RegularizacionesCartaq",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_RegularizacionesCartaq_ClientePersonaId_Entorno",
                table: "RegularizacionesCartaq",
                columns: new[] { "ClientePersonaId", "Entorno" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegularizacionesCartaq_MembresiaAnteriorId",
                table: "RegularizacionesCartaq",
                column: "MembresiaAnteriorId");

            migrationBuilder.AddForeignKey(
                name: "FK_ContratacionesCartaq_PerfilesUsuario_RevisadoPorId",
                table: "ContratacionesCartaq",
                column: "RevisadoPorId",
                principalTable: "PerfilesUsuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ContratacionesCartaq_RegularizacionesCartaq_RegularizacionC~",
                table: "ContratacionesCartaq",
                column: "RegularizacionCartaqId",
                principalTable: "RegularizacionesCartaq",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                ALTER TABLE "RegularizacionesCartaq" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "ConfiguracionCartaq" ENABLE ROW LEVEL SECURITY;
                DO $$ DECLARE rol text; BEGIN FOREACH rol IN ARRAY ARRAY['anon','authenticated'] LOOP
                  IF EXISTS(SELECT 1 FROM pg_roles WHERE rolname=rol) THEN
                    EXECUTE format('REVOKE ALL ON TABLE "RegularizacionesCartaq", "ConfiguracionCartaq" FROM %I',rol);
                  END IF;
                END LOOP; END $$;
                CREATE FUNCTION pcp_regularizacion_cartaq_fija() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  RAISE EXCEPTION 'La regularización CARTAQ es inmutable' USING ERRCODE='23514';
                END $$;
                CREATE TRIGGER pcp_regularizacion_cartaq_fija BEFORE UPDATE OR DELETE ON "RegularizacionesCartaq"
                  FOR EACH ROW EXECUTE FUNCTION pcp_regularizacion_cartaq_fija();
                CREATE FUNCTION pcp_revision_cartaq_fija() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  IF OLD."RevisionAprobadaEnUtc" IS NOT NULL AND
                    (NEW."RevisionAprobadaEnUtc" IS DISTINCT FROM OLD."RevisionAprobadaEnUtc" OR NEW."RevisadoPorId" IS DISTINCT FROM OLD."RevisadoPorId") THEN
                    RAISE EXCEPTION 'La revisión aprobada CARTAQ es inmutable' USING ERRCODE='23514';
                  END IF;
                  IF OLD."Estado"=3 AND ROW(NEW."Estado",NEW."InicioPropuesto",NEW."FinPropuestoExclusivo",NEW."PagoEfectuadoEnUtc") IS DISTINCT FROM
                    ROW(OLD."Estado",OLD."InicioPropuesto",OLD."FinPropuestoExclusivo",OLD."PagoEfectuadoEnUtc") THEN
                    RAISE EXCEPTION 'La vigencia activada CARTAQ es inmutable' USING ERRCODE='23514';
                  END IF; RETURN NEW;
                END $$;
                CREATE TRIGGER pcp_revision_cartaq_fija BEFORE UPDATE ON "ContratacionesCartaq"
                  FOR EACH ROW EXECUTE FUNCTION pcp_revision_cartaq_fija();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN IF EXISTS(SELECT 1 FROM "ContratacionesCartaq" WHERE "RevisionAprobadaEnUtc" IS NOT NULL OR "RegularizacionCartaqId" IS NOT NULL)
                  OR EXISTS(SELECT 1 FROM "RegularizacionesCartaq") OR EXISTS(SELECT 1 FROM "ConfiguracionCartaq")
                THEN RAISE EXCEPTION 'No se puede retirar CARTAQ con revisiones, configuración o regularizaciones'; END IF; END $$;
                DROP TRIGGER IF EXISTS pcp_revision_cartaq_fija ON "ContratacionesCartaq";
                DROP FUNCTION IF EXISTS pcp_revision_cartaq_fija();
                DROP FUNCTION IF EXISTS pcp_regularizacion_cartaq_fija() CASCADE;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_ContratacionesCartaq_PerfilesUsuario_RevisadoPorId",
                table: "ContratacionesCartaq");

            migrationBuilder.DropForeignKey(
                name: "FK_ContratacionesCartaq_RegularizacionesCartaq_RegularizacionC~",
                table: "ContratacionesCartaq");

            migrationBuilder.DropTable(
                name: "ConfiguracionCartaq");

            migrationBuilder.DropTable(
                name: "RegularizacionesCartaq");

            migrationBuilder.DropIndex(
                name: "IX_ContratacionesCartaq_RegularizacionCartaqId",
                table: "ContratacionesCartaq");

            migrationBuilder.DropIndex(
                name: "IX_ContratacionesCartaq_RevisadoPorId",
                table: "ContratacionesCartaq");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ContratoCartaq_Estado",
                table: "ContratacionesCartaq");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ContratoCartaq_Importes",
                table: "ContratacionesCartaq");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ContratoCartaq_Revision",
                table: "ContratacionesCartaq");

            migrationBuilder.DropColumn(
                name: "RegularizacionCartaqId",
                table: "ContratacionesCartaq");

            migrationBuilder.DropColumn(
                name: "RevisadoPorId",
                table: "ContratacionesCartaq");

            migrationBuilder.DropColumn(
                name: "RevisionAprobadaEnUtc",
                table: "ContratacionesCartaq");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ContratoCartaq_Estado",
                table: "ContratacionesCartaq",
                sql: "\"Entorno\" IN (0,1) AND ((\"Estado\"=0 AND \"PagoConfirmadoEnUtc\" IS NULL AND \"InicioPropuesto\" IS NULL AND \"FinPropuestoExclusivo\" IS NULL) OR (\"Estado\"=1 AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND \"PagoEfectuadoEnUtc\" IS NOT NULL AND \"InicioPropuesto\" IS NOT NULL AND \"FinPropuestoExclusivo\" IS NOT NULL AND \"FinPropuestoExclusivo\">\"InicioPropuesto\") OR (\"Estado\"=2 AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND \"InicioPropuesto\" IS NULL AND \"FinPropuestoExclusivo\" IS NULL))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ContratoCartaq_Importes",
                table: "ContratacionesCartaq",
                sql: "\"Anualidad\">0 AND \"Inscripcion\">=0 AND \"Total\"=\"Anualidad\"+\"Inscripcion\" AND ((\"Tipo\"=0 AND \"Inscripcion\">0 AND \"ContratacionAnteriorId\" IS NULL) OR (\"Tipo\"=1 AND \"Inscripcion\"=0 AND \"ContratacionAnteriorId\" IS NOT NULL))");
        }
    }
}
