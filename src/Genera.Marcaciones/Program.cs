using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Genera.Marcaciones.Datos;
using Genera.Marcaciones.Importacion;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

const int SalidaExitosa = 0;
const int SalidaErrorArchivoOConfiguracion = 1;
const int SalidaErrorBaseDatos = 2;
const int SalidaErrorEscrituraRechazos = 3;

Console.OutputEncoding = Encoding.UTF8;

// appsettings.json primero; las variables de entorno lo sobrescriben (ej.: ConnectionStrings__PruebaGenera).
IConfigurationRoot configuracion = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

string? cadenaConexion = configuracion.GetConnectionString("PruebaGenera");
if (!EsCadenaConexionValida(cadenaConexion))
    return Fallar(SalidaErrorArchivoOConfiguracion,
        "Configuración inválida: ConnectionStrings:PruebaGenera falta o no tiene un formato válido.");

bool esEmpresaValida = int.TryParse(configuracion["Importacion:EmpresaId"], NumberStyles.Integer,
    CultureInfo.InvariantCulture, out int empresaId) && empresaId > 0;
if (!esEmpresaValida)
    return Fallar(SalidaErrorArchivoOConfiguracion,
        "Configuración inválida: Importacion:EmpresaId debe ser un número entero mayor que 0.");

string? rutaRechazos = configuracion["Importacion:RutaRechazos"];
if (string.IsNullOrWhiteSpace(rutaRechazos))
    return Fallar(SalidaErrorArchivoOConfiguracion, "Configuración inválida: falta Importacion:RutaRechazos.");

// Se comprueba antes de importar: si la carpeta no existe, la falla ocurriría después de confirmar la inserción.
if (!Directory.Exists(Path.GetDirectoryName(Path.GetFullPath(rutaRechazos))))
    return Fallar(SalidaErrorArchivoOConfiguracion, $"Configuración inválida: no existe la carpeta de {rutaRechazos}.");

string? rutaArchivo = args.Length > 0 ? args[0] : configuracion["Importacion:RutaArchivo"];

ResumenImportacion resumen;
try
{
    Importador importador = new(new BaseDatosMarcaciones(cadenaConexion), empresaId);
    resumen = await importador.ImportarAsync(rutaArchivo);
}
catch (ArchivoInvalidoException error)
{
    return Fallar(SalidaErrorArchivoOConfiguracion, $"Error en el archivo: {error.Message}");
}
catch (SqlException error)
{
    return Fallar(SalidaErrorBaseDatos, $"Error de base de datos: {error.Message}");
}

MostrarResumen(rutaArchivo, resumen);

try
{
    EscritorRechazos.EscribirArchivo(rutaRechazos, resumen.Rechazos);
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    return Fallar(SalidaErrorEscrituraRechazos,
        $"Las marcaciones se cargaron, pero no se pudo escribir {rutaRechazos}: {error.Message}");
}

Console.WriteLine($"Rechazos en: {rutaRechazos}");
return SalidaExitosa;

static bool EsCadenaConexionValida([NotNullWhen(true)] string? cadenaConexion)
{
    if (string.IsNullOrWhiteSpace(cadenaConexion))
        return false;

    try
    {
        SqlConnectionStringBuilder constructor = new(cadenaConexion);
        return !string.IsNullOrWhiteSpace(constructor.DataSource);
    }
    catch (ArgumentException)
    {
        return false;
    }
}

static void MostrarResumen(string? rutaArchivo, ResumenImportacion resumen)
{
    Console.WriteLine($"Archivo: {rutaArchivo}");
    Console.WriteLine($"Leídas: {resumen.Leidas} · Aceptadas: {resumen.Aceptadas} · Rechazadas: {resumen.Rechazadas}");
}

static int Fallar(int codigoSalida, string mensaje)
{
    Console.Error.WriteLine(mensaje);
    return codigoSalida;
}
