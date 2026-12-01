using AppRobos.Backend.Estadisticas;
using Xunit;

namespace BackEnd.Pruebas.Estadisticas;

// Pruebas del cálculo de estadísticas: periodos, horas, días, modalidades, arma y conclusiones.
public class CalculoEstadisticasPruebas
{
    private static readonly DateOnly Hoy = new(2026, 11, 30);
    private static readonly IReadOnlyDictionary<string, string> Etiquetas = new Dictionary<string, string>
    {
        ["ARREBATO"] = "Arrebato",
        ["INTIMIDACION"] = "Intimidación",
    };

    private static RoboEstadistico Robo(int diasAtras, TimeOnly? hora = null, string? modalidad = null, string? arma = null, int? barrio = null) =>
        new(Hoy.AddDays(-diasAtras), hora, modalidad, arma, barrio);

    [Fact]
    public void SinRobosTodosLosConteosSonCero()
    {
        var (resumen, top) = CalculoEstadisticas.Calcular([], Hoy, Etiquetas);

        Assert.Equal(0, resumen.ReportesUltimoMes);
        Assert.Equal(0, resumen.ReportesMesAnterior);
        Assert.Null(resumen.VariacionPorcentual);
        Assert.Empty(top);
        Assert.Contains("No hay robos vigentes", resumen.Conclusiones[0]);
    }

    [Fact]
    public void SeparaEmUltimoMesYMesAnterior()
    {
        var robos = new List<RoboEstadistico>
        {
            Robo(0), Robo(29),       // último mes
            Robo(30), Robo(59),      // mes anterior
            Robo(60),                // fuera de ambos periodos
        };

        var (resumen, _) = CalculoEstadisticas.Calcular(robos, Hoy, Etiquetas);

        Assert.Equal(2, resumen.ReportesUltimoMes);
        Assert.Equal(2, resumen.ReportesMesAnterior);
        Assert.Equal(0.0, resumen.VariacionPorcentual);
    }

    [Fact]
    public void LaVariacionCalculaElPorcentajeFrenteAlMesAnterior()
    {
        var robos = new List<RoboEstadistico> { Robo(1), Robo(2), Robo(3), Robo(40) };

        var (resumen, _) = CalculoEstadisticas.Calcular(robos, Hoy, Etiquetas);

        Assert.Equal(3, resumen.ReportesUltimoMes);
        Assert.Equal(1, resumen.ReportesMesAnterior);
        Assert.Equal(200.0, resumen.VariacionPorcentual);
        Assert.Contains("subieron un 200% frente al mes anterior", resumen.Conclusiones[0]);
    }

    [Fact]
    public void LaSerieTieneUnValorPorDiaConElDiaDeHoyAlFinal()
    {
        var robos = new List<RoboEstadistico> { Robo(0), Robo(0), Robo(4) };

        var (resumen, _) = CalculoEstadisticas.Calcular(robos, Hoy, Etiquetas);

        Assert.Equal(CalculoEstadisticas.DiasPorPeriodo, resumen.SerieUltimoMes.Count);
        Assert.Equal(2, resumen.SerieUltimoMes[^1]);
        Assert.Equal(1, resumen.SerieUltimoMes[^5]);
    }

    [Fact]
    public void LasHorasSeAgrupanEnBloquesDeDosHoras()
    {
        var robos = new List<RoboEstadistico>
        {
            Robo(1, new TimeOnly(19, 30)),  // bloque 9 (18–19)
            Robo(2, new TimeOnly(18, 5)),   // bloque 9
            Robo(3, new TimeOnly(3, 0)),    // bloque 1
            Robo(4),                        // sin hora: no entra en las horas
        };

        var (resumen, _) = CalculoEstadisticas.Calcular(robos, Hoy, Etiquetas);

        Assert.Equal(12, resumen.PorBloqueDeDosHoras.Count);
        Assert.Equal(2, resumen.PorBloqueDeDosHoras[9]);
        Assert.Equal(1, resumen.PorBloqueDeDosHoras[1]);
        Assert.Equal(3, resumen.PorBloqueDeDosHoras.Sum());
    }

    [Fact]
    public void LaFranjaCriticaEsLaQueMasReportesTiene()
    {
        var robos = new List<RoboEstadistico>
        {
            Robo(1, new TimeOnly(20, 0)),
            Robo(2, new TimeOnly(21, 0)),
            Robo(3, new TimeOnly(9, 0)),
        };

        var (resumen, _) = CalculoEstadisticas.Calcular(robos, Hoy, Etiquetas);

        Assert.Equal("Noche", resumen.HorarioCriticoEtiqueta);
        Assert.Contains("La franja de noche concentra el 66.7%", resumen.Conclusiones[1]);
    }

    [Fact]
    public void LosDiasDeLaSemanaVanDeLunesADomingo()
    {
        // 30 de noviembre de 2026 es lunes
        var robos = new List<RoboEstadistico> { Robo(0) };

        var (resumen, _) = CalculoEstadisticas.Calcular(robos, Hoy, Etiquetas);

        Assert.Equal(7, resumen.PorDiaSemana.Count);
        Assert.Equal(1, resumen.PorDiaSemana[0]);
    }

    [Fact]
    public void LasModalidadesSeOrdenanYUsanLaEtiquetaDelCatalogo()
    {
        var robos = new List<RoboEstadistico>
        {
            Robo(1, modalidad: "ARREBATO"),
            Robo(2, modalidad: "ARREBATO"),
            Robo(3, modalidad: "INTIMIDACION"),
        };

        var (resumen, _) = CalculoEstadisticas.Calcular(robos, Hoy, Etiquetas);

        Assert.Equal("Arrebato", resumen.Modalidades[0].Etiqueta);
        Assert.Equal(2, resumen.Modalidades[0].Cantidad);
        Assert.Equal(66.7, resumen.Modalidades[0].Porcentaje);
        Assert.Equal("Intimidación", resumen.Modalidades[1].Etiqueta);
    }

    [Fact]
    public void ElUsoDeArmaSeSeparaEnConArmaSinArmaYNoSeSabe()
    {
        var robos = new List<RoboEstadistico>
        {
            Robo(1, arma: "SI"),
            Robo(2, arma: "NO"),
            Robo(3, arma: "NO_SABE"),
            Robo(4),
        };

        var (resumen, _) = CalculoEstadisticas.Calcular(robos, Hoy, Etiquetas);

        Assert.Equal(1, resumen.ConArma);
        Assert.Equal(1, resumen.SinArma);
        Assert.Equal(2, resumen.NoSeSabe);
    }

    [Fact]
    public void LosBarriosTopSonLosTresConMasReportes()
    {
        var robos = new List<RoboEstadistico>
        {
            Robo(1, barrio: 10), Robo(2, barrio: 10), Robo(3, barrio: 10),
            Robo(4, barrio: 20), Robo(5, barrio: 20),
            Robo(6, barrio: 30),
            Robo(7, barrio: 40),
        };

        var (_, top) = CalculoEstadisticas.Calcular(robos, Hoy, Etiquetas);

        Assert.Equal(3, top.Count);
        Assert.Equal((10, 3), top[0]);
        Assert.Equal((20, 2), top[1]);
    }
}
