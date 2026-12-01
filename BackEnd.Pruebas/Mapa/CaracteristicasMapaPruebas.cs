using AppRobos.Backend.Mapa;
using AppRobos.Backend.Reportes;
using Xunit;

namespace BackEnd.Pruebas.Mapa;

// Pruebas de la lista de características filtrables del mapa.
public class CaracteristicasMapaPruebas
{
    [Fact]
    public void LosNombresDeLaUrlNoSeRepiten()
    {
        var nombres = CaracteristicasMapa.Todas.Select(c => c.Parametro).ToList();

        Assert.Equal(nombres.Count, nombres.Distinct().Count());
    }

    [Fact]
    public void LosCamposNoSeRepiten()
    {
        var campos = CaracteristicasMapa.Todas.Select(c => c.Campo).ToList();

        Assert.Equal(campos.Count, campos.Distinct().Count());
    }

    [Fact]
    public void CadaCaracteristicaSeAplicaSinError()
    {
        var reportes = new List<Reporte>().AsQueryable();

        foreach (var caracteristica in CaracteristicasMapa.Todas)
        {
            var consulta = CaracteristicasMapa.Aplicar(reportes, caracteristica.Campo, ["UNO"]);
            Assert.NotNull(consulta);
        }
    }

    [Fact]
    public void UnCampoDesconocidoSeRechaza()
    {
        var reportes = new List<Reporte>().AsQueryable();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CaracteristicasMapa.Aplicar(reportes, "CampoInventado", ["UNO"]));
    }
}
