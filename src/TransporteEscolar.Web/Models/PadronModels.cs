using TransporteEscolar.Domain.Habilitaciones;

namespace TransporteEscolar.Web.Models;

public enum RolPadron
{
    Titular = 1,
    Conductor = 2,
    Celador = 3
}

public sealed record PersonaPadronDto(
    string Id,
    string PrimerNombre,
    string? SegundoNombre,
    string Apellido,
    string Dni,
    string CuitCuil,
    TipoTitular TipoTitular,
    RolPadron Rol,
    DateOnly? FechaNacimiento,
    string DomicilioLegal,
    string Localidad,
    string Partido,
    string CorreoElectronico,
    string? Telefono,
    string? LicenciaCategoria,
    DateOnly? VencimientoLicencia,
    bool LibretaSanitariaVigente,
    bool AntecedentesPenalesOk,
    int UnidadesHabilitadasActuales)
{
    public string NombreCompleto => string.IsNullOrWhiteSpace(SegundoNombre)
        ? $"{Apellido}, {PrimerNombre}".Trim(' ', ',')
        : $"{Apellido}, {PrimerNombre} {SegundoNombre}".Trim(' ', ',');
}

public sealed record VehiculoPadronDto(
    string Id,
    string Dominio,
    string Marca,
    string Modelo,
    int AnioInscripcion,
    string? NumeroChasis,
    string? NumeroMotor,
    int CapacidadAsientos,
    DateOnly VencimientoVtv,
    string? CompaniaSeguro,
    string? NumeroPoliza,
    DateOnly VencimientoPoliza,
    DateOnly VencimientoDesinfeccion,
    string? TitularId,
    string? TitularNombre,
    bool Activo,
    string Partido = "Lanús")
{
    public string MarcaModelo => $"{Marca} {Modelo}".Trim();
}

public sealed record ColegioPadronDto(
    string Id,
    string Cue,
    string Nombre,
    string Nivel,
    string Direccion,
    string Localidad,
    string Partido,
    string? Telefono,
    double Latitud,
    double Longitud,
    string Gestion = "Estatal",
    string? Turno = null);

public sealed record ResultadoBusquedaPersonaDto(
    PersonaPadronDto Persona,
    int UnidadesHabilitadasActuales,
    int? CupoMaximo,
    bool PuedeAgregarUnidad);

public sealed record CrearPersonaPadronInput(
    string PrimerNombre,
    string? SegundoNombre,
    string Apellido,
    string Dni,
    string CuitCuil,
    TipoTitular TipoTitular,
    RolPadron Rol,
    DateOnly? FechaNacimiento,
    string DomicilioLegal,
    string Localidad,
    string Partido,
    string CorreoElectronico,
    string? Telefono = null,
    string? LicenciaCategoria = null,
    DateOnly? VencimientoLicencia = null,
    bool LibretaSanitariaVigente = true,
    bool AntecedentesPenalesOk = true);

public sealed record CrearVehiculoPadronInput(
    string Dominio,
    string Marca,
    string Modelo,
    int AnioInscripcion,
    string? NumeroChasis,
    string? NumeroMotor,
    int CapacidadAsientos,
    DateOnly VencimientoVtv,
    string? CompaniaSeguro,
    string? NumeroPoliza,
    DateOnly VencimientoPoliza,
    DateOnly VencimientoDesinfeccion,
    string? TitularId = null,
    bool EsRenovacionComunalConExcepcion = false,
    string Partido = "Lanús");

public sealed record CrearColegioPadronInput(
    string Cue,
    string Nombre,
    string Nivel,
    string Direccion,
    string Localidad,
    string Partido,
    string? Telefono,
    double Latitud,
    double Longitud,
    string Gestion = "Estatal",
    string? Turno = null);
