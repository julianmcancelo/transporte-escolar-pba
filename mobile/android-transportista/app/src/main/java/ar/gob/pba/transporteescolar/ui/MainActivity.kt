package ar.gob.pba.transporteescolar.ui

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import org.json.JSONArray
import org.json.JSONObject
import java.io.BufferedReader
import java.io.InputStreamReader
import java.io.OutputStreamWriter
import java.net.HttpURLConnection
import java.net.URL

const val BASE_URL = "https://q3wzswn3vtqo4szp4pdwcbmjja0rigea.lambda-url.us-east-2.on.aws"

private val AzulInstitucional = Color(0xFF0F172A)
private val CelesteInstitucional = Color(0xFF009FE3)
private val FondoInstitucional = Color(0xFFF8FAFC)

data class SesionTransportista(
    val token: String,
    val nombreUsuario: String,
    val correoUsuario: String
)

data class HabilitacionItem(
    val numeroLicencia: String,
    val estado: String,
    val numeroExpediente: String,
    val titular: String,
    val unidades: List<String>,
    val vigencia: String,
    val codigoVerificacion: String
)

/**
 * App móvil para Transportistas Escolares (Res. 122/2018 PBA).
 * Autentica al Contribuyente vía JWT (/api/v1/auth/login) y consulta
 * sus habilitaciones reales en /api/v1/mi-habilitacion.
 */
class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContent {
            MaterialTheme(
                colorScheme = lightColorScheme(
                    primary = AzulInstitucional,
                    secondary = CelesteInstitucional,
                    background = FondoInstitucional,
                    surface = Color.White
                )
            ) {
                TransportistaApp()
            }
        }
    }
}

@Composable
fun TransportistaApp() {
    var sesion by remember { mutableStateOf<SesionTransportista?>(null) }

    if (sesion == null) {
        LoginTransportistaScreen(
            onLoginExitoso = { nuevaSesion -> sesion = nuevaSesion }
        )
    } else {
        CredencialTransportistaScreen(
            sesion = sesion!!,
            onCerrarSesion = { sesion = null }
        )
    }
}

@Composable
fun LoginTransportistaScreen(
    onLoginExitoso: (SesionTransportista) -> Unit
) {
    val scope = rememberCoroutineScope()
    var correo by remember { mutableStateOf("") }
    var contrasena by remember { mutableStateOf("") }
    var cargando by remember { mutableStateOf(false) }
    var errorMensaje by remember { mutableStateOf<String?>(null) }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(FondoInstitucional)
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp)
    ) {
        EncabezadoInstitucional(
            subtitulo = "PROVINCIA DE BUENOS AIRES · RES. 122/2018",
            titulo = "Portal del Transportista Escolar"
        )

        Card(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(16.dp),
            colors = CardDefaults.cardColors(containerColor = Color.White),
            elevation = CardDefaults.cardElevation(defaultElevation = 3.dp)
        ) {
            Column(
                modifier = Modifier.padding(20.dp),
                verticalArrangement = Arrangement.spacedBy(14.dp)
            ) {
                Text(
                    text = "Iniciar sesión",
                    fontSize = 18.sp,
                    fontWeight = FontWeight.Bold,
                    color = AzulInstitucional
                )
                Text(
                    text = "Ingresá con tu cuenta de Contribuyente para consultar tu credencial y habilitaciones vigentes.",
                    fontSize = 13.sp,
                    color = Color(0xFF475569)
                )

                OutlinedTextField(
                    value = correo,
                    onValueChange = { correo = it },
                    label = { Text("Correo electrónico") },
                    singleLine = true,
                    enabled = !cargando,
                    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Email),
                    modifier = Modifier.fillMaxWidth()
                )

                OutlinedTextField(
                    value = contrasena,
                    onValueChange = { contrasena = it },
                    label = { Text("Contraseña") },
                    singleLine = true,
                    enabled = !cargando,
                    visualTransformation = PasswordVisualTransformation(),
                    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password),
                    modifier = Modifier.fillMaxWidth()
                )

                if (errorMensaje != null) {
                    Surface(
                        color = Color(0xFFFEE2E2),
                        shape = RoundedCornerShape(10.dp),
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Text(
                            text = errorMensaje!!,
                            color = Color(0xFF991B1B),
                            fontSize = 13.sp,
                            modifier = Modifier.padding(12.dp)
                        )
                    }
                }

                Button(
                    onClick = {
                        val emailTrim = correo.trim()
                        if (emailTrim.isEmpty() || contrasena.isEmpty()) {
                            errorMensaje = "Completá tu correo y contraseña."
                            return@Button
                        }
                        cargando = true
                        errorMensaje = null
                        scope.launch {
                            val resultado = autenticarTransportista(emailTrim, contrasena)
                            cargando = false
                            resultado.onSuccess { sesion ->
                                onLoginExitoso(sesion)
                            }.onFailure { err ->
                                errorMensaje = err.message ?: "No se pudo iniciar sesión."
                            }
                        }
                    },
                    enabled = !cargando,
                    modifier = Modifier
                        .fillMaxWidth()
                        .height(48.dp),
                    shape = RoundedCornerShape(12.dp),
                    colors = ButtonDefaults.buttonColors(
                        containerColor = AzulInstitucional,
                        contentColor = Color.White
                    )
                ) {
                    if (cargando) {
                        CircularProgressIndicator(
                            modifier = Modifier.size(20.dp),
                            color = CelesteInstitucional,
                            strokeWidth = 2.dp
                        )
                        Spacer(modifier = Modifier.width(10.dp))
                        Text("Verificando credenciales...")
                    } else {
                        Text("Ingresar", fontWeight = FontWeight.Bold)
                    }
                }
            }
        }
    }
}

