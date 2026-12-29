using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class F44PrepagoAlimentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenAlimentos_Estado",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip");

            migrationBuilder.AddColumn<int>(
                name: "EntornoPago",
                table: "OrdenesAlimentos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VencePagoEnUtc",
                table: "OrdenesAlimentos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OrdenAlimentosId",
                table: "IntentosPagoClip",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesAlimentos_VencePagoEnUtc",
                table: "OrdenesAlimentos",
                column: "VencePagoEnUtc",
                filter: "\"Estado\"=6");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenAlimentos_Estado",
                table: "OrdenesAlimentos",
                sql: "\"Estado\" IN (0,1,2,3,4,5,6,7)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenAlimentos_Prepago",
                table: "OrdenesAlimentos",
                sql: "(\"VencePagoEnUtc\" IS NULL AND \"Estado\" NOT IN (6,7) AND \"EntornoPago\" IS NULL) OR (\"VencePagoEnUtc\" IS NOT NULL AND ((\"Estado\" IN (6,7) AND \"PagoConfirmadoEnUtc\" IS NULL) OR (\"Estado\" BETWEEN 0 AND 4 AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND \"MetodoCobro\"=0)) AND ((\"EsMostrador\" AND \"EntornoPago\" IS NULL) OR (NOT \"EsMostrador\" AND \"EntornoPago\" IS NOT NULL AND \"EntornoPago\" IN (0,1))))");

            migrationBuilder.CreateIndex(
                name: "IX_IntentosPagoClip_OrdenAlimentosId",
                table: "IntentosPagoClip",
                column: "OrdenAlimentosId",
                unique: true,
                filter: "\"Estado\" <> 3 AND \"OrdenAlimentosId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip",
                sql: "num_nonnulls(\"PedidoId\",\"ReservaId\",\"ContratacionCartaqId\",\"InscripcionEventoId\",\"OrdenAlimentosId\")=1");

            migrationBuilder.AddForeignKey(
                name: "FK_IntentosPagoClip_OrdenesAlimentos_OrdenAlimentosId",
                table: "IntentosPagoClip",
                column: "OrdenAlimentosId",
                principalTable: "OrdenesAlimentos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM "OrdenesAlimentos" WHERE "VencePagoEnUtc" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Hay órdenes con prepago. No se puede eliminar su historial.';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_IntentosPagoClip_OrdenesAlimentos_OrdenAlimentosId",
                table: "IntentosPagoClip");

            migrationBuilder.DropIndex(
                name: "IX_OrdenesAlimentos_VencePagoEnUtc",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenAlimentos_Estado",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenAlimentos_Prepago",
                table: "OrdenesAlimentos");

            migrationBuilder.DropIndex(
                name: "IX_IntentosPagoClip_OrdenAlimentosId",
                table: "IntentosPagoClip");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "EntornoPago",
                table: "OrdenesAlimentos");

            migrationBuilder.DropColumn(
                name: "VencePagoEnUtc",
                table: "OrdenesAlimentos");

            migrationBuilder.DropColumn(
                name: "OrdenAlimentosId",
                table: "IntentosPagoClip");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenAlimentos_Estado",
                table: "OrdenesAlimentos",
                sql: "\"Estado\" IN (0,1,2,3,4,5)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip",
                sql: "num_nonnulls(\"PedidoId\",\"ReservaId\",\"ContratacionCartaqId\",\"InscripcionEventoId\")=1");
        }
    }
}
