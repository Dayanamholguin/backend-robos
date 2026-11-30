using AppRobos.Backend.Dtos;
using AppRobos.Backend.Reportes;
using Xunit;

namespace BackEnd.Pruebas.Reportes;

// Pruebas de la regla de lesiones: gravedad y atención médica solo existen con lesiones "Sí".
public class LesionesPruebas
{
    private static Reporte Mapear(string? lesiones)
    {
        var dto = new ReporteEntradaDto
        {
            LesionesFisicas = lesiones,
            GravedadPercibida = "LEVES",
            AtencionMedica = "SI",
        };
        var reporte = new Reporte();
        MapeadorReporte.Aplicar(dto, reporte, texto => texto);
        return reporte;
    }

    [Theory]
    [InlineData("NO")]
    [InlineData("NO_SABE")]
    [InlineData("PREFIERE_NO_RESPONDER")]
    [InlineData(null)]
    public void SinLesionesNoSeGuardanGravedadNiAtencion(string? lesiones)
    {
        var reporte = Mapear(lesiones);

        Assert.Null(reporte.GravedadPercibida);
        Assert.Null(reporte.AtencionMedica);
    }

    [Fact]
    public void ConLesionesSiSeGuardanGravedadYAtencion()
    {
        var reporte = Mapear("SI");

        Assert.Equal("LEVES", reporte.GravedadPercibida);
        Assert.Equal("SI", reporte.AtencionMedica);
    }

    [Fact]
    public void SinLesionesElEnvioNoPideGravedadNiAtencion()
    {
        var reporte = Mapear("NO");

        var errores = ValidadorEnvioReporte.Validar(reporte, cedulaRegistrada: true);

        Assert.DoesNotContain(errores, e => e.Contains("gravedad", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(errores, e => e.Contains("atención médica", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ConLesionesSinGravedadElEnvioSiLaPide()
    {
        var reporte = new Reporte { LesionesFisicas = "SI", AtencionMedica = "SI" };

        var errores = ValidadorEnvioReporte.Validar(reporte, cedulaRegistrada: true);

        Assert.Contains(errores, e => e.Contains("gravedad", StringComparison.OrdinalIgnoreCase));
    }
}
