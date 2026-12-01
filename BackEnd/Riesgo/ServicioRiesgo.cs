using AppRobos.Backend.Datos;
using AppRobos.Backend.Mapa;
using AppRobos.Backend.Reportes;
using AppRobos.Backend.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace AppRobos.Backend.Riesgo;

// Reúne los robos vigentes del radio alrededor de un punto y calcula el riesgo para la fecha y hora elegidas.
// Los datos de quien reporta no se usan ni se devuelven: solo condiciones del hecho.
public class ServicioRiesgo
{
    // Tipo de incidente que cuenta para el riesgo (igual que el mapa)
    private const string TipoRoboConsumado = "ROBO_CONSUMADO";

    // Franjas horarias críticas (requisitos 1.5): madrugada y noche
    private static readonly string[] FranjasCriticas = ["MADRUGADA", "NOCHE"];

    // Valores del catálogo que describen cada condición de riesgo
    private static readonly string[] ClimasAdversos = ["LLUVIA_LIGERA", "LLUVIA_FUERTE", "NEBLINA", "TORMENTA_ELECTRICA"];
    private static readonly string[] IluminacionesDeficientes = ["ALUMBRADO_DEFICIENTE", "SIN_ILUMINACION"];
    private static readonly string[] ModalidadesViolentas = ["INTIMIDACION", "AMENAZA_CON_ARMA", "FUERZA_FISICA"];
    private static readonly string[] LugaresPublicos = ["VIA_PUBLICA", "ANDEN", "PARQUE", "ESTACION_TRANSPORTE", "VEHICULO_TRANSPORTE_PUBLICO", "ESPACIO_DEPORTIVO"];

    private readonly ContextoAplicacion _contexto;
    private readonly ContextoSesionBaseDatos _sesionBd;

    public ServicioRiesgo(ContextoAplicacion contexto, ContextoSesionBaseDatos sesionBd)
    {
        _contexto = contexto;
        _sesionBd = sesionBd;
    }

    public async Task<RiesgoRespuestaDto> CalcularAsync(
        double latitud, double longitud, int radioMetros, DateOnly fecha, TimeOnly hora, CancellationToken ct)
    {
        // El análisis usa los robos de todos los ciudadanos, no solo los del usuario (igual que el mapa)
        _sesionBd.ActivarModoSistema();

        var inicioVigencia = VigenciaReportes.InicioVigencia(VigenciaReportes.HoyEnBogota());
        var (deltaLatitud, deltaLongitud) = DistanciaGeografica.GradosParaRadio(radioMetros, latitud);

        var filas = await _contexto.Reportes
            .AsNoTracking()
            .Where(r => r.EstadoReporte == EstadosReporte.Enviado
                && r.TipoIncidente == TipoRoboConsumado
                && r.Latitud != null && r.Longitud != null
                && r.Latitud >= latitud - deltaLatitud && r.Latitud <= latitud + deltaLatitud
                && r.Longitud >= longitud - deltaLongitud && r.Longitud <= longitud + deltaLongitud
                && r.FechaEnvio >= inicioVigencia)
            .Select(r => new
            {
                r.Latitud,
                r.Longitud,
                r.CondicionClima,
                r.IluminacionLugar,
                r.AfluenciaPersonas,
                r.UsoArma,
                r.ModalidadPercibida,
                r.TipoLugar,
                // Puntaje ICR del reporte (suma de sus criterios); el peso del robo es ICR / 100
                Icr = r.DetalleIcr.Sum(d => (decimal?)d.Puntaje) ?? 0m,
            })
            .ToListAsync(ct);

        var dentro = filas
            .Where(f => DistanciaGeografica.MetrosEntre(latitud, longitud, f.Latitud!.Value, f.Longitud!.Value) <= radioMetros)
            .ToList();

        var reportes = dentro.Select(f => new ReporteParaRiesgo(
            Peso: Math.Min(1, (double)f.Icr / 100),
            ClimaAdverso: ClimasAdversos.Contains(f.CondicionClima),
            IluminacionDeficiente: IluminacionesDeficientes.Contains(f.IluminacionLugar),
            AfluenciaAlta: f.AfluenciaPersonas == "ALTA",
            UsoArma: f.UsoArma == "SI",
            ModalidadViolenta: ModalidadesViolentas.Contains(f.ModalidadPercibida),
            EspacioPublico: LugaresPublicos.Contains(f.TipoLugar)))
            .ToList();

        var pesos = await _contexto.PesosRiesgo.AsNoTracking().ToDictionaryAsync(p => p.Factor, p => p.Peso, ct);
        var umbral = await LeerEnteroAsync(ClavesConfiguracion.UmbralConcentracionRiesgo, 10, ct);

        var franja = MapeadorReporte.FranjaDeHora(hora);
        var horaCritica = franja is not null && FranjasCriticas.Contains(franja);
        var diaFestivo = await _contexto.DiasFestivos.AnyAsync(d => d.Fecha == fecha, ct);
        // Víspera de festivo: el día siguiente al elegido es festivo
        var visperaFestivo = await _contexto.DiasFestivos.AnyAsync(d => d.Fecha == fecha.AddDays(1), ct);

        var resultado = CalculadoraRiesgo.Calcular(reportes, pesos, horaCritica, diaFestivo, umbral, visperaFestivo);
        var texto = TextoRiesgo.Generar(resultado);

        return new RiesgoRespuestaDto(
            Puntaje: resultado.Puntaje,
            Clasificacion: resultado.Clasificacion,
            RobosConsiderados: resultado.RobosConsiderados,
            RadioMetros: radioMetros,
            Fecha: fecha,
            Hora: hora.ToString("HH:mm"),
            Mensaje: resultado.RobosConsiderados == 0 ? "Sin datos suficientes: no hay robos vigentes en esta zona." : null,
            Explicacion: texto.Explicacion,
            Recomendaciones: texto.Recomendaciones,
            Factores: resultado.Factores
                .Select(f => new FactorRiesgoDto(
                    f.Nombre,
                    f.Peso,
                    Math.Round(f.Valor, 3),
                    Math.Round(f.Puntos, 2),
                    texto.Factores.GetValueOrDefault(f.Nombre)))
                .ToList());
    }

