namespace TransporteEscolar.Domain.Habilitaciones;

public sealed class ReglasDominioException : Exception
{
    public string Codigo { get; }
    public string ArticuloNormativo { get; }

    public ReglasDominioException(string codigo, string mensaje, string articuloNormativo)
        : base(mensaje)
    {
        Codigo = codigo;
        ArticuloNormativo = articuloNormativo;
    }
}
