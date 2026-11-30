using AppRobos.Backend.Catalogos;
using AppRobos.Backend.Datos;
using AppRobos.Backend.Reportes;
using AppRobos.Backend.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AppRobos.Backend.Mapa;

// Número de versión de los robos del mapa. Cada reporte enviado la sube, así las consultas
// guardadas en caché dejan de valer y el reporte nuevo aparece en la siguiente consulta.
public class VersionMapaRobos
{
    private long _version;

    // Arranca con la hora del proceso (no en 0), para que un reinicio de la API no repita una versión
    // que el teléfono ya tenga guardada y así no reciba un 304 con datos viejos.
    public VersionMapaRobos()
    {
        _version = DateTime.UtcNow.Ticks;
    }

    public long Valor => Interlocked.Read(ref _version);

    public void Incrementar() => Interlocked.Increment(ref _version);
}

// Robos consumados enviados, con su ubicación, categorías de bien y una descripción breve del hecho.
// No devuelve datos personales: coordenadas, fecha, hora, categorías, resultado y descripción.
public class ServicioMapaRobos
{
    // Tipo de incidente que se muestra en el mapa
    private const string TipoRoboConsumado = "ROBO_CONSUMADO";

    // Máximo de puntos por consulta, para no sobrecargar el teléfono
    private const int MaximoPuntos = 500;

    // Tiempo que una consulta queda guardada en la API
    private static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(30);

    private readonly ContextoAplicacion _contexto;
    private readonly IMemoryCache _cache;
    private readonly VersionMapaRobos _version;
    private readonly ContextoSesionBaseDatos _sesionBd;
    private readonly ServicioOpcionesFormulario _opciones;

    public ServicioMapaRobos(
        ContextoAplicacion contexto,
        IMemoryCache cache,
        VersionMapaRobos version,
        ContextoSesionBaseDatos sesionBd,
        ServicioOpcionesFormulario opciones)
    {
        _contexto = contexto;
        _cache = cache;
        _version = version;
        _sesionBd = sesionBd;
        _opciones = opciones;
    }

