using Genera.Marcaciones.Dominio;

namespace Genera.Marcaciones.Importacion;

public sealed record ResumenImportacion(int Leidas, int Aceptadas, IReadOnlyList<Rechazo> Rechazos)
{
    public int Rechazadas => Rechazos.Count;
}
