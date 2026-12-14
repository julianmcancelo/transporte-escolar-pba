using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Security;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Pages.Habilitaciones;

public sealed partial class CrearModel(IHabilitacionesWebService servicio, IPadronService padron) : PageModel
{
    public static IReadOnlyList<string> PartidosPba { get; } =
    [
        "Adolfo Alsina", "Adolfo Gonzales Chaves", "Alberti", "Almirante Brown", "Arrecifes", "Avellaneda", "Ayacucho",
        "Azul", "Bahía Blanca", "Balcarce", "Baradero", "Benito Juárez", "Berazategui", "Berisso", "Bolívar",
        "Bragado", "Brandsen", "Campana", "Cañuelas", "Capitán Sarmiento", "Carlos Casares", "Carlos Tejedor",
        "Carmen de Areco", "Castelli", "Chacabuco", "Chascomús", "Chivilcoy", "Colón", "Coronel Dorrego",
        "Coronel Pringles", "Coronel Rosales", "Coronel Suárez", "Daireaux", "Dolores", "Ensenada", "Escobar",
        "Esteban Echeverría", "Exaltación de la Cruz", "Ezeiza", "Florencio Varela", "Florentino Ameghino",
        "General Alvarado", "General Alvear", "General Arenales", "General Belgrano", "General Guido",
        "General Juan Madariaga", "General La Madrid", "General Las Heras", "General Lavalle", "General Paz",
        "General Pinto", "General Pueyrredón", "General Rodríguez", "General San Martín", "General Viamonte",
        "General Villegas", "Guaminí", "Hipólito Yrigoyen", "Hurlingham", "Ituzaingó", "José C. Paz", "Junín",
        "La Costa", "La Matanza", "La Plata", "Lanús", "Laprida", "Las Flores", "Leandro N. Alem", "Lezama",
        "Lincoln", "Lobería", "Lobos", "Lomas de Zamora", "Luján", "Magdalena", "Maipú", "Malvinas Argentinas",
        "Mar Chiquita", "Marcos Paz", "Mercedes", "Merlo", "Monte", "Monte Hermoso", "Moreno", "Morón", "Navarro",
        "Necochea", "Nueve de Julio", "Olavarría", "Patagones", "Pehuajó", "Pellegrini", "Pergamino", "Pila",
        "Pilar", "Pinamar", "Presidente Perón", "Puan", "Punta Indio", "Quilmes", "Ramallo", "Rauch", "Rivadavia",
        "Rojas", "Roque Pérez", "Saavedra", "Saladillo", "Salliqueló", "Salto", "San Andrés de Giles",
        "San Antonio de Areco", "San Cayetano", "San Fernando", "San Isidro", "San Miguel", "San Nicolás",
        "San Pedro", "San Vicente", "Suipacha", "Tandil", "Tapalqué", "Tigre", "Tordillo", "Tornquist",
        "Trenque Lauquen", "Tres Arroyos", "Tres de Febrero", "Tres Lomas", "Veinticinco de Mayo", "Vicente López",
        "Villa Gesell", "Villarino", "Zárate"
    ];

    public IReadOnlyList<VehiculoPadronDto> VehiculosDisponibles { get; private set; } = [];
    public IReadOnlyList<PersonaPadronDto> PersonasDisponibles { get; private set; } = [];
    public IReadOnlyList<ColegioPadronDto> ColegiosDisponibles { get; private set; } = [];
    public ColegiosBusquedaResultadoDto BusquedaColegiosResultado { get; private set; } = new([], 0, "Sin establecimientos cargados.");
    public int PasoInicialConError { get; private set; }

    public IReadOnlyList<GrupoDocumentalDef> GruposDocumentales => DetalleExpedienteUi.GruposDocumentales;

    [BindProperty]
    public string? VehiculoSeleccionadoId { get; set; }

    [BindProperty]
    public TipoTramite TipoTramite { get; set; } = TipoTramite.Nueva;

    [BindProperty, Required(ErrorMessage = "Cargá el número de expediente.")]
    public string NumeroExpediente { get; set; } = string.Empty;

