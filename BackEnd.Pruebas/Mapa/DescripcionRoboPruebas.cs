using AppRobos.Backend.Catalogos;
using AppRobos.Backend.Mapa;
using Xunit;

namespace BackEnd.Pruebas.Mapa;

// Pruebas de la descripción breve del robo: combinaciones de respuestas, campos faltantes
// y respuestas que no cuentan como dato. Usan las etiquetas y la marca CuentaComoDato reales del catálogo.
public class DescripcionRoboPruebas
{
    // Etiquetas y reglas de "cuenta como dato" tomadas de DefinicionesCatalogos
    private static (IReadOnlyDictionary<(string Catalogo, string Codigo), string> Etiquetas, OpcionesCargadas Opciones) Catalogos()
    {
        var etiquetas = new Dictionary<(string Catalogo, string Codigo), string>();
        var filas = new List<(string Catalogo, string Codigo, bool Habilitado, bool CuentaComoDato)>();

        foreach (var (catalogo, opciones) in DefinicionesCatalogos.Todos)
        {
            foreach (var opcion in opciones)
            {
                etiquetas[(catalogo, opcion.Codigo)] = opcion.Etiqueta;
                filas.Add((catalogo, opcion.Codigo, true, opcion.CuentaComoDato));
            }
        }

        return (etiquetas, new OpcionesCargadas(filas));
    }

    // Reporte sin ningún campo respondido; cada prueba agrega solo lo que necesita
    private static CamposDescripcionRobo Vacio() => new(
        FranjaHoraria: null,
        CondicionClima: null,
        IntensidadLluvia: null,
        VisibilidadEntorno: null,
        IluminacionLugar: null,
        AfluenciaPersonas: null,
        TipoLugar: null,
        ModalidadPercibida: null,
        UsoArma: null,
        ResultadoHecho: null);

    private static string Generar(CamposDescripcionRobo campos)
    {
        var (etiquetas, opciones) = Catalogos();
        return DescripcionRobo.Generar(campos, etiquetas, opciones);
    }

    [Fact]
    public void CombinacionCompletaArmaUnaDescripcionEnTresOraciones()
    {
        var campos = Vacio() with
        {
            FranjaHoraria = "NOCHE",
            CondicionClima = "LLUVIA_FUERTE",
            VisibilidadEntorno = "REDUCIDA",
            IluminacionLugar = "ALUMBRADO_ADECUADO",
            TipoLugar = "INSTITUCION_SALUD",
            AfluenciaPersonas = "MEDIA",
            ModalidadPercibida = "INTIMIDACION",
            UsoArma = "SI",
            ResultadoHecho = "SE_LLEVARON_BIENES",
        };

        Assert.Equal(
            "Ocurrió durante la noche, bajo lluvia fuerte y visibilidad reducida. " +
            "Tuvo lugar en una institución de salud, donde contaba con alumbrado público adecuado y una afluencia media de personas. " +
            "Se presentó bajo la modalidad de intimidación y hubo intervención de un arma.",
            Generar(campos));
    }

    [Fact]
    public void LaDescripcionNoInventaCausas()
    {
        var campos = Vacio() with
        {
            FranjaHoraria = "NOCHE",
            CondicionClima = "LLUVIA_FUERTE",
            VisibilidadEntorno = "MUY_REDUCIDA",
            IluminacionLugar = "SIN_ILUMINACION",
            TipoLugar = "PARQUE",
            AfluenciaPersonas = "BAJA",
            ModalidadPercibida = "INTIMIDACION",
            UsoArma = "NO",
        };

        var texto = Generar(campos).ToLowerInvariant();

        Assert.DoesNotContain("porque", texto);
        Assert.DoesNotContain("debido", texto);
        Assert.DoesNotContain("motivo", texto);
        Assert.DoesNotContain("causa", texto);
    }

    [Fact]
    public void SinNingunDatoDevuelveMensajeGeneral()
    {
        Assert.Equal("Sin detalles adicionales del hecho.", Generar(Vacio()));
    }

    [Fact]
    public void SoloFranjaGeneraLaOracionDeTiempo()
    {
        Assert.Equal("Ocurrió durante la noche.", Generar(Vacio() with { FranjaHoraria = "NOCHE" }));
    }

