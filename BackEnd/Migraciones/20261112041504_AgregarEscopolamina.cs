using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarEscopolamina : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "CatalogoOpciones",
                columns: new[] { "Id", "Catalogo", "Codigo", "CuentaComoDato", "Etiqueta", "Habilitado", "Orden" },
                values: new object[] { 1001, "ModalidadPercibida", "SUSTANCIA_ESCOPOLAMINA", true, "Sustancia suministrada (escopolamina)", true, 12 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "CatalogoOpciones",
                keyColumn: "Id",
                keyValue: 1001);
        }
    }
}
