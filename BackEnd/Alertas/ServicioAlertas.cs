using AppRobos.Backend.Datos;
using AppRobos.Backend.Lugares;
using AppRobos.Backend.Mapa;
using AppRobos.Backend.Notificaciones;
using AppRobos.Backend.Reportes;
using AppRobos.Backend.Ubicacion;
using Microsoft.EntityFrameworkCore;

namespace AppRobos.Backend.Alertas;

// Genera las alertas de un reporte enviado: busca los lugares con alertas activas dentro del radio
// (con la función fn_lugares_con_alerta), guarda una alerta por lugar y manda la notificación push.
// Se ejecuta en modo sistema desde TrabajoAlertas.
public class ServicioAlertas
{
    // Ruta que abre la app al tocar la notificación
    private const string RutaAlertas = "/alertas";

    // Máximo de alertas guardadas por ciudadano. Al llegar una nueva se borra la más vieja.
    public const int MaximoAlertasPorCiudadano = 50;

    // Radio de aviso alrededor de la ubicación actual del ciudadano (provisional, ver requisitos 1.6.1)
    public const int RadioUbicacionMetros = 500;

    private readonly ContextoAplicacion _contexto;
    private readonly ServicioNotificaciones _notificaciones;
    private readonly TimeProvider _reloj;
    private readonly ILogger<ServicioAlertas> _registro;

    public ServicioAlertas(
        ContextoAplicacion contexto,
        ServicioNotificaciones notificaciones,
        TimeProvider reloj,
        ILogger<ServicioAlertas> registro)
    {
        _contexto = contexto;
        _notificaciones = notificaciones;
        _reloj = reloj;
        _registro = registro;
    }

    // Procesa un reporte enviado. Si no tiene ubicación o no hay lugares cerca, no hace nada.
    public async Task ProcesarReporteAsync(Guid reporteId, CancellationToken ct)
    {
        var reporte = await _contexto.Reportes
            .AsNoTracking()
            .Where(r => r.Id == reporteId && r.EstadoReporte == EstadosReporte.Enviado)
            .Select(r => new
            {
                r.Latitud,
                r.Longitud,
                r.FechaIncidente,
                r.UsuarioId,
                Categorias = r.Bienes.Select(b => b.CategoriaBien).ToList(),
            })
            .FirstOrDefaultAsync(ct);
        if (reporte is null || reporte.Latitud is null || reporte.Longitud is null)
        {
            return;
        }

        // Las ubicaciones vencidas (más de 2 horas) se borran: no se conserva historial
        var ahora = _reloj.GetUtcNow();
        await _contexto.UbicacionesCiudadanos
            .Where(u => u.FechaActualizacion < ahora - VigenciaUbicacion.Duracion)
            .ExecuteDeleteAsync(ct);

        var nuevas = new List<AlertaCiudadano>();
        nuevas.AddRange(await CrearAlertasDeLugaresAsync(reporteId, reporte.Latitud.Value, reporte.Longitud.Value, reporte.FechaIncidente, reporte.Categorias, ahora, ct));
        nuevas.AddRange(await CrearAlertasDeUbicacionAsync(reporteId, reporte.UsuarioId, reporte.Latitud.Value, reporte.Longitud.Value, reporte.FechaIncidente, reporte.Categorias, ahora, ct));

        if (nuevas.Count == 0)
        {
            return;
        }

        // Primero se guardan las alertas: quedan en la pantalla aunque la notificación falle
        _contexto.AlertasCiudadanos.AddRange(nuevas);
        await _contexto.SaveChangesAsync(ct);

        // Cada ciudadano conserva solo sus últimas 50 alertas: al llegar una nueva, se borra la más vieja
        await RecortarAlertasAsync(nuevas.Select(a => a.UsuarioId), ct);

        await NotificarAsync(nuevas, ct);
    }

    // Borra las alertas más viejas de cada ciudadano que pasen del máximo (se cuentan las leídas y las no leídas)
    private async Task RecortarAlertasAsync(IEnumerable<Guid> usuarios, CancellationToken ct)
    {
        var sobrantes = new List<AlertaCiudadano>();
        foreach (var usuarioId in usuarios.Distinct())
        {
            sobrantes.AddRange(await _contexto.AlertasCiudadanos
                .Where(a => a.UsuarioId == usuarioId)
                .OrderByDescending(a => a.FechaCreacion)
                .Skip(MaximoAlertasPorCiudadano)
                .ToListAsync(ct));
        }

        if (sobrantes.Count == 0)
        {
            return;
        }
        _contexto.AlertasCiudadanos.RemoveRange(sobrantes);
        await _contexto.SaveChangesAsync(ct);
    }

