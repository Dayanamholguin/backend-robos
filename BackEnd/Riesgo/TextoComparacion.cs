namespace AppRobos.Backend.Riesgo;

// Descripción de por qué una zona es más peligrosa que otra a una hora dada.
// Se arma con frases fijas a partir de los factores de cada zona (sin IA, sin inventar causas).
public sealed record ComparacionRiesgoDto(
    string NombreA,
    string NombreB,
    string Hora,
    RiesgoRespuestaDto ResultadoA,
    RiesgoRespuestaDto ResultadoB,
    string Descripcion,
    IReadOnlyList<string> Razones,
    IReadOnlyList<FilaComparacionDto> Filas);

// Una fila de la tabla "Indicador | Zona A | Zona B"
public sealed record FilaComparacionDto(string Indicador, string ValorA, string ValorB);

public static class TextoComparacion
{
    // Diferencia mínima de puntos para considerar que un factor explica la diferencia
    private const double DiferenciaMinimaPuntos = 0.5;

    // Máximo de razones que se muestran
    private const int MaximoRazones = 3;

    public static (string Descripcion, IReadOnlyList<string> Razones) Generar(
        string nombreA, RiesgoRespuestaDto a, string nombreB, RiesgoRespuestaDto b, string hora)
    {
        // Mismo puntaje: no hay una zona más peligrosa
        if (a.Puntaje == b.Puntaje)
        {
            return ($"Las dos zonas tienen el mismo riesgo a las {hora}: {a.Puntaje} de 100.", []);
        }

        // Zona más peligrosa y la otra
        var (mas, menos, masPuntaje, menosPuntaje, masResultado, menosResultado) = a.Puntaje > b.Puntaje
            ? (nombreA, nombreB, a.Puntaje, b.Puntaje, a, b)
            : (nombreB, nombreA, b.Puntaje, a.Puntaje, b, a);

        var horaAmbas = Valor(masResultado, CalculadoraRiesgo.Horario) >= 1 && Valor(menosResultado, CalculadoraRiesgo.Horario) >= 1;
        var contexto = horaAmbas
            ? "Ambas están en horario crítico (madrugada o noche), así que la diferencia viene de las condiciones de cada zona."
            : string.Empty;

        var descripcion = $"{mas} es más peligrosa que {menos} a las {hora}: {masPuntaje} frente a {menosPuntaje} de 100. {contexto}".TrimEnd();

        // Factores que más diferencian a las dos zonas (el horario y el día son iguales para ambas, no explican la diferencia)
        var razones = masResultado.Factores
            .Where(f => f.Nombre is not (CalculadoraRiesgo.Horario or CalculadoraRiesgo.DiaSemana))
            .Select(f => new { Factor = f, Otro = menosResultado.Factores.FirstOrDefault(o => o.Nombre == f.Nombre) })
            .Where(x => x.Otro is not null && x.Factor.Puntos - x.Otro.Puntos >= DiferenciaMinimaPuntos)
            .OrderByDescending(x => x.Factor.Puntos - x.Otro!.Puntos)
            .Take(MaximoRazones)
            .Select(x => FraseRazon(x.Factor.Nombre, masResultado, menosResultado, mas, menos))
            .Where(r => r.Length > 0)
            .ToList();

        return (descripcion, razones);
    }

