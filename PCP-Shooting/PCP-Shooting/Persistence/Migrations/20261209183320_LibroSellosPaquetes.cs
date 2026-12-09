using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LibroSellosPaquetes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "AcreditaSellosPaquetes", table: "PagosReserva", type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<bool>(
                name: "EsPrueba",
                table: "PagosReserva",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "AcreditacionesSellosPaquetes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Unidades = table.Column<int>(type: "integer", nullable: false),
                    PagoConfirmadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AcreditadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EsPrueba = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcreditacionesSellosPaquetes", x => x.Id);
                    table.CheckConstraint("CK_Acreditacion_Unidades", "\"Unidades\" > 0");
                    table.ForeignKey(
                        name: "FK_AcreditacionesSellosPaquetes_PagosReserva_Id",
                        column: x => x.Id,
                        principalTable: "PagosReserva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AcreditacionesSellosPaquetes_ReservasWeb_ReservaId",
                        column: x => x.ReservaId,
                        principalTable: "ReservasWeb",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LotesSellosPaquetes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AcreditacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipanteReservaId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientePersonaId = table.Column<Guid>(type: "uuid", nullable: false),
                    NumeroCliente = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    PaqueteId = table.Column<Guid>(type: "uuid", nullable: false),
                    CodigoPaquete = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    NombrePaquete = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Cantidad = table.Column<int>(type: "integer", nullable: false),
                    Consumidos = table.Column<int>(type: "integer", nullable: false),
                    ObtenidoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    VenceEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ZonaHoraria = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LotesSellosPaquetes", x => x.Id);
                    table.CheckConstraint("CK_LoteSellos_Cantidad", "\"Cantidad\" > 0 AND \"Consumidos\" BETWEEN 0 AND \"Cantidad\"");
                    table.CheckConstraint("CK_LoteSellos_Fechas", "\"VenceEnUtc\" > \"ObtenidoEnUtc\"");
                    table.CheckConstraint("CK_LoteSellos_Numero", "\"NumeroCliente\" ~ '^[1-9][0-9]{8}$'");
                    table.ForeignKey(
                        name: "FK_LotesSellosPaquetes_AcreditacionesSellosPaquetes_Acreditaci~",
                        column: x => x.AcreditacionId,
                        principalTable: "AcreditacionesSellosPaquetes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LotesSellosPaquetes_ClientesPersonas_ClientePersonaId",
                        column: x => x.ClientePersonaId,
                        principalTable: "ClientesPersonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LotesSellosPaquetes_ParticipantesReserva_ParticipanteReserv~",
                        column: x => x.ParticipanteReservaId,
                        principalTable: "ParticipantesReserva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AcreditacionesSellosPaquetes_ReservaId",
                table: "AcreditacionesSellosPaquetes",
                column: "ReservaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LotesSellosPaquetes_AcreditacionId",
                table: "LotesSellosPaquetes",
                column: "AcreditacionId");

            migrationBuilder.CreateIndex(
                name: "IX_LotesSellosPaquetes_ClientePersonaId_VenceEnUtc_ObtenidoEnU~",
                table: "LotesSellosPaquetes",
                columns: new[] { "ClientePersonaId", "VenceEnUtc", "ObtenidoEnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LotesSellosPaquetes_ParticipanteReservaId",
                table: "LotesSellosPaquetes",
                column: "ParticipanteReservaId",
                unique: true);
            migrationBuilder.Sql("""
                ALTER TABLE "AcreditacionesSellosPaquetes" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "LotesSellosPaquetes" ENABLE ROW LEVEL SECURITY;
                DO $$ DECLARE rol text; BEGIN
                  FOREACH rol IN ARRAY ARRAY['anon', 'authenticated'] LOOP
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = rol) THEN
                      EXECUTE format('REVOKE ALL ON TABLE "AcreditacionesSellosPaquetes", "LotesSellosPaquetes" FROM %I', rol);
                    END IF;
                  END LOOP;
                END $$;
                CREATE FUNCTION proteger_historial_sellos_paquetes() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                  IF TG_OP = 'DELETE' THEN RAISE EXCEPTION 'El historial de sellos no se elimina'; END IF;
                  IF TG_TABLE_NAME = 'AcreditacionesSellosPaquetes' THEN
                    RAISE EXCEPTION 'La acreditacion de sellos es inmutable';
                  END IF;
                  IF (to_jsonb(NEW) - 'Consumidos') IS DISTINCT FROM (to_jsonb(OLD) - 'Consumidos')
                     OR NEW."Consumidos" < OLD."Consumidos" THEN
                    RAISE EXCEPTION 'El origen y vencimiento de los sellos son inmutables';
                  END IF;
                  RETURN NEW;
                END $$;
                CREATE TRIGGER proteger_acreditacion_sellos BEFORE UPDATE OR DELETE ON "AcreditacionesSellosPaquetes"
                  FOR EACH ROW EXECUTE FUNCTION proteger_historial_sellos_paquetes();
                CREATE TRIGGER proteger_lote_sellos BEFORE UPDATE OR DELETE ON "LotesSellosPaquetes"
                  FOR EACH ROW EXECUTE FUNCTION proteger_historial_sellos_paquetes();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                  IF EXISTS (SELECT 1 FROM "AcreditacionesSellosPaquetes") THEN
                    RAISE EXCEPTION 'No se puede retirar el libro con sellos acreditados';
                  END IF;
                END $$;
                DROP TRIGGER proteger_lote_sellos ON "LotesSellosPaquetes";
                DROP TRIGGER proteger_acreditacion_sellos ON "AcreditacionesSellosPaquetes";
                DROP FUNCTION proteger_historial_sellos_paquetes();
                """);
            migrationBuilder.DropTable(
                name: "LotesSellosPaquetes");

            migrationBuilder.DropTable(
                name: "AcreditacionesSellosPaquetes");

            migrationBuilder.DropColumn(
                name: "EsPrueba",
                table: "PagosReserva");
            migrationBuilder.DropColumn(name: "AcreditaSellosPaquetes", table: "PagosReserva");
        }
    }
}
