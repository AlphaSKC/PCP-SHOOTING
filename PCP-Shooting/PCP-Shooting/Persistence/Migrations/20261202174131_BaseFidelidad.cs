using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BaseFidelidad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionFidelidad",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false),
                    VisitasRequeridas = table.Column<int>(type: "integer", nullable: false),
                    Recompensa = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    ActualizadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionFidelidad", x => x.Id);
                    table.CheckConstraint("CK_Fidelidad_Config", "\"VisitasRequeridas\" BETWEEN 2 AND 30 AND \"Version\" BETWEEN 1 AND 9007199254740991");
                    table.CheckConstraint("CK_Fidelidad_Unica", "\"Id\"='22ab281e-a9f7-45cc-9ad7-b641a902c149'");
                });

            migrationBuilder.CreateTable(
                name: "TarjetasFidelidad",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Sellos = table.Column<int>(type: "integer", nullable: false),
                    TotalVisitas = table.Column<long>(type: "bigint", nullable: false),
                    Secuencia = table.Column<long>(type: "bigint", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TarjetasFidelidad", x => x.Id);
                    table.CheckConstraint("CK_Fidelidad_Saldo", "\"Sellos\" BETWEEN 0 AND 29 AND \"TotalVisitas\">=0 AND \"Secuencia\">=0");
                    table.ForeignKey(
                        name: "FK_TarjetasFidelidad_PerfilesUsuario_Id",
                        column: x => x.Id,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientosFidelidad",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservaId = table.Column<Guid>(type: "uuid", nullable: true),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    Cambio = table.Column<int>(type: "integer", nullable: false),
                    Secuencia = table.Column<long>(type: "bigint", nullable: false),
                    Motivo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FechaUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosFidelidad", x => x.Id);
                    table.CheckConstraint("CK_Fidelidad_Movimiento", "\"Tipo\" IN (2,3) AND \"Cambio\" BETWEEN -30 AND 30 AND \"Cambio\"<>0 AND \"Secuencia\">0");
                    table.ForeignKey(
                        name: "FK_MovimientosFidelidad_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosFidelidad_ReservasWeb_ReservaId",
                        column: x => x.ReservaId,
                        principalTable: "ReservasWeb",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosFidelidad_TarjetasFidelidad_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "TarjetasFidelidad",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperacionesFidelidad",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Resultado = table.Column<JsonElement>(type: "jsonb", nullable: false),
                    FechaUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperacionesFidelidad", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperacionesFidelidad_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionesFidelidad_TarjetasFidelidad_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "TarjetasFidelidad",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecompensasFidelidad",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    VisitasRequeridas = table.Column<int>(type: "integer", nullable: false),
                    GeneradaEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecompensasFidelidad", x => x.Id);
                    table.CheckConstraint("CK_Fidelidad_Recompensa", "\"VisitasRequeridas\" BETWEEN 2 AND 30");
                    table.ForeignKey(
                        name: "FK_RecompensasFidelidad_TarjetasFidelidad_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "TarjetasFidelidad",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ConfiguracionFidelidad",
                columns: new[] { "Id", "Activa", "ActualizadoEnUtc", "Recompensa", "Version", "VisitasRequeridas" },
                values: new object[] { new Guid("22ab281e-a9f7-45cc-9ad7-b641a902c149"), false, new DateTime(2026, 12, 2, 0, 0, 0, 0, DateTimeKind.Utc), "", 1L, 10 });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosFidelidad_ActorId",
                table: "MovimientosFidelidad",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosFidelidad_ReservaId",
                table: "MovimientosFidelidad",
                column: "ReservaId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosFidelidad_UsuarioId_Secuencia",
                table: "MovimientosFidelidad",
                columns: new[] { "UsuarioId", "Secuencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesFidelidad_ActorId",
                table: "OperacionesFidelidad",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesFidelidad_UsuarioId_FechaUtc",
                table: "OperacionesFidelidad",
                columns: new[] { "UsuarioId", "FechaUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_RecompensasFidelidad_UsuarioId_GeneradaEnUtc",
                table: "RecompensasFidelidad",
                columns: new[] { "UsuarioId", "GeneradaEnUtc" });
            migrationBuilder.Sql("""
                ALTER TABLE "ConfiguracionFidelidad" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "TarjetasFidelidad" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "MovimientosFidelidad" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "RecompensasFidelidad" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "OperacionesFidelidad" ENABLE ROW LEVEL SECURITY;
                REVOKE ALL ON TABLE "ConfiguracionFidelidad","TarjetasFidelidad","MovimientosFidelidad","RecompensasFidelidad","OperacionesFidelidad" FROM anon,authenticated;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionFidelidad");

            migrationBuilder.DropTable(
                name: "MovimientosFidelidad");

            migrationBuilder.DropTable(
                name: "OperacionesFidelidad");

            migrationBuilder.DropTable(
                name: "RecompensasFidelidad");

            migrationBuilder.DropTable(
                name: "TarjetasFidelidad");
        }
    }
}
