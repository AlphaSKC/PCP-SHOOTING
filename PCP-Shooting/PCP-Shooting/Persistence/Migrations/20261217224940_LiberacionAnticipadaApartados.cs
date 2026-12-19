using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LiberacionAnticipadaApartados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LiberadoEnUtc",
                table: "ReservasWeb",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LiberadoEnUtc",
                table: "Apartados",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReservaWeb_Liberacion",
                table: "ReservasWeb",
                sql: "\"LiberadoEnUtc\" IS NULL OR (\"LiberadoEnUtc\" >= \"CreadoEnUtc\" AND \"LiberadoEnUtc\" < \"VencePagoEnUtc\" AND \"PagoConfirmadoEnUtc\" IS NULL AND NOT \"EsCanjePremio\")");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Apartado_Liberacion",
                table: "Apartados",
                sql: "\"LiberadoEnUtc\" IS NULL OR (\"LiberadoEnUtc\" >= \"CreadoEnUtc\" AND \"LiberadoEnUtc\" < \"VenceEnUtc\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ReservaWeb_Liberacion",
                table: "ReservasWeb");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Apartado_Liberacion",
                table: "Apartados");

            migrationBuilder.DropColumn(
                name: "LiberadoEnUtc",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "LiberadoEnUtc",
                table: "Apartados");
        }
    }
}
