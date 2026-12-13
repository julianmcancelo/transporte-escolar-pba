using System.Collections.Concurrent;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Persistence;

namespace TransporteEscolar.Web.Services;

public interface IPadronService
{
    ResultadoBusquedaPersonaDto? BuscarPersonaPorDniCuit(string dniOCuit, string? partido = null);
    IReadOnlyList<PersonaPadronDto> ListarPersonas(RolPadron? rol = null, string? busqueda = null, string? partido = null);
    PersonaPadronDto CrearPersona(CrearPersonaPadronInput input);
    IReadOnlyList<VehiculoPadronDto> ListarVehiculos(string? busqueda = null, string? partido = null);
    VehiculoPadronDto CrearVehiculo(CrearVehiculoPadronInput input);
    VehiculoPadronDto? ObtenerVehiculoPorDominio(string dominio, string? partido = null);
    IReadOnlyList<ColegioPadronDto> ListarColegios(string? busqueda = null, string? partido = null);
    ColegioPadronDto CrearColegio(CrearColegioPadronInput input);
    int CrearColegiosEnLote(IEnumerable<CrearColegioPadronInput> items);
}

public sealed class PadronService : IPadronService
{
    private const string PkPersona = "PERSONA";
    private const string PkVehiculo = "VEHICULO";
    private const string PkColegio = "COLEGIO";
    private static readonly TimeSpan DuracionCacheColegios = TimeSpan.FromSeconds(30);

    private readonly ConcurrentDictionary<string, PersonaPadronDto> _personas = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, VehiculoPadronDto> _vehiculos = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, ColegioPadronDto> _colegios = new(StringComparer.OrdinalIgnoreCase);
    private readonly ITransporteDynamoStore? _store;
    private readonly object _colegiosCacheLock = new();
    private IReadOnlyList<ColegioPadronDto>? _colegiosCache;
    private DateTimeOffset _colegiosCacheExpira = DateTimeOffset.MinValue;

    private int _seqPersona = 5;
    private int _seqVehiculo = 5;
    private int _seqColegio = 4;

    public PadronService() : this(null)
    {
    }

    public PadronService(ITransporteDynamoStore? store)
    {
        _store = store;
        if (_store is null)
        {
            CargarDatosIniciales();
        }
    }

    public ResultadoBusquedaPersonaDto? BuscarPersonaPorDniCuit(string dniOCuit, string? partido = null)
    {
        var clave = NormalizarDigitos(dniOCuit);
        if (string.IsNullOrEmpty(clave)) return null;

        var persona = ObtenerTodasPersonas()
            .Where(p => CoincidePartido(p.Partido, partido))
            .FirstOrDefault(p =>
                NormalizarDigitos(p.Dni) == clave || NormalizarDigitos(p.CuitCuil) == clave);

        if (persona is null) return null;

        int? cupoMaximo = persona.TipoTitular == TipoTitular.PersonaFisica ? ReglasVehiculo.CupoPersonaFisica : null;
        var puedeAgregar = cupoMaximo is null || persona.UnidadesHabilitadasActuales < cupoMaximo.Value;
        return new ResultadoBusquedaPersonaDto(persona, persona.UnidadesHabilitadasActuales, cupoMaximo, puedeAgregar);
    }

