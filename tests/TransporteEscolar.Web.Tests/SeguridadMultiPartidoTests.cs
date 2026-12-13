using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using TransporteEscolar.Web.Pages.Habilitaciones;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Tests;

public sealed class SeguridadMultiPartidoTests
{
    private static ClaimsPrincipal CrearUsuario(string rol, string? partido = null, string? cuitCuil = null, string email = "test@transporte.gba.gob.ar")
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "Usuario Prueba"),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Role, rol)
        };
        if (!string.IsNullOrWhiteSpace(partido))
            claims.Add(new Claim(ClaimsSistema.Partido, partido));
        if (!string.IsNullOrWhiteSpace(cuitCuil))
            claims.Add(new Claim(ClaimsSistema.CuitCuil, cuitCuil));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    [Theory]
    [InlineData(RolesSistema.SuperAdmin, PermisosSistema.UsuariosGestionar, true)]
    [InlineData(RolesSistema.AdminPartido, PermisosSistema.UsuariosGestionar, true)]
    [InlineData(RolesSistema.Revisor, PermisosSistema.ExpedientesRevisar, true)]
    [InlineData(RolesSistema.Revisor, PermisosSistema.ExpedientesCrear, false)]
    [InlineData(RolesSistema.Operador, PermisosSistema.ExpedientesCrear, true)]
    [InlineData(RolesSistema.Operador, PermisosSistema.ExpedientesRevisar, false)]
    [InlineData(RolesSistema.Consulta, PermisosSistema.ExpedientesVer, true)]
    [InlineData(RolesSistema.Consulta, PermisosSistema.PadronEditar, false)]
    [InlineData(RolesSistema.Contribuyente, PermisosSistema.MiHabilitacionVer, true)]
    [InlineData(RolesSistema.Contribuyente, PermisosSistema.ExpedientesVer, false)]
    public void PermisosSistema_RespetaMatrizPorRol(string rol, string permiso, bool esperado)
    {
        Assert.Equal(esperado, PermisosSistema.TienePermiso(rol, permiso));
    }

    [Fact]
    public void AntiIdor_UsuarioDeAvellaneda_NoPuedeAccederAHabilitacionDeLanus()
    {
        var habService = new HabilitacionesWebService();
        var habLanus = habService.ObtenerPorId("hab-0001")!;

        var usuarioAvellaneda = CrearUsuario(RolesSistema.AdminPartido, partido: "Avellaneda");
        var usuarioLanus = CrearUsuario(RolesSistema.Revisor, partido: "Lanús");
        var superAdmin = CrearUsuario(RolesSistema.SuperAdmin);

        Assert.False(ServicioAutorizacion.PuedeVerHabilitacion(usuarioAvellaneda, habLanus));
        Assert.True(ServicioAutorizacion.PuedeVerHabilitacion(usuarioLanus, habLanus));
        Assert.True(ServicioAutorizacion.PuedeVerHabilitacion(superAdmin, habLanus));

        // Verificar también el PageModel DetalleModel (guardia en servidor)
        var httpContext = new DefaultHttpContext { User = usuarioAvellaneda };
        var model = new DetalleModel(habService, new PadronService())
        {
            PageContext = new PageContext(new ActionContext(httpContext, new RouteData(), new PageActionDescriptor()))
        };

        var resultado = model.OnGet("hab-0001", null);
        Assert.IsType<ForbidResult>(resultado);
    }

    [Fact]
    public void AdminPartido_NoPuedeEscalarASuperAdminNiGestionarOtroPartido()
    {
        var adminLanus = CrearUsuario(RolesSistema.AdminPartido, partido: "Lanús");
        var superAdmin = CrearUsuario(RolesSistema.SuperAdmin);

        Assert.True(ServicioAutorizacion.PuedeGestionarUsuario(adminLanus, RolesSistema.Revisor, "Lanús"));
        Assert.True(ServicioAutorizacion.PuedeGestionarUsuario(adminLanus, RolesSistema.Contribuyente, "Lanus"));
        Assert.False(ServicioAutorizacion.PuedeGestionarUsuario(adminLanus, RolesSistema.SuperAdmin, "Lanús"));
        Assert.False(ServicioAutorizacion.PuedeGestionarUsuario(adminLanus, RolesSistema.Administrador, "Lanús"));
        Assert.False(ServicioAutorizacion.PuedeGestionarUsuario(adminLanus, RolesSistema.Revisor, "Avellaneda"));
        Assert.False(ServicioAutorizacion.PuedeGestionarUsuario(adminLanus, RolesSistema.Revisor, null));

        Assert.True(ServicioAutorizacion.PuedeGestionarUsuario(superAdmin, RolesSistema.SuperAdmin, null));
        Assert.True(ServicioAutorizacion.PuedeGestionarUsuario(superAdmin, RolesSistema.AdminPartido, "Avellaneda"));
    }

    [Fact]
    public void Contribuyente_SoloVeSusPropiasHabilitacionesPorCuit()
    {
        var habService = new HabilitacionesWebService();
        var habPropia = habService.ObtenerPorId("hab-0001")!; // CUIT 30-71234567-8
        var habAjena = habService.ObtenerPorId("hab-0002")!;  // CUIT 20-28456789-3

        var contribuyente = CrearUsuario(RolesSistema.Contribuyente, partido: "Lanús", cuitCuil: "30712345678");

        Assert.True(ServicioAutorizacion.PuedeVerHabilitacion(contribuyente, habPropia));
        Assert.False(ServicioAutorizacion.PuedeVerHabilitacion(contribuyente, habAjena));

        var propias = habService.ListarPorTitularCuit("30-71234567-8");
        Assert.Single(propias);
        Assert.Equal("hab-0001", propias[0].Id);
    }

    [Fact]
    public void JwtTokenService_GeneraYValidaTokenConClaimsDePartidoYCuit()
    {
        var jwt = new JwtTokenService("clave-de-prueba-super-segura-con-mas-de-32-caracteres-2026!");
        var token = jwt.GenerarToken(
            "usr-1",
            "Transportes del Sur",
            "titular@transportesdelsur.com.ar",
            RolesSistema.Contribuyente,
            "Lanús",
            "30-71234567-8");

        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(token, jwt.CrearParametrosValidacion(), out _);

        Assert.Equal(RolesSistema.Contribuyente, principal.FindFirstValue(ClaimTypes.Role));
        Assert.Equal("Lanús", principal.ObtenerPartidoJurisdiccion());
        Assert.Equal("30-71234567-8", principal.ObtenerCuitCuil());
    }

    [Fact]
    public void VerificacionPublica_ExigeCoincidenciaDeTresDatos_HabilitacionResolucionYDni()
    {
        var habService = new HabilitacionesWebService();
        var model = new TransporteEscolar.Web.Pages.VerificarModel(habService);

        // Coincidencia exacta por N° de habilitación (168-0001), expediente (G001234/2026) y CUIT (30-71234567-8)
        model.OnGet(habilitacion: "168-0001", resolucion: "G-001234/2026", dni: "30-71234567-8");
        Assert.True(model.Encontrada);
        Assert.True(model.EsValida);

        // Coincidencia con DNI de 8 dígitos dentro del CUIT de 11 dígitos (hab-0002: 20-28456789-3)
        model.OnGet(habilitacion: "hab-0002", resolucion: "G001235/2026", dni: "28.456.789");
        Assert.True(model.Encontrada);
        Assert.False(model.EsValida); // Estado OBSERVADA

        // Si falla cualquiera de los 3 datos (ej. DNI incorrecto), no muestra nada
        model.OnGet(habilitacion: "168-0001", resolucion: "G-001234/2026", dni: "99.999.999");
        Assert.False(model.Encontrada);
    }
}
