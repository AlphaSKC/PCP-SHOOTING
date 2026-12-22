using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class F39CartaAlimentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OrdenCarta",
                table: "Productos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Seccion",
                table: "Productos",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SoloMayores",
                table: "Productos",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Producto_Carta",
                table: "Productos",
                sql: "\"Categoria\" = 1 OR (\"Seccion\" IS NULL AND \"OrdenCarta\" IS NULL AND NOT \"SoloMayores\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Producto_Carta",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "OrdenCarta",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "Seccion",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "SoloMayores",
                table: "Productos");
        }
    }
}
