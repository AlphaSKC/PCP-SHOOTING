using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FaltantesOrdenAlimentos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.AddColumn<DateTime>(
                name: "CerradaPorFaltanteEnUtc",
                table: "OrdenesAlimentos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoCierreFaltante",
                table: "OrdenesAlimentos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CantidadSinExistencia",
                table: "DetallesOrdenAlimentos",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_DetallesOrdenAlimentos_OrdenId_Id",
                table: "DetallesOrdenAlimentos",
                columns: new[] { "OrdenId", "Id" });

            migrationBuilder.CreateTable(
                name: "FaltantesOrdenAlimentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrdenId = table.Column<Guid>(type: "uuid", nullable: false),
                    DetalleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cantidad = table.Column<int>(type: "integer", nullable: false),
                    ReportadoPorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReportadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ResueltoPorId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResueltoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MotivoResolucion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CerradoConOrden = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FaltantesOrdenAlimentos", x => x.Id);
                    table.CheckConstraint("CK_FaltanteAlimentos_Datos", "\"Cantidad\" BETWEEN 1 AND 100 AND length(trim(\"Motivo\"))>0");
                    table.CheckConstraint("CK_FaltanteAlimentos_Resolucion", "(\"ResueltoEnUtc\" IS NULL AND \"ResueltoPorId\" IS NULL AND \"MotivoResolucion\" IS NULL AND NOT \"CerradoConOrden\") OR (\"ResueltoEnUtc\" IS NOT NULL AND \"ResueltoPorId\" IS NOT NULL AND \"MotivoResolucion\" IS NOT NULL AND length(trim(\"MotivoResolucion\"))>0)");
                    table.ForeignKey(
                        name: "FK_FaltantesOrdenAlimentos_DetallesOrdenAlimentos_OrdenId_Deta~",
                        columns: x => new { x.OrdenId, x.DetalleId },
                        principalTable: "DetallesOrdenAlimentos",
                        principalColumns: new[] { "OrdenId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FaltantesOrdenAlimentos_OrdenesAlimentos_OrdenId",
                        column: x => x.OrdenId,
                        principalTable: "OrdenesAlimentos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FaltantesOrdenAlimentos_PerfilesUsuario_ReportadoPorId",
                        column: x => x.ReportadoPorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FaltantesOrdenAlimentos_PerfilesUsuario_ResueltoPorId",
                        column: x => x.ResueltoPorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenAlimentos_CierreFaltante",
                table: "OrdenesAlimentos",
                sql: "(\"Estado\"=5 AND \"CerradaPorFaltanteEnUtc\" IS NOT NULL AND \"MotivoCierreFaltante\" IS NOT NULL AND length(trim(\"MotivoCierreFaltante\"))>0 AND \"PagoConfirmadoEnUtc\" IS NULL) OR (\"Estado\"<>5 AND \"CerradaPorFaltanteEnUtc\" IS NULL AND \"MotivoCierreFaltante\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenAlimentos_Estado",
                table: "OrdenesAlimentos",
                sql: "\"Estado\" IN (0,1,2,3,4,5)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenAlimentos_NoRecogido",
                table: "OrdenesAlimentos",
                sql: "(\"Estado\"=4 AND \"NoRecogidoEnUtc\" IS NOT NULL AND \"MotivoNoRecogido\" IS NOT NULL AND length(trim(\"MotivoNoRecogido\"))>0) OR (\"Estado\"<>4 AND \"NoRecogidoEnUtc\" IS NULL AND \"MotivoNoRecogido\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenAlimentos_Resolutor",
                table: "OrdenesAlimentos",
                sql: "(\"Estado\" IN (4,5)) = (\"ResueltoPorId\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OperacionAlimentos_Tipo",
                table: "OperacionesOrdenAlimentos",
                sql: "\"Tipo\" IN ('EnPreparacion','Listo','Cobro','Entrega','NoRecogido','ReportarFaltante','ResolverFaltante','CierrePorFaltante')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DetalleAlimentos_Resolucion",
                table: "DetallesOrdenAlimentos",
                sql: "\"CantidadMerma\">=0 AND \"CantidadReintegrada\">=0 AND \"CantidadSinExistencia\">=0 AND (\"CantidadMerma\"::bigint+\"CantidadReintegrada\"+\"CantidadSinExistencia\" IN (0,\"Cantidad\")) AND (\"CantidadMerma\"::bigint+\"CantidadReintegrada\"+\"CantidadSinExistencia\"=0 OR \"CantidadApartada\"=0)");

            migrationBuilder.CreateIndex(
                name: "IX_FaltantesOrdenAlimentos_DetalleId",
                table: "FaltantesOrdenAlimentos",
                column: "DetalleId",
                unique: true,
                filter: "\"ResueltoEnUtc\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FaltantesOrdenAlimentos_OrdenId_DetalleId",
                table: "FaltantesOrdenAlimentos",
                columns: new[] { "OrdenId", "DetalleId" });

            migrationBuilder.CreateIndex(
                name: "IX_FaltantesOrdenAlimentos_ReportadoPorId",
                table: "FaltantesOrdenAlimentos",
                column: "ReportadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_FaltantesOrdenAlimentos_ResueltoPorId",
                table: "FaltantesOrdenAlimentos",
                column: "ResueltoPorId");

            migrationBuilder.Sql("""
                ALTER TABLE "FaltantesOrdenAlimentos" ENABLE ROW LEVEL SECURITY;
                DO $$ DECLARE rol text; BEGIN
                  FOREACH rol IN ARRAY ARRAY['anon','authenticated'] LOOP
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = rol) THEN
                      EXECUTE format('REVOKE ALL ON TABLE "FaltantesOrdenAlimentos" FROM %I', rol);
                    END IF;
                  END LOOP;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FaltantesOrdenAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenAlimentos_CierreFaltante",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenAlimentos_Estado",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenAlimentos_NoRecogido",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenAlimentos_Resolutor",
                table: "OrdenesAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OperacionAlimentos_Tipo",
                table: "OperacionesOrdenAlimentos");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_DetallesOrdenAlimentos_OrdenId_Id",
                table: "DetallesOrdenAlimentos");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DetalleAlimentos_Resolucion",
                table: "DetallesOrdenAlimentos");

            migrationBuilder.DropColumn(
                name: "CerradaPorFaltanteEnUtc",
                table: "OrdenesAlimentos");

            migrationBuilder.DropColumn(
                name: "MotivoCierreFaltante",
                table: "OrdenesAlimentos");

            migrationBuilder.DropColumn(
                name: "CantidadSinExistencia",
                table: "DetallesOrdenAlimentos");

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
        }
    }
}
