using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Pages.Habilitaciones;
using TransporteEscolar.Web.Persistence;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Tests;

public sealed class ResolucionYConstanciaTests
{
    [Fact]
    public void EmitirResolucion_DesdeDictamenFavorable_FinalizaDirectoAHabilitadaVigente()
    {
        var service = new HabilitacionesWebService();
        // hab-0003 está EN_REVISION
        Assert.True(service.EjecutarAccion("hab-0003", AccionHabilitacion.DictamenFavorable, "OK", "revisor"));
        Assert.True(service.EmitirResolucionConPdf("hab-0003", "RES-500/2026", "res/k1.pdf", "res500.pdf", "abcdef123456", "Aprobada", "admin"));

        var hab = service.ObtenerPorId("hab-0003")!;
        Assert.Equal(EstadoHabilitacion.HABILITADA, hab.Estado);
        Assert.Equal("RES-500/2026", hab.NumeroResolucion);
        Assert.Equal("res500.pdf", hab.ResolucionPdfNombre);
        Assert.False(string.IsNullOrWhiteSpace(hab.NumeroLicencia));
        Assert.NotNull(hab.VencimientoHabilitacion);

        // Corroborar públicamente usando el N° de Resolución recién asignado
        var corroborada = service.CorroborarPublicamente(hab.NumeroLicencia!, "RES-500/2026", hab.CuitCuil);
        Assert.NotNull(corroborada);
        Assert.Equal("hab-0003", corroborada.Id);
    }

    [Fact]
    public void ValidadorPdfResolucion_RechazaArchivosNoPdfYCalculaSha256()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ValidadorPdfResolucion.ValidarYCalcularSha256(Encoding.UTF8.GetBytes("NO ES UN PDF")));

        var pdfValido = Encoding.ASCII.GetBytes("%PDF-1.7\n1 0 obj\n<<>>\nendobj\n%%EOF");
        var sha = ValidadorPdfResolucion.ValidarYCalcularSha256(pdfValido);
        Assert.Equal(64, sha.Length);
    }

    [Fact]
    public void ConstanciaModel_RespetaAntiIdorYPermiteAccesoAlTitularContribuyente()
    {
        var service = new HabilitacionesWebService();
        var qr = new QrVerificacionService();

        var usuarioOtroPartido = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Role, RolesSistema.AdminPartido),
            new Claim(ClaimsSistema.Partido, "Avellaneda")
        ], "TestAuth"));

        var modelBloqueado = new ConstanciaModel(service, qr)
        {
            PageContext = new PageContext(new ActionContext(new DefaultHttpContext { User = usuarioOtroPartido }, new RouteData(), new PageActionDescriptor()))
        };
        Assert.IsType<ForbidResult>(modelBloqueado.OnGet("hab-0001"));

        var titularPropio = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Role, RolesSistema.Contribuyente),
            new Claim(ClaimsSistema.Partido, "Lanús"),
            new Claim(ClaimsSistema.CuitCuil, "30-71234567-8")
        ], "TestAuth"));

        var modelPropio = new ConstanciaModel(service, qr)
        {
            PageContext = new PageContext(new ActionContext(new DefaultHttpContext { User = titularPropio }, new RouteData(), new PageActionDescriptor()))
        };
        Assert.IsType<PageResult>(modelPropio.OnGet("hab-0001", emitida: true));
        Assert.True(modelPropio.RecienEmitida);
        Assert.Contains("<svg", modelPropio.QrSvg);
    }
}
