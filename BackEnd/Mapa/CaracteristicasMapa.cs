using AppRobos.Backend.Reportes;

namespace AppRobos.Backend.Mapa;

// Característica del hecho por la que se puede filtrar el mapa.
// Parametro: nombre en la URL (por ejemplo, condicionClima). Campo: propiedad del reporte. Catalogo: lista de valores válidos.
public sealed record CaracteristicaMapa(string Parametro, string Campo, string Catalogo);

// Lista de características filtrables. Cada una acepta uno o varios códigos del catálogo, separados por coma.
public static class CaracteristicasMapa
{
    public static readonly IReadOnlyList<CaracteristicaMapa> Todas =
    [
        new("franjaHoraria", "FranjaHoraria", "FranjaHoraria"),
        new("condicionClima", "CondicionClima", "CondicionClima"),
        new("intensidadLluvia", "IntensidadLluvia", "IntensidadLluvia"),
        new("visibilidadEntorno", "VisibilidadEntorno", "VisibilidadEntorno"),
        new("iluminacionLugar", "IluminacionLugar", "IluminacionLugar"),
        new("afluenciaPersonas", "AfluenciaPersonas", "AfluenciaPersonas"),
        new("tipoLugar", "TipoLugar", "TipoLugar"),
        new("modalidadPercibida", "ModalidadPercibida", "ModalidadPercibida"),
        new("usoArma", "UsoArma", "SiNoNoSabe"),
        new("resultadoHecho", "ResultadoHecho", "ResultadoHecho"),
    ];

    // Máximo de códigos por característica, para no armar consultas enormes
    public const int MaximoCodigosPorCaracteristica = 20;

    // Agrega a la consulta el filtro de una característica. Los códigos van como parámetros, nunca como texto SQL.
    public static IQueryable<Reporte> Aplicar(IQueryable<Reporte> consulta, string campo, IReadOnlyList<string> codigos) => campo switch
    {
        "FranjaHoraria" => consulta.Where(r => r.FranjaHoraria != null && codigos.Contains(r.FranjaHoraria)),
        "CondicionClima" => consulta.Where(r => r.CondicionClima != null && codigos.Contains(r.CondicionClima)),
        "IntensidadLluvia" => consulta.Where(r => r.IntensidadLluvia != null && codigos.Contains(r.IntensidadLluvia)),
        "VisibilidadEntorno" => consulta.Where(r => r.VisibilidadEntorno != null && codigos.Contains(r.VisibilidadEntorno)),
        "IluminacionLugar" => consulta.Where(r => r.IluminacionLugar != null && codigos.Contains(r.IluminacionLugar)),
        "AfluenciaPersonas" => consulta.Where(r => r.AfluenciaPersonas != null && codigos.Contains(r.AfluenciaPersonas)),
        "TipoLugar" => consulta.Where(r => r.TipoLugar != null && codigos.Contains(r.TipoLugar)),
        "ModalidadPercibida" => consulta.Where(r => r.ModalidadPercibida != null && codigos.Contains(r.ModalidadPercibida)),
        "UsoArma" => consulta.Where(r => r.UsoArma != null && codigos.Contains(r.UsoArma)),
        "ResultadoHecho" => consulta.Where(r => r.ResultadoHecho != null && codigos.Contains(r.ResultadoHecho)),
        _ => throw new ArgumentOutOfRangeException(nameof(campo), campo, "Característica no soportada."),
    };
}
