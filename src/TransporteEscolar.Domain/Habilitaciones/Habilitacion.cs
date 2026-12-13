namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Agregado raíz que modela el trámite y vigencia de una habilitación de transporte escolar (Res. 122/2018).
/// </summary>
public sealed class Habilitacion
{
    private readonly List<Vehiculo> _vehiculos = [];
    private readonly List<Documento> _documentos = [];
    private readonly List<Observacion> _observaciones = [];
    private readonly List<EventoAuditoria> _eventosAuditoria = [];

    public Guid Id { get; }
    public string CodigoPartido { get; }
    public string NumeroExpediente { get; }
    public string? NumeroIdentificador { get; private set; }
    public TipoTitular TipoTitular { get; }
    public string TitularNombre { get; }
    public string TitularDocumento { get; }
    public AlcanceServicio Alcance { get; }
    public TipoTramite TipoTramite { get; }
    public EstadoHabilitacion Estado { get; private set; }
    public int Version { get; private set; }
    public DateOnly? FechaOtorgamiento { get; private set; }
    public DateOnly? FechaVencimiento { get; private set; }
    public DateTimeOffset FechaCreacionUtc { get; }

    public IReadOnlyCollection<Vehiculo> Vehiculos => _vehiculos.AsReadOnly();
    public IReadOnlyCollection<Documento> Documentos => _documentos.AsReadOnly();
    public IReadOnlyCollection<Observacion> Observaciones => _observaciones.AsReadOnly();
    public IReadOnlyCollection<EventoAuditoria> EventosAuditoria => _eventosAuditoria.AsReadOnly();

