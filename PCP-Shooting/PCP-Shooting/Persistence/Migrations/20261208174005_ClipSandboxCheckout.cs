using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ClipSandboxCheckout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsClip",
                table: "PagosReserva",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EsClip",
                table: "Pagos",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "IntentosPagoClip",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    PedidoId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReservaId = table.Column<Guid>(type: "uuid", nullable: true),
                    Importe = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PaymentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Estado = table.Column<int>(type: "integer", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AutenticacionUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UltimaConsultaEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AplicadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntentosPagoClip", x => x.Id);
                    table.CheckConstraint("CK_Clip_Destino", "(\"PedidoId\" IS NOT NULL) <> (\"ReservaId\" IS NOT NULL)");
                    table.CheckConstraint("CK_Clip_Estado", "\"Estado\" BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_Clip_Importe", "\"Importe\" > 0");
                    table.ForeignKey(
                        name: "FK_IntentosPagoClip_Pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "Pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntentosPagoClip_PerfilesUsuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntentosPagoClip_ReservasWeb_ReservaId",
                        column: x => x.ReservaId,
                        principalTable: "ReservasWeb",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IntentosPagoClip_Estado_UltimaConsultaEnUtc",
                table: "IntentosPagoClip",
                columns: new[] { "Estado", "UltimaConsultaEnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_IntentosPagoClip_PaymentId",
                table: "IntentosPagoClip",
                column: "PaymentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntentosPagoClip_PedidoId",
                table: "IntentosPagoClip",
                column: "PedidoId",
                unique: true,
                filter: "\"Estado\" <> 3 AND \"PedidoId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_IntentosPagoClip_ReservaId",
                table: "IntentosPagoClip",
                column: "ReservaId",
                unique: true,
                filter: "\"Estado\" <> 3 AND \"ReservaId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_IntentosPagoClip_UsuarioId",
                table: "IntentosPagoClip",
                column: "UsuarioId");
            // Datos privados: la API usa su conexión de servidor, nunca acceso directo desde Supabase JS.
            migrationBuilder.Sql("ALTER TABLE \"IntentosPagoClip\" ENABLE ROW LEVEL SECURITY;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "EsClip",
                table: "PagosReserva");

            migrationBuilder.DropColumn(
                name: "EsClip",
                table: "Pagos");
        }
    }
}
