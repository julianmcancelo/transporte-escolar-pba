using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Pages;
using TransporteEscolar.Web.Pages.Habilitaciones;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Tests;

public sealed class CredencialTests
{
    [Fact]
    public void Evaluar_Hab0001Valida_CumpleCincoRequisitosYSinMarcaDeAgua()
    {
        var servicio = new HabilitacionesWebService();
        var item = servicio.ObtenerPorId("hab-0001")!;

        var ev = CredencialHabilitacionUi.Evaluar(item);

        Assert.True(ev.EsValida);
        Assert.False(ev.MostrarMarcaDeAgua);
        Assert.True(ev.TieneLicencia);
        Assert.Equal("168-0001", ev.NumeroLicenciaTexto);
        Assert.Equal(5, ev.Requisitos.Count);
        Assert.All(ev.Requisitos, r => Assert.True(r.Cumplido));
        Assert.Equal(0, ev.RequisitosFaltantes);
        Assert.Equal("Lista para emitir.", ev.PanelResumenTexto);
        Assert.Equal("Imprimir / Guardar PDF", ev.BotonImprimirTexto);
    }

    [Fact]
    public void Evaluar_Hab0004Presentada_EsVistaPreviaConMarcaDeAguaYCincoFaltantes()
    {
        var servicio = new HabilitacionesWebService();
        var item = servicio.ObtenerPorId("hab-0004")!;

        var ev = CredencialHabilitacionUi.Evaluar(item);

        Assert.False(ev.EsValida);
        Assert.True(ev.MostrarMarcaDeAgua);
        Assert.False(ev.TieneLicencia);
        Assert.Equal("Pendiente", ev.NumeroLicenciaTexto);
        Assert.Equal(5, ev.RequisitosFaltantes);
        Assert.All(ev.Requisitos, r => Assert.False(r.Cumplido));
        Assert.Equal("Imprimir vista previa", ev.BotonImprimirTexto);
    }

    [Fact]
    public void Evaluar_HabilitadaSinNumeroLicencia_ActivaMarcaDeAguaEnBackend()
    {
        var servicio = new HabilitacionesWebService();
        var baseDto = servicio.ObtenerPorId("hab-0001")!;
        var sinLicencia = baseDto with { NumeroLicencia = null };

        var ev = CredencialHabilitacionUi.Evaluar(sinLicencia);

        Assert.False(ev.EsValida);
        Assert.True(ev.MostrarMarcaDeAgua);
        Assert.False(ev.TieneLicencia);
        Assert.Equal("Pendiente", ev.NumeroLicenciaTexto);
        Assert.Equal("Imprimir vista previa", ev.BotonImprimirTexto);
    }