    public async Task<IReadOnlyList<PuntoRoboDto>> ConsultarAsync(FiltroRobos filtro, CancellationToken ct)
    {
        // La clave incluye la versión: cuando llega un reporte nuevo, la clave cambia y se consulta de nuevo
        // Las características van ordenadas para que el mismo filtro siempre dé la misma clave
        var caracteristicas = string.Join(";", filtro.Caracteristicas
            .OrderBy(c => c.Key)
            .Select(c => $"{c.Key}={string.Join(",", c.Value.OrderBy(v => v))}"));
        var clave = $"robos:{_version.Valor}:{filtro.MinLatitud:F3}:{filtro.MaxLatitud:F3}:{filtro.MinLongitud:F3}:{filtro.MaxLongitud:F3}:{filtro.Categoria}:{filtro.Desde}:{filtro.Hasta}:{caracteristicas}";
        if (_cache.TryGetValue(clave, out IReadOnlyList<PuntoRoboDto>? guardado) && guardado is not null)
        {
            return guardado;
        }

        // El mapa muestra los robos de todos los ciudadanos, sin datos personales. Por eso la consulta
        // corre en modo sistema: la seguridad de filas no debe ocultar los reportes de otros.
        _sesionBd.ActivarModoSistema();

        var consulta = _contexto.Reportes
            .AsNoTracking()
            .Where(r => r.EstadoReporte == EstadosReporte.Enviado
                && r.TipoIncidente == TipoRoboConsumado
                && r.Latitud != null && r.Longitud != null
                && r.Latitud >= filtro.MinLatitud && r.Latitud <= filtro.MaxLatitud
                && r.Longitud >= filtro.MinLongitud && r.Longitud <= filtro.MaxLongitud);

        // Solo se muestran los reportes vigentes: enviados hace menos de 2 años (fecha de envío)
        var inicioVigencia = VigenciaReportes.InicioVigencia(VigenciaReportes.HoyEnBogota());
        consulta = consulta.Where(r => r.FechaEnvio >= inicioVigencia);

        if (filtro.Desde is { } desde)
        {
            consulta = consulta.Where(r => r.FechaIncidente >= desde);
        }
        if (filtro.Hasta is { } hasta)
        {
            consulta = consulta.Where(r => r.FechaIncidente <= hasta);
        }
        if (!string.IsNullOrWhiteSpace(filtro.Categoria))
        {
            var categoria = filtro.Categoria;
            consulta = consulta.Where(r => r.Bienes.Any(b => b.CategoriaBien == categoria));
        }
        // Cada característica elegida debe coincidir con al menos uno de sus códigos
        foreach (var (campo, codigos) in filtro.Caracteristicas)
        {
            consulta = CaracteristicasMapa.Aplicar(consulta, campo, codigos);
        }

        var filas = await consulta
            .OrderByDescending(r => r.FechaIncidente)
            .Take(MaximoPuntos)
            .Select(r => new
            {
                r.Latitud,
                r.Longitud,
                r.FechaIncidente,
                r.HoraIncidente,
                r.FranjaHoraria,
                r.CondicionClima,
                r.IntensidadLluvia,
                r.VisibilidadEntorno,
                r.IluminacionLugar,
                r.AfluenciaPersonas,
                r.TipoLugar,
                r.ModalidadPercibida,
                r.UsoArma,
                r.ResultadoHecho,
                Categorias = r.Bienes.Select(b => b.CategoriaBien).ToList(),
            })
            .ToListAsync(ct);

        // Etiquetas de las respuestas y reglas de "cuenta como dato", para armar la descripción
        var etiquetas = await CargarEtiquetasAsync(ct);
        var reglas = await _opciones.CargarAsync(ct);

        var puntos = filas
            .Select(f => new PuntoRoboDto(
                f.Latitud!.Value,
                f.Longitud!.Value,
                f.FechaIncidente,
                f.HoraIncidente?.ToString("HH:mm"),
                f.Categorias,
                DescripcionRobo.Generar(
                    new CamposDescripcionRobo(
                        f.FranjaHoraria,
                        f.CondicionClima,
                        f.IntensidadLluvia,
                        f.VisibilidadEntorno,
                        f.IluminacionLugar,
                        f.AfluenciaPersonas,
                        f.TipoLugar,
                        f.ModalidadPercibida,
                        f.UsoArma,
                        f.ResultadoHecho),
                    etiquetas,
                    reglas),
                DescripcionRobo.Resultado(f.ResultadoHecho, etiquetas, reglas)))
            .ToList();

        _cache.Set(clave, (IReadOnlyList<PuntoRoboDto>)puntos, Vigencia);
        return puntos;
    }

