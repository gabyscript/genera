using Genera.Marcaciones.Dominio;
using Genera.Marcaciones.Importacion;

namespace Genera.Marcaciones.Tests.Importacion;

public class ValidadorContextoTests
{
    private const int EmpresaValidada = 1;
    private const int OtraEmpresa = 2;
    private const string RutActivo = "12.345.678-5";
    private const string RutNormalizadoActivo = "12345678-5";
    private const string RutSecundario = "9.876.543-3";
    private const string RutNormalizadoSecundario = "9876543-3";
    private const string OrigenReloj = "RELOJ";
    private const int TrabajadorIdActivo = 10;
    private const int TrabajadorIdSecundario = 20;

    private static readonly DateTime FechaHoraBase = new(2026, 9, 16, 8, 2, 0);

    private static Marcacion CrearMarcacion(
        int linea, string rutOriginal, DateTime fechaHora, char tipo, string origen = OrigenReloj)
    {
        EstadoRut estado = Rut.Validar(rutOriginal, out Rut? rut);
        Assert.Equal(EstadoRut.Valido, estado);
        return new Marcacion(linea, rutOriginal, rut!, fechaHora, tipo, origen);
    }

    private static ValidadorContexto CrearValidador(
        IEnumerable<Trabajador> trabajadores, IEnumerable<ClaveMarcacion>? marcacionesRegistradas = null)
    {
        Dictionary<string, Trabajador> trabajadoresPorRut = trabajadores.ToDictionary(trabajador => trabajador.Rut);
        HashSet<ClaveMarcacion> registradas = (marcacionesRegistradas ?? []).ToHashSet();
        return new ValidadorContexto(EmpresaValidada, trabajadoresPorRut, registradas);
    }

    private static ValidadorContexto CrearValidadorConTrabajadorActivo(
        IEnumerable<ClaveMarcacion>? marcacionesRegistradas = null) =>
        CrearValidador(
            [new Trabajador(TrabajadorIdActivo, EmpresaValidada, RutNormalizadoActivo, true)],
            marcacionesRegistradas);

    private static Rechazo AsegurarRechazada(ResultadoFila resultado)
    {
        Assert.False(resultado.EsValida);
        return resultado.Rechazo;
    }

