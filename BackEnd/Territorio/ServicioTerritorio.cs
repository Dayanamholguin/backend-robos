using AppRobos.Backend.Datos;
using AppRobos.Backend.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AppRobos.Backend.Territorio;

// Consultas geográficas y de territorio: cobertura, municipios y barrios.
// Los valores que llegan del cliente siempre van como parámetros, nunca dentro del texto del SQL.
public class ServicioTerritorio
{
    private readonly ContextoAplicacion _contexto;
    private readonly IMemoryCache _cache;

    // Tiempo que una ubicación ya consultada se guarda en memoria. Los límites de barrios casi no cambian.
    private static readonly TimeSpan DuracionCache = TimeSpan.FromHours(6);

    public ServicioTerritorio(ContextoAplicacion contexto, IMemoryCache cache)
    {
        _contexto = contexto;
        _cache = cache;
    }

    // TRUE si la ubicación está dentro del área metropolitana (función fn_validar_cobertura).
    public Task<bool> UbicacionEnCoberturaAsync(double latitud, double longitud, CancellationToken ct) =>
        _contexto.Database.SqlQuery<bool>($"SELECT fn_validar_cobertura({latitud}, {longitud}) AS \"Value\"").SingleAsync(ct);

    // TRUE si el punto cae dentro del polígono del barrio indicado.
    public Task<bool> BarrioContieneUbicacionAsync(int barrioId, double latitud, double longitud, CancellationToken ct) =>
        _contexto.Database.SqlQuery<bool>($"""
            SELECT EXISTS (
                SELECT 1 FROM "TerritorioBarrios" b
                WHERE b."Id" = {barrioId}
                  AND ST_Contains(b."Geom", ST_SetSRID(ST_MakePoint({longitud}, {latitud}), 4326))
            ) AS "Value"
            """).SingleAsync(ct);

    // TRUE si el barrio existe y pertenece al municipio indicado.
    public Task<bool> BarrioPerteneceAMunicipioAsync(int barrioId, string municipioCodigo, CancellationToken ct) =>
        _contexto.TerritorioBarrios.AnyAsync(b => b.Id == barrioId && b.MunicipioCodigo == municipioCodigo, ct);

    // Municipio y barrio del punto del mapa. Devuelve null si el punto está fuera del área metropolitana.
    // Usa la caché en memoria: un punto ya consultado no vuelve a la base de datos durante DuracionCache.
    // La clave redondea a 4 decimales (unos 11 metros), así que un GPS que tiembla un poco sigue usando la misma respuesta.
    public async Task<UbicacionTerritorialRespuestaDto?> UbicarAsync(double latitud, double longitud, CancellationToken ct)
    {
        var clave = $"ubicacion:{Math.Round(latitud, 4):F4}:{Math.Round(longitud, 4):F4}";
        if (_cache.TryGetValue(clave, out UbicacionTerritorialRespuestaDto? enCache))
        {
            return enCache;
        }

        var respuesta = await UbicarEnBaseAsync(latitud, longitud, ct);
        _cache.Set(clave, respuesta, DuracionCache);
        return respuesta;
    }

    // Consulta la base de datos: cobertura, barrio y municipio del punto.
    private async Task<UbicacionTerritorialRespuestaDto?> UbicarEnBaseAsync(double latitud, double longitud, CancellationToken ct)
    {
        if (!await UbicacionEnCoberturaAsync(latitud, longitud, ct))
        {
            return null;
        }

        // ST_Covers incluye los bordes del polígono, así que un punto sobre el límite entre dos barrios cuenta
        var barrio = await _contexto.Database.SqlQuery<FilaBarrioUbicado>($"""
            SELECT b."Id" AS "BarrioId", b."Nombre" AS "BarrioNombre",
                   m."Codigo" AS "MunicipioCodigo", m."Nombre" AS "MunicipioNombre"
            FROM "TerritorioBarrios" b
            JOIN "TerritorioMunicipios" m ON m."Codigo" = b."MunicipioCodigo"
            WHERE ST_Covers(b."Geom", ST_SetSRID(ST_MakePoint({longitud}, {latitud}), 4326))
            LIMIT 1
            """).FirstOrDefaultAsync(ct);

        if (barrio is null)
        {
            return new UbicacionTerritorialRespuestaDto
            {
                Latitud = latitud,
                Longitud = longitud,
                Aviso = "La ubicación está en el área metropolitana, pero no tiene barrio cargado.",
            };
        }

        return new UbicacionTerritorialRespuestaDto
        {
            Latitud = latitud,
            Longitud = longitud,
            MunicipioCodigo = barrio.MunicipioCodigo,
            MunicipioNombre = barrio.MunicipioNombre,
            BarrioId = barrio.BarrioId,
            BarrioNombre = barrio.BarrioNombre,
        };
    }

