using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InscripcionesEventosV1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip");

            migrationBuilder.AddColumn<Guid>(
                name: "InscripcionEventoId",
                table: "IntentosPagoClip",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BloqueosEventos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventoId = table.Column<Guid>(type: "uuid", nullable: false),
                    BloqueoId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BloqueosEventos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BloqueosEventos_BloqueosOperacion_BloqueoId",
                        column: x => x.BloqueoId,
                        principalTable: "BloqueosOperacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BloqueosEventos_Eventos_EventoId",
                        column: x => x.EventoId,
                        principalTable: "Eventos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InscripcionesEventos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventoId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventoOriginalId = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Entorno = table.Column<int>(type: "integer", nullable: false),
                    Cantidad = table.Column<int>(type: "integer", nullable: false),
                    PrecioPorPersona = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    VenceEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PagoConfirmadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InscripcionesEventos", x => x.Id);
                    table.CheckConstraint("CK_InscripcionEvento_Datos", "\"Entorno\" IN (0,1) AND \"Cantidad\" BETWEEN 1 AND 100 AND \"PrecioPorPersona\">0 AND \"Total\"=\"Cantidad\"*\"PrecioPorPersona\" AND \"VenceEnUtc\">\"CreadoEnUtc\"");
                    table.ForeignKey(
                        name: "FK_InscripcionesEventos_Eventos_EventoId",
                        column: x => x.EventoId,
                        principalTable: "Eventos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InscripcionesEventos_Eventos_EventoOriginalId",
                        column: x => x.EventoOriginalId,
                        principalTable: "Eventos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InscripcionesEventos_PerfilesUsuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientosEventos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Accion = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    RegistradoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Resultado = table.Column<JsonElement>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosEventos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientosEventos_Eventos_EventoId",
                        column: x => x.EventoId,
                        principalTable: "Eventos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosEventos_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperacionesEventos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cupo = table.Column<int>(type: "integer", nullable: false),
                    PrecioPorPersona = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    EdadMinima = table.Column<int>(type: "integer", nullable: false),
                    AceptaMenores = table.Column<bool>(type: "boolean", nullable: false),
                    LimiteGrupo = table.Column<int>(type: "integer", nullable: false),
                    ApartadoMinutos = table.Column<int>(type: "integer", nullable: false),
                    InscripcionesAbiertas = table.Column<bool>(type: "boolean", nullable: false),
                    Cancelado = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperacionesEventos", x => x.Id);
                    table.CheckConstraint("CK_OperacionEvento_Datos", "\"Cupo\" BETWEEN 1 AND 100000 AND \"PrecioPorPersona\">0 AND \"EdadMinima\" BETWEEN 0 AND 120 AND \"LimiteGrupo\" BETWEEN 1 AND 100 AND \"ApartadoMinutos\" BETWEEN 1 AND 9");
                    table.ForeignKey(
                        name: "FK_OperacionesEventos_Eventos_EventoId",
                        column: x => x.EventoId,
                        principalTable: "Eventos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PagosEventos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InscripcionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Importe = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Entorno = table.Column<int>(type: "integer", nullable: false),
                    Estado = table.Column<int>(type: "integer", nullable: false),
                    ReferenciaExterna = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConfirmadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagosEventos", x => x.Id);
                    table.CheckConstraint("CK_PagoEvento_Datos", "\"Importe\">0 AND \"Entorno\" IN (0,1) AND \"Estado\" BETWEEN 0 AND 3 AND (\"Estado\"<>1 OR \"ConfirmadoEnUtc\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_PagosEventos_InscripcionesEventos_InscripcionId",
                        column: x => x.InscripcionId,
                        principalTable: "InscripcionesEventos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ParticipantesEventos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InscripcionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientePersonaId = table.Column<Guid>(type: "uuid", nullable: false),
                    NumeroCliente = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Nacimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    TutorUsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    AsistenciaEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RegistradoPorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParticipantesEventos", x => x.Id);
                    table.CheckConstraint("CK_ParticipanteEvento_Asistencia", "(\"AsistenciaEnUtc\" IS NULL)=(\"RegistradoPorId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_ParticipantesEventos_ClientesPersonas_ClientePersonaId",
                        column: x => x.ClientePersonaId,
                        principalTable: "ClientesPersonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParticipantesEventos_InscripcionesEventos_InscripcionId",
                        column: x => x.InscripcionId,
                        principalTable: "InscripcionesEventos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParticipantesEventos_PerfilesUsuario_RegistradoPorId",
                        column: x => x.RegistradoPorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParticipantesEventos_PerfilesUsuario_TutorUsuarioId",
                        column: x => x.TutorUsuarioId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IntentosPagoClip_InscripcionEventoId",
                table: "IntentosPagoClip",
                column: "InscripcionEventoId",
                unique: true,
                filter: "\"Estado\" <> 3 AND \"InscripcionEventoId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip",
                sql: "num_nonnulls(\"PedidoId\",\"ReservaId\",\"ContratacionCartaqId\",\"InscripcionEventoId\")=1");

            migrationBuilder.CreateIndex(
                name: "IX_BloqueosEventos_BloqueoId",
                table: "BloqueosEventos",
                column: "BloqueoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BloqueosEventos_EventoId",
                table: "BloqueosEventos",
                column: "EventoId");

            migrationBuilder.CreateIndex(
                name: "IX_InscripcionesEventos_EventoId_Entorno_VenceEnUtc",
                table: "InscripcionesEventos",
                columns: new[] { "EventoId", "Entorno", "VenceEnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InscripcionesEventos_EventoOriginalId",
                table: "InscripcionesEventos",
                column: "EventoOriginalId");

            migrationBuilder.CreateIndex(
                name: "IX_InscripcionesEventos_UsuarioId_CreadoEnUtc_Id",
                table: "InscripcionesEventos",
                columns: new[] { "UsuarioId", "CreadoEnUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosEventos_ActorId",
                table: "MovimientosEventos",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosEventos_EventoId",
                table: "MovimientosEventos",
                column: "EventoId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesEventos_EventoId",
                table: "OperacionesEventos",
                column: "EventoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagosEventos_InscripcionId",
                table: "PagosEventos",
                column: "InscripcionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParticipantesEventos_ClientePersonaId",
                table: "ParticipantesEventos",
                column: "ClientePersonaId");

            migrationBuilder.CreateIndex(
                name: "IX_ParticipantesEventos_InscripcionId_ClientePersonaId",
                table: "ParticipantesEventos",
                columns: new[] { "InscripcionId", "ClientePersonaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParticipantesEventos_RegistradoPorId",
                table: "ParticipantesEventos",
                column: "RegistradoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_ParticipantesEventos_TutorUsuarioId",
                table: "ParticipantesEventos",
                column: "TutorUsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_IntentosPagoClip_InscripcionesEventos_InscripcionEventoId",
                table: "IntentosPagoClip",
                column: "InscripcionEventoId",
                principalTable: "InscripcionesEventos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("""
                DO $$ DECLARE tabla text; rol text; BEGIN
                  FOREACH tabla IN ARRAY ARRAY['OperacionesEventos','BloqueosEventos','InscripcionesEventos','ParticipantesEventos','PagosEventos','MovimientosEventos'] LOOP
                    EXECUTE format('ALTER TABLE %I ENABLE ROW LEVEL SECURITY',tabla);
                    FOREACH rol IN ARRAY ARRAY['anon','authenticated'] LOOP
                      IF EXISTS(SELECT 1 FROM pg_roles WHERE rolname=rol) THEN EXECUTE format('REVOKE ALL ON TABLE %I FROM %I',tabla,rol); END IF;
                    END LOOP;
                  END LOOP;
                END $$;
                CREATE FUNCTION pcp_inscripcion_evento_fija() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  IF ROW(NEW."EventoOriginalId",NEW."UsuarioId",NEW."Entorno",NEW."Cantidad",NEW."PrecioPorPersona",NEW."Total",NEW."CreadoEnUtc",NEW."VenceEnUtc",NEW."SolicitudHash") IS DISTINCT FROM
                     ROW(OLD."EventoOriginalId",OLD."UsuarioId",OLD."Entorno",OLD."Cantidad",OLD."PrecioPorPersona",OLD."Total",OLD."CreadoEnUtc",OLD."VenceEnUtc",OLD."SolicitudHash") OR
                    (OLD."PagoConfirmadoEnUtc" IS NOT NULL AND NEW."PagoConfirmadoEnUtc" IS DISTINCT FROM OLD."PagoConfirmadoEnUtc") THEN
                    RAISE EXCEPTION 'La inscripción y su cobro son históricos' USING ERRCODE='23514';
                  END IF; RETURN NEW;
                END $$;
                CREATE TRIGGER pcp_inscripcion_evento_fija BEFORE UPDATE ON "InscripcionesEventos" FOR EACH ROW EXECUTE FUNCTION pcp_inscripcion_evento_fija();
                CREATE FUNCTION pcp_participante_evento_fijo() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  IF ROW(NEW."InscripcionId",NEW."ClientePersonaId",NEW."NumeroCliente",NEW."Nombre",NEW."Nacimiento",NEW."TutorUsuarioId") IS DISTINCT FROM
                     ROW(OLD."InscripcionId",OLD."ClientePersonaId",OLD."NumeroCliente",OLD."Nombre",OLD."Nacimiento",OLD."TutorUsuarioId") OR
                     (OLD."AsistenciaEnUtc" IS NOT NULL AND ROW(NEW."AsistenciaEnUtc",NEW."RegistradoPorId") IS DISTINCT FROM ROW(OLD."AsistenciaEnUtc",OLD."RegistradoPorId")) THEN
                    RAISE EXCEPTION 'El participante y su asistencia son históricos' USING ERRCODE='23514';
                  END IF; RETURN NEW;
                END $$;
                CREATE TRIGGER pcp_participante_evento_fijo BEFORE UPDATE ON "ParticipantesEventos" FOR EACH ROW EXECUTE FUNCTION pcp_participante_evento_fijo();
                CREATE FUNCTION pcp_movimiento_evento_fijo() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
                  RAISE EXCEPTION 'El movimiento de evento es inmutable' USING ERRCODE='23514';
                END $$;
                CREATE TRIGGER pcp_movimiento_evento_fijo BEFORE UPDATE OR DELETE ON "MovimientosEventos" FOR EACH ROW EXECUTE FUNCTION pcp_movimiento_evento_fijo();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN IF EXISTS(SELECT 1 FROM "OperacionesEventos") OR EXISTS(SELECT 1 FROM "InscripcionesEventos") OR EXISTS(SELECT 1 FROM "MovimientosEventos")
                  OR EXISTS(SELECT 1 FROM "BloqueosEventos") OR EXISTS(SELECT 1 FROM "IntentosPagoClip" WHERE "InscripcionEventoId" IS NOT NULL)
                THEN RAISE EXCEPTION 'No se puede retirar eventos con configuración, bloqueos o inscripciones'; END IF; END $$;
                DROP FUNCTION IF EXISTS pcp_inscripcion_evento_fija() CASCADE;
                DROP FUNCTION IF EXISTS pcp_participante_evento_fijo() CASCADE;
                DROP FUNCTION IF EXISTS pcp_movimiento_evento_fijo() CASCADE;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_IntentosPagoClip_InscripcionesEventos_InscripcionEventoId",
                table: "IntentosPagoClip");

            migrationBuilder.DropTable(
                name: "BloqueosEventos");

            migrationBuilder.DropTable(
                name: "MovimientosEventos");

            migrationBuilder.DropTable(
                name: "OperacionesEventos");

            migrationBuilder.DropTable(
                name: "PagosEventos");

            migrationBuilder.DropTable(
                name: "ParticipantesEventos");

            migrationBuilder.DropTable(
                name: "InscripcionesEventos");

            migrationBuilder.DropIndex(
                name: "IX_IntentosPagoClip_InscripcionEventoId",
                table: "IntentosPagoClip");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip");

            migrationBuilder.DropColumn(
                name: "InscripcionEventoId",
                table: "IntentosPagoClip");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Clip_Destino",
                table: "IntentosPagoClip",
                sql: "num_nonnulls(\"PedidoId\",\"ReservaId\",\"ContratacionCartaqId\")=1");
        }
    }
}
