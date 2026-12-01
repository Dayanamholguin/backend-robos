using AppRobos.Backend.Mapa;
using Xunit;

namespace BackEnd.Pruebas.Mapa;

// Pruebas de la versión de los robos: cada reporte la sube y un reinicio no la vuelve a 0.
public class VersionMapaRobosPruebas
{
    [Fact]
    public void IncrementarSubeLaVersion()
    {
        var version = new VersionMapaRobos();
        var antes = version.Valor;

        version.Incrementar();

        Assert.Equal(antes + 1, version.Valor);
    }

    [Fact]
    public void UnNuevoArranqueNoRepiteLaVersionAnterior()
    {
        // Dos "procesos" distintos no deben arrancar con la misma versión
        var primero = new VersionMapaRobos();
        Thread.Sleep(5);
        var segundo = new VersionMapaRobos();

        Assert.NotEqual(primero.Valor, segundo.Valor);
    }
}
