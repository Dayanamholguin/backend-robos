using System.Globalization;
using System.Text.Json;
using AppRobos.Backend.Datos;
using Microsoft.EntityFrameworkCore;

namespace AppRobos.Backend.Riesgo;

// Trae los días festivos de Colombia desde la API pública y los guarda en la tabla DiasFestivos.
// La app nunca llama a esta API: solo lee la base.
public class SincronizacionFestivos
{
    private const string UrlBase = "https://nagerholidays.com/api/v4/Holidays/CO";

    private readonly HttpClient _cliente;
    private readonly ContextoAplicacion _contexto;
    private readonly ILogger<SincronizacionFestivos> _registro;

    public SincronizacionFestivos(HttpClient cliente, ContextoAplicacion contexto, ILogger<SincronizacionFestivos> registro)
    {
        _cliente = cliente;
        _contexto = contexto;
        _registro = registro;
    }

    // Reemplaza los festivos de un año por los que devuelve la API. Si la API no responde, no borra nada.
    public async Task SincronizarAsync(int anio, CancellationToken ct)
    {
        var respuesta = await _cliente.GetAsync($"{UrlBase}/{anio}", ct);
        respuesta.EnsureSuccessStatusCode();
        var texto = await respuesta.Content.ReadAsStringAsync(ct);

        var festivos = ExtraerFestivos(texto, anio);
        if (festivos.Count == 0)
        {
            _registro.LogWarning("La API de festivos no devolvió días para {Anio}.", anio);
            return;
        }

        var inicio = new DateOnly(anio, 1, 1);
        var fin = inicio.AddYears(1);
        await _contexto.DiasFestivos
            .Where(d => d.Fecha >= inicio && d.Fecha < fin)
            .ExecuteDeleteAsync(ct);
        _contexto.DiasFestivos.AddRange(festivos);
        await _contexto.SaveChangesAsync(ct);

        _registro.LogInformation("Festivos de {Anio} sincronizados: {Cantidad}.", anio, festivos.Count);
    }

    // Lee la respuesta JSON: una lista de objetos con "date" (yyyy-MM-dd) y "localName" o "name"
    public static List<DiaFestivo> ExtraerFestivos(string json, int anio)
    {
        var resultado = new List<DiaFestivo>();
        using var documento = JsonDocument.Parse(json);
        foreach (var elemento in documento.RootElement.EnumerateArray())
        {
            if (!elemento.TryGetProperty("date", out var fechaTexto)
                || !DateOnly.TryParseExact(fechaTexto.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
                || fecha.Year != anio)
            {
                continue;
            }

            var nombre = elemento.TryGetProperty("localName", out var local) ? local.GetString() : null;
            nombre ??= elemento.TryGetProperty("name", out var nombreIngles) ? nombreIngles.GetString() : "Festivo";
            resultado.Add(new DiaFestivo { Fecha = fecha, Nombre = nombre!.Length > 160 ? nombre[..160] : nombre });
        }
        return resultado.DistinctBy(d => d.Fecha).ToList();
    }
}

// Sincroniza los festivos del año actual y del siguiente al iniciar la API, y después una vez al día.
public class TrabajoFestivos : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(24);

    private readonly IServiceScopeFactory _fabricaAmbitos;
    private readonly ILogger<TrabajoFestivos> _registro;

    public TrabajoFestivos(IServiceScopeFactory fabricaAmbitos, ILogger<TrabajoFestivos> registro)
    {
        _fabricaAmbitos = fabricaAmbitos;
        _registro = registro;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var ambito = _fabricaAmbitos.CreateScope();
                var sincronizacion = ambito.ServiceProvider.GetRequiredService<SincronizacionFestivos>();
                var anio = DateTime.UtcNow.AddHours(-5).Year;
                await sincronizacion.SincronizarAsync(anio, ct);
                await sincronizacion.SincronizarAsync(anio + 1, ct);
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // Sin internet o con la API caída, se intenta de nuevo al día siguiente; la app sigue funcionando
                _registro.LogWarning(error, "No se pudieron sincronizar los festivos.");
            }

            await Task.Delay(Intervalo, ct);
        }
    }
}