@Composable
fun CredencialTransportistaScreen(
    sesion: SesionTransportista,
    onCerrarSesion: () -> Unit
) {
    val scope = rememberCoroutineScope()
    var habilitaciones by remember { mutableStateOf<List<HabilitacionItem>>(emptyList()) }
    var cargando by remember { mutableStateOf(true) }
    var errorMensaje by remember { mutableStateOf<String?>(null) }

    fun cargarHabilitaciones() {
        cargando = true
        errorMensaje = null
        scope.launch {
            val resultado = obtenerMisHabilitaciones(sesion.token)
            cargando = false
            resultado.onSuccess { lista ->
                habilitaciones = lista
            }.onFailure { err ->
                errorMensaje = err.message ?: "No se pudieron cargar las habilitaciones."
            }
        }
    }

    LaunchedEffect(sesion.token) {
        cargarHabilitaciones()
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(FondoInstitucional)
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(14.dp)
    ) {
        EncabezadoInstitucional(
            subtitulo = "PROVINCIA DE BUENOS AIRES · RES. 122/2018",
            titulo = "Credencial Digital del Transportista",
            detalleUsuario = sesion.nombreUsuario.ifBlank { sesion.correoUsuario }
        )

        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.CenterVertically
        ) {
            Text(
                text = "Mis habilitaciones",
                fontSize = 15.sp,
                fontWeight = FontWeight.Bold,
                color = AzulInstitucional
            )
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                OutlinedButton(
                    onClick = { cargarHabilitaciones() },
                    enabled = !cargando,
                    shape = RoundedCornerShape(10.dp)
                ) {
                    Text("Actualizar", fontSize = 12.sp, color = AzulInstitucional)
                }
                Button(
                    onClick = onCerrarSesion,
                    shape = RoundedCornerShape(10.dp),
                    colors = ButtonDefaults.buttonColors(
                        containerColor = Color(0xFFDC2626),
                        contentColor = Color.White
                    )
                ) {
                    Text("Cerrar sesión", fontSize = 12.sp, fontWeight = FontWeight.SemiBold)
                }
            }
        }

        when {
            cargando -> {
                Box(
                    modifier = Modifier
                        .fillMaxWidth()
                        .weight(1f),
                    contentAlignment = Alignment.Center
                ) {
                    Column(
                        horizontalAlignment = Alignment.CenterHorizontally,
                        verticalArrangement = Arrangement.spacedBy(10.dp)
                    ) {
                        CircularProgressIndicator(color = CelesteInstitucional)
                        Text(
                            text = "Consultando habilitaciones...",
                            color = Color(0xFF475569),
                            fontSize = 13.sp
                        )
                    }
                }
            }

            errorMensaje != null -> {
                Card(
                    modifier = Modifier.fillMaxWidth(),
                    shape = RoundedCornerShape(14.dp),
                    colors = CardDefaults.cardColors(containerColor = Color(0xFFFEE2E2))
                ) {
                    Column(
                        modifier = Modifier.padding(16.dp),
                        verticalArrangement = Arrangement.spacedBy(10.dp)
                    ) {
                        Text(
                            text = errorMensaje!!,
                            color = Color(0xFF991B1B),
                            fontSize = 13.sp,
                            fontWeight = FontWeight.Medium
                        )
                        Button(
                            onClick = { cargarHabilitaciones() },
                            colors = ButtonDefaults.buttonColors(containerColor = AzulInstitucional)
                        ) {
                            Text("Reintentar")
                        }
                    }
                }
            }

            habilitaciones.isEmpty() -> {
                Card(
                    modifier = Modifier.fillMaxWidth(),
                    shape = RoundedCornerShape(16.dp),
                    colors = CardDefaults.cardColors(containerColor = Color.White),
                    elevation = CardDefaults.cardElevation(defaultElevation = 2.dp)
                ) {
                    Text(
                        text = "No se encontraron habilitaciones asociadas a tu cuenta.",
                        color = Color(0xFF475569),
                        fontSize = 14.sp,
                        modifier = Modifier.padding(20.dp)
                    )
                }
            }

            else -> {
                LazyColumn(
                    modifier = Modifier.weight(1f),
                    verticalArrangement = Arrangement.spacedBy(14.dp)
                ) {
                    items(habilitaciones) { hab ->
                        TarjetaHabilitacion(hab)
                    }
                }
            }
        }
    }
}

