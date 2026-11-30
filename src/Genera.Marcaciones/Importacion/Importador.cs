using Genera.Marcaciones.Datos;
using Genera.Marcaciones.Dominio;

namespace Genera.Marcaciones.Importacion;

public sealed class Importador
{
    private readonly BaseDatosMarcaciones _baseDatos;
    private readonly int _empresaId;

    public Importador(BaseDatosMarcaciones baseDatos, int empresaId)
    {
        _baseDatos = baseDatos;
        _empresaId = empresaId;
    }

    public async Task<ResumenImportacion> ImportarAsync(string? ruta)
    {
        IReadOnlyList<FilaCsv> filas = LectorCsv.LeerArchivo(ruta);

        List<ResultadoFila> resultadosDeFormato = filas.Select(ValidadorFila.Validar).ToList();
        List<Marcacion> candidatas = ObtenerMarcaciones(resultadosDeFormato);

        IReadOnlyDictionary<string, Trabajador> trabajadoresPorRut = await _baseDatos.ObtenerTrabajadoresPorRutAsync(
            candidatas.Select(marcacion => marcacion.Rut.Valor).ToList());
        IReadOnlySet<ClaveMarcacion> marcacionesRegistradas =
            await ObtenerMarcacionesRegistradasAsync(candidatas, trabajadoresPorRut);

        ValidadorContexto validadorContexto = new(_empresaId, trabajadoresPorRut, marcacionesRegistradas);
        List<ResultadoFila> resultadosDeContexto = candidatas.Select(validadorContexto.Validar).ToList();
        List<Marcacion> aceptadas = ObtenerMarcaciones(resultadosDeContexto);

        await _baseDatos.InsertarAsync(aceptadas
            .Select(marcacion => ANuevaMarcacion(marcacion, trabajadoresPorRut))
            .ToList());

        List<Rechazo> rechazos = ObtenerRechazos(resultadosDeFormato)
            .Concat(ObtenerRechazos(resultadosDeContexto))
            .OrderBy(rechazo => rechazo.Linea)
            .ToList();

        return new ResumenImportacion(filas.Count, aceptadas.Count, rechazos);
    }

    private async Task<IReadOnlySet<ClaveMarcacion>> ObtenerMarcacionesRegistradasAsync(
        IReadOnlyCollection<Marcacion> candidatas, IReadOnlyDictionary<string, Trabajador> trabajadoresPorRut)
    {
        if (candidatas.Count == 0)
            return new HashSet<ClaveMarcacion>();

        return await _baseDatos.ObtenerMarcacionesRegistradasAsync(
            trabajadoresPorRut.Values.Select(trabajador => trabajador.TrabajadorId).ToList(),
            candidatas.Min(marcacion => marcacion.FechaHora),
            candidatas.Max(marcacion => marcacion.FechaHora));
    }

    private static NuevaMarcacion ANuevaMarcacion(
        Marcacion marcacion, IReadOnlyDictionary<string, Trabajador> trabajadoresPorRut) =>
        new(trabajadoresPorRut[marcacion.Rut.Valor].TrabajadorId, marcacion.FechaHora, marcacion.Tipo, marcacion.Origen);

    private static List<Marcacion> ObtenerMarcaciones(IEnumerable<ResultadoFila> resultados) =>
        resultados.Select(resultado => resultado.Marcacion).OfType<Marcacion>().ToList();

    private static IEnumerable<Rechazo> ObtenerRechazos(IEnumerable<ResultadoFila> resultados) =>
        resultados.Select(resultado => resultado.Rechazo).OfType<Rechazo>();
}
