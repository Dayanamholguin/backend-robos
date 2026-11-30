using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarAlertasYDispositivos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AlertasCiudadanos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    LugarGuardadoId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReporteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Titulo = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Mensaje = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Latitud = table.Column<double>(type: "double precision", nullable: false),
                    Longitud = table.Column<double>(type: "double precision", nullable: false),
                    FechaHechos = table.Column<DateOnly>(type: "date", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Leida = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertasCiudadanos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AlertasCiudadanos_CuentasUsuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "CuentasUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AlertasCiudadanos_LugaresGuardados_LugarGuardadoId",
                        column: x => x.LugarGuardadoId,
                        principalTable: "LugaresGuardados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_AlertasCiudadanos_Reporte_ReporteId",
                        column: x => x.ReporteId,
                        principalTable: "Reporte",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DispositivosNotificacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Token = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Plataforma = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FechaRegistro = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FechaActualizacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DispositivosNotificacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DispositivosNotificacion_CuentasUsuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "CuentasUsuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlertasCiudadanos_LugarGuardadoId",
                table: "AlertasCiudadanos",
                column: "LugarGuardadoId");

            migrationBuilder.CreateIndex(
                name: "IX_AlertasCiudadanos_ReporteId_LugarGuardadoId",
                table: "AlertasCiudadanos",
                columns: new[] { "ReporteId", "LugarGuardadoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AlertasCiudadanos_UsuarioId_FechaCreacion",
                table: "AlertasCiudadanos",
                columns: new[] { "UsuarioId", "FechaCreacion" });

            migrationBuilder.CreateIndex(
                name: "IX_DispositivosNotificacion_Token",
                table: "DispositivosNotificacion",
                column: "Token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DispositivosNotificacion_UsuarioId",
                table: "DispositivosNotificacion",
                column: "UsuarioId");

            // Lugares que deben alertarse por un reporte enviado: el radio se mide en metros con geography.
            // Es SQL normal (SECURITY INVOKER): corre con el modo de sistema de quien la llama.
            migrationBuilder.Sql(@"
                CREATE OR REPLACE FUNCTION fn_lugares_con_alerta(p_reporte uuid)
                RETURNS SETOF ""LugaresGuardados"" LANGUAGE sql STABLE AS $$
                    SELECT l.*
                    FROM ""LugaresGuardados"" l
                    JOIN ""Reporte"" r ON r.""Id"" = p_reporte
                    WHERE l.""AlertasActivas"" = TRUE
                      AND r.""Ubicacion"" IS NOT NULL
                      AND ST_DWithin(
                            r.""Ubicacion"",
                            ST_SetSRID(ST_MakePoint(l.""Longitud"", l.""Latitud""), 4326)::geography,
                            l.""RadioMetros"")
                $$;");

            // Seguridad de filas: cada ciudadano solo ve y cambia sus dispositivos y alertas
            migrationBuilder.Sql(@"ALTER TABLE ""DispositivosNotificacion"" ENABLE ROW LEVEL SECURITY;");
            migrationBuilder.Sql(@"CREATE POLICY pol_DispositivosNotificacion_propio ON ""DispositivosNotificacion"" FOR ALL USING (fn_modo_sistema() OR ""UsuarioId"" = fn_usuario_actual()) WITH CHECK (fn_modo_sistema() OR ""UsuarioId"" = fn_usuario_actual());");

            migrationBuilder.Sql(@"ALTER TABLE ""AlertasCiudadanos"" ENABLE ROW LEVEL SECURITY;");
            migrationBuilder.Sql(@"CREATE POLICY pol_AlertasCiudadanos_propio ON ""AlertasCiudadanos"" FOR ALL USING (fn_modo_sistema() OR ""UsuarioId"" = fn_usuario_actual()) WITH CHECK (fn_modo_sistema() OR ""UsuarioId"" = fn_usuario_actual());");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS fn_lugares_con_alerta(uuid);");

            migrationBuilder.DropTable(
                name: "AlertasCiudadanos");

            migrationBuilder.DropTable(
                name: "DispositivosNotificacion");
        }
    }
}
