using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ApartadosInventarioAlimentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DetallesOrdenAlimentos_ProductoId",
                table: "DetallesOrdenAlimentos");

            migrationBuilder.AddColumn<int>(
                name: "CantidadApartada",
                table: "DetallesOrdenAlimentos",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_DetallesAlimentos_ProductoApartado",
                table: "DetallesOrdenAlimentos",
                column: "ProductoId",
                filter: "\"CantidadApartada\">0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DetalleAlimentos_Apartada",
                table: "DetallesOrdenAlimentos",
                sql: "\"CantidadApartada\" BETWEEN 0 AND \"Cantidad\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DetallesAlimentos_ProductoApartado",
                table: "DetallesOrdenAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DetalleAlimentos_Apartada",
                table: "DetallesOrdenAlimentos");

            migrationBuilder.DropColumn(
                name: "CantidadApartada",
                table: "DetallesOrdenAlimentos");

            migrationBuilder.CreateIndex(
                name: "IX_DetallesOrdenAlimentos_ProductoId",
                table: "DetallesOrdenAlimentos",
                column: "ProductoId");
        }
    }
}
