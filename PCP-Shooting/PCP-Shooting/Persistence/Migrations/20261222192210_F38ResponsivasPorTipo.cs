using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class F38ResponsivasPorTipo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CambiosDocumentoResponsiva_ReservaId",
                table: "CambiosDocumentoResponsiva");

            migrationBuilder.AddColumn<JsonElement>(
                name: "Datos",
                table: "ResponsivasFirmadas",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DocumentoId",
                table: "ExpedientesResponsiva",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "DocumentoMenoresId",
                table: "ExpedientesResponsiva",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AplicaA",
                table: "DocumentosResponsiva",
                type: "character varying(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "General");

            migrationBuilder.AddColumn<string>(
                name: "Lugar",
                table: "DocumentosResponsiva",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DocumentoMenoresId",
                table: "ConfiguracionResponsivas",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExpedientesResponsiva_DocumentoMenoresId",
                table: "ExpedientesResponsiva",
                column: "DocumentoMenoresId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DocumentoResponsiva_Tipo",
                table: "DocumentosResponsiva",
                sql: "\"AplicaA\" IN ('General','Adultos','Menores')");

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionResponsivas_DocumentoMenoresId",
                table: "ConfiguracionResponsivas",
                column: "DocumentoMenoresId");

            migrationBuilder.CreateIndex(
                name: "IX_CambiosDocumentoResponsiva_ReservaId_DocumentoNuevoId",
                table: "CambiosDocumentoResponsiva",
                columns: new[] { "ReservaId", "DocumentoNuevoId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ConfiguracionResponsivas_DocumentosResponsiva_DocumentoMeno~",
                table: "ConfiguracionResponsivas",
                column: "DocumentoMenoresId",
                principalTable: "DocumentosResponsiva",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ExpedientesResponsiva_DocumentosResponsiva_DocumentoMenores~",
                table: "ExpedientesResponsiva",
                column: "DocumentoMenoresId",
                principalTable: "DocumentosResponsiva",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            // El expediente previo fijaba el mismo documento para todo el grupo.
            migrationBuilder.Sql("""
                UPDATE "ConfiguracionResponsivas" SET "DocumentoMenoresId"="DocumentoActivoId";
                UPDATE "ExpedientesResponsiva" SET "DocumentoMenoresId"="DocumentoId";
                """);
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION pcp_expediente_responsiva_version() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                  IF ROW(NEW."Id",NEW."CreadoEnUtc") IS DISTINCT FROM ROW(OLD."Id",OLD."CreadoEnUtc") THEN
                    RAISE EXCEPTION 'El expediente conserva su reserva y fecha original' USING ERRCODE='23514';
                  END IF;
                  IF OLD."DocumentoId" IS NOT NULL AND NEW."DocumentoId" IS DISTINCT FROM OLD."DocumentoId" AND NOT EXISTS(
                    SELECT 1 FROM "CambiosDocumentoResponsiva" c
                    JOIN "DocumentosResponsiva" anterior ON anterior."Id"=c."DocumentoAnteriorId"
                    JOIN "DocumentosResponsiva" nuevo ON nuevo."Id"=c."DocumentoNuevoId"
                    WHERE c."ReservaId"=NEW."Id" AND c."DocumentoAnteriorId"=OLD."DocumentoId" AND c."DocumentoNuevoId"=NEW."DocumentoId"
                      AND NOT anterior."EsOficial" AND nuevo."EsOficial" AND nuevo."AplicaA" IN ('General','Adultos')) THEN
                    RAISE EXCEPTION 'Solo se permite transición auditada de prueba a oficial' USING ERRCODE='23514';
                  END IF;
                  IF OLD."DocumentoMenoresId" IS NOT NULL AND NEW."DocumentoMenoresId" IS DISTINCT FROM OLD."DocumentoMenoresId" AND NOT EXISTS(
                    SELECT 1 FROM "CambiosDocumentoResponsiva" c
                    JOIN "DocumentosResponsiva" anterior ON anterior."Id"=c."DocumentoAnteriorId"
                    JOIN "DocumentosResponsiva" nuevo ON nuevo."Id"=c."DocumentoNuevoId"
                    WHERE c."ReservaId"=NEW."Id" AND c."DocumentoAnteriorId"=OLD."DocumentoMenoresId" AND c."DocumentoNuevoId"=NEW."DocumentoMenoresId"
                      AND NOT anterior."EsOficial" AND nuevo."EsOficial" AND nuevo."AplicaA" IN ('General','Menores')) THEN
                    RAISE EXCEPTION 'Solo se permite transición auditada de prueba a oficial' USING ERRCODE='23514';
                  END IF;
                  RETURN NEW;
                END $$;
                CREATE OR REPLACE FUNCTION pcp_firma_responsiva_vinculo() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                  IF NOT EXISTS(SELECT 1 FROM "ParticipantesReserva" p JOIN "ExpedientesResponsiva" e ON e."Id"=p."ReservaId"
                    JOIN "DocumentosResponsiva" d ON d."Id"=NEW."DocumentoId"
                    WHERE p."Id"=NEW."ParticipanteId" AND p."ReservaId"=NEW."ExpedienteId" AND p."ClientePersonaId"=NEW."ClientePersonaId"
                      AND NEW."EsTutor"=(NEW."EdadParticipante"<18)
                      AND d."AplicaA" IN ('General',CASE WHEN NEW."EsTutor" THEN 'Menores' ELSE 'Adultos' END)
                      AND NEW."DocumentoId"=CASE WHEN NEW."EsTutor" THEN e."DocumentoMenoresId" ELSE e."DocumentoId" END) THEN
                    RAISE EXCEPTION 'La firma debe corresponder al participante, reserva y documento' USING ERRCODE='23514';
                  END IF;
                  RETURN NEW;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                  IF EXISTS (SELECT 1 FROM "DocumentosResponsiva" WHERE "AplicaA"<>'General')
                    OR EXISTS (SELECT 1 FROM "ResponsivasFirmadas" WHERE "Datos" IS NOT NULL)
                    OR EXISTS (SELECT 1 FROM "ExpedientesResponsiva" WHERE "DocumentoId" IS DISTINCT FROM "DocumentoMenoresId")
                    OR EXISTS (SELECT 1 FROM "ConfiguracionResponsivas" WHERE "DocumentoActivoId" IS DISTINCT FROM "DocumentoMenoresId")
                  THEN RAISE EXCEPTION 'No se puede retirar F38 con tipos o datos de firma registrados'; END IF;
                END $$;
                """);
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION pcp_expediente_responsiva_version() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                  IF ROW(NEW."Id",NEW."CreadoEnUtc") IS DISTINCT FROM ROW(OLD."Id",OLD."CreadoEnUtc") THEN
                    RAISE EXCEPTION 'El expediente conserva su reserva y fecha original' USING ERRCODE='23514';
                  END IF;
                  IF OLD."DocumentoId" IS NOT NULL AND NEW."DocumentoId" IS DISTINCT FROM OLD."DocumentoId" AND NOT EXISTS(
                    SELECT 1 FROM "CambiosDocumentoResponsiva" c
                    JOIN "DocumentosResponsiva" anterior ON anterior."Id"=c."DocumentoAnteriorId"
                    JOIN "DocumentosResponsiva" nuevo ON nuevo."Id"=c."DocumentoNuevoId"
                    WHERE c."ReservaId"=NEW."Id" AND c."DocumentoAnteriorId"=OLD."DocumentoId" AND c."DocumentoNuevoId"=NEW."DocumentoId"
                      AND NOT anterior."EsOficial" AND nuevo."EsOficial") THEN
                    RAISE EXCEPTION 'Solo se permite transición auditada de prueba a oficial' USING ERRCODE='23514';
                  END IF;
                  RETURN NEW;
                END $$;
                CREATE OR REPLACE FUNCTION pcp_firma_responsiva_vinculo() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                  IF NOT EXISTS(SELECT 1 FROM "ParticipantesReserva" p JOIN "ExpedientesResponsiva" e ON e."Id"=p."ReservaId"
                    JOIN "DocumentosResponsiva" d ON d."Id"=NEW."DocumentoId"
                    WHERE p."Id"=NEW."ParticipanteId" AND p."ReservaId"=NEW."ExpedienteId" AND p."ClientePersonaId"=NEW."ClientePersonaId"
                      AND e."DocumentoId"=NEW."DocumentoId") THEN
                    RAISE EXCEPTION 'La firma debe corresponder al participante, reserva y documento' USING ERRCODE='23514';
                  END IF;
                  RETURN NEW;
                END $$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_ConfiguracionResponsivas_DocumentosResponsiva_DocumentoMeno~",
                table: "ConfiguracionResponsivas");

            migrationBuilder.DropForeignKey(
                name: "FK_ExpedientesResponsiva_DocumentosResponsiva_DocumentoMenores~",
                table: "ExpedientesResponsiva");

            migrationBuilder.DropIndex(
                name: "IX_ExpedientesResponsiva_DocumentoMenoresId",
                table: "ExpedientesResponsiva");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DocumentoResponsiva_Tipo",
                table: "DocumentosResponsiva");

            migrationBuilder.DropIndex(
                name: "IX_ConfiguracionResponsivas_DocumentoMenoresId",
                table: "ConfiguracionResponsivas");

            migrationBuilder.DropIndex(
                name: "IX_CambiosDocumentoResponsiva_ReservaId_DocumentoNuevoId",
                table: "CambiosDocumentoResponsiva");

            migrationBuilder.DropColumn(
                name: "Datos",
                table: "ResponsivasFirmadas");

            migrationBuilder.DropColumn(
                name: "DocumentoMenoresId",
                table: "ExpedientesResponsiva");

            migrationBuilder.DropColumn(
                name: "AplicaA",
                table: "DocumentosResponsiva");

            migrationBuilder.DropColumn(
                name: "Lugar",
                table: "DocumentosResponsiva");

            migrationBuilder.DropColumn(
                name: "DocumentoMenoresId",
                table: "ConfiguracionResponsivas");

            migrationBuilder.AlterColumn<Guid>(
                name: "DocumentoId",
                table: "ExpedientesResponsiva",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CambiosDocumentoResponsiva_ReservaId",
                table: "CambiosDocumentoResponsiva",
                column: "ReservaId",
                unique: true);
        }
    }
}
