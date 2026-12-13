namespace TransporteEscolar.Domain.Habilitaciones;

/// <summary>
/// Entidad de dominio que representa un vehículo afectado al servicio de transporte escolar.
/// </summary>
public sealed class Vehiculo
{
    public Guid Id { get; }
    public string Dominio { get; }
    public int Asientos { get; }
    public int AnioInscripcion { get; }

    public Vehiculo(Guid id, string dominio, int asientos, int anioInscripcion)
    {
        ReglasVehiculo.ValidarDatosBasicos(dominio, asientos, anioInscripcion);

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Dominio = dominio.Trim().ToUpperInvariant();
        Asientos = asientos;
        AnioInscripcion = anioInscripcion;
    }
}
