using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FechaAltaProductos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreadoEnUtc",
                table: "Productos",
                type: "timestamp with time zone",
                nullable: true);
            // No marcar todos los productos anteriores como nuevos el día de la migración.
            migrationBuilder.Sql("""
                UPDATE "Productos" p SET "CreadoEnUtc"=a.fecha FROM (
                  SELECT "EntidadId", min("FechaUtc") AS fecha FROM "EventosAuditoria"
                  WHERE "Entidad"='Producto' AND "Accion"='Added' GROUP BY "EntidadId"
                ) a WHERE p."Id"=a."EntidadId";
                -- Vaciar eventos diferidos del catálogo antes de otro DDL sobre Productos.
                SET CONSTRAINTS ALL IMMEDIATE;
                ALTER TABLE "Productos" ALTER COLUMN "CreadoEnUtc" SET DEFAULT CURRENT_TIMESTAMP;
                CREATE FUNCTION pcp_fecha_alta_producto_fija() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  IF TG_OP='INSERT' THEN NEW."CreadoEnUtc":=coalesce(NEW."CreadoEnUtc",CURRENT_TIMESTAMP);
                  ELSIF NEW."CreadoEnUtc" IS DISTINCT FROM OLD."CreadoEnUtc" THEN
                    RAISE EXCEPTION 'La fecha de alta del producto es inmutable' USING ERRCODE='23514';
                  END IF;
                  RETURN NEW;
                END $$;
                CREATE TRIGGER pcp_fecha_alta_producto BEFORE INSERT OR UPDATE OF "CreadoEnUtc" ON "Productos"
                  FOR EACH ROW EXECUTE FUNCTION pcp_fecha_alta_producto_fija();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER pcp_fecha_alta_producto ON \"Productos\"; DROP FUNCTION pcp_fecha_alta_producto_fija();");
            migrationBuilder.DropColumn(
                name: "CreadoEnUtc",
                table: "Productos");
        }
    }
}