    // Robos vigentes dentro de un radio alrededor de un punto, ordenados por cercanía.
    // "dias" limita a los enviados en los últimos N días (por ejemplo, 30 para "Reportes recientes cerca").
    // Si no se indica, se usan todos los vigentes (menos de 2 años desde el envío).
    public async Task<IReadOnlyList<RoboCercanoDto>> CercanosAsync(
        double latitud, double longitud, int radioMetros, int? dias, CancellationToken ct)
    {
        var inicioVigencia = VigenciaReportes.InicioVigencia(VigenciaReportes.HoyEnBogota());
        var inicio = dias is int diasAtras
            ? DateTimeOffset.UtcNow.AddDays(-diasAtras)
            : inicioVigencia;
        // Nunca se muestra un reporte fuera de la vigencia, aunque se pidan más días
        if (inicio < inicioVigencia)
        {
            inicio = inicioVigencia;
        }

        // Prefiltro con un rectángulo; la distancia exacta se calcula después
        var (deltaLatitud, deltaLongitud) = DistanciaGeografica.GradosParaRadio(radioMetros, latitud);

        _sesionBd.ActivarModoSistema();

        var filas = await _contexto.Reportes
            .AsNoTracking()
            .Where(r => r.EstadoReporte == EstadosReporte.Enviado
                && r.TipoIncidente == TipoRoboConsumado
                && r.Latitud != null && r.Longitud != null
                && r.Latitud >= latitud - deltaLatitud && r.Latitud <= latitud + deltaLatitud
                && r.Longitud >= longitud - deltaLongitud && r.Longitud <= longitud + deltaLongitud
                && r.FechaEnvio >= inicio)
            .Select(r => new
            {
                r.Latitud,
                r.Longitud,
                r.FechaEnvio,
                r.FechaIncidente,
                r.HoraIncidente,
                r.CategoriaPrincipal,
                r.FranjaHoraria,
                r.CondicionClima,
                r.IntensidadLluvia,
                r.VisibilidadEntorno,
                r.IluminacionLugar,
                r.AfluenciaPersonas,
                r.TipoLugar,
                r.ModalidadPercibida,
                r.UsoArma,
                r.ResultadoHecho,
                Categorias = r.Bienes.Select(b => b.CategoriaBien).ToList(),
            })
            .ToListAsync(ct);

        var etiquetas = await CargarEtiquetasAsync(ct);
        var reglas = await _opciones.CargarAsync(ct);

        return filas
            .Select(f => new
            {
                Fila = f,
                Distancia = DistanciaGeografica.MetrosEntre(latitud, longitud, f.Latitud!.Value, f.Longitud!.Value),
            })
            .Where(x => x.Distancia <= radioMetros)
            .OrderBy(x => x.Distancia)
            .Take(MaximoPuntos)
            .Select(x => new RoboCercanoDto(
                x.Fila.Latitud!.Value,
                x.Fila.Longitud!.Value,
                x.Fila.FechaEnvio!.Value,
                x.Fila.FechaIncidente,
                x.Fila.HoraIncidente?.ToString("HH:mm"),
                x.Fila.CategoriaPrincipal,
                x.Fila.Categorias,
                DescripcionRobo.Generar(
                    new CamposDescripcionRobo(
                        x.Fila.FranjaHoraria,
                        x.Fila.CondicionClima,
                        x.Fila.IntensidadLluvia,
                        x.Fila.VisibilidadEntorno,
                        x.Fila.IluminacionLugar,
                        x.Fila.AfluenciaPersonas,
                        x.Fila.TipoLugar,
                        x.Fila.ModalidadPercibida,
                        x.Fila.UsoArma,
                        x.Fila.ResultadoHecho),
                    etiquetas,
                    reglas),
                DescripcionRobo.Resultado(x.Fila.ResultadoHecho, etiquetas, reglas),
                (int)Math.Round(x.Distancia)))
            .ToList();
    }

    // Etiqueta de cada opción de catálogo (catálogo + código -> texto)
    private async Task<IReadOnlyDictionary<(string Catalogo, string Codigo), string>> CargarEtiquetasAsync(CancellationToken ct)
    {
        var filas = await _contexto.CatalogosOpciones
            .AsNoTracking()
            .Select(o => new { o.Catalogo, o.Codigo, o.Etiqueta })
            .ToListAsync(ct);
        return filas
            .GroupBy(f => (f.Catalogo, f.Codigo))
            .ToDictionary(g => g.Key, g => g.First().Etiqueta);
    }
}

// Filtros del mapa: área visible, categoría del bien, rango de fechas y características del hecho
// (todos opcionales salvo el área). Características: campo del reporte -> códigos elegidos.
public sealed record FiltroRobos(
    double MinLatitud,
    double MaxLatitud,
    double MinLongitud,
    double MaxLongitud,
    string? Categoria,
    DateOnly? Desde,
    DateOnly? Hasta,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Caracteristicas);

// Un robo cercano a un punto: fecha de envío (para "hace cuánto"), categoría principal, bienes, descripción y distancia
public sealed record RoboCercanoDto(
    double Latitud,
    double Longitud,
    DateTimeOffset FechaEnvio,
    DateOnly? Fecha,
    string? Hora,
    string? CategoriaPrincipal,
    IReadOnlyList<string> Categorias,
    string Descripcion,
    string? Resultado,
    int DistanciaMetros);

// Un robo en el mapa, con su descripción breve
public sealed record PuntoRoboDto(
    double Latitud,
    double Longitud,
    DateOnly? Fecha,
    string? Hora,
    IReadOnlyList<string> Categorias,
    string Descripcion,
    string? Resultado);
