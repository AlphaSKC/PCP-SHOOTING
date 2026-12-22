using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class F40AceptacionReglamento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ReglamentoAceptadoEnUtc",
                table: "ReservasWeb",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReglamentoUrl",
                table: "ReservasWeb",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReservaWeb_Reglamento",
                table: "ReservasWeb",
                sql: "(\"ReglamentoAceptadoEnUtc\" IS NULL) = (\"ReglamentoUrl\" IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ReservaWeb_Reglamento",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "ReglamentoAceptadoEnUtc",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "ReglamentoUrl",
                table: "ReservasWeb");
        }
    }
}
