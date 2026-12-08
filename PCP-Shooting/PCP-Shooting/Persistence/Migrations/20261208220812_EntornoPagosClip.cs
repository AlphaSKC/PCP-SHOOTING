using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EntornoPagosClip : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Entorno",
                table: "IntentosPagoClip",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Clip_Entorno",
                table: "IntentosPagoClip",
                sql: "\"Entorno\" IN (0, 1)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Clip_Entorno",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "Entorno",
                table: "IntentosPagoClip");
        }
    }
}
