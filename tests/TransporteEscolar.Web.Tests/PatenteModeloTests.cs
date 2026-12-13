using TransporteEscolar.Web.Models;

namespace TransporteEscolar.Web.Tests;

public sealed class PatenteModeloTests
{
    [Theory]
    [InlineData("AA123BB", true, "mercosur", "REPÚBLICA ARGENTINA")]
    [InlineData("aa 123 bb", true, "mercosur", "REPÚBLICA ARGENTINA")]
    [InlineData("ABC123", false, "vieja", "ARGENTINA")]
    [InlineData("OSJ 963", false, "vieja", "ARGENTINA")]
    [InlineData("", false, "vieja", "ARGENTINA")]
    public void Patente_SeDistingueModeloVijoYMercosur(string dominio, bool mercosur, string modelo, string banda)
    {
        Assert.Equal(mercosur, DetalleExpedienteUi.EsPatenteMercosur(dominio));
        Assert.Equal(modelo, DetalleExpedienteUi.ModeloPatente(dominio));
        Assert.Equal(banda, DetalleExpedienteUi.BandaPatente(dominio));
    }
}
