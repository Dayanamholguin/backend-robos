using AppRobos.Backend.Mapa;
using Xunit;

namespace BackEnd.Pruebas.Mapa;

// Pruebas de la revalidación del mapa: la copia del teléfono solo sirve si su versión es la actual.
public class RevalidacionMapaPruebas
{
    [Fact]
    public void LaEtiquetaVaEntreComillas()
    {
        Assert.Equal("\"v12\"", RevalidacionMapa.EtiquetaVersion(12));
    }

    [Fact]
    public void MismaVersionCoincide()
    {
        Assert.True(RevalidacionMapa.CoincideConVersion("\"v3\"", 3));
    }

    [Fact]
    public void VersionDistintaNoCoincide()
    {
        Assert.False(RevalidacionMapa.CoincideConVersion("\"v2\"", 3));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SinCabeceraNoCoincide(string? cabecera)
    {
        Assert.False(RevalidacionMapa.CoincideConVersion(cabecera, 3));
    }

    [Fact]
    public void ListaDeEtiquetasCoincideSiIncluyeLaActual()
    {
        Assert.True(RevalidacionMapa.CoincideConVersion("\"v1\", \"v3\"", 3));
    }

    [Fact]
    public void EtiquetaDebilTambienCoincide()
    {
        Assert.True(RevalidacionMapa.CoincideConVersion("W/\"v3\"", 3));
    }

    [Fact]
    public void VersionCeroSeComparaComoCualquierOtra()
    {
        Assert.True(RevalidacionMapa.CoincideConVersion("\"v0\"", 0));
        Assert.False(RevalidacionMapa.CoincideConVersion("\"v10\"", 1));
    }
}
