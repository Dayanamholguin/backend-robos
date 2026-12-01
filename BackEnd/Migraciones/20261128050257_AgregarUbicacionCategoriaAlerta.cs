using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarUbicacionCategoriaAlerta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CategoriasBien",
                table: "AlertasCiudadanos",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "LatitudLugar",
                table: "AlertasCiudadanos",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "LongitudLugar",
                table: "AlertasCiudadanos",
                type: "double precision",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CategoriasBien",
                table: "AlertasCiudadanos");

            migrationBuilder.DropColumn(
                name: "LatitudLugar",
                table: "AlertasCiudadanos");

            migrationBuilder.DropColumn(
                name: "LongitudLugar",
                table: "AlertasCiudadanos");
        }
    }
}
