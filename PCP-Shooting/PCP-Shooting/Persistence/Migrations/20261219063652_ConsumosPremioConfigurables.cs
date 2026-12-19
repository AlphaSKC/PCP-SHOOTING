using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ConsumosPremioConfigurables : Migration
    {
        // Los triggers diferidos existentes conservan su vínculo con la función.
        private static string ValidarConsumos(string umbral) => $"""
            CREATE OR REPLACE FUNCTION pcp_comprobar_consumos_premio() RETURNS trigger LANGUAGE plpgsql AS $$
            DECLARE lote uuid; premio uuid; BEGIN
              IF TG_TABLE_NAME='LotesSellosPaquetes' THEN lote:=NEW."Id";
              ELSIF TG_TABLE_NAME='ConsumosSellosPremios' THEN lote:=NEW."LoteId"; premio:=NEW."PremioId";
              ELSE premio:=NEW."Id"; END IF;
              IF lote IS NOT NULL AND EXISTS(SELECT 1 FROM "LotesSellosPaquetes" l WHERE l."Id"=lote
                AND l."Consumidos"<>(SELECT coalesce(sum(c."Cantidad"),0) FROM "ConsumosSellosPremios" c WHERE c."LoteId"=lote))
              THEN RAISE EXCEPTION 'El consumo de sellos no coincide con sus premios'; END IF;
              IF premio IS NOT NULL AND (
                (SELECT coalesce(sum(c."Cantidad"),0) FROM "ConsumosSellosPremios" c WHERE c."PremioId"=premio)<> {umbral} OR
                EXISTS(SELECT 1 FROM "ConsumosSellosPremios" c JOIN "LotesSellosPaquetes" l ON l."Id"=c."LoteId"
                  JOIN "AcreditacionesSellosPaquetes" a ON a."Id"=l."AcreditacionId" JOIN "PremiosPaquetes" p ON p."Id"=c."PremioId"
                  WHERE p."Id"=premio AND (p."ClientePersonaId"<>l."ClientePersonaId" OR p."EsPrueba"<>a."EsPrueba"
                    OR l."ObtenidoEnUtc">p."GeneradoEnUtc" OR l."VenceEnUtc"<=p."GeneradoEnUtc")))
              THEN RAISE EXCEPTION 'El premio requiere la cantidad configurada de sellos vigentes del mismo titular y entorno'; END IF;
              RETURN NULL;
            END $$;
            """;

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(ValidarConsumos("""
                (SELECT p."SellosRequeridos" FROM "PremiosPaquetes" p WHERE p."Id"=premio)
                """));
            migrationBuilder.DropCheckConstraint(
                name: "CK_ConsumoSellosPremio_Cantidad",
                table: "ConsumosSellosPremios");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ConsumoSellosPremio_Cantidad",
                table: "ConsumosSellosPremios",
                sql: "\"Cantidad\" > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM "PremiosPaquetes" WHERE "SellosRequeridos" <> 10) THEN
                        RAISE EXCEPTION 'No se puede restaurar el umbral fijo con premios de otras cantidades';
                    END IF;
                END $$;
                """);
            migrationBuilder.Sql(ValidarConsumos("10"));
            migrationBuilder.DropCheckConstraint(
                name: "CK_ConsumoSellosPremio_Cantidad",
                table: "ConsumosSellosPremios");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ConsumoSellosPremio_Cantidad",
                table: "ConsumosSellosPremios",
                sql: "\"Cantidad\" BETWEEN 1 AND 10");
        }
    }
}
