namespace Genera.Marcaciones.Dominio;

public enum EstadoRut
{
    Valido,
    FormatoInvalido,
    DigitoVerificadorIncorrecto
}

public sealed record Rut
{
    private const int LargoMaximoCuerpo = 8;

    public string Valor { get; }

    private Rut(string valor) => Valor = valor;

    public static EstadoRut Validar(string? texto, out Rut? rut)
    {
        rut = null;

        (string Cuerpo, char DigitoVerificador)? partes = Separar(texto);
        if (partes is null)
            return EstadoRut.FormatoInvalido;

        (string cuerpo, char digitoVerificador) = partes.Value;
        if (CalcularDigitoVerificador(cuerpo) != digitoVerificador)
            return EstadoRut.DigitoVerificadorIncorrecto;

        rut = new Rut($"{cuerpo}-{digitoVerificador}");
        return EstadoRut.Valido;
    }

    public override string ToString() => Valor;

    private static (string Cuerpo, char DigitoVerificador)? Separar(string? texto)
    {
        string[] partes = (texto ?? string.Empty)
            .Trim()
            .Replace(".", string.Empty)
            .ToUpperInvariant()
            .Split('-');

        if (partes.Length != 2 || partes[1].Length != 1)
            return null;

        string cuerpo = partes[0].TrimStart('0');
        char digitoVerificador = partes[1][0];

        bool esCuerpoValido = cuerpo.Length is > 0 and <= LargoMaximoCuerpo && cuerpo.All(char.IsAsciiDigit);
        bool esDigitoValido = char.IsAsciiDigit(digitoVerificador) || digitoVerificador == 'K';

        return esCuerpoValido && esDigitoValido ? (cuerpo, digitoVerificador) : null;
    }

    private static char CalcularDigitoVerificador(string cuerpo)
    {
        // Módulo 11: los dígitos se multiplican de derecha a izquierda por la serie 2, 3, 4, 5, 6, 7, 2, 3...;
        // el dígito es 11 menos el resto de la suma entre 11, donde 11 se escribe 0 y 10 se escribe K.
        int suma = cuerpo
            .Reverse()
            .Select((digito, posicion) => (digito - '0') * (2 + posicion % 6))
            .Sum();

        return (11 - suma % 11) switch
        {
            11 => '0',
            10 => 'K',
            int resultado => (char)('0' + resultado)
        };
    }
}
