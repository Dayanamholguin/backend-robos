using System.ComponentModel.DataAnnotations;

namespace AppRobos.Backend.Dtos;

// Datos de un lugar guardado que envía la app al crear o editar.
public class LugarEntradaDto
{
    [Required(ErrorMessage = "El nombre del lugar es obligatorio.")]
    [StringLength(60, MinimumLength = 1, ErrorMessage = "El nombre del lugar debe tener entre 1 y 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La categoría del lugar es obligatoria.")]
    public string Categoria { get; set; } = string.Empty;

    [Range(-90, 90, ErrorMessage = "La latitud debe estar entre -90 y 90.")]
    public double Latitud { get; set; }

    [Range(-180, 180, ErrorMessage = "La longitud debe estar entre -180 y 180.")]
    public double Longitud { get; set; }

    [Range(100, 2000, ErrorMessage = "El radio de alerta debe estar entre 100 y 2000 metros.")]
    public int RadioMetros { get; set; }

    public bool AlertasActivas { get; set; }
}

// Lugar guardado tal como lo recibe la app.
public class LugarRespuestaDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public double Latitud { get; set; }
    public double Longitud { get; set; }
    public int RadioMetros { get; set; }
    public bool AlertasActivas { get; set; }
}
