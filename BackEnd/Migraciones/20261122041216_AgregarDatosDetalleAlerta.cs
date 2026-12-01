using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarDatosDetalleAlerta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DistanciaMetros",
                table: "AlertasCiudadanos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreLugar",
                table: "AlertasCiudadanos",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RadioMetros",
                table: "AlertasCiudadanos",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DistanciaMetros",
                table: "AlertasCiudadanos");

            migrationBuilder.DropColumn(
                name: "NombreLugar",
                table: "AlertasCiudadanos");

            migrationBuilder.DropColumn(
                name: "RadioMetros",
                table: "AlertasCiudadanos");
        }
    }
}
