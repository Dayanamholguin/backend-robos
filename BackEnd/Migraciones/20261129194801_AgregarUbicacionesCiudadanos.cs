using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarUbicacionesCiudadanos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UbicacionesCiudadanos",
                columns: table => new
                {
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Latitud = table.Column<double>(type: "double precision", nullable: false),
                    Longitud = table.Column<double>(type: "double precision", nullable: false),
                    FechaActualizacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UbicacionesCiudadanos", x => x.UsuarioId);
                    table.ForeignKey(
                        name: "FK_UbicacionesCiudadanos_CuentasUsuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "CuentasUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UbicacionesCiudadanos_FechaActualizacion",
                table: "UbicacionesCiudadanos",
                column: "FechaActualizacion");

            // Seguridad de filas: cada ciudadano solo ve y escribe su propia ubicación (igual que los lugares guardados)
            migrationBuilder.Sql(@"ALTER TABLE ""UbicacionesCiudadanos"" ENABLE ROW LEVEL SECURITY;");
            migrationBuilder.Sql(@"CREATE POLICY pol_UbicacionesCiudadanos_propio ON ""UbicacionesCiudadanos"" FOR ALL USING (fn_modo_sistema() OR ""UsuarioId"" = fn_usuario_actual()) WITH CHECK (fn_modo_sistema() OR ""UsuarioId"" = fn_usuario_actual());");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP POLICY IF EXISTS pol_UbicacionesCiudadanos_propio ON ""UbicacionesCiudadanos"";");
            migrationBuilder.DropTable(
                name: "UbicacionesCiudadanos");
        }
    }
}
