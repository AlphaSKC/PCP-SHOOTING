using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WebhookPagosClip : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WebhookFallos",
                table: "IntentosPagoClip",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "WebhookPaymentId",
                table: "IntentosPagoClip",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WebhookPendiente",
                table: "IntentosPagoClip",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "WebhookProximaConsultaEnUtc",
                table: "IntentosPagoClip",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WebhookRecibidoEnUtc",
                table: "IntentosPagoClip",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WebhookTokenHash",
                table: "IntentosPagoClip",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WebhookVersion",
                table: "IntentosPagoClip",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntentosPagoClip_Entorno_WebhookProximaConsultaEnUtc_Id",
                table: "IntentosPagoClip",
                columns: new[] { "Entorno", "WebhookProximaConsultaEnUtc", "Id" },
                filter: "\"WebhookPendiente\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Clip_WebhookHash",
                table: "IntentosPagoClip",
                sql: "\"WebhookTokenHash\" IS NULL OR \"WebhookTokenHash\" ~ '^[A-F0-9]{64}$'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Clip_WebhookPendiente",
                table: "IntentosPagoClip",
                sql: "\"WebhookFallos\" BETWEEN 0 AND 30 AND (NOT \"WebhookPendiente\" OR (\"WebhookTokenHash\" IS NOT NULL AND \"WebhookPaymentId\" IS NOT NULL AND \"WebhookVersion\" IS NOT NULL AND \"WebhookProximaConsultaEnUtc\" IS NOT NULL AND \"WebhookRecibidoEnUtc\" IS NOT NULL))");
            migrationBuilder.Sql("""
                ALTER TABLE "IntentosPagoClip" ENABLE ROW LEVEL SECURITY;
                DO $$ DECLARE rol text; BEGIN FOREACH rol IN ARRAY ARRAY['anon','authenticated'] LOOP
                  IF EXISTS(SELECT 1 FROM pg_roles WHERE rolname=rol) THEN EXECUTE format('REVOKE ALL ON TABLE "IntentosPagoClip" FROM %I',rol); END IF;
                END LOOP; END $$;
                CREATE FUNCTION pcp_hash_webhook_clip_fijo() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  IF NEW."WebhookTokenHash" IS DISTINCT FROM OLD."WebhookTokenHash" THEN
                    RAISE EXCEPTION 'El callback de Clip es inmutable' USING ERRCODE='23514';
                  END IF; RETURN NEW;
                END $$;
                CREATE TRIGGER pcp_hash_webhook_clip BEFORE UPDATE OF "WebhookTokenHash" ON "IntentosPagoClip"
                  FOR EACH ROW EXECUTE FUNCTION pcp_hash_webhook_clip_fijo();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN IF EXISTS(SELECT 1 FROM "IntentosPagoClip" WHERE "WebhookPendiente" OR
                  ("WebhookTokenHash" IS NOT NULL AND "AplicadoEnUtc" IS NULL AND "Estado"<>3))
                THEN RAISE EXCEPTION 'No se puede retirar webhook con callbacks o avisos pendientes'; END IF; END $$;
                DROP TRIGGER pcp_hash_webhook_clip ON "IntentosPagoClip";
                DROP FUNCTION pcp_hash_webhook_clip_fijo();
                """);
            migrationBuilder.DropIndex(
                name: "IX_IntentosPagoClip_Entorno_WebhookProximaConsultaEnUtc_Id",
                table: "IntentosPagoClip");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Clip_WebhookHash",
                table: "IntentosPagoClip");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Clip_WebhookPendiente",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "WebhookFallos",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "WebhookPaymentId",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "WebhookPendiente",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "WebhookProximaConsultaEnUtc",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "WebhookRecibidoEnUtc",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "WebhookTokenHash",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "WebhookVersion",
                table: "IntentosPagoClip");
        }
    }
}