@Composable
private fun EncabezadoInstitucional(
    subtitulo: String,
    titulo: String,
    detalleUsuario: String? = null
) {
    Column(
        modifier = Modifier
            .fillMaxWidth()
            .background(AzulInstitucional, RoundedCornerShape(16.dp))
            .padding(20.dp)
    ) {
        Text(
            text = subtitulo,
            color = CelesteInstitucional,
            fontSize = 11.sp,
            fontWeight = FontWeight.Bold
        )
        Spacer(modifier = Modifier.height(4.dp))
        Text(
            text = titulo,
            color = Color.White,
            fontSize = 20.sp,
            fontWeight = FontWeight.ExtraBold
        )
        if (!detalleUsuario.isNullOrBlank()) {
            Spacer(modifier = Modifier.height(6.dp))
            Text(
                text = "Titular autenticado: $detalleUsuario",
                color = Color(0xFFCBD5E1),
                fontSize = 12.sp
            )
        }
    }
}

@Composable
private fun TarjetaHabilitacion(hab: HabilitacionItem) {
    val estadoUpper = hab.estado.uppercase()
    val (bgEstado, fgEstado) = when {
        estadoUpper.contains("HABILITAD") || estadoUpper.contains("VIGENTE") || estadoUpper.contains("ACTIVA") ->
            Color(0xFFDCFCE7) to Color(0xFF166534)
        estadoUpper.contains("OBSERVAD") || estadoUpper.contains("PENDIENTE") || estadoUpper.contains("TRAMITE") ->
            Color(0xFFFEF3C7) to Color(0xFF92400E)
        else ->
            Color(0xFFFEE2E2) to Color(0xFF991B1B)
    }

    Card(
        modifier = Modifier.fillMaxWidth(),
        shape = RoundedCornerShape(16.dp),
        colors = CardDefaults.cardColors(containerColor = Color.White),
        elevation = CardDefaults.cardElevation(defaultElevation = 3.dp)
    ) {
        Column(
            modifier = Modifier.padding(18.dp),
            verticalArrangement = Arrangement.spacedBy(10.dp)
        ) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.CenterVertically
            ) {
                Text(
                    text = "Licencia Art. 10: ${hab.numeroLicencia}",
                    fontFamily = FontFamily.Monospace,
                    fontWeight = FontWeight.Bold,
                    color = Color(0xFF0077B6),
                    fontSize = 14.sp
                )
                Surface(color = bgEstado, shape = RoundedCornerShape(50)) {
                    Text(
                        text = estadoUpper.ifBlank { "SIN ESTADO" },
                        color = fgEstado,
                        fontSize = 11.sp,
                        fontWeight = FontWeight.Bold,
                        modifier = Modifier.padding(horizontal = 10.dp, vertical = 4.dp)
                    )
                }
            }

            HorizontalDivider(color = Color(0xFFE2E8F0))

            Text(
                text = "Expediente: ${hab.numeroExpediente}",
                fontFamily = FontFamily.Monospace,
                fontSize = 13.sp,
                color = AzulInstitucional
            )
            Text(
                text = "Titular: ${hab.titular}",
                fontWeight = FontWeight.SemiBold,
                fontSize = 14.sp,
                color = AzulInstitucional
            )

            if (hab.unidades.isNotEmpty()) {
                Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
                    Text(
                        text = if (hab.unidades.size == 1) "Unidad:" else "Unidades:",
                        fontSize = 12.sp,
                        fontWeight = FontWeight.Bold,
                        color = Color(0xFF475569)
                    )
                    hab.unidades.forEach { unidad ->
                        Text(
                            text = "• $unidad",
                            fontSize = 13.sp,
                            color = Color(0xFF334155)
                        )
                    }
                }
            }

            Text(
                text = "Vigencia: ${hab.vigencia}",
                fontSize = 13.sp,
                color = Color(0xFF334155)
            )

            if (hab.codigoVerificacion.isNotBlank()) {
                Surface(
                    color = Color(0xFFF1F5F9),
                    shape = RoundedCornerShape(10.dp),
                    modifier = Modifier.fillMaxWidth()
                ) {
                    Row(
                        modifier = Modifier.padding(horizontal = 12.dp, vertical = 8.dp),
                        horizontalArrangement = Arrangement.SpaceBetween,
                        verticalAlignment = Alignment.CenterVertically
                    ) {
                        Text(
                            text = "Código de verificación",
                            fontSize = 11.sp,
                            color = Color(0xFF475569),
                            fontWeight = FontWeight.Medium
                        )
                        Text(
                            text = hab.codigoVerificacion,
                            fontFamily = FontFamily.Monospace,
                            fontSize = 12.sp,
                            fontWeight = FontWeight.Bold,
                            color = AzulInstitucional
                        )
                    }
                }
            }
        }
    }
}

