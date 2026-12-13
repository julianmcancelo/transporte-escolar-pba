using System.Net;
using System.Text;
using QRCoder;

namespace TransporteEscolar.Web.Services;

public interface IQrVerificacionService
{
    string GenerarSvg(string contenido, string etiquetaAccesible);
}

public sealed class QrVerificacionService : IQrVerificacionService
{
    public string GenerarSvg(string contenido, string etiquetaAccesible)
    {
        var texto = string.IsNullOrWhiteSpace(contenido) ? "VERIFICACION" : contenido.Trim();
        var etiqueta = string.IsNullOrWhiteSpace(etiquetaAccesible)
            ? "Código QR de verificación"
            : etiquetaAccesible.Trim();

        using var generator = new QRCodeGenerator();
        using var qrData = generator.CreateQrCode(texto, QRCodeGenerator.ECCLevel.M);
        var matrix = qrData.ModuleMatrix;
        var n = matrix.Count;

        var path = new StringBuilder(n * n * 4);
        for (var r = 0; r < n; r++)
        {
            var fila = matrix[r];
            for (var c = 0; c < n; c++)
            {
                if (fila[c])
                {
                    path.Append('M').Append(c).Append(',').Append(r).Append("h1v1h-1z");
                }
            }
        }

        return $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {n} {n}\" role=\"img\" aria-label=\"{WebUtility.HtmlEncode(etiqueta)}\" class=\"cred-qr__svg\" shape-rendering=\"crispEdges\"><rect width=\"{n}\" height=\"{n}\" fill=\"#FFFFFF\" /><path d=\"{path}\" fill=\"#1B2328\" /></svg>";
    }
}