    // Frase para un factor concreto, comparando las dos zonas
    private static string FraseRazon(string factor, RiesgoRespuestaDto mas, RiesgoRespuestaDto menos, string nombreMas, string nombreMenos)
    {
        var valorMas = Valor(mas, factor);
        var valorMenos = Valor(menos, factor);
        var porcentajeMas = (int)Math.Round(valorMas * 100, MidpointRounding.AwayFromZero);
        var porcentajeMenos = (int)Math.Round(valorMenos * 100, MidpointRounding.AwayFromZero);

        return factor switch
        {
            CalculadoraRiesgo.Concentracion =>
                $"En {nombreMas} hay {mas.RobosConsiderados} robos vigentes cerca y en {nombreMenos} hay {menos.RobosConsiderados}.",
            CalculadoraRiesgo.Modalidad =>
                $"En {nombreMas}, el {porcentajeMas}% de los robos fue con violencia; en {nombreMenos}, el {porcentajeMenos}%.",
            CalculadoraRiesgo.UsoArma =>
                $"En {nombreMas}, el {porcentajeMas}% de los robos tuvo arma; en {nombreMenos}, el {porcentajeMenos}%.",
            CalculadoraRiesgo.TipoZona =>
                $"En {nombreMas}, el {porcentajeMas}% de los robos ocurrió en lugares públicos; en {nombreMenos}, el {porcentajeMenos}%.",
            CalculadoraRiesgo.Iluminacion =>
                $"En {nombreMas}, el {porcentajeMas}% de los robos ocurrió con poca luz; en {nombreMenos}, el {porcentajeMenos}%.",
            CalculadoraRiesgo.Afluencia =>
                $"En {nombreMas}, el {porcentajeMas}% de los robos ocurrió donde había mucha gente; en {nombreMenos}, el {porcentajeMenos}%.",
            CalculadoraRiesgo.Clima =>
                $"En {nombreMas}, el {porcentajeMas}% de los robos ocurrió con lluvia, neblina o tormenta; en {nombreMenos}, el {porcentajeMenos}%.",
            _ => string.Empty,
        };
    }

    // Filas de la tabla de comparación
    public static IReadOnlyList<FilaComparacionDto> Filas(RiesgoRespuestaDto a, RiesgoRespuestaDto b) =>
    [
        new("Puntaje (de 100)", a.Puntaje.ToString(), b.Puntaje.ToString()),
        new("Nivel de riesgo", a.Clasificacion, b.Clasificacion),
        new("Robos vigentes en 500 m", a.RobosConsiderados.ToString(), b.RobosConsiderados.ToString()),
        new("Uso de arma", Porcentaje(a, CalculadoraRiesgo.UsoArma), Porcentaje(b, CalculadoraRiesgo.UsoArma)),
        new("Lugares públicos", Porcentaje(a, CalculadoraRiesgo.TipoZona), Porcentaje(b, CalculadoraRiesgo.TipoZona)),
        new("Iluminación deficiente", Porcentaje(a, CalculadoraRiesgo.Iluminacion), Porcentaje(b, CalculadoraRiesgo.Iluminacion)),
        new("Clima adverso", Porcentaje(a, CalculadoraRiesgo.Clima), Porcentaje(b, CalculadoraRiesgo.Clima)),
        new("Afluencia alta", Porcentaje(a, CalculadoraRiesgo.Afluencia), Porcentaje(b, CalculadoraRiesgo.Afluencia)),
        new("Modalidad con violencia", Porcentaje(a, CalculadoraRiesgo.Modalidad), Porcentaje(b, CalculadoraRiesgo.Modalidad)),
        new("Horario crítico", Si(a, CalculadoraRiesgo.Horario), Si(b, CalculadoraRiesgo.Horario)),
        new("Día festivo", Si(a, CalculadoraRiesgo.DiaSemana), Si(b, CalculadoraRiesgo.DiaSemana)),
        new("Víspera de festivo", Si(a, CalculadoraRiesgo.Festividad), Si(b, CalculadoraRiesgo.Festividad)),
    ];

    private static string Porcentaje(RiesgoRespuestaDto r, string factor) =>
        $"{(int)Math.Round(Valor(r, factor) * 100, MidpointRounding.AwayFromZero)}%";

    private static string Si(RiesgoRespuestaDto r, string factor) => Valor(r, factor) >= 1 ? "Sí" : "No";

    private static double Valor(RiesgoRespuestaDto r, string factor) =>
        r.Factores.FirstOrDefault(f => f.Nombre == factor)?.Valor ?? 0;
}
