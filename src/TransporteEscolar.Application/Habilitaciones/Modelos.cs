using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Application.Habilitaciones;

public sealed class Habilitacion
{
    public Guid Id { get; set; }
    public string Identificador { get; set; } = string.Empty;
    public string NumeroExpediente { get; set; } = string.Empty;
    public string TipoTramite { get; set; } = "Nueva";
    public string CodigoPartido { get; set; } = string.Empty;
    public TipoTitular TipoTitular { get; set; }
    public AlcanceServicio Alcance { get; set; }
    public string NombreTitular { get; set; } = string.Empty;
    public string CuitDni { get; set; } = string.Empty;
    public EstadoHabilitacion Estado { get; set; } = EstadoHabilitacion.BORRADOR;
    public int Version { get; set; } = 1;
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;
    public DateOnly? FechaVencimiento { get; set; }

    public List<Vehiculo> Vehiculos { get; set; } = [];
    public List<DocumentoHabilitacion> Documentos { get; set; } = [];
}

public sealed class Vehiculo
{
    public Guid Id { get; set; }
    public Guid HabilitacionId { get; set; }
    public string Dominio { get; set; } = string.Empty;
    public int Asientos { get; set; }
    public int AnioInscripcion { get; set; }
    public bool EsRenovacionComunalConExcepcion { get; set; }
}

public sealed class DocumentoHabilitacion
{
    public Guid Id { get; set; }
    public Guid HabilitacionId { get; set; }
    public TipoDocumento Tipo { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string RutaAlmacenamiento { get; set; } = string.Empty;
    public string HashSha256 { get; set; } = string.Empty;
    public DateTimeOffset FechaCarga { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class RegistroAuditoria
{
    public Guid Id { get; set; }
    public Guid HabilitacionId { get; set; }
    public EstadoHabilitacion EstadoAnterior { get; set; }
    public EstadoHabilitacion EstadoNuevo { get; set; }
    public AccionHabilitacion Accion { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string? Observacion { get; set; }
    public DateTimeOffset FechaUtc { get; set; } = DateTimeOffset.UtcNow;
}
