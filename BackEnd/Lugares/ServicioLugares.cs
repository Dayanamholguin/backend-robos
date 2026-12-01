using AppRobos.Backend.Datos;
using AppRobos.Backend.Dtos;
using AppRobos.Backend.Servicios;
using Microsoft.EntityFrameworkCore;

namespace AppRobos.Backend.Lugares;

// Alta, consulta, edición y baja de los lugares guardados del ciudadano (RF-005 a RF-008).
// Cada operación trabaja solo con los lugares de la cuenta que tiene la sesión.
public class ServicioLugares
{
    // Catálogo de categorías de lugar guardado (CatalogoOpciones)
    private const string CatalogoCategoria = "CategoriaLugarGuardado";

    private readonly ContextoAplicacion _contexto;
    private readonly ServicioCatalogos _catalogos;
    private readonly TimeProvider _reloj;

    public ServicioLugares(ContextoAplicacion contexto, ServicioCatalogos catalogos, TimeProvider reloj)
    {
        _contexto = contexto;
        _catalogos = catalogos;
        _reloj = reloj;
    }

    // Lugares de la cuenta, del más antiguo al más reciente
    public async Task<IReadOnlyList<LugarRespuestaDto>> ListarAsync(Guid usuarioId, CancellationToken ct)
    {
        var lugares = await _contexto.LugaresGuardados
            .AsNoTracking()
            .Where(l => l.UsuarioId == usuarioId)
            .OrderBy(l => l.FechaCreacion)
            .ToListAsync(ct);

        return lugares.Select(Mapear).ToList();
    }

    public async Task<ResultadoLugar> CrearAsync(Guid usuarioId, LugarEntradaDto datos, CancellationToken ct)
    {
        var errores = await ValidarAsync(datos, ct);
        if (errores.Count > 0)
        {
            return ResultadoLugar.Invalido(errores);
        }

        var ahora = _reloj.GetUtcNow();
        var lugar = new LugarGuardado
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            FechaCreacion = ahora,
        };
        Aplicar(datos, lugar, ahora);

        _contexto.LugaresGuardados.Add(lugar);
        await _contexto.SaveChangesAsync(ct);

        return ResultadoLugar.Exito(Mapear(lugar));
    }

    public async Task<ResultadoLugar> ActualizarAsync(Guid usuarioId, Guid id, LugarEntradaDto datos, CancellationToken ct)
    {
        var lugar = await _contexto.LugaresGuardados.FirstOrDefaultAsync(l => l.Id == id && l.UsuarioId == usuarioId, ct);
        if (lugar is null)
        {
            return ResultadoLugar.NoEncontrado();
        }

        var errores = await ValidarAsync(datos, ct);
        if (errores.Count > 0)
        {
            return ResultadoLugar.Invalido(errores);
        }

        Aplicar(datos, lugar, _reloj.GetUtcNow());
        await _contexto.SaveChangesAsync(ct);

        return ResultadoLugar.Exito(Mapear(lugar));
    }

    public async Task<ResultadoLugar> EliminarAsync(Guid usuarioId, Guid id, CancellationToken ct)
    {
        var lugar = await _contexto.LugaresGuardados.FirstOrDefaultAsync(l => l.Id == id && l.UsuarioId == usuarioId, ct);
        if (lugar is null)
        {
            return ResultadoLugar.NoEncontrado();
        }

        _contexto.LugaresGuardados.Remove(lugar);
        await _contexto.SaveChangesAsync(ct);

        return ResultadoLugar.Exito(null);
    }

    // La categoría debe estar habilitada en la base de datos
    private async Task<List<string>> ValidarAsync(LugarEntradaDto datos, CancellationToken ct)
    {
        var errores = new List<string>();
        if (!await _catalogos.CodigoHabilitadoAsync(CatalogoCategoria, datos.Categoria))
        {
            errores.Add("La categoría del lugar no es válida.");
        }
        return errores;
    }

    private static void Aplicar(LugarEntradaDto datos, LugarGuardado lugar, DateTimeOffset ahora)
    {
        lugar.Nombre = datos.Nombre.Trim();
        lugar.Categoria = datos.Categoria;
        lugar.Latitud = datos.Latitud;
        lugar.Longitud = datos.Longitud;
        lugar.RadioMetros = datos.RadioMetros;
        lugar.AlertasActivas = datos.AlertasActivas;
        lugar.FechaActualizacion = ahora;
    }

    private static LugarRespuestaDto Mapear(LugarGuardado lugar) => new()
    {
        Id = lugar.Id,
        Nombre = lugar.Nombre,
        Categoria = lugar.Categoria,
        Latitud = lugar.Latitud,
        Longitud = lugar.Longitud,
        RadioMetros = lugar.RadioMetros,
        AlertasActivas = lugar.AlertasActivas,
    };
}

// Tipo de resultado de una operación sobre lugares
public enum TipoResultadoLugar { Exito, NoEncontrado, Invalido }

// Resultado de una operación sobre lugares. El controlador lo traduce a HTTP.
public sealed record ResultadoLugar(TipoResultadoLugar Tipo, LugarRespuestaDto? Datos, IReadOnlyList<string> Mensajes)
{
    public static ResultadoLugar Exito(LugarRespuestaDto? datos) => new(TipoResultadoLugar.Exito, datos, []);
    public static ResultadoLugar NoEncontrado() => new(TipoResultadoLugar.NoEncontrado, null, []);
    public static ResultadoLugar Invalido(IEnumerable<string> mensajes) => new(TipoResultadoLugar.Invalido, null, mensajes.ToList());
}
