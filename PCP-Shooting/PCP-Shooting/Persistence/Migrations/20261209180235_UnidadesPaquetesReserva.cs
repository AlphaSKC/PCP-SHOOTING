using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCP_Shooting.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UnidadesPaquetesReserva : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CantidadPaquetes",
                table: "ParticipantesReserva",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Participante_Unidades",
                table: "ParticipantesReserva",
                sql: "\"CantidadPaquetes\" >= 1");
            migrationBuilder.Sql(ProteccionBeneficiarios(true));
            migrationBuilder.Sql("""
                CREATE FUNCTION pcp_proteger_totales_reserva() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE bloqueado boolean;
                BEGIN
                  IF TG_TABLE_NAME = 'ReservasWeb' THEN
                    bloqueado := (NEW."Total" IS DISTINCT FROM OLD."Total" OR NEW."PrecioPorPersona" IS DISTINCT FROM OLD."PrecioPorPersona")
                      AND EXISTS(SELECT 1 FROM "PagosReserva" WHERE "ReservaId"=NEW."Id");
                  ELSE
                    bloqueado := (NEW."CantidadTotal" IS DISTINCT FROM OLD."CantidadTotal" OR NEW."CantidadPorPersona" IS DISTINCT FROM OLD."CantidadPorPersona")
                      AND EXISTS(SELECT 1 FROM "PagosReserva" WHERE "ReservaId"=NEW."ReservaId");
                  END IF;
                  IF bloqueado THEN RAISE EXCEPTION 'No se pueden cambiar importes o consumos despues de iniciar el pago' USING ERRCODE='23514'; END IF;
                  RETURN NEW;
                END $$;
                CREATE TRIGGER pcp_totales_reserva BEFORE UPDATE OF "Total", "PrecioPorPersona" ON "ReservasWeb"
                FOR EACH ROW EXECUTE FUNCTION pcp_proteger_totales_reserva();
                CREATE TRIGGER pcp_consumos_reserva BEFORE UPDATE OF "CantidadTotal", "CantidadPorPersona" ON "ConsumosReserva"
                FOR EACH ROW EXECUTE FUNCTION pcp_proteger_totales_reserva();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DO $$ BEGIN IF EXISTS(SELECT 1 FROM \"ParticipantesReserva\" WHERE \"CantidadPaquetes\" <> 1) THEN RAISE EXCEPTION 'No se puede retirar unidades sin resolver reservas de varios paquetes'; END IF; END $$;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS pcp_totales_reserva ON \"ReservasWeb\"; DROP TRIGGER IF EXISTS pcp_consumos_reserva ON \"ConsumosReserva\"; DROP FUNCTION IF EXISTS pcp_proteger_totales_reserva();");
            migrationBuilder.Sql(ProteccionBeneficiarios(false));
            migrationBuilder.DropCheckConstraint(
                name: "CK_Participante_Unidades",
                table: "ParticipantesReserva");

            migrationBuilder.DropColumn(
                name: "CantidadPaquetes",
                table: "ParticipantesReserva");
        }

        private static string ProteccionBeneficiarios(bool unidades)
        {
            var insercion = unidades ? " OR NEW.\"CantidadPaquetes\" <> 1" : "";
            var cambios = unidades ? " OR NEW.\"CantidadPaquetes\" IS DISTINCT FROM OLD.\"CantidadPaquetes\"" : "";
            var columnas = unidades ? ", \"CantidadPaquetes\"" : "";
            return $$"""
                DROP TRIGGER IF EXISTS pcp_beneficiarios_reserva ON "ParticipantesReserva";
                CREATE OR REPLACE FUNCTION pcp_proteger_beneficiarios_reserva() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                  IF ((TG_OP='INSERT' AND (NEW."ClientePersonaId" IS NOT NULL{{insercion}})) OR
                      (TG_OP='UPDATE' AND (NEW."ClientePersonaId" IS DISTINCT FROM OLD."ClientePersonaId" OR NEW."NumeroCliente" IS DISTINCT FROM OLD."NumeroCliente"{{cambios}})))
                     AND EXISTS(SELECT 1 FROM "PagosReserva" WHERE "ReservaId"=NEW."ReservaId") THEN
                    RAISE EXCEPTION 'No se pueden modificar beneficiarios o unidades despues de iniciar el pago' USING ERRCODE='23514';
                  END IF;
                  IF NEW."ClientePersonaId" IS NOT NULL AND NOT EXISTS
                     (SELECT 1 FROM "ClientesPersonas" WHERE "Id"=NEW."ClientePersonaId" AND "NumeroCliente"=NEW."NumeroCliente") THEN
                    RAISE EXCEPTION 'La matricula no corresponde al beneficiario' USING ERRCODE='23514';
                  END IF;
                  RETURN NEW;
                END $$;
                CREATE TRIGGER pcp_beneficiarios_reserva BEFORE INSERT OR UPDATE OF "ClientePersonaId", "NumeroCliente"{{columnas}}
                ON "ParticipantesReserva" FOR EACH ROW EXECUTE FUNCTION pcp_proteger_beneficiarios_reserva();
                """;
        }
    }
}
