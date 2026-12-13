using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace TransporteEscolar.Web.Persistence;

public sealed class DynamoDbDataProtectionXmlRepository : IXmlRepository
{
    private readonly ITransporteDynamoStore _store;

    public DynamoDbDataProtectionXmlRepository(ITransporteDynamoStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public IReadOnlyCollection<XElement> GetAllElements()
    {
        var xmls = _store.ListarXmlClavesProteccion();
        var elementos = new List<XElement>(xmls.Count);
        foreach (var xml in xmls)
        {
            elementos.Add(XElement.Parse(xml));
        }

        return elementos;
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        ArgumentNullException.ThrowIfNull(element);
        var xml = element.ToString(SaveOptions.DisableFormatting);
        _store.GuardarXmlClaveProteccion(friendlyName, xml);
    }
}
