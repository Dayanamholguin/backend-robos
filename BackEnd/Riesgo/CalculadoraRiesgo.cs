namespace AppRobos.Backend.Riesgo;

// Un robo del radio, con lo que necesita el cálculo del riesgo. Peso = ICR del reporte / 100 (entre 0 y 1).
public sealed record ReporteParaRiesgo(
    double Peso,
    bool ClimaAdverso,
    bool IluminacionDeficiente,
    bool AfluenciaAlta,
    bool UsoArma,
    bool ModalidadViolenta,
    bool EspacioPublico);

// Un factor del cálculo: su nombre, su peso (de la tabla PesosRiesgo), su valor entre 0 y 1 y los puntos que aporta.
public sealed record FactorRiesgo(string Nombre, int Peso, double Valor, double Puntos);

public sealed record ResultadoRiesgo(int Puntaje, string Clasificacion, int RobosConsiderados, IReadOnlyList<FactorRiesgo> Factores);

// Cálculo del riesgo por suma ponderada (requisitos 1.5). Es puro: no consulta la base, así que se prueba sin BD.
public static class CalculadoraRiesgo
{
    // Nombres de los factores. Son las claves de la tabla PesosRiesgo.
    public const string Concentracion = "Concentracion";
    public const string Horario = "Horario";
    public const string DiaSemana = "DiaSemana";
    public const string Modalidad = "Modalidad";
    public const string UsoArma = "UsoArma";
    public const string TipoZona = "TipoZona";
    public const string Iluminacion = "Iluminacion";
    public const string Afluencia = "Afluencia";
    public const string Clima = "Clima";
    public const string Festividad = "Festividad";

    // Clasificación confirmada: Bajo 0–19, Medio 20–78, Alto 79–100
    public const int MaximoBajo = 19;
    public const int MaximoMedio = 78;

    // Calcula el puntaje del 0 al 100 para una zona y un momento (fecha y hora elegidas).
    // Los factores de hora y día dependen del momento elegido; los demás, de los robos del radio.
    public static ResultadoRiesgo Calcular(
        IReadOnlyList<ReporteParaRiesgo> reportes,
        IReadOnlyDictionary<string, int> pesos,
        bool horaCritica,
        bool diaFestivo,
        int umbralConcentracion,
        bool visperaFestivo = false)
    {
        // Sin robos en el radio no hay datos: el resultado es 0 (requisitos 1.5)
        if (reportes.Count == 0)
        {
            return new ResultadoRiesgo(0, "Bajo", 0, []);
        }

        var sumaPesos = reportes.Sum(r => r.Peso);
        var factores = new List<FactorRiesgo>
        {
            Crear(pesos, Concentracion, umbralConcentracion > 0 ? Math.Min(1, sumaPesos / umbralConcentracion) : 0),
            Crear(pesos, Horario, horaCritica ? 1 : 0),
            Crear(pesos, DiaSemana, diaFestivo ? 1 : 0),
            Crear(pesos, Modalidad, Proporcion(reportes, sumaPesos, r => r.ModalidadViolenta)),
            Crear(pesos, UsoArma, Proporcion(reportes, sumaPesos, r => r.UsoArma)),
            Crear(pesos, TipoZona, Proporcion(reportes, sumaPesos, r => r.EspacioPublico)),
            Crear(pesos, Iluminacion, Proporcion(reportes, sumaPesos, r => r.IluminacionDeficiente)),
            Crear(pesos, Afluencia, Proporcion(reportes, sumaPesos, r => r.AfluenciaAlta)),
            Crear(pesos, Clima, Proporcion(reportes, sumaPesos, r => r.ClimaAdverso)),
            // Festividad: la víspera de un festivo (el día antes) aporta todo el peso
            Crear(pesos, Festividad, visperaFestivo ? 1 : 0),
        };

        var puntaje = (int)Math.Round(factores.Sum(f => f.Puntos));
        puntaje = Math.Clamp(puntaje, 0, 100);
        return new ResultadoRiesgo(puntaje, Clasificar(puntaje), reportes.Count, factores);
    }

    // Bajo 0–19, Medio 20–78, Alto 79–100
    public static string Clasificar(int puntaje) => puntaje switch
    {
        <= MaximoBajo => "Bajo",
        <= MaximoMedio => "Medio",
        _ => "Alto",
    };

    // Parte de los robos (ponderados por su ICR) que cumple la condición. Sin pesos, es 0.
    private static double Proporcion(IReadOnlyList<ReporteParaRiesgo> reportes, double sumaPesos, Func<ReporteParaRiesgo, bool> condicion)
    {
        if (sumaPesos <= 0)
        {
            return 0;
        }
        return reportes.Where(condicion).Sum(r => r.Peso) / sumaPesos;
    }

    private static FactorRiesgo Crear(IReadOnlyDictionary<string, int> pesos, string nombre, double valor)
    {
        var peso = pesos.TryGetValue(nombre, out var p) ? p : 0;
        var valorAcotado = Math.Clamp(valor, 0, 1);
        return new FactorRiesgo(nombre, peso, valorAcotado, valorAcotado * peso);
    }
}