    // Compara el riesgo de dos zonas para la misma fecha y hora, con la descripción de por qué una es más peligrosa
    public async Task<ComparacionRiesgoDto> CompararAsync(
        string nombreA, double latitudA, double longitudA,
        string nombreB, double latitudB, double longitudB,
        int radioMetros, DateOnly fecha, TimeOnly hora, CancellationToken ct)
    {
        var a = await CalcularAsync(latitudA, longitudA, radioMetros, fecha, hora, ct);
        var b = await CalcularAsync(latitudB, longitudB, radioMetros, fecha, hora, ct);
        var (descripcion, razones) = TextoComparacion.Generar(nombreA, a, nombreB, b, a.Hora);
        return new ComparacionRiesgoDto(
            nombreA, nombreB, a.Hora, a, b, descripcion, razones, TextoComparacion.Filas(a, b));
    }

    // Lee un parámetro numérico de ConfiguracionSistema; si falta o no es válido, usa el valor por defecto
    private async Task<int> LeerEnteroAsync(string clave, int porDefecto, CancellationToken ct)
    {
        var valor = await _contexto.ConfiguracionSistema
            .AsNoTracking()
            .Where(c => c.Clave == clave)
            .Select(c => c.Valor)
            .FirstOrDefaultAsync(ct);
        return int.TryParse(valor, out var numero) ? numero : porDefecto;
    }
}

// Resultado del riesgo para la app
public sealed record RiesgoRespuestaDto(
    int Puntaje,
    string Clasificacion,
    int RobosConsiderados,
    int RadioMetros,
    DateOnly Fecha,
    string Hora,
    string? Mensaje,
    string Explicacion,
    IReadOnlyList<string> Recomendaciones,
    IReadOnlyList<FactorRiesgoDto> Factores);

// Un factor del riesgo: cuánto vale (0 a 1), cuánto pesa y cuántos puntos aporta
public sealed record FactorRiesgoDto(string Nombre, int Peso, double Valor, double Puntos, string? Texto);