    [Theory]
    [InlineData("MADRUGADA", "Ocurrió durante la madrugada.")]
    [InlineData("MANANA", "Ocurrió durante la mañana.")]
    [InlineData("TARDE", "Ocurrió durante la tarde.")]
    [InlineData("NOCHE", "Ocurrió durante la noche.")]
    public void CadaFranjaTieneSuFrase(string franja, string esperado)
    {
        Assert.Equal(esperado, Generar(Vacio() with { FranjaHoraria = franja }));
    }

    [Fact]
    public void ClimaSinFranjaUsaElInicioElHecho()
    {
        Assert.Equal(
            "El hecho ocurrió con clima nublado.",
            Generar(Vacio() with { CondicionClima = "NUBLADO" }));
    }

    [Fact]
    public void LluviaSinFranjaUsaBajoLluvia()
    {
        Assert.Equal(
            "El hecho ocurrió bajo lluvia ligera.",
            Generar(Vacio() with { CondicionClima = "LLUVIA_LIGERA" }));
    }

    [Fact]
    public void IntensidadDeLluviaSinCondicionClimaSeUsaComoClima()
    {
        Assert.Equal(
            "Ocurrió durante la noche, con lluvia moderada.",
            Generar(Vacio() with { FranjaHoraria = "NOCHE", IntensidadLluvia = "MODERADA" }));
    }

    [Fact]
    public void SinLluviaNoAparecePorLaIntensidad()
    {
        Assert.Equal(
            "Ocurrió durante la noche.",
            Generar(Vacio() with { FranjaHoraria = "NOCHE", IntensidadLluvia = "SIN_LLUVIA" }));
    }

    [Fact]
    public void CondicionClimaTienePrioridadSobreLaIntensidad()
    {
        Assert.Equal(
            "Ocurrió durante la noche, bajo lluvia fuerte.",
            Generar(Vacio() with
            {
                FranjaHoraria = "NOCHE",
                CondicionClima = "LLUVIA_FUERTE",
                IntensidadLluvia = "LIGERA",
            }));
    }

    [Fact]
    public void SoloVisibilidadSeDescribeComoHecho()
    {
        Assert.Equal(
            "El hecho ocurrió con visibilidad reducida.",
            Generar(Vacio() with { VisibilidadEntorno = "REDUCIDA" }));
    }

    [Fact]
    public void RespuestasQueNoCuentanComoDatoSeOmiten()
    {
        // NO_SABE, NO_OBSERVADA, DESCONOCIDA y OTRO_LUGAR_CATEGORIZADO no cuentan como dato
        var campos = Vacio() with
        {
            FranjaHoraria = "NOCHE",
            CondicionClima = "NO_SABE",
            VisibilidadEntorno = "NO_SABE",
            IluminacionLugar = "NO_OBSERVADA",
            AfluenciaPersonas = "DESCONOCIDA",
            TipoLugar = "OTRO_LUGAR_CATEGORIZADO",
            UsoArma = "NO_SABE",
        };

        Assert.Equal("Ocurrió durante la noche.", Generar(campos));
    }

    [Fact]
    public void SoloRespuestasSinDatoDejanElMensajeGeneral()
    {
        var campos = Vacio() with
        {
            CondicionClima = "OTRO",
            IntensidadLluvia = "NO_SABE",
            VisibilidadEntorno = "NO_SABE",
            IluminacionLugar = "NO_OBSERVADA",
            AfluenciaPersonas = "DESCONOCIDA",
            TipoLugar = "OTRO_LUGAR_CATEGORIZADO",
            ModalidadPercibida = null,
            UsoArma = "NO_SABE",
        };

        Assert.Equal("Sin detalles adicionales del hecho.", Generar(campos));
    }

    [Fact]
    public void CodigoQueNoExisteEnElCatalogoSeOmite()
    {
        Assert.Equal(
            "Sin detalles adicionales del hecho.",
            Generar(Vacio() with { TipoLugar = "CODIGO_INVENTADO", FranjaHoraria = "CODIGO_INVENTADO" }));
    }

    [Fact]
    public void SoloLugarSinIluminacionNiAfluencia()
    {
        Assert.Equal("Tuvo lugar en una vivienda.", Generar(Vacio() with { TipoLugar = "VIVIENDA" }));
    }

