using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ClientesPersonalesYMenores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClientesPersonas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NumeroCliente = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    TutorUsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    NombreMenor = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    Nacimiento = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false),
                    CreadoEnUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClientesPersonas", x => x.Id);
                    table.CheckConstraint("CK_ClientePersona_Identidad", "(\"UsuarioId\" IS NOT NULL AND \"TutorUsuarioId\" IS NULL AND \"NombreMenor\" IS NULL) OR (\"UsuarioId\" IS NULL AND \"TutorUsuarioId\" IS NOT NULL AND \"NombreMenor\" IS NOT NULL AND length(trim(\"NombreMenor\"))>0 AND \"Nacimiento\" IS NOT NULL)");
                    table.CheckConstraint("CK_ClientePersona_Numero", "\"NumeroCliente\" ~ '^[1-9][0-9]{8}$'");
                    table.ForeignKey(
                        name: "FK_ClientesPersonas_PerfilesUsuario_TutorUsuarioId",
                        column: x => x.TutorUsuarioId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClientesPersonas_PerfilesUsuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperacionesClientesPersonas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClienteId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    SolicitudHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Resultado = table.Column<JsonElement>(type: "jsonb", nullable: false),
                    FechaUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperacionesClientesPersonas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperacionesClientesPersonas_ClientesPersonas_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "ClientesPersonas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionesClientesPersonas_PerfilesUsuario_ActorId",
                        column: x => x.ActorId,
                        principalTable: "PerfilesUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClientesPersonas_NumeroCliente",
                table: "ClientesPersonas",
                column: "NumeroCliente",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClientesPersonas_TutorUsuarioId_Activo_Id",
                table: "ClientesPersonas",
                columns: new[] { "TutorUsuarioId", "Activo", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ClientesPersonas_UsuarioId",
                table: "ClientesPersonas",
                column: "UsuarioId",
                unique: true,
                filter: "\"UsuarioId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesClientesPersonas_ActorId",
                table: "OperacionesClientesPersonas",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesClientesPersonas_ClienteId_FechaUtc",
                table: "OperacionesClientesPersonas",
                columns: new[] { "ClienteId", "FechaUtc" });
            migrationBuilder.Sql("""
                ALTER TABLE "ClientesPersonas" ENABLE ROW LEVEL SECURITY;
                ALTER TABLE "OperacionesClientesPersonas" ENABLE ROW LEVEL SECURITY;
                REVOKE ALL ON TABLE "ClientesPersonas", "OperacionesClientesPersonas" FROM anon, authenticated;

                CREATE FUNCTION pcp_registrar_identidad_cliente(v_usuario uuid, v_fecha timestamptz) RETURNS void
                LANGUAGE plpgsql SET search_path FROM CURRENT AS $func$
                DECLARE v_azar bigint; v_numero text;
                BEGIN
                    FOR intento IN 1..100 LOOP
                        IF EXISTS (SELECT 1 FROM "ClientesPersonas" WHERE "UsuarioId"=v_usuario) THEN RETURN; END IF;
                        -- Los primeros 32 bits del UUID v4 son aleatorios. Rechazo para evitar sesgo del módulo.
                        v_azar:=('x'||substr(replace(gen_random_uuid()::text,'-',''),1,8))::bit(32)::bigint;
                        IF v_azar>=3600000000 THEN CONTINUE; END IF;
                        v_numero:=(100000000+v_azar%900000000)::text;
                        BEGIN
                            INSERT INTO "ClientesPersonas" ("Id","NumeroCliente","UsuarioId","TutorUsuarioId","NombreMenor","Nacimiento","Activo","Version","CreadoEnUtc")
                            VALUES (gen_random_uuid(),v_numero,v_usuario,NULL,NULL,NULL,true,gen_random_uuid(),v_fecha);
                            RETURN;
                        EXCEPTION WHEN unique_violation THEN
                            -- Otro registro pudo obtener la misma matrícula; probar otra sin duplicar al titular.
                            NULL;
                        END;
                    END LOOP;
                    RAISE EXCEPTION 'No se pudo asignar una matrícula única';
                END $func$;

                CREATE FUNCTION pcp_cliente_al_registrar_perfil() RETURNS trigger
                LANGUAGE plpgsql SET search_path FROM CURRENT AS $func$
                BEGIN
                    PERFORM pcp_registrar_identidad_cliente(NEW."Id",NEW."CreadoEnUtc");
                    RETURN NEW;
                END $func$;
                CREATE TRIGGER pcp_cliente_al_registrar_perfil AFTER INSERT ON "PerfilesUsuario"
                    FOR EACH ROW EXECUTE FUNCTION pcp_cliente_al_registrar_perfil();

                CREATE FUNCTION pcp_cliente_identidad_permanente() RETURNS trigger
                LANGUAGE plpgsql SET search_path FROM CURRENT AS $func$
                BEGIN
                    IF NEW."Id" IS DISTINCT FROM OLD."Id" OR NEW."NumeroCliente" IS DISTINCT FROM OLD."NumeroCliente"
                        OR NEW."UsuarioId" IS DISTINCT FROM OLD."UsuarioId" OR NEW."TutorUsuarioId" IS DISTINCT FROM OLD."TutorUsuarioId" THEN
                        RAISE EXCEPTION 'La matrícula y la vinculación personal son permanentes' USING ERRCODE='23514',CONSTRAINT='CK_ClientePersona_Permanente';
                    END IF;
                    RETURN NEW;
                END $func$;
                CREATE TRIGGER pcp_cliente_identidad_permanente BEFORE UPDATE ON "ClientesPersonas"
                    FOR EACH ROW EXECUTE FUNCTION pcp_cliente_identidad_permanente();

                SELECT pcp_registrar_identidad_cliente("Id","CreadoEnUtc") FROM "PerfilesUsuario";
                REVOKE ALL ON FUNCTION pcp_registrar_identidad_cliente(uuid,timestamptz),pcp_cliente_al_registrar_perfil(),pcp_cliente_identidad_permanente() FROM PUBLIC,anon,authenticated;
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER pcp_cliente_al_registrar_perfil ON "PerfilesUsuario";
                DROP TRIGGER pcp_cliente_identidad_permanente ON "ClientesPersonas";
                DROP FUNCTION pcp_cliente_al_registrar_perfil();
                DROP FUNCTION pcp_cliente_identidad_permanente();
                DROP FUNCTION pcp_registrar_identidad_cliente(uuid,timestamptz);
                """);

            migrationBuilder.DropTable(
                name: "OperacionesClientesPersonas");

            migrationBuilder.DropTable(
                name: "ClientesPersonas");
        }
    }
}
