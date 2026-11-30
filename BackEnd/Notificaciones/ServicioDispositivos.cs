using AppRobos.Backend.Datos;
using AppRobos.Backend.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace AppRobos.Backend.Notificaciones;

// Registra y borra los teléfonos de cada ciudadano para las notificaciones push.
public class ServicioDispositivos
{
    private readonly ContextoAplicacion _contexto;
    private readonly ContextoSesionBaseDatos _sesionBd;
    private readonly TimeProvider _reloj;

    public ServicioDispositivos(ContextoAplicacion contexto, ContextoSesionBaseDatos sesionBd, TimeProvider reloj)
    {
        _contexto = contexto;
        _sesionBd = sesionBd;
        _reloj = reloj;
    }

    // Guarda el token del teléfono para la cuenta. Si el token ya estaba en otra cuenta
    // (la persona cerró sesión sin borrarlo, o entró con otra cuenta en el mismo teléfono), pasa a esta cuenta.
    public async Task RegistrarAsync(Guid usuarioId, string token, string plataforma, DateTimeOffset sesionExpiraEn, CancellationToken ct)
    {
        // La fila puede pertenecer a otra cuenta, y la seguridad de filas la ocultaría: se reasigna en modo sistema.
        _sesionBd.ActivarModoSistema();

        var ahora = _reloj.GetUtcNow();
        var existente = await _contexto.DispositivosNotificacion.FirstOrDefaultAsync(d => d.Token == token, ct);
        if (existente is null)
        {
            _contexto.DispositivosNotificacion.Add(new DispositivoNotificacion
            {
                Id = Guid.NewGuid(),
                UsuarioId = usuarioId,
                Token = token,
                Plataforma = plataforma,
                FechaRegistro = ahora,
                FechaActualizacion = ahora,
                SesionExpiraEn = sesionExpiraEn,
            });
        }
        else
        {
            existente.UsuarioId = usuarioId;
            existente.Plataforma = plataforma;
            existente.FechaActualizacion = ahora;
            existente.SesionExpiraEn = sesionExpiraEn;
        }

        await _contexto.SaveChangesAsync(ct);
    }

    // Quita el token de la cuenta, por ejemplo al cerrar sesión. Si no existe, no pasa nada.
    public async Task EliminarAsync(Guid usuarioId, string token, CancellationToken ct)
    {
        await _contexto.DispositivosNotificacion
            .Where(d => d.UsuarioId == usuarioId && d.Token == token)
            .ExecuteDeleteAsync(ct);
    }
}
