using AppRobos.Backend.Riesgo;
using Xunit;

namespace BackEnd.Pruebas.Riesgo;

// Pruebas del cálculo del riesgo: pesos, umbral, clasificación y casos sin datos.
public class CalculadoraRiesgoPruebas
{
    // Pesos confirmados en los requisitos 1.5 (suman 100)
    private static readonly IReadOnlyDictionary<string, int> Pesos = new Dictionary<string, int>
    {
        [CalculadoraRiesgo.Concentracion] = 30,
        [CalculadoraRiesgo.Horario] = 20,
        [CalculadoraRiesgo.DiaSemana] = 10,
        [CalculadoraRiesgo.Modalidad] = 10,
        [CalculadoraRiesgo.UsoArma] = 5,
        [CalculadoraRiesgo.TipoZona] = 5,
        [CalculadoraRiesgo.Iluminacion] = 5,
        [CalculadoraRiesgo.Afluencia] = 5,
        [CalculadoraRiesgo.Clima] = 5,
        [CalculadoraRiesgo.Festividad] = 5,
    };

    private static ReporteParaRiesgo Neutro(double peso = 1) =>
        new(peso, false, false, false, false, false, false);

    [Fact]
    public void LosPesosConfirmadosSumanCien()
    {
        Assert.Equal(100, Pesos.Values.Sum());
    }

    [Fact]
    public void SinRobosEnElRadioElRiesgoEsCeroBajo()
    {
        var resultado = CalculadoraRiesgo.Calcular([], Pesos, horaCritica: true, diaFestivo: true, umbralConcentracion: 10);

        Assert.Equal(0, resultado.Puntaje);
        Assert.Equal("Bajo", resultado.Clasificacion);
        Assert.Equal(0, resultado.RobosConsiderados);
    }

    [Fact]
    public void ConDiezRobosLaConcentracionDaSusTreintaPuntos()
    {
        var reportes = Enumerable.Range(0, 10).Select(_ => Neutro()).ToList();

        var resultado = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: false, diaFestivo: false, umbralConcentracion: 10);

        Assert.Equal(30, resultado.Factores.Single(f => f.Nombre == CalculadoraRiesgo.Concentracion).Puntos, 6);
    }

    [Fact]
    public void CincoRobosDanLaMitadDeLaConcentracion()
    {
        var reportes = Enumerable.Range(0, 5).Select(_ => Neutro()).ToList();

        var resultado = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: false, diaFestivo: false, umbralConcentracion: 10);

        Assert.Equal(15, resultado.Factores.Single(f => f.Nombre == CalculadoraRiesgo.Concentracion).Puntos, 6);
    }

    [Fact]
    public void MasDeUmbralNoPasaDeTreintaPuntos()
    {
        var reportes = Enumerable.Range(0, 50).Select(_ => Neutro()).ToList();

        var resultado = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: false, diaFestivo: false, umbralConcentracion: 10);

        Assert.Equal(30, resultado.Factores.Single(f => f.Nombre == CalculadoraRiesgo.Concentracion).Puntos, 6);
    }

    [Fact]
    public void LaHoraCriticaSumaVeintePuntos()
    {
        var reportes = new List<ReporteParaRiesgo> { Neutro() };

        var conHora = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: true, diaFestivo: false, umbralConcentracion: 10);
        var sinHora = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: false, diaFestivo: false, umbralConcentracion: 10);

        Assert.Equal(20, conHora.Puntaje - sinHora.Puntaje);
    }

    [Fact]
    public void UnDiaFestivoSumaDiezPuntos()
    {
        var reportes = new List<ReporteParaRiesgo> { Neutro() };

        var festivo = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: false, diaFestivo: true, umbralConcentracion: 10);
        var normal = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: false, diaFestivo: false, umbralConcentracion: 10);

        Assert.Equal(10, festivo.Puntaje - normal.Puntaje);
    }

    [Fact]
    public void LaProporcionUsaLosPesosDelIcrYNoLaCantidad()
    {
        // Dos robos: uno con ICR alto con arma, uno con ICR bajo sin arma. Proporción de arma = 0,9 / (0,9 + 0,1) = 90%
        var reportes = new List<ReporteParaRiesgo>
        {
            new(0.9, false, false, false, true, false, false),
            new(0.1, false, false, false, false, false, false),
        };

        var resultado = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: false, diaFestivo: false, umbralConcentracion: 10);

        Assert.Equal(0.9, resultado.Factores.Single(f => f.Nombre == CalculadoraRiesgo.UsoArma).Valor, 6);
    }

    [Fact]
    public void LaVisperaDeFestivoSumaCincoPuntos()
    {
        var reportes = new List<ReporteParaRiesgo> { Neutro() };

        var vispera = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: false, diaFestivo: false, umbralConcentracion: 10, visperaFestivo: true);
        var normal = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: false, diaFestivo: false, umbralConcentracion: 10, visperaFestivo: false);

        Assert.Equal(5, vispera.Puntaje - normal.Puntaje);
    }

    [Fact]
    public void UnFestivoNoEsVisperaDeOtroFestivo()
    {
        // Festividad mide solo la víspera: el propio día festivo cuenta en Día de la semana, no aquí
        var reportes = new List<ReporteParaRiesgo> { Neutro() };

        var resultado = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: false, diaFestivo: true, umbralConcentracion: 10, visperaFestivo: false);

        Assert.Equal(0, resultado.Factores.Single(f => f.Nombre == CalculadoraRiesgo.Festividad).Puntos);
        Assert.Equal(10, resultado.Factores.Single(f => f.Nombre == CalculadoraRiesgo.DiaSemana).Puntos);
    }

    [Theory]
    [InlineData(0, "Bajo")]
    [InlineData(19, "Bajo")]
    [InlineData(20, "Medio")]
    [InlineData(78, "Medio")]
    [InlineData(79, "Alto")]
    [InlineData(100, "Alto")]
    public void LaClasificacionRespetaLosRangos(int puntaje, string esperada)
    {
        Assert.Equal(esperada, CalculadoraRiesgo.Clasificar(puntaje));
    }

    [Fact]
    public void ElPuntajeNuncaPasaDeCien()
    {
        var reportes = Enumerable.Range(0, 100)
            .Select(_ => new ReporteParaRiesgo(1, true, true, true, true, true, true))
            .ToList();

        var resultado = CalculadoraRiesgo.Calcular(reportes, Pesos, horaCritica: true, diaFestivo: true, umbralConcentracion: 10);

        Assert.InRange(resultado.Puntaje, 0, 100);
    }
}