    // Alertas por lugares guardados cuyo radio contiene el punto del reporte (una por lugar y reporte)
    private async Task<List<AlertaCiudadano>> CrearAlertasDeLugaresAsync(
        Guid reporteId, double latitud, double longitud, DateOnly? fechaIncidente,
        List<string> categorias, DateTimeOffset ahora, CancellationToken ct)
    {
        var lugares = await _contexto.LugaresGuardados
            .FromSql($"SELECT * FROM fn_lugares_con_alerta({reporteId})")
            .AsNoTracking()
            .ToListAsync(ct);
        if (lugares.Count == 0)
        {
            return [];
        }

        // Si se reprocesa el mismo reporte, no se repite una alerta ya creada
        var yaCreadas = await _contexto.AlertasCiudadanos
            .Where(a => a.ReporteId == reporteId)
            .Select(a => a.LugarGuardadoId)
            .ToListAsync(ct);

        return lugares
            .Where(l => !yaCreadas.Contains(l.Id))
            .Select(lugar => new AlertaCiudadano
            {
                Id = Guid.NewGuid(),
                UsuarioId = lugar.UsuarioId,
                LugarGuardadoId = lugar.Id,
                ReporteId = reporteId,
                Titulo = $"Hurto cerca de {lugar.Nombre}",
                Mensaje = $"Se reportó un hurto a menos de {lugar.RadioMetros} m de tu lugar. Toca para ver los detalles.",
                Latitud = latitud,
                Longitud = longitud,
                FechaHechos = fechaIncidente,
                FechaCreacion = ahora,
                Leida = false,
                NombreLugar = lugar.Nombre,
                RadioMetros = lugar.RadioMetros,
                LatitudLugar = lugar.Latitud,
                LongitudLugar = lugar.Longitud,
                CategoriasBien = string.Join(",", categorias),
                DistanciaMetros = (int)Math.Round(DistanciaGeografica.MetrosEntre(lugar.Latitud, lugar.Longitud, latitud, longitud)),
            })
            .ToList();
    }

    // Alertas a los ciudadanos cuya ubicación actual vigente está dentro del radio del reporte.
    // No se avisa a quien hizo el reporte, ni dos veces por el mismo reporte.
    private async Task<List<AlertaCiudadano>> CrearAlertasDeUbicacionAsync(
        Guid reporteId, Guid autorId, double latitud, double longitud, DateOnly? fechaIncidente,
        List<string> categorias, DateTimeOffset ahora, CancellationToken ct)
    {
        var (deltaLatitud, deltaLongitud) = DistanciaGeografica.GradosParaRadio(RadioUbicacionMetros, latitud);
        var ubicaciones = await _contexto.UbicacionesCiudadanos
            .AsNoTracking()
            .Where(u => u.UsuarioId != autorId
                && u.FechaActualizacion >= ahora - VigenciaUbicacion.Duracion
                && u.Latitud >= latitud - deltaLatitud && u.Latitud <= latitud + deltaLatitud
                && u.Longitud >= longitud - deltaLongitud && u.Longitud <= longitud + deltaLongitud)
            .ToListAsync(ct);
        if (ubicaciones.Count == 0)
        {
            return [];
        }

        var yaAvisados = await _contexto.AlertasCiudadanos
            .Where(a => a.ReporteId == reporteId && a.LugarGuardadoId == null)
            .Select(a => a.UsuarioId)
            .ToListAsync(ct);

        var alertas = new List<AlertaCiudadano>();
        foreach (var ubicacion in ubicaciones)
        {
            var distancia = DistanciaGeografica.MetrosEntre(ubicacion.Latitud, ubicacion.Longitud, latitud, longitud);
            if (distancia > RadioUbicacionMetros || yaAvisados.Contains(ubicacion.UsuarioId))
            {
                continue;
            }

            alertas.Add(new AlertaCiudadano
            {
                Id = Guid.NewGuid(),
                UsuarioId = ubicacion.UsuarioId,
                LugarGuardadoId = null,
                ReporteId = reporteId,
                Titulo = "Hurto cerca de ti",
                Mensaje = $"Se reportó un hurto a menos de {RadioUbicacionMetros} m de donde estás. Toca para ver los detalles.",
                Latitud = latitud,
                Longitud = longitud,
                FechaHechos = fechaIncidente,
                FechaCreacion = ahora,
                Leida = false,
                NombreLugar = "Tu ubicación",
                RadioMetros = RadioUbicacionMetros,
                LatitudLugar = ubicacion.Latitud,
                LongitudLugar = ubicacion.Longitud,
                CategoriasBien = string.Join(",", categorias),
                DistanciaMetros = (int)Math.Round(distancia),
            });
        }
        return alertas;
    }

