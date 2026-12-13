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

public sealed class CrearSolicitudTests
{
    [Theory]
    [InlineData("B891/2026", "B-000891/2026")]
    [InlineData("g-001234/2026", "G-001234/2026")]
    [InlineData("a122026", "A-000012/2026")]
    [InlineData("123456/2026", null)]
    [InlineData("", null)]
    public void NormalizarExpediente_ValidaYFormateaCorrectamente(string entrada, string? esperado)
    {
        Assert.Equal(esperado, CrearModel.NormalizarExpediente(entrada));
    }

    [Theory]
    [InlineData("025-0001", "025-0001")]
    [InlineData("1680012", "168-0012")]
    [InlineData("12-001", null)]
    [InlineData("", null)]
    public void NormalizarLicencia_ValidaYFormateaCorrectamente(string entrada, string? esperado)
    {
        Assert.Equal(esperado, CrearModel.NormalizarLicencia(entrada));
    }

    [Theory]
    [InlineData("AA123BB", true)]
    [InlineData("aa 123 bb", true)]
    [InlineData("ABC123", true)]
    [InlineData("A123", false)]
    [InlineData("", false)]
    public void EsDominioValido_ValidaFormatosArgentinos(string entrada, bool esperado)
    {
        Assert.Equal(esperado, CrearModel.EsDominioValido(entrada));
    }

    [Fact]
    public void OnGetBuscarPersona_BuscaPorPadronYPorExpedientesExistentes()
    {
        var habService = new HabilitacionesWebService();
        var padron = new PadronService();
        var model = CrearModelo(habService, padron);

        var corto = model.OnGetBuscarPersona("123", null);
        var contentCorto = Assert.IsType<ContentResult>(corto);
        Assert.Equal(string.Empty, contentCorto.Content);

        // Titular presente en hab-0004 (27-31987654-5 / DNI 31987654) con vehículo AG 204 XY
        var resHab = model.OnGetBuscarPersona("31.987.654", null);
        var partialHab = Assert.IsType<PartialViewResult>(resHab);
        var vmHab = Assert.IsType<PersonaEncontradaViewModel>(partialHab.Model);
        Assert.True(vmHab.Encontrada);
        Assert.Equal("Fernández, Laura Beatriz", vmHab.Nombre);
        Assert.Equal("B000891/2026", vmHab.TramiteExistente);
        Assert.Contains(vmHab.VehiculosTitular!, v => v.Dominio == "AG204XY");

        // Persona registrada en PadronService con vehículo vinculado
        var per = padron.CrearPersona(new CrearPersonaPadronInput(
            "Marcos", null, "Pereyra", "30.111.222", "20-30111222-8",
            TipoTitular.PersonaFisica, RolPadron.Titular, null,
            "Mitre 400", "Lanús Oeste", "Lanús", "marcos@test.ar"));
        padron.CrearVehiculo(new CrearVehiculoPadronInput(
            "AE555ZZ", "Iveco", "Daily", 2022, null, null, 19,
            DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
            null, null,
            DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
            DateOnly.FromDateTime(DateTime.Today.AddMonths(3)),
            per.Id));

        var resPadron = model.OnGetBuscarPersona(null, "20-30111222-8");
        var partialPadron = Assert.IsType<PartialViewResult>(resPadron);
        var vmPadron = Assert.IsType<PersonaEncontradaViewModel>(partialPadron.Model);
        Assert.True(vmPadron.Encontrada);
        Assert.Equal("Pereyra, Marcos", vmPadron.Nombre);
        Assert.True(vmPadron.TieneCupoDisponible);
        Assert.Contains(vmPadron.VehiculosTitular!, v => v.Dominio == "AE555ZZ");

        var resNueva = model.OnGetBuscarPersona("99.999.999", null);
        var partialNueva = Assert.IsType<PartialViewResult>(resNueva);
        var vmNueva = Assert.IsType<PersonaEncontradaViewModel>(partialNueva.Model);
        Assert.False(vmNueva.Encontrada);
    }

