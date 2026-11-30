using Genera.Marcaciones.Dominio;
using Genera.Marcaciones.Importacion;

namespace Genera.Marcaciones.Tests.Importacion;

public class ValidadorFilaTests
{
    private const string RutValido = "12.345.678-5";
    private const string FechaHoraValida = "2026-09-16 08:02:00";
    private const string TipoValido = "E";
    private const string OrigenValido = "RELOJ";
    private const int ColumnasEsperadas = 4;

    private static FilaCsv CrearFila(int linea, params string[] campos) => new(linea, campos);

    private static Rechazo ValidarRechazada(FilaCsv fila)
    {
        ResultadoFila resultado = ValidadorFila.Validar(fila);

        Assert.False(resultado.EsValida);
        return resultado.Rechazo;
    }

    [Fact]
    public void Validar_FilaValida_RetornaMarcacionConDatosNormalizados()
    {
        FilaCsv fila = CrearFila(2, "12.345.678-5", "2026-09-16 08:02:00", "E", "RELOJ");

        ResultadoFila resultado = ValidadorFila.Validar(fila);

        Assert.True(resultado.EsValida);
        Assert.Null(resultado.Rechazo);
        Marcacion marcacion = resultado.Marcacion;
        Assert.Equal(2, marcacion.Linea);
        Assert.Equal("12345678-5", marcacion.Rut.Valor);
        Assert.Equal(new DateTime(2026, 9, 16, 8, 2, 0), marcacion.FechaHora);
        Assert.Equal(Marcacion.TipoEntrada, marcacion.Tipo);
        Assert.Equal("RELOJ", marcacion.Origen);
    }

