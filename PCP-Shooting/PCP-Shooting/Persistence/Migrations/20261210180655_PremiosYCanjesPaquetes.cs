using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PremiosYCanjesPaquetes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ReservaWeb_Precios",
                table: "ReservasWeb");

            migrationBuilder.AddColumn<bool>(
                name: "EsCanjePremio",
                table: "ReservasWeb",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "PremiosPaquetes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientePersonaId = table.Column<Guid>(type: "uuid", nullable: false),
                    PaqueteId = table.Column<Guid>(type: "uuid", nullable: false),
                    CodigoPaquete = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    NombrePaquete = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SellosRequeridos = table.Column<int>(type: "integer", nullable: false),
                    EsPrueba = table.Column<bool>(type: "boolean", nullable: false),
                    GeneradoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PremiosPaquetes", x => x.Id);
                    table.CheckConstraint("CK_PremioPaquete_Sellos", "\"SellosRequeridos\" = 10");
                    table.ForeignKey(
                        name: "FK_PremiosPaquetes_ClientesPersonas_ClientePersonaId",
                        column: x => x.ClientePersonaId,
                        principalTable: "ClientesPersonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PremiosPaquetes_Paquetes_PaqueteId",
                        column: x => x.PaqueteId,
                        principalTable: "Paquetes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CanjesPremiosPaquetes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PremioId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservaId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Resultado = table.Column<JsonElement>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CanjesPremiosPaquetes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CanjesPremiosPaquetes_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CanjesPremiosPaquetes_PremiosPaquetes_PremioId",
                        column: x => x.PremioId,
                        principalTable: "PremiosPaquetes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CanjesPremiosPaquetes_ReservasWeb_ReservaId",
                        column: x => x.ReservaId,
                        principalTable: "ReservasWeb",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ConsumosSellosPremios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PremioId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cantidad = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumosSellosPremios", x => x.Id);
                    table.CheckConstraint("CK_ConsumoSellosPremio_Cantidad", "\"Cantidad\" BETWEEN 1 AND 10");
                    table.ForeignKey(
                        name: "FK_ConsumosSellosPremios_LotesSellosPaquetes_LoteId",
                        column: x => x.LoteId,
                        principalTable: "LotesSellosPaquetes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConsumosSellosPremios_PremiosPaquetes_PremioId",
                        column: x => x.PremioId,
                        principalTable: "PremiosPaquetes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReservaWeb_Precios",
                table: "ReservasWeb",
                sql: "\"PrecioPorPersona\" > 0 AND ((NOT \"EsCanjePremio\" AND \"Total\" > 0) OR (\"EsCanjePremio\" AND \"Total\" = 0 AND \"PagoConfirmadoEnUtc\" IS NOT NULL)) AND (\"PrecioSocioInformativo\" IS NULL OR \"PrecioSocioInformativo\" > 0)");

            migrationBuilder.CreateIndex(
                name: "IX_CanjesPremiosPaquetes_ActorId",
                table: "CanjesPremiosPaquetes",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_CanjesPremiosPaquetes_PremioId",
                table: "CanjesPremiosPaquetes",
                column: "PremioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CanjesPremiosPaquetes_ReservaId",
                table: "CanjesPremiosPaquetes",
                column: "ReservaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConsumosSellosPremios_LoteId",
                table: "ConsumosSellosPremios",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_ConsumosSellosPremios_PremioId_LoteId",
                table: "ConsumosSellosPremios",
                columns: new[] { "PremioId", "LoteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PremiosPaquetes_ClientePersonaId_GeneradoEnUtc",
                table: "PremiosPaquetes",
                columns: new[] { "ClientePersonaId", "GeneradoEnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_PremiosPaquetes_PaqueteId",
                table: "PremiosPaquetes",
                column: "PaqueteId");
            migrationBuilder.Sql(Protecciones);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN IF EXISTS(SELECT 1 FROM "PremiosPaquetes") OR EXISTS(SELECT 1 FROM "ReservasWeb" WHERE "EsCanjePremio")
                  THEN RAISE EXCEPTION 'No se pueden retirar premios o reservas gratuitas con historial'; END IF; END $$;
                DROP TRIGGER pcp_reserva_canje_valida ON "ReservasWeb";
                DROP TRIGGER pcp_canje_valido ON "CanjesPremiosPaquetes";
                DROP TRIGGER pcp_reserva_canje_fija ON "ReservasWeb";
                DROP TRIGGER pcp_participante_canje_fijo ON "ParticipantesReserva";
                DROP TRIGGER pcp_consumible_canje_fijo ON "ConsumosReserva";
                DROP TRIGGER pcp_consumo_premio_fijo ON "ConsumosSellosPremios";
                DROP TRIGGER pcp_canje_premio_fijo ON "CanjesPremiosPaquetes";
                DROP TRIGGER pcp_premio_fijo ON "PremiosPaquetes";
                DROP TRIGGER pcp_lote_consumido_valido ON "LotesSellosPaquetes";
                DROP TRIGGER pcp_consumo_lote_valido ON "ConsumosSellosPremios";
                DROP TRIGGER pcp_premio_completo ON "PremiosPaquetes";
                DROP FUNCTION pcp_comprobar_canje_premio(), pcp_historial_premio_fijo(), pcp_comprobar_consumos_premio();
                """);
            migrationBuilder.DropTable(
                name: "CanjesPremiosPaquetes");

            migrationBuilder.DropTable(
                name: "ConsumosSellosPremios");

            migrationBuilder.DropTable(
                name: "PremiosPaquetes");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ReservaWeb_Precios",
                table: "ReservasWeb");

            migrationBuilder.DropColumn(
                name: "EsCanjePremio",
                table: "ReservasWeb");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReservaWeb_Precios",
                table: "ReservasWeb",
                sql: "\"PrecioPorPersona\" > 0 AND \"Total\" > 0 AND (\"PrecioSocioInformativo\" IS NULL OR \"PrecioSocioInformativo\" > 0)");
        }

        internal const string Protecciones = """
            ALTER TABLE "PremiosPaquetes" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE "ConsumosSellosPremios" ENABLE ROW LEVEL SECURITY;
            ALTER TABLE "CanjesPremiosPaquetes" ENABLE ROW LEVEL SECURITY;
            DO $$ DECLARE rol text; BEGIN FOREACH rol IN ARRAY ARRAY['anon','authenticated'] LOOP
              IF EXISTS(SELECT 1 FROM pg_roles WHERE rolname=rol) THEN
                EXECUTE format('REVOKE ALL ON TABLE "PremiosPaquetes", "ConsumosSellosPremios", "CanjesPremiosPaquetes" FROM %I',rol);
              END IF;
            END LOOP; END $$;
            CREATE FUNCTION pcp_historial_premio_fijo() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
              IF TG_TABLE_NAME IN ('ParticipantesReserva','ConsumosReserva') THEN
                IF EXISTS(SELECT 1 FROM "CanjesPremiosPaquetes" c WHERE c."ReservaId"=(CASE WHEN TG_OP='DELETE' THEN OLD."ReservaId" ELSE NEW."ReservaId" END))
                  OR (TG_OP='UPDATE' AND EXISTS(SELECT 1 FROM "CanjesPremiosPaquetes" c WHERE c."ReservaId"=OLD."ReservaId"))
                THEN RAISE EXCEPTION 'El beneficiario y consumibles del canje son inmutables'; END IF;
                IF TG_OP='DELETE' THEN RETURN OLD; ELSE RETURN NEW; END IF;
              END IF;
              IF TG_OP='DELETE' THEN RAISE EXCEPTION 'No se elimina historial de premios'; END IF;
              IF TG_TABLE_NAME='ReservasWeb' THEN
                IF OLD."EsCanjePremio" IS DISTINCT FROM NEW."EsCanjePremio" OR (OLD."EsCanjePremio" AND
                  (to_jsonb(OLD) - ARRAY['EstadoAsistencia','AsistenciaRegistradaEnUtc','AsistenciaRegistradaPorId','LlegadaConQr','VersionAsistencia'])
                  IS DISTINCT FROM (to_jsonb(NEW) - ARRAY['EstadoAsistencia','AsistenciaRegistradaEnUtc','AsistenciaRegistradaPorId','LlegadaConQr','VersionAsistencia']))
                THEN RAISE EXCEPTION 'La reserva del premio es inmutable'; END IF;
              ELSIF TG_TABLE_NAME='PremiosPaquetes' THEN
                IF (to_jsonb(NEW)-'Version') IS DISTINCT FROM (to_jsonb(OLD)-'Version') THEN RAISE EXCEPTION 'El premio es inmutable'; END IF;
              ELSE RAISE EXCEPTION 'El consumo y recibo de premio son inmutables'; END IF;
              RETURN NEW;
            END $$;
            CREATE TRIGGER pcp_reserva_canje_fija BEFORE UPDATE ON "ReservasWeb" FOR EACH ROW EXECUTE FUNCTION pcp_historial_premio_fijo();
            CREATE TRIGGER pcp_participante_canje_fijo BEFORE INSERT OR UPDATE OR DELETE ON "ParticipantesReserva" FOR EACH ROW EXECUTE FUNCTION pcp_historial_premio_fijo();
            CREATE TRIGGER pcp_consumible_canje_fijo BEFORE INSERT OR UPDATE OR DELETE ON "ConsumosReserva" FOR EACH ROW EXECUTE FUNCTION pcp_historial_premio_fijo();
            CREATE TRIGGER pcp_premio_fijo BEFORE UPDATE OR DELETE ON "PremiosPaquetes" FOR EACH ROW EXECUTE FUNCTION pcp_historial_premio_fijo();
            CREATE TRIGGER pcp_consumo_premio_fijo BEFORE UPDATE OR DELETE ON "ConsumosSellosPremios" FOR EACH ROW EXECUTE FUNCTION pcp_historial_premio_fijo();
            CREATE TRIGGER pcp_canje_premio_fijo BEFORE UPDATE OR DELETE ON "CanjesPremiosPaquetes" FOR EACH ROW EXECUTE FUNCTION pcp_historial_premio_fijo();
            CREATE FUNCTION pcp_comprobar_consumos_premio() RETURNS trigger LANGUAGE plpgsql AS $$
            DECLARE lote uuid; premio uuid; BEGIN
              IF TG_TABLE_NAME='LotesSellosPaquetes' THEN lote:=NEW."Id";
              ELSIF TG_TABLE_NAME='ConsumosSellosPremios' THEN lote:=NEW."LoteId"; premio:=NEW."PremioId";
              ELSE premio:=NEW."Id"; END IF;
              IF lote IS NOT NULL AND EXISTS(SELECT 1 FROM "LotesSellosPaquetes" l WHERE l."Id"=lote
                AND l."Consumidos"<>(SELECT coalesce(sum(c."Cantidad"),0) FROM "ConsumosSellosPremios" c WHERE c."LoteId"=lote))
              THEN RAISE EXCEPTION 'El consumo de sellos no coincide con sus premios'; END IF;
              IF premio IS NOT NULL AND (
                (SELECT coalesce(sum(c."Cantidad"),0) FROM "ConsumosSellosPremios" c WHERE c."PremioId"=premio)<>10 OR
                EXISTS(SELECT 1 FROM "ConsumosSellosPremios" c JOIN "LotesSellosPaquetes" l ON l."Id"=c."LoteId"
                  JOIN "AcreditacionesSellosPaquetes" a ON a."Id"=l."AcreditacionId" JOIN "PremiosPaquetes" p ON p."Id"=c."PremioId"
                  WHERE p."Id"=premio AND (p."ClientePersonaId"<>l."ClientePersonaId" OR p."EsPrueba"<>a."EsPrueba"
                    OR l."ObtenidoEnUtc">p."GeneradoEnUtc" OR l."VenceEnUtc"<=p."GeneradoEnUtc")))
              THEN RAISE EXCEPTION 'El premio requiere diez sellos vigentes del mismo titular y entorno'; END IF;
              RETURN NULL;
            END $$;
            CREATE CONSTRAINT TRIGGER pcp_lote_consumido_valido AFTER UPDATE ON "LotesSellosPaquetes" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION pcp_comprobar_consumos_premio();
            CREATE CONSTRAINT TRIGGER pcp_consumo_lote_valido AFTER INSERT ON "ConsumosSellosPremios" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION pcp_comprobar_consumos_premio();
            CREATE CONSTRAINT TRIGGER pcp_premio_completo AFTER INSERT ON "PremiosPaquetes" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION pcp_comprobar_consumos_premio();
            CREATE FUNCTION pcp_comprobar_canje_premio() RETURNS trigger LANGUAGE plpgsql AS $$
            DECLARE reserva uuid; BEGIN
              IF TG_TABLE_NAME='ReservasWeb' THEN reserva:=NEW."Id"; ELSE reserva:=NEW."ReservaId"; END IF;
              IF EXISTS(SELECT 1 FROM "ReservasWeb" r WHERE r."Id"=reserva AND r."EsCanjePremio") AND NOT EXISTS(
                SELECT 1 FROM "CanjesPremiosPaquetes" c JOIN "PremiosPaquetes" p ON p."Id"=c."PremioId"
                  JOIN "ClientesPersonas" titular ON titular."Id"=p."ClientePersonaId" JOIN "ReservasWeb" r ON r."Id"=c."ReservaId"
                WHERE r."Id"=reserva AND r."EsCanjePremio" AND r."Total"=0 AND r."PagoConfirmadoEnUtc" IS NOT NULL
                  AND r."PaqueteId"=p."PaqueteId" AND r."UsuarioId"=coalesce(titular."UsuarioId",titular."TutorUsuarioId")
                  AND (SELECT count(*) FROM "ParticipantesReserva" pr WHERE pr."ReservaId"=reserva)=1
                  AND EXISTS(SELECT 1 FROM "ParticipantesReserva" pr WHERE pr."ReservaId"=reserva AND pr."ClientePersonaId"=p."ClientePersonaId" AND pr."CantidadPaquetes"=1)
                  AND NOT EXISTS(SELECT 1 FROM "PagosReserva" pago WHERE pago."ReservaId"=reserva))
              THEN RAISE EXCEPTION 'El canje requiere reserva gratuita personal sin cargo'; END IF;
              IF TG_TABLE_NAME='CanjesPremiosPaquetes' AND NOT EXISTS(SELECT 1 FROM "ReservasWeb" r WHERE r."Id"=reserva AND r."EsCanjePremio")
              THEN RAISE EXCEPTION 'La reserva no corresponde a un canje'; END IF;
              RETURN NULL;
            END $$;
            CREATE CONSTRAINT TRIGGER pcp_reserva_canje_valida AFTER INSERT OR UPDATE ON "ReservasWeb" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION pcp_comprobar_canje_premio();
            CREATE CONSTRAINT TRIGGER pcp_canje_valido AFTER INSERT ON "CanjesPremiosPaquetes" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION pcp_comprobar_canje_premio();
            """;
    }
}