    [Fact]
    public void OnGetBuscarColegios_FiltraSinTildesYAplicaTope60PreservandoSeleccion()
    {
        var padron = new PadronService();
        padron.CrearColegio(new CrearColegioPadronInput("0600001", "COLEGIO LA ASUNCION", "Primario", "Dir 1", "Lanús", "Lanús", null, -34.7, -58.3));
        padron.CrearColegio(new CrearColegioPadronInput("0600002", "COLEGIO LA ASUNCIÓN", "Primario", "Dir 2", "Lanús", "Lanús", null, -34.7, -58.3));
        for (var i = 10; i < 85; i++)
        {
            padron.CrearColegio(new CrearColegioPadronInput($"0600{i:D3}", $"ESCUELA TÉCNICA N° {i}", "Secundario", $"Dir {i}", "Lanús", "Lanús", null, -34.7, -58.3));
        }

        var model = CrearModelo(new HabilitacionesWebService(), padron);

        var resFiltro = model.OnGetBuscarColegios("asuncion", "Todos", ["COLEGIO LA ASUNCIÓN"]);
        var partial = Assert.IsType<PartialViewResult>(resFiltro);
        Assert.Equal("_CrearColegiosResultados", partial.ViewName);
        Assert.Single(model.BusquedaColegiosResultado.Items);
        Assert.Equal("COLEGIO LA ASUNCIÓN", model.BusquedaColegiosResultado.Items[0].Nombre);

        model.OnGetBuscarColegios(null, "Secundario", []);
        Assert.Equal(60, model.BusquedaColegiosResultado.Items.Count);
        Assert.Equal(75, model.BusquedaColegiosResultado.TotalCoincidencias);
    }

    [Fact]
    public void OnPost_SolicitudCompletaYPresentarTrue_CreaPresentadaPersisteVinculosYRedirigeAConfirmacion()
    {
        var habService = new HabilitacionesWebService();
        var padron = new PadronService();
        var model = CrearModelo(habService, padron);

        model.TipoTramite = TipoTramite.Nueva;
        model.NumeroExpediente = "b555/2026";
        model.NumeroLicencia = "1680055";
        model.CuitCuil = "20345678901";
        model.TipoTitular = TipoTitular.PersonaFisica;
        model.TitularNombre = "García, Sofía";
        model.CorreoElectronico = "sofia.garcia@test.ar";
        model.DomicilioLegal = "9 de Julio 1200, Lanús";
        model.Partido = "Lanús";
        model.Alcance = AlcanceServicio.Comunal;
        model.DominioVehiculo = "af 123 cd";
        model.MarcaModeloVehiculo = "Renault Master";
        model.AnioFabricacion = 2023;
        model.CapacidadAsientos = 16;
        model.ConductoresSeleccionados = ["Pérez, Juan (30.111.222)"];
        model.ColegiosSeleccionados = ["ESCUELA PRIMARIA N° 1"];
        model.DocumentosSeleccionados = Enum.GetValues<TipoDocumento>().ToList();
        model.PresentarInmediatamente = true;

        var res = model.OnPost();
        var redirect = Assert.IsType<RedirectToPageResult>(res);
        Assert.Equal("/Habilitaciones/Confirmacion", redirect.PageName);

        var idCreado = Assert.IsType<string>(redirect.RouteValues?["id"]);
        var detalle = habService.ObtenerPorId(idCreado)!;
        Assert.Equal("B-000555/2026", detalle.NumeroExpediente);
        Assert.Equal("168-0055", detalle.NumeroLicencia);
        Assert.Equal("20-34567890-1", detalle.CuitCuil);
        Assert.Equal("AF123CD", detalle.Unidades[0].Dominio);
        Assert.Equal(EstadoHabilitacion.PRESENTADA, detalle.Estado);
        Assert.Single(detalle.ColegiosAsignados!);
        Assert.NotNull(padron.BuscarPersonaPorDniCuit("20-34567890-1"));
    }

