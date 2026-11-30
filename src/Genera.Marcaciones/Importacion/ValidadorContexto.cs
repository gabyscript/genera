using Genera.Marcaciones.Dominio;

namespace Genera.Marcaciones.Importacion;

public sealed class ValidadorContexto
{
    private readonly int _empresaId;
    private readonly IReadOnlyDictionary<string, Trabajador> _trabajadoresPorRut;
    private readonly IReadOnlySet<ClaveMarcacion> _marcacionesRegistradas;
    private readonly Dictionary<ClaveMarcacion, int> _lineaPorMarcacionAceptada = [];

    public ValidadorContexto(
        int empresaId,
        IReadOnlyDictionary<string, Trabajador> trabajadoresPorRut,
        IReadOnlySet<ClaveMarcacion> marcacionesRegistradas)
    {
        _empresaId = empresaId;
        _trabajadoresPorRut = trabajadoresPorRut;
        _marcacionesRegistradas = marcacionesRegistradas;
    }

    public ResultadoFila Validar(Marcacion marcacion)
    {
        if (!_trabajadoresPorRut.TryGetValue(marcacion.Rut.Valor, out Trabajador? trabajador))
            return Rechazar(marcacion, MotivoRechazo.TrabajadorNoRegistrado);

        string? motivoTrabajador = ValidarTrabajador(trabajador);
        if (motivoTrabajador is not null)
            return Rechazar(marcacion, motivoTrabajador);

        ClaveMarcacion clave = new(trabajador.TrabajadorId, marcacion.FechaHora, marcacion.Tipo);

        string? motivoDuplicado = ValidarDuplicado(clave);
        if (motivoDuplicado is not null)
            return Rechazar(marcacion, motivoDuplicado);

        _lineaPorMarcacionAceptada.Add(clave, marcacion.Linea);
        return ResultadoFila.Aceptada(marcacion);
    }

    private string? ValidarTrabajador(Trabajador trabajador)
    {
        if (trabajador.EmpresaId != _empresaId)
            return MotivoRechazo.TrabajadorDeOtraEmpresa(_empresaId);

        return trabajador.Activo ? null : MotivoRechazo.TrabajadorInactivo;
    }

    private string? ValidarDuplicado(ClaveMarcacion clave)
    {
        if (_lineaPorMarcacionAceptada.TryGetValue(clave, out int lineaOriginal))
            return MotivoRechazo.MarcacionDuplicadaEnArchivo(lineaOriginal);

        return _marcacionesRegistradas.Contains(clave) ? MotivoRechazo.MarcacionYaRegistrada : null;
    }

    private static ResultadoFila Rechazar(Marcacion marcacion, string motivo) =>
        ResultadoFila.Rechazada(new Rechazo(marcacion.Linea, marcacion.RutOriginal, motivo));
}
