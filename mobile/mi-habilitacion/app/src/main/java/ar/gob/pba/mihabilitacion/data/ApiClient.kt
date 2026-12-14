package ar.gob.pba.mihabilitacion.data

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import org.json.JSONArray
import org.json.JSONObject
import java.io.BufferedReader
import java.io.InputStreamReader
import java.io.OutputStreamWriter
import java.net.HttpURLConnection
import java.net.URL

class ApiClient(private val baseUrlProvider: () -> String) {

    private val baseUrl: String
        get() = baseUrlProvider().trimEnd('/')

    suspend fun solicitarCodigoOtp(dniCuit: String): Result<OtpSolicitarResponse> =
        withContext(Dispatchers.IO) {
            val payload = JSONObject().put("dniCuit", dniCuit.trim()).toString()
            ejecutarPost("/api/v1/auth/otp/solicitar", payload) { body ->
                val json = JSONObject(body)
                OtpSolicitarResponse(
                    cuitCuil = json.optString("cuitCuil", dniCuit.trim()),
                    correoEnmascarado = json.optString("correoEnmascarado", "***"),
                    mensaje = json.optString("mensaje", "Te enviamos un código de 6 dígitos por correo.")
                )
            }
        }

    suspend fun verificarCodigoOtp(dniCuit: String, codigo: String): Result<SesionContribuyente> =
        withContext(Dispatchers.IO) {
            val payload = JSONObject()
                .put("dniCuit", dniCuit.trim())
                .put("codigo", codigo.trim())
                .toString()
            ejecutarPost("/api/v1/auth/otp/verificar", payload) { body ->
                parsearSesion(JSONObject(body))
            }
        }

    suspend fun loginCorreo(email: String, password: String): Result<SesionContribuyente> =
        withContext(Dispatchers.IO) {
            val payload = JSONObject()
                .put("email", email.trim())
                .put("password", password)
                .toString()
            ejecutarPost("/api/v1/auth/login", payload) { body ->
                parsearSesion(JSONObject(body))
            }
        }

    suspend fun iniciarAccesoPorQr(codigoQr: String): Result<OtpSolicitarResponse> =
        withContext(Dispatchers.IO) {
            val payload = JSONObject().put("codigo", codigoQr.trim()).toString()
            ejecutarPost("/api/v1/auth/qr/iniciar", payload) { body ->
                val obj = JSONObject(body)
                OtpSolicitarResponse(
                    cuitCuil = obj.optString("cuitCuil", ""),
                    correoEnmascarado = obj.optString("correoEnmascarado", ""),
                    mensaje = obj.optString("mensaje", "Te enviamos un código de 6 dígitos.")
                )
            }
        }

    suspend fun obtenerMisHabilitaciones(token: String): Result<List<HabilitacionDetalle>> =
        withContext(Dispatchers.IO) {
            ejecutarGet("/api/v1/mi-habilitacion", token) { body ->
                val trimmed = body.trim()
                val array = when {
                    trimmed.startsWith("[") -> JSONArray(trimmed)
                    trimmed.startsWith("{") -> JSONArray().put(JSONObject(trimmed))
                    else -> JSONArray()
                }
                buildList {
                    for (i in 0 until array.length()) {
                        val obj = array.optJSONObject(i) ?: continue
                        add(parsearHabilitacion(obj))
                    }
                }
            }
        }

    suspend fun obtenerDetalleHabilitacion(token: String, id: String): Result<HabilitacionDetalle> =
        withContext(Dispatchers.IO) {
            ejecutarGet("/api/v1/habilitaciones/${android.net.Uri.encode(id)}", token) { body ->
                parsearHabilitacion(JSONObject(body))
            }
        }

    suspend fun obtenerNotificacionesServidor(token: String): Result<List<NotificacionLocal>> =
        withContext(Dispatchers.IO) {
            ejecutarGet("/api/v1/notificaciones", token) { body ->
                val trimmed = body.trim()
                val arr = if (trimmed.startsWith("[")) JSONArray(trimmed) else JSONArray()
                buildList {
                    for (i in 0 until arr.length()) {
                        val o = arr.optJSONObject(i) ?: continue
                        add(
                            NotificacionLocal(
                                id = o.optString("id", "$i"),
                                titulo = o.optString("titulo", "Aviso oficial"),
                                mensaje = o.optString("mensaje", ""),
                                fechaHora = o.optString("fechaUtc", "").take(16).replace('T', ' '),
                                leida = false,
                                tipo = o.optString("tipo", "INFO")
                            )
                        )
                    }
                }
            }
        }

