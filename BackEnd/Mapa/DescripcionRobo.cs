using AppRobos.Backend.Catalogos;

namespace AppRobos.Backend.Mapa;

// Campos del reporte que sirven para describir el robo en el mapa.
public sealed record CamposDescripcionRobo(
    string? FranjaHoraria,
    string? CondicionClima,
    string? IntensidadLluvia,
    string? VisibilidadEntorno,
    string? IluminacionLugar,
    string? AfluenciaPersonas,
    string? TipoLugar,
    string? ModalidadPercibida,
    string? UsoArma,
    string? ResultadoHecho);

// Genera una descripción breve en español con frases escritas a mano (sin inteligencia artificial).
// Los datos se agrupan en tres oraciones: tiempo y clima, lugar y hecho. Cada oración aparece solo si
// tiene al menos un dato válido. Las respuestas que no cuentan como dato (CuentaComoDato = FALSE, como
// "No sabe" o "Prefiere no responder") se omiten, y los códigos sin frase tampoco se muestran.
public static class DescripcionRobo
{
    public static string Generar(
        CamposDescripcionRobo campos,
        IReadOnlyDictionary<(string Catalogo, string Codigo), string> etiquetas,
        OpcionesCargadas opciones)
    {
        var dato = new DatoValido(opciones);

        var oraciones = new List<string>();
        var tiempoYClima = OracionTiempoYClima(campos, dato);
        var lugar = OracionLugar(campos, dato);
        var hecho = OracionHecho(campos, dato);

        if (tiempoYClima is not null) oraciones.Add(tiempoYClima);
        if (lugar is not null) oraciones.Add(lugar);
        if (hecho is not null) oraciones.Add(hecho);

        return oraciones.Count == 0
            ? "Sin detalles adicionales del hecho."
            : string.Join(" ", oraciones);
    }

    // Resultado del hecho (por ejemplo, "Se llevaron bienes"), solo si cuenta como dato.
    // Se muestra aparte de la descripción, con la etiqueta del catálogo.
    public static string? Resultado(
        string? codigo,
        IReadOnlyDictionary<(string Catalogo, string Codigo), string> etiquetas,
        OpcionesCargadas opciones)
    {
        if (codigo is null || !opciones.EsDato("ResultadoHecho", codigo))
        {
            return null;
        }
        return etiquetas.TryGetValue(("ResultadoHecho", codigo), out var etiqueta) ? etiqueta : null;
    }

    // "Ocurrió durante la noche, bajo lluvia fuerte, con visibilidad muy reducida."
    private static string? OracionTiempoYClima(CamposDescripcionRobo c, DatoValido dato)
    {
        var franja = dato.Frase("FranjaHoraria", c.FranjaHoraria, FrasesDescripcionRobo.Franja);

        // Si hay condición climática se usa; si no, la intensidad de la lluvia (salvo "Sin lluvia")
        var clima = dato.Frase("CondicionClima", c.CondicionClima, FrasesDescripcionRobo.Clima)
            ?? dato.Frase("IntensidadLluvia", c.IntensidadLluvia, FrasesDescripcionRobo.IntensidadLluvia);
        var visibilidad = dato.Frase("VisibilidadEntorno", c.VisibilidadEntorno, FrasesDescripcionRobo.Visibilidad);

        // La visibilidad se une con "y" al clima o a la lluvia; si está sola, lleva "con"
        var partes = new List<string>();
        if (clima is not null) partes.Add(clima);
        if (visibilidad is not null) partes.Add(partes.Count > 0 ? visibilidad : "con " + visibilidad);

        if (franja is null && partes.Count == 0)
        {
            return null;
        }

        var cuerpo = partes.Count == 2 ? partes[0] + " y " + partes[1] : string.Join("", partes);
        if (franja is not null)
        {
            return "Ocurrió " + franja + (cuerpo.Length > 0 ? ", " + cuerpo : string.Empty) + ".";
        }
        return "El hecho ocurrió " + cuerpo + ".";
    }

    // "Tuvo lugar en una vía pública, donde contaba con alumbrado público adecuado y una afluencia media de personas."
    private static string? OracionLugar(CamposDescripcionRobo c, DatoValido dato)
    {
        var tipo = dato.Frase("TipoLugar", c.TipoLugar, FrasesDescripcionRobo.TipoLugar);
        var iluminacion = dato.Frase("IluminacionLugar", c.IluminacionLugar, FrasesDescripcionRobo.Iluminacion);
        var afluencia = dato.Frase("AfluenciaPersonas", c.AfluenciaPersonas, FrasesDescripcionRobo.Afluencia);

        if (tipo is null && iluminacion is null && afluencia is null)
        {
            return null;
        }

        if (tipo is null)
        {
            // Sin tipo de lugar, la oración empieza con "El lugar" (o describe la afluencia al final)
            if (iluminacion is not null && afluencia is not null) return $"El lugar {iluminacion} y {afluencia}.";
            if (iluminacion is not null) return $"El lugar {iluminacion}.";
            return $"Había {afluencia} en el lugar.";
        }

        if (iluminacion is not null && afluencia is not null) return $"Tuvo lugar en {tipo}, donde {iluminacion} y {afluencia}.";
        if (iluminacion is not null) return $"Tuvo lugar en {tipo}, donde {iluminacion}.";
        if (afluencia is not null) return $"Tuvo lugar en {tipo}, con {afluencia}.";
        return $"Tuvo lugar en {tipo}.";
    }

    // "Se presentó bajo la modalidad de intimidación y hubo intervención de un arma."
    private static string? OracionHecho(CamposDescripcionRobo c, DatoValido dato)
    {
        var modalidad = dato.Frase("ModalidadPercibida", c.ModalidadPercibida, FrasesDescripcionRobo.Modalidad);
        var arma = FraseArma(c.UsoArma, dato);

        if (modalidad is null && arma is null)
        {
            return null;
        }
        if (modalidad is null)
        {
            // Sin modalidad, la frase sobre el arma empieza en mayúscula: "Hubo intervención de un arma."
            return char.ToUpperInvariant(arma![0]) + arma[1..] + ".";
        }
        return arma is null
            ? $"Se presentó bajo la modalidad de {modalidad}."
            : $"Se presentó bajo la modalidad de {modalidad} y {arma}.";
    }

    // "hubo intervención de un arma" / "no hubo intervención de un arma", solo si la respuesta es Sí o No
    private static string? FraseArma(string? codigo, DatoValido dato)
    {
        if (!dato.EsValido("SiNoNoSabe", codigo))
        {
            return null;
        }
        return codigo == "SI" ? "hubo intervención de un arma" : "no hubo intervención de un arma";
    }

    // Acceso a las respuestas del reporte: solo cuentan las que son dato y tienen frase escrita
    private sealed class DatoValido(OpcionesCargadas opciones)
    {
        public bool EsValido(string catalogo, string? codigo) =>
            codigo is not null && opciones.EsDato(catalogo, codigo);

        public string? Frase(string catalogo, string? codigo, IReadOnlyDictionary<string, string> frases)
        {
            if (!EsValido(catalogo, codigo))
            {
                return null;
            }
            return frases.TryGetValue(codigo!, out var frase) ? frase : null;
        }
    }
}
