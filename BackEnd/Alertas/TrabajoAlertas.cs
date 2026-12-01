using AppRobos.Backend.Seguridad;

namespace AppRobos.Backend.Alertas;

// Procesa en segundo plano los reportes enviados de la cola: busca lugares cercanos,
// crea las alertas y manda las notificaciones. Corre sin usuario, así que usa modo sistema
// para poder leer los lugares de todos los ciudadanos.
public class TrabajoAlertas : BackgroundService
{
    private readonly ColaAlertas _cola;
    private readonly IServiceScopeFactory _fabricaAmbitos;
    private readonly ILogger<TrabajoAlertas> _registro;

    public TrabajoAlertas(ColaAlertas cola, IServiceScopeFactory fabricaAmbitos, ILogger<TrabajoAlertas> registro)
    {
        _cola = cola;
        _fabricaAmbitos = fabricaAmbitos;
        _registro = registro;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await foreach (var reporteId in _cola.Lector.ReadAllAsync(ct))
        {
            try
            {
                using var ambito = _fabricaAmbitos.CreateScope();
                ambito.ServiceProvider.GetRequiredService<ContextoSesionBaseDatos>().ActivarModoSistema();
                await ambito.ServiceProvider.GetRequiredService<ServicioAlertas>().ProcesarReporteAsync(reporteId, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception excepcion)
            {
                // Un reporte que falla no detiene la cola
                _registro.LogError(excepcion, "No se pudieron generar las alertas del reporte {ReporteId}.", reporteId);
            }
        }
    }
}
