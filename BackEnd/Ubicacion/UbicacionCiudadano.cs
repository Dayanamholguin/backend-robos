namespace AppRobos.Backend.Ubicacion;

// Última ubicación que la app envió de un ciudadano, mientras la tiene abierta.
// Solo se guarda una fila por ciudadano (la más reciente) y expira a las 2 horas: no hay historial.
public class UbicacionCiudadano
{
    // Ciudadano dueño de la ubicación (también es la clave)
    public Guid UsuarioId { get; set; }

    public double Latitud { get; set; }

    public double Longitud { get; set; }

    // Momento en que la app envió la ubicación
    public DateTimeOffset FechaActualizacion { get; set; }
}

// Reglas de vigencia de la ubicación actual. Son pequeñas y puras para poder probarlas.
public static class VigenciaUbicacion
{
    // Una ubicación enviada hace más de este tiempo ya no se usa para avisar ni se conserva
    public static readonly TimeSpan Duracion = TimeSpan.FromHours(2);

    // TRUE si la ubicación todavía sirve para avisar en este momento
    public static bool EsVigente(DateTimeOffset fechaActualizacion, DateTimeOffset ahora) =>
        ahora - fechaActualizacion <= Duracion;
}
