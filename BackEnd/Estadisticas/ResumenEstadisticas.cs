using System.Globalization;

namespace AppRobos.Backend.Estadisticas;

// Un robo vigente con lo necesario para las estadísticas
public sealed record RoboEstadistico(
    DateOnly FechaIncidente,
    TimeOnly? Hora,
    string? Modalidad,
    string? UsoArma,
    int? BarrioId);

// Un conteo con su etiqueta y su porcentaje sobre el total
public sealed record ConteoEstadistico(string Etiqueta, int Cantidad, double Porcentaje);

// Resumen del último mes frente al mes anterior (30 días cada uno)
public sealed record ResumenEstadisticasDto(
    int ReportesUltimoMes,
    int ReportesMesAnterior,
    double? VariacionPorcentual,
    string HorarioCriticoEtiqueta,
    string HorarioCriticoRango,
    IReadOnlyList<int> SerieUltimoMes,
    IReadOnlyList<int> SerieMesAnterior,
    IReadOnlyList<int> PorBloqueDeDosHoras,
    IReadOnlyList<int> PorDiaSemana,
    IReadOnlyList<ConteoEstadistico> Modalidades,
    int ConArma,
    int SinArma,
    int NoSeSabe,
    IReadOnlyList<string> Conclusiones);

// Calcula las estadísticas a partir de los robos. Es puro: no consulta la base, así que se prueba sin BD.
public static class CalculoEstadisticas
{
    public const int DiasPorPeriodo = 30;
    public const int MaximoModalidades = 4;
    public const int MaximoBarrios = 3;

    // Franjas de horario crítico, con su rango para mostrar
    private static readonly (string Etiqueta, string Rango, int DesdeHora, int HastaHora)[] Franjas =
    [
        ("Madrugada", "12:00 a. m. – 5:59 a. m.", 0, 5),
        ("Mañana", "6:00 a. m. – 11:59 a. m.", 6, 11),
        ("Tarde", "12:00 p. m. – 5:59 p. m.", 12, 17),
        ("Noche", "6:00 p. m. – 11:59 p. m.", 18, 23),
    ];

    // Devuelve el resumen y los barrios con más reportes (solo ids y totales; el servicio les pone nombre)
    public static (ResumenEstadisticasDto Resumen, IReadOnlyList<(int BarrioId, int Total)> BarriosTop) Calcular(
        IReadOnlyList<RoboEstadistico> robos,
        DateOnly hoy,
        IReadOnlyDictionary<string, string> etiquetasModalidad)
    {
        var inicioUltimo = hoy.AddDays(-(DiasPorPeriodo - 1));
        var inicioAnterior = hoy.AddDays(-(2 * DiasPorPeriodo - 1));
        var finAnterior = inicioUltimo.AddDays(-1);

        var ultimo = robos.Where(r => r.FechaIncidente >= inicioUltimo && r.FechaIncidente <= hoy).ToList();
        var anterior = robos.Where(r => r.FechaIncidente >= inicioAnterior && r.FechaIncidente <= finAnterior).ToList();

        // Línea de tiempo: un valor por día, de hace 29 días a hoy (y el mismo rango del mes anterior)
        var serieUltimo = Serie(ultimo, inicioUltimo);
        var serieAnterior = Serie(anterior, inicioAnterior);

        // Reportes por bloque de dos horas (solo los que tienen hora)
        var porBloque = new int[12];
        foreach (var r in ultimo.Where(r => r.Hora is not null))
        {
            porBloque[r.Hora!.Value.Hour / 2]++;
        }

        // Reportes por día de la semana, de lunes a domingo
        var porDia = new int[7];
        foreach (var r in ultimo)
        {
            porDia[((int)r.FechaIncidente.DayOfWeek + 6) % 7]++;
        }

        // Franja con más reportes (solo las que tienen hora)
        var conHora = ultimo.Where(r => r.Hora is not null).ToList();
        var franjas = Franjas.Select(f => (f.Etiqueta, f.Rango,
                Cantidad: conHora.Count(r => r.Hora!.Value.Hour >= f.DesdeHora && r.Hora!.Value.Hour <= f.HastaHora)))
            .ToList();
        var franjaTop = franjas.OrderByDescending(f => f.Cantidad).First();

        // Modalidades predominantes
        var totalConModalidad = ultimo.Count(r => !string.IsNullOrEmpty(r.Modalidad));
        var modalidades = ultimo
            .Where(r => !string.IsNullOrEmpty(r.Modalidad))
            .GroupBy(r => r.Modalidad!)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Take(MaximoModalidades)
            .Select(g => new ConteoEstadistico(
                etiquetasModalidad.TryGetValue(g.Key, out var e) ? e : g.Key,
                g.Count(),
                Porcentaje(g.Count(), totalConModalidad)))
            .ToList();

        // Uso de arma
        var conArma = ultimo.Count(r => r.UsoArma == "SI");
        var sinArma = ultimo.Count(r => r.UsoArma == "NO");
        var noSeSabe = ultimo.Count - conArma - sinArma;

        // Barrios con más reportes en el período
        var barrios = ultimo
            .Where(r => r.BarrioId is not null)
            .GroupBy(r => r.BarrioId!.Value)
            .Select(g => (BarrioId: g.Key, Total: g.Count()))
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.BarrioId)
            .Take(MaximoBarrios)
            .ToList();

