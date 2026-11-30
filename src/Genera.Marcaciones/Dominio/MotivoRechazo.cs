namespace Genera.Marcaciones.Dominio;

public static class MotivoRechazo
{
    public const string RutConFormatoInvalido =
        "RUT con formato inválido: se esperaba 12345678-5 o 12.345.678-5";

    public const string RutConDigitoVerificadorIncorrecto =
        "RUT inválido: el dígito verificador no corresponde";

    public const string FechaHoraInvalida =
        "Fecha y hora inválida: se esperaba el formato yyyy-MM-dd HH:mm:ss";

    public const string TipoInvalido =
        "Tipo inválido: debe ser E (entrada) o S (salida) en mayúscula";

    public const string TrabajadorNoRegistrado =
        "Trabajador no registrado: el RUT no existe en la base de datos";

    public const string TrabajadorInactivo =
        "Trabajador inactivo: no se registran marcaciones de trabajadores inactivos";

    public const string MarcacionYaRegistrada =
        "Marcación ya registrada en la base de datos";

    public static string CantidadDeColumnasInvalida(int esperadas, int encontradas) =>
        $"Cantidad de columnas inválida: se esperaban {esperadas} y se encontraron {encontradas}";

    public static string CampoObligatorioVacio(string campo) =>
        $"Campo obligatorio vacío: {campo}";

    public static string OrigenDemasiadoLargo(int largoMaximo, int largoEncontrado) =>
        $"Origen demasiado largo: máximo {largoMaximo} caracteres, se encontraron {largoEncontrado}";

    public static string TrabajadorDeOtraEmpresa(int empresaId) =>
        $"Trabajador de otra empresa: el RUT no pertenece a la empresa {empresaId}";

    public static string MarcacionDuplicadaEnArchivo(int lineaOriginal) =>
        $"Marcación duplicada en el archivo: igual a la línea {lineaOriginal}";
}
