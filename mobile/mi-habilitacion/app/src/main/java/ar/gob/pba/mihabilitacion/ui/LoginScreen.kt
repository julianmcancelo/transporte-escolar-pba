package ar.gob.pba.mihabilitacion.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import ar.gob.pba.mihabilitacion.BuildConfig
import ar.gob.pba.mihabilitacion.data.ApiClient
import ar.gob.pba.mihabilitacion.data.SesionContribuyente
import kotlinx.coroutines.launch

@Composable
fun LoginScreen(
    apiClient: ApiClient,
    baseUrlActual: String,
    onCambiarBaseUrl: (String) -> Unit,
    onLoginExitoso: (SesionContribuyente) -> Unit
) {
    val scope = rememberCoroutineScope()
    var tabSeleccionado by remember { mutableIntStateOf(0) } // 0 = OTP DNI/CUIT, 1 = Correo y contraseña

    // Estado OTP
    var dniCuit by remember { mutableStateOf("") }
    var codigoOtp by remember { mutableStateOf("") }
    var pasoCodigo by remember { mutableStateOf(false) }
    var infoMensaje by remember { mutableStateOf<String?>(null) }

    // Estado Correo/Contraseña
    var email by remember { mutableStateOf("") }
    var password by remember { mutableStateOf("") }

    // Común
    var cargando by remember { mutableStateOf(false) }
    var errorMensaje by remember { mutableStateOf<String?>(null) }
    var mostrarConfigServidor by remember { mutableStateOf(false) }
    var urlInput by remember { mutableStateOf(baseUrlActual) }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(FondoPantalla)
            .verticalScroll(rememberScrollState())
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp)
    ) {
        // Encabezado institucional
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .background(AzulInstitucional, RoundedCornerShape(18.dp))
                .padding(22.dp)
        ) {
            Text(
                text = "PROVINCIA DE BUENOS AIRES · RES. 122/2018",
                color = CelestePba,
                fontSize = 11.sp,
                fontWeight = FontWeight.Bold
            )
            Spacer(modifier = Modifier.height(4.dp))
            Text(
                text = "Mi Habilitación",
                color = Color.White,
                fontSize = 24.sp,
                fontWeight = FontWeight.ExtraBold
            )
            Spacer(modifier = Modifier.height(4.dp))
            Text(
                text = "Portal del contribuyente de transporte escolar",
                color = Color(0xFFCBD5E1),
                fontSize = 13.sp
            )
        }

        Card(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(16.dp),
            colors = CardDefaults.cardColors(containerColor = Color.White),
            elevation = CardDefaults.cardElevation(defaultElevation = 3.dp)
        ) {
            Column(
                modifier = Modifier.padding(18.dp),
                verticalArrangement = Arrangement.spacedBy(14.dp)
            ) {
                TabRow(
                    selectedTabIndex = tabSeleccionado,
                    containerColor = Color.White,
                    contentColor = AzulInstitucional
                ) {
                    Tab(
                        selected = tabSeleccionado == 0,
                        onClick = {
                            tabSeleccionado = 0
                            errorMensaje = null
                        },
                        text = { Text("DNI / CUIT (Código)", fontSize = 13.sp, fontWeight = FontWeight.SemiBold) }
                    )
                    Tab(
                        selected = tabSeleccionado == 1,
                        onClick = {
                            tabSeleccionado = 1
                            errorMensaje = null
                        },
                        text = { Text("Correo y clave", fontSize = 13.sp, fontWeight = FontWeight.SemiBold) }
                    )
                }

                if (tabSeleccionado == 0) {
                    Text(
                        text = if (!pasoCodigo) {
                            "Ingresá tu DNI o CUIT/CUIL y te enviaremos un código de 6 dígitos a tu correo registrado."
                        } else {
                            "Ingresá el código de 6 dígitos que recibiste en tu correo."
                        },
                        fontSize = 13.sp,
                        color = TextoSecundario
                    )

                    OutlinedTextField(
                        value = dniCuit,
                        onValueChange = { dniCuit = it },
                        label = { Text("DNI o CUIT/CUIL") },
                        placeholder = { Text("Ej: 20-30123456-7") },
                        singleLine = true,
                        enabled = !cargando && !pasoCodigo,
                        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                        modifier = Modifier.fillMaxWidth()
                    )

                    if (pasoCodigo) {
                        OutlinedTextField(
                            value = codigoOtp,
                            onValueChange = { if (it.length <= 6) codigoOtp = it.filter(Char::isDigit) },
                            label = { Text("Código de 6 dígitos") },
                            placeholder = { Text("123456") },
                            singleLine = true,
                            enabled = !cargando,
                            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                            modifier = Modifier.fillMaxWidth()
                        )
                    }

                    if (infoMensaje != null) {
                        Surface(
                            color = Color(0xFFE0F2FE),
                            shape = RoundedCornerShape(10.dp),
                            modifier = Modifier.fillMaxWidth()
                        ) {
                            Text(
                                text = infoMensaje!!,
                                color = Color(0xFF075985),
                                fontSize = 13.sp,
                                modifier = Modifier.padding(12.dp)
                            )
                        }
                    }

                    if (errorMensaje != null) {
                        MensajeErrorBanner(errorMensaje!!)
                    }

                    Button(
                        onClick = {
                            errorMensaje = null
                            if (!pasoCodigo) {
                                if (dniCuit.filter(Char::isDigit).length < 7) {
                                    errorMensaje = "Ingresá un DNI o CUIT/CUIL válido."
                                    return@Button
                                }
                                cargando = true
                                scope.launch {
                                    val res = apiClient.solicitarCodigoOtp(dniCuit)
                                    cargando = false
                                    res.onSuccess { resp ->
                                        dniCuit = resp.cuitCuil
                                        infoMensaje = resp.mensaje
                                        pasoCodigo = true
                                    }.onFailure { err ->
                                        errorMensaje = err.message ?: "No se pudo enviar el código."
                                    }
                                }
                            } else {
                                if (codigoOtp.length != 6) {
                                    errorMensaje = "El código debe tener 6 dígitos."
                                    return@Button
                                }
                                cargando = true
                                scope.launch {
                                    val res = apiClient.verificarCodigoOtp(dniCuit, codigoOtp)
                                    cargando = false
                                    res.onSuccess { sesion ->
                                        onLoginExitoso(sesion)
                                    }.onFailure { err ->
                                        errorMensaje = err.message ?: "Código inválido."
                                    }
                                }
                            }
                        },
                        enabled = !cargando,
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(48.dp),
                        shape = RoundedCornerShape(12.dp),
                        colors = ButtonDefaults.buttonColors(containerColor = AzulInstitucional)
                    ) {
                        if (cargando) {
                            CircularProgressIndicator(
                                modifier = Modifier.size(20.dp),
                                color = CelestePba,
                                strokeWidth = 2.dp
                            )
                            Spacer(modifier = Modifier.width(10.dp))
                            Text(if (!pasoCodigo) "Enviando código..." else "Verificando...")
                        } else {
                            Text(
                                text = if (!pasoCodigo) "Enviar código por correo" else "Verificar e ingresar",
                                fontWeight = FontWeight.Bold
                            )
                        }
                    }

                    if (pasoCodigo) {
                        TextButton(
                            onClick = {
                                pasoCodigo = false
                                codigoOtp = ""
                                infoMensaje = null
                                errorMensaje = null
                            },
                            modifier = Modifier.align(Alignment.CenterHorizontally)
                        ) {
                            Text("Cambiar DNI/CUIT o pedir otro código", fontSize = 12.sp, color = AzulSecundario)
                        }
                    }
                } else {
                    Text(
                        text = "Ingresá con tu correo electrónico y contraseña del sistema.",
                        fontSize = 13.sp,
                        color = TextoSecundario
                    )

                    OutlinedTextField(
                        value = email,
                        onValueChange = { email = it },
                        label = { Text("Correo electrónico") },
                        singleLine = true,
                        enabled = !cargando,
                        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Email),
                        modifier = Modifier.fillMaxWidth()
                    )

                    OutlinedTextField(
                        value = password,
                        onValueChange = { password = it },
                        label = { Text("Contraseña") },
                        singleLine = true,
                        enabled = !cargando,
                        visualTransformation = PasswordVisualTransformation(),
                        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password),
                        modifier = Modifier.fillMaxWidth()
                    )

                    if (errorMensaje != null) {
                        MensajeErrorBanner(errorMensaje!!)
                    }

                    Button(
                        onClick = {
                            errorMensaje = null
                            if (email.isBlank() || password.isEmpty()) {
                                errorMensaje = "Completá tu correo y contraseña."
                                return@Button
                            }
                            cargando = true
                            scope.launch {
                                val res = apiClient.loginCorreo(email, password)
                                cargando = false
                                res.onSuccess { sesion ->
                                    onLoginExitoso(sesion)
                                }.onFailure { err ->
                                    errorMensaje = err.message ?: "Credenciales inválidas."
                                }
                            }
                        },
                        enabled = !cargando,
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(48.dp),
                        shape = RoundedCornerShape(12.dp),
                        colors = ButtonDefaults.buttonColors(containerColor = AzulInstitucional)
                    ) {
                        if (cargando) {
                            CircularProgressIndicator(
                                modifier = Modifier.size(20.dp),
                                color = CelestePba,
                                strokeWidth = 2.dp
                            )
                            Spacer(modifier = Modifier.width(10.dp))
                            Text("Ingresando...")
                        } else {
                            Text("Ingresar", fontWeight = FontWeight.Bold)
                        }
                    }
                }
            }
        }

        // Configuración opcional de servidor (Producción AWS vs Local)
        TextButton(
            onClick = { mostrarConfigServidor = !mostrarConfigServidor },
            modifier = Modifier.align(Alignment.CenterHorizontally)
        ) {
            Text(
                text = if (mostrarConfigServidor) "Ocultar configuración de servidor" else "Configurar servidor",
                fontSize = 12.sp,
                color = TextoSecundario
            )
        }

        if (mostrarConfigServidor) {
            Card(
                modifier = Modifier.fillMaxWidth(),
                shape = RoundedCornerShape(14.dp),
                colors = CardDefaults.cardColors(containerColor = Color.White)
            ) {
                Column(
                    modifier = Modifier.padding(16.dp),
                    verticalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    Text("URL del servidor", fontWeight = FontWeight.SemiBold, fontSize = 13.sp, color = AzulInstitucional)
                    OutlinedTextField(
                        value = urlInput,
                        onValueChange = { urlInput = it },
                        singleLine = true,
                        modifier = Modifier.fillMaxWidth()
                    )
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        OutlinedButton(
                            onClick = {
                                urlInput = BuildConfig.DEFAULT_BASE_URL
                                onCambiarBaseUrl(urlInput)
                            },
                            modifier = Modifier.weight(1f)
                        ) {
                            Text("AWS Prod", fontSize = 12.sp)
                        }
                        OutlinedButton(
                            onClick = {
                                urlInput = "http://10.0.2.2:5080"
                                onCambiarBaseUrl(urlInput)
                            },
                            modifier = Modifier.weight(1f)
                        ) {
                            Text("Local Emulador", fontSize = 12.sp)
                        }
                    }
                    Button(
                        onClick = { onCambiarBaseUrl(urlInput) },
                        modifier = Modifier.fillMaxWidth(),
                        colors = ButtonDefaults.buttonColors(containerColor = AzulSecundario)
                    ) {
                        Text("Guardar URL")
                    }
                }
            }
        }
    }
}

@Composable
private fun MensajeErrorBanner(mensaje: String) {
    Surface(
        color = Color(0xFFFEE2E2),
        shape = RoundedCornerShape(10.dp),
        modifier = Modifier.fillMaxWidth()
    ) {
        Text(
            text = mensaje,
            color = Color(0xFF991B1B),
            fontSize = 13.sp,
            modifier = Modifier.padding(12.dp)
        )
    }
}
