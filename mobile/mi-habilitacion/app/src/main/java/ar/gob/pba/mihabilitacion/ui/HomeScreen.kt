package ar.gob.pba.mihabilitacion.ui

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowForward
import androidx.compose.material.icons.automirrored.rounded.Logout
import androidx.compose.material.icons.rounded.Notifications
import androidx.compose.material.icons.rounded.Refresh
import androidx.compose.material.icons.rounded.Settings
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import ar.gob.pba.mihabilitacion.BuildConfig
import ar.gob.pba.mihabilitacion.data.ApiClient
import ar.gob.pba.mihabilitacion.data.HabilitacionDetalle
import ar.gob.pba.mihabilitacion.data.SesionContribuyente
import kotlinx.coroutines.launch

@Composable
fun HomeScreen(
    sesion: SesionContribuyente,
    apiClient: ApiClient,
    baseUrlActual: String,
    onCambiarBaseUrl: (String) -> Unit,
    noLeidasCount: Int,
    onAbrirNotificaciones: () -> Unit,
    onAbrirDetalle: (HabilitacionDetalle) -> Unit,
    onCerrarSesion: () -> Unit
) {
    val scope = rememberCoroutineScope()
    val esSuperAdmin = remember(sesion.rol) { sesion.rol.equals("SuperAdmin", ignoreCase = true) }
    var mostrarDialogoServidor by remember { mutableStateOf(false) }
    var urlInput by remember(baseUrlActual) { mutableStateOf(baseUrlActual) }
    var urlError by remember { mutableStateOf<String?>(null) }
    var habilitaciones by remember { mutableStateOf<List<HabilitacionDetalle>>(emptyList()) }
    var cargando by remember { mutableStateOf(true) }
    var errorMensaje by remember { mutableStateOf<String?>(null) }

    fun recargar() {
        cargando = true
        errorMensaje = null
        scope.launch {
            val res = apiClient.obtenerMisHabilitaciones(sesion.token)
            cargando = false
            res.onSuccess { lista ->
                habilitaciones = lista
            }.onFailure { err ->
                errorMensaje = err.message ?: "No se pudieron obtener tus habilitaciones."
            }
        }
    }

    LaunchedEffect(sesion.token) {
        recargar()
    }

    val primerNombre = remember(sesion.nombre) {
        val raw = sesion.nombre.trim()
        when {
            raw.contains(",") -> raw.substringAfter(",").trim().split(" ").firstOrNull().orEmpty()
            else -> raw.split(" ").firstOrNull().orEmpty()
        }.lowercase().replaceFirstChar { it.uppercase() }.ifBlank { "Transportista" }
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(FondoApp)
    ) {
        // Header fijo oscuro Lanús Gobierno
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
                    IconoChevronLanus(tamanoCaja = 40.dp, radio = 10.dp)
                    Column(modifier = Modifier.weight(1f)) {
                        Text(
                            text = "LANÚS GOBIERNO",
                            color = CelesteClaro,
                            fontSize = 10.5.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 1.1.sp
                        )
                        Text(
                            text = "Mi Habilitación",
                            color = Color.White,
                            fontSize = 17.sp,
                            fontWeight = FontWeight.Bold
                        )
                    }
                    if (esSuperAdmin) {
                        Surface(
                            onClick = {
                                urlError = null
                                urlInput = baseUrlActual
                                mostrarDialogoServidor = true
                            },
                            color = Color.White.copy(alpha = 0.08f),
                            shape = RoundedCornerShape(10.dp)
                        ) {
                            Icon(
                                imageVector = Icons.Rounded.Settings,
                                contentDescription = "Configurar servidor (SuperAdmin)",
                                tint = CelesteClaro,
                                modifier = Modifier.padding(10.dp).size(20.dp)
                            )
                        }
                    }
                    Surface(
                        onClick = onAbrirNotificaciones,
                        color = Color.White.copy(alpha = 0.08f),
                        shape = RoundedCornerShape(8.dp),
                        border = BorderStroke(1.dp, Color(0x5994A3B8)),
                        modifier = Modifier.size(42.dp)
                    ) {
                        Box(contentAlignment = Alignment.Center) {
                            Icon(
                                imageVector = Icons.Rounded.Notifications,
                                contentDescription = "Notificaciones",
                                tint = Color.White,
                                modifier = Modifier.size(19.dp)
                            )
                            if (noLeidasCount > 0) {
                                Box(
                                    modifier = Modifier
                                        .align(Alignment.TopEnd)
                                        .padding(6.dp)
                                        .size(8.dp)
                                        .clip(RoundedCornerShape(999.dp))
                                        .background(CelesteLanus)
                                )
                            }
                        }
                    }
                    Surface(
                        onClick = { if (!cargando) recargar() },
                        color = Color.White.copy(alpha = 0.08f),
                        shape = RoundedCornerShape(8.dp),
                        border = BorderStroke(1.dp, Color(0x5994A3B8)),
                        modifier = Modifier.size(42.dp)
                    ) {
                        Box(contentAlignment = Alignment.Center) {
                            Icon(
                                imageVector = Icons.Rounded.Refresh,
                                contentDescription = "Actualizar",
                                tint = Color.White,
                                modifier = Modifier.size(19.dp)
                            )
                        }
                    }
                    Surface(
                        onClick = onCerrarSesion,
                        color = Color.White.copy(alpha = 0.08f),
                        shape = RoundedCornerShape(8.dp),
                        border = BorderStroke(1.dp, Color(0x5994A3B8)),
                        modifier = Modifier.height(42.dp)
                    ) {
                        Row(
                            modifier = Modifier.padding(horizontal = 12.dp),
                            verticalAlignment = Alignment.CenterVertically,
                            horizontalArrangement = Arrangement.spacedBy(6.dp)
                        ) {
                            Icon(
                                imageVector = Icons.AutoMirrored.Rounded.Logout,
                                contentDescription = "Salir",
                                tint = Color.White,
                                modifier = Modifier.size(17.dp)
                            )
                            Text("Salir", color = Color.White, fontSize = 13.sp, fontWeight = FontWeight.SemiBold)
                        }
                    }
                }
            }
        }

        LazyColumn(
            modifier = Modifier
                .fillMaxSize()
                .weight(1f),
            contentPadding = PaddingValues(horizontal = 16.dp, vertical = 22.dp),
            verticalArrangement = Arrangement.spacedBy(16.dp)
        ) {
            // Saludo + CUIT
            item {
                Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                    Text(
                        text = "PORTAL DEL TRANSPORTISTA · ${sesion.partido.uppercase()}",
                        fontSize = 12.sp,
                        fontWeight = FontWeight.Bold,
                        letterSpacing = 1.sp,
                        color = AzulBoton
                    )
                    Text(
                        text = "Hola, $primerNombre",
                        fontSize = 28.sp,
                        fontWeight = FontWeight.Bold, fontFamily = Sora,
                        color = TextoPrincipal
                    )
                    Text(
                        text = "Consultá el estado de tus expedientes, unidades habilitadas, vencimientos y credenciales oficiales.",
                        fontSize = 15.sp,
                        lineHeight = 22.sp,
                        color = TextoSecundario
                    )
                    if (sesion.cuitCuil.isNotBlank()) {
                        Spacer(modifier = Modifier.height(4.dp))
                        Surface(
                            color = Color.White,
                            shape = RoundedCornerShape(10.dp),
                            border = BorderStroke(1.dp, BordeSuave)
                        ) {
                            Row(
                                modifier = Modifier.padding(horizontal = 12.dp, vertical = 8.dp),
                                horizontalArrangement = Arrangement.spacedBy(6.dp),
                                verticalAlignment = Alignment.CenterVertically
                            ) {
                                Text("CUIT/CUIL vinculado:", fontSize = 12.sp, color = TextoMuted)
                                Text(
                                    text = sesion.cuitCuil,
                                    fontFamily = PlexMono,
                                    fontSize = 13.sp,
                                    fontWeight = FontWeight.SemiBold,
                                    color = TextoPrincipal
                                )
                            }
                        }
                    }
                }
            }

            item {
                Text(
                    text = "EXPEDIENTES (${habilitaciones.size})",
                    fontSize = 12.sp,
                    fontWeight = FontWeight.Bold,
                    letterSpacing = 0.9.sp,
                    color = TextoSecundario
                )
            }

            when {
                cargando -> {
                    item {
                        Box(
                            modifier = Modifier
                                .fillMaxWidth()
                                .padding(vertical = 48.dp),
                            contentAlignment = Alignment.Center
                        ) {
                            Column(
                                horizontalAlignment = Alignment.CenterHorizontally,
                                verticalArrangement = Arrangement.spacedBy(10.dp)
                            ) {
                                CircularProgressIndicator(color = CelesteLanus)
                                Text("Cargando tus expedientes...", fontSize = 13.sp, color = TextoSecundario)
                            }
                        }
                    }
                }

                errorMensaje != null -> {
                    item {
                        Surface(
                            color = RojoBg,
                            shape = RoundedCornerShape(16.dp),
                            border = BorderStroke(1.dp, RojoBd),
                            modifier = Modifier.fillMaxWidth()
                        ) {
                            Column(
                                modifier = Modifier.padding(18.dp),
                                verticalArrangement = Arrangement.spacedBy(12.dp)
                            ) {
                                Text(errorMensaje!!, color = RojoFg, fontSize = 14.sp, fontWeight = FontWeight.Medium)
                                Button(
                                    onClick = { recargar() },
                                    colors = ButtonDefaults.buttonColors(containerColor = AzulBoton)
                                ) {
                                    Text("Reintentar")
                                }
                            }
                        }
                    }
                }

                habilitaciones.isEmpty() -> {
                    item {
                        Surface(
                            color = Color.White,
                            shape = RoundedCornerShape(20.dp),
                            border = BorderStroke(1.dp, BordeSuave),
                            modifier = Modifier.fillMaxWidth()
                        ) {
                            Text(
                                text = "No se encontraron expedientes asociados a tu cuenta.",
                                color = TextoSecundario,
                                fontSize = 14.sp,
                                modifier = Modifier.padding(20.dp)
                            )
                        }
                    }
                }

                else -> {
                    items(habilitaciones, key = { it.id.ifBlank { it.numeroExpediente } }) { hab ->
                        TarjetaExpediente(hab = hab, onClick = { onAbrirDetalle(hab) })
                    }
                }
            }
        }
        if (esSuperAdmin && mostrarDialogoServidor) {
            AlertDialog(
                onDismissRequest = { mostrarDialogoServidor = false },
                title = { Text("Configurar servidor (SuperAdmin)", fontWeight = FontWeight.Bold, fontSize = 16.sp) },
                text = {
                    Column(verticalArrangement = Arrangement.spacedBy(10.dp)) {
                        OutlinedTextField(
                            value = urlInput,
                            onValueChange = {
                                urlInput = it
                                urlError = null
                            },
                            label = { Text("URL base HTTPS") },
                            singleLine = true,
                            modifier = Modifier.fillMaxWidth()
                        )
                        if (urlError != null) {
                            Text(urlError!!, color = RojoFg, fontSize = 12.sp)
                        }
                        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                            OutlinedButton(
                                onClick = { urlInput = BuildConfig.DEFAULT_BASE_URL; urlError = null },
                                modifier = Modifier.weight(1f)
                            ) { Text("AWS Prod", fontSize = 12.sp) }
                            if (BuildConfig.DEBUG) {
                                OutlinedButton(
                                    onClick = { urlInput = "http://10.0.2.2:5080"; urlError = null },
                                    modifier = Modifier.weight(1f)
                                ) { Text("Emulador", fontSize = 12.sp) }
                            }
                        }
                    }
                },
                confirmButton = {
                    Button(
                        onClick = {
                            val limpia = urlInput.trim().trimEnd('/')
                            val esValida = limpia.startsWith("https://", ignoreCase = true)
                                || (BuildConfig.DEBUG && limpia.startsWith("http://", ignoreCase = true))
                            if (!esValida) {
                                urlError = "En producción solo se permiten URLs con https://"
                                return@Button
                            }
                            onCambiarBaseUrl(limpia)
                            mostrarDialogoServidor = false
                        },
                        colors = ButtonDefaults.buttonColors(containerColor = AzulBoton)
                    ) { Text("Guardar") }
                },
                dismissButton = {
                    TextButton(onClick = { mostrarDialogoServidor = false }) { Text("Cancelar") }
                }
            )
        }
    }
}

