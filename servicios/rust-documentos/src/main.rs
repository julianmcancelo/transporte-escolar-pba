use axum::{
    body::Bytes,
    extract::{DefaultBodyLimit, Path, Request, State},
    http::{HeaderMap, StatusCode},
    middleware::{self, Next},
    response::{IntoResponse, Response},
    routing::{get, post},
    Json, Router,
};
use hmac::{Hmac, Mac};
use printpdf::{BuiltinFont, Mm, PdfDocument};
use serde::{Deserialize, Serialize};
use sha2::{Digest, Sha256};
use std::{
    collections::HashMap,
    io::BufWriter,
    net::SocketAddr,
    sync::{Arc, RwLock},
};

type HmacSha256 = Hmac<Sha256>;

const MAX_DOCUMENTO_BYTES: usize = 10 * 1024 * 1024; // 10 MB

#[derive(Clone)]
struct AppState {
    servicio_token: String,
    hmac_secret: Vec<u8>,
    resoluciones: Arc<RwLock<HashMap<String, ResolucionRegistrada>>>,
}

#[derive(Clone, Serialize)]
struct ResolucionRegistrada {
    codigo: String,
    numero_resolucion: String,
    numero_habilitacion: String,
    hmac_sha256: String,
}

#[derive(Serialize)]
struct SaludResponse {
    estado: &'static str,
    servicio: &'static str,
}

#[derive(Serialize)]
struct ValidarDocumentoResponse {
    valido: bool,
    tipo: &'static str,
    tamano_bytes: usize,
    sha256: String,
}

#[derive(Deserialize)]
struct CrearResolucionRequest {
    numero_resolucion: String,
    numero_habilitacion: String,
    titular: String,
    dominio: String,
    fecha_emision: String,
    fecha_vencimiento: String,
}

#[derive(Serialize)]
struct CrearResolucionResponse {
    codigo_verificacion: String,
    hmac_sha256: String,
    tamano_bytes: usize,
    pdf_hex: String,
}

#[derive(Serialize)]
struct VerificarCodigoResponse {
    valido: bool,
    codigo: String,
    numero_resolucion: Option<String>,
    numero_habilitacion: Option<String>,
}

#[derive(Serialize)]
struct ErrorResponse {
    error: String,
}

fn detectar_tipo_magic_bytes(data: &[u8]) -> Option<&'static str> {
    if data.starts_with(b"%PDF-") {
        Some("application/pdf")
    } else if data.len() >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF {
        Some("image/jpeg")
    } else if data.starts_with(&[0x89, b'P', b'N', b'G', 0x0D, 0x0A, 0x1A, 0x0A]) {
        Some("image/png")
    } else {
        None
    }
}

fn calcular_sha256_hex(data: &[u8]) -> String {
    let mut hasher = Sha256::new();
    hasher.update(data);
    hex::encode(hasher.finalize())
}

fn calcular_hmac_hex(secret: &[u8], mensaje: &str) -> String {
    let mut mac = HmacSha256::new_from_slice(secret).expect("HMAC acepta cualquier longitud");
    mac.update(mensaje.as_bytes());
    hex::encode(mac.finalize().into_bytes())
}

fn generar_pdf_resolucion(req: &CrearResolucionRequest, codigo: &str, firma: &str) -> Result<Vec<u8>, String> {
    let (doc, page1, layer1) = PdfDocument::new(
        format!("Resolución {}", req.numero_resolucion),
        Mm(210.0),
        Mm(297.0),
        "Capa 1",
    );
    let layer = doc.get_page(page1).get_layer(layer1);
    let font = doc
        .add_builtin_font(BuiltinFont::Helvetica)
        .map_err(|e| format!("error cargando fuente PDF: {e}"))?;

    let lineas = [
        format!("RESOLUCION DE HABILITACION: {}", req.numero_resolucion),
        format!("Habilitacion Nro: {}", req.numero_habilitacion),
        format!("Titular: {}", req.titular),
        format!("Dominio Vehiculo: {}", req.dominio),
        format!("Fecha Emision: {}", req.fecha_emision),
        format!("Fecha Vencimiento: {}", req.fecha_vencimiento),
        format!("Codigo Verificacion: {}", codigo),
        format!("Firma HMAC-SHA256: {}", firma),
    ];

    let mut y = 270.0_f32;
    for linea in lineas {
        layer.use_text(linea, 11.0, Mm(20.0), Mm(y), &font);
        y -= 10.0;
    }

    let mut buf = BufWriter::new(Vec::new());
    doc.save(&mut buf)
        .map_err(|e| format!("error serializando PDF: {e}"))?;
    buf.into_inner()
        .map_err(|e| format!("error extrayendo bytes PDF: {e}"))
}