    // Columnas que devuelve la consulta de barrio del punto. Va aparte porque SqlQuery exige todas las propiedades del tipo.
    private sealed class FilaBarrioUbicado
    {
        public int BarrioId { get; set; }
        public string BarrioNombre { get; set; } = string.Empty;
        public string MunicipioCodigo { get; set; } = string.Empty;
        public string MunicipioNombre { get; set; } = string.Empty;
    }

    // Barrios de todos los municipios del Valle de Aburrá. El texto de búsqueda filtra con ILIKE parametrizado.
    public async Task<IReadOnlyList<BarrioValleRespuestaDto>> BarriosValleAsync(string? busqueda, CancellationToken ct)
    {
        var consulta = _contexto.TerritorioBarrios.AsNoTracking().Include(b => b.Municipio).AsQueryable();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var patron = $"%{busqueda.Trim()}%";
            consulta = consulta.Where(b => EF.Functions.ILike(b.Nombre, patron));
        }

        var barrios = await consulta
            .OrderBy(b => b.Municipio!.Nombre)
            .ThenBy(b => b.Nombre)
            .Select(b => new BarrioValleRespuestaDto
            {
                Id = b.Id,
                Nombre = b.Nombre,
                MunicipioCodigo = b.MunicipioCodigo,
                MunicipioNombre = b.Municipio!.Nombre,
            })
            .Take(1500)
            .ToListAsync(ct);

        if (barrios.Count == 0)
        {
            return barrios;
        }

        // Punto interior de cada barrio, para que el mapa pueda moverse hasta él (consulta parametrizada)
        var ids = barrios.Select(b => b.Id).ToArray();
        var centros = await _contexto.Database.SqlQuery<CentroBarrioFila>(
                $"SELECT \"Id\", ST_Y(ST_PointOnSurface(\"Geom\")) AS \"Latitud\", ST_X(ST_PointOnSurface(\"Geom\")) AS \"Longitud\" FROM \"TerritorioBarrios\" WHERE \"Id\" = ANY({ids})")
            .ToListAsync(ct);
        var porId = centros.ToDictionary(c => c.Id);
        foreach (var barrio in barrios)
        {
            if (porId.TryGetValue(barrio.Id, out var centro))
            {
                barrio.Latitud = centro.Latitud;
                barrio.Longitud = centro.Longitud;
            }
        }
        return barrios;
    }

    // Polígono del área metropolitana en GeoJSON, para que el mapa solo permita elegir puntos dentro de él.
    public Task<string?> CoberturaGeoJsonAsync(CancellationToken ct) =>
        _contexto.Database.SqlQuery<string?>($"SELECT ST_AsGeoJSON(\"Geom\") AS \"Value\" FROM \"CoberturaMetropolitana\" LIMIT 1")
            .FirstOrDefaultAsync(ct);

    // Municipios que el ciudadano puede elegir.
    public async Task<IReadOnlyList<OpcionCatalogoRespuestaDto>> MunicipiosAsync(CancellationToken ct)
    {
        var municipios = await _contexto.TerritorioMunicipios
            .AsNoTracking()
            .OrderBy(m => m.Nombre)
            .ToListAsync(ct);

        return municipios
            .Select((m, indice) => new OpcionCatalogoRespuestaDto { Codigo = m.Codigo, Etiqueta = m.Nombre, Orden = indice + 1 })
            .ToList();
    }

    // Barrios o sectores de un municipio. El texto de búsqueda filtra con ILIKE parametrizado.
    public async Task<IReadOnlyList<BarrioRespuestaDto>> BarriosAsync(string municipioCodigo, string? busqueda, CancellationToken ct)
    {
        var consulta = _contexto.TerritorioBarrios
            .AsNoTracking()
            .Where(b => b.MunicipioCodigo == municipioCodigo);

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var patron = $"%{busqueda.Trim()}%";
            consulta = consulta.Where(b => EF.Functions.ILike(b.Nombre, patron));
        }

        return await consulta
            .OrderBy(b => b.Nombre)
            .Select(b => new BarrioRespuestaDto { Id = b.Id, Nombre = b.Nombre, MunicipioCodigo = b.MunicipioCodigo })
            .Take(200)
            .ToListAsync(ct);
    }
}

// Centro de un barrio, leído de la base (ST_PointOnSurface garantiza que el punto cae dentro del barrio)
public sealed record CentroBarrioFila(int Id, double Latitud, double Longitud);
