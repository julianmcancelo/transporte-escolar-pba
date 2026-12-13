using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Domain.Tests;

public sealed class TransicionEstadoTests
{
    [Theory]
    [InlineData(EstadoHabilitacion.BORRADOR, AccionHabilitacion.Presentar, EstadoHabilitacion.PRESENTADA)]
    [InlineData(EstadoHabilitacion.BORRADOR, AccionHabilitacion.Desistir, EstadoHabilitacion.DESISTIDA)]
    [InlineData(EstadoHabilitacion.PRESENTADA, AccionHabilitacion.TomarRevision, EstadoHabilitacion.EN_REVISION)]
    [InlineData(EstadoHabilitacion.PRESENTADA, AccionHabilitacion.Observar, EstadoHabilitacion.OBSERVADA)]
    [InlineData(EstadoHabilitacion.EN_REVISION, AccionHabilitacion.Observar, EstadoHabilitacion.OBSERVADA)]
    [InlineData(EstadoHabilitacion.OBSERVADA, AccionHabilitacion.Presentar, EstadoHabilitacion.PRESENTADA)]
    [InlineData(EstadoHabilitacion.EN_REVISION, AccionHabilitacion.Rechazar, EstadoHabilitacion.RECHAZADA)]
    [InlineData(EstadoHabilitacion.EN_REVISION, AccionHabilitacion.DictamenFavorable, EstadoHabilitacion.DICTAMEN_FAVORABLE)]
    [InlineData(EstadoHabilitacion.DICTAMEN_FAVORABLE, AccionHabilitacion.EmitirResolucion, EstadoHabilitacion.RESOLUCION_EMITIDA)]
    [InlineData(EstadoHabilitacion.RESOLUCION_EMITIDA, AccionHabilitacion.Notificar, EstadoHabilitacion.HABILITADA)]
    [InlineData(EstadoHabilitacion.HABILITADA, AccionHabilitacion.Suspender, EstadoHabilitacion.SUSPENDIDA)]
    [InlineData(EstadoHabilitacion.SUSPENDIDA, AccionHabilitacion.Reactivar, EstadoHabilitacion.HABILITADA)]
    [InlineData(EstadoHabilitacion.HABILITADA, AccionHabilitacion.Vencer, EstadoHabilitacion.VENCIDA)]
    [InlineData(EstadoHabilitacion.HABILITADA, AccionHabilitacion.Finalizar, EstadoHabilitacion.FINALIZADA)]
    [InlineData(EstadoHabilitacion.VENCIDA, AccionHabilitacion.Finalizar, EstadoHabilitacion.FINALIZADA)]
    public void Aplicar_TransicionesValidas_RetornaEstadoEsperado(
        EstadoHabilitacion actual,
        AccionHabilitacion accion,
        EstadoHabilitacion esperado)
    {
        var resultado = TransicionEstado.Aplicar(actual, accion);
        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData(EstadoHabilitacion.BORRADOR, AccionHabilitacion.EmitirResolucion)]
    [InlineData(EstadoHabilitacion.PRESENTADA, AccionHabilitacion.Notificar)]
    [InlineData(EstadoHabilitacion.SUSPENDIDA, AccionHabilitacion.Observar)]
    [InlineData(EstadoHabilitacion.VENCIDA, AccionHabilitacion.Reactivar)]
    public void Aplicar_TransicionesInvalidas_LanzaTransicionInvalida(
        EstadoHabilitacion actual,
        AccionHabilitacion accion)
    {
        var ex = Assert.Throws<ReglasDominioException>(() => TransicionEstado.Aplicar(actual, accion));
        Assert.Equal("TRANSICION_INVALIDA", ex.Codigo);
    }

    [Theory]
    [InlineData(EstadoHabilitacion.RECHAZADA, AccionHabilitacion.Presentar)]
    [InlineData(EstadoHabilitacion.DESISTIDA, AccionHabilitacion.Presentar)]
    [InlineData(EstadoHabilitacion.FINALIZADA, AccionHabilitacion.Reactivar)]
    public void Aplicar_EstadosTerminales_LanzaEstadoTerminal(
        EstadoHabilitacion terminal,
        AccionHabilitacion accion)
    {
        var ex = Assert.Throws<ReglasDominioException>(() => TransicionEstado.Aplicar(terminal, accion));
        Assert.Equal("ESTADO_TERMINAL", ex.Codigo);
    }
}
