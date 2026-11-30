using AppRobos.Backend.Catalogos;
using AppRobos.Backend.Mapa;
using Xunit;

namespace BackEnd.Pruebas.Mapa;

// Pruebas de cobertura de las frases: todo código del catálogo que cuenta como dato debe tener su frase escrita.
public class FrasesDescripcionRoboCoberturaPruebas
{
    [Theory]
    [InlineData("FranjaHoraria", nameof(FrasesDescripcionRobo.Franja))]
    [InlineData("CondicionClima", nameof(FrasesDescripcionRobo.Clima))]
    [InlineData("VisibilidadEntorno", nameof(FrasesDescripcionRobo.Visibilidad))]
    [InlineData("TipoLugar", nameof(FrasesDescripcionRobo.TipoLugar))]
    [InlineData("IluminacionLugar", nameof(FrasesDescripcionRobo.Iluminacion))]
    [InlineData("AfluenciaPersonas", nameof(FrasesDescripcionRobo.Afluencia))]
    [InlineData("ModalidadPercibida", nameof(FrasesDescripcionRobo.Modalidad))]
    public void TodoCodigoQueCuentaComoDatoTieneFrase(string catalogo, string nombreDiccionario)
    {
        var frases = ObtenerDiccionario(nombreDiccionario);
        var faltantes = DefinicionesCatalogos.Todos[catalogo]
            .Where(opcion => opcion.CuentaComoDato)
            .Select(opcion => opcion.Codigo)
            .Where(codigo => !frases.ContainsKey(codigo))
            .ToList();

        Assert.Empty(faltantes);
    }

    [Fact]
    public void IntensidadDeLluviaTieneFraseParaCadaNivelConLluvia()
    {
        // "Sin lluvia" no genera frase; los demás niveles sí
        var frases = FrasesDescripcionRobo.IntensidadLluvia;
        Assert.Contains("LIGERA", frases.Keys);
        Assert.Contains("MODERADA", frases.Keys);
        Assert.Contains("FUERTE", frases.Keys);
        Assert.DoesNotContain("SIN_LLUVIA", frases.Keys);
    }

    private static IReadOnlyDictionary<string, string> ObtenerDiccionario(string nombre) => nombre switch
    {
        nameof(FrasesDescripcionRobo.Franja) => FrasesDescripcionRobo.Franja,
        nameof(FrasesDescripcionRobo.Clima) => FrasesDescripcionRobo.Clima,
        nameof(FrasesDescripcionRobo.Visibilidad) => FrasesDescripcionRobo.Visibilidad,
        nameof(FrasesDescripcionRobo.TipoLugar) => FrasesDescripcionRobo.TipoLugar,
        nameof(FrasesDescripcionRobo.Iluminacion) => FrasesDescripcionRobo.Iluminacion,
        nameof(FrasesDescripcionRobo.Afluencia) => FrasesDescripcionRobo.Afluencia,
        nameof(FrasesDescripcionRobo.Modalidad) => FrasesDescripcionRobo.Modalidad,
        _ => throw new ArgumentException(nombre),
    };
}
