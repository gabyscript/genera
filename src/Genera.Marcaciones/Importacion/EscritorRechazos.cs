using System.Text;
using Genera.Marcaciones.Dominio;

namespace Genera.Marcaciones.Importacion;

public static class EscritorRechazos
{
    private static readonly string Encabezado = string.Join(LectorCsv.Separador, "linea", "rut", "motivo");

    // UTF-8 con BOM: los motivos llevan tildes y, sin BOM, Excel en Windows abre el archivo con otra codificación.
    private static readonly Encoding CodificacionArchivo = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);

    public static void EscribirArchivo(string ruta, IEnumerable<Rechazo> rechazos)
    {
        using StreamWriter escritor = new(ruta, append: false, CodificacionArchivo);
        Escribir(escritor, rechazos);
    }

    public static void Escribir(TextWriter escritor, IEnumerable<Rechazo> rechazos)
    {
        escritor.WriteLine(Encabezado);

        foreach (Rechazo rechazo in rechazos)
            escritor.WriteLine(string.Join(LectorCsv.Separador, rechazo.Linea, rechazo.Rut, rechazo.Motivo));
    }
}
