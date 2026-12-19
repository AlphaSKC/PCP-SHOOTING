using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ImagenEventosYConfiguracionPremios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PremioPaquete_Sellos",
                table: "PremiosPaquetes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CargaContenido_Destino",
                table: "CargasImagenContenido");

            migrationBuilder.AddColumn<Guid>(
                name: "EventoId",
                table: "CargasImagenContenido",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConfiguracionPremiosPaquetes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SellosRequeridos = table.Column<int>(type: "integer", nullable: false),
                    PaquetePremioId = table.Column<Guid>(type: "uuid", nullable: true),
                    PremiosHabilitados = table.Column<bool>(type: "boolean", nullable: false),
                    CanjesHabilitados = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionPremiosPaquetes", x => x.Id);
                    table.CheckConstraint("CK_ConfiguracionPremios_Sellos", "\"SellosRequeridos\" > 0");
                    table.CheckConstraint("CK_ConfiguracionPremios_Unica", "\"Id\" = 'bc3016a4-3d3b-46fd-9a6c-350000000001'::uuid");
                    table.ForeignKey(
                        name: "FK_ConfiguracionPremiosPaquetes_Paquetes_PaquetePremioId",
                        column: x => x.PaquetePremioId,
                        principalTable: "Paquetes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_PremioPaquete_Sellos",
                table: "PremiosPaquetes",
                sql: "\"SellosRequeridos\" > 0");

            migrationBuilder.CreateIndex(
                name: "IX_CargasImagenContenido_EventoId",
                table: "CargasImagenContenido",
                column: "EventoId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CargaContenido_Destino",
                table: "CargasImagenContenido",
                sql: "num_nonnulls(\"MarcaId\",\"ArticuloBlogId\",\"CategoriaTiendaId\",\"EventoId\") = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionPremiosPaquetes_PaquetePremioId",
                table: "ConfiguracionPremiosPaquetes",
                column: "PaquetePremioId");

            migrationBuilder.AddForeignKey(
                name: "FK_CargasImagenContenido_Eventos_EventoId",
                table: "CargasImagenContenido",
                column: "EventoId",
                principalTable: "Eventos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                ALTER TABLE "ConfiguracionPremiosPaquetes" ENABLE ROW LEVEL SECURITY;
                REVOKE ALL ON TABLE "ConfiguracionPremiosPaquetes" FROM anon, authenticated;

                INSERT INTO storage.buckets(id,name,public,file_size_limit,allowed_mime_types)
                VALUES ('pcp-eventos','pcp-eventos',true,5242880,ARRAY['image/jpeg','image/png','image/webp']::text[])
                ON CONFLICT(id) DO NOTHING;

                CREATE FUNCTION public.pcp_puede_subir_imagen_evento(nombre text)
                RETURNS boolean LANGUAGE sql STABLE SECURITY DEFINER SET search_path = ''
                AS $func$
                    SELECT EXISTS (
                        SELECT 1 FROM public."CargasImagenContenido" c
                        JOIN public."PerfilesUsuario" u ON u."Id"=auth.uid()
                        JOIN public."Eventos" e ON e."Id"=c."EventoId"
                        WHERE c."Ruta"=nombre AND NOT c."Disponible" AND c."CreadorId"=auth.uid()
                            AND u."Activo" AND u."Rol"=1 AND e."Version"=c."VersionDestino"
                    );
                $func$;
                REVOKE ALL ON FUNCTION public.pcp_puede_subir_imagen_evento(text) FROM PUBLIC;
                GRANT EXECUTE ON FUNCTION public.pcp_puede_subir_imagen_evento(text) TO authenticated;
                CREATE POLICY pcp_eventos_insertar_imagen ON storage.objects FOR INSERT TO authenticated
                    WITH CHECK (bucket_id='pcp-eventos' AND public.pcp_puede_subir_imagen_evento(name));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP POLICY IF EXISTS pcp_eventos_insertar_imagen ON storage.objects;
                DROP FUNCTION IF EXISTS public.pcp_puede_subir_imagen_evento(text);
                DELETE FROM "CargasImagenContenido" WHERE "EventoId" IS NOT NULL;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_CargasImagenContenido_Eventos_EventoId",
                table: "CargasImagenContenido");

            migrationBuilder.DropTable(
                name: "ConfiguracionPremiosPaquetes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PremioPaquete_Sellos",
                table: "PremiosPaquetes");

            migrationBuilder.DropIndex(
                name: "IX_CargasImagenContenido_EventoId",
                table: "CargasImagenContenido");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CargaContenido_Destino",
                table: "CargasImagenContenido");

            migrationBuilder.DropColumn(
                name: "EventoId",
                table: "CargasImagenContenido");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PremioPaquete_Sellos",
                table: "PremiosPaquetes",
                sql: "\"SellosRequeridos\" = 10");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CargaContenido_Destino",
                table: "CargasImagenContenido",
                sql: "num_nonnulls(\"MarcaId\",\"ArticuloBlogId\",\"CategoriaTiendaId\") = 1");
        }
    }
}
