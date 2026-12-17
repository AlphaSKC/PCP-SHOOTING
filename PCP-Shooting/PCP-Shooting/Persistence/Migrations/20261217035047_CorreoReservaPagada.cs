using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CorreoReservaPagada : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CorreosReservasPagadas",
                columns: table => new
                {
                    ReservaId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ProximoIntentoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    MensajeJson = table.Column<string>(type: "text", nullable: true),
                    Intentos = table.Column<int>(type: "integer", nullable: false),
                    Resultado = table.Column<int>(type: "integer", nullable: true),
                    ProcesadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ProveedorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CorreosReservasPagadas", x => x.ReservaId);
                    table.ForeignKey(
                        name: "FK_CorreosReservasPagadas_ReservasWeb_ReservaId",
                        column: x => x.ReservaId,
                        principalTable: "ReservasWeb",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CorreosReservasPagadas_ProximoIntentoEnUtc",
                table: "CorreosReservasPagadas",
                column: "ProximoIntentoEnUtc",
                filter: "\"Resultado\" IS NULL");

            migrationBuilder.Sql("""
                ALTER TABLE "CorreosReservasPagadas" ENABLE ROW LEVEL SECURITY;
                DO $$ DECLARE rol text; BEGIN
                  FOREACH rol IN ARRAY ARRAY['anon','authenticated'] LOOP
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = rol) THEN
                      EXECUTE format('REVOKE ALL ON TABLE "CorreosReservasPagadas" FROM %I', rol);
                    END IF;
                  END LOOP;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CorreosReservasPagadas");
        }
    }
}
