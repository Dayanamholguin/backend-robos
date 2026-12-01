namespace AppRobos.Backend.Mapa;

// Etiqueta de versión para revalidar las consultas del mapa en el teléfono.
// La versión sube cada vez que se envía un reporte, así el teléfono sabe si su copia sigue vigente.
public static class RevalidacionMapa
{
    // Etiqueta que se envía en la cabecera ETag, por ejemplo "v12" (con comillas, como exige HTTP)
    public static string EtiquetaVersion(long version) => $"\"v{version}\"";

    // TRUE si la cabecera If-None-Match trae la versión actual (puede venir una lista o una etiqueta débil W/)
    public static bool CoincideConVersion(string? cabeceraIfNoneMatch, long version)
    {
        if (string.IsNullOrWhiteSpace(cabeceraIfNoneMatch))
        {
            return false;
        }

        var actual = EtiquetaVersion(version);
        return cabeceraIfNoneMatch
            .Split(',')
            .Select(etiqueta => etiqueta.Trim())
            .Select(etiqueta => etiqueta.StartsWith("W/", StringComparison.Ordinal) ? etiqueta[2..] : etiqueta)
            .Any(etiqueta => etiqueta == actual);
    }
}
