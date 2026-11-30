namespace Genera.Marcaciones.Dominio;

public sealed record Marcacion(int Linea, string RutOriginal, Rut Rut, DateTime FechaHora, char Tipo, string Origen)
{
    public const char TipoEntrada = 'E';
    public const char TipoSalida = 'S';
    public const int LargoMaximoOrigen = 20;
}
