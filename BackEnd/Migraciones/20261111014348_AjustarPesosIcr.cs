using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AjustarPesosIcr : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CriteriosIcr",
                keyColumn: "Codigo",
                keyValue: "DENUNCIA",
                column: "Peso",
                value: 15m);

            migrationBuilder.UpdateData(
                table: "CriteriosIcr",
                keyColumn: "Codigo",
                keyValue: "TIEMPO",
                column: "Peso",
                value: 25m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "CriteriosIcr",
                keyColumn: "Codigo",
                keyValue: "DENUNCIA",
                column: "Peso",
                value: 10m);

            migrationBuilder.UpdateData(
                table: "CriteriosIcr",
                keyColumn: "Codigo",
                keyValue: "TIEMPO",
                column: "Peso",
                value: 30m);
        }
    }
}