    public IReadOnlyList<PersonaPadronDto> ListarPersonas(RolPadron? rol = null, string? busqueda = null, string? partido = null)
    {
        var q = ObtenerTodasPersonas()
            .Where(p => CoincidePartido(p.Partido, partido));
        if (rol.HasValue) q = q.Where(p => p.Rol == rol.Value);
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var term = busqueda.Trim();
            q = q.Where(p => p.NombreCompleto.Contains(term, StringComparison.OrdinalIgnoreCase)
                          || p.Dni.Contains(term, StringComparison.OrdinalIgnoreCase)
                          || p.CuitCuil.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        return q.OrderBy(p => p.Apellido).ThenBy(p => p.PrimerNombre).ToList();
    }

    public PersonaPadronDto CrearPersona(CrearPersonaPadronInput input)
    {
        var dniDigitos = NormalizarDigitos(input.Dni);
        var cuitDigitos = NormalizarDigitos(input.CuitCuil);

        if (dniDigitos.Length is < 7 or > 8)
            throw new ReglasDominioException("DNI_INVALIDO", "El DNI debe tener 7 u 8 dígitos.", "Res. 122/2018, Anexo I");

        if (cuitDigitos.Length != 11)
            throw new ReglasDominioException("CUIT_INVALIDO", "El CUIT/CUIL debe tener exactamente 11 dígitos.", "Res. 122/2018, Anexo I");

        if (ObtenerTodasPersonas().Any(p => NormalizarDigitos(p.Dni) == dniDigitos || NormalizarDigitos(p.CuitCuil) == cuitDigitos))
            throw new ReglasDominioException("PERSONA_DUPLICADA", $"Ya existe una persona registrada con DNI {input.Dni} o CUIT/CUIL {input.CuitCuil}.", "Integridad del Padrón");

        if (input.Rol == RolPadron.Conductor && string.IsNullOrWhiteSpace(input.LicenciaCategoria))
            throw new ReglasDominioException("LICENCIA_REQUERIDA", "Todo conductor debe registrar su categoría de licencia (D2).", "Res. 122/2018, Anexo I, art. 17");

        var seq = _store is not null
            ? _store.SiguienteSecuencia("PERSONA", 5)
            : Interlocked.Increment(ref _seqPersona);
        var id = $"per-{seq:D4}";

        var dto = new PersonaPadronDto(
            id,
            input.PrimerNombre.Trim(),
            string.IsNullOrWhiteSpace(input.SegundoNombre) ? null : input.SegundoNombre.Trim(),
            input.Apellido.Trim(),
            input.Dni.Trim(),
            input.CuitCuil.Trim(),
            input.TipoTitular,
            input.Rol,
            input.FechaNacimiento,
            input.DomicilioLegal.Trim(),
            input.Localidad.Trim(),
            input.Partido.Trim(),
            input.CorreoElectronico.Trim(),
            input.Telefono?.Trim(),
            input.LicenciaCategoria?.Trim(),
            input.VencimientoLicencia,
            input.LibretaSanitariaVigente,
            input.AntecedentesPenalesOk,
            0);

        if (_store is not null)
        {
            _store.Guardar(PkPersona, id, dto);
        }
        else
        {
            _personas[id] = dto;
        }

        return dto;
    }

    public IReadOnlyList<VehiculoPadronDto> ListarVehiculos(string? busqueda = null, string? partido = null)
    {
        var q = ObtenerTodosVehiculos()
            .Where(v => CoincidePartido(v.Partido, partido));
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var term = busqueda.Trim();
            q = q.Where(v => v.Dominio.Contains(term, StringComparison.OrdinalIgnoreCase)
                          || v.MarcaModelo.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        return q.OrderBy(v => v.Dominio).ToList();
    }

    public VehiculoPadronDto CrearVehiculo(CrearVehiculoPadronInput input)
    {
        var dominio = input.Dominio.Trim().ToUpperInvariant().Replace(" ", "");
        ReglasVehiculo.ValidarDatosBasicos(dominio, input.CapacidadAsientos, input.AnioInscripcion);
        ReglasVehiculo.ValidarAntiguedad(input.AnioInscripcion, DateTime.Today.Year, input.EsRenovacionComunalConExcepcion);

        if (ObtenerTodosVehiculos().Any(v => v.Dominio.Equals(dominio, StringComparison.OrdinalIgnoreCase)))
            throw new ReglasDominioException("DOMINIO_DUPLICADO", $"El dominio {dominio} ya existe en la flota.", "Res. 122/2018");

        var seq = _store is not null
            ? _store.SiguienteSecuencia("VEHICULO", 5)
            : Interlocked.Increment(ref _seqVehiculo);
        var id = $"veh-{seq:D4}";
        var partido = string.IsNullOrWhiteSpace(input.Partido) ? "Lanús" : input.Partido.Trim();

        var dto = new VehiculoPadronDto(
            id, dominio, input.Marca.Trim(), input.Modelo.Trim(), input.AnioInscripcion,
            input.NumeroChasis?.Trim(), input.NumeroMotor?.Trim(), input.CapacidadAsientos,
            input.VencimientoVtv, input.CompaniaSeguro?.Trim(), input.NumeroPoliza?.Trim(),
            input.VencimientoPoliza, input.VencimientoDesinfeccion, input.TitularId, null, true, partido);

        if (_store is not null)
        {
            _store.Guardar(PkVehiculo, id, dto);
        }
        else
        {
            _vehiculos[id] = dto;
        }

        return dto;
    }

    public VehiculoPadronDto? ObtenerVehiculoPorDominio(string dominio, string? partido = null) =>
        ObtenerTodosVehiculos()
            .Where(v => CoincidePartido(v.Partido, partido))
            .FirstOrDefault(v => v.Dominio.Equals(dominio.Trim(), StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<ColegioPadronDto> ListarColegios(string? busqueda = null, string? partido = null)
    {
        var q = ObtenerTodosColegios()
            .Where(c => CoincidePartido(c.Partido, partido));
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var term = busqueda.Trim();
            q = q.Where(c => c.Nombre.Contains(term, StringComparison.OrdinalIgnoreCase)
                          || c.Cue.Contains(term, StringComparison.OrdinalIgnoreCase)
                          || c.Partido.Contains(term, StringComparison.OrdinalIgnoreCase));
        }
        return q.OrderBy(c => c.Nombre).ToList();
    }

    public ColegioPadronDto CrearColegio(CrearColegioPadronInput input)
    {
        var cue = input.Cue.Trim();
        if (ObtenerTodosColegios().Any(c => c.Cue.Equals(cue, StringComparison.OrdinalIgnoreCase)))
            throw new ReglasDominioException("COLEGIO_DUPLICADO", $"Ya existe un establecimiento registrado con CUE {cue}.", "Integridad del Padrón");

        if (input.Latitud is < -90 or > 90 || input.Longitud is < -180 or > 180)
            throw new ReglasDominioException("COORDENADAS_INVALIDAS", "Las coordenadas geográficas están fuera de rango.", "Geolocalización");

        var seq = _store is not null
            ? _store.SiguienteSecuencia("COLEGIO", 4)
            : Interlocked.Increment(ref _seqColegio);
        var id = $"col-{seq:D4}";

        var dto = ConstruirColegioDto(id, input);
        if (_store is not null)
        {
            _store.Guardar(PkColegio, id, dto);
            InvalidarCacheColegios();
        }
        else
        {
            _colegios[id] = dto;
        }

        return dto;
    }

    public int CrearColegiosEnLote(IEnumerable<CrearColegioPadronInput> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var cuesVistos = ObtenerTodosColegios()
            .Select(c => c.Cue)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var validados = new List<CrearColegioPadronInput>();
        foreach (var item in items)
        {
            if (item.Latitud is < -90 or > 90 || item.Longitud is < -180 or > 180)
            {
                throw new ReglasDominioException("COORDENADAS_INVALIDAS", "Las coordenadas geográficas están fuera de rango.", "Geolocalización");
            }

            var cue = item.Cue.Trim();
            if (string.IsNullOrWhiteSpace(cue) || !cuesVistos.Add(cue))
            {
                continue;
            }

            validados.Add(item);
        }

        if (validados.Count == 0)
        {
            return 0;
        }

        var nuevos = new List<ColegioPadronDto>(validados.Count);
        if (_store is not null)
        {
            var ultimo = _store.SiguienteSecuencia("COLEGIO", 4, validados.Count);
            var seqActual = ultimo - validados.Count + 1;
            foreach (var item in validados)
            {
                nuevos.Add(ConstruirColegioDto($"col-{seqActual:D4}", item));
                seqActual++;
            }

            _store.GuardarEnLote(PkColegio, nuevos.Select(c => (c.Id, c)));
            InvalidarCacheColegios();
        }
        else
        {
            foreach (var item in validados)
            {
                var seq = Interlocked.Increment(ref _seqColegio);
                var dto = ConstruirColegioDto($"col-{seq:D4}", item);
                _colegios[dto.Id] = dto;
                nuevos.Add(dto);
            }
        }

        return nuevos.Count;
    }

    private static ColegioPadronDto ConstruirColegioDto(string id, CrearColegioPadronInput input)
    {
        var gestion = string.IsNullOrWhiteSpace(input.Gestion) ? "Estatal" : input.Gestion.Trim();
        var turno = string.IsNullOrWhiteSpace(input.Turno) ? null : input.Turno.Trim();
        return new ColegioPadronDto(
            id, input.Cue.Trim(), input.Nombre.Trim(), input.Nivel.Trim(),
            input.Direccion.Trim(), input.Localidad.Trim(), input.Partido.Trim(),
            string.IsNullOrWhiteSpace(input.Telefono) ? null : input.Telefono.Trim(),
            input.Latitud, input.Longitud, gestion, turno);
    }

    private IReadOnlyList<PersonaPadronDto> ObtenerTodasPersonas() =>
        _store is not null ? _store.Listar<PersonaPadronDto>(PkPersona) : _personas.Values.ToList();

    private IReadOnlyList<VehiculoPadronDto> ObtenerTodosVehiculos() =>
        _store is not null ? _store.Listar<VehiculoPadronDto>(PkVehiculo) : _vehiculos.Values.ToList();

    private IReadOnlyList<ColegioPadronDto> ObtenerTodosColegios()
    {
        if (_store is null)
        {
            return _colegios.Values.ToList();
        }

        lock (_colegiosCacheLock)
        {
            if (_colegiosCache is not null && DateTimeOffset.UtcNow < _colegiosCacheExpira)
            {
                return _colegiosCache;
            }
        }

        var cargados = _store.Listar<ColegioPadronDto>(PkColegio);
        lock (_colegiosCacheLock)
        {
            _colegiosCache = cargados;
            _colegiosCacheExpira = DateTimeOffset.UtcNow.Add(DuracionCacheColegios);
        }

        return cargados;
    }

    private void InvalidarCacheColegios()
    {
        lock (_colegiosCacheLock)
        {
            _colegiosCache = null;
            _colegiosCacheExpira = DateTimeOffset.MinValue;
        }
    }

    private static bool CoincidePartido(string? partidoRegistro, string? partidoFiltro)
    {
        if (string.IsNullOrWhiteSpace(partidoFiltro))
        {
            return true;
        }

        var normRegistro = DetalleExpedienteUi.NormalizarTextoBusqueda(partidoRegistro);
        var normFiltro = DetalleExpedienteUi.NormalizarTextoBusqueda(partidoFiltro);
        return !string.IsNullOrEmpty(normRegistro) && normRegistro == normFiltro;
    }

    private static string NormalizarDigitos(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? string.Empty : new string(texto.Where(char.IsDigit).ToArray());

    private void CargarDatosIniciales()
    {
        // Sin datos ficticios de prueba; los colegios se importan desde API Georef o se cargan manualmente.
    }
}