        // Variación frente al mes anterior (no se calcula si el mes anterior no tiene reportes)
        double? variacion = anterior.Count == 0
            ? null
            : Math.Round((ultimo.Count - anterior.Count) * 100.0 / anterior.Count, 1);

        var conclusiones = Conclusiones(ultimo.Count, anterior.Count, variacion, franjaTop.Etiqueta, franjaTop.Cantidad, conHora.Count, modalidades);

        var resumen = new ResumenEstadisticasDto(
            ReportesUltimoMes: ultimo.Count,
            ReportesMesAnterior: anterior.Count,
            VariacionPorcentual: variacion,
            HorarioCriticoEtiqueta: franjaTop.Etiqueta,
            HorarioCriticoRango: franjaTop.Rango,
            SerieUltimoMes: serieUltimo,
            SerieMesAnterior: serieAnterior,
            PorBloqueDeDosHoras: porBloque,
            PorDiaSemana: porDia,
            Modalidades: modalidades,
            ConArma: conArma,
            SinArma: sinArma,
            NoSeSabe: noSeSabe,
            Conclusiones: conclusiones);
        return (resumen, barrios);
    }

    // Un valor por día del período, empezando en "inicio"
    private static int[] Serie(IReadOnlyList<RoboEstadistico> robos, DateOnly inicio)
    {
        var serie = new int[DiasPorPeriodo];
        foreach (var r in robos)
        {
            var indice = r.FechaIncidente.DayNumber - inicio.DayNumber;
            if (indice >= 0 && indice < DiasPorPeriodo)
            {
                serie[indice]++;
            }
        }
        return serie;
    }

    private static double Porcentaje(int parte, int total) =>
        total == 0 ? 0 : Math.Round(parte * 100.0 / total, 1);

    // Frases fijas con los datos del período (sin inventar causas)
    private static IReadOnlyList<string> Conclusiones(
        int ultimo, int anterior, double? variacion, string franja, int franjaCantidad, int conHora,
        IReadOnlyList<ConteoEstadistico> modalidades)
    {
        var frases = new List<string>();

        if (ultimo == 0)
        {
            frases.Add("No hay robos vigentes en el último mes.");
            return frases;
        }

        if (variacion is double v)
        {
            var verbo = v > 0 ? "subieron" : v < 0 ? "bajaron" : "se mantuvieron";
            frases.Add(v == 0
                ? "Los reportes se mantuvieron frente al mes anterior."
                : $"Los reportes {verbo} un {Math.Abs(v).ToString("0.#", CultureInfo.InvariantCulture)}% frente al mes anterior.");
        }
        else
        {
            frases.Add($"Hay {ultimo} reportes en el último mes. No hay datos del mes anterior para comparar.");
        }

        if (conHora > 0)
        {
            var porcentaje = Porcentaje(franjaCantidad, conHora);
            frases.Add($"La franja de {franja.ToLowerInvariant()} concentra el {porcentaje.ToString("0.#", CultureInfo.InvariantCulture)}% de los hechos con hora registrada.");
        }

        if (modalidades.Count > 0)
        {
            frases.Add($"La modalidad predominante es {modalidades[0].Etiqueta.ToLowerInvariant()}.");
        }

        return frases;
    }
}
