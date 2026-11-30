namespace AppRobos.Backend.Notificaciones;

// Configuración de Firebase (notificaciones FCM). La ruta del archivo de la cuenta de servicio
// se guarda en los secretos locales (dotnet user-secrets), nunca en el repositorio.
public class ConfiguracionFirebase
{
    // Sección de appsettings / secretos que se lee
    public const string NombreSeccion = "Firebase";

    // Ruta completa al JSON de la cuenta de servicio (Firebase Admin SDK)
    public string? RutaCredencial { get; set; }
}
