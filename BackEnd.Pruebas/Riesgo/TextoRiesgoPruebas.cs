using AppRobos.Backend.Riesgo;
using Xunit;

namespace BackEnd.Pruebas.Riesgo;

// Pruebas del texto del riesgo: sin datos, zona tranquila y zona con varios factores.
public class TextoRiesgoPruebas
{
    private static readonly IReadOnlyDictionary<string, int> Pesos = new Dictionary<string, int>
    {
        [CalculadoraRiesgo.Concentracion] = 30, [CalculadoraRiesgo.Horario] = 20, [CalculadoraRiesgo.DiaSemana] = 10,
        [CalculadoraRiesgo.Modalidad] = 10, [CalculadoraRiesgo.UsoArma] = 5, [CalculadoraRiesgo.TipoZona] = 5,
        [CalculadoraRiesgo.Iluminacion] = 5, [CalculadoraRiesgo.Afluencia] = 5, [CalculadoraRiesgo.Clima] = 5,
        [CalculadoraRiesgo.Festividad] = 5,
    };

    [Fact]
    public void SinDatosLoDiceSinDarFalsaTranquilidad()
    {
        var texto = TextoRiesgo.Generar(CalculadoraRiesgo.Calcular([], Pesos, true, true, 10));

        Assert.Contains("No hay robos vigentes", texto.Explicacion);
        Assert.Contains("no significa que no haya riesgo", texto.Explicacion);
        Assert.Empty(texto.Factores);
    }

    [Fact]
    public void ZonaConRiesgoAltoIncluyeRecomendacionesYFestividad()
    {
        var reportes = Enumerable.Range(0, 10)
            .Select(_ => new ReporteParaRiesgo(1, true, true, true, true, true, true))
            .ToList();

        var texto = TextoRiesgo.Generar(CalculadoraRiesgo.Calcular(reportes, Pesos, true, true, 10));

        Assert.Contains("10 robos vigentes", texto.Explicacion);
        Assert.Contains("riesgo es alto", texto.Explicacion);
        Assert.Contains("madrugada o de noche", texto.Recomendaciones[0]);
        Assert.Contains("123", texto.Recomendaciones[^1]);
        Assert.Contains("no es víspera de festivo", texto.Factores[CalculadoraRiesgo.Festividad]);
        Assert.Contains("100% de los robos tuvieron arma", texto.Factores[CalculadoraRiesgo.UsoArma]);
    }

    [Fact]
    public void ZonaTranquilaDaUnaRecomendacionGeneral()
    {
        var reportes = new List<ReporteParaRiesgo> { new(0.2, false, false, false, false, false, false) };

        var texto = TextoRiesgo.Generar(CalculadoraRiesgo.Calcular(reportes, Pesos, false, false, 10));

        Assert.Contains("no hay un factor que destaque", texto.Recomendaciones[0]);
    }

    [Fact]
    public void UnSoloRoboUsaSingularEnLaExplicacion()
    {
        var reportes = new List<ReporteParaRiesgo> { new(1, false, false, false, false, false, false) };

        var texto = TextoRiesgo.Generar(CalculadoraRiesgo.Calcular(reportes, Pesos, false, false, 10));

        Assert.StartsWith("En el radio de 500 m hay 1 robo vigente.", texto.Explicacion);
    }

    [Fact]
    public void LaVisperaDeFestivoSeExplicaYRecomienda()
    {
        var reportes = new List<ReporteParaRiesgo> { new(1, false, false, false, false, false, false) };

        var texto = TextoRiesgo.Generar(CalculadoraRiesgo.Calcular(reportes, Pesos, false, false, 10, visperaFestivo: true));

        Assert.Contains("Mañana es festivo", texto.Factores[CalculadoraRiesgo.Festividad]);
        Assert.Contains(texto.Recomendaciones, r => r.StartsWith("Mañana es festivo"));
    }
}