    [Theory]
    [InlineData("E", Marcacion.TipoEntrada)]
    [InlineData("S", Marcacion.TipoSalida)]
    public void Validar_TipoEOS_RetornaValidaConEseTipo(string tipo, char tipoEsperado)
    {
        FilaCsv fila = CrearFila(2, RutValido, FechaHoraValida, tipo, OrigenValido);

        ResultadoFila resultado = ValidadorFila.Validar(fila);

        Assert.True(resultado.EsValida);
        Assert.Equal(tipoEsperado, resultado.Marcacion.Tipo);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public void Validar_CantidadDeColumnasDistintaDeCuatro_RechazaPorCantidadDeColumnas(int cantidadColumnas)
    {
        string[] campos = [RutValido, FechaHoraValida, TipoValido, OrigenValido, "EXTRA"];
        FilaCsv fila = new(2, campos.Take(cantidadColumnas).ToArray());

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(MotivoRechazo.CantidadDeColumnasInvalida(ColumnasEsperadas, cantidadColumnas), rechazo.Motivo);
    }

    [Theory]
    [InlineData("", FechaHoraValida, TipoValido, OrigenValido, "rut")]
    [InlineData(RutValido, "", TipoValido, OrigenValido, "fecha_hora")]
    [InlineData(RutValido, FechaHoraValida, "", OrigenValido, "tipo")]
    [InlineData(RutValido, FechaHoraValida, TipoValido, "", "origen")]
    public void Validar_CampoObligatorioVacio_RechazaIndicandoElCampo(
        string rut, string fechaHora, string tipo, string origen, string campoEsperado)
    {
        FilaCsv fila = CrearFila(2, rut, fechaHora, tipo, origen);

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(MotivoRechazo.CampoObligatorioVacio(campoEsperado), rechazo.Motivo);
    }

    [Theory]
    [InlineData("", "", TipoValido, OrigenValido, "rut")]
    [InlineData(RutValido, "", "", "", "fecha_hora")]
    [InlineData(RutValido, FechaHoraValida, "", "", "tipo")]
    [InlineData("", "", "", "", "rut")]
    public void Validar_VariosCamposVacios_RechazaPorElPrimero(
        string rut, string fechaHora, string tipo, string origen, string campoEsperado)
    {
        FilaCsv fila = CrearFila(2, rut, fechaHora, tipo, origen);

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(MotivoRechazo.CampoObligatorioVacio(campoEsperado), rechazo.Motivo);
    }

    [Theory]
    [InlineData("12345678")]
    [InlineData("12.345.678-")]
    [InlineData("12.345.678-55")]
    [InlineData("12A45678-5")]
    [InlineData("12-345-678-5")]
    [InlineData("12.345.678-X")]
    public void Validar_RutConFormatoInvalido_RechazaPorFormatoDeRut(string rut)
    {
        FilaCsv fila = CrearFila(2, rut, FechaHoraValida, TipoValido, OrigenValido);

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(MotivoRechazo.RutConFormatoInvalido, rechazo.Motivo);
    }

    [Theory]
    [InlineData("12.345.678-1")]
    [InlineData("12345678-K")]
    [InlineData("9.876.543-4")]
    public void Validar_RutConDigitoVerificadorIncorrecto_RechazaPorDigitoVerificador(string rut)
    {
        FilaCsv fila = CrearFila(2, rut, FechaHoraValida, TipoValido, OrigenValido);

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(MotivoRechazo.RutConDigitoVerificadorIncorrecto, rechazo.Motivo);
    }

    [Theory]
    [InlineData("2026-09-16 25:00:00")]
    [InlineData("16-09-2026 08:02:00")]
    [InlineData("2026-09-16 08:02")]
    [InlineData("2026-09-16 8:02:00")]
    [InlineData("2026-02-30 08:00:00")]
    [InlineData("2026-09-16T08:02:00")]
    public void Validar_FechaHoraInvalida_RechazaPorFechaHora(string fechaHora)
    {
        FilaCsv fila = CrearFila(2, RutValido, fechaHora, TipoValido, OrigenValido);

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(MotivoRechazo.FechaHoraInvalida, rechazo.Motivo);
    }

    [Theory]
    [InlineData("X")]
    [InlineData("e")]
    [InlineData("s")]
    [InlineData("ES")]
    public void Validar_TipoDistintoDeEOS_RechazaPorTipo(string tipo)
    {
        FilaCsv fila = CrearFila(2, RutValido, FechaHoraValida, tipo, OrigenValido);

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(MotivoRechazo.TipoInvalido, rechazo.Motivo);
    }

    [Fact]
    public void Validar_OrigenDeVeintiunCaracteres_RechazaPorOrigenDemasiadoLargo()
    {
        string origen = new('A', Marcacion.LargoMaximoOrigen + 1);
        FilaCsv fila = CrearFila(2, RutValido, FechaHoraValida, TipoValido, origen);

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(MotivoRechazo.OrigenDemasiadoLargo(Marcacion.LargoMaximoOrigen, 21), rechazo.Motivo);
    }

    [Fact]
    public void Validar_OrigenDeExactamenteVeinteCaracteres_RetornaValidaConOrigenTalCual()
    {
        string origen = new('A', Marcacion.LargoMaximoOrigen);
        FilaCsv fila = CrearFila(2, RutValido, FechaHoraValida, TipoValido, origen);

        ResultadoFila resultado = ValidadorFila.Validar(fila);

        Assert.True(resultado.EsValida);
        Assert.Equal(origen, resultado.Marcacion.Origen);
    }

    [Fact]
    public void Validar_RutInvalidoYFechaInvalida_RechazaPorElRut()
    {
        FilaCsv fila = CrearFila(2, "12.345.678-1", "2026-09-16 25:00:00", TipoValido, OrigenValido);

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(MotivoRechazo.RutConDigitoVerificadorIncorrecto, rechazo.Motivo);
    }

    [Fact]
    public void Validar_FechaInvalidaYTipoInvalido_RechazaPorLaFecha()
    {
        FilaCsv fila = CrearFila(2, RutValido, "2026-09-16 25:00:00", "X", OrigenValido);

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(MotivoRechazo.FechaHoraInvalida, rechazo.Motivo);
    }

    [Theory]
    [InlineData(7, "12.345.678-1", "2026-09-16 08:00:00", "E")]
    [InlineData(9, "12.345.678-5", "2026-09-16 25:00:00", "E")]
    [InlineData(11, "", "2026-09-16 08:00:00", "E")]
    public void Validar_FilaRechazada_ConservaLineaYTextoOriginalDelRut(
        int linea, string rut, string fechaHora, string tipo)
    {
        FilaCsv fila = CrearFila(linea, rut, fechaHora, tipo, OrigenValido);

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(linea, rechazo.Linea);
        Assert.Equal(rut, rechazo.Rut);
    }

    [Fact]
    public void Validar_FilaDelCsvRealLinea12_RechazaPorDigitoVerificador()
    {
        FilaCsv fila = CrearFila(12, "12.345.678-1", "2026-09-16 08:00:00", "E", "RELOJ");

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(new Rechazo(12, "12.345.678-1", MotivoRechazo.RutConDigitoVerificadorIncorrecto), rechazo);
    }

    [Fact]
    public void Validar_FilaDelCsvRealLinea16_RechazaPorFechaHora()
    {
        FilaCsv fila = CrearFila(16, "12.345.678-5", "2026-09-16 25:00:00", "E", "RELOJ");

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(new Rechazo(16, "12.345.678-5", MotivoRechazo.FechaHoraInvalida), rechazo);
    }

    [Fact]
    public void Validar_FilaDelCsvRealLinea17_RechazaPorTipo()
    {
        FilaCsv fila = CrearFila(17, "12.345.678-5", "2026-09-16 12:00:00", "X", "RELOJ");

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(new Rechazo(17, "12.345.678-5", MotivoRechazo.TipoInvalido), rechazo);
    }

    [Fact]
    public void Validar_FilaDelCsvRealLinea19_RechazaPorRutVacio()
    {
        FilaCsv fila = CrearFila(19, "", "2026-09-16 08:00:00", "E", "RELOJ");

        Rechazo rechazo = ValidarRechazada(fila);

        Assert.Equal(new Rechazo(19, "", MotivoRechazo.CampoObligatorioVacio("rut")), rechazo);
    }
}
