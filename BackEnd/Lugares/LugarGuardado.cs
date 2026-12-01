namespace AppRobos.Backend.Lugares;

// Lugar que el ciudadano guarda para recibir alertas cerca de él (RF-005 a RF-008).
// Tabla: LugaresGuardados. Solo se guardan las coordenadas, no la precisión del GPS.
public class LugarGuardado
{
    public Guid Id { get; set; }

    // Cuenta dueña del lugar. Solo ella puede verlo, editarlo o eliminarlo.
    public Guid UsuarioId { get; set; }

    // Nombre que escribe el ciudadano (máximo 60 caracteres)
    public string Nombre { get; set; } = string.Empty;

    // Código de la categoría (catálogo CategoriaLugarGuardado)
    public string Categoria { get; set; } = string.Empty;

    public double Latitud { get; set; }
    public double Longitud { get; set; }

    // Radio de alerta en metros (entre 100 y 2000). Lo configura el ciudadano.
    public int RadioMetros { get; set; }

    // Si TRUE, los hurtos dentro del radio generan alerta para este lugar
    public bool AlertasActivas { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }
    public DateTimeOffset FechaActualizacion { get; set; }
}
