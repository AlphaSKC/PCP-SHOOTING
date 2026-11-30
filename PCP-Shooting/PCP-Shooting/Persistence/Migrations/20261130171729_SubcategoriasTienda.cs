using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SubcategoriasTienda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CategoriasTienda_Slug",
                table: "CategoriasTienda");

            migrationBuilder.AddColumn<Guid>(
                name: "CategoriaPadreId",
                table: "CategoriasTienda",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasTienda_CategoriaPadreId_Slug",
                table: "CategoriasTienda",
                columns: new[] { "CategoriaPadreId", "Slug" },
                unique: true,
                filter: "\"CategoriaPadreId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasTienda_Slug",
                table: "CategoriasTienda",
                column: "Slug",
                unique: true,
                filter: "\"CategoriaPadreId\" IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CategoriaTienda_Padre",
                table: "CategoriasTienda",
                sql: "\"CategoriaPadreId\" IS NULL OR \"CategoriaPadreId\"<>\"Id\"");

            migrationBuilder.AddForeignKey(
                name: "FK_CategoriasTienda_CategoriasTienda_CategoriaPadreId",
                table: "CategoriasTienda",
                column: "CategoriaPadreId",
                principalTable: "CategoriasTienda",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql(ProteccionJerarquia);
        }

        public const string ProteccionJerarquia = """
            CREATE TABLE "ControlJerarquiaTienda" (
                "Id" boolean PRIMARY KEY CHECK ("Id"),
                "Revision" bigint NOT NULL
            );
            INSERT INTO "ControlJerarquiaTienda"("Id","Revision") VALUES(true,0);
            ALTER TABLE "ControlJerarquiaTienda" ENABLE ROW LEVEL SECURITY;
            REVOKE ALL ON TABLE "ControlJerarquiaTienda" FROM anon, authenticated;
            CREATE FUNCTION pcp_validar_jerarquia_tienda() RETURNS trigger
            LANGUAGE plpgsql SET search_path FROM CURRENT AS $fn$
            DECLARE padre_de_padre uuid;
            BEGIN
                IF TG_TABLE_NAME='Productos' THEN
                    IF NEW."CategoriaTiendaId" IS NULL THEN RETURN NEW; END IF;
                END IF;
                -- La fila común produce conflicto de escritura también con snapshots REPEATABLE READ.
                UPDATE "ControlJerarquiaTienda" SET "Revision"="Revision"+1 WHERE "Id"=true;
                IF NOT FOUND THEN
                    RAISE EXCEPTION 'Control de jerarquia no disponible' USING ERRCODE='23514',CONSTRAINT='CK_CategoriaTienda_Jerarquia';
                END IF;
                IF TG_TABLE_NAME='Productos' THEN
                    IF EXISTS(SELECT 1 FROM "CategoriasTienda" c WHERE c."CategoriaPadreId"=NEW."CategoriaTiendaId") THEN
                        RAISE EXCEPTION 'Asigna el producto a una hoja' USING ERRCODE='23514',CONSTRAINT='CK_CategoriaTienda_Hoja';
                    END IF;
                ELSE
                    IF TG_OP='DELETE' THEN RETURN OLD; END IF;
                    IF NEW."CategoriaPadreId" IS NOT NULL THEN
                        SELECT "CategoriaPadreId" INTO padre_de_padre FROM "CategoriasTienda" WHERE "Id"=NEW."CategoriaPadreId";
                        IF NOT FOUND OR padre_de_padre IS NOT NULL OR NEW."CategoriaPadreId"=NEW."Id"
                            OR EXISTS(SELECT 1 FROM "CategoriasTienda" c WHERE c."CategoriaPadreId"=NEW."Id") THEN
                            RAISE EXCEPTION 'Solo un nivel de subcategorias' USING ERRCODE='23514',CONSTRAINT='CK_CategoriaTienda_Jerarquia';
                        END IF;
                        IF EXISTS(SELECT 1 FROM "Productos" p WHERE p."CategoriaTiendaId"=NEW."CategoriaPadreId") THEN
                            RAISE EXCEPTION 'El padre tiene productos directos' USING ERRCODE='23514',CONSTRAINT='CK_CategoriaTienda_Hoja';
                        END IF;
                    END IF;
                END IF;
                RETURN NEW;
            END $fn$;
            CREATE TRIGGER pcp_validar_jerarquia_tienda BEFORE INSERT OR UPDATE OF "CategoriaPadreId","Id" OR DELETE ON "CategoriasTienda"
                FOR EACH ROW EXECUTE FUNCTION pcp_validar_jerarquia_tienda();
            CREATE TRIGGER pcp_validar_jerarquia_tienda BEFORE INSERT OR UPDATE OF "CategoriaTiendaId" ON "Productos"
                FOR EACH ROW EXECUTE FUNCTION pcp_validar_jerarquia_tienda();
            REVOKE ALL ON FUNCTION pcp_validar_jerarquia_tienda() FROM PUBLIC;
            """;

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $fn$ BEGIN
                    IF EXISTS(SELECT 1 FROM "CategoriasTienda" WHERE "CategoriaPadreId" IS NOT NULL) THEN
                        RAISE EXCEPTION 'Mueve o elimina las subcategorias antes de revertir F28';
                    END IF;
                END $fn$;
                DROP TRIGGER pcp_validar_jerarquia_tienda ON "Productos";
                DROP TRIGGER pcp_validar_jerarquia_tienda ON "CategoriasTienda";
                DROP FUNCTION pcp_validar_jerarquia_tienda();
                DROP TABLE "ControlJerarquiaTienda";
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_CategoriasTienda_CategoriasTienda_CategoriaPadreId",
                table: "CategoriasTienda");

            migrationBuilder.DropIndex(
                name: "IX_CategoriasTienda_CategoriaPadreId_Slug",
                table: "CategoriasTienda");

            migrationBuilder.DropIndex(
                name: "IX_CategoriasTienda_Slug",
                table: "CategoriasTienda");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CategoriaTienda_Padre",
                table: "CategoriasTienda");

            migrationBuilder.DropColumn(
                name: "CategoriaPadreId",
                table: "CategoriasTienda");

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasTienda_Slug",
                table: "CategoriasTienda",
                column: "Slug",
                unique: true);
        }
    }
}
