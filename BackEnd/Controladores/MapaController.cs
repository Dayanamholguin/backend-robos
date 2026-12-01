using AppRobos.Backend.Catalogos;
using AppRobos.Backend.Mapa;
using AppRobos.Backend.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppRobos.Backend.Controladores;

// Filtros de la consulta de robos. Se leen de la URL (minLatitud, maxLatitud, categoria, desde, hasta...).
public sealed record ParametrosRobosMapa(
    double MinLatitud,
    double MaxLatitud,
    double MinLongitud,
    double MaxLongitud,
    string? Categoria,
    DateOnly? Desde,
    DateOnly? Hasta);

// Robos consumados enviados para el mapa de la app. Ruta base: /api/mapa.
[ApiController]
[Route("api/mapa")]
[Authorize]
[Produces("application/json")]
public class MapaController : ControllerBase
{
    private readonly ServicioMapaRobos _mapaRobos;
    private readonly VersionMapaRobos _version;
    private readonly ServicioOpcionesFormulario _opciones;

    public MapaController(ServicioMapaRobos mapaRobos, VersionMapaRobos version, ServicioOpcionesFormulario opciones)
    {
        _mapaRobos = mapaRobos;
        _version = version;
        _opciones = opciones;
    }

    /// <summary>
    /// Robos consumados dentro del área visible, con filtro opcional por categoría del bien y rango de fechas.
    /// </summary>
    /// <remarks>
    /// Envía la cabecera ETag con la versión de los robos. Si el teléfono manda If-None-Match con la misma versión,
    /// responde 304 sin consultar la base: su copia sigue vigente.
    /// </remarks>
    /// <response code="200">Puntos de robo. Puede venir vacía.</response>
    /// <response code="304">La copia del teléfono sigue vigente (misma versión).</response>
    /// <response code="400">El área no es válida.</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpGet("robos")]
    [ProducesResponseType(typeof(IReadOnlyList<PuntoRoboDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Robos(
        [FromQuery] ParametrosRobosMapa parametros,
        [FromHeader(Name = "If-None-Match")] string? ifNoneMatch,
        CancellationToken ct)
    {
        var (minLatitud, maxLatitud, minLongitud, maxLongitud, categoria, desde, hasta) = parametros;

        if (User.ObtenerIdCuenta() is null)
        {
            return Problem(title: "No autorizado", detail: "El token no identifica una cuenta válida.", statusCode: StatusCodes.Status401Unauthorized);
        }

        if (minLatitud > maxLatitud || minLongitud > maxLongitud
            || minLatitud < -90 || maxLatitud > 90 || minLongitud < -180 || maxLongitud > 180)
        {
            return Problem(title: "Área no válida", detail: "El área del mapa no es válida.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (desde is not null && hasta is not null && desde > hasta)
        {
            return Problem(title: "Fechas no válidas", detail: "La fecha inicial es posterior a la final.", statusCode: StatusCodes.Status400BadRequest);
        }

        // Características del hecho (por ejemplo, condicionClima=LLUVIA_FUERTE,NUBLADO). Cada código debe existir en su catálogo.
        var opcionesCatalogo = await _opciones.CargarAsync(ct);
        var caracteristicas = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var caracteristica in CaracteristicasMapa.Todas)
        {
            var texto = Request.Query[caracteristica.Parametro].ToString();
            if (string.IsNullOrWhiteSpace(texto))
            {
                continue;
            }

            var codigos = texto.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct()
                .ToList();
            if (codigos.Count > CaracteristicasMapa.MaximoCodigosPorCaracteristica
                || codigos.Any(codigo => !opcionesCatalogo.Existe(caracteristica.Catalogo, codigo)))
            {
                return Problem(title: "Característica no válida", detail: $"Una opción de {caracteristica.Parametro} no es válida.", statusCode: StatusCodes.Status400BadRequest);
            }

            caracteristicas[caracteristica.Campo] = codigos;
        }

        // La versión se lee antes de consultar: si llega un reporte durante la consulta, el teléfono
        // revalida en la siguiente petición y recibe los datos nuevos.
        var version = _version.Valor;
        var etiqueta = RevalidacionMapa.EtiquetaVersion(version);
        Response.Headers["ETag"] = etiqueta;
        // El teléfono siempre debe revalidar antes de usar su copia
        Response.Headers["Cache-Control"] = "private, no-cache";

        if (RevalidacionMapa.CoincideConVersion(ifNoneMatch, version))
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        var filtro = new FiltroRobos(minLatitud, maxLatitud, minLongitud, maxLongitud, categoria?.Trim(), desde, hasta, caracteristicas);
        return Ok(await _mapaRobos.ConsultarAsync(filtro, ct));
    }

    /// <summary>
    /// Robos vigentes dentro de un radio alrededor de un punto, del más cercano al más lejano.
    /// Con "dias" se limita a los enviados en los últimos N días (por ejemplo, 30 para "Reportes recientes cerca").
    /// </summary>
    /// <response code="200">Robos cercanos. Puede venir vacía.</response>
    /// <response code="400">La ubicación, el radio o los días no son válidos.</response>
    /// <response code="401">Falta el token de sesión o no es válido.</response>
    [HttpGet("cercanos")]
    [ProducesResponseType(typeof(IReadOnlyList<RoboCercanoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Cercanos(
        [FromQuery] double latitud,
        [FromQuery] double longitud,
        [FromQuery] int radioMetros = 500,
        [FromQuery] int? dias = null,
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

        if (dias is not null && (dias < 1 || dias > 730))
        {
            return Problem(title: "Días no válidos", detail: "Los días deben estar entre 1 y 730.", statusCode: StatusCodes.Status400BadRequest);
        }

        return Ok(await _mapaRobos.CercanosAsync(latitud, longitud, radioMetros, dias, ct));
    }
}