    [Fact]
    public void SinIluminacionSeRedactaComoNegacion()
    {
        // Antes salía "contaba con sin iluminación"; ahora la frase niega la iluminación correctamente
        var campos = Vacio() with
        {
            TipoLugar = "ANDEN",
            IluminacionLugar = "SIN_ILUMINACION",
            AfluenciaPersonas = "MEDIA",
        };

        Assert.Equal(
            "Tuvo lugar en un andén, donde no tenía iluminación y una afluencia media de personas.",
            Generar(campos));
    }

    [Fact]
    public void NingunaDescripcionMuestraEtiquetasCrudas()
    {
        // Ninguna frase debe contener el texto del catálogo tal cual (por ejemplo, "Sin iluminación" o "Andén")
        var campos = Vacio() with
        {
            FranjaHoraria = "MADRUGADA",
            CondicionClima = "NEBLINA",
            VisibilidadEntorno = "MUY_REDUCIDA",
            IluminacionLugar = "SIN_ILUMINACION",
            AfluenciaPersonas = "ALTA",
            TipoLugar = "CAJERO_ENTIDAD_FINANCIERA",
            ModalidadPercibida = "ENGANO_DISTRACCION",
            UsoArma = "NO",
        };

        var texto = Generar(campos);

        Assert.DoesNotContain("contaba con sin", texto);
        Assert.DoesNotContain("Sin iluminación", texto);
        Assert.DoesNotContain("de tipo", texto);
        Assert.Contains("un cajero o una entidad financiera", texto);
    }

    [Fact]
    public void LugarSinTipoEmpiezaConLosDetalles()
    {
        var campos = Vacio() with
        {
            IluminacionLugar = "ALUMBRADO_ADECUADO",
            AfluenciaPersonas = "BAJA",
        };

        Assert.Equal(
            "El lugar contaba con alumbrado público adecuado y una afluencia baja de personas.",
            Generar(campos));
    }

    [Fact]
    public void SoloArmaSiGeneraUnaOracionCorrecta()
    {
        Assert.Equal("Hubo intervención de un arma.", Generar(Vacio() with { UsoArma = "SI" }));
    }

    [Fact]
    public void SoloArmaNoGeneraUnaOracionCorrecta()
    {
        Assert.Equal("No hubo intervención de un arma.", Generar(Vacio() with { UsoArma = "NO" }));
    }

    [Fact]
    public void SoloModalidadGeneraLaOracionDeHecho()
    {
        Assert.Equal(
            "Se presentó bajo la modalidad de intimidación.",
            Generar(Vacio() with { ModalidadPercibida = "INTIMIDACION" }));
    }

    [Fact]
    public void ModalidadConAusenciaDeArma()
    {
        Assert.Equal(
            "Se presentó bajo la modalidad de intimidación y no hubo intervención de un arma.",
            Generar(Vacio() with { ModalidadPercibida = "INTIMIDACION", UsoArma = "NO" }));
    }

    [Fact]
    public void ArmaNoSabeNoAparece()
    {
        Assert.Equal(
            "Se presentó bajo la modalidad de intimidación.",
            Generar(Vacio() with { ModalidadPercibida = "INTIMIDACION", UsoArma = "NO_SABE" }));
    }

    [Fact]
    public void OracionesFaltantesNoRompenLasDemas()
    {
        // Solo tiempo y arma: el lugar no tiene datos, así que no aparece su oración
        var campos = Vacio() with
        {
            FranjaHoraria = "MADRUGADA",
            UsoArma = "SI",
        };

        Assert.Equal("Ocurrió durante la madrugada. Hubo intervención de un arma.", Generar(campos));
    }

    [Fact]
    public void ResultadoSeDevuelveAparteCuandoCuentaComoDato()
    {
        var (etiquetas, opciones) = Catalogos();

        Assert.Equal("Se llevaron bienes", DescripcionRobo.Resultado("SE_LLEVARON_BIENES", etiquetas, opciones));
    }

    [Fact]
    public void ResultadoNuloOSinDatoNoSeMuestra()
    {
        var (etiquetas, opciones) = Catalogos();

        Assert.Null(DescripcionRobo.Resultado(null, etiquetas, opciones));
        Assert.Null(DescripcionRobo.Resultado("CODIGO_INVENTADO", etiquetas, opciones));
    }
}