    [Fact]
    public void OnPost_PresentarFalseODocsIncompletos_CreaComoBorradorYCalculaPasoConError()
    {
        var habService = new HabilitacionesWebService();
        var padron = new PadronService();
        var model = CrearModelo(habService, padron);

        model.NumeroExpediente = "G-000777/2026";
        model.CuitCuil = "30.888.777";
        model.TitularNombre = "Domínguez, Raúl";
        model.CorreoElectronico = "raul@test.ar";
        model.DomicilioLegal = "Belgrano 400";
        model.Partido = "Lanús";
        model.DominioVehiculo = "AE999AA";
        model.CapacidadAsientos = 15;
        model.DocumentosSeleccionados = Enum.GetValues<TipoDocumento>().ToList();
        model.PresentarInmediatamente = false;

        var res = model.OnPost();
        var redirect = Assert.IsType<RedirectToPageResult>(res);
        var idCreado = Assert.IsType<string>(redirect.RouteValues?["id"]);
        Assert.Equal(EstadoHabilitacion.BORRADOR, habService.ObtenerPorId(idCreado)!.Estado);

        // Error en paso 2 (Unidad / Dominio)
        var modelError = CrearModelo(habService, padron);
        modelError.NumeroExpediente = "G-000778/2026";
        modelError.CuitCuil = "30.888.777";
        modelError.TitularNombre = "Domínguez, Raúl";
        modelError.CorreoElectronico = "raul@test.ar";
        modelError.DomicilioLegal = "Belgrano 400";
        modelError.Partido = "Lanús";
        modelError.DominioVehiculo = "MAL";
        modelError.CapacidadAsientos = 15;

        var pageErr = modelError.OnPost();
        Assert.IsType<PageResult>(pageErr);
        Assert.False(modelError.ModelState.IsValid);
        Assert.Equal(2, modelError.PasoInicialConError);
    }

    [Fact]
    public void Modales_CrearPersonaYVehiculo_SiguenOperativos()
    {
        var model = CrearModelo(new HabilitacionesWebService(), new PadronService());

        var resPer = model.OnPostCrearPersonaModal(
            "Lucía", null, "Méndez", "34.123.456", "27-34123456-2",
            TipoTitular.PersonaFisica, "Sarmiento 200", "Lanús", "Lanús", "lucia@test.ar", null);
        var partialPer = Assert.IsType<PartialViewResult>(resPer);
        var vmPer = Assert.IsType<PersonaEncontradaViewModel>(partialPer.Model);
        Assert.True(vmPer.Encontrada);
        Assert.Equal("Méndez, Lucía", vmPer.Nombre);

        var resVeh = model.OnPostCrearVehiculoModal(
            "AG888TT", "Fiat", "Ducato", 2024, null, null, 18,
            DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
            null, null,
            DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
            DateOnly.FromDateTime(DateTime.Today.AddMonths(3)));
        var contentVeh = Assert.IsType<ContentResult>(resVeh);
        Assert.Contains("data-dominio=\"AG888TT\"", contentVeh.Content, StringComparison.Ordinal);
        Assert.Contains("data-asientos=\"18\"", contentVeh.Content, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfirmacionOnGet_ManejaInexistenteYDiferenciaPresentadaDeBorrador()
    {
        var habService = new HabilitacionesWebService();
        var confirmacion = new ConfirmacionModel(habService);

        Assert.IsType<NotFoundResult>(confirmacion.OnGet("inexistente"));

        // hab-0004 inicia como PRESENTADA
        Assert.IsType<PageResult>(confirmacion.OnGet("hab-0004"));
        Assert.True(confirmacion.EsPresentada);
        Assert.Equal("¡Solicitud presentada!", confirmacion.Titulo);

        // Crear una en BORRADOR
        var borrador = habService.Crear(new CrearHabilitacionInput(
            "T-000111/2026", TipoTramite.Nueva, "Test Borrador", "20-11111111-1",
            "Dir 1", "t@t.ar", TipoTitular.PersonaFisica, AlcanceServicio.Comunal,
            "Lanús", null, null, null, "AA111BB", "Sprinter", 2022, 15,
            DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
            DateOnly.FromDateTime(DateTime.Today.AddMonths(6)),
            Enum.GetValues<TipoDocumento>(),
            PresentarInmediatamente: false), "tester");

        Assert.IsType<PageResult>(confirmacion.OnGet(borrador.Id));
        Assert.False(confirmacion.EsPresentada);
        Assert.Equal("¡Solicitud guardada!", confirmacion.Titulo);
    }

    private static CrearModel CrearModelo(IHabilitacionesWebService habService, IPadronService padronService)
    {
        var metadataProvider = new EmptyModelMetadataProvider();
        var services = new ServiceCollection()
            .AddSingleton<IModelMetadataProvider>(metadataProvider)
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = services };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, "Administrador Test"),
            new Claim(ClaimTypes.Role, RolesSistema.Administrador)
        ], "TestAuth"));

        var actionContext = new ActionContext(httpContext, new RouteData(), new PageActionDescriptor());
        return new CrearModel(habService, padronService)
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
