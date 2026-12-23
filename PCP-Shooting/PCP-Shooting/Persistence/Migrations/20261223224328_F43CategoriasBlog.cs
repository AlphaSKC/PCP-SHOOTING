using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class F43CategoriasBlog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CategoriaId",
                table: "ArticulosBlog",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "CategoriasBlog",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriasBlog", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "CategoriasBlog",
                columns: new[] { "Id", "Activa", "Nombre", "Orden", "Slug", "Version" },
                values: new object[,]
                {
                    { new Guid("fa430000-0000-0000-0000-000000000000"), true, "Guías", 0, "guias", new Guid("fa430000-0000-0000-0000-000000000000") },
                    { new Guid("fa430000-0000-0000-0000-000000000001"), true, "Técnica", 1, "tecnica", new Guid("fa430000-0000-0000-0000-000000000001") },
                    { new Guid("fa430000-0000-0000-0000-000000000002"), true, "Eventos", 2, "eventos", new Guid("fa430000-0000-0000-0000-000000000002") },
                    { new Guid("fa430000-0000-0000-0000-000000000003"), true, "Club", 3, "club", new Guid("fa430000-0000-0000-0000-000000000003") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ArticulosBlog_CategoriaId",
                table: "ArticulosBlog",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_CategoriasBlog_Slug",
                table: "CategoriasBlog",
                column: "Slug",
                unique: true);

            migrationBuilder.Sql("""
                UPDATE "ArticulosBlog" a SET "CategoriaId" = c."Id"
                FROM "CategoriasBlog" c WHERE c."Orden" = a."Categoria";
                ALTER TABLE "ArticulosBlog" ALTER COLUMN "CategoriaId" DROP DEFAULT;
                ALTER TABLE "CategoriasBlog" ENABLE ROW LEVEL SECURITY;
                REVOKE ALL ON TABLE "CategoriasBlog" FROM anon, authenticated;
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_ArticulosBlog_CategoriasBlog_CategoriaId",
                table: "ArticulosBlog",
                column: "CategoriaId",
                principalTable: "CategoriasBlog",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT FROM "CategoriasBlog" WHERE "Version" <> "Id") THEN
                        RAISE EXCEPTION 'Respalda y restaura las categorías originales antes de revertir F43';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_ArticulosBlog_CategoriasBlog_CategoriaId",
                table: "ArticulosBlog");

            migrationBuilder.DropTable(
                name: "CategoriasBlog");

            migrationBuilder.DropIndex(
                name: "IX_ArticulosBlog_CategoriaId",
                table: "ArticulosBlog");

            migrationBuilder.DropColumn(
                name: "CategoriaId",
                table: "ArticulosBlog");
        }
    }
}
