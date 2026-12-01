using AppRobos.Backend.Riesgo;
using Xunit;

namespace BackEnd.Pruebas.Riesgo;

// Pruebas de la descripción que compara dos zonas a una hora.
public class TextoComparacionPruebas
{
    private static RiesgoRespuestaDto Zona(int puntaje, int robos, params (string Nombre, double Valor, double Puntos)[] factores)
    {
        var lista = factores.Select(f => new FactorRiesgoDto(f.Nombre, 0, f.Valor, f.Puntos, null)).ToList();
        var clasificacion = CalculadoraRiesgo.Clasificar(puntaje);
        return new RiesgoRespuestaDto(puntaje, clasificacion, robos, 500, new DateOnly(2026, 11, 30), "21:30", null, "", [], lista);
    }

    [Fact]
    public void MismoPuntajeLoDiceSinNombrarUnaZonaMasPeligrosa()
    {
        var a = Zona(40, 3);
        var b = Zona(40, 5);

        var (descripcion, razones) = TextoComparacion.Generar("Prado", a, "Boston", b, "21:30");

        Assert.Contains("mismo riesgo", descripcion);
        Assert.Empty(razones);
    }

    [Fact]
    public void LaZonaConMasPuntajeSeDescribeComoMasPeligrosa()
    {
        var a = Zona(70, 9, (CalculadoraRiesgo.Concentracion, 1, 30));
        var b = Zona(30, 2, (CalculadoraRiesgo.Concentracion, 0.2, 6));

        var (descripcion, _) = TextoComparacion.Generar("Prado", a, "Boston", b, "21:30");

        Assert.StartsWith("Prado es más peligrosa que Boston a las 21:30: 70 frente a 30 de 100.", descripcion);
    }

    [Fact]
    public void LasRazonesSalenDeLosFactoresQueMasDifieren()
    {
        var a = Zona(70, 9,
            (CalculadoraRiesgo.UsoArma, 0.6, 3),
            (CalculadoraRiesgo.Iluminacion, 0.5, 2.5));
        var b = Zona(30, 2,
            (CalculadoraRiesgo.UsoArma, 0.1, 0.5),
            (CalculadoraRiesgo.Iluminacion, 0.5, 2.5));

        var (_, razones) = TextoComparacion.Generar("Prado", a, "Boston", b, "21:30");

        // Solo el uso de arma difiere; la iluminación es igual en las dos
        Assert.Single(razones);
        Assert.Contains("60% de los robos tuvo arma", razones[0]);
        Assert.Contains("10%", razones[0]);
    }

    [Fact]
    public void SiAmbasEstanEnHorarioCriticoLoDice()
    {
        var a = Zona(70, 9, (CalculadoraRiesgo.Horario, 1, 20));
        var b = Zona(30, 2, (CalculadoraRiesgo.Horario, 1, 20));

        var (descripcion, _) = TextoComparacion.Generar("Prado", a, "Boston", b, "23:00");

        Assert.Contains("Ambas están en horario crítico", descripcion);
    }

    [Fact]
    public void LaTablaTieneUnaFilaPorIndicadorConSiYPorcentaje()
    {
        var a = Zona(70, 9, (CalculadoraRiesgo.UsoArma, 0.6, 3), (CalculadoraRiesgo.Horario, 1, 20));
        var b = Zona(30, 2, (CalculadoraRiesgo.UsoArma, 0.1, 0.5), (CalculadoraRiesgo.Horario, 0, 0));

        var filas = TextoComparacion.Filas(a, b);

        Assert.Contains(filas, f => f.Indicador == "Uso de arma" && f.ValorA == "60%" && f.ValorB == "10%");
        Assert.Contains(filas, f => f.Indicador == "Horario crítico" && f.ValorA == "Sí" && f.ValorB == "No");
        Assert.Contains(filas, f => f.Indicador == "Puntaje (de 100)" && f.ValorA == "70" && f.ValorB == "30");
    }
}
