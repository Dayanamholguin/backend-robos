using AppRobos.Backend.Mapa;
using AppRobos.Backend.Riesgo;
using AppRobos.Backend.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppRobos.Backend.Controladores;

// Análisis de riesgo de una zona para una fecha y hora. Ruta base: /api/riesgo.
[ApiController]
[Route("api/riesgo")]
[Authorize]
[Produces("application/json")]
public class RiesgoController : ControllerBase
{
    private readonly ServicioRiesgo _riesgo;

    public RiesgoController(ServicioRiesgo riesgo)
    {
        _riesgo = riesgo;
    }

    /// <summary>
    /// Nivel de riesgo (0 a 100) de la zona alrededor del punto, para la fecha y hora elegidas.
    /// </summary>
    /// <remarks>
    /// Usa los robos vigentes (enviados hace menos de 2 años) dentro del radio. Sin fecha ni hora, usa el momento actual (hora de Colombia).
    /// </remarks>
    /// <response code="200">Riesgo calculado. Si no hay robos en la zona, el puntaje es 0 con un mensaje.</response>
    /// <response code="400">La ubicación, el radio, la fecha o la hora no son válidos.</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpGet]
    [ProducesResponseType(typeof(RiesgoRespuestaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Calcular(
        [FromQuery] double latitud,
        [FromQuery] double longitud,
        [FromQuery] int radioMetros = 500,
        [FromQuery] DateOnly? fecha = null,
        [FromQuery] TimeOnly? hora = null,
        CancellationToken ct = default)
    {
        if (User.ObtenerIdCuenta() is null)
        {
            return Problem(title: "No autorizado", detail: "El token no identifica una cuenta válida.", statusCode: StatusCodes.Status401Unauthorized);
        }

        if (latitud < -90 || latitud > 90 || longitud < -180 || longitud > 180)
        {
            return Problem(title: "Ubicación no válida", detail: "La latitud o la longitud no son válidas.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (radioMetros < 50 || radioMetros > 2000)
        {
            return Problem(title: "Radio no válido", detail: "El radio debe estar entre 50 y 2000 metros.", statusCode: StatusCodes.Status400BadRequest);
        }

        var ahora = VigenciaReportes.HoyEnBogota();
        var fechaElegida = fecha ?? ahora;
        var horaElegida = hora ?? TimeOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));

        return Ok(await _riesgo.CalcularAsync(latitud, longitud, radioMetros, fechaElegida, horaElegida, ct));
    }

    /// <summary>
    /// Compara el riesgo de dos zonas para la misma fecha y hora. Devuelve una descripción de por qué una es más peligrosa
    /// y una tabla con los indicadores de cada zona.
    /// </summary>
    /// <response code="200">Comparación calculada.</response>
    /// <response code="400">Alguna ubicación, el radio, la fecha o la hora no son válidas.</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpGet("comparar")]
    [ProducesResponseType(typeof(ComparacionRiesgoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Comparar([FromQuery] ParametrosComparacion p, CancellationToken ct)
    {
        if (User.ObtenerIdCuenta() is null)
        {
            return Problem(title: "No autorizado", detail: "El token no identifica una cuenta válida.", statusCode: StatusCodes.Status401Unauthorized);
        }

        if (!Coordenada(p.LatitudA, p.LongitudA) || !Coordenada(p.LatitudB, p.LongitudB))
        {
            return Problem(title: "Ubicación no válida", detail: "La latitud o la longitud de una zona no son válidas.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (p.RadioMetros < 50 || p.RadioMetros > 2000)
        {
            return Problem(title: "Radio no válido", detail: "El radio debe estar entre 50 y 2000 metros.", statusCode: StatusCodes.Status400BadRequest);
        }

        var ahora = VigenciaReportes.HoyEnBogota();
        var fecha = p.Fecha ?? ahora;
        var hora = p.Hora ?? TimeOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        var nombreA = string.IsNullOrWhiteSpace(p.NombreA) ? "Zona A" : p.NombreA.Trim();
        var nombreB = string.IsNullOrWhiteSpace(p.NombreB) ? "Zona B" : p.NombreB.Trim();

        return Ok(await _riesgo.CompararAsync(
            nombreA, p.LatitudA, p.LongitudA, nombreB, p.LatitudB, p.LongitudB, p.RadioMetros, fecha, hora, ct));
    }

    private static bool Coordenada(double latitud, double longitud) =>
        latitud >= -90 && latitud <= 90 && longitud >= -180 && longitud <= 180;
}

// Parámetros de la comparación de dos zonas
public class ParametrosComparacion
{
    public double LatitudA { get; set; }
    public double LongitudA { get; set; }
    public double LatitudB { get; set; }
    public double LongitudB { get; set; }
    public string? NombreA { get; set; }
    public string? NombreB { get; set; }
    public int RadioMetros { get; set; } = 500;
    public DateOnly? Fecha { get; set; }
    public TimeOnly? Hora { get; set; }
}
