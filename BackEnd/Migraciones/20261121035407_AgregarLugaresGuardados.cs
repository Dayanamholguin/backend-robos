using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarLugaresGuardados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LugaresGuardados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Categoria = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Latitud = table.Column<double>(type: "double precision", nullable: false),
                    Longitud = table.Column<double>(type: "double precision", nullable: false),
                    RadioMetros = table.Column<int>(type: "integer", nullable: false),
                    AlertasActivas = table.Column<bool>(type: "boolean", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FechaActualizacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LugaresGuardados", x => x.Id);
                    table.CheckConstraint("CK_LugaresGuardados_Radio", "\"RadioMetros\" BETWEEN 100 AND 2000");
                    table.ForeignKey(
                        name: "FK_LugaresGuardados_CuentasUsuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "CuentasUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "CatalogoOpciones",
                columns: new[] { "Id", "Catalogo", "Codigo", "CuentaComoDato", "Etiqueta", "Habilitado", "Orden" },
                values: new object[,]
                {
                    { 1010, "CategoriaLugarGuardado", "CASA", true, "Casa", true, 1 },
                    { 1011, "CategoriaLugarGuardado", "TRABAJO", true, "Trabajo", true, 2 },
                    { 1012, "CategoriaLugarGuardado", "UNIVERSIDAD", true, "Universidad", true, 3 },
                    { 1013, "CategoriaLugarGuardado", "OTRO", true, "Otro", true, 4 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_LugaresGuardados_UsuarioId",
                table: "LugaresGuardados",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LugaresGuardados");

            migrationBuilder.DeleteData(
                table: "CatalogoOpciones",
                keyColumn: "Id",
                keyValue: 1010);

            migrationBuilder.DeleteData(
                table: "CatalogoOpciones",
                keyColumn: "Id",
                keyValue: 1011);

            migrationBuilder.DeleteData(
                table: "CatalogoOpciones",
                keyColumn: "Id",
                keyValue: 1012);

            migrationBuilder.DeleteData(
                table: "CatalogoOpciones",
                keyColumn: "Id",
                keyValue: 1013);
        }
    }
}
