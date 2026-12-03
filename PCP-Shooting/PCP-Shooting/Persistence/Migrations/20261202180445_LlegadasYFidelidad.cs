using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LlegadasYFidelidad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MovimientosFidelidad_ReservaId",
                table: "MovimientosFidelidad");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Fidelidad_Movimiento",
                table: "MovimientosFidelidad");

            migrationBuilder.AddColumn<DateOnly>(
                name: "UltimoDiaSello",
                table: "TarjetasFidelidad",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AsistenciaRegistradaEnUtc",
                table: "ReservasWeb",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AsistenciaRegistradaPorId",
                table: "ReservasWeb",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EstadoAsistencia",
                table: "ReservasWeb",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "LlegadaConQr",
                table: "ReservasWeb",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "VersionAsistencia",
                table: "ReservasWeb",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<DateTime>(
                name: "EntregadaEnUtc",
                table: "RecompensasFidelidad",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "EntregadaPorId",
                table: "RecompensasFidelidad",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HabilitadaEnReservaId",
                table: "RecompensasFidelidad",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ConsumoReservaId",
                table: "MovimientosInventario",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OperacionesAsistencia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservaId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Resultado = table.Column<JsonElement>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperacionesAsistencia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperacionesAsistencia_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionesAsistencia_ReservasWeb_ReservaId",
                        column: x => x.ReservaId,
                        principalTable: "ReservasWeb",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("ALTER TABLE \"OperacionesAsistencia\" ENABLE ROW LEVEL SECURITY; REVOKE ALL ON TABLE \"OperacionesAsistencia\" FROM anon, authenticated;");

            migrationBuilder.CreateIndex(
                name: "IX_ReservasWeb_AsistenciaRegistradaPorId",
                table: "ReservasWeb",
                column: "AsistenciaRegistradaPorId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reserva_Asistencia",
                table: "ReservasWeb",
                sql: "(\"EstadoAsistencia\"=0 AND \"AsistenciaRegistradaEnUtc\" IS NULL AND \"AsistenciaRegistradaPorId\" IS NULL AND NOT \"LlegadaConQr\") OR (\"EstadoAsistencia\" IN (1,2) AND \"AsistenciaRegistradaEnUtc\" IS NOT NULL AND \"AsistenciaRegistradaPorId\" IS NOT NULL AND \"PagoConfirmadoEnUtc\" IS NOT NULL AND (\"EstadoAsistencia\"=1 OR NOT \"LlegadaConQr\"))");

            migrationBuilder.CreateIndex(
                name: "IX_RecompensasFidelidad_EntregadaPorId",
                table: "RecompensasFidelidad",
                column: "EntregadaPorId");

            migrationBuilder.CreateIndex(
                name: "IX_RecompensasFidelidad_HabilitadaEnReservaId",
                table: "RecompensasFidelidad",
                column: "HabilitadaEnReservaId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Fidelidad_Entrega",
                table: "RecompensasFidelidad",
                sql: "(\"EntregadaEnUtc\" IS NULL AND \"EntregadaPorId\" IS NULL) OR (\"EntregadaEnUtc\" IS NOT NULL AND \"EntregadaPorId\" IS NOT NULL AND \"HabilitadaEnReservaId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_ConsumoReservaId",
                table: "MovimientosInventario",
                column: "ConsumoReservaId",
                unique: true,
                filter: "\"ConsumoReservaId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Movimiento_ConsumoReserva",
                table: "MovimientosInventario",
                sql: "\"ConsumoReservaId\" IS NULL OR (\"Talla\" IS NULL AND \"OpcionId\" IS NULL AND \"DetallePedidoId\" IS NULL AND \"DetalleOrdenAlimentosId\" IS NULL AND \"Tipo\"=1)");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosFidelidad_ReservaId",
                table: "MovimientosFidelidad",
                column: "ReservaId",
                unique: true,
                filter: "\"Tipo\"=0 AND \"ReservaId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Fidelidad_Movimiento",
                table: "MovimientosFidelidad",
                sql: "\"Tipo\" IN (0,1,2,3) AND \"Cambio\" BETWEEN -30 AND 30 AND (\"Cambio\"<>0 OR \"Tipo\"=1) AND \"Secuencia\">0 AND (\"Tipo\"<>0 OR (\"Cambio\"=1 AND \"ReservaId\" IS NOT NULL))");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesAsistencia_ActorId",
                table: "OperacionesAsistencia",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesAsistencia_ReservaId",
                table: "OperacionesAsistencia",
                column: "ReservaId");

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventario_ConsumosReserva_ConsumoReservaId",
                table: "MovimientosInventario",
                column: "ConsumoReservaId",
                principalTable: "ConsumosReserva",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecompensasFidelidad_PerfilesUsuario_EntregadaPorId",
                table: "RecompensasFidelidad",
                column: "EntregadaPorId",
                principalTable: "PerfilesUsuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecompensasFidelidad_ReservasWeb_HabilitadaEnReservaId",
                table: "RecompensasFidelidad",
                column: "HabilitadaEnReservaId",
                principalTable: "ReservasWeb",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReservasWeb_PerfilesUsuario_AsistenciaRegistradaPorId",
                table: "ReservasWeb",
                column: "AsistenciaRegistradaPorId",
                principalTable: "PerfilesUsuario",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventario_ConsumosReserva_ConsumoReservaId",
                table: "MovimientosInventario");

            migrationBuilder.DropForeignKey(
                name: "FK_RecompensasFidelidad_PerfilesUsuario_EntregadaPorId",
                table: "RecompensasFidelidad");

            migrationBuilder.DropForeignKey(
                name: "FK_RecompensasFidelidad_ReservasWeb_HabilitadaEnReservaId",
                table: "RecompensasFidelidad");

            migrationBuilder.DropForeignKey(
                name: "FK_ReservasWeb_PerfilesUsuario_AsistenciaRegistradaPorId",
                table: "ReservasWeb");

            migrationBuilder.DropTable(
                name: "OperacionesAsistencia");

            migrationBuilder.DropIndex(
                name: "IX_ReservasWeb_AsistenciaRegistradaPorId",
                table: "ReservasWeb");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Reserva_Asistencia",
                table: "ReservasWeb");

            migrationBuilder.DropIndex(
                name: "IX_RecompensasFidelidad_EntregadaPorId",
                table: "RecompensasFidelidad");

            migrationBuilder.DropIndex(
                name: "IX_RecompensasFidelidad_HabilitadaEnReservaId",
                table: "RecompensasFidelidad");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Fidelidad_Entrega",
                table: "RecompensasFidelidad");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_ConsumoReservaId",
                table: "MovimientosInventario");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Movimiento_ConsumoReserva",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosFidelidad_ReservaId",
                table: "MovimientosFidelidad");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Fidelidad_Movimiento",
                table: "MovimientosFidelidad");

            migrationBuilder.DropColumn(
                name: "UltimoDiaSello",
                table: "TarjetasFidelidad");

            migrationBuilder.DropColumn(
                name: "AsistenciaRegistradaEnUtc",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "AsistenciaRegistradaPorId",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "EstadoAsistencia",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "LlegadaConQr",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "VersionAsistencia",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "EntregadaEnUtc",
                table: "RecompensasFidelidad");

            migrationBuilder.DropColumn(
                name: "EntregadaPorId",
                table: "RecompensasFidelidad");

            migrationBuilder.DropColumn(
                name: "HabilitadaEnReservaId",
                table: "RecompensasFidelidad");

            migrationBuilder.DropColumn(
                name: "ConsumoReservaId",
                table: "MovimientosInventario");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosFidelidad_ReservaId",
                table: "MovimientosFidelidad",
                column: "ReservaId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Fidelidad_Movimiento",
                table: "MovimientosFidelidad",
                sql: "\"Tipo\" IN (2,3) AND \"Cambio\" BETWEEN -30 AND 30 AND \"Cambio\"<>0 AND \"Secuencia\">0");
        }
    }
}
