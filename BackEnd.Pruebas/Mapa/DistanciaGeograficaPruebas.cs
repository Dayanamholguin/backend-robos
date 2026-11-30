using AppRobos.Backend.Mapa;
using Xunit;

namespace BackEnd.Pruebas.Mapa;

// Pruebas de la distancia entre coordenadas (usada para robos cercanos y el buffer).
public class DistanciaGeograficaPruebas
{
    [Fact]
    public void MismoPuntoDaCero()
    {
        Assert.Equal(0, DistanciaGeografica.MetrosEntre(6.2442, -75.5812, 6.2442, -75.5812), 3);
    }

    [Fact]
    public void UnGradoDeLatitudEsCercaDe111Kilometros()
    {
        var metros = DistanciaGeografica.MetrosEntre(6.0, -75.5, 7.0, -75.5);
        Assert.InRange(metros, 111_000, 111_400);
    }

    [Fact]
    public void LaDistanciaEsSimetrica()
    {
        var ida = DistanciaGeografica.MetrosEntre(6.2442, -75.5812, 6.2500, -75.5700);
        var vuelta = DistanciaGeografica.MetrosEntre(6.2500, -75.5700, 6.2442, -75.5812);
        Assert.Equal(ida, vuelta, 6);
    }

    [Fact]
    public void UnRectanguloDeRadioCubreElRadioEnMetros()
    {
        // Un punto a exactamente 500 m al norte queda en el borde del rectángulo de 500 m
        var (deltaLat, _) = DistanciaGeografica.GradosParaRadio(500, 6.2442);
        var metros = DistanciaGeografica.MetrosEntre(6.2442, -75.5812, 6.2442 + deltaLat, -75.5812);
        Assert.InRange(metros, 499, 501);
    }
}
