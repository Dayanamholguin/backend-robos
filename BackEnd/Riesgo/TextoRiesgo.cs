namespace AppRobos.Backend.Riesgo;

// Texto del resultado del riesgo: una explicación, lo que dice cada factor y recomendaciones.
// Se arma con frases escritas a mano según los valores del cálculo. No inventa causas ni usa IA.
public sealed record TextoRiesgoResultado(
    string Explicacion,
    IReadOnlyDictionary<string, string> Factores,
    IReadOnlyList<string> Recomendaciones);

public static class TextoRiesgo
{
    // Umbrales para recomendar: a partir de este valor (0 a 1) de un factor se da el consejo correspondiente
    private const double UmbralAlto = 0.5;
    private const double UmbralMedio = 0.3;

    public static TextoRiesgoResultado Generar(ResultadoRiesgo resultado)
    {
        // Sin robos en el radio no hay datos: se dice con claridad, sin dar falsa tranquilidad
        if (resultado.RobosConsiderados == 0)
        {
            return new TextoRiesgoResultado(
                "No hay robos vigentes en 500 m alrededor de este punto. Eso no significa que no haya riesgo: solo que no hay reportes ciudadanos que lo muestren.",
                new Dictionary<string, string>(),
                ["Usa esta zona con tus precauciones habituales y repórtale a la policía cualquier hecho que observes."]);
        }

        // Cada factor tiene su frase
        var factores = resultado.Factores
            .Select(f => (f.Nombre, Texto: TextoFactor(f, resultado.RobosConsiderados)))
            .Where(f => f.Texto.Length > 0)
            .ToDictionary(f => f.Nombre, f => f.Texto);

        var recomendaciones = new List<string>();
        var valor = resultado.Factores.ToDictionary(f => f.Nombre, f => f.Valor);

        if (Valor(valor, CalculadoraRiesgo.Horario) >= 1)
        {
            recomendaciones.Add("Si vas a estar aquí de madrugada o de noche, ve acompañado y por calles bien iluminadas.");
        }
        if (Valor(valor, CalculadoraRiesgo.DiaSemana) >= 1)
        {
            recomendaciones.Add("Es festivo y hay más movimiento. Planea tu recorrido y evita quedarte hasta muy tarde.");
        }
        if (Valor(valor, CalculadoraRiesgo.Concentracion) >= UmbralAlto)
        {
            recomendaciones.Add("Hay muchos robos en la zona. Si puedes, usa rutas alternas por sitios más concurridos.");
        }
        if (Valor(valor, CalculadoraRiesgo.Modalidad) >= UmbralMedio)
        {
            recomendaciones.Add("Hay robos con intimidación o violencia. No saques el celular ni objetos de valor a la vista.");
        }
        if (Valor(valor, CalculadoraRiesgo.UsoArma) >= UmbralMedio)
        {
            recomendaciones.Add("En algunos casos hubo arma. Si alguien te aborda, no te resistas y entrega lo que pida.");
        }
        if (Valor(valor, CalculadoraRiesgo.TipoZona) >= UmbralAlto)
        {
            recomendaciones.Add("Muchos robos ocurren en la calle. Lleva el bolso cruzado y el celular guardado al caminar.");
        }
        if (Valor(valor, CalculadoraRiesgo.Iluminacion) >= UmbralMedio)
        {
            recomendaciones.Add("Hay tramos con poca luz. Prefiere las calles con alumbrado público.");
        }
        if (Valor(valor, CalculadoraRiesgo.Afluencia) >= UmbralAlto)
        {
            recomendaciones.Add("Donde hay mucha gente también se roban celulares y bolsos. Cuida tus pertenencias.");
        }
        if (Valor(valor, CalculadoraRiesgo.Clima) >= UmbralMedio)
        {
            recomendaciones.Add("Con lluvia o neblina la visibilidad baja. Camina con más atención a tu entorno.");
        }
        if (Valor(valor, CalculadoraRiesgo.Festividad) >= 1)
        {
            recomendaciones.Add("Mañana es festivo y la víspera suele tener más movimiento. Ten en cuenta que hay más gente en la calle.");
        }
        if (recomendaciones.Count == 0)
        {
            recomendaciones.Add("Con lo que se ha reportado aquí, no hay un factor que destaque. Mantén tus cosas a la vista, como siempre.");
        }
        recomendaciones.Add("En una emergencia, llama al 123.");

        return new TextoRiesgoResultado(
            Explicacion: ExplicacionGeneral(resultado),
            Factores: factores,
            Recomendaciones: recomendaciones);
    }

    private static string ExplicacionGeneral(ResultadoRiesgo resultado)
    {
        var robos = resultado.RobosConsiderados == 1 ? "1 robo vigente" : $"{resultado.RobosConsiderados} robos vigentes";
        var nivel = resultado.Clasificacion.ToLowerInvariant();
        return $"En el radio de 500 m hay {robos}. Para el momento que elegiste, el riesgo es {nivel}: {resultado.Puntaje} de 100.";
    }

    // Frase de cada factor según su valor.
    private static string TextoFactor(FactorRiesgo factor, int robos)
    {
        var porcentaje = (int)Math.Round(factor.Valor * 100, MidpointRounding.AwayFromZero);
        return factor.Nombre switch
        {
            CalculadoraRiesgo.Concentracion => factor.Valor >= 1
                ? $"Hay {robos} robos vigentes cerca: la zona tiene alta concentración."
                : $"Hay {robos} robos vigentes cerca.",
            CalculadoraRiesgo.Horario => factor.Valor >= 1
                ? "La hora elegida es de madrugada o de noche, cuando más robos se registran."
                : "La hora elegida no está entre las franjas de mayor riesgo.",
            CalculadoraRiesgo.DiaSemana => factor.Valor >= 1
                ? "La fecha elegida es festivo, días en que se registran más robos."
                : "La fecha elegida no es festivo.",
            CalculadoraRiesgo.Modalidad => $"{porcentaje}% de los robos fueron con violencia (intimidación, amenaza con arma o fuerza física).",
            CalculadoraRiesgo.UsoArma => $"{porcentaje}% de los robos tuvieron arma.",
            CalculadoraRiesgo.TipoZona => $"{porcentaje}% de los robos ocurrieron en lugares públicos.",
            CalculadoraRiesgo.Iluminacion => $"{porcentaje}% de los robos ocurrieron con poca o nula iluminación.",
            CalculadoraRiesgo.Afluencia => $"{porcentaje}% de los robos ocurrieron donde había mucha gente.",
            CalculadoraRiesgo.Clima => $"{porcentaje}% de los robos ocurrieron con lluvia, neblina o tormenta.",
            CalculadoraRiesgo.Festividad => factor.Valor >= 1
                ? "Mañana es festivo: la víspera de un festivo suele tener más movimiento y más robos."
                : "La fecha elegida no es víspera de festivo.",
            _ => string.Empty,
        };
    }

    private static double Valor(IReadOnlyDictionary<string, double> valores, string nombre) =>
        valores.TryGetValue(nombre, out var v) ? v : 0;
}
