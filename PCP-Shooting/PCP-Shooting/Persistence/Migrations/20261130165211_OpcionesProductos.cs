using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OpcionesProductos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DetallesPedido_ProductoId",
                table: "DetallesPedido");

            migrationBuilder.AddColumn<string>(
                name: "NombreOpcion",
                table: "Productos",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VersionOpciones",
                table: "Productos",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<Guid>(
                name: "OpcionId",
                table: "MovimientosInventario",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreOpcion",
                table: "DetallesPedido",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OpcionId",
                table: "DetallesPedido",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OpcionSku",
                table: "DetallesPedido",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OpcionValor",
                table: "DetallesPedido",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OpcionesProducto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sku = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Valor = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Precio = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpcionesProducto", x => x.Id);
                    table.UniqueConstraint("AK_OpcionesProducto_ProductoId_Id", x => new { x.ProductoId, x.Id });
                    table.CheckConstraint("CK_Opcion_Orden", "\"Orden\" BETWEEN 0 AND 99");
                    table.CheckConstraint("CK_Opcion_Precio", "\"Precio\">0");
                    table.CheckConstraint("CK_Opcion_Textos", "length(trim(\"Sku\"))>0 AND length(trim(\"Valor\"))>0");
                    table.ForeignKey(
                        name: "FK_OpcionesProducto_Productos_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Productos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Producto_Opciones",
                table: "Productos",
                sql: "\"NombreOpcion\" IS NULL OR (NOT \"UsaTallas\" AND \"Categoria\" IN (0,2,3) AND length(trim(\"NombreOpcion\"))>0)");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_ProductoId_OpcionId_RegistradoEnUtc",
                table: "MovimientosInventario",
                columns: new[] { "ProductoId", "OpcionId", "RegistradoEnUtc" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Movimiento_Opcion",
                table: "MovimientosInventario",
                sql: "\"OpcionId\" IS NULL OR (\"Talla\" IS NULL AND \"DetalleOrdenAlimentosId\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_DetallesPedido_ProductoId_OpcionId",
                table: "DetallesPedido",
                columns: new[] { "ProductoId", "OpcionId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Detalle_Opcion",
                table: "DetallesPedido",
                sql: "\"OpcionId\" IS NULL OR (\"Talla\" IS NULL AND \"OpcionSku\" IS NOT NULL AND \"OpcionValor\" IS NOT NULL AND \"NombreOpcion\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_OpcionesProducto_ProductoId_Valor",
                table: "OpcionesProducto",
                columns: new[] { "ProductoId", "Valor" });

            migrationBuilder.CreateIndex(
                name: "IX_OpcionesProducto_Sku",
                table: "OpcionesProducto",
                column: "Sku",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_DetallesPedido_OpcionesProducto_ProductoId_OpcionId",
                table: "DetallesPedido",
                columns: new[] { "ProductoId", "OpcionId" },
                principalTable: "OpcionesProducto",
                principalColumns: new[] { "ProductoId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosInventario_OpcionesProducto_ProductoId_OpcionId",
                table: "MovimientosInventario",
                columns: new[] { "ProductoId", "OpcionId" },
                principalTable: "OpcionesProducto",
                principalColumns: new[] { "ProductoId", "Id" },
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                ALTER TABLE "OpcionesProducto" ENABLE ROW LEVEL SECURITY;
                REVOKE ALL ON TABLE "OpcionesProducto" FROM anon, authenticated;
                """);
            migrationBuilder.Sql(ProteccionSku);
        }

        public const string ProteccionSku = """
            CREATE TABLE "SkuCatalogo" (
                "Sku" text PRIMARY KEY,
                "Entidad" text NOT NULL CHECK ("Entidad" IN ('Producto','Opcion')),
                "EntidadId" uuid NOT NULL,
                UNIQUE ("Entidad","EntidadId")
            );
            INSERT INTO "SkuCatalogo" ("Sku","Entidad","EntidadId")
                SELECT "Sku",'Producto',"Id" FROM "Productos"
                UNION ALL SELECT "Sku",'Opcion',"Id" FROM "OpcionesProducto";
            ALTER TABLE "SkuCatalogo" ENABLE ROW LEVEL SECURITY;
            REVOKE ALL ON TABLE "SkuCatalogo" FROM anon, authenticated;
            CREATE FUNCTION pcp_validar_sku_opcion() RETURNS trigger
            LANGUAGE plpgsql SET search_path FROM CURRENT AS $fn$
            DECLARE entidad text;
            BEGIN
                entidad := CASE WHEN TG_TABLE_NAME='Productos' THEN 'Producto' ELSE 'Opcion' END;
                IF TG_OP IN ('UPDATE','DELETE') THEN
                    DELETE FROM "SkuCatalogo" WHERE "Entidad"=entidad AND "EntidadId"=OLD."Id";
                END IF;
                IF TG_OP='DELETE' THEN RETURN OLD; END IF;
                INSERT INTO "SkuCatalogo"("Sku","Entidad","EntidadId") VALUES(NEW."Sku",entidad,NEW."Id");
                RETURN NEW;
            END $fn$;
            CREATE TRIGGER pcp_validar_sku_opcion BEFORE INSERT OR UPDATE OF "Sku","Id" OR DELETE ON "Productos"
                FOR EACH ROW EXECUTE FUNCTION pcp_validar_sku_opcion();
            CREATE TRIGGER pcp_validar_sku_opcion BEFORE INSERT OR UPDATE OF "Sku","Id" OR DELETE ON "OpcionesProducto"
                FOR EACH ROW EXECUTE FUNCTION pcp_validar_sku_opcion();
            REVOKE ALL ON FUNCTION pcp_validar_sku_opcion() FROM PUBLIC;
            """;

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER pcp_validar_sku_opcion ON \"Productos\"; DROP TRIGGER pcp_validar_sku_opcion ON \"OpcionesProducto\"; DROP FUNCTION pcp_validar_sku_opcion(); DROP TABLE \"SkuCatalogo\";");
            migrationBuilder.DropForeignKey(
                name: "FK_DetallesPedido_OpcionesProducto_ProductoId_OpcionId",
                table: "DetallesPedido");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosInventario_OpcionesProducto_ProductoId_OpcionId",
                table: "MovimientosInventario");

            migrationBuilder.DropTable(
                name: "OpcionesProducto");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Producto_Opciones",
                table: "Productos");

            migrationBuilder.DropIndex(
                name: "IX_MovimientosInventario_ProductoId_OpcionId_RegistradoEnUtc",
                table: "MovimientosInventario");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Movimiento_Opcion",
                table: "MovimientosInventario");

            migrationBuilder.DropIndex(
                name: "IX_DetallesPedido_ProductoId_OpcionId",
                table: "DetallesPedido");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Detalle_Opcion",
                table: "DetallesPedido");

            migrationBuilder.DropColumn(
                name: "NombreOpcion",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "VersionOpciones",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "OpcionId",
                table: "MovimientosInventario");

            migrationBuilder.DropColumn(
                name: "NombreOpcion",
                table: "DetallesPedido");

            migrationBuilder.DropColumn(
                name: "OpcionId",
                table: "DetallesPedido");

            migrationBuilder.DropColumn(
                name: "OpcionSku",
                table: "DetallesPedido");

            migrationBuilder.DropColumn(
                name: "OpcionValor",
                table: "DetallesPedido");

            migrationBuilder.CreateIndex(
                name: "IX_DetallesPedido_ProductoId",
                table: "DetallesPedido",
                column: "ProductoId");
        }
    }
}