    [Fact]
    public void QrVerificacionService_GeneraSvgValidoSinScripts()
    {
        var qrService = new QrVerificacionService();

        var svg = qrService.GenerarSvg(
            "http://localhost:5080/Verificar/HAB-0001-2026",
            "Código QR de verificación HAB-0001-2026");

        Assert.StartsWith("<svg ", svg, StringComparison.Ordinal);
        Assert.Contains("viewBox=", svg, StringComparison.Ordinal);
        Assert.Contains("<path ", svg, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"C", svg, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", svg, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("style=", svg, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CredencialOnGet_ManejaInexistenteYGeneraQrYUrlParaValidasYPreview()
    {
        var servicio = new HabilitacionesWebService();
        var model = CrearCredencialModel(servicio, scheme: "https", host: "transporte.lanus.gob.ar");

        Assert.IsType<NotFoundResult>(model.OnGet("inexistente"));

        Assert.IsType<PageResult>(model.OnGet("hab-0001"));
        Assert.True(model.Evaluacion.EsValida);
        Assert.Equal("https://transporte.lanus.gob.ar/Verificar/HAB-0001-2026", model.UrlVerificacion);
        Assert.Contains("<svg ", model.QrSvg, StringComparison.Ordinal);

        Assert.IsType<PageResult>(model.OnGet("hab-0004"));
        Assert.True(model.Evaluacion.MostrarMarcaDeAgua);
        Assert.Equal("https://transporte.lanus.gob.ar/Verificar/HAB-0004-2026", model.UrlVerificacion);
        Assert.Contains("<svg ", model.QrSvg, StringComparison.Ordinal);
    }

    [Fact]
    public void OnPostRegistrarImpresion_AuditaSoloCredencialValida()
    {
        var servicio = new HabilitacionesWebService();
        var modelAjax = CrearCredencialModel(servicio, esAjax: true);

        var antesHab0001 = servicio.ObtenerPorId("hab-0001")!.Auditoria.Count;
        var resValida = modelAjax.OnPostRegistrarImpresion("hab-0001");
        var jsonValida = Assert.IsType<JsonResult>(resValida);
        var payloadValida = jsonValida.Value!.ToString()!;
        Assert.Contains("True", payloadValida, StringComparison.OrdinalIgnoreCase);

        var auditoriaHab0001 = servicio.ObtenerPorId("hab-0001")!.Auditoria;
        Assert.Equal(antesHab0001 + 1, auditoriaHab0001.Count);
        Assert.Equal("Impresión de credencial", auditoriaHab0001[0].Accion);
        Assert.Contains("168-0001", auditoriaHab0001[0].Detalle, StringComparison.Ordinal);

        var antesHab0004 = servicio.ObtenerPorId("hab-0004")!.Auditoria.Count;
        var resPreview = modelAjax.OnPostRegistrarImpresion("hab-0004");
        var jsonPreview = Assert.IsType<JsonResult>(resPreview);
        Assert.Contains("False", jsonPreview.Value!.ToString()!, StringComparison.OrdinalIgnoreCase);

        var despuesHab0004 = servicio.ObtenerPorId("hab-0004")!.Auditoria.Count;
        Assert.Equal(antesHab0004, despuesHab0004);
    }

    [Fact]
    public void VerificarModel_ConsultaPublicaNoExponeDatosSensiblesYEnmascaraTitular()
    {
        Assert.Equal("F., L. B.", CredencialHabilitacionUi.OcultarTitularParaPublico("Fernández, Laura Beatriz", TipoTitular.PersonaFisica));
        Assert.Equal("Transportes Escolares del Sur S.R.L.", CredencialHabilitacionUi.OcultarTitularParaPublico("Transportes Escolares del Sur S.R.L.", TipoTitular.PersonaJuridica));

        var servicio = new HabilitacionesWebService();
        var verificar = new VerificarModel(servicio);

        verificar.OnGet("hab-0001-2026");
        Assert.True(verificar.Encontrada);
        Assert.True(verificar.EsValida);
        Assert.Equal("168-0001", verificar.NumeroLicencia);
        Assert.Equal("HAB-0001-2026", verificar.CodigoVerificacion);
        Assert.Contains(verificar.Unidades, u => u.Dominio == "AF 412 KL");

        verificar.OnGet("HAB-0004-2026");
        Assert.True(verificar.Encontrada);
        Assert.False(verificar.EsValida);
        Assert.Equal("F., L. B.", verificar.TitularPublico);

        verificar.OnGet("INEXISTENTE-9999");
        Assert.False(verificar.Encontrada);
        Assert.False(verificar.EsValida);
    }

    [Fact]
    public void EjecutarAccion_AlHabilitarHab0004AsignaLicenciaArt10YPermiteVerificar()
    {
        var servicio = new HabilitacionesWebService();
        Assert.True(servicio.EjecutarAccion("hab-0004", AccionHabilitacion.TomarRevision, null, "tester"));
        Assert.True(servicio.EjecutarAccion("hab-0004", AccionHabilitacion.DictamenFavorable, null, "tester"));
        Assert.True(servicio.EjecutarAccion("hab-0004", AccionHabilitacion.EmitirResolucion, null, "tester"));
        Assert.True(servicio.EjecutarAccion("hab-0004", AccionHabilitacion.Notificar, null, "tester"));

        var habilitada = servicio.ObtenerPorId("hab-0004")!;
        Assert.Equal(EstadoHabilitacion.HABILITADA, habilitada.Estado);
        Assert.Equal("093-0004", habilitada.NumeroLicencia);
        Assert.NotNull(habilitada.FechaEmisionCredencial);

        var encontrada = servicio.ObtenerPorCodigoVerificacion("HAB-0004-2026");
        Assert.NotNull(encontrada);
        Assert.Equal("093-0004", encontrada!.NumeroLicencia);
    }

    private static CredencialModel CrearCredencialModel(
        IHabilitacionesWebService servicio,
        string? scheme = null,
        string? host = null,
        bool esAjax = false)
    {
        var metadataProvider = new EmptyModelMetadataProvider();
        var services = new ServiceCollection()
            .AddSingleton<IModelMetadataProvider>(metadataProvider)
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = services };
        if (!string.IsNullOrEmpty(scheme)) httpContext.Request.Scheme = scheme;
        if (!string.IsNullOrEmpty(host)) httpContext.Request.Host = new HostString(host);
        if (esAjax) httpContext.Request.Headers["X-Requested-With"] = "XMLHttpRequest";

        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, "Administrador Test"),
            new Claim(ClaimTypes.Role, RolesSistema.Administrador)
        ], "TestAuth"));

        var actionContext = new ActionContext(httpContext, new RouteData(), new PageActionDescriptor());
        return new CredencialModel(servicio, new QrVerificacionService())
        {
            PageContext = new PageContext(actionContext)
            {
                ViewData = new ViewDataDictionary(metadataProvider, new ModelStateDictionary())
            },
            TempData = new TempDataDictionary(httpContext, new MemoriaTempDataProvider())
        };
    }

    private sealed class MemoriaTempDataProvider : ITempDataProvider
    {
        private Dictionary<string, object?> _datos = new();

        public IDictionary<string, object?> LoadTempData(HttpContext context) =>
            new Dictionary<string, object?>(_datos);

        public void SaveTempData(HttpContext context, IDictionary<string, object?> values) =>
            _datos = new Dictionary<string, object?>(values);
    }
}
