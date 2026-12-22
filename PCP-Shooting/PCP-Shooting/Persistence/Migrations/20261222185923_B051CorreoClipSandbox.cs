using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class B051CorreoClipSandbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsPrueba",
                table: "CorreosReservasPagadas",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Una versión anterior no distingue avisos de prueba de avisos reales.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM "CorreosReservasPagadas" WHERE "EsPrueba" AND "Resultado" IS NULL) THEN
                        RAISE EXCEPTION 'Hay avisos Sandbox pendientes. Cierra los avisos antes de revertir B05.1.';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropColumn(
                name: "EsPrueba",
                table: "CorreosReservasPagadas");
        }
    }
}
