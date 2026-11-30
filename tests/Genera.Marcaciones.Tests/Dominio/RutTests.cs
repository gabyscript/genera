using Genera.Marcaciones.Dominio;

namespace Genera.Marcaciones.Tests.Dominio;

public class RutTests
{
    [Theory]
    [InlineData("9.876.543-3", "9876543-3")]
    [InlineData("9876543-3", "9876543-3")]
    [InlineData("12.345.678-5", "12345678-5")]
    [InlineData("12345678-5", "12345678-5")]
    [InlineData("22.222.222-2", "22222222-2")]
    public void Validar_RutValidoConYSinPuntos_RetornaValidoNormalizado(string texto, string valorEsperado)
    {
        EstadoRut estado = Rut.Validar(texto, out Rut? rut);

        Assert.Equal(EstadoRut.Valido, estado);
        Assert.NotNull(rut);
        Assert.Equal(valorEsperado, rut.Valor);
    }

    [Theory]
    [InlineData("11.223.344-k")]
    [InlineData("11.223.344-K")]
    [InlineData("11223344-k")]
    [InlineData("11223344-K")]
    public void Validar_DigitoVerificadorKEnMayusculaOMinuscula_RetornaValidoConKMayuscula(string texto)
    {
        EstadoRut estado = Rut.Validar(texto, out Rut? rut);

        Assert.Equal(EstadoRut.Valido, estado);
        Assert.NotNull(rut);
        Assert.Equal("11223344-K", rut.Valor);
    }

    [Theory]
    [InlineData("012.345.678-5", "12345678-5")]
    [InlineData("012345678-5", "12345678-5")]
    [InlineData("0012345678-5", "12345678-5")]
    [InlineData("09.876.543-3", "9876543-3")]
    public void Validar_RutConCerosALaIzquierda_RetornaValidoSinCeros(string texto, string valorEsperado)
    {
        EstadoRut estado = Rut.Validar(texto, out Rut? rut);

        Assert.Equal(EstadoRut.Valido, estado);
        Assert.NotNull(rut);
        Assert.Equal(valorEsperado, rut.Valor);
    }

    [Theory]
    [InlineData("  12.345.678-5  ", "12345678-5")]
    [InlineData(" 9876543-3", "9876543-3")]
    [InlineData("\t11.223.344-k ", "11223344-K")]
    public void Validar_RutConEspaciosEnLosExtremos_RetornaValidoNormalizado(string texto, string valorEsperado)
    {
        EstadoRut estado = Rut.Validar(texto, out Rut? rut);

        Assert.Equal(EstadoRut.Valido, estado);
        Assert.NotNull(rut);
        Assert.Equal(valorEsperado, rut.Valor);
    }

    [Theory]
    [InlineData("12345678-5")]
    [InlineData("9876543-3")]
    [InlineData("15678234-3")]
    [InlineData("11223344-K")]
    [InlineData("17890123-0")]
    [InlineData("13579246-2")]
    [InlineData("10203040-0")]
    [InlineData("14141414-3")]
    public void Validar_RutDeTrabajadoresDelKit_RetornaValidoSinCambios(string texto)
    {
        EstadoRut estado = Rut.Validar(texto, out Rut? rut);

        Assert.Equal(EstadoRut.Valido, estado);
        Assert.NotNull(rut);
        Assert.Equal(texto, rut.Valor);
    }

    [Theory]
    [InlineData("12.345.678-1")]
    [InlineData("12345678-1")]
    [InlineData("12345678-K")]
    [InlineData("9.876.543-0")]
    [InlineData("11223344-0")]
    public void Validar_RutConDvIncorrecto_RetornaDigitoVerificadorIncorrecto(string texto)
    {
        EstadoRut estado = Rut.Validar(texto, out Rut? _);

        Assert.Equal(EstadoRut.DigitoVerificadorIncorrecto, estado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123456785")]
    [InlineData("12.345.678")]
    [InlineData("12345678-55")]
    [InlineData("12345678-")]
    [InlineData("-5")]
    [InlineData("0-0")]
    [InlineData("123456789-2")]
    [InlineData("12 345 678-5")]
    [InlineData("12345678 -5")]
    [InlineData("12345678-A")]
    [InlineData("12345678-5-5")]
    [InlineData("12A45678-5")]
    public void Validar_RutConFormatoInvalido_RetornaFormatoInvalido(string? texto)
    {
        EstadoRut estado = Rut.Validar(texto, out Rut? _);

        Assert.Equal(EstadoRut.FormatoInvalido, estado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("123456785")]
    [InlineData("0-0")]
    [InlineData("12.345.678-1")]
    [InlineData("12345678-K")]
    public void Validar_RutNoValido_DejaRutEnNull(string? texto)
    {
        Rut.Validar(texto, out Rut? rut);

        Assert.Null(rut);
    }

    [Theory]
    [InlineData("12.345.678-5", "12345678-5")]
    [InlineData("11.223.344-k", "11223344-K")]
    [InlineData("012.345.678-5", "12345678-5")]
    [InlineData(" 9.876.543-3 ", "9876543-3")]
    public void Validar_MismoRutEscritoDeDistintaForma_ProduceRutsIguales(string textoA, string textoB)
    {
        Rut.Validar(textoA, out Rut? rutA);
        Rut.Validar(textoB, out Rut? rutB);

        Assert.NotNull(rutA);
        Assert.Equal(rutA, rutB);
        Assert.Equal(rutA.GetHashCode(), rutB!.GetHashCode());
    }

    [Fact]
    public void Validar_RutsDistintos_ProduceRutsDistintos()
    {
        Rut.Validar("12.345.678-5", out Rut? rutA);
        Rut.Validar("9.876.543-3", out Rut? rutB);

        Assert.NotNull(rutA);
        Assert.NotNull(rutB);
        Assert.NotEqual(rutA, rutB);
    }
}
