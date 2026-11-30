using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Options;

namespace AppRobos.Backend.Notificaciones;

// Resultado de intentar enviar una notificación a un teléfono.
public enum EstadoEnvioNotificacion
{
    // Firebase la aceptó
    Enviada,

    // El token ya no sirve (la app se desinstaló o el token venció): conviene borrarlo
    TokenInvalido,

    // No se pudo enviar por otra razón, o Firebase no está configurado
    NoEnviada,
}

// Envía notificaciones push a los teléfonos con Firebase Cloud Messaging (FCM).
// Si la credencial no está configurada, no envía nada y lo deja anotado en el log.
public class ServicioNotificaciones
{
    private readonly FirebaseMessaging? _mensajeria;
    private readonly ILogger<ServicioNotificaciones> _log;

    public ServicioNotificaciones(IOptions<ConfiguracionFirebase> opciones, ILogger<ServicioNotificaciones> log)
    {
        _log = log;
        var ruta = opciones.Value.RutaCredencial;

        if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
        {
            _log.LogWarning("Firebase no está configurado: falta la ruta de la cuenta de servicio (Firebase:RutaCredencial).");
            return;
        }

        // La aplicación de Firebase se crea una sola vez por proceso
        if (FirebaseApp.DefaultInstance is null)
        {
            FirebaseApp.Create(new AppOptions
            {
                Credential = GoogleCredential.FromFile(ruta),
            });
        }
        _mensajeria = FirebaseMessaging.DefaultInstance;
    }

    // Indica si hay credenciales y el servicio puede enviar
    public bool Configurado => _mensajeria is not null;

    // Envía una notificación a un teléfono y devuelve el resultado
    public async Task<EstadoEnvioNotificacion> EnviarAsync(
        string token,
        string titulo,
        string cuerpo,
        IReadOnlyDictionary<string, string>? datos,
        CancellationToken ct)
    {
        if (_mensajeria is null)
        {
            return EstadoEnvioNotificacion.NoEnviada;
        }

        var mensaje = new Message
        {
            Token = token,
            Notification = new Notification { Title = titulo, Body = cuerpo },
            Data = datos,
        };

        try
        {
            await _mensajeria.SendAsync(mensaje, ct);
            return EstadoEnvioNotificacion.Enviada;
        }
        catch (FirebaseMessagingException ex) when (ex.MessagingErrorCode is MessagingErrorCode.Unregistered or MessagingErrorCode.InvalidArgument)
        {
            // El token ya no corresponde a una app instalada; no se reintenta
            _log.LogInformation("Token de notificación inválido ({Codigo}); se borrará.", ex.MessagingErrorCode);
            return EstadoEnvioNotificacion.TokenInvalido;
        }
        catch (FirebaseMessagingException ex)
        {
            // Otros errores (red, cuota) no borran el token
            _log.LogWarning(ex, "Firebase no aceptó la notificación: {Codigo}", ex.MessagingErrorCode);
            return EstadoEnvioNotificacion.NoEnviada;
        }
    }
}
