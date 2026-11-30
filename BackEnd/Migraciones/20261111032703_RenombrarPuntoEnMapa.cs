using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class RenombrarPuntoEnMapa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CatalogoOpciones",
                keyColumn: "Id",
                keyValue: 406,
                column: "Etiqueta",
                value: "Punto en mapa");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CatalogoOpciones",
                keyColumn: "Id",
                keyValue: 406,
                column: "Etiqueta",
                value: "Seleccionar punto en mapa");
        }
    }
}