    public Habilitacion(
        Guid id,
        string codigoPartido,
        TipoTitular tipoTitular,
        string titularNombre,
        string titularDocumento,
        AlcanceServicio alcance,
        string usuarioId,
        string numeroExpediente,
        TipoTramite tipoTramite = TipoTramite.Nueva,
        DateTimeOffset? fechaCreacionUtc = null)
    {
        if (string.IsNullOrWhiteSpace(codigoPartido) || codigoPartido.Length != 3 || !codigoPartido.All(char.IsDigit))
        {
            throw new ReglasDominioException(
                "PARTIDO_INVALIDO",
                "El código de partido debe tener exactamente 3 dígitos numéricos.",
                "Res. 122/2018, Anexo III, art. 2");
        }

        if (string.IsNullOrWhiteSpace(titularNombre))
        {
            throw new ReglasDominioException(
                "TITULAR_NOMBRE_INVALIDO",
                "El nombre o razón social del titular es obligatorio.",
                "Res. 122/2018, Anexo I, art. 4");
        }

        if (string.IsNullOrWhiteSpace(titularDocumento))
        {
            throw new ReglasDominioException(
                "TITULAR_DOCUMENTO_INVALIDO",
                "El DNI o CUIT del titular es obligatorio.",
                "Res. 122/2018, Anexo I, art. 4");
        }

        if (string.IsNullOrWhiteSpace(usuarioId))
        {
            throw new ReglasDominioException(
                "USUARIO_INVALIDO",
                "El identificador del usuario es obligatorio.",
                "Res. 122/2018 - Auditoría");
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        CodigoPartido = codigoPartido;
        NumeroExpediente = ReglasExpediente.Validar(numeroExpediente);
        TipoTitular = tipoTitular;
        TitularNombre = titularNombre.Trim();
        TitularDocumento = titularDocumento.Trim();
        Alcance = alcance;
        TipoTramite = tipoTramite;
        Estado = EstadoHabilitacion.BORRADOR;
        Version = 1;
        FechaCreacionUtc = fechaCreacionUtc ?? DateTimeOffset.UtcNow;

        RegistrarEvento("HABILITACION_CREADA", null, Estado, null, usuarioId, "Inicio de trámite en borrador", FechaCreacionUtc);
    }

    public Documento AgregarDocumento(
        TipoDocumento tipo,
        string nombreArchivo,
        string referenciaAlmacenamiento,
        string usuarioId,
        DateTimeOffset? fechaUtc = null)
    {
        ValidarEdicionPermitida();

        var ahora = fechaUtc ?? DateTimeOffset.UtcNow;
        var existente = _documentos.FirstOrDefault(d => d.Tipo == tipo);
        if (existente is not null)
        {
            _documentos.Remove(existente);
        }

        var documento = new Documento(Guid.NewGuid(), tipo, nombreArchivo, referenciaAlmacenamiento, ahora);
        _documentos.Add(documento);
        Version++;

        RegistrarEvento("DOCUMENTO_CARGADO", Estado, Estado, null, usuarioId, $"Documento {tipo}: {documento.NombreArchivo}", ahora);
        return documento;
    }

    public Vehiculo AgregarVehiculo(
        string dominio,
        int asientos,
        int anioInscripcion,
        int anioEvaluacion,
        string usuarioId,
        bool esRenovacionComunalConExcepcion = false,
        int? vidaUtilExcepcionParametrizada = null,
        DateTimeOffset? fechaUtc = null)
    {
        ValidarEdicionPermitida();

        ReglasVehiculo.ValidarCupo(TipoTitular, _vehiculos.Count);
        ReglasVehiculo.ValidarDatosBasicos(dominio, asientos, anioInscripcion);
        ReglasVehiculo.ValidarAntiguedad(
            anioInscripcion,
            anioEvaluacion,
            esRenovacionComunalConExcepcion,
            vidaUtilExcepcionParametrizada);

        var dominioNormalizado = dominio.Trim().ToUpperInvariant();
        if (_vehiculos.Any(v => v.Dominio == dominioNormalizado))
        {
            throw new ReglasDominioException(
                "DOMINIO_DUPLICADO",
                $"La unidad con dominio {dominioNormalizado} ya se encuentra registrada en el trámite.",
                "Res. 122/2018, Anexo I");
        }

        var ahora = fechaUtc ?? DateTimeOffset.UtcNow;
        var vehiculo = new Vehiculo(Guid.NewGuid(), dominioNormalizado, asientos, anioInscripcion);
        _vehiculos.Add(vehiculo);
        Version++;

        RegistrarEvento("VEHICULO_AGREGADO", Estado, Estado, null, usuarioId, $"Unidad {vehiculo.Dominio} ({vehiculo.Asientos} asientos)", ahora);
        return vehiculo;
    }

    public void AsignarIdentificador(int correlativo, string usuarioId, DateTimeOffset? fechaUtc = null)
    {
        var identificador = GeneradorIdentificador.Formatear(CodigoPartido, correlativo);
        NumeroIdentificador = identificador;
        Version++;

        RegistrarEvento(
            "IDENTIFICADOR_ASIGNADO",
            Estado,
            Estado,
            null,
            usuarioId,
            $"Identificador asignado: {identificador}",
            fechaUtc ?? DateTimeOffset.UtcNow);
    }

    public void AplicarAccion(
        AccionHabilitacion accion,
        string usuarioId,
        string? detalle = null,
        DateOnly? fechaOtorgamiento = null,
        DateOnly? cicloInicio = null,
        DateOnly? cicloInicioSiguiente = null,
        DateTimeOffset? fechaUtc = null)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
        {
            throw new ReglasDominioException(
                "USUARIO_INVALIDO",
                "El identificador del usuario es obligatorio.",
                "Res. 122/2018 - Auditoría");
        }

        if (accion == AccionHabilitacion.Presentar)
        {
            ReglasPresentacion.ValidarParaPresentar(_documentos.Select(d => d.Tipo), _vehiculos.Count);
        }

        var ahora = fechaUtc ?? DateTimeOffset.UtcNow;
        if (accion == AccionHabilitacion.Observar)
        {
            var observacion = new Observacion(Guid.NewGuid(), detalle ?? string.Empty, usuarioId, ahora);
            _observaciones.Add(observacion);
        }

        var estadoAnterior = Estado;
        var nuevoEstado = TransicionEstado.Aplicar(estadoAnterior, accion);

        if (nuevoEstado == EstadoHabilitacion.HABILITADA
            && fechaOtorgamiento.HasValue
            && cicloInicio.HasValue
            && cicloInicioSiguiente.HasValue)
        {
            FechaOtorgamiento = fechaOtorgamiento.Value;
            FechaVencimiento = ReglasVigencia.CalcularVencimiento(
                fechaOtorgamiento.Value,
                cicloInicio.Value,
                cicloInicioSiguiente.Value);
        }

        Estado = nuevoEstado;
        Version++;

        RegistrarEvento("TRANSICION_ESTADO", estadoAnterior, nuevoEstado, accion, usuarioId, detalle, ahora);
    }

    private void ValidarEdicionPermitida()
    {
        if (Estado is not (EstadoHabilitacion.BORRADOR or EstadoHabilitacion.OBSERVADA))
        {
            throw new ReglasDominioException(
                "EDICION_NO_PERMITIDA",
                $"No se pueden modificar vehículos ni documentos en estado {Estado}.",
                "Res. 122/2018 - Flujo de trámite");
        }
    }

    private void RegistrarEvento(
        string tipoEvento,
        EstadoHabilitacion? estadoAnterior,
        EstadoHabilitacion estadoNuevo,
        AccionHabilitacion? accion,
        string usuarioId,
        string? detalle,
        DateTimeOffset fechaUtc)
    {
        _eventosAuditoria.Add(new EventoAuditoria(
            Guid.NewGuid(),
            tipoEvento,
            estadoAnterior,
            estadoNuevo,
            accion,
            usuarioId,
            detalle,
            fechaUtc));
    }
}