@Composable
private fun TarjetaExpediente(
    hab: HabilitacionDetalle,
    onClick: () -> Unit
) {
    val estilo = estiloEstado(hab.estado)
    val totalDocs = hab.checklist.size
    val presentados = hab.checklist.count { it.presentado }
    val faltantes = (totalDocs - presentados).coerceAtLeast(0)
    val pctFloat = if (totalDocs > 0) presentados.toFloat() / totalDocs.toFloat() else 0f
    val pctInt = (pctFloat * 100).toInt()
    val completa = totalDocs > 0 && faltantes == 0

    Surface(
        color = Color.White,
        shape = RoundedCornerShape(20.dp),
        border = BorderStroke(1.dp, BordeSuave),
        modifier = Modifier
            .fillMaxWidth()
            .clickable(onClick = onClick)
    ) {
        Column(modifier = Modifier.fillMaxWidth()) {
            // Cabecera gris clara de la tarjeta
            Column(
                modifier = Modifier
                    .fillMaxWidth()
                    .background(FondoTarjetaHeader)
                    .padding(horizontal = 18.dp, vertical = 16.dp),
                verticalArrangement = Arrangement.spacedBy(6.dp)
            ) {
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.SpaceBetween,
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Text(
                        text = "EXPEDIENTE",
                        fontSize = 12.sp,
                        fontWeight = FontWeight.Bold,
                        letterSpacing = 1.sp,
                        color = AzulBoton
                    )
                    PildoraEstado(estilo)
                }
                Text(
                    text = hab.numeroExpediente,
                    fontFamily = PlexMono,
                    fontSize = 18.sp,
                    fontWeight = FontWeight.SemiBold,
                    color = TextoPrincipal
                )
                Text(
                    text = hab.titularNombre.uppercase(),
                    fontSize = 14.sp,
                    fontWeight = FontWeight.SemiBold,
                    color = TextoSecundario
                )
            }

            HorizontalDivider(color = BordeSuave)

            // Cuerpo de la tarjeta
            Column(
                modifier = Modifier.padding(18.dp),
                verticalArrangement = Arrangement.spacedBy(16.dp)
            ) {
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.spacedBy(16.dp)
                ) {
                    Column(modifier = Modifier.weight(1f)) {
                        Text(
                            text = "LICENCIA ART. 10",
                            fontSize = 11.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 0.6.sp,
                            color = TextoMuted
                        )
                        Spacer(modifier = Modifier.height(2.dp))
                        Text(
                            text = hab.numeroLicencia,
                            fontFamily = PlexMono,
                            fontSize = 15.sp,
                            fontWeight = FontWeight.SemiBold,
                            color = TextoPrincipal
                        )
                    }
                    Column(modifier = Modifier.weight(1f)) {
                        Text(
                            text = "VENCIMIENTO",
                            fontSize = 11.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 0.6.sp,
                            color = TextoMuted
                        )
                        Spacer(modifier = Modifier.height(2.dp))
                        Text(
                            text = hab.vencimientoHabilitacion,
                            fontSize = 15.sp,
                            fontWeight = FontWeight.SemiBold,
                            color = TextoPrincipal
                        )
                    }
                }

                if (totalDocs > 0) {
                    Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.SpaceBetween
                        ) {
                            Text(
                                text = "CHECKLIST DOCUMENTAL",
                                fontSize = 11.sp,
                                fontWeight = FontWeight.Bold,
                                letterSpacing = 0.6.sp,
                                color = TextoMuted
                            )
                            Text(
                                text = "$presentados / $totalDocs ($pctInt%)",
                                fontSize = 12.sp,
                                fontWeight = FontWeight.Bold,
                                color = TextoPrincipal
                            )
                        }
                        Box(
                            modifier = Modifier
                                .fillMaxWidth()
                                .height(8.dp)
                                .clip(RoundedCornerShape(999.dp))
                                .background(BordeSuave)
                        ) {
                            Box(
                                modifier = Modifier
                                    .fillMaxHeight()
                                    .fillMaxWidth(pctFloat.coerceIn(0f, 1f))
                                    .clip(RoundedCornerShape(999.dp))
                                    .background(if (completa) VerdeDot else AzulBoton)
                            )
                        }
                        Text(
                            text = if (completa) "Documentación completa" else "Faltan $faltantes requisito(s)",
                            fontSize = 12.sp,
                            fontWeight = FontWeight.SemiBold,
                            color = if (completa) VerdeFg else AmbarFg
                        )
                    }
                }

                if (hab.unidades.isNotEmpty()) {
                    Row(
                        modifier = Modifier
                            .fillMaxWidth()
                            .horizontalScroll(rememberScrollState()),
                        horizontalArrangement = Arrangement.spacedBy(8.dp)
                    ) {
                        hab.unidades.forEach { u ->
                            ChapaPatenteArgentina(dominio = u.dominio)
                        }
                    }
                }

                HorizontalDivider(color = BordeSuave)

                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.SpaceBetween,
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Text(
                        text = "Ver credencial y detalle",
                        color = AzulBoton,
                        fontSize = 14.sp,
                        fontWeight = FontWeight.Bold
                    )
                    Icon(
                        imageVector = Icons.AutoMirrored.Rounded.ArrowForward,
                        contentDescription = null,
                        tint = AzulBoton,
                        modifier = Modifier.size(20.dp)
                    )
                }
            }
        }
    }
}
