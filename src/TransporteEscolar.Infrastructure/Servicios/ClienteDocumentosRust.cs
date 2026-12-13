using System.Net.Http.Headers;
using System.Net.Http.Json;
using TransporteEscolar.Application.Interfaces;

namespace TransporteEscolar.Infrastructure.Servicios;

public sealed class ClienteDocumentosRustOptions
{
    public string TokenServicio { get; set; } = string.Empty;
}

/// <summary>
/// Cliente HTTP tipado para el microservicio de documentos en Rust.
/// </summary>
public sealed class ClienteDocumentosRust : IServicioDocumentos
{
    private const string HeaderTokenServicio = "X-Servicio-Token";
    private readonly HttpClient _httpClient;

    public ClienteDocumentosRust(HttpClient httpClient, ClienteDocumentosRustOptions? opciones = null)
    {
        _httpClient = httpClient;

        if (!string.IsNullOrWhiteSpace(opciones?.TokenServicio) &&
            !_httpClient.DefaultRequestHeaders.Contains(HeaderTokenServicio))
        {
            _httpClient.DefaultRequestHeaders.Add(HeaderTokenServicio, opciones.TokenServicio);
        }
    }

    public async Task<ResultadoCargaDocumento> CargarAsync(
        SolicitudCargaDocumento solicitud,
        CancellationToken ct = default)
    {
        using var contenidoMultipart = new MultipartFormDataContent();
        using var contenidoStream = new StreamContent(solicitud.Contenido);
        contenidoStream.Headers.ContentType = new MediaTypeHeaderValue(solicitud.TipoContenido);

        contenidoMultipart.Add(contenidoStream, "archivo", solicitud.NombreArchivo);
        contenidoMultipart.Add(new StringContent(solicitud.HabilitacionId.ToString()), "habilitacion_id");

        using var respuesta = await _httpClient.PostAsync("/api/documentos", contenidoMultipart, ct);
        respuesta.EnsureSuccessStatusCode();

        var dto = await respuesta.Content.ReadFromJsonAsync<RespuestaCargaRust>(ct)
            ?? throw new InvalidOperationException("El servicio de documentos devolvió una respuesta vacía.");

        return new ResultadoCargaDocumento(dto.RutaAlmacenamiento, dto.HashSha256);
    }

    public async Task<Stream> DescargarAsync(string rutaAlmacenamiento, CancellationToken ct = default)
    {
        var rutaCodificada = Uri.EscapeDataString(rutaAlmacenamiento);
        var respuesta = await _httpClient.GetAsync($"/api/documentos?ruta={rutaCodificada}", HttpCompletionOption.ResponseHeadersRead, ct);
        respuesta.EnsureSuccessStatusCode();
        return await respuesta.Content.ReadAsStreamAsync(ct);
    }

    private sealed record RespuestaCargaRust(string RutaAlmacenamiento, string HashSha256);
}
