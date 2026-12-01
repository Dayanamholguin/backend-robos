using AppRobos.Backend.Notificaciones;
using AppRobos.Backend.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppRobos.Backend.Controladores;

// Registro de los teléfonos para recibir notificaciones push. Ruta base: /api/notificaciones.
[ApiController]
[Route("api/notificaciones")]
[Authorize]
[Produces("application/json")]
public class NotificacionesController : ControllerBase
{
    private readonly ServicioDispositivos _dispositivos;

    public NotificacionesController(ServicioDispositivos dispositivos)
    {
        _dispositivos = dispositivos;
    }

    /// <summary>
    /// Registra el token de notificaciones de este teléfono para la cuenta con sesión.
    /// </summary>
    /// <response code="204">Token registrado.</response>
    /// <response code="400">El token no es válido.</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpPost("dispositivos")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RegistrarDispositivo([FromBody] DispositivoEntradaDto datos, CancellationToken ct)
    {
        if (User.ObtenerIdCuenta() is not { } usuarioId)
        {
            return Problem(title: "No autorizado", detail: "El token no identifica una cuenta válida.", statusCode: StatusCodes.Status401Unauthorized);
        }

        // Vencimiento de la sesión que hace la petición, tomado del propio token (claim "exp", en segundos Unix)
        var exp = User.FindFirst("exp")?.Value;
        if (!long.TryParse(exp, out var segundos))
        {
            return Problem(title: "No autorizado", detail: "El token no tiene fecha de vencimiento.", statusCode: StatusCodes.Status401Unauthorized);
        }
        var sesionExpiraEn = DateTimeOffset.FromUnixTimeSeconds(segundos);

        await _dispositivos.RegistrarAsync(usuarioId, datos.Token.Trim(), datos.Plataforma.Trim().ToLowerInvariant(), sesionExpiraEn, ct);
        return NoContent();
    }

    /// <summary>
    /// Quita el token del teléfono de la cuenta. Se usa al cerrar sesión.
    /// </summary>
    /// <response code="204">Token quitado (o ya no existía).</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpDelete("dispositivos")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> EliminarDispositivo([FromQuery] string token, CancellationToken ct)
    {
        if (User.ObtenerIdCuenta() is not { } usuarioId)
        {
            return Problem(title: "No autorizado", detail: "El token no identifica una cuenta válida.", statusCode: StatusCodes.Status401Unauthorized);
        }

        if (!string.IsNullOrWhiteSpace(token))
        {
            await _dispositivos.EliminarAsync(usuarioId, token.Trim(), ct);
        }
        return NoContent();
    }
}
