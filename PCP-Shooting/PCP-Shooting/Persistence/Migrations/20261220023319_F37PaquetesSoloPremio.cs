using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class F37PaquetesSoloPremio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ReservaWeb_Precios",
                table: "ReservasWeb");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Paquete_Activo",
                table: "Paquetes");

            migrationBuilder.AddColumn<bool>(
                name: "SoloPremio",
                table: "Paquetes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TextoPremio",
                table: "ConfiguracionPremiosPaquetes",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReservaWeb_Precios",
                table: "ReservasWeb",
                sql: "(\"PrecioPorPersona\" > 0 OR (\"EsCanjePremio\" AND \"PrecioPorPersona\" = 0)) AND ((NOT \"EsCanjePremio\" AND \"Total\" > 0) OR (\"EsCanjePremio\" AND \"Total\" = 0 AND \"PagoConfirmadoEnUtc\" IS NOT NULL)) AND (\"PrecioSocioInformativo\" IS NULL OR \"PrecioSocioInformativo\" > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Paquete_Activo",
                table: "Paquetes",
                sql: "CASE WHEN \"SoloPremio\" THEN \"PrecioPorPersona\" IS NOT NULL AND \"PrecioPorPersona\" = 0 AND \"PrecioSocioCartaq\" IS NULL ELSE NOT \"Activo\" OR (\"PrecioPorPersona\" IS NOT NULL AND \"PrecioPorPersona\" > 0 AND (\"PrecioSocioCartaq\" IS NULL OR \"PrecioSocioCartaq\" > 0)) END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ReservaWeb_Precios",
                table: "ReservasWeb");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Paquete_Activo",
                table: "Paquetes");

            migrationBuilder.DropColumn(
                name: "SoloPremio",
                table: "Paquetes");

            migrationBuilder.DropColumn(
                name: "TextoPremio",
                table: "ConfiguracionPremiosPaquetes");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReservaWeb_Precios",
                table: "ReservasWeb",
                sql: "\"PrecioPorPersona\" > 0 AND ((NOT \"EsCanjePremio\" AND \"Total\" > 0) OR (\"EsCanjePremio\" AND \"Total\" = 0 AND \"PagoConfirmadoEnUtc\" IS NOT NULL)) AND (\"PrecioSocioInformativo\" IS NULL OR \"PrecioSocioInformativo\" > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Paquete_Activo",
                table: "Paquetes",
                sql: "NOT \"Activo\" OR (\"PrecioPorPersona\" IS NOT NULL AND \"PrecioPorPersona\" > 0 AND (\"PrecioSocioCartaq\" IS NULL OR \"PrecioSocioCartaq\" > 0))");
        }
    }
}
