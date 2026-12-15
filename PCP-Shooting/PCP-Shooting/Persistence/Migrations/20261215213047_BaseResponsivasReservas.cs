using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BaseResponsivasReservas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentosResponsiva",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CodigoVersion = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TextoMarkdown = table.Column<string>(type: "character varying(60000)", maxLength: 60000, nullable: false),
                    TextoHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EsOficial = table.Column<bool>(type: "boolean", nullable: false),
                    ReferenciaAprobacionCliente = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreadoPorId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentosResponsiva", x => x.Id);
                    table.CheckConstraint("CK_DocumentoResponsiva_Oficial", "NOT \"EsOficial\" OR (\"ReferenciaAprobacionCliente\" IS NOT NULL AND length(trim(\"ReferenciaAprobacionCliente\"))>0)");
                    table.ForeignKey(
                        name: "FK_DocumentosResponsiva_PerfilesUsuario_CreadoPorId",
                        column: x => x.CreadoPorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ConfiguracionResponsivas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentoActivoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    ActualizadoPorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActualizadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionResponsivas", x => x.Id);
                    table.CheckConstraint("CK_ConfiguracionResponsivas_Id", "\"Id\"='145d61dc-d138-413d-89e1-0fc6d41b4976'::uuid");
                    table.ForeignKey(
                        name: "FK_ConfiguracionResponsivas_DocumentosResponsiva_DocumentoActi~",
                        column: x => x.DocumentoActivoId,
                        principalTable: "DocumentosResponsiva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConfiguracionResponsivas_PerfilesUsuario_ActualizadoPorId",
                        column: x => x.ActualizadoPorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExpedientesResponsiva",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpedientesResponsiva", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpedientesResponsiva_DocumentosResponsiva_DocumentoId",
                        column: x => x.DocumentoId,
                        principalTable: "DocumentosResponsiva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpedientesResponsiva_ReservasWeb_Id",
                        column: x => x.Id,
                        principalTable: "ReservasWeb",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CambiosDocumentoResponsiva",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservaId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentoAnteriorId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentoNuevoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistradoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CambiosDocumentoResponsiva", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CambiosDocumentoResponsiva_DocumentosResponsiva_DocumentoAn~",
                        column: x => x.DocumentoAnteriorId,
                        principalTable: "DocumentosResponsiva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CambiosDocumentoResponsiva_DocumentosResponsiva_DocumentoNu~",
                        column: x => x.DocumentoNuevoId,
                        principalTable: "DocumentosResponsiva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CambiosDocumentoResponsiva_ExpedientesResponsiva_ReservaId",
                        column: x => x.ReservaId,
                        principalTable: "ExpedientesResponsiva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CambiosDocumentoResponsiva_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ResponsivasFirmadas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExpedienteId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipanteId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientePersonaId = table.Column<Guid>(type: "uuid", nullable: false),
                    FirmanteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Secuencia = table.Column<int>(type: "integer", nullable: false),
                    NumeroCliente = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    NombreParticipante = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    NacimientoParticipante = table.Column<DateOnly>(type: "date", nullable: false),
                    EdadParticipante = table.Column<int>(type: "integer", nullable: false),
                    NombreFirmante = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    NacimientoFirmante = table.Column<DateOnly>(type: "date", nullable: false),
                    EsTutor = table.Column<bool>(type: "boolean", nullable: false),
                    NombrePaquete = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    FechaReserva = table.Column<DateOnly>(type: "date", nullable: false),
                    HoraReserva = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    ZonaHoraria = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    FirmadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Trazos = table.Column<JsonElement>(type: "jsonb", nullable: false),
                    FirmaHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    VinculoHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EvidenciaHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResponsivasFirmadas", x => x.Id);
                    table.CheckConstraint("CK_ResponsivaFirmada_Datos", "\"Secuencia\">0 AND \"EdadParticipante\">=0 AND jsonb_typeof(\"Trazos\")='array'");
                    table.ForeignKey(
                        name: "FK_ResponsivasFirmadas_ClientesPersonas_ClientePersonaId",
                        column: x => x.ClientePersonaId,
                        principalTable: "ClientesPersonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResponsivasFirmadas_DocumentosResponsiva_DocumentoId",
                        column: x => x.DocumentoId,
                        principalTable: "DocumentosResponsiva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResponsivasFirmadas_ExpedientesResponsiva_ExpedienteId",
                        column: x => x.ExpedienteId,
                        principalTable: "ExpedientesResponsiva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResponsivasFirmadas_ParticipantesReserva_ParticipanteId",
                        column: x => x.ParticipanteId,
                        principalTable: "ParticipantesReserva",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ResponsivasFirmadas_PerfilesUsuario_FirmanteId",
                        column: x => x.FirmanteId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RevisionesResponsiva",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FirmaId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Aprobada = table.Column<bool>(type: "boolean", nullable: false),
                    Motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RevisadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RevisionesResponsiva", x => x.Id);
                    table.CheckConstraint("CK_RevisionResponsiva_Motivo", "\"Aprobada\" OR (\"Motivo\" IS NOT NULL AND length(trim(\"Motivo\"))>0)");
                    table.ForeignKey(
                        name: "FK_RevisionesResponsiva_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RevisionesResponsiva_ResponsivasFirmadas_FirmaId",
                        column: x => x.FirmaId,
                        principalTable: "ResponsivasFirmadas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CambiosDocumentoResponsiva_ActorId",
                table: "CambiosDocumentoResponsiva",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_CambiosDocumentoResponsiva_DocumentoAnteriorId",
                table: "CambiosDocumentoResponsiva",
                column: "DocumentoAnteriorId");

            migrationBuilder.CreateIndex(
                name: "IX_CambiosDocumentoResponsiva_DocumentoNuevoId",
                table: "CambiosDocumentoResponsiva",
                column: "DocumentoNuevoId");

            migrationBuilder.CreateIndex(
                name: "IX_CambiosDocumentoResponsiva_ReservaId",
                table: "CambiosDocumentoResponsiva",
                column: "ReservaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionResponsivas_ActualizadoPorId",
                table: "ConfiguracionResponsivas",
                column: "ActualizadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionResponsivas_DocumentoActivoId",
                table: "ConfiguracionResponsivas",
                column: "DocumentoActivoId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentosResponsiva_CodigoVersion",
                table: "DocumentosResponsiva",
                column: "CodigoVersion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentosResponsiva_CreadoPorId",
                table: "DocumentosResponsiva",
                column: "CreadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpedientesResponsiva_DocumentoId",
                table: "ExpedientesResponsiva",
                column: "DocumentoId");

            migrationBuilder.CreateIndex(
                name: "IX_ResponsivasFirmadas_ClientePersonaId",
                table: "ResponsivasFirmadas",
                column: "ClientePersonaId");

            migrationBuilder.CreateIndex(
                name: "IX_ResponsivasFirmadas_DocumentoId",
                table: "ResponsivasFirmadas",
                column: "DocumentoId");

            migrationBuilder.CreateIndex(
                name: "IX_ResponsivasFirmadas_ExpedienteId",
                table: "ResponsivasFirmadas",
                column: "ExpedienteId");

            migrationBuilder.CreateIndex(
                name: "IX_ResponsivasFirmadas_FirmanteId_FirmadoEnUtc_Id",
                table: "ResponsivasFirmadas",
                columns: new[] { "FirmanteId", "FirmadoEnUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ResponsivasFirmadas_ParticipanteId_Secuencia",
                table: "ResponsivasFirmadas",
                columns: new[] { "ParticipanteId", "Secuencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RevisionesResponsiva_ActorId",
                table: "RevisionesResponsiva",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_RevisionesResponsiva_FirmaId",
                table: "RevisionesResponsiva",
                column: "FirmaId",
                unique: true);
            migrationBuilder.Sql("""
                DO $$ DECLARE tabla text; rol text; BEGIN
                  FOREACH tabla IN ARRAY ARRAY['DocumentosResponsiva','ConfiguracionResponsivas','ExpedientesResponsiva','ResponsivasFirmadas','RevisionesResponsiva','CambiosDocumentoResponsiva'] LOOP
                    EXECUTE format('ALTER TABLE %I ENABLE ROW LEVEL SECURITY',tabla);
                    FOREACH rol IN ARRAY ARRAY['anon','authenticated'] LOOP
                      IF EXISTS(SELECT 1 FROM pg_roles WHERE rolname=rol) THEN EXECUTE format('REVOKE ALL ON TABLE %I FROM %I',tabla,rol); END IF;
                    END LOOP;
                  END LOOP;
                END $$;
                CREATE FUNCTION pcp_responsiva_inmutable() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  RAISE EXCEPTION 'Las versiones, firmas y revisiones son evidencia inmutable' USING ERRCODE='23514';
                END $$;
                CREATE TRIGGER pcp_documento_responsiva_fijo BEFORE UPDATE OR DELETE ON "DocumentosResponsiva" FOR EACH ROW EXECUTE FUNCTION pcp_responsiva_inmutable();
                CREATE TRIGGER pcp_firma_responsiva_fija BEFORE UPDATE OR DELETE ON "ResponsivasFirmadas" FOR EACH ROW EXECUTE FUNCTION pcp_responsiva_inmutable();
                CREATE TRIGGER pcp_revision_responsiva_fija BEFORE UPDATE OR DELETE ON "RevisionesResponsiva" FOR EACH ROW EXECUTE FUNCTION pcp_responsiva_inmutable();
                CREATE TRIGGER pcp_cambio_responsiva_fijo BEFORE UPDATE OR DELETE ON "CambiosDocumentoResponsiva" FOR EACH ROW EXECUTE FUNCTION pcp_responsiva_inmutable();
                CREATE TRIGGER pcp_expediente_responsiva_conservar BEFORE DELETE ON "ExpedientesResponsiva" FOR EACH ROW EXECUTE FUNCTION pcp_responsiva_inmutable();
                CREATE FUNCTION pcp_expediente_responsiva_version() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  IF ROW(NEW."Id",NEW."CreadoEnUtc") IS DISTINCT FROM ROW(OLD."Id",OLD."CreadoEnUtc") THEN
                    RAISE EXCEPTION 'El expediente conserva su reserva y fecha original' USING ERRCODE='23514';
                  END IF;
                  IF NEW."DocumentoId" IS DISTINCT FROM OLD."DocumentoId" AND NOT EXISTS(
                    SELECT 1 FROM "CambiosDocumentoResponsiva" c
                    JOIN "DocumentosResponsiva" anterior ON anterior."Id"=c."DocumentoAnteriorId"
                    JOIN "DocumentosResponsiva" nuevo ON nuevo."Id"=c."DocumentoNuevoId"
                    WHERE c."ReservaId"=NEW."Id" AND c."DocumentoAnteriorId"=OLD."DocumentoId" AND c."DocumentoNuevoId"=NEW."DocumentoId"
                      AND NOT anterior."EsOficial" AND nuevo."EsOficial") THEN
                    RAISE EXCEPTION 'Solo se permite transición auditada de prueba a oficial' USING ERRCODE='23514';
                  END IF; RETURN NEW;
                END $$;
                CREATE CONSTRAINT TRIGGER pcp_expediente_responsiva_version AFTER UPDATE ON "ExpedientesResponsiva"
                  DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION pcp_expediente_responsiva_version();
                CREATE FUNCTION pcp_firma_responsiva_vinculo() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  IF NOT EXISTS(SELECT 1 FROM "ParticipantesReserva" p JOIN "ExpedientesResponsiva" e ON e."Id"=p."ReservaId"
                    WHERE p."Id"=NEW."ParticipanteId" AND p."ReservaId"=NEW."ExpedienteId" AND p."ClientePersonaId"=NEW."ClientePersonaId" AND e."DocumentoId"=NEW."DocumentoId") THEN
                    RAISE EXCEPTION 'La firma debe corresponder al participante, reserva y documento' USING ERRCODE='23514';
                  END IF; RETURN NEW;
                END $$;
                CREATE TRIGGER pcp_firma_responsiva_vinculo BEFORE INSERT ON "ResponsivasFirmadas" FOR EACH ROW EXECUTE FUNCTION pcp_firma_responsiva_vinculo();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN IF EXISTS(SELECT 1 FROM "DocumentosResponsiva") OR EXISTS(SELECT 1 FROM "ExpedientesResponsiva")
                  OR EXISTS(SELECT 1 FROM "ConfiguracionResponsivas") OR EXISTS(SELECT 1 FROM "ResponsivasFirmadas") OR EXISTS(SELECT 1 FROM "CambiosDocumentoResponsiva")
                THEN RAISE EXCEPTION 'No se puede retirar responsivas con documentos o evidencias'; END IF; END $$;
                DROP FUNCTION IF EXISTS pcp_responsiva_inmutable() CASCADE;
                DROP FUNCTION IF EXISTS pcp_expediente_responsiva_version() CASCADE;
                DROP FUNCTION IF EXISTS pcp_firma_responsiva_vinculo() CASCADE;
                """);
            migrationBuilder.DropTable(
                name: "CambiosDocumentoResponsiva");

            migrationBuilder.DropTable(
                name: "ConfiguracionResponsivas");

            migrationBuilder.DropTable(
                name: "RevisionesResponsiva");

            migrationBuilder.DropTable(
                name: "ResponsivasFirmadas");

            migrationBuilder.DropTable(
                name: "ExpedientesResponsiva");

            migrationBuilder.DropTable(
                name: "DocumentosResponsiva");
        }
    }
}
