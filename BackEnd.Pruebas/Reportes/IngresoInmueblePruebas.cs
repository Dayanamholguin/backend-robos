using AppRobos.Backend.Reportes;
using Xunit;

namespace BackEnd.Pruebas.Reportes;

// Pruebas de cuándo se preguntan los accesos forzados: solo con un "Sí" a ingreso a un inmueble.
public class IngresoInmueblePruebas
{
    [Theory]
    [InlineData("SIN_AUTORIZACION", true)]
    [InlineData("CON_AUTORIZACION_INICIAL", true)]
    [InlineData("NO", false)]
    [InlineData("NO_SABE", false)]
    [InlineData("NO_APLICA", false)]
    [InlineData(null, false)]
    public void SoloElSiMuestraAccesosForzados(string? ingreso, bool esperado)
    {
        Assert.Equal(esperado, MapeadorReporte.IngresoConfirmado(ingreso));
    }
}
