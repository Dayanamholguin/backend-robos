using AppRobos.Backend.Datos;
using Microsoft.EntityFrameworkCore;

namespace AppRobos.Backend.Ubicacion;

// Guarda o borra la ubicación actual del ciudadano. Solo escribe su propia fila (la seguridad de filas lo garantiza).
public class ServicioUbicacion
{
    private readonly ContextoAplicacion _contexto;
    private readonly TimeProvider _reloj;

    public ServicioUbicacion(ContextoAplicacion contexto, TimeProvider reloj)
    {
        _contexto = contexto;
        _reloj = reloj;
    }

    // Reemplaza la ubicación anterior del ciudadano por la nueva
    public async Task GuardarAsync(Guid usuarioId, double latitud, double longitud, CancellationToken ct)
    {
        var existente = await _contexto.UbicacionesCiudadanos.FirstOrDefaultAsync(u => u.UsuarioId == usuarioId, ct);
        var ahora = _reloj.GetUtcNow();
        if (existente is null)
        {
            _contexto.UbicacionesCiudadanos.Add(new UbicacionCiudadano
            {
                UsuarioId = usuarioId,
                Latitud = latitud,
                Longitud = longitud,
                FechaActualizacion = ahora,
            });
        }
        else
        {
            existente.Latitud = latitud;
            existente.Longitud = longitud;
            existente.FechaActualizacion = ahora;
        }
        await _contexto.SaveChangesAsync(ct);
    }

    // Deja de compartir la ubicación (la app lo pide al cerrar sesión o al desactivar el aviso)
    public async Task EliminarAsync(Guid usuarioId, CancellationToken ct)
    {
        await _contexto.UbicacionesCiudadanos
            .Where(u => u.UsuarioId == usuarioId)
            .ExecuteDeleteAsync(ct);
    }
}
