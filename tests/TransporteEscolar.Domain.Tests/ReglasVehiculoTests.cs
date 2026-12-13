using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Domain.Tests;

public sealed class ReglasVehiculoTests
{
    [Fact]
    public void ValidarAntiguedad_Con16AniosExactos_PermiteIngreso()
    {
        var ex = Record.Exception(() => ReglasVehiculo.ValidarAntiguedad(2010, 2026));
        Assert.Null(ex);
    }

    [Fact]
    public void ValidarAntiguedad_Con17AniosSinExcepcion_LanzaExcepcion()
    {
        var ex = Assert.Throws<ReglasDominioException>(() => ReglasVehiculo.ValidarAntiguedad(2009, 2026));
        Assert.Equal("ANTIGUEDAD_INGRESO_EXCEDIDA", ex.Codigo);
    }

    [Fact]
    public void ValidarAntiguedad_Con17AniosYRenovacionComunalConExcepcion_PermiteContinuidad()
    {
        var ex = Record.Exception(() =>
            ReglasVehiculo.ValidarAntiguedad(2009, 2026, esRenovacionComunalConExcepcion: true));
        Assert.Null(ex);
    }

    [Fact]
    public void ValidarAntiguedad_Con22Anios_LanzaVidaUtilAgotadaInclusoConExcepcion()
    {
        var ex = Assert.Throws<ReglasDominioException>(() =>
            ReglasVehiculo.ValidarAntiguedad(2004, 2026, esRenovacionComunalConExcepcion: true));
        Assert.Equal("VIDA_UTIL_AGOTADA", ex.Codigo);
    }

    [Fact]
    public void ValidarCupo_PersonaFisicaCon2Unidades_LanzaCupoExcedidoAlIntentarTercera()
    {
        Assert.Null(Record.Exception(() => ReglasVehiculo.ValidarCupo(TipoTitular.PersonaFisica, 0)));
        Assert.Null(Record.Exception(() => ReglasVehiculo.ValidarCupo(TipoTitular.PersonaFisica, 1)));

        var ex = Assert.Throws<ReglasDominioException>(() =>
            ReglasVehiculo.ValidarCupo(TipoTitular.PersonaFisica, 2));
        Assert.Equal("CUPO_EXCEDIDO", ex.Codigo);
    }

    [Fact]
    public void ValidarCupo_PersonaJuridica_PermiteMasDeDosUnidades()
    {
        var ex = Record.Exception(() => ReglasVehiculo.ValidarCupo(TipoTitular.PersonaJuridica, 5));
        Assert.Null(ex);
    }
}
