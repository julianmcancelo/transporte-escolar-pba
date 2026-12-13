using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Domain.Tests;

public sealed class ReglasExpedienteTests
{
    [Theory]
    [InlineData("G001234/2026", "González")]
    [InlineData("P000001/2025", "Pérez")]
    [InlineData("A999999/2024", null)]
    public void Validar_FormatoValido_RetornaNumeroNormalizado(string expediente, string? apellido)
    {
        var resultado = ReglasExpediente.Validar(expediente, apellido);

        Assert.Equal(expediente, resultado);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validar_VacioONulo_LanzaExcepcionObligatorio(string expediente)
    {
        var ex = Assert.Throws<ReglasDominioException>(() => ReglasExpediente.Validar(expediente));

        Assert.Equal("EXPEDIENTE_OBLIGATORIO", ex.Codigo);
    }

    [Theory]
    [InlineData("g001234/2026")]
    [InlineData("001234/2026")]
    [InlineData("GG01234/2026")]
    [InlineData("G001234-2026")]
    [InlineData("G0012342026")]
    [InlineData("G00123/2026")]
    [InlineData("G0012345/2026")]
    [InlineData("G001234/26")]
    [InlineData("G001234/20261")]
    public void Validar_FormatoOLongitudIncorrecta_LanzaExcepcionFormatoInvalido(string expediente)
    {
        var ex = Assert.Throws<ReglasDominioException>(() => ReglasExpediente.Validar(expediente));

        Assert.Equal("EXPEDIENTE_FORMATO_INVALIDO", ex.Codigo);
    }

    [Theory]
    [InlineData("G001234/0000")]
    [InlineData("G001234/1899")]
    [InlineData("G001234/2101")]
    public void Validar_AnioInvalido_LanzaExcepcionAnioInvalido(string expediente)
    {
        var ex = Assert.Throws<ReglasDominioException>(() => ReglasExpediente.Validar(expediente));

        Assert.Equal("EXPEDIENTE_ANIO_INVALIDO", ex.Codigo);
    }

    [Fact]
    public void Validar_InicialNoCoincideConApellido_LanzaExcepcionInicialInvalida()
    {
        var ex = Assert.Throws<ReglasDominioException>(() => ReglasExpediente.Validar("G001234/2026", "Pérez"));

        Assert.Equal("EXPEDIENTE_INICIAL_INVALIDA", ex.Codigo);
    }
}
