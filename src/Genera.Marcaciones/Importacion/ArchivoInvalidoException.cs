namespace Genera.Marcaciones.Importacion;

public sealed class ArchivoInvalidoException : Exception
{
    public ArchivoInvalidoException(string mensaje)
        : base(mensaje)
    {
    }

    public ArchivoInvalidoException(string mensaje, Exception causa)
        : base(mensaje, causa)
    {
    }
}
