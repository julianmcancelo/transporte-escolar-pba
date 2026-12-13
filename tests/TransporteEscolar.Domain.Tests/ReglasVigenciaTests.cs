using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Domain.Tests;

public sealed class ReglasVigenciaTests
{
    private static readonly DateOnly CicloInicio = new(2026, 3, 2);
    private static readonly DateOnly CicloInicioSiguiente = new(2027, 3, 1);

    [Fact]
    public void CalcularVencimiento_OtorgamientoAntesDelInicioCiclo_VenceDiaPrevioCicloSiguiente()
    {
        var vencimiento = ReglasVigencia.CalcularVencimiento(
            new DateOnly(2026, 2, 20),
            CicloInicio,
            CicloInicioSiguiente);

        Assert.Equal(new DateOnly(2027, 2, 28), vencimiento);
    }

    [Fact]
    public void CalcularVencimiento_OtorgamientoIgualAlInicioCiclo_VenceDiaPrevioCicloSiguiente()
    {
        var vencimiento = ReglasVigencia.CalcularVencimiento(
            CicloInicio,
            CicloInicio,
            CicloInicioSiguiente);

        Assert.Equal(new DateOnly(2027, 2, 28), vencimiento);
    }

    [Fact]
    public void CalcularVencimiento_OtorgamientoDespuesDelInicioCiclo_VenceUnAnioDespues()
    {
        var otorgamiento = new DateOnly(2026, 5, 10);
        var vencimiento = ReglasVigencia.CalcularVencimiento(
            otorgamiento,
            CicloInicio,
            CicloInicioSiguiente);

        Assert.Equal(new DateOnly(2027, 5, 10), vencimiento);
    }
}
