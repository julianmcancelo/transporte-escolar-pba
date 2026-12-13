using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Domain.Tests;

public sealed class GeneradorIdentificadorTests
{
    [Fact]
    public void Formatear_PartidoYCorrelativoValidos_Retorna7Digitos()
    {
        var id = GeneradorIdentificador.Formatear("055", 42);
        Assert.Equal("0550042", id);
        Assert.Equal(7, id.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("55")]
    [InlineData("0551")]
    [InlineData("05A")]
    public void Formatear_PartidoInvalido_LanzaExcepcion(string partido)
    {
        var ex = Assert.Throws<ReglasDominioException>(() => GeneradorIdentificador.Formatear(partido, 1));
        Assert.Equal("PARTIDO_INVALIDO", ex.Codigo);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10000)]
    public void Formatear_CorrelativoFueraDeRango_LanzaExcepcion(int correlativo)
    {
        var ex = Assert.Throws<ReglasDominioException>(() => GeneradorIdentificador.Formatear("055", correlativo));
        Assert.Equal("CORRELATIVO_AGOTADO", ex.Codigo);
    }
}
