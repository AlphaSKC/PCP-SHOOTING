using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExtrasPorPaquete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExtrasPaquete",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PaqueteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "text", nullable: false),
                    Descripcion = table.Column<string>(type: "text", nullable: true),
                    Precio = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Grupo = table.Column<string>(type: "text", nullable: true),
                    PorDefecto = table.Column<bool>(type: "boolean", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    ProductoId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExtrasPaquete", x => x.Id);
                    table.CheckConstraint("CK_Extra_Precio", "\"Precio\" >= 0");
                    table.ForeignKey(
                        name: "FK_ExtrasPaquete_Paquetes_PaqueteId",
                        column: x => x.PaqueteId,
                        principalTable: "Paquetes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExtrasPaquete_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExtrasReserva",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipanteId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExtraId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Nombre = table.Column<string>(type: "text", nullable: false),
                    Grupo = table.Column<string>(type: "text", nullable: true),
                    Precio = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Cantidad = table.Column<int>(type: "integer", nullable: false),
                    EnClub = table.Column<bool>(type: "boolean", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: true),
                    Metodo = table.Column<string>(type: "text", nullable: true),
                    Referencia = table.Column<string>(type: "text", nullable: true),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExtrasReserva", x => x.Id);
                    table.CheckConstraint("CK_ExtraReserva_Valores", "\"Cantidad\" > 0 AND \"Precio\" >= 0");
                    table.ForeignKey(
                        name: "FK_ExtrasReserva_ParticipantesReserva_ParticipanteId",
                        column: x => x.ParticipanteId,
                        principalTable: "ParticipantesReserva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                ALTER TABLE "ExtrasPaquete" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "ExtrasReserva" ENABLE ROW LEVEL SECURITY;
                REVOKE ALL ON TABLE "ExtrasPaquete", "ExtrasReserva" FROM anon, authenticated;
                """);
            migrationBuilder.CreateIndex(
                name: "IX_ExtrasPaquete_PaqueteId",
                table: "ExtrasPaquete",
                column: "PaqueteId");

            migrationBuilder.CreateIndex(
                name: "IX_ExtrasPaquete_ProductoId",
                table: "ExtrasPaquete",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_ExtrasReserva_ParticipanteId",
                table: "ExtrasReserva",
                column: "ParticipanteId");

            migrationBuilder.CreateIndex(
                name: "IX_ExtrasReserva_ProductoId",
                table: "ExtrasReserva",
                column: "ProductoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExtrasPaquete");

            migrationBuilder.DropTable(
                name: "ExtrasReserva");
        }
    }
}
