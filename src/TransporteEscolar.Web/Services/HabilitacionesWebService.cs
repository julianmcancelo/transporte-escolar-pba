using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Persistence;

namespace TransporteEscolar.Web.Services;

public interface IHabilitacionesWebService
{
    DashboardResumenDto ObtenerDashboard(string? partido = null);
    IReadOnlyList<HabilitacionResumenDto> Listar(EstadoHabilitacion? estado = null, string? busqueda = null, string? partido = null, string? cuitCuil = null);
    IReadOnlyList<HabilitacionDetalleDto> ListarPorTitularCuit(string cuitCuil);
    HabilitacionDetalleDto? ObtenerPorId(string id);
    HabilitacionDetalleDto? ObtenerPorCodigoVerificacion(string codigo);
    HabilitacionDetalleDto? CorroborarPublicamente(string numeroHabilitacion, string numeroResolucionOExpediente, string dniOCuitTitular);
    HabilitacionDetalleDto Crear(CrearHabilitacionInput input, string usuario);
    bool ActualizarChecklist(string id, TipoDocumento tipo, bool presentado, string? observacion, string usuario);
    int MarcarTodosDocumentosPresentados(string id, string usuario);
    bool ActualizarVinculos(string id, IReadOnlyList<string> conductores, IReadOnlyList<string> celadores, IReadOnlyList<string> colegios, string usuario);
    bool EjecutarAccion(string id, AccionHabilitacion accion, string? motivo, string usuario);
    bool EmitirResolucionConPdf(string id, string? numeroResolucion, string? pdfClave, string? pdfNombre, string? pdfSha256, string? motivo, string usuario);
    bool AdjuntarResolucionPdf(string id, string? numeroResolucion, string pdfClave, string pdfNombre, string pdfSha256, string usuario);
    bool RegistrarEnvioResolucion(string id, string correoDestino, string canal, string usuario);
    bool RegistrarImpresionCredencial(string id, string codigoVerificacion, string numeroLicencia, string usuario);
}

public sealed record CrearHabilitacionInput(
    string NumeroExpediente,
    TipoTramite TipoTramite,
    string TitularNombre,
    string CuitCuil,
    string DomicilioLegal,
    string CorreoElectronico,
    TipoTitular TipoTitular,
    AlcanceServicio Alcance,
    string? Partido,
    string? Convenio,
    DateOnly? FechaInicioCiclo,
    DateOnly? FechaFinCiclo,
    string DominioVehiculo,
    string MarcaModeloVehiculo,
    int AnioFabricacion,
    int CapacidadAsientos,
    DateOnly VencimientoVtv,
    DateOnly VencimientoPoliza,
    IReadOnlyList<TipoDocumento> DocumentosPresentados,
    bool PresentarInmediatamente = true,
    string? NumeroLicencia = null);

public sealed class HabilitacionesWebService : IHabilitacionesWebService
{
    private const string PkHab = "HAB";
    private readonly ConcurrentDictionary<string, HabilitacionInterna> _store = new();
    private readonly ITransporteDynamoStore? _dynamo;
    private int _secuencia = 4;

    private static readonly (TipoDocumento Tipo, string Inciso, string Descripcion)[] DefinicionChecklist =
    [
        (TipoDocumento.DniOEstatutos, "a)", "DNI del titular o estatutos sociales inscriptos"),
        (TipoDocumento.DomicilioYCorreo, "b)", "Constancia de domicilio legal y correo electrónico constituido"),
        (TipoDocumento.LibreDeudaAlimentaria, "c)", "Certificado de Libre Deuda Alimentaria (Ley 13.074)"),
        (TipoDocumento.TituloYDdjjRadicacion, "d)", "Título de propiedad del vehículo y DDJJ de radicación"),
        (TipoDocumento.PolizaYConstanciaPago, "e)", "Póliza de seguro vigente y constancia de pago al día"),
        (TipoDocumento.NominaConductores, "f)", "Nómina de conductores con licencia habilitante categoría D"),
        (TipoDocumento.Tasas, "g)", "Comprobante de pago de tasas administrativas"),
        (TipoDocumento.VtvTransportePasajeros, "h)", "VTV vigente específica para transporte de pasajeros"),
        (TipoDocumento.CertificadoDesinfeccion, "i)", "Certificado de desinfección vehicular vigente"),
        (TipoDocumento.NominaCeladores, "j)", "Nómina de celadores/acompañantes habilitados"),
        (TipoDocumento.FormularioSolicitud, "k)", "Formulario oficial de solicitud suscripto"),
        (TipoDocumento.ConstanciaAfip, "l)", "Constancia de inscripción ante ARCA / AFIP"),
        (TipoDocumento.CumplimientoImpositivo, "m)", "Certificado de cumplimiento impositivo provincial/municipal")
    ];

    public HabilitacionesWebService() : this(null)
    {
    }

    public HabilitacionesWebService(ITransporteDynamoStore? dynamo)
    {
        _dynamo = dynamo;
        if (_dynamo is null)
        {
            foreach (var h in ConstruirDatosIniciales())
            {
                _store[h.Id] = h;
            }
        }
    }

