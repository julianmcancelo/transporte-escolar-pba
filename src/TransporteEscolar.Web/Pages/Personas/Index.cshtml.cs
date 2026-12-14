using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Personas;

[Authorize]
public sealed class IndexModel : PageModel
{
    private readonly IPadronService _padron;

    public IndexModel(IPadronService padron)
    {
        _padron = padron;
    }

    [BindProperty(SupportsGet = true)]
    public string? Busqueda { get; set; }

    [BindProperty(SupportsGet = true)]
    public RolPadron? RolFiltro { get; set; }

    public IReadOnlyList<PersonaPadronDto> Personas { get; private set; } = [];

    [BindProperty]
    public AltaPersonaInput Alta { get; set; } = new();

    [TempData]
    public string? MensajeExito { get; set; }

    [TempData]
    public string? MensajeError { get; set; }

    public IActionResult OnGet()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronVer)) return Forbid();
        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        if (!string.IsNullOrWhiteSpace(partidoEfectivo))
        {
            Alta.Partido = partidoEfectivo;
        }
        Personas = _padron.ListarPersonas(RolFiltro, Busqueda, partidoEfectivo);
        return Page();
    }

    public IActionResult OnPostCrear()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronEditar)) return Forbid();
        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        if (!string.IsNullOrWhiteSpace(partidoEfectivo))
        {
            Alta.Partido = partidoEfectivo;
            ModelState.Remove("Alta.Partido");
        }

        if (!ModelState.IsValid)
        {
            Personas = _padron.ListarPersonas(RolFiltro, Busqueda, partidoEfectivo);
            return Page();
        }

        try
        {
            var creada = _padron.CrearPersona(new CrearPersonaPadronInput(
                Alta.PrimerNombre,
                Alta.SegundoNombre,
                Alta.Apellido,
                Alta.Dni,
                Alta.CuitCuil,
                Alta.TipoTitular,
                Alta.Rol,
                Alta.FechaNacimiento,
                Alta.DomicilioLegal,
                Alta.Localidad,
                string.IsNullOrWhiteSpace(partidoEfectivo) ? Alta.Partido : partidoEfectivo,
                Alta.CorreoElectronico,
                Alta.Telefono,
                Alta.LicenciaCategoria,
                Alta.VencimientoLicencia,
                Alta.LibretaSanitariaVigente,
                Alta.AntecedentesPenalesOk));

            MensajeExito = $"Persona '{creada.NombreCompleto}' registrada en el padrón.";
            return RedirectToPage();
        }
        catch (Exception ex)
        {
            MensajeError = ex.Message;
            Personas = _padron.ListarPersonas(RolFiltro, Busqueda, partidoEfectivo);
            return Page();
        }
    }

    public IActionResult OnPostCrearRapido(
        string? nombreCompleto,
        string? dni,
        string? prefijoCuit,
        string? correoElectronico,
        string? telefono,
        string? domicilioLegal,
        string? licenciaCategoria)
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronEditar)) return Forbid();
        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        var partido = string.IsNullOrWhiteSpace(partidoEfectivo) ? "Lanús" : partidoEfectivo;

        var nombreLimpio = (nombreCompleto ?? string.Empty).Trim();
        var dniDigitos = new string((dni ?? string.Empty).Where(char.IsDigit).ToArray());
        if (string.IsNullOrWhiteSpace(nombreLimpio) || dniDigitos.Length < 7)
        {
            MensajeError = "Para el alta rápida ingresá al menos Nombre/Apellido y un DNI válido.";
            return RedirectToPage();
        }

        var (primerNombre, segundoNombre, apellido) = SepararNombre(nombreLimpio);
        var pref = string.IsNullOrWhiteSpace(prefijoCuit) ? "20" : prefijoCuit.Trim();
        var cuit = CalcularCuitModulo11(dniDigitos, pref);
        var tipo = pref == "30" ? TipoTitular.PersonaJuridica : TipoTitular.PersonaFisica;
        var correo = string.IsNullOrWhiteSpace(correoElectronico)
            ? $"pendiente.{dniDigitos}@sin-correo.local"
            : correoElectronico.Trim();
        var domicilio = string.IsNullOrWhiteSpace(domicilioLegal) ? "A completar" : domicilioLegal.Trim();

        try
        {
            var creada = _padron.CrearPersona(new CrearPersonaPadronInput(
                primerNombre,
                segundoNombre,
                apellido,
                dniDigitos,
                cuit,
                tipo,
                RolPadron.Titular,
                null,
                domicilio,
                partido,
                partido,
                correo,
                string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim(),
                string.IsNullOrWhiteSpace(licenciaCategoria) ? null : licenciaCategoria.Trim().ToUpperInvariant(),
                null,
                true,
                true));

            MensajeExito = $"Alta rápida OK: '{creada.NombreCompleto}' (CUIT {cuit}).";
        }
        catch (Exception ex)
        {
            MensajeError = ex.Message;
        }

        return RedirectToPage();
    }

    public IActionResult OnGetDescargarPlantillaCsv()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronVer)) return Forbid();

        var contenido = string.Join("\r\n",
        [
            "Nombre Apellido;DNI;Correo;Teléfono;Domicilio;Licencia",
            "Marcelo Andrés Pérez;35230531;marcelo.perez@correo.com;1142292500;Av. Hipólito Yrigoyen 3863;D2",
            "Laura Beatriz Gómez;30123456;laura.gomez@correo.com;1155551234;9 de Julio 1200;"
        ]);
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(contenido)).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "plantilla-padron-personas.csv");
    }

    public IActionResult OnPostImportarMasivo(string? textoMasivo, IFormFile? archivoCsv)
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.PadronEditar)) return Forbid();
        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        var partido = string.IsNullOrWhiteSpace(partidoEfectivo) ? "Lanús" : partidoEfectivo;

        if (archivoCsv is { Length: > 0 })
        {
            if (archivoCsv.Length > 2 * 1024 * 1024)
            {
                MensajeError = "El archivo CSV supera el máximo permitido (2 MB).";
                return RedirectToPage();
            }
            using var reader = new StreamReader(archivoCsv.OpenReadStream(), System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var contenidoArchivo = reader.ReadToEnd();
            textoMasivo = string.IsNullOrWhiteSpace(textoMasivo)
                ? contenidoArchivo
                : textoMasivo + "\n" + contenidoArchivo;
        }

        if (string.IsNullOrWhiteSpace(textoMasivo))
        {
            MensajeError = "Subí un archivo CSV o pegá al menos una fila con datos (Nombre; DNI; Correo; Teléfono; Domicilio; Licencia).";
            return RedirectToPage();
        }

        var lineas = textoMasivo
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var importadas = 0;
        var omitidas = 0;
        foreach (var linea in lineas)
        {
            var sep = linea.Contains('\t') ? '\t' : (linea.Contains(';') ? ';' : ',');
            var cols = linea.Split(sep).Select(c => c.Trim()).ToArray();
            if (cols.Length < 2) { omitidas++; continue; }

            var nombreRaw = cols[0];
            var dniDigitos = new string(cols[1].Where(char.IsDigit).ToArray());
            if (string.IsNullOrWhiteSpace(nombreRaw) || dniDigitos.Length < 7) { omitidas++; continue; }

            var (primerNombre, segundoNombre, apellido) = SepararNombre(nombreRaw);
            var cuit = CalcularCuitModulo11(dniDigitos, "20");
            var correo = cols.Length > 2 && !string.IsNullOrWhiteSpace(cols[2])
                ? cols[2]
                : $"pendiente.{dniDigitos}@sin-correo.local";
            var telefono = cols.Length > 3 && !string.IsNullOrWhiteSpace(cols[3]) ? cols[3] : null;
            var domicilio = cols.Length > 4 && !string.IsNullOrWhiteSpace(cols[4]) ? cols[4] : "A completar";
            var licencia = cols.Length > 5 && !string.IsNullOrWhiteSpace(cols[5]) ? cols[5].ToUpperInvariant() : null;

            try
            {
                _padron.CrearPersona(new CrearPersonaPadronInput(
                    primerNombre,
                    segundoNombre,
                    apellido,
                    dniDigitos,
                    cuit,
                    TipoTitular.PersonaFisica,
                    RolPadron.Titular,
                    null,
                    domicilio,
                    partido,
                    partido,
                    correo,
                    telefono,
                    licencia,
                    null,
                    true,
                    true));
                importadas++;
            }
            catch
            {
                omitidas++;
            }
        }

        if (importadas > 0)
            MensajeExito = $"Se importaron {importadas} persona(s) al padrón." + (omitidas > 0 ? $" ({omitidas} fila(s) omitidas)." : "");
        else
            MensajeError = "No se pudo importar ninguna fila. Verificá el formato: Nombre Apellido; DNI; Correo; Teléfono; Domicilio; Licencia.";

        return RedirectToPage();
    }

    private static (string PrimerNombre, string? SegundoNombre, string Apellido) SepararNombre(string texto)
    {
        if (texto.Contains(','))
        {
            var partes = texto.Split(',', 2, StringSplitOptions.TrimEntries);
            var apellido = partes[0];
            var nombres = partes[1].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var p1 = nombres.Length > 0 ? nombres[0] : apellido;
            var p2 = nombres.Length > 1 ? string.Join(' ', nombres.Skip(1)) : null;
            return (p1, p2, apellido);
        }

        var palabras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (palabras.Length == 1) return (palabras[0], null, palabras[0]);
        if (palabras.Length == 2) return (palabras[0], null, palabras[1]);
        return (palabras[0], string.Join(' ', palabras.Skip(1).Take(palabras.Length - 2)), palabras[^1]);
    }

    private static string CalcularCuitModulo11(string dniDigitos, string prefijo)
    {
        var dni8 = dniDigitos.Length > 8 ? dniDigitos[^8..] : dniDigitos.PadLeft(8, '0');
        var pref = string.IsNullOrWhiteSpace(prefijo) ? "20" : prefijo;
        var base10 = pref + dni8;
        int[] pesos = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
        var suma = 0;
        for (var i = 0; i < 10; i++) suma += (base10[i] - '0') * pesos[i];
        var resto = suma % 11;
        int dv;
        if (resto == 0) dv = 0;
        else if (resto == 1)
        {
            if (pref == "20") { pref = "23"; dv = 9; }
            else if (pref == "27") { pref = "23"; dv = 4; }
            else if (pref == "30") { pref = "33"; dv = 9; }
            else dv = 9;
        }
        else dv = 11 - resto;
        return $"{pref}-{dni8}-{dv}";
    }

    public sealed class AltaPersonaInput
    {
        [Required(ErrorMessage = "Ingresá el primer nombre.")]
        public string PrimerNombre { get; set; } = string.Empty;
        public string? SegundoNombre { get; set; }

        [Required(ErrorMessage = "Ingresá el apellido o razón social.")]
        public string Apellido { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá el DNI.")]
        public string Dni { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá el CUIT/CUIL.")]
        public string CuitCuil { get; set; } = string.Empty;

        public TipoTitular TipoTitular { get; set; } = TipoTitular.PersonaFisica;
        public RolPadron Rol { get; set; } = RolPadron.Titular;
        public DateOnly? FechaNacimiento { get; set; }

        [Required(ErrorMessage = "Ingresá el domicilio legal.")]
        public string DomicilioLegal { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresá la localidad.")]
        public string Localidad { get; set; } = "Lanús";

        [Required(ErrorMessage = "Ingresá el partido.")]
        public string Partido { get; set; } = "Lanús";

        [Required(ErrorMessage = "Ingresá el correo electrónico."), EmailAddress]
        public string CorreoElectronico { get; set; } = string.Empty;

        public string? Telefono { get; set; }
        public string? LicenciaCategoria { get; set; }
        public DateOnly? VencimientoLicencia { get; set; }
        public bool LibretaSanitariaVigente { get; set; } = true;
        public bool AntecedentesPenalesOk { get; set; } = true;
    }
}
