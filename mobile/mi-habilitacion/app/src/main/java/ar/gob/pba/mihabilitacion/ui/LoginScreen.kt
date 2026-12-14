package ar.gob.pba.mihabilitacion.ui

import androidx.compose.foundation.BorderStroke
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
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.style.TextAlign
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
    var modoCorreoClave by remember { mutableStateOf(false) }

    // Estado OTP
    var dniCuit by remember { mutableStateOf("") }
    var codigoOtp by remember { mutableStateOf("") }
    var pasoCodigo by remember { mutableStateOf(false) }
    var infoMensaje by remember { mutableStateOf<String?>(null) }

    // Estado Correo/Clave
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
            .background(FondoApp)
            .verticalScroll(rememberScrollState())
    ) {
        // Hero oscuro Lanús Gobierno
        Box(
            modifier = Modifier
                .fillMaxWidth()
                .background(CharcoalHeader)
                .statusBarsPadding()
        ) {
            MarcaAguaChevron(
                modifier = Modifier
                    .size(280.dp)
                    .align(Alignment.BottomEnd)
                    .offset(x = 90.dp, y = 90.dp)
            )

            Column(modifier = Modifier.fillMaxWidth()) {
                BanderaBarraSuperior(tresTramos = true, altura = 5.dp)

                Column(
                    modifier = Modifier.padding(horizontal = 22.dp, vertical = 26.dp),
                    verticalArrangement = Arrangement.spacedBy(22.dp)
                ) {
                    Row(
                        verticalAlignment = Alignment.CenterVertically,
                        horizontalArrangement = Arrangement.spacedBy(14.dp)
                    ) {
                        IconoChevronLanus(tamanoCaja = 48.dp, radio = 12.dp)
                        Column {
                            Text(
                                text = "LANÚS GOBIERNO",
                                color = CelesteClaro,
                                fontSize = 12.sp,
                                fontWeight = FontWeight.Bold,
                                letterSpacing = 1.4.sp
                            )
                            Text(
                                text = "Dirección General de Movilidad y Transporte",
                                color = TextoClaroHero,
                                fontSize = 14.sp,
                                fontWeight = FontWeight.SemiBold
                            )
                        }
                    }

                    Column(verticalArrangement = Arrangement.spacedBy(14.dp)) {
                        Box(
                            modifier = Modifier
                                .clip(RoundedCornerShape(6.dp))
                                .background(CelesteClaro)
                                .padding(horizontal = 10.dp, vertical = 6.dp)
                        ) {
                            Text(
                                text = "PORTAL DEL TRANSPORTISTA · SIN CONTRASEÑA",
                                color = TextoOscuroSobreCeleste,
                                fontSize = 10.5.sp,
                                fontWeight = FontWeight.Bold,
                                letterSpacing = 1.sp
                            )
                        }
                        Text(
                            text = "Mi Habilitación",
                            color = Color.White,
                            fontSize = 32.sp,
                            fontWeight = FontWeight.Bold, fontFamily = Sora,
                            letterSpacing = (-0.5).sp
                        )
                        Text(
                            text = "Consultá el estado de tus trámites, descargá tu resolución en PDF e imprimí tu constancia QR sin recordar contraseñas.",
                            color = TextoClaroHero,
                            fontSize = 15.sp,
                            lineHeight = 22.sp
                        )
                    }

                    Text(
                        text = "Acceso seguro mediante código único por correo",
                        color = TextoMutedHero,
                        fontSize = 13.sp
                    )
                }
            }
        }

        // Cuerpo del formulario
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .padding(horizontal = 20.dp, vertical = 26.dp),
            verticalArrangement = Arrangement.spacedBy(18.dp)
        ) {
            if (!modoCorreoClave) {
                Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    Text(
                        text = "Acceso para transportistas",
                        fontSize = 24.sp,
                        fontWeight = FontWeight.Bold, fontFamily = Sora,
                        color = TextoPrincipal
                    )
                    Text(
                        text = if (!pasoCodigo) {
                            "Ingresá tu DNI o CUIT y te enviamos un código de acceso a tu correo."
                        } else {
                            "Ingresá el código de 6 dígitos que enviamos a tu correo registrado."
                        },
                        fontSize = 15.sp,
                        lineHeight = 22.sp,
                        color = TextoSecundario
                    )
                }

                Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    Text(
                        text = "DNI o CUIT / CUIL del titular",
                        fontSize = 14.sp,
                        fontWeight = FontWeight.Bold,
                        color = TextoPrincipal
                    )
                    OutlinedTextField(
                        value = dniCuit,
                        onValueChange = { dniCuit = it },
                        placeholder = { Text("Ej: 35230531 o 20-35230531-4", color = TextoMuted) },
                        singleLine = true,
                        enabled = !cargando && !pasoCodigo,
                        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                        shape = RoundedCornerShape(12.dp),
                        colors = OutlinedTextFieldDefaults.colors(
                            focusedBorderColor = CelesteLanus,
                            unfocusedBorderColor = CelesteLanus,
                            focusedContainerColor = Color.White,
                            unfocusedContainerColor = Color.White
                        ),
                        modifier = Modifier.fillMaxWidth()
                    )
                }

                if (pasoCodigo) {
                    Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                        Text(
                            text = "Código de verificación (6 dígitos)",
                            fontSize = 14.sp,
                            fontWeight = FontWeight.Bold,
                            color = TextoPrincipal
                        )
                        OutlinedTextField(
                            value = codigoOtp,
                            onValueChange = { if (it.length <= 6) codigoOtp = it.filter(Char::isDigit) },
                            placeholder = { Text("Ej: 123456", color = TextoMuted) },
                            singleLine = true,
                            enabled = !cargando,
                            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Number),
                            shape = RoundedCornerShape(12.dp),
                            colors = OutlinedTextFieldDefaults.colors(
                                focusedBorderColor = CelesteLanus,
                                unfocusedBorderColor = BordeSuave,
                                focusedContainerColor = Color.White,
                                unfocusedContainerColor = Color.White
                            ),
                            modifier = Modifier.fillMaxWidth()
                        )
                    }
                }

                if (infoMensaje != null) {
                    Surface(
                        color = CelesteSuave,
                        shape = RoundedCornerShape(10.dp),
                        border = BorderStroke(1.dp, CelesteClaro),
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Text(
                            text = infoMensaje!!,
                            color = AzulBoton,
                            fontSize = 13.sp,
                            fontWeight = FontWeight.SemiBold,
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
                        .height(54.dp),
                    shape = RoundedCornerShape(12.dp),
                    colors = ButtonDefaults.buttonColors(
                        containerColor = AzulBoton,
                        contentColor = Color.White
                    )
                ) {
                    if (cargando) {
                        CircularProgressIndicator(
                            modifier = Modifier.size(20.dp),
                            color = Color.White,
                            strokeWidth = 2.dp
                        )
                        Spacer(modifier = Modifier.width(10.dp))
                        Text(
                            text = if (!pasoCodigo) "Enviando código..." else "Verificando...",
                            fontSize = 15.sp,
                            fontWeight = FontWeight.Bold
                        )
                    } else {
                        Text(
                            text = if (!pasoCodigo) "Enviar código a mi correo" else "Verificar e ingresar",
                            fontSize = 16.sp,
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
                        Text("Cambiar DNI/CUIT o pedir otro código", color = AzulBoton, fontWeight = FontWeight.SemiBold)
                    }
                }
            } else {
                Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    Text(
                        text = "Ingreso con correo y clave",
                        fontSize = 24.sp,
                        fontWeight = FontWeight.Bold, fontFamily = Sora,
                        color = TextoPrincipal
                    )
                    Text(
                        text = "Ingresá con tus credenciales asignadas en el sistema.",
                        fontSize = 15.sp,
                        color = TextoSecundario
                    )
                }

                OutlinedTextField(
                    value = email,
                    onValueChange = { email = it },
                    label = { Text("Correo electrónico") },
                    singleLine = true,
                    enabled = !cargando,
                    keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Email),
                    shape = RoundedCornerShape(12.dp),
                    colors = OutlinedTextFieldDefaults.colors(
                        focusedBorderColor = CelesteLanus,
                        unfocusedBorderColor = BordeSuave,
                        focusedContainerColor = Color.White,
                        unfocusedContainerColor = Color.White
                    ),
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
                    shape = RoundedCornerShape(12.dp),
                    colors = OutlinedTextFieldDefaults.colors(
                        focusedBorderColor = CelesteLanus,
                        unfocusedBorderColor = BordeSuave,
                        focusedContainerColor = Color.White,
                        unfocusedContainerColor = Color.White
                    ),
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
                        .height(54.dp),
                    shape = RoundedCornerShape(12.dp),
                    colors = ButtonDefaults.buttonColors(containerColor = AzulBoton)
                ) {
                    if (cargando) {
                        CircularProgressIndicator(modifier = Modifier.size(20.dp), color = Color.White, strokeWidth = 2.dp)
                        Spacer(modifier = Modifier.width(10.dp))
                        Text("Ingresando...", fontSize = 15.sp, fontWeight = FontWeight.Bold)
                    } else {
                        Text("Ingresar", fontSize = 16.sp, fontWeight = FontWeight.Bold)
                    }
                }
            }

            // Divisor "o"
            Row(
                modifier = Modifier.fillMaxWidth(),
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(12.dp)
            ) {
                HorizontalDivider(modifier = Modifier.weight(1f), color = BordeSuave)
                Text("o", color = TextoMuted, fontSize = 13.sp)
                HorizontalDivider(modifier = Modifier.weight(1f), color = BordeSuave)
            }

            // Botón secundario para alternar modo
            OutlinedButton(
                onClick = {
                    modoCorreoClave = !modoCorreoClave
                    errorMensaje = null
                },
                modifier = Modifier
                    .fillMaxWidth()
                    .height(48.dp),
                shape = RoundedCornerShape(10.dp),
                border = BorderStroke(1.5.dp, BordeBotonSecundario),
                colors = ButtonDefaults.outlinedButtonColors(
                    containerColor = Color.White,
                    contentColor = TextoPrincipal
                )
            ) {
                Text(
                    text = if (!modoCorreoClave) "Ingresar con correo y contraseña" else "Volver a acceso con DNI / CUIT",
                    fontSize = 14.sp,
                    fontWeight = FontWeight.Bold
                )
            }

            Text(
                text = "Res. 122/2018 · Dirección General de Movilidad y Transporte",
                fontSize = 12.sp,
                color = TextoMuted,
                textAlign = TextAlign.Center,
                modifier = Modifier.fillMaxWidth()
            )

            // Configuración de servidor (opcional)
            TextButton(
                onClick = { mostrarConfigServidor = !mostrarConfigServidor },
                modifier = Modifier.align(Alignment.CenterHorizontally)
            ) {
                Text(
                    text = if (mostrarConfigServidor) "Ocultar servidor" else "Configurar servidor",
                    fontSize = 12.sp,
                    color = TextoMuted
                )
            }

            if (mostrarConfigServidor) {
                Surface(
                    shape = RoundedCornerShape(14.dp),
                    color = Color.White,
                    border = BorderStroke(1.dp, BordeSuave),
                    modifier = Modifier.fillMaxWidth()
                ) {
                    Column(
                        modifier = Modifier.padding(14.dp),
                        verticalArrangement = Arrangement.spacedBy(10.dp)
                    ) {
                        Text("URL del servidor", fontWeight = FontWeight.Bold, fontSize = 13.sp, color = TextoPrincipal)
                        OutlinedTextField(
                            value = urlInput,
                            onValueChange = { urlInput = it },
                            singleLine = true,
                            shape = RoundedCornerShape(10.dp),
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
                            colors = ButtonDefaults.buttonColors(containerColor = AzulBoton)
                        ) {
                            Text("Guardar URL")
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun MensajeErrorBanner(mensaje: String) {
    Surface(
        color = RojoBg,
        shape = RoundedCornerShape(10.dp),
        border = BorderStroke(1.dp, RojoBd),
        modifier = Modifier.fillMaxWidth()
    ) {
        Text(
            text = mensaje,
            color = RojoFg,
            fontSize = 13.sp,
            fontWeight = FontWeight.SemiBold,
            modifier = Modifier.padding(12.dp)
        )
    }
}
