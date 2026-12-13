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
using TransporteEscolar.Web.Pages.Habilitaciones;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Tests;

public sealed class DetalleExpedienteTests
{
    [Fact]
    public void GruposDocumentales_CubrenLosTreceIncisosSinDuplicados()
    {
        var tiposEnGrupos = DetalleExpedienteUi.GruposDocumentales
            .SelectMany(g => g.Tipos)
            .ToList();

        Assert.Equal(4, DetalleExpedienteUi.GruposDocumentales.Count);
        Assert.Equal(13, tiposEnGrupos.Count);
        Assert.Equal(13, tiposEnGrupos.Distinct().Count());

        foreach (var tipo in Enum.GetValues<TipoDocumento>())
        {
            Assert.Contains(tipo, tiposEnGrupos);
            Assert.False(string.IsNullOrWhiteSpace(DetalleExpedienteUi.ObtenerNombreCorto(tipo)));
            Assert.InRange(DetalleExpedienteUi.ObtenerLetra(tipo)[0], 'a', 'm');
        }
    }

    [Theory]
    [InlineData("AG204XY", "AG 204 XY")]
    [InlineData("ag204xy", "AG 204 XY")]
    [InlineData("OSJ963", "OSJ 963")]
    [InlineData("AE 890 PQ", "AE 890 PQ")]
    public void FormatearPatente_FormateaCorrectamenteFormatosArgentinos(string entrada, string esperado)
    {
        Assert.Equal(esperado, DetalleExpedienteUi.FormatearPatente(entrada));
    }

    [Fact]
    public void CalcularVencimiento_ClasificaVigenteProximoYVencido()
    {
        var hoy = new DateOnly(2026, 12, 13);

        var ok = DetalleExpedienteUi.CalcularVencimiento("VTV", hoy.AddDays(90), hoy);
        var warn = DetalleExpedienteUi.CalcularVencimiento("VTV", hoy.AddDays(15), hoy);
        var danger = DetalleExpedienteUi.CalcularVencimiento("Seguro", hoy.AddDays(-5), hoy);

        Assert.Equal("ok", ok.Nivel);
        Assert.Equal(90, ok.DiasRestantes);
        Assert.Equal("warn", warn.Nivel);
        Assert.Equal(15, warn.DiasRestantes);
        Assert.Equal("danger", danger.Nivel);
        Assert.Equal(-5, danger.DiasRestantes);
        Assert.Equal(0, danger.PorcentajeBarra);
    }

    [Fact]
    public void FiltrarYDepurarColegios_DepuraDuplicadosFiltraSinTildesYAplicaTope60()
    {
        var lista = new List<ColegioPadronDto>
        {
            new("c-1", "1", "COLEGIO LA ASUNCION", "Primario", "Dir", "Lanús", "Lanús", null, -34.7, -58.3),
            new("c-2", "2", "COLEGIO LA ASUNCIÓN", "Primario", "Dir", "Lanús", "Lanús", null, -34.7, -58.3),
            new("c-3", "3", "COLEGIO DURHAM", "Secundario", "Dir", "Lanús", "Lanús", null, -34.7, -58.3)
        };
        for (var i = 10; i < 90; i++)
        {
            lista.Add(new($"c-{i}", $"{i}", $"ESCUELA N° {i}", "Primario", "Dir", "Lanús", "Lanús", null, -34.7, -58.3));
        }

        var buscaSinTilde = DetalleExpedienteUi.FiltrarYDepurarColegios(lista, "asuncion", "Todos");
        Assert.Single(buscaSinTilde.Items);
        Assert.Equal("COLEGIO LA ASUNCIÓN", buscaSinTilde.Items[0].Nombre);

        var buscaTope = DetalleExpedienteUi.FiltrarYDepurarColegios(lista, null, "Primario");
        Assert.Equal(60, buscaTope.Items.Count);
        Assert.Equal(81, buscaTope.TotalCoincidencias);
        Assert.Contains("Mostrando 60 de 81", buscaTope.ResumenTexto);
    }

