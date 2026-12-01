using AppRobos.Backend.Estadisticas;
using AppRobos.Backend.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppRobos.Backend.Controladores;

// Estadísticas de los robos vigentes para la app. Ruta base: /api/estadisticas.
[ApiController]
[Route("api/estadisticas")]
[Authorize]
[Produces("application/json")]
public class EstadisticasController : ControllerBase
{
    private readonly ServicioEstadisticas _estadisticas;

    public EstadisticasController(ServicioEstadisticas estadisticas)
    {
        _estadisticas = estadisticas;
    }

    /// <summary>
    /// Resumen del último mes (30 días) frente al mes anterior: reportes, línea de tiempo, horas, días de la semana,
    /// modalidades, uso de arma, barrios con más reportes y conclusiones.
    /// </summary>
    /// <response code="200">Resumen calculado. Si no hay robos, los conteos vienen en cero.</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpGet("resumen")]
    [ProducesResponseType(typeof(ResumenCompletoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Resumen(CancellationToken ct = default)
    {
        if (User.ObtenerIdCuenta() is null)
        {
            return Problem(title: "No autorizado", detail: "El token no identifica una cuenta válida.", statusCode: StatusCodes.Status401Unauthorized);
        }

        return Ok(await _estadisticas.ResumenAsync(ct));
    }

}