    [Fact]
    public void Validar_RutNoRegistrado_RechazaPorTrabajadorNoRegistrado()
    {
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo();
        Marcacion marcacion = CrearMarcacion(2, RutSecundario, FechaHoraBase, Marcacion.TipoEntrada);

        ResultadoFila resultado = validador.Validar(marcacion);

        Rechazo rechazo = AsegurarRechazada(resultado);
        Assert.Equal(MotivoRechazo.TrabajadorNoRegistrado, rechazo.Motivo);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Validar_TrabajadorDeOtraEmpresa_RechazaPorOtraEmpresaAunqueEsteInactivo(bool activo)
    {
        ValidadorContexto validador = CrearValidador(
            [new Trabajador(TrabajadorIdSecundario, OtraEmpresa, RutNormalizadoSecundario, activo)]);
        Marcacion marcacion = CrearMarcacion(2, RutSecundario, FechaHoraBase, Marcacion.TipoEntrada);

        ResultadoFila resultado = validador.Validar(marcacion);

        Rechazo rechazo = AsegurarRechazada(resultado);
        Assert.Equal(MotivoRechazo.TrabajadorDeOtraEmpresa(EmpresaValidada), rechazo.Motivo);
    }

    [Fact]
    public void Validar_TrabajadorDeLaEmpresaInactivo_RechazaPorTrabajadorInactivo()
    {
        ValidadorContexto validador = CrearValidador(
            [new Trabajador(TrabajadorIdSecundario, EmpresaValidada, RutNormalizadoSecundario, false)]);
        Marcacion marcacion = CrearMarcacion(2, RutSecundario, FechaHoraBase, Marcacion.TipoEntrada);

        ResultadoFila resultado = validador.Validar(marcacion);

        Rechazo rechazo = AsegurarRechazada(resultado);
        Assert.Equal(MotivoRechazo.TrabajadorInactivo, rechazo.Motivo);
    }

    [Fact]
    public void Validar_TrabajadorActivoSinDuplicados_RetornaAceptadaConLaMismaMarcacion()
    {
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo();
        Marcacion marcacion = CrearMarcacion(2, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);

        ResultadoFila resultado = validador.Validar(marcacion);

        Assert.True(resultado.EsValida);
        Assert.Null(resultado.Rechazo);
        Assert.Same(marcacion, resultado.Marcacion);
    }

    [Fact]
    public void Validar_MismaMarcacionDosVecesEnArchivo_RechazaLaSegundaIndicandoLineaDeLaPrimera()
    {
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo();
        Marcacion primera = CrearMarcacion(2, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);
        Marcacion segunda = CrearMarcacion(5, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);

        ResultadoFila resultadoPrimera = validador.Validar(primera);
        ResultadoFila resultadoSegunda = validador.Validar(segunda);

        Assert.True(resultadoPrimera.EsValida);
        Rechazo rechazo = AsegurarRechazada(resultadoSegunda);
        Assert.Equal(MotivoRechazo.MarcacionDuplicadaEnArchivo(2), rechazo.Motivo);
    }

    [Theory]
    [InlineData("12.345.678-5", "12345678-5")]
    [InlineData("12345678-5", "12.345.678-5")]
    [InlineData("12.345.678-5", "012345678-5")]
    public void Validar_MismoRutEscritoDeDistintaForma_RechazaComoDuplicadaEnArchivo(
        string rutPrimera, string rutSegunda)
    {
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo();
        Marcacion primera = CrearMarcacion(2, rutPrimera, FechaHoraBase, Marcacion.TipoEntrada);
        Marcacion segunda = CrearMarcacion(3, rutSegunda, FechaHoraBase, Marcacion.TipoEntrada);

        validador.Validar(primera);
        ResultadoFila resultadoSegunda = validador.Validar(segunda);

        Rechazo rechazo = AsegurarRechazada(resultadoSegunda);
        Assert.Equal(MotivoRechazo.MarcacionDuplicadaEnArchivo(2), rechazo.Motivo);
    }

    [Fact]
    public void Validar_MismoTrabajadorYFechaConDistintoTipo_AceptaAmbas()
    {
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo();
        Marcacion entrada = CrearMarcacion(2, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);
        Marcacion salida = CrearMarcacion(3, RutActivo, FechaHoraBase, Marcacion.TipoSalida);

        ResultadoFila resultadoEntrada = validador.Validar(entrada);
        ResultadoFila resultadoSalida = validador.Validar(salida);

        Assert.True(resultadoEntrada.EsValida);
        Assert.True(resultadoSalida.EsValida);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Validar_MismoTrabajadorYTipoConFechaDistintaPorUnSegundo_AceptaAmbas(int segundosDeDiferencia)
    {
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo();
        Marcacion primera = CrearMarcacion(2, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);
        Marcacion segunda = CrearMarcacion(
            3, RutActivo, FechaHoraBase.AddSeconds(segundosDeDiferencia), Marcacion.TipoEntrada);

        ResultadoFila resultadoPrimera = validador.Validar(primera);
        ResultadoFila resultadoSegunda = validador.Validar(segunda);

        Assert.True(resultadoPrimera.EsValida);
        Assert.True(resultadoSegunda.EsValida);
    }

    [Fact]
    public void Validar_MismaClaveConDistintoOrigen_RechazaComoDuplicadaEnArchivo()
    {
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo();
        Marcacion primera = CrearMarcacion(2, RutActivo, FechaHoraBase, Marcacion.TipoEntrada, "RELOJ");
        Marcacion segunda = CrearMarcacion(4, RutActivo, FechaHoraBase, Marcacion.TipoEntrada, "APP");

        validador.Validar(primera);
        ResultadoFila resultadoSegunda = validador.Validar(segunda);

        Rechazo rechazo = AsegurarRechazada(resultadoSegunda);
        Assert.Equal(MotivoRechazo.MarcacionDuplicadaEnArchivo(2), rechazo.Motivo);
    }

    [Fact]
    public void Validar_MarcacionYaRegistradaEnBaseDeDatos_RechazaPorMarcacionYaRegistrada()
    {
        ClaveMarcacion claveRegistrada = new(TrabajadorIdActivo, FechaHoraBase, Marcacion.TipoEntrada);
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo([claveRegistrada]);
        Marcacion marcacion = CrearMarcacion(2, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);

        ResultadoFila resultado = validador.Validar(marcacion);

        Rechazo rechazo = AsegurarRechazada(resultado);
        Assert.Equal(MotivoRechazo.MarcacionYaRegistrada, rechazo.Motivo);
    }

    [Fact]
    public void Validar_RepeticionDeMarcacionRechazadaPorYaRegistrada_RechazaTambienPorYaRegistrada()
    {
        ClaveMarcacion claveRegistrada = new(TrabajadorIdActivo, FechaHoraBase, Marcacion.TipoEntrada);
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo([claveRegistrada]);
        Marcacion primera = CrearMarcacion(2, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);
        Marcacion segunda = CrearMarcacion(3, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);

        validador.Validar(primera);
        ResultadoFila resultadoSegunda = validador.Validar(segunda);

        Rechazo rechazo = AsegurarRechazada(resultadoSegunda);
        Assert.Equal(MotivoRechazo.MarcacionYaRegistrada, rechazo.Motivo);
    }

    [Fact]
    public void Validar_TresRepeticionesEnArchivo_RechazaSegundaYTerceraIndicandoLineaDeLaPrimera()
    {
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo();
        Marcacion primera = CrearMarcacion(2, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);
        Marcacion segunda = CrearMarcacion(4, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);
        Marcacion tercera = CrearMarcacion(7, RutActivo, FechaHoraBase, Marcacion.TipoEntrada);

        validador.Validar(primera);
        ResultadoFila resultadoSegunda = validador.Validar(segunda);
        ResultadoFila resultadoTercera = validador.Validar(tercera);

        Assert.Equal(MotivoRechazo.MarcacionDuplicadaEnArchivo(2), AsegurarRechazada(resultadoSegunda).Motivo);
        Assert.Equal(MotivoRechazo.MarcacionDuplicadaEnArchivo(2), AsegurarRechazada(resultadoTercera).Motivo);
    }

    [Fact]
    public void Validar_FilaRechazada_ConservaLineaYRutOriginalSinNormalizar()
    {
        ValidadorContexto validador = CrearValidadorConTrabajadorActivo();
        Marcacion marcacion = CrearMarcacion(9, RutSecundario, FechaHoraBase, Marcacion.TipoEntrada);

        ResultadoFila resultado = validador.Validar(marcacion);

        Rechazo rechazo = AsegurarRechazada(resultado);
        Assert.Equal(9, rechazo.Linea);
        Assert.Equal(RutSecundario, rechazo.Rut);
    }
}