private suspend fun autenticarTransportista(
    correo: String,
    contrasena: String
): Result<SesionTransportista> = withContext(Dispatchers.IO) {
    var conn: HttpURLConnection? = null
    try {
        val url = URL("$BASE_URL/api/v1/auth/login")
        conn = (url.openConnection() as HttpURLConnection).apply {
            requestMethod = "POST"
            connectTimeout = 15_000
            readTimeout = 15_000
            doOutput = true
            setRequestProperty("Content-Type", "application/json; charset=UTF-8")
            setRequestProperty("Accept", "application/json")
        }

        val payload = JSONObject().apply {
            put("correo", correo)
            put("contrasena", contrasena)
        }.toString()

        OutputStreamWriter(conn.outputStream, Charsets.UTF_8).use { writer ->
            writer.write(payload)
            writer.flush()
        }

        val status = conn.responseCode
        val body = leerCuerpoRespuesta(conn, status)

        if (status !in 200..299) {
            val mensaje = extraerMensajeError(body) ?: "Credenciales inválidas (HTTP $status)."
            return@withContext Result.failure(Exception(mensaje))
        }

        val json = JSONObject(body)
        val token = json.optString("token", "")
        if (token.isBlank()) {
            return@withContext Result.failure(Exception("La respuesta del servidor no incluyó un token JWT."))
        }

        val usuarioObj = json.optJSONObject("usuario")
        val nombreUsuario = usuarioObj?.optString("nombre")?.takeIf { it.isNotBlank() }
            ?: usuarioObj?.optString("nombreCompleto")?.takeIf { it.isNotBlank() }
            ?: correo
        val correoUsuario = usuarioObj?.optString("correo")?.takeIf { it.isNotBlank() }
            ?: correo

        Result.success(
            SesionTransportista(
                token = token,
                nombreUsuario = nombreUsuario,
                correoUsuario = correoUsuario
            )
        )
    } catch (e: Exception) {
        Result.failure(Exception("Error de conexión: ${e.message ?: "verificá tu acceso a internet."}"))
    } finally {
        conn?.disconnect()
    }
}

