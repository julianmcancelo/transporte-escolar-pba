using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Domain.Tests;

public sealed class HabilitacionTests
{
    private static Habilitacion CrearHabilitacionBorrador(
        TipoTitular tipoTitular = TipoTitular.PersonaFisica,
        TipoTramite tipoTramite = TipoTramite.Nueva,
        string numeroExpediente = "P001234/2026") =>
        new(
            Guid.NewGuid(),
            "055",
            tipoTitular,
            "Juan Pérez",
            "20301234567",
            AlcanceServicio.Comunal,
            "usuario-1",
            numeroExpediente,
            tipoTramite);

    private static void CargarDocumentacionCompleta(Habilitacion habilitacion)
    {
        foreach (var tipo in Enum.GetValues<TipoDocumento>())
        {
            habilitacion.AgregarDocumento(tipo, $"{tipo}.pdf", $"blob://{tipo}.pdf", "usuario-1");
        }
    }

    [Fact]
    public void CrearHabilitacion_IniciaEnBorradorConVersion1YEventoInicial()
    {
        var h = CrearHabilitacionBorrador();

        Assert.Equal(EstadoHabilitacion.BORRADOR, h.Estado);
        Assert.Equal(1, h.Version);
        Assert.Single(h.EventosAuditoria);
        Assert.Equal("HABILITACION_CREADA", h.EventosAuditoria.First().TipoEvento);
    }

    [Fact]
    public void AplicarAccion_PresentarSinUnidades_LanzaExcepcion()
    {
        var h = CrearHabilitacionBorrador();
        CargarDocumentacionCompleta(h);

        var ex = Assert.Throws<ReglasDominioException>(() =>
            h.AplicarAccion(AccionHabilitacion.Presentar, "usuario-1"));

        Assert.Equal("SIN_UNIDADES", ex.Codigo);
    }

    [Fact]
    public void AplicarAccion_PresentarConDocumentacionIncompleta_LanzaExcepcion()
    {
        var h = CrearHabilitacionBorrador();
        h.AgregarVehiculo("AB123CD", 20, 2020, 2026, "usuario-1");

        var ex = Assert.Throws<ReglasDominioException>(() =>
            h.AplicarAccion(AccionHabilitacion.Presentar, "usuario-1"));

        Assert.Equal("DOCUMENTACION_INCOMPLETA", ex.Codigo);
    }

    [Fact]
    public void FlujoCompleto_HastaHabilitada_CalculaVigenciaYIncrementaVersion()
    {
        var h = CrearHabilitacionBorrador();
        h.AgregarVehiculo("AB123CD", 20, 2020, 2026, "usuario-1");
        CargarDocumentacionCompleta(h);
        h.AsignarIdentificador(7, "admin-1");

        var versionAntesDeTransiciones = h.Version;

        h.AplicarAccion(AccionHabilitacion.Presentar, "usuario-1");
        h.AplicarAccion(AccionHabilitacion.TomarRevision, "inspector-1");
        h.AplicarAccion(AccionHabilitacion.Observar, "inspector-1", "Falta firma en formulario");
        h.AplicarAccion(AccionHabilitacion.Presentar, "usuario-1");
        h.AplicarAccion(AccionHabilitacion.TomarRevision, "inspector-1");
        h.AplicarAccion(AccionHabilitacion.DictamenFavorable, "inspector-1");
        h.AplicarAccion(AccionHabilitacion.EmitirResolucion, "director-1");
        h.AplicarAccion(
            AccionHabilitacion.Notificar,
            "notificador-1",
            fechaOtorgamiento: new DateOnly(2026, 2, 20),
            cicloInicio: new DateOnly(2026, 3, 2),
            cicloInicioSiguiente: new DateOnly(2027, 3, 1));

        Assert.Equal(EstadoHabilitacion.HABILITADA, h.Estado);
        Assert.Equal("0550007", h.NumeroIdentificador);
        Assert.Equal(new DateOnly(2027, 2, 28), h.FechaVencimiento);
        Assert.Single(h.Observaciones);
        Assert.Equal(versionAntesDeTransiciones + 8, h.Version);
    }
}
