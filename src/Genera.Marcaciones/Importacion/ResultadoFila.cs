using System.Diagnostics.CodeAnalysis;
using Genera.Marcaciones.Dominio;

namespace Genera.Marcaciones.Importacion;

public sealed class ResultadoFila
{
    private ResultadoFila(Marcacion? marcacion, Rechazo? rechazo)
    {
        Marcacion = marcacion;
        Rechazo = rechazo;
    }

    public Marcacion? Marcacion { get; }

    public Rechazo? Rechazo { get; }

    [MemberNotNullWhen(true, nameof(Marcacion))]
    [MemberNotNullWhen(false, nameof(Rechazo))]
    public bool EsValida => Marcacion is not null;

    public static ResultadoFila Aceptada(Marcacion marcacion) => new(marcacion, null);

    public static ResultadoFila Rechazada(Rechazo rechazo) => new(null, rechazo);
}
