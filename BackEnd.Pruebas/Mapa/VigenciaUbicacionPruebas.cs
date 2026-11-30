using AppRobos.Backend.Ubicacion;
using Xunit;

namespace BackEnd.Pruebas.Mapa;

// Pruebas de la vigencia de la ubicación actual: 2 horas desde que la app la envió.
public class VigenciaUbicacionPruebas
{
    private static readonly DateTimeOffset Ahora = new(2026, 11, 29, 12, 0, 0, TimeSpan.FromHours(-5));

    [Fact]
    public void UnaUbicacionRecienteEsVigente()
    {
        Assert.True(VigenciaUbicacion.EsVigente(Ahora.AddMinutes(-5), Ahora));
    }

    [Fact]
    public void UnaUbicacionDeMasDeDosHorasNoEsVigente()
    {
        Assert.False(VigenciaUbicacion.EsVigente(Ahora.AddHours(-2).AddMinutes(-1), Ahora));
    }

    [Fact]
    public void ExactamenteDosHorasTodaviaEsVigente()
    {
        Assert.True(VigenciaUbicacion.EsVigente(Ahora.AddHours(-2), Ahora));
    }
}
