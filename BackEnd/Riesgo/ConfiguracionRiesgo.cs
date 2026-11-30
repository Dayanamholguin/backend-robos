namespace AppRobos.Backend.Riesgo;

// Parámetro general del sistema, editable en la base (por ejemplo, el radio de análisis por defecto).
public class ConfiguracionSistema
{
    public string Clave { get; set; } = string.Empty;

    public string Valor { get; set; } = string.Empty;
}

// Peso de un factor del riesgo. La suma de todos los pesos debe ser 100.
public class PesoRiesgo
{
    public string Factor { get; set; } = string.Empty;

    public int Peso { get; set; }
}

// Día festivo de Colombia. Se llena desde la API pública de festivos; la app solo lo lee.
public class DiaFestivo
{
    public DateOnly Fecha { get; set; }

    public string Nombre { get; set; } = string.Empty;
}

// Claves de la tabla ConfiguracionSistema usadas por el análisis de riesgo
public static class ClavesConfiguracion
{
    public const string RadioAnalisisPorDefectoMetros = "RadioAnalisisPorDefectoMetros";
    public const string UmbralConcentracionRiesgo = "UmbralConcentracionRiesgo";
}
