using AppRobos.Backend.Datos;
using AppRobos.Backend.Mapa;
using AppRobos.Backend.Reportes;
using AppRobos.Backend.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace AppRobos.Backend.Estadisticas;

// Resumen del último mes y los barrios con más reportes
public sealed record ResumenCompletoDto(ResumenEstadisticasDto Resumen, IReadOnlyList<BarrioConReportesDto> BarriosTop);

// Barrio con su número de robos vigentes enviados y su punto interior (para centrar el mapa en él).
public sealed record BarrioConReportesDto(
    int Id,
    string Nombre,
    string Municipio,
    int Reportes,
    double? Latitud,
    double? Longitud);

// Estadísticas de los robos vigentes (enviados hace menos de 2 años)
public class ServicioEstadisticas
{
    private const string TipoRoboConsumado = "ROBO_CONSUMADO";

    private readonly ContextoAplicacion _contexto;
    private readonly ContextoSesionBaseDatos _sesionBd;

    public ServicioEstadisticas(ContextoAplicacion contexto, ContextoSesionBaseDatos sesionBd)
    {
        _contexto = contexto;
        _sesionBd = sesionBd;
    }

    // Resumen del último mes frente al anterior: se calcula en C# a partir de los robos vigentes
    public async Task<ResumenCompletoDto> ResumenAsync(CancellationToken ct)
    {
        _sesionBd.ActivarModoSistema();

        var hoy = VigenciaReportes.HoyEnBogota();
        var inicioVigencia = VigenciaReportes.InicioVigencia(hoy);
        var inicioDatos = hoy.AddDays(-(2 * CalculoEstadisticas.DiasPorPeriodo - 1));

        var filas = await _contexto.Reportes
            .AsNoTracking()
            .Where(r => r.EstadoReporte == EstadosReporte.Enviado
                && r.TipoIncidente == TipoRoboConsumado
                && r.FechaEnvio >= inicioVigencia
                && r.FechaIncidente != null && r.FechaIncidente >= inicioDatos)
            .Select(r => new
            {
                r.FechaIncidente,
                r.HoraIncidente,
                r.ModalidadPercibida,
                r.UsoArma,
                r.BarrioId,
            })
            .ToListAsync(ct);

        var robos = filas
            .Select(f => new RoboEstadistico(f.FechaIncidente!.Value, f.HoraIncidente, f.ModalidadPercibida, f.UsoArma, f.BarrioId))
            .ToList();

        var etiquetas = await _contexto.CatalogosOpciones
            .AsNoTracking()
            .Where(c => c.Catalogo == "ModalidadPercibida")
            .Select(c => new { c.Codigo, c.Etiqueta })
            .ToListAsync(ct);
        var etiquetasModalidad = etiquetas
            .GroupBy(e => e.Codigo)
            .ToDictionary(g => g.Key, g => g.First().Etiqueta);

        var (resumen, top) = CalculoEstadisticas.Calcular(robos, hoy, etiquetasModalidad);

        // Nombre y punto de cada uno de los barrios con más reportes
        var barrios = await NombresYCentrosAsync(top.Select(b => b.BarrioId).ToArray(), ct);
        var barriosTop = top
            .Where(b => barrios.ContainsKey(b.BarrioId))
            .Select(b => new BarrioConReportesDto(
                b.BarrioId,
                barrios[b.BarrioId].Nombre,
                barrios[b.BarrioId].Municipio,
                b.Total,
                barrios[b.BarrioId].Latitud,
                barrios[b.BarrioId].Longitud))
            .ToList();

        return new ResumenCompletoDto(resumen, barriosTop);
    }

    // Nombre, municipio y punto interior de un conjunto de barrios
    private async Task<Dictionary<int, (string Nombre, string Municipio, double? Latitud, double? Longitud)>> NombresYCentrosAsync(
        int[] ids, CancellationToken ct)
    {
        if (ids.Length == 0)
        {
            return [];
        }

        var nombres = await _contexto.TerritorioBarrios
            .AsNoTracking()
            .Include(b => b.Municipio)
            .Where(b => ids.Contains(b.Id))
            .Select(b => new { b.Id, b.Nombre, Municipio = b.Municipio!.Nombre })
            .ToListAsync(ct);
        var centros = await _contexto.Database.SqlQuery<CentroBarrio>(
                $"SELECT \"Id\", ST_Y(ST_PointOnSurface(\"Geom\")) AS \"Latitud\", ST_X(ST_PointOnSurface(\"Geom\")) AS \"Longitud\" FROM \"TerritorioBarrios\" WHERE \"Id\" = ANY({ids})")
            .ToListAsync(ct);
        var porId = centros.ToDictionary(c => c.Id);

        return nombres.ToDictionary(
            n => n.Id,
            n => (n.Nombre, n.Municipio,
                porId.TryGetValue(n.Id, out var c) ? (double?)c.Latitud : null,
                porId.TryGetValue(n.Id, out var c2) ? (double?)c2.Longitud : null));
    }

    private sealed record CentroBarrio(int Id, double Latitud, double Longitud);
}
