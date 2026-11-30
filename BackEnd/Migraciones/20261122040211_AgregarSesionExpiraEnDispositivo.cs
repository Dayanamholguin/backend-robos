using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarSesionExpiraEnDispositivo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SesionExpiraEn",
                table: "DispositivosNotificacion",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SesionExpiraEn",
                table: "DispositivosNotificacion");
        }
    }
}
