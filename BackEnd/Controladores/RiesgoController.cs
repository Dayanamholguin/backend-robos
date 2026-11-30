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
}
