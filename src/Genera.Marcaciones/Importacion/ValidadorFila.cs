using System.Globalization;
using Genera.Marcaciones.Dominio;

namespace Genera.Marcaciones.Importacion;

public static class ValidadorFila
{
    private const string FormatoFechaHora = "yyyy-MM-dd HH:mm:ss";

    private const int IndiceRut = 0;
    private const int IndiceFechaHora = 1;
    private const int IndiceTipo = 2;
    private const int IndiceOrigen = 3;

    public static ResultadoFila Validar(FilaCsv fila)
    {
        string? motivoEstructura = ValidarCantidadDeColumnas(fila.Campos) ?? ValidarCamposObligatorios(fila.Campos);
        if (motivoEstructura is not null)
            return Rechazar(fila, motivoEstructura);

        EstadoRut estadoRut = Rut.Validar(fila.Campos[IndiceRut], out Rut? rut);
        if (rut is null)
            return Rechazar(fila, MotivoDeRutInvalido(estadoRut));

        if (!IntentarLeerFechaHora(fila.Campos[IndiceFechaHora], out DateTime fechaHora))
            return Rechazar(fila, MotivoRechazo.FechaHoraInvalida);

        string tipo = fila.Campos[IndiceTipo];
        if (!EsTipoValido(tipo))
            return Rechazar(fila, MotivoRechazo.TipoInvalido);

        string origen = fila.Campos[IndiceOrigen];
        if (origen.Length > Marcacion.LargoMaximoOrigen)
            return Rechazar(fila, MotivoRechazo.OrigenDemasiadoLargo(Marcacion.LargoMaximoOrigen, origen.Length));

        return ResultadoFila.Aceptada(
            new Marcacion(fila.NumeroLinea, fila.Campos[IndiceRut], rut, fechaHora, tipo[0], origen));
    }

    private static string? ValidarCantidadDeColumnas(IReadOnlyList<string> campos) =>
        campos.Count != LectorCsv.Columnas.Count
            ? MotivoRechazo.CantidadDeColumnasInvalida(LectorCsv.Columnas.Count, campos.Count)
            : null;

    private static string? ValidarCamposObligatorios(IReadOnlyList<string> campos)
    {
        string? primerCampoVacio = LectorCsv.Columnas
            .Where((nombreCampo, indice) => string.IsNullOrEmpty(campos[indice]))
            .FirstOrDefault();

        return primerCampoVacio is not null ? MotivoRechazo.CampoObligatorioVacio(primerCampoVacio) : null;
    }

    private static string MotivoDeRutInvalido(EstadoRut estado) =>
        estado == EstadoRut.DigitoVerificadorIncorrecto
            ? MotivoRechazo.RutConDigitoVerificadorIncorrecto
            : MotivoRechazo.RutConFormatoInvalido;

    private static bool IntentarLeerFechaHora(string texto, out DateTime fechaHora) =>
        DateTime.TryParseExact(texto, FormatoFechaHora, CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaHora);

    private static bool EsTipoValido(string tipo) =>
        tipo.Length == 1 && (tipo[0] == Marcacion.TipoEntrada || tipo[0] == Marcacion.TipoSalida);

    private static ResultadoFila Rechazar(FilaCsv fila, string motivo) =>
        ResultadoFila.Rechazada(new Rechazo(fila.NumeroLinea, fila.Campos[IndiceRut], motivo));
}
