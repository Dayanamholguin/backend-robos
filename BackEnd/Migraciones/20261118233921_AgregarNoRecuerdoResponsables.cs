using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarNoRecuerdoResponsables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "CatalogoOpciones",
                columns: new[] { "Id", "Catalogo", "Codigo", "CuentaComoDato", "Etiqueta", "Habilitado", "Orden" },
                values: new object[] { 1002, "CantidadResponsables", "NO_RECUERDA", false, "No recuerdo", true, 6 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CatalogoOpciones",
                keyColumn: "Id",
                keyValue: 1002);
        }
    }
}
