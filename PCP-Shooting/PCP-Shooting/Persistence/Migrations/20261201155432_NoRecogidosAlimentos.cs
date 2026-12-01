using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NoRecogidosAlimentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenAlimentos_Estado",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OperacionAlimentos_Tipo",
                table: "OperacionesOrdenAlimentos");

            migrationBuilder.AddColumn<string>(
                name: "MotivoNoRecogido",
                table: "OrdenesAlimentos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NoRecogidoEnUtc",
                table: "OrdenesAlimentos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ResueltoPorId",
                table: "OrdenesAlimentos",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CantidadMerma",
                table: "DetallesOrdenAlimentos",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CantidadReintegrada",
                table: "DetallesOrdenAlimentos",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenesAlimentos_ResueltoPorId",
                table: "OrdenesAlimentos",
                column: "ResueltoPorId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenAlimentos_Estado",
                table: "OrdenesAlimentos",
                sql: "\"Estado\" IN (0,1,2,3,4)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenAlimentos_NoRecogido",
                table: "OrdenesAlimentos",
                sql: "(\"Estado\"=4 AND \"NoRecogidoEnUtc\" IS NOT NULL AND \"ResueltoPorId\" IS NOT NULL AND \"MotivoNoRecogido\" IS NOT NULL AND length(trim(\"MotivoNoRecogido\"))>0) OR (\"Estado\"<>4 AND \"NoRecogidoEnUtc\" IS NULL AND \"ResueltoPorId\" IS NULL AND \"MotivoNoRecogido\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OperacionAlimentos_Tipo",
                table: "OperacionesOrdenAlimentos",
                sql: "\"Tipo\" IN ('EnPreparacion','Listo','Cobro','Entrega','NoRecogido')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DetalleAlimentos_Resolucion",
                table: "DetallesOrdenAlimentos",
                sql: "\"CantidadMerma\">=0 AND \"CantidadReintegrada\">=0 AND (\"CantidadMerma\"::bigint+\"CantidadReintegrada\" IN (0,\"Cantidad\")) AND (\"CantidadMerma\"+\"CantidadReintegrada\"=0 OR \"CantidadApartada\"=0)");

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenesAlimentos_PerfilesUsuario_ResueltoPorId",
                table: "OrdenesAlimentos",
                column: "ResueltoPorId",
                principalTable: "PerfilesUsuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrdenesAlimentos_PerfilesUsuario_ResueltoPorId",
                table: "OrdenesAlimentos");

            migrationBuilder.DropIndex(
                name: "IX_OrdenesAlimentos_ResueltoPorId",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenAlimentos_Estado",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenAlimentos_NoRecogido",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OperacionAlimentos_Tipo",
                table: "OperacionesOrdenAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DetalleAlimentos_Resolucion",
                table: "DetallesOrdenAlimentos");

            migrationBuilder.DropColumn(
                name: "MotivoNoRecogido",
                table: "OrdenesAlimentos");

            migrationBuilder.DropColumn(
                name: "NoRecogidoEnUtc",
                table: "OrdenesAlimentos");

            migrationBuilder.DropColumn(
                name: "ResueltoPorId",
                table: "OrdenesAlimentos");

            migrationBuilder.DropColumn(
                name: "CantidadMerma",
                table: "DetallesOrdenAlimentos");

            migrationBuilder.DropColumn(
                name: "CantidadReintegrada",
                table: "DetallesOrdenAlimentos");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenAlimentos_Estado",
                table: "OrdenesAlimentos",
                sql: "\"Estado\" IN (0,1,2,3)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OperacionAlimentos_Tipo",
                table: "OperacionesOrdenAlimentos",
                sql: "\"Tipo\" IN ('EnPreparacion','Listo','Cobro','Entrega')");
        }
    }
}