    // Manda la notificación a todos los teléfonos de cada ciudadano afectado.
    // Los tokens que Firebase marca como inválidos se borran.
    private async Task NotificarAsync(List<AlertaCiudadano> alertas, CancellationToken ct)
    {
        var usuarios = alertas.Select(a => a.UsuarioId).Distinct().ToList();
        // Solo se notifica a los teléfonos cuya sesión sigue vigente (60 minutos desde el ingreso).
        // La alerta igual queda guardada en la app.
        var ahora = _reloj.GetUtcNow();
        var dispositivos = await _contexto.DispositivosNotificacion
            .Where(d => usuarios.Contains(d.UsuarioId) && d.SesionExpiraEn != null && d.SesionExpiraEn > ahora)
            .ToListAsync(ct);

        // Diagnóstico: cuántos teléfonos hay para los ciudadanos afectados
        _registro.LogInformation(
            "Alertas a enviar: {Alertas}. Teléfonos registrados para esos ciudadanos: {Telefonos}.",
            alertas.Count,
            dispositivos.Count);

        var tokensInvalidos = new List<DispositivoNotificacion>();
        foreach (var alerta in alertas)
        {
            // Datos extra para abrir la app en la pantalla de alertas. Solo identificadores, sin datos personales.
            var datos = new Dictionary<string, string>
            {
                ["ruta"] = RutaAlertas,
                ["alertaId"] = alerta.Id.ToString(),
            };

            foreach (var dispositivo in dispositivos.Where(d => d.UsuarioId == alerta.UsuarioId))
            {
                var estado = await _notificaciones.EnviarAsync(dispositivo.Token, alerta.Titulo, alerta.Mensaje, datos, ct);
                _registro.LogInformation("Notificación a un teléfono del ciudadano: {Estado}.", estado);
                if (estado == EstadoEnvioNotificacion.TokenInvalido)
                {
                    tokensInvalidos.Add(dispositivo);
                }
            }
        }

        if (tokensInvalidos.Count > 0)
        {
            _contexto.DispositivosNotificacion.RemoveRange(tokensInvalidos);
            await _contexto.SaveChangesAsync(ct);
            _registro.LogInformation("Se borraron {Cantidad} tokens de notificación inválidos.", tokensInvalidos.Count);
        }
    }

    // Distancia en metros entre dos puntos de la Tierra (fórmula de Haversine). Solo para mostrar en la alerta.
    // Alertas de la cuenta, de la más reciente a la más antigua
    public async Task<List<AlertaCiudadano>> ListarAsync(Guid usuarioId, CancellationToken ct) =>
        await _contexto.AlertasCiudadanos
            .AsNoTracking()
            .Where(a => a.UsuarioId == usuarioId)
            .OrderByDescending(a => a.FechaCreacion)
            .Take(100)
            .ToListAsync(ct);

    // Cantidad de alertas que la cuenta todavía no ha visto (para el número de la campana del mapa)
    public async Task<int> ContarNoLeidasAsync(Guid usuarioId, CancellationToken ct) =>
        await _contexto.AlertasCiudadanos
            .CountAsync(a => a.UsuarioId == usuarioId && !a.Leida, ct);

    // Marca como leídas todas las alertas de la cuenta
    public async Task MarcarLeidasAsync(Guid usuarioId, CancellationToken ct)
    {
        await _contexto.AlertasCiudadanos
            .Where(a => a.UsuarioId == usuarioId && !a.Leida)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Leida, true), ct);
    }
}