    suspend fun verificarPublicamente(codigo: String): Result<VerificacionPublicaDto> =
        withContext(Dispatchers.IO) {
            ejecutarGet("/api/v1/verificar/${android.net.Uri.encode(codigo.trim())}", token = null) { body ->
                val obj = JSONObject(body)
                VerificacionPublicaDto(
                    encontrada = obj.optBoolean("encontrada", false),
                    esValida = obj.optBoolean("esValida", false),
                    estado = obj.optString("estado", ""),
                    estadoTexto = obj.optString("estadoTexto", obj.optString("estado", "")),
                    numeroLicencia = obj.optString("numeroLicencia", "Sin asignar"),
                    numeroExpediente = obj.optString("numeroExpediente", "-"),
                    titularPublico = obj.optString("titularPublico", "-"),
                    partido = obj.optString("partido", "Lanús"),
                    vigenciaTexto = obj.optString("vigenciaTexto", "Sin definir"),
                    codigoVerificacion = obj.optString("codigoVerificacion", codigo),
                    urlVerificacion = obj.optString("urlVerificacion", urlVerificacionPublica(codigo)),
                    consultadoEn = obj.optString("consultadoEn", "")
                )
            }
        }

    suspend fun verificarFirmaResolucion(token: String, id: String): Result<FirmaResolucionDto> =
        withContext(Dispatchers.IO) {
            ejecutarGet("/api/v1/habilitaciones/${android.net.Uri.encode(id)}/resolucion-firma", token) { body ->
                val obj = JSONObject(body)
                val firmas = obj.optJSONArray("firmas")
                val principal = if (firmas != null && firmas.length() > 0) firmas.optJSONObject(firmas.length() - 1) else null
                fun texto(o: JSONObject?, clave: String) =
                    if (o == null || o.isNull(clave)) "" else o.optString(clave, "")
                FirmaResolucionDto(
                    estado = obj.optString("estado", "Error"),
                    esValida = obj.optBoolean("esValida", false),
                    mensaje = obj.optString("mensaje", ""),
                    documentoIntegro = obj.optBoolean("documentoIntegro", false),
                    sha256 = obj.optString("sha256", ""),
                    firmante = texto(principal, "firmante"),
                    cargo = texto(principal, "cargo"),
                    organizacion = texto(principal, "organizacion"),
                    certificador = texto(principal, "certificador"),
                    fechaFirma = texto(principal, "fechaFirma"),
                    fechaPorSelloDeTiempo = principal?.optBoolean("fechaPorSelloDeTiempo", false) ?: false,
                    revocacion = texto(principal, "revocacion")
                )
            }
        }

    suspend fun descargarResolucionPdf(token: String, id: String): Result<ByteArray> =
        withContext(Dispatchers.IO) {
            var conn: HttpURLConnection? = null
            try {
                val encodedId = android.net.Uri.encode(id)
                conn = (URL("$baseUrl/api/v1/habilitaciones/$encodedId/resolucion-pdf").openConnection() as HttpURLConnection).apply {
                    requestMethod = "GET"
                    connectTimeout = 20_000
                    readTimeout = 25_000
                    setRequestProperty("Authorization", "Bearer $token")
                    setRequestProperty("Accept", "application/pdf")
                }
                val status = conn.responseCode
                if (status !in 200..299) {
                    val body = leerCuerpo(conn, status)
                    val msg = extraerError(body) ?: "No se pudo descargar el PDF (HTTP $status)."
                    return@withContext Result.failure(Exception(msg))
                }
                val maxPdfBytes = 20 * 1024 * 1024
                val buffer = java.io.ByteArrayOutputStream()
                conn.inputStream.use { input ->
                    val chunk = ByteArray(8192)
                    var total = 0
                    while (true) {
                        val read = input.read(chunk)
                        if (read == -1) break
                        total += read
                        if (total > maxPdfBytes) {
                            return@withContext Result.failure(Exception("El archivo PDF supera el límite permitido (20 MB)."))
                        }
                        buffer.write(chunk, 0, read)
                    }
                }
                val bytes = buffer.toByteArray()
                if (bytes.isEmpty()) {
                    return@withContext Result.failure(Exception("El archivo PDF recibido está vacío."))
                }
                Result.success(bytes)
            } catch (e: Exception) {
                Result.failure(Exception("Error al descargar PDF: ${e.message ?: "verificá tu conexión."}"))
            } finally {
                conn?.disconnect()
            }
        }

