using System.Threading.Channels;

namespace AppRobos.Backend.Alertas;

// Cola en memoria de los reportes enviados que hay que revisar contra los lugares guardados.
// Así el envío del reporte responde de inmediato y las alertas se generan en segundo plano.
public class ColaAlertas
{
    private readonly Channel<Guid> _canal = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions
    {
        SingleReader = true,
    });

    // Agrega un reporte enviado a la cola
    public void Encolar(Guid reporteId) => _canal.Writer.TryWrite(reporteId);

    // Lector que usa el trabajo en segundo plano
    public ChannelReader<Guid> Lector => _canal.Reader;
}
