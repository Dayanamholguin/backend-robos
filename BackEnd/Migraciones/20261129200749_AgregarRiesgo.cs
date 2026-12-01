using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarRiesgo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionSistema",
                columns: table => new
                {
                    Clave = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Valor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionSistema", x => x.Clave);
                });

            migrationBuilder.CreateTable(
                name: "DiasFestivos",
                columns: table => new
                {
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiasFestivos", x => x.Fecha);
                });

            migrationBuilder.CreateTable(
                name: "PesosRiesgo",
                columns: table => new
                {
                    Factor = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Peso = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PesosRiesgo", x => x.Factor);
                    table.CheckConstraint("CK_PesosRiesgo_Peso", "\"Peso\" BETWEEN 0 AND 100");
                });
            // Valores iniciales confirmados (requisitos 1.5 y 1.6.1). Se pueden cambiar directo en la base.
            migrationBuilder.Sql(@"INSERT INTO ""ConfiguracionSistema"" (""Clave"", ""Valor"") VALUES ('RadioAnalisisPorDefectoMetros', '500'), ('UmbralConcentracionRiesgo', '10') ON CONFLICT (""Clave"") DO NOTHING;");
            migrationBuilder.Sql(@"INSERT INTO ""PesosRiesgo"" (""Factor"", ""Peso"") VALUES ('Concentracion', 30), ('Horario', 20), ('DiaSemana', 10), ('Modalidad', 10), ('UsoArma', 5), ('TipoZona', 5), ('Iluminacion', 5), ('Afluencia', 5), ('Clima', 5), ('Festividad', 5) ON CONFLICT (""Factor"") DO NOTHING;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DELETE FROM ""PesosRiesgo""; DELETE FROM ""ConfiguracionSistema"";");
            migrationBuilder.DropTable(
                name: "ConfiguracionSistema");

            migrationBuilder.DropTable(
                name: "DiasFestivos");

            migrationBuilder.DropTable(
                name: "PesosRiesgo");
        }
    }
}