    fun urlVerificacionPublica(id: String): String = "$baseUrl/Verificar/${android.net.Uri.encode(id)}"

    fun urlConstancia(id: String): String = "$baseUrl/Habilitaciones/Constancia/${android.net.Uri.encode(id)}"

    private fun <T> ejecutarPost(
        path: String,
        payload: String,
        parser: (String) -> T
    ): Result<T> {
        var conn: HttpURLConnection? = null
        return try {
            conn = (URL("$baseUrl$path").openConnection() as HttpURLConnection).apply {
                requestMethod = "POST"
                connectTimeout = 15_000
                readTimeout = 15_000
                doOutput = true
                setRequestProperty("Content-Type", "application/json; charset=UTF-8")
                setRequestProperty("Accept", "application/json")
            }
            OutputStreamWriter(conn.outputStream, Charsets.UTF_8).use {
                it.write(payload)
                it.flush()
            }
            val status = conn.responseCode
            val body = leerCuerpo(conn, status)
            if (status !in 200..299) {
                val msg = extraerError(body) ?: "No se pudo completar la solicitud (HTTP $status)."
                return Result.failure(Exception(msg))
            }
            Result.success(parser(body))
        } catch (e: Exception) {
            Result.failure(Exception("Error de conexión: ${e.message ?: "verificá tu acceso a internet."}"))
        } finally {
            conn?.disconnect()
        }
    }

    private fun <T> ejecutarGet(
        path: String,
        token: String?,
        parser: (String) -> T
    ): Result<T> {
        var conn: HttpURLConnection? = null
        return try {
            conn = (URL("$baseUrl$path").openConnection() as HttpURLConnection).apply {
                requestMethod = "GET"
                connectTimeout = 15_000
                readTimeout = 15_000
                if (!token.isNullOrBlank()) {
                    setRequestProperty("Authorization", "Bearer $token")
                }
                setRequestProperty("Accept", "application/json")
            }
            val status = conn.responseCode
            val body = leerCuerpo(conn, status)
            if (status == 401 || status == 403) {
                return Result.failure(Exception("Tu sesión venció o no tiene permisos. Volvé a ingresar."))
            }
            if (status !in 200..299) {
                val msg = extraerError(body) ?: "Error del servidor (HTTP $status)."
                return Result.failure(Exception(msg))
            }
            Result.success(parser(body))
        } catch (e: Exception) {
            Result.failure(Exception("Error de conexión: ${e.message ?: "verificá tu acceso a internet."}"))
        } finally {
            conn?.disconnect()
        }
    }

    private fun parsearSesion(json: JSONObject): SesionContribuyente {
        val token = json.optString("token", "")
        if (token.isBlank()) {
            throw IllegalStateException("El servidor no devolvió un token de sesión.")
        }
        val u = json.optJSONObject("usuario")
        return SesionContribuyente(
            token = token,
            id = u?.optString("id", "") ?: "",
            nombre = u?.optString("nombre", "")?.ifBlank { "Contribuyente" } ?: "Contribuyente",
            email = u?.optString("email", "") ?: "",
            rol = u?.optString("rol", "Contribuyente") ?: "Contribuyente",
            partido = u?.optString("partido", "Lanús") ?: "Lanús",
            cuitCuil = u?.optString("cuitCuil", "") ?: ""
        )
    }

