using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages;

[Authorize(Roles = $"{RolesSistema.SuperAdmin},{RolesSistema.Administrador},{RolesSistema.AdminPartido}")]
public sealed class SaludModel : PageModel
{
    private readonly IUsuariosService _usuariosService;
    private readonly IHabilitacionesWebService _habilitacionesService;
    private readonly IPadronService _padronService;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    public SaludModel(
        IUsuariosService usuariosService,
        IHabilitacionesWebService habilitacionesService,
        IPadronService padronService,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        _usuariosService = usuariosService;
        _habilitacionesService = habilitacionesService;
        _padronService = padronService;
        _configuration = configuration;
        _environment = environment;
    }

    public bool SistemaOperativo { get; private set; }
    public string EstadoGeneralTexto { get; private set; } = "Sistema operativo";
    public string JurisdiccionConsultada { get; private set; } = "Provincia";
    public bool EsVistaGlobal { get; private set; }
    public string HoraLocalBuenosAires { get; private set; } = string.Empty;
    public string Entorno { get; private set; } = string.Empty;
    public string MotorPersistencia { get; private set; } = "Memoria";
    public long LatenciaPersistenciaMs { get; private set; }
    public long LatenciaTotalMs { get; private set; }
    public string VersionRuntime { get; private set; } = ".NET 9";

    public int TotalExpedientes { get; private set; }
    public int TotalUsuarios { get; private set; }
    public int TotalPersonas { get; private set; }
    public int TotalVehiculos { get; private set; }
    public int TotalEstablecimientos { get; private set; }

    public IReadOnlyList<ComponenteSaludItem> Componentes { get; private set; } = [];

    public IActionResult OnGet()
    {
        var ctx = ServicioAutorizacion.ObtenerContexto(User);
        if (!ctx.EsSuperAdmin && !ctx.EsAdminPartido)
        {
            return Forbid();
        }

        if (ctx.EsAdminPartido && string.IsNullOrWhiteSpace(ctx.Partido))
        {
            return Forbid();
        }

        Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        Response.Headers["Pragma"] = "no-cache";

        EsVistaGlobal = ctx.EsSuperAdmin;
        var partidoFiltro = ctx.EsSuperAdmin ? null : ctx.Partido;
        JurisdiccionConsultada = ctx.EsSuperAdmin ? "Provincia" : ctx.Partido!;

        var usaDynamo = !string.IsNullOrWhiteSpace(_configuration["DYNAMODB_TABLE"]);
        MotorPersistencia = usaDynamo ? "DynamoDB" : "Memoria";
        Entorno = _environment.EnvironmentName;

        var horaBa = ObtenerHoraBuenosAires(DateTimeOffset.UtcNow);
        HoraLocalBuenosAires = horaBa.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.GetCultureInfo("es-AR")) + " (ART)";

        var swTotal = Stopwatch.StartNew();
        var persistenciaOk = true;

        var swPersistencia = Stopwatch.StartNew();
        try
        {
            TotalExpedientes = _habilitacionesService.Listar(partido: partidoFiltro).Count;
            TotalUsuarios = _usuariosService.Listar(partidoFiltro: partidoFiltro).Count;
            TotalPersonas = _padronService.ListarPersonas(partido: partidoFiltro).Count;
            TotalVehiculos = _padronService.ListarVehiculos(partido: partidoFiltro).Count;
            TotalEstablecimientos = _padronService.ListarColegios(partido: partidoFiltro).Count;
        }
        catch
        {
            persistenciaOk = false;
        }
        finally
        {
            swPersistencia.Stop();
            swTotal.Stop();
        }

        LatenciaPersistenciaMs = swPersistencia.ElapsedMilliseconds;
        LatenciaTotalMs = swTotal.ElapsedMilliseconds;
        SistemaOperativo = persistenciaOk;
        EstadoGeneralTexto = persistenciaOk ? "Sistema operativo" : "Atención requerida";

        Componentes =
        [
            new ComponenteSaludItem(
                Nombre: "Aplicación",
                Detalle: "ASP.NET Core Razor Pages · .NET 9",
                Estado: "Operativo",
                Saludable: true,
                Metrica: $"{LatenciaTotalMs} ms"),
            new ComponenteSaludItem(
                Nombre: "Persistencia",
                Detalle: usaDynamo ? "Amazon DynamoDB (conectado)" : "Almacenamiento en Memoria (local)",
                Estado: persistenciaOk ? "Operativo" : "Degradado",
                Saludable: persistenciaOk,
                Metrica: $"{LatenciaPersistenciaMs} ms"),
            new ComponenteSaludItem(
                Nombre: "Autenticación y Sesiones",
                Detalle: "Cookie HttpOnly + JWT HS256",
                Estado: "Operativo",
                Saludable: true,
                Metrica: "Activo"),
            new ComponenteSaludItem(
                Nombre: "Seguridad HTTP",
                Detalle: "CSP nonce + Anti-IDOR + Anti-caché",
                Estado: "Operativo",
                Saludable: true,
                Metrica: "Estricto")
        ];

        return Page();
    }

    private static DateTimeOffset ObtenerHoraBuenosAires(DateTimeOffset utcNow)
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
            return TimeZoneInfo.ConvertTime(utcNow, tz);
        }
        catch (TimeZoneNotFoundException)
        {
            return utcNow.ToOffset(TimeSpan.FromHours(-3));
        }
        catch (InvalidTimeZoneException)
        {
            return utcNow.ToOffset(TimeSpan.FromHours(-3));
        }
    }

    public sealed record ComponenteSaludItem(
        string Nombre,
        string Detalle,
        string Estado,
        bool Saludable,
        string Metrica);
}
