using AppRobos.Backend.Dtos;
using AppRobos.Backend.Lugares;
using AppRobos.Backend.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppRobos.Backend.Controladores;

// Lugares guardados del ciudadano para recibir alertas. Ruta base: /api/lugares.
// Cada endpoint trabaja solo con los lugares de la cuenta que tiene la sesión.
[ApiController]
[Route("api/lugares")]
[Authorize]
[Produces("application/json")]
public class LugaresController : ControllerBase
{
    private readonly ServicioLugares _lugares;

    public LugaresController(ServicioLugares lugares)
    {
        _lugares = lugares;
    }

    /// <summary>
    /// Lista los lugares guardados de la cuenta.
    /// </summary>
    /// <response code="200">Lista de lugares. Puede venir vacía.</response>
    /// <response code="401">Falta el token o no es válido.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LugarRespuestaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Listar(CancellationToken ct)
    {
        if (ObtenerUsuario() is not { } usuarioId)
        {
            return SinSesion();
        }

        return Ok(await _lugares.ListarAsync(usuarioId, ct));
    }

    /// <summary>
    /// Guarda un lugar nuevo.
    /// </summary>
    /// <response code="201">Lugar guardado.</response>
    /// <response code="400">Algún dato no es válido.</response>
    [HttpPost]
    [ProducesResponseType(typeof(LugarRespuestaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear([FromBody] LugarEntradaDto datos, CancellationToken ct)
    {
        if (ObtenerUsuario() is not { } usuarioId)
        {
            return SinSesion();
        }

        var resultado = await _lugares.CrearAsync(usuarioId, datos, ct);
        return resultado.Tipo == TipoResultadoLugar.Exito
            ? CreatedAtAction(nameof(Listar), resultado.Datos)
            : Responder(resultado);
    }

    /// <summary>
    /// Cambia los datos de un lugar guardado: nombre, categoría, ubicación, radio y alertas.
    /// </summary>
    /// <response code="200">Lugar actualizado.</response>
    /// <response code="400">Algún dato no es válido.</response>
    /// <response code="404">El lugar no existe o pertenece a otra cuenta.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(LugarRespuestaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(Guid id, [FromBody] LugarEntradaDto datos, CancellationToken ct)
    {
        if (ObtenerUsuario() is not { } usuarioId)
        {
            return SinSesion();
        }

        return Responder(await _lugares.ActualizarAsync(usuarioId, id, datos, ct));
    }

    /// <summary>
    /// Elimina un lugar guardado. Ya no genera alertas.
    /// </summary>
    /// <response code="204">Lugar eliminado.</response>
    /// <response code="404">El lugar no existe o pertenece a otra cuenta.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken ct)
    {
        if (ObtenerUsuario() is not { } usuarioId)
        {
            return SinSesion();
        }

        var resultado = await _lugares.EliminarAsync(usuarioId, id, ct);
        return resultado.Tipo == TipoResultadoLugar.Exito ? NoContent() : Responder(resultado);
    }

    private Guid? ObtenerUsuario() => User.ObtenerIdCuenta();

    private IActionResult SinSesion() =>
        Problem(title: "No autorizado", detail: "El token no identifica una cuenta válida.", statusCode: StatusCodes.Status401Unauthorized);

    private IActionResult Responder(ResultadoLugar resultado) => resultado.Tipo switch
    {
        TipoResultadoLugar.Exito => Ok(resultado.Datos),
        TipoResultadoLugar.Invalido => Problem(title: "Datos no válidos", detail: string.Join("\n", resultado.Mensajes), statusCode: StatusCodes.Status400BadRequest),
        _ => Problem(title: "No encontrado", detail: "El lugar no existe o no está disponible para esta cuenta.", statusCode: StatusCodes.Status404NotFound),
    };
}
