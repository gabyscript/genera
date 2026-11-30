using System.Text;

namespace Genera.Marcaciones.Importacion;

public static class LectorCsv
{
    public const char Separador = ';';

    private const char MarcaOrdenBytes = '﻿';
    private const int NumeroLineaEncabezado = 1;

    private static readonly string[] ColumnasEsperadas = ["rut", "fecha_hora", "tipo", "origen"];

    public static IReadOnlyList<FilaCsv> LeerArchivo(string? ruta)
    {
        if (string.IsNullOrWhiteSpace(ruta))
            throw new ArchivoInvalidoException("No se indicó la ruta del archivo a importar.");

        if (!File.Exists(ruta))
            throw new ArchivoInvalidoException($"El archivo no existe: {ruta}");

        try
        {
            using StreamReader lector = new(ruta, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return Leer(lector);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new ArchivoInvalidoException($"No se pudo leer el archivo {ruta}: {error.Message}", error);
        }
    }

    public static IReadOnlyList<FilaCsv> Leer(TextReader lector)
    {
        List<string> lineas = LeerLineas(lector);

        if (lineas.All(string.IsNullOrWhiteSpace))
            throw new ArchivoInvalidoException("El archivo está vacío.");

        ValidarEncabezado(lineas[0]);

        return lineas
            .Select((texto, indice) => (Texto: texto, NumeroLinea: indice + NumeroLineaEncabezado))
            .Skip(1)
            .Where(linea => !string.IsNullOrWhiteSpace(linea.Texto))
            .Select(linea => new FilaCsv(linea.NumeroLinea, Separar(linea.Texto)))
            .ToList();
    }

    private static List<string> LeerLineas(TextReader lector)
    {
        List<string> lineas = [];
        string? linea;
        while ((linea = lector.ReadLine()) is not null)
            lineas.Add(linea);

        if (lineas.Count > 0)
            lineas[0] = lineas[0].TrimStart(MarcaOrdenBytes);

        return lineas;
    }

    private static void ValidarEncabezado(string encabezado)
    {
        bool esValido = Separar(encabezado).SequenceEqual(ColumnasEsperadas, StringComparer.OrdinalIgnoreCase);
        if (!esValido)
            throw new ArchivoInvalidoException(
                $"Encabezado inválido: se esperaba '{string.Join(Separador, ColumnasEsperadas)}' y se encontró '{encabezado}'.");
    }

    private static string[] Separar(string texto) =>
        texto.Split(Separador).Select(campo => campo.Trim()).ToArray();
}
