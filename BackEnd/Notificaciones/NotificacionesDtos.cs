using System.ComponentModel.DataAnnotations;

namespace AppRobos.Backend.Notificaciones;

// Datos que la app envía para registrar el teléfono.
public sealed record DispositivoEntradaDto(
    [Required, StringLength(512, MinimumLength = 10)] string Token,
    [Required, StringLength(20)] string Plataforma);
