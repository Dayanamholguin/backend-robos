using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppRobos.Backend.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarRlsLugaresGuardados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Cada ciudadano solo ve, crea, edita y borra sus propios lugares.
            // El modo sistema (fn_modo_sistema) sigue igual que en las demás tablas protegidas.
            migrationBuilder.Sql(@"ALTER TABLE ""LugaresGuardados"" ENABLE ROW LEVEL SECURITY;");
            migrationBuilder.Sql(@"CREATE POLICY pol_LugaresGuardados_propio ON ""LugaresGuardados"" FOR ALL USING (fn_modo_sistema() OR ""UsuarioId"" = fn_usuario_actual()) WITH CHECK (fn_modo_sistema() OR ""UsuarioId"" = fn_usuario_actual());");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP POLICY IF EXISTS pol_LugaresGuardados_propio ON ""LugaresGuardados"";");
            migrationBuilder.Sql(@"ALTER TABLE ""LugaresGuardados"" DISABLE ROW LEVEL SECURITY;");
        }
    }
}
