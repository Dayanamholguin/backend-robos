using AppRobos.Backend.Mapa;
using Xunit;

namespace BackEnd.Pruebas.Mapa;

// Pruebas de la vigencia de los reportes: 2 años desde la fecha del incidente.
public class VigenciaReportesPruebas
{
    [Fact]
    public void LaVigenciaEsDeDosAnios()
    {
        Assert.Equal(2, VigenciaReportes.AniosVigencia);
    }

    [Fact]
    public void FechaMinimaRestaDosAnios()
    {
        Assert.Equal(new DateOnly(2024, 11, 29), VigenciaReportes.FechaMinima(new DateOnly(2026, 11, 29)));
    }

    [Fact]
    public void InicioVigenciaSeGuardaEnUtc()
    {
        // PostgreSQL (timestamptz) solo acepta desfase 0 con Npgsql
        var inicio = VigenciaReportes.InicioVigencia(new DateOnly(2026, 11, 29));

        Assert.Equal(TimeSpan.Zero, inicio.Offset);
        // Medianoche del 29/11/2024 en Colombia son las 05:00 UTC
        Assert.Equal(new DateTime(2024, 11, 29, 5, 0, 0, DateTimeKind.Utc), inicio.UtcDateTime);
    }

    [Fact]
    public void FechaMinimaEnBisiestoNoFallaElDiaVeintinueve()
    {
        // 29 de febrero de 2028 menos 2 años cae en 28 de febrero de 2026 (2026 no es bisiesto)
        Assert.Equal(new DateOnly(2026, 2, 28), VigenciaReportes.FechaMinima(new DateOnly(2028, 2, 29)));
    }
}
