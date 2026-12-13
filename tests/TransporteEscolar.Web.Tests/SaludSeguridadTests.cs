using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using TransporteEscolar.Web.Pages;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Tests;

public sealed class SaludSeguridadTests
{
    private sealed class StubHostEnvironment(string environmentName = "Development") : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "TransporteEscolar.Web";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static ClaimsPrincipal CrearUsuario(string rol, string? partido = null, string? cuitCuil = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "Usuario Prueba"),
            new(ClaimTypes.Email, "test@transporte.gba.gob.ar"),
            new(ClaimTypes.Role, rol)
        };
        if (!string.IsNullOrWhiteSpace(partido))
            claims.Add(new Claim(ClaimsSistema.Partido, partido));
        if (!string.IsNullOrWhiteSpace(cuitCuil))
            claims.Add(new Claim(ClaimsSistema.CuitCuil, cuitCuil));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    private static (SaludModel Model, DefaultHttpContext HttpContext) CrearSaludModel(
        ClaimsPrincipal user,
        IUsuariosService? usuarios = null,
        IHabilitacionesWebService? habilitaciones = null,
        IPadronService? padron = null,
        Dictionary<string, string?>? configValues = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues ?? new Dictionary<string, string?>())
            .Build();

        var httpContext = new DefaultHttpContext { User = user };
        var model = new SaludModel(
            usuarios ?? new UsuariosService(),
            habilitaciones ?? new HabilitacionesWebService(),
            padron ?? new PadronService(),
            configuration,
            new StubHostEnvironment("Production"))
        {
            PageContext = new PageContext(new ActionContext(httpContext, new RouteData(), new PageActionDescriptor()))
        };

        return (model, httpContext);
    }

    [Fact]
    public void SaludModel_TieneAtributoAuthorizeRestringidoAAdministradores()
    {
        var attr = typeof(SaludModel).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(attr);
        Assert.False(string.IsNullOrWhiteSpace(attr.Roles));

        var rolesPermitidos = attr.Roles!
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Assert.Contains(RolesSistema.SuperAdmin, rolesPermitidos);
        Assert.Contains(RolesSistema.Administrador, rolesPermitidos);
        Assert.Contains(RolesSistema.AdminPartido, rolesPermitidos);
        Assert.Equal(3, rolesPermitidos.Length);
    }

    [Theory]
    [InlineData(RolesSistema.Consulta)]
    [InlineData(RolesSistema.Operador)]
    [InlineData(RolesSistema.Revisor)]
    [InlineData(RolesSistema.Contribuyente)]
    public void OnGet_RolesNoAdministradores_RecibenForbid(string rol)
    {
        var user = CrearUsuario(rol, partido: "Lanús", cuitCuil: "30712345678");
        var (model, _) = CrearSaludModel(user);

        var resultado = model.OnGet();

        Assert.IsType<ForbidResult>(resultado);
    }

    [Fact]
    public void OnGet_SuperAdmin_RecibePageResult_CabeceraNoStore_YMetricasGlobales()
    {
        var usuarios = new UsuariosService();
        usuarios.Crear("Admin Lanús", "admin.lanus@gba.gob.ar", RolesSistema.AdminPartido, "ClaveSegura123!", "Lanús");
        usuarios.Crear("Admin Avellaneda", "admin.avellaneda@gba.gob.ar", RolesSistema.AdminPartido, "ClaveSegura123!", "Avellaneda");

        var habilitaciones = new HabilitacionesWebService();
        var padron = new PadronService();

        var superAdmin = CrearUsuario(RolesSistema.SuperAdmin);
        var (model, httpContext) = CrearSaludModel(superAdmin, usuarios, habilitaciones, padron);

        var resultado = model.OnGet();

        Assert.IsType<PageResult>(resultado);
        Assert.True(model.SistemaOperativo);
        Assert.True(model.EsVistaGlobal);
        Assert.Equal("Provincia", model.JurisdiccionConsultada);
        Assert.Contains("no-store", httpContext.Response.Headers["Cache-Control"].ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("no-cache", httpContext.Response.Headers["Pragma"].ToString());

        Assert.Equal(habilitaciones.Listar().Count, model.TotalExpedientes);
        Assert.Equal(usuarios.Listar().Count, model.TotalUsuarios);
        Assert.Equal(padron.ListarPersonas().Count, model.TotalPersonas);
        Assert.Equal(padron.ListarVehiculos().Count, model.TotalVehiculos);
        Assert.Equal(padron.ListarColegios().Count, model.TotalEstablecimientos);
    }

    [Fact]
    public void OnGet_AdminPartido_RecibePageResult_CabeceraNoStore_YMetricasAcotadasPorPartido()
    {
        var usuarios = new UsuariosService();
        usuarios.Crear("Admin Lanús", "admin.lanus@gba.gob.ar", RolesSistema.AdminPartido, "ClaveSegura123!", "Lanús");
        usuarios.Crear("Admin Avellaneda", "admin.avellaneda@gba.gob.ar", RolesSistema.AdminPartido, "ClaveSegura123!", "Avellaneda");

        var habilitaciones = new HabilitacionesWebService();
        var padron = new PadronService();

        var adminAvellaneda = CrearUsuario(RolesSistema.AdminPartido, partido: "Avellaneda");
        var (model, httpContext) = CrearSaludModel(adminAvellaneda, usuarios, habilitaciones, padron);

        var resultado = model.OnGet();

        Assert.IsType<PageResult>(resultado);
        Assert.True(model.SistemaOperativo);
        Assert.False(model.EsVistaGlobal);
        Assert.Equal("Avellaneda", model.JurisdiccionConsultada);
        Assert.Contains("no-store", httpContext.Response.Headers["Cache-Control"].ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("no-cache", httpContext.Response.Headers["Pragma"].ToString());

        Assert.Equal(habilitaciones.Listar(partido: "Avellaneda").Count, model.TotalExpedientes);
        Assert.Equal(usuarios.Listar(partidoFiltro: "Avellaneda").Count, model.TotalUsuarios);
        Assert.Equal(padron.ListarPersonas(partido: "Avellaneda").Count, model.TotalPersonas);
        Assert.Equal(padron.ListarVehiculos(partido: "Avellaneda").Count, model.TotalVehiculos);
        Assert.Equal(padron.ListarColegios(partido: "Avellaneda").Count, model.TotalEstablecimientos);

        // Verificar que realmente está acotado (Avellaneda tiene menos usuarios que el total global)
        Assert.True(model.TotalUsuarios < usuarios.Listar().Count);
    }
}
