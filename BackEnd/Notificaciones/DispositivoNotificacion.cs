namespace AppRobos.Backend.Notificaciones;

// Teléfono de un ciudadano que puede recibir notificaciones push (token de FCM).
// Un token pertenece a un solo ciudadano a la vez. Se borra al cerrar sesión o cuando Firebase lo marca como inválido.
public class DispositivoNotificacion
{
    public Guid Id { get; set; }

    // Cuenta dueña del dispositivo
    public Guid UsuarioId { get; set; }

    // Token que entrega Firebase al instalar la app en el teléfono
    public string Token { get; set; } = string.Empty;

    // Sistema del dispositivo: "android" por ahora
    public string Plataforma { get; set; } = string.Empty;

    public DateTimeOffset FechaRegistro { get; set; }

    public DateTimeOffset FechaActualizacion { get; set; }

    // Momento en que vence la sesión con la que se registró el teléfono (60 minutos desde el ingreso).
    // Solo se envían notificaciones mientras esta fecha no haya pasado.
    public DateTimeOffset? SesionExpiraEn { get; set; }
}