private suspend fun obtenerMisHabilitaciones(
    token: String
): Result<List<HabilitacionItem>> = withContext(Dispatchers.IO) {
    var conn: HttpURLConnection? = null
    try {
        val url = URL("$BASE_URL/api/v1/mi-habilitacion")
        conn = (url.openConnection() as HttpURLConnection).apply {
            requestMethod = "GET"
            connectTimeout = 15_000
            readTimeout = 15_000
            setRequestProperty("Authorization", "Bearer $token")
            setRequestProperty("Accept", "application/json")
        }

        val status = conn.responseCode
        val body = leerCuerpoRespuesta(conn, status)

        if (status == 401 || status == 403) {
            return@withContext Result.failure(Exception("Tu sesión expiró o no tiene permisos. Volvé a iniciar sesión."))
        }
        if (status !in 200..299) {
            val mensaje = extraerMensajeError(body) ?: "No se pudieron obtener las habilitaciones (HTTP $status)."
            return@withContext Result.failure(Exception(mensaje))
        }

        val trimmed = body.trim()
        val array = when {
            trimmed.startsWith("[") -> JSONArray(trimmed)
            trimmed.startsWith("{") -> {
                val root = JSONObject(trimmed)
                root.optJSONArray("habilitaciones")
                    ?: root.optJSONArray("items")
                    ?: root.optJSONArray("datos")
                    ?: JSONArray().apply { put(root) }
            }
            else -> JSONArray()
        }

        val lista = mutableListOf<HabilitacionItem>()
        for (i in 0 until array.length()) {
            val obj = array.optJSONObject(i) ?: continue
            lista.add(parsearHabilitacion(obj))
        }

        Result.success(lista)
    } catch (e: Exception) {
        Result.failure(Exception("Error al consultar habilitaciones: ${e.message ?: "error de red."}"))
    } finally {
        conn?.disconnect()
    }
}

private fun parsearHabilitacion(obj: JSONObject): HabilitacionItem {
    val numeroLicencia = obj.optFirstString("numeroLicencia", "licenciaArt10", "licencia", "id")
        .ifBlank { "Sin asignar" }
    val estado = obj.optFirstString("estado", "estadoHabilitacion")
        .ifBlank { "PENDIENTE" }
    val numeroExpediente = obj.optFirstString("numeroExpediente", "expediente")
        .ifBlank { "-" }
    val titular = obj.optFirstString("titular", "titularNombre", "nombreTitular", "razonSocial")
        .ifBlank { "-" }
    val vigencia = obj.optFirstString("vigencia", "cicloLectivo", "fechaVencimiento")
        .ifBlank { "Sin especificar" }
    val codigoVerificacion = obj.optFirstString("codigoVerificacion", "codigoQr", "verificacion")

    val unidades = mutableListOf<String>()
    val unidadesArray = obj.optJSONArray("unidades") ?: obj.optJSONArray("vehiculos")
    if (unidadesArray != null) {
        for (i in 0 until unidadesArray.length()) {
            val item = unidadesArray.opt(i)
            when (item) {
                is String -> if (item.isNotBlank()) unidades.add(item)
                is JSONObject -> {
                    val dominio = item.optFirstString("dominio", "patente")
                    val marca = item.optFirstString("marca")
                    val modelo = item.optFirstString("modelo")
                    val descripcion = listOf(dominio, listOf(marca, modelo).filter { it.isNotBlank() }.joinToString(" "))
                        .filter { it.isNotBlank() }
                        .joinToString(" · ")
                    if (descripcion.isNotBlank()) unidades.add(descripcion)
                }
            }
        }
    } else {
        val unidadUnica = obj.optFirstString("unidad", "vehiculo")
        if (unidadUnica.isNotBlank()) unidades.add(unidadUnica)
    }

    return HabilitacionItem(
        numeroLicencia = numeroLicencia,
        estado = estado,
        numeroExpediente = numeroExpediente,
        titular = titular,
        unidades = unidades,
        vigencia = vigencia,
        codigoVerificacion = codigoVerificacion
    )
}

private fun JSONObject.optFirstString(vararg keys: String): String {
    for (key in keys) {
        if (has(key) && !isNull(key)) {
            val value = optString(key, "").trim()
            if (value.isNotEmpty()) return value
        }
    }
    return ""
}

private fun leerCuerpoRespuesta(conn: HttpURLConnection, status: Int): String {
    val stream = if (status in 200..299) conn.inputStream else conn.errorStream
    if (stream == null) return ""
    return BufferedReader(InputStreamReader(stream, Charsets.UTF_8)).use { it.readText() }
}

private fun extraerMensajeError(body: String): String? {
    if (body.isBlank()) return null
    return try {
        val obj = JSONObject(body)
        obj.optFirstString("mensaje", "message", "error", "detail", "title").ifBlank { null }
    } catch (_: Exception) {
        null
    }
}