    private fun parsearHabilitacion(obj: JSONObject): HabilitacionDetalle {
        val unidades = buildList {
            val arr = obj.optJSONArray("unidades")
            if (arr != null) {
                for (i in 0 until arr.length()) {
                    val u = arr.optJSONObject(i) ?: continue
                    add(
                        UnidadVehiculo(
                            dominio = u.optString("dominio", "-"),
                            marcaModelo = u.optString("marcaModelo", "-"),
                            anioFabricacion = u.optInt("anioFabricacion", 0),
                            capacidadAsientos = u.optInt("capacidadAsientos", 0),
                            vencimientoVtv = u.optString("vencimientoVtv", "-"),
                            vencimientoPoliza = u.optString("vencimientoPoliza", "-"),
                            apta = u.optBoolean("apta", true)
                        )
                    )
                }
            }
        }

        val checklist = buildList {
            val arr = obj.optJSONArray("checklist")
            if (arr != null) {
                for (i in 0 until arr.length()) {
                    val c = arr.optJSONObject(i) ?: continue
                    add(
                        DocumentoChecklist(
                            inciso = c.optString("inciso", ""),
                            descripcion = c.optString("descripcion", ""),
                            presentado = c.optBoolean("presentado", false),
                            observacion = c.optString("observacion", "").ifBlank { null }
                        )
                    )
                }
            }
        }

        val auditoria = buildList {
            val arr = obj.optJSONArray("auditoria")
            if (arr != null) {
                for (i in 0 until arr.length()) {
                    val a = arr.optJSONObject(i) ?: continue
                    add(
                        RegistroAuditoria(
                            fecha = a.optString("fecha", ""),
                            usuario = a.optString("usuario", ""),
                            accion = a.optString("accion", ""),
                            detalle = a.optString("detalle", "")
                        )
                    )
                }
            }
        }

        return HabilitacionDetalle(
            id = obj.optString("id", ""),
            numeroExpediente = obj.optString("numeroExpediente", "-"),
            tipoTramite = traducirEnum(obj.opt("tipoTramite")),
            titularNombre = obj.optString("titularNombre", "-"),
            cuitCuil = obj.optString("cuitCuil", "-"),
            domicilioLegal = obj.optString("domicilioLegal", "-"),
            correoElectronico = obj.optString("correoElectronico", ""),
            partido = obj.optString("partido", "Lanús").ifBlank { "Lanús" },
            estado = traducirEstado(obj.opt("estado")),
            vencimientoHabilitacion = obj.optString("vencimientoHabilitacion", "").ifBlank { "Sin definir" },
            numeroLicencia = obj.optString("numeroLicencia", "").ifBlank { "Sin asignar" },
            numeroResolucion = obj.optString("numeroResolucion", ""),
            resolucionPdfNombre = obj.optString("resolucionPdfNombre", ""),
            unidades = unidades,
            checklist = checklist,
            conductores = parsearListaStrings(obj.optJSONArray("conductoresAsignados")),
            celadores = parsearListaStrings(obj.optJSONArray("celadoresAsignados")),
            colegios = parsearListaStrings(obj.optJSONArray("colegiosAsignados")),
            auditoria = auditoria
        )
    }

    private fun parsearListaStrings(arr: JSONArray?): List<String> {
        if (arr == null) return emptyList()
        return buildList {
            for (i in 0 until arr.length()) {
                val item = arr.optString(i, "").trim()
                if (item.isNotEmpty()) add(item)
            }
        }
    }

    private fun traducirEstado(raw: Any?): String = when (raw) {
        is Int -> ESTADOS_POR_INDICE.getOrElse(raw) { "EN_TRAMITE" }
        is String -> raw.ifBlank { "EN_TRAMITE" }
        else -> "EN_TRAMITE"
    }

    private fun traducirEnum(raw: Any?): String = when (raw) {
        is String -> raw.replace('_', ' ')
        is Int -> when (raw) {
            0 -> "Alta"
            1 -> "Renovación"
            2 -> "Cambio de unidad"
            else -> "Trámite"
        }
        else -> "Habilitación"
    }

    private fun leerCuerpo(conn: HttpURLConnection, status: Int): String {
        val stream = if (status in 200..299) conn.inputStream else conn.errorStream ?: return ""
        return BufferedReader(InputStreamReader(stream, Charsets.UTF_8)).use { it.readText() }
    }

    private fun extraerError(body: String): String? {
        if (body.isBlank()) return null
        return try {
            val obj = JSONObject(body)
            listOf("mensaje", "detail", "message", "error", "title")
                .firstNotNullOfOrNull { key -> obj.optString(key, "").takeIf { it.isNotBlank() } }
        } catch (_: Exception) {
            null
        }
    }

    companion object {
        private val ESTADOS_POR_INDICE = listOf(
            "BORRADOR",
            "PRESENTADA",
            "EN_REVISION",
            "OBSERVADA",
            "RECHAZADA",
            "DESISTIDA",
            "DICTAMEN_FAVORABLE",
            "RESOLUCION_EMITIDA",
            "HABILITADA",
            "SUSPENDIDA",
            "VENCIDA",
            "FINALIZADA"
        )
    }
}