    private IReadOnlyList<HabilitacionInterna> ObtenerTodas() =>
        _dynamo is not null ? _dynamo.Listar<HabilitacionInterna>(PkHab) : _store.Values.ToList();

    private HabilitacionInterna? ObtenerEntidad(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        return _dynamo is not null
            ? _dynamo.Obtener<HabilitacionInterna>(PkHab, id)
            : (_store.TryGetValue(id, out var h) ? h : null);
    }

    private void PersistirEntidad(HabilitacionInterna h)
    {
        if (_dynamo is not null)
        {
            _dynamo.Guardar(PkHab, h.Id, h);
        }
        else
        {
            _store[h.Id] = h;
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

    private static bool CoincideDniOCuit(string? cuitRegistro, string digitosBuscados)
    {
        var reg = NormalizarDigitos(cuitRegistro);
        if (string.IsNullOrEmpty(reg) || string.IsNullOrEmpty(digitosBuscados))
        {
            return false;
        }

        if (reg == digitosBuscados)
        {
            return true;
        }

        // Si el contribuyente ingresa solo su DNI (7 u 8 dígitos), coincide con el segmento central del CUIT/CUIL (XX-DDDDDDDD-V)
        if (reg.Length == 11 && digitosBuscados.Length is 7 or 8)
        {
            var dniRegistro = reg.Substring(2, 8).TrimStart('0');
            var dniBuscado = digitosBuscados.TrimStart('0');
            return !string.IsNullOrEmpty(dniBuscado) && dniRegistro == dniBuscado;
        }

        return false;
    }

    private static bool CoincideCuit(string? cuitRegistro, string? cuitFiltro)
    {
        if (string.IsNullOrWhiteSpace(cuitFiltro))
        {
            return true;
        }

        var digitosFiltro = NormalizarDigitos(cuitFiltro);
        if (string.IsNullOrEmpty(digitosFiltro))
        {
            return false;
        }

        return NormalizarDigitos(cuitRegistro) == digitosFiltro;
    }

    public DashboardResumenDto ObtenerDashboard(string? partido = null)
    {
        var todas = ObtenerTodas()
            .Where(h => CoincidePartido(h.Partido, partido))
            .ToList();
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var limiteVencimiento = hoy.AddDays(30);

        var enTramite = todas.Count(h => h.Estado is EstadoHabilitacion.BORRADOR or EstadoHabilitacion.PRESENTADA or EstadoHabilitacion.EN_REVISION or EstadoHabilitacion.DICTAMEN_FAVORABLE or EstadoHabilitacion.RESOLUCION_EMITIDA);
        var observadas = todas.Count(h => h.Estado == EstadoHabilitacion.OBSERVADA);
        var habilitadas = todas.Count(h => h.Estado == EstadoHabilitacion.HABILITADA);
        var proximasAVencer = todas.Count(h => h.VencimientoHabilitacion is { } v && v >= hoy && v <= limiteVencimiento);

        var total = Math.Max(1, todas.Count);
        EstadoHabilitacion[] etapasEmbudo =
        [
            EstadoHabilitacion.PRESENTADA,
            EstadoHabilitacion.EN_REVISION,
            EstadoHabilitacion.OBSERVADA,
            EstadoHabilitacion.DICTAMEN_FAVORABLE,
            EstadoHabilitacion.HABILITADA
        ];

        var embudo = etapasEmbudo.Select(e =>
        {
            var cant = todas.Count(h => h.Estado == e);
            var pct = (int)Math.Round((double)cant * 100 / total);
            return new EmbudoEstadoDto(e, EstadoHabilitacionUi.ObtenerInsignia(e).Texto, cant, pct);
        }).ToList();

        var alertas = new List<AlertaDashboardDto>();
        foreach (var h in todas.Where(x => x.Estado == EstadoHabilitacion.OBSERVADA))
        {
            alertas.Add(new AlertaDashboardDto(
                "Advertencia",
                $"Expediente {h.NumeroExpediente} observado",
                $"Titular: {h.TitularNombre}. Requiere subsanación de documentación.",
                h.Id));
        }

        foreach (var h in todas.Where(x => x.Unidades.Any(u => u.VencimientoVtv <= limiteVencimiento)))
        {
            var u = h.Unidades.First(u => u.VencimientoVtv <= limiteVencimiento);
            alertas.Add(new AlertaDashboardDto(
                "Atención",
                $"VTV próxima a vencer ({u.Dominio})",
                $"Expediente {h.NumeroExpediente} — vence el {u.VencimientoVtv:dd/MM/yyyy}.",
                h.Id));
        }

        return new DashboardResumenDto(
            todas.Count,
            enTramite,
            observadas,
            habilitadas,
            proximasAVencer,
            embudo,
            alertas);
    }

    public IReadOnlyList<HabilitacionResumenDto> Listar(EstadoHabilitacion? estado = null, string? busqueda = null, string? partido = null, string? cuitCuil = null)
    {
        var query = ObtenerTodas()
            .Where(h => CoincidePartido(h.Partido, partido))
            .Where(h => CoincideCuit(h.CuitCuil, cuitCuil));

        if (estado.HasValue)
        {
            query = query.Where(h => h.Estado == estado.Value);
        }

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var q = busqueda.Trim();
            query = query.Where(h =>
                h.NumeroExpediente.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                h.TitularNombre.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                h.CuitCuil.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                h.Unidades.Any(u => u.Dominio.Contains(q, StringComparison.OrdinalIgnoreCase)));
        }

        return query
            .OrderByDescending(h => h.UltimaActualizacion)
            .Select(h => new HabilitacionResumenDto(
                h.Id,
                h.NumeroExpediente,
                h.TipoTramite,
                h.TitularNombre,
                h.CuitCuil,
                h.TipoTitular,
                h.Alcance,
                h.Estado,
                h.Unidades.Count,
                h.VencimientoHabilitacion,
                h.UltimaActualizacion))
            .ToList();
    }

    public IReadOnlyList<HabilitacionDetalleDto> ListarPorTitularCuit(string cuitCuil)
    {
        var digitos = NormalizarDigitos(cuitCuil);
        if (string.IsNullOrEmpty(digitos))
        {
            return [];
        }

        var resultado = new List<HabilitacionDetalleDto>();
        foreach (var h in ObtenerTodas()
            .Where(x => CoincideDniOCuit(x.CuitCuil, digitos))
            .OrderByDescending(x => x.UltimaActualizacion))
        {
            lock (h.SyncRoot)
            {
                resultado.Add(MapearDetalle(h));
            }
        }

        return resultado;
    }

    public HabilitacionDetalleDto? ObtenerPorId(string id)
    {
        var h = ObtenerEntidad(id);
        if (h is null)
        {
            return null;
        }

        lock (h.SyncRoot)
        {
            return MapearDetalle(h);
        }
    }

    private static HabilitacionDetalleDto MapearDetalle(HabilitacionInterna h) =>
        new(
            h.Id,
            h.NumeroExpediente,
            h.TipoTramite,
            h.TitularNombre,
            h.CuitCuil,
            h.DomicilioLegal,
            h.CorreoElectronico,
            h.TipoTitular,
            h.Alcance,
            h.Partido,
            h.Convenio,
            h.FechaInicioCiclo,
            h.FechaFinCiclo,
            h.Estado,
            h.VencimientoHabilitacion,
            h.Unidades.ToList(),
            h.Checklist.ToList(),
            h.Auditoria.OrderByDescending(a => a.Fecha).ToList(),
            h.ConductoresAsignados.ToList(),
            h.CeladoresAsignados.ToList(),
            h.ColegiosAsignados.ToList(),
            h.NumeroLicencia,
            h.FechaEmisionCredencial,
            h.NumeroResolucion,
            h.ResolucionPdfClave,
            h.ResolucionPdfNombre,
            h.ResolucionPdfSha256,
            h.ResolucionEnviadaEn);

    public HabilitacionDetalleDto? ObtenerPorCodigoVerificacion(string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
        {
            return null;
        }

        var buscado = codigo.Trim().ToUpperInvariant();
        foreach (var h in ObtenerTodas())
        {
            string codigoExpediente;
            lock (h.SyncRoot)
            {
                var anio = h.FechaInicioCiclo?.Year ?? DateTime.Today.Year;
                codigoExpediente = $"{h.Id.ToUpperInvariant()}-{anio}";
            }

            if (string.Equals(codigoExpediente, buscado, StringComparison.Ordinal))
            {
                return _dynamo is not null ? MapearDetalle(h) : ObtenerPorId(h.Id);
            }
        }

        return null;
    }

    public HabilitacionDetalleDto? CorroborarPublicamente(
        string numeroHabilitacion,
        string numeroResolucionOExpediente,
        string dniOCuitTitular)
    {
        var habNorm = CompactoAlfanumerico(numeroHabilitacion);
        var resNorm = CompactoAlfanumerico(numeroResolucionOExpediente);
        var dniDig = SoloDigitos(dniOCuitTitular);

        if (string.IsNullOrEmpty(habNorm) || string.IsNullOrEmpty(resNorm) || dniDig.Length < 7)
        {
            return null;
        }

        foreach (var h in ObtenerTodas())
        {
            lock (h.SyncRoot)
            {
                var anio = h.FechaInicioCiclo?.Year ?? DateTime.Today.Year;
                var codigoVerifNorm = CompactoAlfanumerico($"{h.Id}-{anio}");
                var licenciaNorm = CompactoAlfanumerico(h.NumeroLicencia);
                var idNorm = CompactoAlfanumerico(h.Id);

                var coincideHab = (!string.IsNullOrEmpty(licenciaNorm) && licenciaNorm == habNorm)
                    || idNorm == habNorm
                    || codigoVerifNorm == habNorm;
                if (!coincideHab) continue;

                var expNorm = CompactoAlfanumerico(h.NumeroExpediente);
                var resolNorm = CompactoAlfanumerico(h.NumeroResolucion);
                var coincideRes = expNorm == resNorm || (!string.IsNullOrEmpty(resolNorm) && resolNorm == resNorm);
                if (!coincideRes) continue;

                var cuitAlmacenado = SoloDigitos(h.CuitCuil);
                var coincideDni = cuitAlmacenado == dniDig
                    || (cuitAlmacenado.Length == 11 && dniDig.Length is 7 or 8
                        && cuitAlmacenado.Substring(2, 8).TrimStart('0') == dniDig.TrimStart('0'));
                if (!coincideDni) continue;

                return MapearDetalle(h);
            }
        }

        return null;
    }

    private static string CompactoAlfanumerico(string? texto) =>
        string.IsNullOrWhiteSpace(texto)
            ? string.Empty
            : new string(texto.Trim().ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());

    private static string SoloDigitos(string? texto) =>
        string.IsNullOrWhiteSpace(texto)
            ? string.Empty
            : new string(texto.Where(char.IsDigit).ToArray());

    public HabilitacionDetalleDto Crear(CrearHabilitacionInput input, string usuario)
    {
        var num = _dynamo is not null
            ? _dynamo.SiguienteSecuencia("HAB", 4)
            : Interlocked.Increment(ref _secuencia);
        var id = $"hab-{num:D4}";
        var expediente = string.IsNullOrWhiteSpace(input.NumeroExpediente)
            ? $"G{num:D6}/{DateTime.Today.Year}"
            : input.NumeroExpediente.Trim().ToUpperInvariant();
        var ahora = DateTimeOffset.UtcNow;

        var checklist = DefinicionChecklist.Select(d =>
            new DocumentoChecklistDto(
                d.Tipo,
                d.Inciso,
                d.Descripcion,
                input.DocumentosPresentados.Contains(d.Tipo),
                null)).ToList();

        var unidad = new UnidadVehiculoDto(
            input.DominioVehiculo.Trim().ToUpperInvariant(),
            input.MarcaModeloVehiculo.Trim(),
            input.AnioFabricacion,
            input.CapacidadAsientos,
            input.VencimientoVtv,
            input.VencimientoPoliza,
            input.VencimientoVtv >= DateOnly.FromDateTime(DateTime.Today));

        var tipoEtiqueta = input.TipoTramite == TipoTramite.Renovacion ? "Renovación" : "Nueva Habilitación";

        var todosPresentados = checklist.All(d => d.Presentado);
        var estadoInicial = input.PresentarInmediatamente && todosPresentados
            ? EstadoHabilitacion.PRESENTADA
            : EstadoHabilitacion.BORRADOR;
        var estadoEtiqueta = estadoInicial == EstadoHabilitacion.PRESENTADA ? "Presentada" : "Borrador";
        var licenciaInicial = string.IsNullOrWhiteSpace(input.NumeroLicencia)
            ? null
            : input.NumeroLicencia.Trim().ToUpperInvariant();

        var item = new HabilitacionInterna
        {
            Id = id,
            NumeroExpediente = expediente,
            TipoTramite = input.TipoTramite,
            TitularNombre = input.TitularNombre.Trim(),
            CuitCuil = input.CuitCuil.Trim(),
            DomicilioLegal = input.DomicilioLegal.Trim(),
            CorreoElectronico = input.CorreoElectronico.Trim(),
            TipoTitular = input.TipoTitular,
            Alcance = input.Alcance,
            Partido = string.IsNullOrWhiteSpace(input.Partido) ? null : input.Partido.Trim(),
            Convenio = string.IsNullOrWhiteSpace(input.Convenio) ? null : input.Convenio.Trim(),
            FechaInicioCiclo = input.FechaInicioCiclo,
            FechaFinCiclo = input.FechaFinCiclo,
            Estado = estadoInicial,
            NumeroLicencia = licenciaInicial,
            UltimaActualizacion = ahora,
            Unidades = [unidad],
            Checklist = checklist,
            Auditoria =
            [
                new RegistroAuditoriaDto(ahora, usuario, "Alta de trámite", $"Se creó el expediente {expediente} ({tipoEtiqueta}) en estado {estadoEtiqueta}.")
            ]
        };

        PersistirEntidad(item);
        return MapearDetalle(item);
    }

    public bool ActualizarChecklist(string id, TipoDocumento tipo, bool presentado, string? observacion, string usuario)
    {
        var h = ObtenerEntidad(id);
        if (h is null)
        {
            return false;
        }

        lock (h.SyncRoot)
        {
            var idx = h.Checklist.FindIndex(c => c.Tipo == tipo);
            if (idx < 0) return false;

            var actual = h.Checklist[idx];
            h.Checklist[idx] = actual with { Presentado = presentado, Observacion = observacion?.Trim() };
            h.UltimaActualizacion = DateTimeOffset.UtcNow;
            h.Auditoria.Add(new RegistroAuditoriaDto(
                h.UltimaActualizacion,
                usuario,
                "Actualización documental",
                $"Inciso {actual.Inciso} marcado como {(presentado ? "Presentado" : "Pendiente")}."));
            PersistirEntidad(h);
            return true;
        }
    }

    public int MarcarTodosDocumentosPresentados(string id, string usuario)
    {
        var h = ObtenerEntidad(id);
        if (h is null)
        {
            return 0;
        }

        lock (h.SyncRoot)
        {
            var marcados = 0;
            for (var i = 0; i < h.Checklist.Count; i++)
            {
                if (!h.Checklist[i].Presentado)
                {
                    h.Checklist[i] = h.Checklist[i] with { Presentado = true };
                    marcados++;
                }
            }

            if (marcados > 0)
            {
                h.UltimaActualizacion = DateTimeOffset.UtcNow;
                h.Auditoria.Add(new RegistroAuditoriaDto(
                    h.UltimaActualizacion,
                    usuario,
                    "Checklist documental",
                    $"Se marcaron todos los requisitos pendientes ({marcados}) como presentados."));
                PersistirEntidad(h);
            }

            return marcados;
        }
    }

    public bool ActualizarVinculos(
        string id,
        IReadOnlyList<string> conductores,
        IReadOnlyList<string> celadores,
        IReadOnlyList<string> colegios,
        string usuario)
    {
        var h = ObtenerEntidad(id);
        if (h is null)
        {
            return false;
        }

        var chLimpios = conductores.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var ceLimpios = celadores.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var coLimpios = colegios.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        lock (h.SyncRoot)
        {
            h.ConductoresAsignados.Clear();
            h.ConductoresAsignados.AddRange(chLimpios);

            h.CeladoresAsignados.Clear();
            h.CeladoresAsignados.AddRange(ceLimpios);

            h.ColegiosAsignados.Clear();
            h.ColegiosAsignados.AddRange(coLimpios);

            h.ConductorAsignado = chLimpios.Count > 0 ? string.Join(" | ", chLimpios) : null;
            h.CeladorAsignado = ceLimpios.Count > 0 ? string.Join(" | ", ceLimpios) : null;
            h.ColegioAsignado = coLimpios.Count > 0 ? string.Join(" | ", coLimpios) : null;

            h.UltimaActualizacion = DateTimeOffset.UtcNow;
            h.Auditoria.Add(new RegistroAuditoriaDto(
                h.UltimaActualizacion,
                usuario,
                "Designación",
                $"{chLimpios.Count} chofer(es), {ceLimpios.Count} celador(es) y {coLimpios.Count} establecimiento(s) asignado(s)."));
            PersistirEntidad(h);
            return true;
        }
    }

    public bool EjecutarAccion(string id, AccionHabilitacion accion, string? motivo, string usuario)
    {
        var h = ObtenerEntidad(id);
        if (h is null)
        {
            return false;
        }

        lock (h.SyncRoot)
        {
            var nuevoEstado = accion switch
            {
                AccionHabilitacion.Presentar when h.Estado == EstadoHabilitacion.BORRADOR => EstadoHabilitacion.PRESENTADA,
                AccionHabilitacion.TomarRevision when h.Estado is EstadoHabilitacion.PRESENTADA or EstadoHabilitacion.OBSERVADA => EstadoHabilitacion.EN_REVISION,
                AccionHabilitacion.Observar when h.Estado == EstadoHabilitacion.EN_REVISION => EstadoHabilitacion.OBSERVADA,
                AccionHabilitacion.Rechazar when h.Estado == EstadoHabilitacion.EN_REVISION => EstadoHabilitacion.RECHAZADA,
                AccionHabilitacion.Desistir when h.Estado is EstadoHabilitacion.PRESENTADA or EstadoHabilitacion.OBSERVADA => EstadoHabilitacion.DESISTIDA,
                AccionHabilitacion.DictamenFavorable when h.Estado == EstadoHabilitacion.EN_REVISION => EstadoHabilitacion.DICTAMEN_FAVORABLE,
                AccionHabilitacion.EmitirResolucion when h.Estado == EstadoHabilitacion.DICTAMEN_FAVORABLE => EstadoHabilitacion.HABILITADA,
                AccionHabilitacion.Notificar when h.Estado == EstadoHabilitacion.RESOLUCION_EMITIDA => EstadoHabilitacion.HABILITADA,
                AccionHabilitacion.Suspender when h.Estado == EstadoHabilitacion.HABILITADA => EstadoHabilitacion.SUSPENDIDA,
                AccionHabilitacion.Reactivar when h.Estado == EstadoHabilitacion.SUSPENDIDA => EstadoHabilitacion.HABILITADA,
                AccionHabilitacion.Finalizar when h.Estado is EstadoHabilitacion.HABILITADA or EstadoHabilitacion.SUSPENDIDA => EstadoHabilitacion.FINALIZADA,
                _ => h.Estado
            };

            if (nuevoEstado == h.Estado)
            {
                return false;
            }

            h.Estado = nuevoEstado;
            h.UltimaActualizacion = DateTimeOffset.UtcNow;
            if (nuevoEstado is EstadoHabilitacion.RESOLUCION_EMITIDA or EstadoHabilitacion.HABILITADA)
            {
                AsignarLicenciaArt10SiFalta(h);
                h.FechaEmisionCredencial ??= DateTimeOffset.UtcNow;
            }
            if (nuevoEstado == EstadoHabilitacion.HABILITADA && h.VencimientoHabilitacion is null)
            {
                h.VencimientoHabilitacion = DateOnly.FromDateTime(DateTime.Today.AddYears(1));
            }

            var detalle = string.IsNullOrWhiteSpace(motivo)
                ? $"Transición a {EstadoHabilitacionUi.ObtenerInsignia(nuevoEstado).Texto}."
                : $"Transición a {EstadoHabilitacionUi.ObtenerInsignia(nuevoEstado).Texto}. Motivo: {motivo.Trim()}";

            h.Auditoria.Add(new RegistroAuditoriaDto(h.UltimaActualizacion, usuario, accion.ToString(), detalle));
            PersistirEntidad(h);
            return true;
        }
    }

    public bool EmitirResolucionConPdf(
        string id,
        string? numeroResolucion,
        string? pdfClave,
        string? pdfNombre,
        string? pdfSha256,
        string? motivo,
        string usuario)
    {
        var h = ObtenerEntidad(id);
        if (h is null) return false;

        lock (h.SyncRoot)
        {
            if (h.Estado is not (EstadoHabilitacion.DICTAMEN_FAVORABLE or EstadoHabilitacion.RESOLUCION_EMITIDA))
            {
                return false;
            }

            h.Estado = EstadoHabilitacion.HABILITADA;
            h.UltimaActualizacion = DateTimeOffset.UtcNow;
            AsignarLicenciaArt10SiFalta(h);
            h.FechaEmisionCredencial ??= h.UltimaActualizacion;
            h.VencimientoHabilitacion ??= DateOnly.FromDateTime(DateTime.Today.AddYears(1));

            if (!string.IsNullOrWhiteSpace(numeroResolucion))
                h.NumeroResolucion = numeroResolucion.Trim().ToUpperInvariant();

            if (!string.IsNullOrWhiteSpace(pdfClave))
            {
                h.ResolucionPdfClave = pdfClave;
                h.ResolucionPdfNombre = pdfNombre;
                h.ResolucionPdfSha256 = pdfSha256;
            }

            var extraRes = string.IsNullOrWhiteSpace(h.NumeroResolucion) ? "" : $" ({h.NumeroResolucion})";
            var extraPdf = string.IsNullOrWhiteSpace(h.ResolucionPdfNombre) ? "" : $" · PDF: {h.ResolucionPdfNombre}";
            var extraMotivo = string.IsNullOrWhiteSpace(motivo) ? "" : $" · {motivo.Trim()}";

            h.Auditoria.Add(new RegistroAuditoriaDto(
                h.UltimaActualizacion,
                usuario,
                "Emisión de resolución y vigencia",
                $"Resolución emitida{extraRes}; trámite finalizado en estado Habilitada (Lic. {h.NumeroLicencia}){extraPdf}{extraMotivo}."));

            PersistirEntidad(h);
            return true;
        }
    }

    public bool AdjuntarResolucionPdf(
        string id,
        string? numeroResolucion,
        string pdfClave,
        string pdfNombre,
        string pdfSha256,
        string usuario)
    {
        var h = ObtenerEntidad(id);
        if (h is null) return false;

        lock (h.SyncRoot)
        {
            if (!string.IsNullOrWhiteSpace(numeroResolucion))
                h.NumeroResolucion = numeroResolucion.Trim().ToUpperInvariant();

            h.ResolucionPdfClave = pdfClave;
            h.ResolucionPdfNombre = pdfNombre;
            h.ResolucionPdfSha256 = pdfSha256;
            h.UltimaActualizacion = DateTimeOffset.UtcNow;

            h.Auditoria.Add(new RegistroAuditoriaDto(
                h.UltimaActualizacion,
                usuario,
                "Resolución PDF cargada",
                $"Archivo {pdfNombre} cargado (SHA-256: {pdfSha256[..Math.Min(12, pdfSha256.Length)]}…)."));

            PersistirEntidad(h);
            return true;
        }
    }

    public bool RegistrarEnvioResolucion(string id, string correoDestino, string canal, string usuario)
    {
        var h = ObtenerEntidad(id);
        if (h is null) return false;

        lock (h.SyncRoot)
        {
            var ahora = DateTimeOffset.UtcNow;
            h.ResolucionEnviadaEn = ahora;
            h.UltimaActualizacion = ahora;
            h.Auditoria.Add(new RegistroAuditoriaDto(
                ahora,
                usuario,
                "Envío de resolución",
                $"Resolución enviada a {correoDestino} ({canal})."));

            PersistirEntidad(h);
            return true;
        }
    }

    public bool RegistrarImpresionCredencial(string id, string codigoVerificacion, string numeroLicencia, string usuario)
    {
        var h = ObtenerEntidad(id);
        if (h is null)
        {
            return false;
        }

        lock (h.SyncRoot)
        {
            if (h.Estado != EstadoHabilitacion.HABILITADA || string.IsNullOrWhiteSpace(h.NumeroLicencia))
            {
                return false;
            }

            var ahora = DateTimeOffset.UtcNow;
            h.UltimaActualizacion = ahora;
            h.Auditoria.Add(new RegistroAuditoriaDto(
                ahora,
                usuario,
                "Impresión de credencial",
                $"Credencial oficial emitida/impresa (Lic. {numeroLicencia} · VERIF {codigoVerificacion})."));
            PersistirEntidad(h);
            return true;
        }
    }

    private static void AsignarLicenciaArt10SiFalta(HabilitacionInterna h)
    {
        if (!string.IsNullOrWhiteSpace(h.NumeroLicencia))
        {
            return;
        }

        var codigoPartido = ResolverCodigoPartidoAnexoIII(h.Partido);
        var soloDigitos = new string(h.Id.Where(char.IsDigit).ToArray());
        var correlativo = int.TryParse(soloDigitos, out var n) && n is >= 1 and <= 9999 ? n : 1;
        var completo = GeneradorIdentificador.Formatear(codigoPartido, correlativo);
        h.NumeroLicencia = $"{completo[..3]}-{completo[3..]}";
    }

    private static string ResolverCodigoPartidoAnexoIII(string? partido)
    {
        var norm = DetalleExpedienteUi.NormalizarTextoBusqueda(partido);
        return norm switch
        {
            "lanus" => "168",
            "quilmes" => "093",
            "la plata" => "055",
            "vicente lopez" => "123",
            "avellaneda" => "004",
            "almirante brown" => "003",
            "berazategui" => "010",
            "esteban echeverria" => "030",
            "ezeiza" => "130",
            "florencio varela" => "032",
            "la matanza" => "070",
            "lomas de zamora" => "061",
            "moron" => "074",
            "san isidro" => "098",
            "san martin" => "047",
            "tigre" => "109",
            "tres de febrero" => "117",
            _ => "168"
        };
    }

    private static List<HabilitacionInterna> ConstruirDatosIniciales()
    {
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var ahora = DateTimeOffset.UtcNow;

        return
        [
            new HabilitacionInterna
            {
                Id = "hab-0001",
                NumeroExpediente = "G001234/2026",
                TipoTramite = TipoTramite.Renovacion,
                TitularNombre = "Transportes Escolares del Sur S.R.L.",
                CuitCuil = "30-71234567-8",
                DomicilioLegal = "Av. Hipólito Yrigoyen 1450, Lanús",
                CorreoElectronico = "administracion@transportesdelsur.com.ar",
                TipoTitular = TipoTitular.PersonaJuridica,
                Alcance = AlcanceServicio.Intercomunal,
                Partido = "Lanús",
                Convenio = "Convenio Región Metropolitana Sur",
                FechaInicioCiclo = new DateOnly(2026, 3, 2),
                FechaFinCiclo = new DateOnly(2026, 12, 18),
                Estado = EstadoHabilitacion.HABILITADA,
                VencimientoHabilitacion = hoy.AddMonths(8),
                UltimaActualizacion = ahora.AddHours(-3),
                NumeroLicencia = "168-0001",
                FechaEmisionCredencial = ahora.AddHours(-3),
                ConductoresAsignados = ["Gómez, Rubén Darío (DNI 26.412.890 · Lic. D2)"],
                CeladoresAsignados = ["Sosa, Mariela Alejandra (DNI 33.715.204)"],
                ColegiosAsignados = ["ESCUELA PRIMARIA N° 1 DOMINGO F. SARMIENTO", "INSTITUTO SAN JOSÉ"],
                Unidades =
                [
                    new("AF 412 KL", "Mercedes-Benz Sprinter 416", 2022, 19, hoy.AddDays(22), hoy.AddMonths(5), true),
                    new("AG 109 MN", "Iveco Daily 50C17", 2023, 21, hoy.AddMonths(6), hoy.AddMonths(6), true)
                ],
                Checklist = DefinicionChecklist.Select(d => new DocumentoChecklistDto(d.Tipo, d.Inciso, d.Descripcion, true, null)).ToList(),
                Auditoria =
                [
                    new(ahora.AddDays(-12), "mesa.entradas", "Presentar", "Ingreso de documentación completa."),
                    new(ahora.AddDays(-5), "inspector.gomez", "DictamenFavorable", "Verificación técnica y documental aprobada."),
                    new(ahora.AddHours(-3), "direccion.transporte", "Notificar", "Habilitación otorgada y notificada.")
                ]
            },

            new HabilitacionInterna
            {
                Id = "hab-0002",
                NumeroExpediente = "G001235/2026",
                TipoTramite = TipoTramite.Nueva,
                TitularNombre = "Martínez, Carlos Alberto",
                CuitCuil = "20-28456789-3",
                DomicilioLegal = "Calle 12 N° 840, La Plata",
                CorreoElectronico = "cmartinez.escolar@gmail.com",
                TipoTitular = TipoTitular.PersonaFisica,
                Alcance = AlcanceServicio.Comunal,
                Partido = "La Plata",
                FechaInicioCiclo = new DateOnly(2026, 3, 2),
                FechaFinCiclo = new DateOnly(2026, 12, 18),
                Estado = EstadoHabilitacion.OBSERVADA,
                UltimaActualizacion = ahora.AddHours(-6),
                Unidades =
                [
                    new("AE 890 PQ", "Renault Master L3H2", 2021, 15, hoy.AddMonths(4), hoy.AddMonths(3), true)
                ],
                Checklist = DefinicionChecklist.Select(d => new DocumentoChecklistDto(
                    d.Tipo,
                    d.Inciso,
                    d.Descripcion,
                    d.Tipo != TipoDocumento.VtvTransportePasajeros,
                    d.Tipo == TipoDocumento.VtvTransportePasajeros ? "Falta acreditar VTV categoría transporte de pasajeros." : null)).ToList(),
                Auditoria =
                [
                    new(ahora.AddDays(-4), "mesa.entradas", "Presentar", "Presentación inicial del expediente."),
                    new(ahora.AddHours(-6), "inspector.lopez", "Observar", "Se observa inciso h): VTV no corresponde a transporte de pasajeros.")
                ]
            },

            new HabilitacionInterna
            {
                Id = "hab-0003",
                NumeroExpediente = "A000412/2026",
                TipoTramite = TipoTramite.Renovacion,
                TitularNombre = "Cooperativa Escolar Belgrano Ltda.",
                CuitCuil = "30-69876543-1",
                DomicilioLegal = "Av. Cabildo 2100, CABA",
                CorreoElectronico = "contacto@coopbelgrano.org.ar",
                TipoTitular = TipoTitular.PersonaJuridica,
                Alcance = AlcanceServicio.Intercomunal,
                Partido = "Vicente López",
                Convenio = "Convenio Corredor Norte",
                FechaInicioCiclo = new DateOnly(2026, 3, 2),
                FechaFinCiclo = new DateOnly(2026, 12, 18),
                Estado = EstadoHabilitacion.EN_REVISION,
                UltimaActualizacion = ahora.AddDays(-1),
                Unidades =
                [
                    new("AF 991 RT", "Volkswagen Crafter 35", 2022, 18, hoy.AddMonths(7), hoy.AddMonths(7), true)
                ],
                Checklist = DefinicionChecklist.Select(d => new DocumentoChecklistDto(d.Tipo, d.Inciso, d.Descripcion, true, null)).ToList(),
                Auditoria =
                [
                    new(ahora.AddDays(-2), "mesa.entradas", "Presentar", "Trámite presentado."),
                    new(ahora.AddDays(-1), "inspector.gomez", "TomarRevision", "Asignado para control documental art. 4.")
                ]
            },

            new HabilitacionInterna
            {
                Id = "hab-0004",
                NumeroExpediente = "B000891/2026",
                TipoTramite = TipoTramite.Nueva,
                TitularNombre = "Fernández, Laura Beatriz",
                CuitCuil = "27-31987654-5",
                DomicilioLegal = "San Martín 512, Quilmes",
                CorreoElectronico = "laura.fernandez@transporte.ar",
                TipoTitular = TipoTitular.PersonaFisica,
                Alcance = AlcanceServicio.Comunal,
                Partido = "Quilmes",
                FechaInicioCiclo = new DateOnly(2026, 3, 2),
                FechaFinCiclo = new DateOnly(2026, 12, 18),
                Estado = EstadoHabilitacion.PRESENTADA,
                UltimaActualizacion = ahora.AddMinutes(-45),
                Unidades =
                [
                    new("AG 204 XY", "Ford Transit Minibús", 2023, 17, hoy.AddMonths(9), hoy.AddMonths(9), true)
                ],
                Checklist = DefinicionChecklist.Select(d => new DocumentoChecklistDto(d.Tipo, d.Inciso, d.Descripcion, d.Tipo != TipoDocumento.Tasas, null)).ToList(),
                Auditoria =
                [
                    new(ahora.AddMinutes(-45), "mesa.entradas", "Presentar", "Solicitud ingresada por ventanilla digital.")
                ]
            }
        ];
    }

    private sealed class HabilitacionInterna
    {
        [JsonIgnore]
        public object SyncRoot { get; } = new();
        public string Id { get; init; } = string.Empty;
        public string NumeroExpediente { get; init; } = string.Empty;
        public TipoTramite TipoTramite { get; init; }
        public string TitularNombre { get; init; } = string.Empty;
        public string CuitCuil { get; init; } = string.Empty;
        public string DomicilioLegal { get; init; } = string.Empty;
        public string CorreoElectronico { get; init; } = string.Empty;
        public TipoTitular TipoTitular { get; init; }
        public AlcanceServicio Alcance { get; init; }
        public string? Partido { get; init; }
        public string? Convenio { get; init; }
        public DateOnly? FechaInicioCiclo { get; init; }
        public DateOnly? FechaFinCiclo { get; init; }
        public EstadoHabilitacion Estado { get; set; }
        public DateOnly? VencimientoHabilitacion { get; set; }
        public DateTimeOffset UltimaActualizacion { get; set; }
        public string? NumeroLicencia { get; set; }
        public DateTimeOffset? FechaEmisionCredencial { get; set; }
        public string? NumeroResolucion { get; set; }
        public string? ResolucionPdfClave { get; set; }
        public string? ResolucionPdfNombre { get; set; }
        public string? ResolucionPdfSha256 { get; set; }
        public DateTimeOffset? ResolucionEnviadaEn { get; set; }
        public string? ConductorAsignado { get; set; }
        public string? CeladorAsignado { get; set; }
        public string? ColegioAsignado { get; set; }
        public List<string> ConductoresAsignados { get; init; } = [];
        public List<string> CeladoresAsignados { get; init; } = [];
        public List<string> ColegiosAsignados { get; init; } = [];
        public List<UnidadVehiculoDto> Unidades { get; init; } = [];
        public List<DocumentoChecklistDto> Checklist { get; init; } = [];
        public List<RegistroAuditoriaDto> Auditoria { get; init; } = [];
    }
}
