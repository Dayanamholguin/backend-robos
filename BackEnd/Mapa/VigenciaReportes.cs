namespace AppRobos.Backend.Mapa;

// Vigencia de los reportes en la app: un reporte se muestra mientras su fecha de incidente tenga menos de
// AniosVigencia años. Pasado ese plazo deja de mostrarse en el mapa, el buffer y el análisis de riesgo,
// pero sigue guardado en la base de datos.
public static class VigenciaReportes
{
    public const int AniosVigencia = 2;

    // Fecha desde la que un reporte sigue vigente (incluida). Se compara con la fecha de envío del reporte.
    public static DateOnly FechaMinima(DateOnly hoy) => hoy.AddYears(-AniosVigencia);

    // Inicio del día de la fecha mínima en Colombia (UTC-5), convertido a UTC porque PostgreSQL
    // guarda la fecha de envío en timestamptz y Npgsql solo acepta desfase 0 para ese tipo.
    public static DateTimeOffset InicioVigencia(DateOnly hoy) =>
        new DateTimeOffset(FechaMinima(hoy).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(-5)).ToUniversalTime();

    // Fecha de hoy en Colombia (UTC-5), que es la que usa la app
    public static DateOnly HoyEnBogota()
    {
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Bogota");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zona));
    }
}
