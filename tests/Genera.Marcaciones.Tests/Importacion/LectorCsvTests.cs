using Genera.Marcaciones.Importacion;

namespace Genera.Marcaciones.Tests.Importacion;

public class LectorCsvTests
{
    private const string Encabezado = "rut;fecha_hora;tipo;origen";
    private const string MarcaOrdenBytes = "﻿";

    private static IReadOnlyList<FilaCsv> LeerTexto(string contenido) =>
        LectorCsv.Leer(new StringReader(contenido));

    [Fact]
    public void Leer_EncabezadoValidoSinFilas_RetornaCeroFilas()
    {
        string contenido = Encabezado + "\n";

        IReadOnlyList<FilaCsv> filas = LeerTexto(contenido);

        Assert.Empty(filas);
    }

    [Fact]
    public void Leer_EncabezadoConMarcaOrdenBytes_AceptaElArchivo()
    {
        string contenido = MarcaOrdenBytes + Encabezado + "\n12.345.678-5;2026-09-16 08:02:00;E;RELOJ\n";

        IReadOnlyList<FilaCsv> filas = LeerTexto(contenido);

        FilaCsv fila = Assert.Single(filas);
        Assert.Equal(2, fila.NumeroLinea);
    }

    [Theory]
    [InlineData("RUT;FECHA_HORA;TIPO;ORIGEN")]
    [InlineData(" rut ; fecha_hora ; tipo ; origen ")]
    [InlineData("  Rut;Fecha_Hora ;  Tipo;Origen  ")]
    public void Leer_EncabezadoConMayusculasOEspacios_AceptaElArchivo(string encabezado)
    {
        string contenido = encabezado + "\n12.345.678-5;2026-09-16 08:02:00;E;RELOJ\n";

        IReadOnlyList<FilaCsv> filas = LeerTexto(contenido);

        Assert.Single(filas);
    }

    [Fact]
    public void Leer_LineasVaciasYConSoloEspacios_NoGeneranFilasPeroAvanzanElNumeroDeLinea()
    {
        string contenido = string.Join("\n",
            Encabezado,
            "12.345.678-5;2026-09-16 08:02:00;E;RELOJ",
            "",
            "   ",
            "12345678-5;2026-09-16 17:01:00;S;RELOJ");

        IReadOnlyList<FilaCsv> filas = LeerTexto(contenido);

        int[] numerosDeLinea = filas.Select(fila => fila.NumeroLinea).ToArray();
        Assert.Equal([2, 5], numerosDeLinea);
    }

    [Fact]
    public void Leer_CamposConEspaciosAlrededor_RetornaCamposSinEspacios()
    {
        string contenido = Encabezado + "\n  12.345.678-5 ; 2026-09-16 08:02:00 ;\tE ; RELOJ  \n";

        IReadOnlyList<FilaCsv> filas = LeerTexto(contenido);

        FilaCsv fila = Assert.Single(filas);
        Assert.Equal(["12.345.678-5", "2026-09-16 08:02:00", "E", "RELOJ"], fila.Campos);
    }

    [Theory]
    [InlineData("12.345.678-5;2026-09-16 08:02:00;E", 3)]
    [InlineData("12.345.678-5;2026-09-16 08:02:00;E;RELOJ;EXTRA", 5)]
    public void Leer_FilaConCantidadDeColumnasDistintaDeCuatro_RetornaLaFilaTalCual(string linea, int cantidadEsperada)
    {
        string contenido = Encabezado + "\n" + linea + "\n";

        IReadOnlyList<FilaCsv> filas = LeerTexto(contenido);

        FilaCsv fila = Assert.Single(filas);
        Assert.Equal(cantidadEsperada, fila.Campos.Count);
        Assert.Equal(linea.Split(';'), fila.Campos);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("\r\n\r\n")]
    [InlineData("   \n\t\n  ")]
    public void Leer_TextoVacioOSoloLineasEnBlanco_LanzaArchivoInvalido(string contenido)
    {
        Assert.Throws<ArchivoInvalidoException>(() => LeerTexto(contenido));
    }

    [Fact]
    public void Leer_EncabezadoEnLaSegundaLinea_LanzaArchivoInvalido()
    {
        string contenido = "\n" + Encabezado + "\n12.345.678-5;2026-09-16 08:02:00;E;RELOJ\n";

        Assert.Throws<ArchivoInvalidoException>(() => LeerTexto(contenido));
    }

    [Theory]
    [InlineData("rut;fecha_hora;tipo;origen;extra")]
    [InlineData("rut;fecha_hora;tipo")]
    [InlineData("rut;fecha;tipo;origen")]
    [InlineData("fecha_hora;rut;tipo;origen")]
    [InlineData("rut,fecha_hora,tipo,origen")]
    [InlineData("12.345.678-5;2026-09-16 08:02:00;E;RELOJ")]
    public void Leer_EncabezadoConOtraColumnaOOrdenDistinto_LanzaArchivoInvalido(string encabezado)
    {
        string contenido = encabezado + "\n12.345.678-5;2026-09-16 08:02:00;E;RELOJ\n";

        Assert.Throws<ArchivoInvalidoException>(() => LeerTexto(contenido));
    }

    [Fact]
    public void Leer_FinalesDeLineaCrlfYLf_RetornanElMismoResultado()
    {
        string[] lineas =
        [
            Encabezado,
            "12.345.678-5;2026-09-16 08:02:00;E;RELOJ",
            "",
            "9.876.543-3;2026-09-16 08:05:00;E;APP",
        ];
        string contenidoLf = string.Join("\n", lineas) + "\n";
        string contenidoCrlf = string.Join("\r\n", lineas) + "\r\n";

        IReadOnlyList<FilaCsv> filasLf = LeerTexto(contenidoLf);
        IReadOnlyList<FilaCsv> filasCrlf = LeerTexto(contenidoCrlf);

        Assert.Equal(filasLf.Count, filasCrlf.Count);
        Assert.All(filasLf.Zip(filasCrlf), par =>
        {
            Assert.Equal(par.First.NumeroLinea, par.Second.NumeroLinea);
            Assert.Equal(par.First.Campos, par.Second.Campos);
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void LeerArchivo_RutaNulaVaciaOConEspacios_LanzaArchivoInvalido(string? ruta)
    {
        Assert.Throws<ArchivoInvalidoException>(() => LectorCsv.LeerArchivo(ruta));
    }

    [Fact]
    public void LeerArchivo_ArchivoInexistente_LanzaArchivoInvalido()
    {
        string ruta = Path.Combine(Path.GetTempPath(), $"no-existe-{Guid.NewGuid():N}.csv");

        Assert.Throws<ArchivoInvalidoException>(() => LectorCsv.LeerArchivo(ruta));
    }
}
