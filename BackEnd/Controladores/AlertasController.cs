using AppRobos.Backend.Alertas;
using AppRobos.Backend.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppRobos.Backend.Controladores;

// Alertas que recibió el ciudadano por hurtos cerca de sus lugares guardados. Ruta base: /api/alertas.
[ApiController]
[Route("api/alertas")]
[Authorize]
[Produces("application/json")]
public class AlertasController : ControllerBase
{
    private readonly ServicioAlertas _alertas;

    public AlertasController(ServicioAlertas alertas)
    {
        _alertas = alertas;
    }

    /// <summary>
    /// Lista las alertas de la cuenta, de la más reciente a la más antigua. Puede venir vacía.
    /// </summary>
    /// <response code="200">Lista de alertas.</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AlertaRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        if (User.ObtenerIdCuenta() is not { } usuarioId)
        {
            return SinSesion();
        }

        var lista = await _alertas.ListarAsync(usuarioId, ct);
        return Ok(lista.Select(a => new AlertaRespuestaDto(
            a.Id, a.LugarGuardadoId, a.Titulo, a.Mensaje, a.Latitud, a.Longitud, a.FechaHechos, a.FechaCreacion, a.Leida,
            a.NombreLugar, a.RadioMetros, a.DistanciaMetros, a.LatitudLugar, a.LongitudLugar, a.CategoriasBien)).ToList());
    }

    /// <summary>
    /// Cuántas alertas de la cuenta todavía no se han leído.
    /// </summary>
    /// <response code="200">Cantidad de alertas sin leer.</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpGet("no-leidas")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ContarNoLeidas(CancellationToken ct)
    {
        if (User.ObtenerIdCuenta() is not { } usuarioId)
        {
            return SinSesion();
        }

        return Ok(new { cantidad = await _alertas.ContarNoLeidasAsync(usuarioId, ct) });
    }

    /// <summary>
    /// Marca todas las alertas de la cuenta como leídas.
    /// </summary>
    /// <response code="204">Alertas marcadas como leídas.</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpPost("marcar-leidas")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarcarLeidas(CancellationToken ct)
    {
        if (User.ObtenerIdCuenta() is not { } usuarioId)
        {
            return SinSesion();
        }

        await _alertas.MarcarLeidasAsync(usuarioId, ct);
        return NoContent();
    }

    private IActionResult SinSesion() =>
        Problem(title: "No autorizado", detail: "El token no identifica una cuenta válida.", statusCode: StatusCodes.Status401Unauthorized);
}

// Alerta tal como la ve la app
public sealed record AlertaRespuestaDto(
    Guid Id,
    Guid? LugarGuardadoId,
    string Titulo,
    string Mensaje,
    double Latitud,
    double Longitud,
    DateOnly? FechaHechos,
    DateTimeOffset FechaCreacion,
    bool Leida,
    string? NombreLugar,
    int? RadioMetros,
    int? DistanciaMetros,
    double? LatitudLugar,
    double? LongitudLugar,
    string? CategoriasBien);
