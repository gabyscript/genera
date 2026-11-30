using System.Data;
using System.Data.Common;
using Dapper;
using Genera.Marcaciones.Dominio;
using Microsoft.Data.SqlClient;

namespace Genera.Marcaciones.Datos;

// Cada parámetro se envía con el tipo exacto de su columna. Dapper usa por defecto NVARCHAR para string y
// DATETIME para DateTime: lo primero puede impedir el uso de índices por conversión implícita y alterar
// caracteres al guardar en VARCHAR; lo segundo no admite fechas anteriores a 1753 y haría fallar la carga completa.
public sealed class BaseDatosMarcaciones
{
    private const int LargoColumnaRut = 12;
    private const int LargoColumnaTipo = 1;

    private const string ConsultaTrabajadores = """
        SELECT TrabajadorId, EmpresaId, Rut, Activo
        FROM dbo.Trabajador
        WHERE Rut IN @Ruts
        """;

    private const string ConsultaMarcacionesRegistradas = """
        SELECT TrabajadorId, FechaHora, Tipo
        FROM dbo.Marcacion
        WHERE TrabajadorId IN @TrabajadorIds
          AND FechaHora >= @Desde
          AND FechaHora <= @Hasta
        """;

    private const string InsercionMarcacion = """
        INSERT dbo.Marcacion (TrabajadorId, FechaHora, Tipo, Origen)
        VALUES (@TrabajadorId, @FechaHora, @Tipo, @Origen)
        """;

    private readonly string _cadenaConexion;

    public BaseDatosMarcaciones(string cadenaConexion) => _cadenaConexion = cadenaConexion;

    public async Task<IReadOnlyDictionary<string, Trabajador>> ObtenerTrabajadoresPorRutAsync(IReadOnlyCollection<string> ruts)
    {
        List<DbString> parametrosRut = ruts
            .Distinct()
            .Select(rut => TextoVarchar(rut, LargoColumnaRut))
            .ToList();

        if (parametrosRut.Count == 0)
            return new Dictionary<string, Trabajador>();

        await using SqlConnection conexion = new(_cadenaConexion);
        IEnumerable<Trabajador> trabajadores =
            await conexion.QueryAsync<Trabajador>(ConsultaTrabajadores, new { Ruts = parametrosRut });

        return trabajadores.ToDictionary(trabajador => trabajador.Rut);
    }

    public async Task<IReadOnlySet<ClaveMarcacion>> ObtenerMarcacionesRegistradasAsync(
        IReadOnlyCollection<int> trabajadorIds, DateTime desde, DateTime hasta)
    {
        List<int> idsDistintos = trabajadorIds.Distinct().ToList();
        if (idsDistintos.Count == 0)
            return new HashSet<ClaveMarcacion>();

        DynamicParameters parametros = new(new { TrabajadorIds = idsDistintos });
        parametros.Add("Desde", desde, DbType.DateTime2);
        parametros.Add("Hasta", hasta, DbType.DateTime2);

        await using SqlConnection conexion = new(_cadenaConexion);
        IEnumerable<ClaveMarcacion> marcaciones =
            await conexion.QueryAsync<ClaveMarcacion>(ConsultaMarcacionesRegistradas, parametros);

        return marcaciones.ToHashSet();
    }

    public async Task<int> InsertarAsync(IReadOnlyCollection<NuevaMarcacion> marcaciones)
    {
        if (marcaciones.Count == 0)
            return 0;

        List<DynamicParameters> parametrosPorFila = marcaciones.Select(CrearParametrosInsercion).ToList();

        await using SqlConnection conexion = new(_cadenaConexion);
        await conexion.OpenAsync();
        await using DbTransaction transaccion = await conexion.BeginTransactionAsync();

        int insertadas = await conexion.ExecuteAsync(InsercionMarcacion, parametrosPorFila, transaccion);

        await transaccion.CommitAsync();
        return insertadas;
    }

    private static DynamicParameters CrearParametrosInsercion(NuevaMarcacion marcacion)
    {
        DynamicParameters parametros = new();
        parametros.Add("TrabajadorId", marcacion.TrabajadorId, DbType.Int32);
        parametros.Add("FechaHora", marcacion.FechaHora, DbType.DateTime2);
        parametros.Add("Tipo", TextoVarchar(marcacion.Tipo.ToString(), LargoColumnaTipo, esLargoFijo: true));
        parametros.Add("Origen", TextoVarchar(marcacion.Origen, Marcacion.LargoMaximoOrigen));
        return parametros;
    }

    private static DbString TextoVarchar(string valor, int largo, bool esLargoFijo = false) =>
        new() { Value = valor, IsAnsi = true, Length = largo, IsFixedLength = esLargoFijo };
}