fn comparar_tiempo_constante(a: &[u8], b: &[u8]) -> bool {
    if a.len() != b.len() {
        return false;
    }
    let mut diff: u8 = 0;
    for (&x, &y) in a.iter().zip(b.iter()) {
        diff |= x ^ y;
    }
    diff == 0
}

async fn autenticar_servicio(
    State(state): State<AppState>,
    headers: HeaderMap,
    request: Request,
    next: Next,
) -> Response {
    let token = headers
        .get("X-Servicio-Token")
        .and_then(|v| v.to_str().ok());

    match token {
        Some(t) if comparar_tiempo_constante(t.as_bytes(), state.servicio_token.as_bytes()) => {
            next.run(request).await
        }
        _ => (
            StatusCode::UNAUTHORIZED,
            Json(ErrorResponse {
                error: "X-Servicio-Token inválido o ausente".to_string(),
            }),
        )
            .into_response(),
    }
}

async fn salud() -> Json<SaludResponse> {
    Json(SaludResponse {
        estado: "ok",
        servicio: "rust-documentos",
    })
}

async fn validar_documento(body: Bytes) -> Response {
    if body.is_empty() {
        return (
            StatusCode::BAD_REQUEST,
            Json(ErrorResponse {
                error: "El documento está vacío".to_string(),
            }),
        )
            .into_response();
    }
    if body.len() > MAX_DOCUMENTO_BYTES {
        return (
            StatusCode::PAYLOAD_TOO_LARGE,
            Json(ErrorResponse {
                error: "El documento supera el máximo permitido de 10 MB".to_string(),
            }),
        )
            .into_response();
    }

    let Some(tipo) = detectar_tipo_magic_bytes(&body) else {
        return (
            StatusCode::UNSUPPORTED_MEDIA_TYPE,
            Json(ErrorResponse {
                error: "Formato no soportado; solo se admite PDF, JPEG o PNG".to_string(),
            }),
        )
            .into_response();
    };

    let sha256 = calcular_sha256_hex(&body);
    (
        StatusCode::OK,
        Json(ValidarDocumentoResponse {
            valido: true,
            tipo,
            tamano_bytes: body.len(),
            sha256,
        }),
    )
        .into_response()
}

async fn crear_resolucion(
    State(state): State<AppState>,
    Json(req): Json<CrearResolucionRequest>,
) -> Response {
    let canonico = format!(
        "{}|{}|{}|{}|{}|{}",
        req.numero_resolucion,
        req.numero_habilitacion,
        req.titular,
        req.dominio,
        req.fecha_emision,
        req.fecha_vencimiento
    );
    let hmac_hex = calcular_hmac_hex(&state.hmac_secret, &canonico);
    let codigo = hmac_hex[..16].to_uppercase();

    let pdf_bytes = match generar_pdf_resolucion(&req, &codigo, &hmac_hex) {
        Ok(b) => b,
        Err(err) => {
            return (
                StatusCode::INTERNAL_SERVER_ERROR,
                Json(ErrorResponse { error: err }),
            )
                .into_response();
        }
    };

    if let Ok(mut guard) = state.resoluciones.write() {
        guard.insert(
            codigo.clone(),
            ResolucionRegistrada {
                codigo: codigo.clone(),
                numero_resolucion: req.numero_resolucion,
                numero_habilitacion: req.numero_habilitacion,
                hmac_sha256: hmac_hex.clone(),
            },
        );
    }

    (
        StatusCode::CREATED,
        Json(CrearResolucionResponse {
            codigo_verificacion: codigo,
            hmac_sha256: hmac_hex,
            tamano_bytes: pdf_bytes.len(),
            pdf_hex: hex::encode(pdf_bytes),
        }),
    )
        .into_response()
}

