namespace AppRobos.Backend.Mapa;

// Frases en español para describir cada respuesta del reporte. Se escriben a mano para que la redacción
// sea natural (género, artículos y concordancia). No se usan las etiquetas del catálogo dentro de las oraciones:
// si un código no tiene frase, ese dato se omite de la descripción en vez de mostrar texto mal armado.
public static class FrasesDescripcionRobo
{
    // Franja horaria: "Ocurrió durante la noche"
    public static readonly IReadOnlyDictionary<string, string> Franja = new Dictionary<string, string>
    {
        ["MADRUGADA"] = "durante la madrugada",
        ["MANANA"] = "durante la mañana",
        ["TARDE"] = "durante la tarde",
        ["NOCHE"] = "durante la noche",
    };

    // Condición climática: "con clima nublado" o "bajo lluvia fuerte"
    public static readonly IReadOnlyDictionary<string, string> Clima = new Dictionary<string, string>
    {
        ["SOLEADO"] = "con clima soleado",
        ["PARCIALMENTE_NUBLADO"] = "con clima parcialmente nublado",
        ["NUBLADO"] = "con clima nublado",
        ["LLUVIA_LIGERA"] = "bajo lluvia ligera",
        ["LLUVIA_FUERTE"] = "bajo lluvia fuerte",
        ["TORMENTA_ELECTRICA"] = "con tormenta eléctrica",
        ["NEBLINA"] = "con neblina",
    };

    // Intensidad de la lluvia, solo cuando no hay condición climática: "con lluvia moderada"
    public static readonly IReadOnlyDictionary<string, string> IntensidadLluvia = new Dictionary<string, string>
    {
        ["LIGERA"] = "con lluvia ligera",
        ["MODERADA"] = "con lluvia moderada",
        ["FUERTE"] = "con lluvia fuerte",
    };

    // Visibilidad, como frase nominal: "visibilidad reducida" (se une con "y" al clima o a la lluvia)
    public static readonly IReadOnlyDictionary<string, string> Visibilidad = new Dictionary<string, string>
    {
        ["BUENA"] = "buena visibilidad",
        ["REDUCIDA"] = "visibilidad reducida",
        ["MUY_REDUCIDA"] = "visibilidad muy reducida",
    };

    // Tipo de lugar, después de "Tuvo lugar en": "Tuvo lugar en un andén"
    public static readonly IReadOnlyDictionary<string, string> TipoLugar = new Dictionary<string, string>
    {
        ["VIA_PUBLICA"] = "una vía pública",
        ["ANDEN"] = "un andén",
        ["PARQUE"] = "un parque",
        ["ESTACION_TRANSPORTE"] = "una estación de transporte",
        ["VEHICULO_TRANSPORTE_PUBLICO"] = "un vehículo de transporte público",
        ["VIVIENDA"] = "una vivienda",
        ["UNIDAD_RESIDENCIAL"] = "una unidad residencial",
        ["ESTABLECIMIENTO_COMERCIAL"] = "un establecimiento comercial",
        ["OFICINA"] = "una oficina",
        ["INSTITUCION_EDUCATIVA"] = "una institución educativa",
        ["INSTITUCION_SALUD"] = "una institución de salud",
        ["CAJERO_ENTIDAD_FINANCIERA"] = "un cajero o una entidad financiera",
        ["CENTRO_COMERCIAL"] = "un centro comercial",
        ["ESPACIO_DEPORTIVO"] = "un espacio deportivo",
    };

    // Iluminación del lugar, como cláusula con verbo: "contaba con alumbrado público adecuado" o "no tenía iluminación"
    public static readonly IReadOnlyDictionary<string, string> Iluminacion = new Dictionary<string, string>
    {
        ["ALUMBRADO_ADECUADO"] = "contaba con alumbrado público adecuado",
        ["ALUMBRADO_DEFICIENTE"] = "contaba con alumbrado deficiente",
        ["SIN_ILUMINACION"] = "no tenía iluminación",
        ["LUZ_NATURAL"] = "había luz natural",
    };

    // Afluencia de personas, como frase nominal: "una afluencia media de personas"
    public static readonly IReadOnlyDictionary<string, string> Afluencia = new Dictionary<string, string>
    {
        ["BAJA"] = "una afluencia baja de personas",
        ["MEDIA"] = "una afluencia media de personas",
        ["ALTA"] = "una afluencia alta de personas",
    };

    // Modalidad, después de "bajo la modalidad de": "bajo la modalidad de arrebato"
    public static readonly IReadOnlyDictionary<string, string> Modalidad = new Dictionary<string, string>
    {
        ["ARREBATO"] = "arrebato",
        ["RAPONAZO"] = "raponazo",
        ["COSQUILLEO_SUSTRACCION"] = "cosquilleo o sustracción sin advertencia",
        ["INTIMIDACION"] = "intimidación",
        ["AMENAZA_CON_ARMA"] = "amenaza con arma",
        ["FUERZA_FISICA"] = "fuerza física",
        ["INGRESO_NO_AUTORIZADO_INMUEBLE"] = "ingreso no autorizado a un inmueble",
        ["FORZAMIENTO_CERRADURA_ACCESO"] = "forzamiento de cerradura o acceso",
        ["ENGANO_DISTRACCION"] = "engaño o distracción",
        ["SUSTRACCION_OBJETO_DESATENDIDO"] = "sustracción de objeto desatendido",
        ["ACCESO_NO_AUTORIZADO_VEHICULO"] = "acceso no autorizado a un vehículo",
    };
}
