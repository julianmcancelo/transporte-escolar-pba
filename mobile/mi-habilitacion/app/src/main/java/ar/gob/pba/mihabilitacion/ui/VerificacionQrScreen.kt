package ar.gob.pba.mihabilitacion.ui

import android.content.Intent
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material.icons.rounded.Refresh
import androidx.compose.material.icons.rounded.Share
import androidx.compose.material.icons.rounded.VerifiedUser
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import ar.gob.pba.mihabilitacion.data.ApiClient
import ar.gob.pba.mihabilitacion.data.HabilitacionDetalle
import ar.gob.pba.mihabilitacion.data.VerificacionPublicaDto
import kotlinx.coroutines.launch

@Composable
fun VerificacionQrScreen(
    habilitacion: HabilitacionDetalle,
    apiClient: ApiClient,
    onVolver: () -> Unit
) {
    val context = LocalContext.current
    val scope = rememberCoroutineScope()

    var verificacion by remember { mutableStateOf<VerificacionPublicaDto?>(null) }
    var cargando by remember { mutableStateOf(true) }
    var errorMensaje by remember { mutableStateOf<String?>(null) }

    fun consultarEnVivo() {
        cargando = true
        errorMensaje = null
        scope.launch {
            val res = apiClient.verificarPublicamente(habilitacion.id)
            cargando = false
            res.onSuccess { dto ->
                verificacion = dto
            }.onFailure { err ->
                errorMensaje = err.message ?: "No se pudo consultar el estado en vivo."
            }
        }
    }

    LaunchedEffect(habilitacion.id) {
        consultarEnVivo()
    }

    val urlQr = verificacion?.urlVerificacion?.ifBlank { null }
        ?: apiClient.urlVerificacionPublica(habilitacion.id)
    val codigoQr = verificacion?.codigoVerificacion?.ifBlank { null }
        ?: habilitacion.id.uppercase()
    val estadoActual = verificacion?.estado?.ifBlank { null } ?: habilitacion.estado
    val estilo = estiloEstado(estadoActual)
    val qrBitmap = remember(urlQr) { QrGenerator.generarImageBitmap(urlQr, 640) }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(FondoApp)
    ) {
        // Header oscuro
        Surface(
            color = CharcoalHeader,
            shadowElevation = 4.dp,
            modifier = Modifier.fillMaxWidth()
        ) {
            Column(modifier = Modifier.statusBarsPadding()) {
                BanderaBarraSuperior(tresTramos = false, altura = 4.dp)
                Row(
                    modifier = Modifier
                        .fillMaxWidth()
                        .padding(horizontal = 16.dp, vertical = 12.dp),
                    verticalAlignment = Alignment.CenterVertically,
                    horizontalArrangement = Arrangement.spacedBy(12.dp)
                ) {
                    Surface(
                        onClick = onVolver,
                        color = Color.White.copy(alpha = 0.08f),
                        shape = RoundedCornerShape(10.dp),
                        modifier = Modifier.size(44.dp)
                    ) {
                        Box(contentAlignment = Alignment.Center) {
                            Icon(Icons.AutoMirrored.Rounded.ArrowBack, contentDescription = "Volver", tint = Color.White)
                        }
                    }
                    Column(modifier = Modifier.weight(1f)) {
                        Text(
                            text = "VERIFICACIÓN PÚBLICA QR",
                            color = CelesteClaro,
                            fontSize = 11.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 1.sp
                        )
                        Text(
                            text = "Estado real en vivo",
                            color = Color.White,
                            fontSize = 17.sp,
                            fontWeight = FontWeight.Bold
                        )
                    }
                    Surface(
                        onClick = { if (!cargando) consultarEnVivo() },
                        color = Color.White.copy(alpha = 0.08f),
                        shape = RoundedCornerShape(8.dp),
                        modifier = Modifier.size(42.dp)
                    ) {
                        Box(contentAlignment = Alignment.Center) {
                            Icon(Icons.Rounded.Refresh, contentDescription = "Actualizar", tint = Color.White)
                        }
                    }
                }
            }
        }

        Column(
            modifier = Modifier
                .fillMaxSize()
                .verticalScroll(rememberScrollState())
                .padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(16.dp),
            horizontalAlignment = Alignment.CenterHorizontally
        ) {
            // Tarjeta principal con QR grande escaneable
            Surface(
                color = Color.White,
                shape = RoundedCornerShape(22.dp),
                border = BorderStroke(1.dp, BordeSuave),
                modifier = Modifier.fillMaxWidth()
            ) {
                Column(
                    modifier = Modifier.padding(22.dp),
                    horizontalAlignment = Alignment.CenterHorizontally,
                    verticalArrangement = Arrangement.spacedBy(14.dp)
                ) {
                    Row(
                        verticalAlignment = Alignment.CenterVertically,
                        horizontalArrangement = Arrangement.spacedBy(8.dp)
                    ) {
                        Icon(
                            imageVector = Icons.Rounded.VerifiedUser,
                            contentDescription = null,
                            tint = if (verificacion?.esValida == true) VerdeDot else AzulBoton,
                            modifier = Modifier.size(20.dp)
                        )
                        Text(
                            text = if (cargando) "CONSULTANDO EN VIVO..." else "ESTADO REAL EN VIVO",
                            fontSize = 12.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 0.9.sp,
                            color = TextoSecundario
                        )
                    }

                    PildoraEstado(estilo)

                    // Imagen QR nítida con borde suave
                    Surface(
                        color = Color.White,
                        shape = RoundedCornerShape(16.dp),
                        border = BorderStroke(2.dp, BordeSuave),
                        modifier = Modifier.padding(vertical = 4.dp)
                    ) {
                        Image(
                            bitmap = qrBitmap,
                            contentDescription = "Código QR de verificación pública",
                            modifier = Modifier
                                .size(240.dp)
                                .padding(12.dp)
                        )
                    }

                    Text(
                        text = "Escaneá este QR con cualquier cámara para verificar la vigencia y validez oficial de la habilitación en tiempo real.",
                        fontSize = 13.sp,
                        lineHeight = 19.sp,
                        color = TextoSecundario,
                        textAlign = TextAlign.Center
                    )

                    Surface(
                        color = FondoTarjetaHeader,
                        shape = RoundedCornerShape(10.dp),
                        border = BorderStroke(1.dp, BordeSuave),
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Column(
                            modifier = Modifier.padding(12.dp),
                            horizontalAlignment = Alignment.CenterHorizontally,
                            verticalArrangement = Arrangement.spacedBy(2.dp)
                        ) {
                            Text("CÓDIGO DE VERIFICACIÓN", fontSize = 10.sp, fontWeight = FontWeight.Bold, color = TextoMuted)
                            Text(
                                text = codigoQr,
                                fontFamily = FontFamily.Monospace,
                                fontSize = 16.sp,
                                fontWeight = FontWeight.Bold,
                                color = TextoPrincipal
                            )
                        }
                    }

                    if (errorMensaje != null) {
                        Surface(
                            color = RojoBg,
                            shape = RoundedCornerShape(10.dp),
                            border = BorderStroke(1.dp, RojoBd),
                            modifier = Modifier.fillMaxWidth()
                        ) {
                            Text(
                                text = errorMensaje!!,
                                color = RojoFg,
                                fontSize = 12.sp,
                                modifier = Modifier.padding(10.dp)
                            )
                        }
                    }
                }
            }

            // Resumen de datos verificados en vivo
            Surface(
                color = Color.White,
                shape = RoundedCornerShape(20.dp),
                border = BorderStroke(1.dp, BordeSuave),
                modifier = Modifier.fillMaxWidth()
            ) {
                Column(
                    modifier = Modifier.padding(18.dp),
                    verticalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    Text(
                        text = "DATOS VERIFICADOS EN VIVO",
                        fontSize = 12.sp,
                        fontWeight = FontWeight.Bold,
                        letterSpacing = 0.8.sp,
                        color = AzulBoton
                    )
                    HorizontalDivider(color = BordeSuave)
                    FilaDatoQr("Licencia Art. 10", verificacion?.numeroLicencia ?: habilitacion.numeroLicencia, mono = true)
                    FilaDatoQr("Expediente", verificacion?.numeroExpediente ?: habilitacion.numeroExpediente, mono = true)
                    FilaDatoQr("Titular", verificacion?.titularPublico ?: habilitacion.titularNombre)
                    FilaDatoQr("Vigencia", verificacion?.vigenciaTexto ?: habilitacion.vencimientoHabilitacion)
                    FilaDatoQr("Partido", verificacion?.partido ?: habilitacion.partido)
                }
            }

            // Botones de acción
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(10.dp)
            ) {
                OutlinedButton(
                    onClick = { if (!cargando) consultarEnVivo() },
                    modifier = Modifier
                        .weight(1f)
                        .height(48.dp),
                    shape = RoundedCornerShape(12.dp),
                    border = BorderStroke(1.5.dp, BordeBotonSecundario)
                ) {
                    Icon(Icons.Rounded.Refresh, contentDescription = null, modifier = Modifier.size(18.dp))
                    Spacer(modifier = Modifier.width(6.dp))
                    Text("Actualizar", fontWeight = FontWeight.Bold, fontSize = 13.sp)
                }
                Button(
                    onClick = {
                        val textoCompartir = "Verificación oficial de Transporte Escolar (Lic. ${verificacion?.numeroLicencia ?: habilitacion.numeroLicencia}): $urlQr"
                        val intent = Intent(Intent.ACTION_SEND).apply {
                            type = "text/plain"
                            putExtra(Intent.EXTRA_TEXT, textoCompartir)
                        }
                        context.startActivity(Intent.createChooser(intent, "Compartir verificación QR"))
                    },
                    modifier = Modifier
                        .weight(1f)
                        .height(48.dp),
                    shape = RoundedCornerShape(12.dp),
                    colors = ButtonDefaults.buttonColors(containerColor = AzulBoton)
                ) {
                    Icon(Icons.Rounded.Share, contentDescription = null, modifier = Modifier.size(18.dp))
                    Spacer(modifier = Modifier.width(6.dp))
                    Text("Compartir", fontWeight = FontWeight.Bold, fontSize = 13.sp)
                }
            }
        }
    }
}

@Composable
private fun FilaDatoQr(etiqueta: String, valor: String, mono: Boolean = false) {
    Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.SpaceBetween,
        verticalAlignment = Alignment.CenterVertically
    ) {
        Text(etiqueta, fontSize = 13.sp, color = TextoMuted)
        Text(
            text = valor,
            fontFamily = if (mono) FontFamily.Monospace else FontFamily.Default,
            fontSize = 13.sp,
            fontWeight = FontWeight.Bold,
            color = TextoPrincipal
        )
    }
}
