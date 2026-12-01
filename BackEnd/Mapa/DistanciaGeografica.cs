namespace AppRobos.Backend.Mapa;

// Cálculos de distancia sobre la superficie de la Tierra, en metros.
public static class DistanciaGeografica
{
    private const double RadioTierraMetros = 6_371_000.0;

    // Distancia en línea recta (fórmula de Haversine) entre dos coordenadas en grados
    public static double MetrosEntre(double latitud1, double longitud1, double latitud2, double longitud2)
    {
        var dLat = Radianes(latitud2 - latitud1);
        var dLon = Radianes(longitud2 - longitud1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
            + Math.Cos(Radianes(latitud1)) * Math.Cos(Radianes(latitud2)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * RadioTierraMetros * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    // Diferencia en grados de latitud y de longitud que cubre un radio en metros, para prefiltrar con un rectángulo
    public static (double DeltaLatitud, double DeltaLongitud) GradosParaRadio(double radioMetros, double latitud)
    {
        var deltaLatitud = radioMetros / 111_320.0;
        var deltaLongitud = radioMetros / (111_320.0 * Math.Cos(Radianes(latitud)));
        return (deltaLatitud, deltaLongitud);
    }

    private static double Radianes(double grados) => grados * Math.PI / 180.0;
}
