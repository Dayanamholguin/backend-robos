namespace AppRobos.Backend.Alertas;

// Alerta que recibió un ciudadano por un hurto reportado cerca de uno de sus lugares guardados.
// Solo se guardan coordenadas del evento, sin datos de quien reportó ni de las personas involucradas.
public class AlertaCiudadano
{
    public Guid Id { get; set; }

    // Ciudadano que recibe la alerta
    public Guid UsuarioId { get; set; }

    // Lugar que activó la alerta. Si se elimina el lugar, la alerta se conserva.
    public Guid? LugarGuardadoId { get; set; }

    // Reporte enviado que originó la alerta
    public Guid ReporteId { get; set; }

    public string Titulo { get; set; } = string.Empty;

    public string Mensaje { get; set; } = string.Empty;

    // Ubicación aproximada del hurto
    public double Latitud { get; set; }

    public double Longitud { get; set; }

    // Fecha del hurto, según el reporte
    public DateOnly? FechaHechos { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }

    public bool Leida { get; set; }

    // Datos para mostrar en el detalle de la alerta
    public string? NombreLugar { get; set; }

    // Radio de alerta del lugar, en metros
    public int? RadioMetros { get; set; }

    // Distancia entre el lugar y el hurto, en metros
    public int? DistanciaMetros { get; set; }

    // Coordenadas del lugar guardado (centro del buffer de alerta)
    public double? LatitudLugar { get; set; }
    public double? LongitudLugar { get; set; }

    // Categorías de los bienes del reporte, separadas por coma (para los iconos del mapa)
    public string? CategoriasBien { get; set; }
}