    [Fact]
    public void OnGet_ExpedienteValidoEInvalidoYTabsNormalizados()
    {
        var habService = new HabilitacionesWebService();
        var padronService = new PadronService();
        var model = CrearModelo(habService, padronService);

        var notFound = model.OnGet("inexistente");
        Assert.IsType<NotFoundResult>(notFound);

        var ok = model.OnGet("hab-0004", tab: "doc", pend: true);
        Assert.IsType<PageResult>(ok);
        Assert.Equal("doc", model.TabActiva);
        Assert.True(model.SoloPendientes);
        Assert.Equal(12, model.CantidadPresentados);
        Assert.Equal(1, model.CantidadPendientes);

        model.OnGet("hab-0004", tab: "cualquiera");
        Assert.Equal("resumen", model.TabActiva);
    }

    [Theory]
    [InlineData("resumen", "resumen")]
    [InlineData("doc", "doc")]
    [InlineData("des", "des")]
    [InlineData("uni", "uni")]
    [InlineData("his", "his")]
    public void OnGetTab_DevuelvePartialTabRespuestaParaCadaSolapa(string tabParam, string esperado)
    {
        var model = CrearModelo(new HabilitacionesWebService(), new PadronService());

        var res = model.OnGetTab("hab-0004", tabParam, pend: tabParam == "doc");
        var partial = Assert.IsType<PartialViewResult>(res);
        Assert.Equal("_DetalleTabRespuesta", partial.ViewName);
        Assert.Equal(esperado, model.TabActiva);
    }

    [Fact]
    public void OnGetBuscarColegios_FiltraYPreservaSeleccion()
    {
        var padron = new PadronService();
        padron.CrearColegio(new CrearColegioPadronInput("0600001", "COLEGIO DURHAM", "Secundario", "Dir 1", "Lanús", "Lanús", null, -34.7, -58.3));
        padron.CrearColegio(new CrearColegioPadronInput("0600002", "JARDÍN N° 914", "Inicial", "Dir 2", "Lanús", "Lanús", null, -34.7, -58.3));

        var model = CrearModelo(new HabilitacionesWebService(), padron);

        var res = model.OnGetBuscarColegios("hab-0004", q: "jardin", nivel: "Inicial", colegios: ["COLEGIO DURHAM"]);
        var partial = Assert.IsType<PartialViewResult>(res);
        Assert.Equal("_DetalleColegiosResultados", partial.ViewName);
        Assert.Single(model.BusquedaColegiosResultado.Items);
        Assert.Equal("JARDÍN N° 914", model.BusquedaColegiosResultado.Items[0].Nombre);
        Assert.Contains("COLEGIO DURHAM", model.ColegiosActuales);
    }

    [Fact]
    public void OnPostToggleDocumento_FuncionaConHtmxYSinHtmxYRegistraAuditoria()
    {
        var habService = new HabilitacionesWebService();
        var modelHtmx = CrearModelo(habService, new PadronService(), esHtmx: true);

        var resHtmx = modelHtmx.OnPostToggleDocumento("hab-0004", TipoDocumento.Tasas, false, pend: true);
        var partial = Assert.IsType<PartialViewResult>(resHtmx);
        Assert.Equal("_DetalleDocOob", partial.ViewName);
        Assert.True(modelHtmx.Response.Headers.ContainsKey("HX-Trigger"));
        Assert.Equal(13, modelHtmx.CantidadPresentados);
        Assert.Equal(0, modelHtmx.CantidadPendientes);

        var modelClasico = CrearModelo(habService, new PadronService(), esHtmx: false);
        var resClasico = modelClasico.OnPostToggleDocumento("hab-0004", TipoDocumento.Tasas, true, pend: false);
        var redirect = Assert.IsType<RedirectToPageResult>(resClasico);
        Assert.Equal("doc", redirect.RouteValues?["tab"]);

        var detalle = habService.ObtenerPorId("hab-0004")!;
        Assert.False(detalle.Checklist.First(x => x.Tipo == TipoDocumento.Tasas).Presentado);
        Assert.True(detalle.Auditoria.Count >= 3);
    }