    [BindProperty]
    public string? NumeroLicencia { get; set; }

    [BindProperty]
    public TipoTitular TipoTitular { get; set; } = TipoTitular.PersonaFisica;

    [BindProperty, Required(ErrorMessage = "Falta el nombre o razón social.")]
    public string TitularNombre { get; set; } = string.Empty;

    [BindProperty, Required(ErrorMessage = "Ingresá el DNI, CUIT o CUIL.")]
    public string CuitCuil { get; set; } = string.Empty;

    [BindProperty, Required(ErrorMessage = "Falta el domicilio legal.")]
    public string DomicilioLegal { get; set; } = string.Empty;

    [BindProperty]
    public string? LocalidadTitular { get; set; }

    [BindProperty]
    public string? TelefonoTitular { get; set; }

    [BindProperty, Required(ErrorMessage = "Falta el correo electrónico."), EmailAddress(ErrorMessage = "Ese correo no parece válido.")]
    public string CorreoElectronico { get; set; } = string.Empty;

    [BindProperty]
    public AlcanceServicio Alcance { get; set; } = AlcanceServicio.Comunal;

    [BindProperty, Required(ErrorMessage = "Elegí el partido.")]
    public string Partido { get; set; } = "Lanús";

    [BindProperty]
    public string? Convenio { get; set; }

    [BindProperty]
    public DateOnly FechaInicioCiclo { get; set; } = new(DateTime.Today.Year, 3, 1);

    [BindProperty]
    public DateOnly FechaFinCiclo { get; set; } = new(DateTime.Today.Year, 12, 18);

    [BindProperty, Required(ErrorMessage = "Cargá el dominio de la unidad.")]
    public string DominioVehiculo { get; set; } = string.Empty;

    [BindProperty]
    public string? MarcaModeloVehiculo { get; set; } = string.Empty;

    [BindProperty]
    public int AnioFabricacion { get; set; } = DateTime.Today.Year - 2;

    [BindProperty]
    public int? AnioInscripcionInicial { get; set; }

    [BindProperty]
    public int CapacidadAsientos { get; set; } = 15;

    [BindProperty]
    public bool PresentarInmediatamente { get; set; } = true;

    [BindProperty]
    public List<TipoDocumento> DocumentosSeleccionados { get; set; } = Enum.GetValues<TipoDocumento>().ToList();

    [BindProperty]
    public List<string> ConductoresSeleccionados { get; set; } = [];

    [BindProperty]
    public List<string> CeladoresSeleccionados { get; set; } = [];

    [BindProperty]
    public List<string> ColegiosSeleccionados { get; set; } = [];

    public IReadOnlyList<(TipoDocumento Tipo, string Inciso, string Descripcion)> ChecklistDefinicion { get; } =
    [
        (TipoDocumento.DniOEstatutos, "a)", "DNI o estatutos sociales inscriptos"),
        (TipoDocumento.DomicilioYCorreo, "b)", "Domicilio real, especial y correo electrónico"),
        (TipoDocumento.LibreDeudaAlimentaria, "c)", "Libre deuda alimentaria (Ley 13.074)"),
        (TipoDocumento.TituloYDdjjRadicacion, "d)", "Título de propiedad y DDJJ de radicación en PBA"),
        (TipoDocumento.PolizaYConstanciaPago, "e)", "Póliza de seguro y constancia de pago vigente"),
        (TipoDocumento.NominaConductores, "f)", "Nómina de conductores (DNI, antecedentes y licencia D2)"),
        (TipoDocumento.Tasas, "g)", "Comprobante de pago de tasas administrativas"),
        (TipoDocumento.VtvTransportePasajeros, "h)", "VTV con anexo para transporte de pasajeros"),
        (TipoDocumento.CertificadoDesinfeccion, "i)", "Certificado de desinfección vigente"),
        (TipoDocumento.NominaCeladores, "j)", "Nómina de celadores (DNI y domicilio)"),
        (TipoDocumento.FormularioSolicitud, "k)", "Formulario oficial de solicitud"),
        (TipoDocumento.ConstanciaAfip, "l)", "Constancia de inscripción AFIP"),
        (TipoDocumento.CumplimientoImpositivo, "m)", "Constancia de cumplimiento impositivo")
    ];

