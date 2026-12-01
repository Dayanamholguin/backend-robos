using AppRobos.Backend.Riesgo;
using Xunit;

namespace BackEnd.Pruebas.Riesgo;

// Pruebas de la lectura de la respuesta de la API de festivos.
public class SincronizacionFestivosPruebas
{
    [Fact]
    public void LeeLosFestivosDelAnio()
    {
        const string json = """
            [
              { "date": "2026-01-01", "localName": "Año Nuevo", "name": "New Year's Day" },
              { "date": "2026-12-08", "localName": "Inmaculada Concepción", "name": "Immaculate Conception" }
            ]
            """;

        var festivos = SincronizacionFestivos.ExtraerFestivos(json, 2026);

        Assert.Equal(2, festivos.Count);
        Assert.Equal(new DateOnly(2026, 1, 1), festivos[0].Fecha);
        Assert.Equal("Año Nuevo", festivos[0].Nombre);
    }

    [Fact]
    public void IgnoraLasFechasDeOtroAnio()
    {
        const string json = """[ { "date": "2027-01-01", "localName": "Año Nuevo" } ]""";

        Assert.Empty(SincronizacionFestivos.ExtraerFestivos(json, 2026));
    }

    [Fact]
    public void UsaElNombreEnInglesSiNoHayLocal()
    {
        const string json = """[ { "date": "2026-07-20", "name": "Independence Day" } ]""";

        Assert.Equal("Independence Day", SincronizacionFestivos.ExtraerFestivos(json, 2026)[0].Nombre);
    }
}
