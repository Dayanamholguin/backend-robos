using AppRobos.Backend.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppRobos.Backend.Ubicacion;

// Ubicación actual del ciudadano, para avisarle de los reportes cercanos. Ruta base: /api/ubicacion.
[ApiController]
[Route("api/ubicacion")]
[Authorize]
public class UbicacionController : ControllerBase
{
    private readonly ServicioUbicacion _servicio;

    public UbicacionController(ServicioUbicacion servicio)
    {
        _servicio = servicio;
    }

    /// <summary>
    /// Envía la ubicación actual. Reemplaza la anterior; expira a las 2 horas.
    /// </summary>
    /// <response code="204">Ubicación guardada.</response>
    /// <response code="400">La latitud o la longitud no son válidas.</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Guardar([FromBody] UbicacionEntradaDto datos, CancellationToken ct)
    {
        if (User.ObtenerIdCuenta() is not { } usuarioId)
        {
            return Problem(title: "No autorizado", detail: "El token no identifica una cuenta válida.", statusCode: StatusCodes.Status401Unauthorized);
        }

        if (datos.Latitud < -90 || datos.Latitud > 90 || datos.Longitud < -180 || datos.Longitud > 180)
        {
            return Problem(title: "Ubicación no válida", detail: "La latitud o la longitud no son válidas.", statusCode: StatusCodes.Status400BadRequest);
        }

        await _servicio.GuardarAsync(usuarioId, datos.Latitud, datos.Longitud, ct);
        return NoContent();
    }

    /// <summary>
    /// Borra la ubicación guardada del ciudadano, por ejemplo al cerrar sesión.
    /// </summary>
    /// <response code="204">Ubicación borrada (o no había ninguna).</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Eliminar(CancellationToken ct)
    {
        if (User.ObtenerIdCuenta() is not { } usuarioId)
        {
            return Problem(title: "No autorizado", detail: "El token no identifica una cuenta válida.", statusCode: StatusCodes.Status401Unauthorized);
        }

        await _servicio.EliminarAsync(usuarioId, ct);
        return NoContent();
    }
}

// Ubicación que envía la app
public class UbicacionEntradaDto
{
    public double Latitud { get; set; }
    public double Longitud { get; set; }
}
