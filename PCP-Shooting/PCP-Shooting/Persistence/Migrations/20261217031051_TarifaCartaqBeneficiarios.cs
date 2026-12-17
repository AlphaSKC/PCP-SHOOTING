using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TarifaCartaqBeneficiarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EntornoTarifaCartaq",
                table: "ReservasWeb",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PrecioUnitarioCartaq",
                table: "ParticipantesReserva",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EntornoTarifaCartaq",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "PrecioUnitarioCartaq",
                table: "ParticipantesReserva");
        }
    }
}
