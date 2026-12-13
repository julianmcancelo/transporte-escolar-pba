using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Domain.Tests;

public sealed class ReglasViajeEspecialTests
{
    [Fact]
    public void CalcularAdultosRequeridos_Para25Alumnos_Retorna3Adultos()
    {
        var adultos = ReglasViajeEspecial.CalcularAdultosRequeridos(25);
        Assert.Equal(3, adultos);
    }

    [Fact]
    public void ValidarViaje_200KmExactosSinLicencia_EsValido()
    {
        var ex = Record.Exception(() =>
            ReglasViajeEspecial.ValidarViaje(
                distanciaKm: 200,
                tieneLicenciaExcursionClaseA: false,
                cantidadAlumnos: 25,
                cantidadAdultos: 3,
                asientosUnidad: 30));

        Assert.Null(ex);
    }

    [Fact]
    public void ValidarViaje_201KmSinLicencia_LanzaExcepcion()
    {
        var ex = Assert.Throws<ReglasDominioException>(() =>
            ReglasViajeEspecial.ValidarViaje(
                distanciaKm: 201,
                tieneLicenciaExcursionClaseA: false,
                cantidadAlumnos: 25,
                cantidadAdultos: 3,
                asientosUnidad: 30));

        Assert.Equal("LICENCIA_EXCURSION_REQUERIDA", ex.Codigo);
    }

    [Fact]
    public void ValidarViaje_201KmConLicenciaClaseA_EsValido()
    {
        var ex = Record.Exception(() =>
            ReglasViajeEspecial.ValidarViaje(
                distanciaKm: 201,
                tieneLicenciaExcursionClaseA: true,
                cantidadAlumnos: 25,
                cantidadAdultos: 3,
                asientosUnidad: 30));

        Assert.Null(ex);
    }

    [Fact]
    public void ValidarViaje_AdultosInsuficientes_LanzaExcepcion()
    {
        var ex = Assert.Throws<ReglasDominioException>(() =>
            ReglasViajeEspecial.ValidarViaje(
                distanciaKm: 50,
                tieneLicenciaExcursionClaseA: false,
                cantidadAlumnos: 25,
                cantidadAdultos: 2,
                asientosUnidad: 30));

        Assert.Equal("ADULTOS_INSUFICIENTES", ex.Codigo);
    }
}