async fn verificar_codigo(
    State(state): State<AppState>,
    Path(codigo): Path<String>,
) -> Response {
    let codigo_norm = codigo.trim().to_uppercase();
    if let Ok(guard) = state.resoluciones.read() {
        if let Some(res) = guard.get(&codigo_norm) {
            return (
                StatusCode::OK,
                Json(VerificarCodigoResponse {
                    valido: true,
                    codigo: res.codigo.clone(),
                    numero_resolucion: Some(res.numero_resolucion.clone()),
                    numero_habilitacion: Some(res.numero_habilitacion.clone()),
                }),
            )
                .into_response();
        }
    }

    (
        StatusCode::NOT_FOUND,
        Json(VerificarCodigoResponse {
            valido: false,
            codigo: codigo_norm,
            numero_resolucion: None,
            numero_habilitacion: None,
        }),
    )
        .into_response()
}

fn build_router(state: AppState) -> Router {
    let protegidas = Router::new()
        .route("/v1/documentos/validar", post(validar_documento))
        .route("/v1/resoluciones", post(crear_resolucion))
        .route("/v1/verificar/{codigo}", get(verificar_codigo))
        .layer(DefaultBodyLimit::max(MAX_DOCUMENTO_BYTES + 1024))
        .route_layer(middleware::from_fn_with_state(
            state.clone(),
            autenticar_servicio,
        ));

    Router::new()
        .route("/salud", get(salud))
        .merge(protegidas)
        .with_state(state)
}

#[tokio::main]
async fn main() {
    let servicio_token = std::env::var("SERVICIO_TOKEN")
        .expect("SERVICIO_TOKEN es obligatoria para iniciar rust-documentos");
    let hmac_secret = std::env::var("HMAC_SECRET")
        .expect("HMAC_SECRET es obligatoria para iniciar rust-documentos")
        .into_bytes();
    let puerto: u16 = std::env::var("PUERTO")
        .ok()
        .and_then(|p| p.parse().ok())
        .unwrap_or(8081);

    let state = AppState {
        servicio_token,
        hmac_secret,
        resoluciones: Arc::new(RwLock::new(HashMap::new())),
    };

    let app = build_router(state);
    let addr = SocketAddr::from(([0, 0, 0, 0], puerto));
    let listener = tokio::net::TcpListener::bind(addr)
        .await
        .expect("no se pudo enlazar el puerto TCP");
    axum::serve(listener, app)
        .await
        .expect("error ejecutando servidor HTTP");
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn detecta_magic_bytes_validos_e_invalidos() {
        assert_eq!(detectar_tipo_magic_bytes(b"%PDF-1.7\n"), Some("application/pdf"));
        assert_eq!(
            detectar_tipo_magic_bytes(&[0xFF, 0xD8, 0xFF, 0xE0]),
            Some("image/jpeg")
        );
        assert_eq!(
            detectar_tipo_magic_bytes(&[0x89, b'P', b'N', b'G', 0x0D, 0x0A, 0x1A, 0x0A, 0x00]),
            Some("image/png")
        );
        assert_eq!(detectar_tipo_magic_bytes(b"<html></html>"), None);
    }

    #[test]
    fn calcula_sha256_y_hmac_deterministas() {
        let hash = calcular_sha256_hex(b"transporte-escolar");
        assert_eq!(hash.len(), 64);

        let hmac1 = calcular_hmac_hex(b"secreto", "RES-1|HAB-1");
        let hmac2 = calcular_hmac_hex(b"secreto", "RES-1|HAB-1");
        assert_eq!(hmac1, hmac2);
        assert_eq!(hmac1.len(), 64);
    }

    #[test]
    fn genera_pdf_resolucion_con_cabecera_pdf() {
        let req = CrearResolucionRequest {
            numero_resolucion: "RES-2026-01".to_string(),
            numero_habilitacion: "HAB-2026-0001".to_string(),
            titular: "Juan Perez".to_string(),
            dominio: "AB123CD".to_string(),
            fecha_emision: "2026-01-10".to_string(),
            fecha_vencimiento: "2027-01-10".to_string(),
        };
        let pdf = generar_pdf_resolucion(&req, "ABCDEF1234567890", "firma").unwrap();
        assert!(pdf.starts_with(b"%PDF-"));
    }
}