    public IActionResult OnGet(string? renovarDe = null)
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.ExpedientesCrear))
        {
            return Forbid();
        }

        var partidoFijo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        DocumentosSeleccionados = Enum.GetValues<TipoDocumento>().ToList();
        PresentarInmediatamente = true;
        Partido = string.IsNullOrWhiteSpace(partidoFijo) ? "Lanús" : partidoFijo;
        MarcaModeloVehiculo = string.Empty;
        AnioFabricacion = DateTime.Today.Year - 2;
        CapacidadAsientos = 15;

        if (!string.IsNullOrWhiteSpace(renovarDe))
        {
            var origen = servicio.ObtenerPorId(renovarDe);
            if (origen is not null && ServicioAutorizacion.PuedeVerHabilitacion(User, origen))
            {
                TipoTramite = TipoTramite.Renovacion;
                NumeroLicencia = origen.NumeroLicencia;
                TipoTitular = origen.TipoTitular;
                TitularNombre = origen.TitularNombre;
                CuitCuil = origen.CuitCuil;
                DomicilioLegal = origen.DomicilioLegal;
                CorreoElectronico = origen.CorreoElectronico;
                Alcance = origen.Alcance;
                Partido = string.IsNullOrWhiteSpace(partidoFijo) ? (origen.Partido ?? "Lanús") : partidoFijo;
                Convenio = origen.Convenio;

                var vehiculo = origen.Unidades.FirstOrDefault();
                if (vehiculo is not null)
                {
                    DominioVehiculo = vehiculo.Dominio;
                    MarcaModeloVehiculo = vehiculo.MarcaModelo;
                    AnioFabricacion = vehiculo.AnioFabricacion;
                    CapacidadAsientos = vehiculo.CapacidadAsientos;
                }

                ConductoresSeleccionados = (origen.ConductoresAsignados ?? []).ToList();
                CeladoresSeleccionados = (origen.CeladoresAsignados ?? []).ToList();
                ColegiosSeleccionados = (origen.ColegiosAsignados ?? []).ToList();
            }
        }

        CargarCatalogos(null, "Todos");
        return Page();
    }

    public IActionResult OnGetBuscarPersona(string? dniCuit, string? cuitCuil)
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.ExpedientesCrear))
        {
            return Forbid();
        }

        var consulta = (dniCuit ?? cuitCuil ?? string.Empty).Trim();
        var digitos = NormalizarDigitos(consulta);
        if (digitos.Length < 7)
        {
            return Content(string.Empty, "text/html");
        }

        var partidoFijo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        var resPadron = padron.BuscarPersonaPorDniCuit(consulta, partidoFijo);
        var vehiculosTodos = padron.ListarVehiculos(partido: partidoFijo);
        var vehiculosTitular = new List<VehiculoResumenTitularDto>();
        var dominiosVistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (resPadron is not null)
        {
            var per = resPadron.Persona;
            foreach (var v in vehiculosTodos)
            {
                if (v.TitularId == per.Id ||
                    (!string.IsNullOrWhiteSpace(v.TitularNombre) &&
                     v.TitularNombre.Equals(per.NombreCompleto, StringComparison.OrdinalIgnoreCase)))
                {
                    if (dominiosVistos.Add(CompactarAlfanumerico(v.Dominio)))
                    {
                        vehiculosTitular.Add(new VehiculoResumenTitularDto(
                            v.Id,
                            CompactarAlfanumerico(v.Dominio),
                            v.MarcaModelo,
                            v.AnioInscripcion,
                            v.CapacidadAsientos));
                    }
                }
            }

            var tramiteRelacionado = BuscarExpedienteExistentePorDocumento(digitos, dominiosVistos, vehiculosTitular);
            var vm = new PersonaEncontradaViewModel(
                true,
                per.CuitCuil,
                per.NombreCompleto,
                per.TipoTitular,
                per.DomicilioLegal,
                per.CorreoElectronico,
                resPadron.UnidadesHabilitadasActuales,
                resPadron.CupoMaximo,
                resPadron.PuedeAgregarUnidad,
                ObtenerIniciales(per.NombreCompleto),
                per.Partido,
                tramiteRelacionado?.NumeroExpediente,
                vehiculosTitular);

            return Partial("_PersonaEncontrada", vm);
        }

        var expEncontrado = BuscarExpedienteExistentePorDocumento(digitos, dominiosVistos, vehiculosTitular);
        if (expEncontrado is not null)
        {
            var cupoMax = expEncontrado.TipoTitular == TipoTitular.PersonaFisica ? ReglasVehiculo.CupoPersonaFisica : (int?)null;
            var actualUnid = expEncontrado.Unidades.Count;
            var tieneCupo = cupoMax is null || actualUnid < cupoMax.Value;

            var vm = new PersonaEncontradaViewModel(
                true,
                expEncontrado.CuitCuil,
                expEncontrado.TitularNombre,
                expEncontrado.TipoTitular,
                expEncontrado.DomicilioLegal,
                expEncontrado.CorreoElectronico,
                actualUnid,
                cupoMax,
                tieneCupo,
                ObtenerIniciales(expEncontrado.TitularNombre),
                expEncontrado.Partido,
                expEncontrado.NumeroExpediente,
                vehiculosTitular);

            return Partial("_PersonaEncontrada", vm);
        }

        return Partial("_PersonaEncontrada", new PersonaEncontradaViewModel(
            false,
            FormatearDocumento(digitos) ?? consulta,
            string.Empty,
            TipoTitular.PersonaFisica,
            null,
            null,
            0,
            ReglasVehiculo.CupoPersonaFisica,
            true));
    }

    public IActionResult OnGetBuscarColegios(string? q = null, string? nivel = null, List<string>? colegiosSeleccionados = null)
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.ExpedientesCrear))
        {
            return Forbid();
        }

        ColegiosSeleccionados = (colegiosSeleccionados ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        CargarCatalogos(q, nivel);
        return Partial("_CrearColegiosResultados", this);
    }

    public IActionResult OnPost()
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.ExpedientesCrear))
        {
            return Forbid();
        }

        var partidoFijo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        if (!string.IsNullOrWhiteSpace(partidoFijo))
        {
            Partido = partidoFijo;
            ModelState.Remove(nameof(Partido));
        }

        var vehiculosPadron = padron.ListarVehiculos(partido: partidoFijo);
        if (!string.IsNullOrWhiteSpace(VehiculoSeleccionadoId))
        {
            var vehiculo = vehiculosPadron.FirstOrDefault(v => v.Id == VehiculoSeleccionadoId);
            if (vehiculo is not null)
            {
                DominioVehiculo = vehiculo.Dominio;
                MarcaModeloVehiculo = vehiculo.MarcaModelo;
                AnioFabricacion = vehiculo.AnioInscripcion;
                CapacidadAsientos = vehiculo.CapacidadAsientos;
                ModelState.Remove(nameof(DominioVehiculo));
            }
        }

        var expBruto = (NumeroExpediente ?? string.Empty).Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(expBruto))
        {
            var expNorm = NormalizarExpediente(expBruto);
            if (expNorm is null)
            {
                ModelState.AddModelError(nameof(NumeroExpediente),
                    "Formato: inicial del apellido + 6 dígitos + año (G-001234/2026).");
            }
            else
            {
                NumeroExpediente = expNorm;
            }
        }

        if (!string.IsNullOrWhiteSpace(NumeroLicencia))
        {
            var licNorm = NormalizarLicencia(NumeroLicencia);
            if (licNorm is null)
            {
                ModelState.AddModelError(nameof(NumeroLicencia),
                    "Formato: 3 dígitos del partido + 4 correlativos (025-0001).");
            }
            else
            {
                NumeroLicencia = licNorm;
            }
        }

        var docDigitos = NormalizarDigitos(CuitCuil);
        if (!string.IsNullOrEmpty(docDigitos))
        {
            var docFmt = FormatearDocumento(docDigitos);
            if (docFmt is null)
            {
                ModelState.AddModelError(nameof(CuitCuil),
                    "Un DNI tiene 7 u 8 dígitos; un CUIT/CUIL, 11.");
            }
            else
            {
                CuitCuil = docFmt;
            }
        }

        DominioVehiculo = CompactarAlfanumerico(DominioVehiculo);
        if (!string.IsNullOrEmpty(DominioVehiculo) && !EsDominioValido(DominioVehiculo))
        {
            ModelState.AddModelError(nameof(DominioVehiculo),
                "El dominio debe ser AA123BB o ABC123.");
        }

        if (CapacidadAsientos is < 1 or > 60)
        {
            ModelState.AddModelError(nameof(CapacidadAsientos),
                "La capacidad debe estar entre 1 y 60 asientos.");
        }

        if (!ModelState.IsValid)
        {
            PasoInicialConError = CalcularPasoConError();
            CargarCatalogos(null, "Todos");
            return Page();
        }

        var anioVehiculo = AnioInscripcionInicial is >= 1950 and <= 2100
            ? AnioInscripcionInicial.Value
            : (AnioFabricacion is >= 1950 and <= 2100 ? AnioFabricacion : DateTime.Today.Year - 2);
        var domicilioCompleto = string.IsNullOrWhiteSpace(LocalidadTitular)
            || DomicilioLegal.Contains(LocalidadTitular.Trim(), StringComparison.OrdinalIgnoreCase)
            ? DomicilioLegal.Trim()
            : $"{DomicilioLegal.Trim()}, {LocalidadTitular.Trim()}";
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var usuario = User?.Identity?.Name ?? "operador@transporte.gba.gob.ar";

        var creada = servicio.Crear(new CrearHabilitacionInput(
            NumeroExpediente ?? string.Empty,
            TipoTramite,
            TitularNombre,
            CuitCuil,
            domicilioCompleto,
            CorreoElectronico,
            TipoTitular,
            Alcance,
            Partido,
            Convenio,
            FechaInicioCiclo,
            FechaFinCiclo,
            DominioVehiculo,
            string.IsNullOrWhiteSpace(MarcaModeloVehiculo) ? "A definir en legajo" : MarcaModeloVehiculo.Trim(),
            anioVehiculo,
            CapacidadAsientos,
            hoy.AddMonths(6),
            hoy.AddMonths(6),
            DocumentosSeleccionados,
            PresentarInmediatamente,
            NumeroLicencia
        ), usuario);

        if (ConductoresSeleccionados.Count > 0 || CeladoresSeleccionados.Count > 0 || ColegiosSeleccionados.Count > 0)
        {
            servicio.ActualizarVinculos(
                creada.Id,
                ConductoresSeleccionados,
                CeladoresSeleccionados,
                ColegiosSeleccionados,
                usuario);
        }

        if (TempData is not null)
        {
            if (ConductoresSeleccionados.Count > 0)
                TempData["Conductor_" + creada.Id] = string.Join(" | ", ConductoresSeleccionados);
            if (CeladoresSeleccionados.Count > 0)
                TempData["Celador_" + creada.Id] = string.Join(" | ", CeladoresSeleccionados);
            if (ColegiosSeleccionados.Count > 0)
                TempData["Colegio_" + creada.Id] = string.Join(" | ", ColegiosSeleccionados);
            TempData.Keep();
        }

        RegistrarTitularEnPadronSiFalta(docDigitos);

        return RedirectToPage("/Habilitaciones/Confirmacion", new { id = creada.Id });
    }

    public IActionResult OnPostCrearPersonaModal(
        string primerNombre, string? segundoNombre, string apellido,
        string dni, string cuitCuil, TipoTitular tipoTitular,
        string domicilioLegal, string localidad, string partido,
        string correoElectronico, string? telefono)
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.ExpedientesCrear))
        {
            return Forbid();
        }

        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User) ?? partido;
        try
        {
            var p = padron.CrearPersona(new CrearPersonaPadronInput(
                primerNombre, segundoNombre, apellido, dni, cuitCuil,
                tipoTitular, RolPadron.Titular, null,
                domicilioLegal, localidad, partidoEfectivo, correoElectronico, telefono));

            return Partial("_PersonaEncontrada", new PersonaEncontradaViewModel(
                true,
                p.CuitCuil,
                p.NombreCompleto,
                p.TipoTitular,
                p.DomicilioLegal,
                p.CorreoElectronico,
                0,
                p.TipoTitular == TipoTitular.PersonaFisica ? ReglasVehiculo.CupoPersonaFisica : null,
                true,
                ObtenerIniciales(p.NombreCompleto),
                p.Partido,
                null,
                []));
        }
        catch (Exception ex)
        {
            return Content(
                $"<div role=\"alert\" class=\"asist-modal-error\">{System.Net.WebUtility.HtmlEncode(ex.Message)}</div>",
                "text/html");
        }
    }

    public IActionResult OnPostCrearVehiculoModal(
        string dominio, string marca, string modelo, int anioInscripcion,
        string? numeroChasis, string? numeroMotor, int capacidadAsientos,
        DateOnly vencimientoVtv, string? companiaSeguro, string? numeroPoliza,
        DateOnly vencimientoPoliza, DateOnly vencimientoDesinfeccion)
    {
        if (!ServicioAutorizacion.TienePermiso(User, PermisosSistema.ExpedientesCrear))
        {
            return Forbid();
        }

        var partidoEfectivo = ServicioAutorizacion.ObtenerPartidoEfectivo(User) ?? "Lanús";
        try
        {
            var v = padron.CrearVehiculo(new CrearVehiculoPadronInput(
                dominio, marca, modelo, anioInscripcion, numeroChasis, numeroMotor,
                capacidadAsientos, vencimientoVtv, companiaSeguro, numeroPoliza,
                vencimientoPoliza, vencimientoDesinfeccion, Partido: partidoEfectivo));

            static string Enc(string? s) => System.Net.WebUtility.HtmlEncode(s) ?? string.Empty;
            return Content(
                $"<option value=\"{Enc(v.Id)}\" data-dominio=\"{Enc(v.Dominio)}\" data-marca=\"{Enc(v.MarcaModelo)}\" data-anio=\"{v.AnioInscripcion}\" data-asientos=\"{v.CapacidadAsientos}\" selected>{Enc(v.Dominio)} — {Enc(v.MarcaModelo)} ({v.AnioInscripcion}, {v.CapacidadAsientos} asientos)</option>",
                "text/html");
        }
        catch (Exception ex)
        {
            if (Response is not null) Response.StatusCode = 422;
            return Content(ex.Message, "text/plain");
        }
    }

    public static string? NormalizarExpediente(string? valor)
    {
        var compacto = CompactarAlfanumerico(valor);
        var match = RegexExpedienteCompacto().Match(compacto);
        if (!match.Success) return null;

        var letra = match.Groups[1].Value;
        var num = match.Groups[2].Value.PadLeft(6, '0');
        var anio = match.Groups[3].Value;
        return $"{letra}-{num}/{anio}";
    }

    public static string? NormalizarLicencia(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var limpio = valor.Trim();
        if (!RegexLicencia().IsMatch(limpio)) return null;
        var digitos = NormalizarDigitos(limpio);
        return digitos.Length == 7 ? $"{digitos[..3]}-{digitos[3..]}" : null;
    }

    public static bool EsDominioValido(string? valor)
    {
        var compacto = CompactarAlfanumerico(valor);
        return RegexDominioMercosur().IsMatch(compacto) || RegexDominioViejo().IsMatch(compacto);
    }

    public static string? FormatearDocumento(string? textoODigitos)
    {
        var d = NormalizarDigitos(textoODigitos);
        if (d.Length == 11)
        {
            return $"{d[..2]}-{d.Substring(2, 8)}-{d[10]}";
        }

        if (d.Length == 7)
        {
            return $"{d[0]}.{d.Substring(1, 3)}.{d.Substring(4, 3)}";
        }

        if (d.Length == 8)
        {
            return $"{d[..2]}.{d.Substring(2, 3)}.{d.Substring(5, 3)}";
        }

        return null;
    }

    private void CargarCatalogos(string? busquedaColegio, string? nivelColegio)
    {
        var partidoFijo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        VehiculosDisponibles = padron.ListarVehiculos(partido: partidoFijo);
        PersonasDisponibles = padron.ListarPersonas(partido: partidoFijo);
        ColegiosDisponibles = padron.ListarColegios(partido: partidoFijo);
        BusquedaColegiosResultado = DetalleExpedienteUi.FiltrarYDepurarColegios(
            ColegiosDisponibles,
            busquedaColegio,
            nivelColegio);
    }

    private HabilitacionDetalleDto? BuscarExpedienteExistentePorDocumento(
        string digitosConsulta,
        HashSet<string> dominiosVistos,
        List<VehiculoResumenTitularDto> vehiculosTitular)
    {
        var partidoFijo = ServicioAutorizacion.ObtenerPartidoEfectivo(User);
        HabilitacionDetalleDto? matchExp = null;
        foreach (var resumen in servicio.Listar(partido: partidoFijo))
        {
            var det = servicio.ObtenerPorId(resumen.Id);
            if (det is null) continue;

            var digExp = NormalizarDigitos(det.CuitCuil);
            var coincide = digExp == digitosConsulta
                || (digExp.Length == 11 && digitosConsulta.Length is 7 or 8 &&
                    digExp.Substring(2, 8) == digitosConsulta.PadLeft(8, '0'))
                || (digitosConsulta.Length == 11 && digExp.Length is 7 or 8 &&
                    digitosConsulta.Substring(2, 8) == digExp.PadLeft(8, '0'));

            if (!coincide) continue;

            matchExp ??= det;
            foreach (var u in det.Unidades)
            {
                var domComp = CompactarAlfanumerico(u.Dominio);
                if (dominiosVistos.Add(domComp))
                {
                    vehiculosTitular.Add(new VehiculoResumenTitularDto(
                        null,
                        domComp,
                        u.MarcaModelo,
                        u.AnioFabricacion,
                        u.CapacidadAsientos));
                }
            }
        }

        return matchExp;
    }

    private void RegistrarTitularEnPadronSiFalta(string docDigitos)
    {
        if (docDigitos.Length != 11) return;
        if (padron.BuscarPersonaPorDniCuit(docDigitos) is not null) return;

        try
        {
            var dniCentro = docDigitos.Substring(2, 8);
            var nombre = TitularNombre.Trim();
            string apellido;
            string primerNombre;
            string? segundoNombre = null;

            var comaIdx = nombre.IndexOf(',');
            if (comaIdx > 0)
            {
                apellido = nombre[..comaIdx].Trim();
                var resto = nombre[(comaIdx + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                primerNombre = resto.Length > 0 ? resto[0] : apellido;
                if (resto.Length > 1) segundoNombre = string.Join(' ', resto.Skip(1));
            }
            else
            {
                var partes = nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                apellido = partes.Length > 0 ? partes[0] : nombre;
                primerNombre = partes.Length > 1 ? partes[1] : nombre;
                if (partes.Length > 2) segundoNombre = string.Join(' ', partes.Skip(2));
            }

            padron.CrearPersona(new CrearPersonaPadronInput(
                primerNombre,
                segundoNombre,
                apellido,
                FormatearDocumento(dniCentro) ?? dniCentro,
                FormatearDocumento(docDigitos) ?? docDigitos,
                TipoTitular,
                RolPadron.Titular,
                null,
                DomicilioLegal,
                Partido,
                Partido,
                CorreoElectronico));
        }
        catch
        {
            // No bloquear la creación del expediente si ya existe o faltan datos accesorios de padrón
        }
    }

    private int CalcularPasoConError()
    {
        if (ModelState.ContainsKey(nameof(TipoTramite)) && ModelState[nameof(TipoTramite)]!.Errors.Count > 0 ||
            ModelState.ContainsKey(nameof(NumeroExpediente)) && ModelState[nameof(NumeroExpediente)]!.Errors.Count > 0 ||
            ModelState.ContainsKey(nameof(NumeroLicencia)) && ModelState[nameof(NumeroLicencia)]!.Errors.Count > 0)
        {
            return 0;
        }

        if (ModelState.ContainsKey(nameof(CuitCuil)) && ModelState[nameof(CuitCuil)]!.Errors.Count > 0 ||
            ModelState.ContainsKey(nameof(TipoTitular)) && ModelState[nameof(TipoTitular)]!.Errors.Count > 0 ||
            ModelState.ContainsKey(nameof(TitularNombre)) && ModelState[nameof(TitularNombre)]!.Errors.Count > 0 ||
            ModelState.ContainsKey(nameof(CorreoElectronico)) && ModelState[nameof(CorreoElectronico)]!.Errors.Count > 0 ||
            ModelState.ContainsKey(nameof(DomicilioLegal)) && ModelState[nameof(DomicilioLegal)]!.Errors.Count > 0)
        {
            return 1;
        }

        if (ModelState.ContainsKey(nameof(Partido)) && ModelState[nameof(Partido)]!.Errors.Count > 0 ||
            ModelState.ContainsKey(nameof(Alcance)) && ModelState[nameof(Alcance)]!.Errors.Count > 0 ||
            ModelState.ContainsKey(nameof(DominioVehiculo)) && ModelState[nameof(DominioVehiculo)]!.Errors.Count > 0 ||
            ModelState.ContainsKey(nameof(CapacidadAsientos)) && ModelState[nameof(CapacidadAsientos)]!.Errors.Count > 0)
        {
            return 2;
        }

        return 0;
    }

    private static string ObtenerIniciales(string nombreCompleto)
    {
        var partes = nombreCompleto
            .Replace(",", " ", StringComparison.Ordinal)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (partes.Length == 0) return "TI";
        if (partes.Length == 1) return char.ToUpperInvariant(partes[0][0]).ToString();
        return $"{char.ToUpperInvariant(partes[0][0])}{char.ToUpperInvariant(partes[1][0])}";
    }

    private static string NormalizarDigitos(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? string.Empty : new string(texto.Where(char.IsDigit).ToArray());

    private static string CompactarAlfanumerico(string? texto) =>
        string.IsNullOrWhiteSpace(texto)
            ? string.Empty
            : new string(texto.Trim().ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());

    [GeneratedRegex(@"^([A-Z])(\d{1,6})(20\d{2})$")]
    private static partial Regex RegexExpedienteCompacto();

    [GeneratedRegex(@"^\d{3}-?\d{4}$")]
    private static partial Regex RegexLicencia();

    [GeneratedRegex(@"^[A-Z]{2}\d{3}[A-Z]{2}$")]
    private static partial Regex RegexDominioMercosur();

    [GeneratedRegex(@"^[A-Z]{3}\d{3}$")]
    private static partial Regex RegexDominioViejo();
}

public sealed record VehiculoResumenTitularDto(
    string? Id,
    string Dominio,
    string MarcaModelo,
    int AnioInscripcion,
    int CapacidadAsientos);

public sealed record PersonaEncontradaViewModel(
    bool Encontrada,
    string DniCuit,
    string Nombre,
    TipoTitular TipoTitular,
    string? DomicilioLegal,
    string? CorreoElectronico,
    int UnidadesHabilitadas,
    int? CupoMaximo,
    bool TieneCupoDisponible,
    string? Iniciales = null,
    string? Partido = null,
    string? TramiteExistente = null,
    IReadOnlyList<VehiculoResumenTitularDto>? VehiculosTitular = null);
