using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ContratacionPagosCartaq : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip");

            migrationBuilder.AddColumn<Guid>(
                name: "ContratacionCartaqId",
                table: "IntentosPagoClip",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ContratacionesCartaq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientePersonaId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreadoPorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContratacionAnteriorId = table.Column<Guid>(type: "uuid", nullable: true),
                    Entorno = table.Column<int>(type: "integer", nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    Estado = table.Column<int>(type: "integer", nullable: false),
                    Inscripcion = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Anualidad = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PagoConfirmadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PagoEfectuadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MotivoPendiente = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    InicioPropuesto = table.Column<DateOnly>(type: "date", nullable: true),
                    FinPropuestoExclusivo = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContratacionesCartaq", x => x.Id);
                    table.CheckConstraint("CK_ContratoCartaq_Estado", "\"Entorno\" IN (0,1) AND ((\"Estado\"=0 AND \"PagoConfirmadoEnUtc\" IS NULL AND \"InicioPropuesto\" IS NULL AND \"FinPropuestoExclusivo\" IS NULL) OR (\"Estado\"=1 AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND \"PagoEfectuadoEnUtc\" IS NOT NULL AND \"InicioPropuesto\" IS NOT NULL AND \"FinPropuestoExclusivo\" IS NOT NULL AND \"FinPropuestoExclusivo\">\"InicioPropuesto\") OR (\"Estado\"=2 AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND \"InicioPropuesto\" IS NULL AND \"FinPropuestoExclusivo\" IS NULL))");
                    table.CheckConstraint("CK_ContratoCartaq_Importes", "\"Anualidad\">0 AND \"Inscripcion\">=0 AND \"Total\"=\"Anualidad\"+\"Inscripcion\" AND ((\"Tipo\"=0 AND \"Inscripcion\">0 AND \"ContratacionAnteriorId\" IS NULL) OR (\"Tipo\"=1 AND \"Inscripcion\"=0 AND \"ContratacionAnteriorId\" IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_ContratacionesCartaq_ClientesPersonas_ClientePersonaId",
                        column: x => x.ClientePersonaId,
                        principalTable: "ClientesPersonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContratacionesCartaq_ContratacionesCartaq_ContratacionAnter~",
                        column: x => x.ContratacionAnteriorId,
                        principalTable: "ContratacionesCartaq",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContratacionesCartaq_PerfilesUsuario_CreadoPorId",
                        column: x => x.CreadoPorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContratacionesCartaq_PerfilesUsuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PagosCartaq",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContratacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Importe = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Entorno = table.Column<int>(type: "integer", nullable: false),
                    Estado = table.Column<int>(type: "integer", nullable: false),
                    ReferenciaExterna = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConfirmadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagosCartaq", x => x.Id);
                    table.CheckConstraint("CK_PagoCartaq_Datos", "\"Importe\">0 AND \"Estado\" BETWEEN 0 AND 3 AND \"Entorno\" IN (0,1) AND (\"Estado\"<>1 OR \"ConfirmadoEnUtc\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_PagosCartaq_ContratacionesCartaq_ContratacionId",
                        column: x => x.ContratacionId,
                        principalTable: "ContratacionesCartaq",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IntentosPagoClip_ContratacionCartaqId",
                table: "IntentosPagoClip",
                column: "ContratacionCartaqId",
                unique: true,
                filter: "\"Estado\" <> 3 AND \"ContratacionCartaqId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip",
                sql: "num_nonnulls(\"PedidoId\",\"ReservaId\",\"ContratacionCartaqId\")=1");

            migrationBuilder.CreateIndex(
                name: "IX_ContratacionesCartaq_ClientePersonaId_Entorno",
                table: "ContratacionesCartaq",
                columns: new[] { "ClientePersonaId", "Entorno" },
                unique: true,
                filter: "\"Estado\"=0");

            migrationBuilder.CreateIndex(
                name: "IX_ContratacionesCartaq_ContratacionAnteriorId",
                table: "ContratacionesCartaq",
                column: "ContratacionAnteriorId");

            migrationBuilder.CreateIndex(
                name: "IX_ContratacionesCartaq_CreadoPorId",
                table: "ContratacionesCartaq",
                column: "CreadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_ContratacionesCartaq_UsuarioId_CreadoEnUtc_Id",
                table: "ContratacionesCartaq",
                columns: new[] { "UsuarioId", "CreadoEnUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_PagosCartaq_ContratacionId",
                table: "PagosCartaq",
                column: "ContratacionId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_IntentosPagoClip_ContratacionesCartaq_ContratacionCartaqId",
                table: "IntentosPagoClip",
                column: "ContratacionCartaqId",
                principalTable: "ContratacionesCartaq",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                ALTER TABLE "ContratacionesCartaq" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "PagosCartaq" ENABLE ROW LEVEL SECURITY;
                DO $$ DECLARE rol text; BEGIN FOREACH rol IN ARRAY ARRAY['anon','authenticated'] LOOP
                  IF EXISTS(SELECT 1 FROM pg_roles WHERE rolname=rol) THEN
                    EXECUTE format('REVOKE ALL ON TABLE "ContratacionesCartaq", "PagosCartaq" FROM %I',rol);
                  END IF;
                END LOOP; END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN IF EXISTS(SELECT 1 FROM "ContratacionesCartaq") OR
                  EXISTS(SELECT 1 FROM "IntentosPagoClip" WHERE "ContratacionCartaqId" IS NOT NULL)
                THEN RAISE EXCEPTION 'No se puede retirar CARTAQ con contrataciones o intentos registrados'; END IF; END $$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_IntentosPagoClip_ContratacionesCartaq_ContratacionCartaqId",
                table: "IntentosPagoClip");

            migrationBuilder.DropTable(
                name: "PagosCartaq");

            migrationBuilder.DropTable(
                name: "ContratacionesCartaq");

            migrationBuilder.DropIndex(
                name: "IX_IntentosPagoClip_ContratacionCartaqId",
                table: "IntentosPagoClip");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "ContratacionCartaqId",
                table: "IntentosPagoClip");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip",
                sql: "(\"PedidoId\" IS NOT NULL) <> (\"ReservaId\" IS NOT NULL)");
        }
    }
}