    [Fact]
    public void OnPostMarcarTodoPresentado_MarcaFaltantesYEsIdempotente()
    {
        var habService = new HabilitacionesWebService();
        var model = CrearModelo(habService, new PadronService(), esHtmx: true);

        var res1 = model.OnPostMarcarTodoPresentado("hab-0004");
        var partial1 = Assert.IsType<PartialViewResult>(res1);
        Assert.Equal("_DetalleMarcarTodoOob", partial1.ViewName);
        Assert.Equal(0, model.CantidadPendientes);
        var auditoriaDespuesPrimera = habService.ObtenerPorId("hab-0004")!.Auditoria.Count;

        var res2 = model.OnPostMarcarTodoPresentado("hab-0004");
        Assert.IsType<PartialViewResult>(res2);
        var auditoriaDespuesSegunda = habService.ObtenerPorId("hab-0004")!.Auditoria.Count;
        Assert.Equal(auditoriaDespuesPrimera, auditoriaDespuesSegunda);
    }

    [Fact]
    public void OnPostAsignarVinculos_MantieneTempDataYPersisteEnServicio()
    {
        var habService = new HabilitacionesWebService();
        var model = CrearModelo(habService, new PadronService(), esHtmx: true);

        var res = model.OnPostAsignarVinculos(
            "hab-0004",
            ["Pérez, Juan (30.111.222)"],
            ["Gómez, Ana (32.333.444)"],
            ["COLEGIO DURHAM", "COLEGIO DURHAM"]);

        var partial = Assert.IsType<PartialViewResult>(res);
        Assert.Equal("_DetalleDesignacionOob", partial.ViewName);
        Assert.Equal("Pérez, Juan (30.111.222)", model.TempData["Conductor_hab-0004"]);
        Assert.Equal("Gómez, Ana (32.333.444)", model.TempData["Celador_hab-0004"]);
        Assert.Equal("COLEGIO DURHAM", model.TempData["Colegio_hab-0004"]);

        var detalle = habService.ObtenerPorId("hab-0004")!;
        Assert.Single(detalle.ColegiosAsignados!);
        Assert.Equal("COLEGIO DURHAM", detalle.ColegiosAsignados![0]);
    }

    [Fact]
    public void OnPostEjecutarAccion_EjecutaTransicionValidaYRechazaInvalida()
    {
        var habService = new HabilitacionesWebService();
        var model = CrearModelo(habService, new PadronService());

        var resValida = model.OnPostEjecutarAccion("hab-0004", AccionHabilitacion.TomarRevision, "Pasa a control");
        Assert.IsType<RedirectToPageResult>(resValida);
        Assert.Equal(EstadoHabilitacion.EN_REVISION, habService.ObtenerPorId("hab-0004")!.Estado);

        var resInvalida = model.OnPostEjecutarAccion("hab-0004", AccionHabilitacion.Notificar, "No corresponde");
        Assert.IsType<RedirectToPageResult>(resInvalida);
        Assert.Equal(EstadoHabilitacion.EN_REVISION, habService.ObtenerPorId("hab-0004")!.Estado);
        Assert.Contains("No se pudo ejecutar", model.MensajeEstado);
    }

    private static DetalleModel CrearModelo(
        IHabilitacionesWebService habService,
        IPadronService padronService,
        bool esHtmx = false)
    {
        var metadataProvider = new EmptyModelMetadataProvider();
        var services = new ServiceCollection()
            .AddSingleton<IModelMetadataProvider>(metadataProvider)
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext
        {
            RequestServices = services
        };
        if (esHtmx)
        {
            httpContext.Request.Headers["HX-Request"] = "true";
        }
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, "Administrador Test"),
            new Claim(ClaimTypes.Role, RolesSistema.Administrador)
        ], "TestAuth"));

        var actionContext = new ActionContext(httpContext, new RouteData(), new PageActionDescriptor());
        var model = new DetalleModel(habService, padronService)
        {
            PageContext = new PageContext(actionContext)
            {
                ViewData = new ViewDataDictionary(metadataProvider, new ModelStateDictionary())
            },
            TempData = new TempDataDictionary(httpContext, new MemoriaTempDataProvider())
        };

        return model;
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
