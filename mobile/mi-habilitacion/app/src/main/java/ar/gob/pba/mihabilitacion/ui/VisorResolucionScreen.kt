package ar.gob.pba.mihabilitacion.ui

import android.content.Intent
import android.graphics.Bitmap
import android.graphics.Color as AndroidColor
import android.graphics.pdf.PdfRenderer
import android.os.ParcelFileDescriptor
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material.icons.rounded.Description
import androidx.compose.material.icons.rounded.Share
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.ImageBitmap
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.core.content.FileProvider
import ar.gob.pba.mihabilitacion.data.ApiClient
import ar.gob.pba.mihabilitacion.data.HabilitacionDetalle
import ar.gob.pba.mihabilitacion.data.SesionContribuyente
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.io.File
import java.security.MessageDigest

@Composable
fun VisorResolucionScreen(
    habilitacion: HabilitacionDetalle,
    sesion: SesionContribuyente,
    apiClient: ApiClient,
    onVolver: () -> Unit
) {
    val context = LocalContext.current
    var cargando by remember { mutableStateOf(true) }
    var errorMensaje by remember { mutableStateOf<String?>(null) }
    var paginas by remember { mutableStateOf<List<ImageBitmap>>(emptyList()) }
    var archivoLocal by remember { mutableStateOf<File?>(null) }
    var verificacionFirma by remember { mutableStateOf<EstadoVerificacionFirma>(EstadoVerificacionFirma.Verificando) }

    LaunchedEffect(habilitacion.id) {
        cargando = true
        errorMensaje = null
        val res = apiClient.descargarResolucionPdf(sesion.token, habilitacion.id)
        res.onSuccess { bytes ->
            try {
                val nombre = habilitacion.resolucionPdfNombre
                    .ifBlank { "resolucion-${habilitacion.id}.pdf" }
                    .replace(Regex("[^a-zA-Z0-9._-]"), "_")
                val dirResoluciones = File(context.cacheDir, "resoluciones").apply { mkdirs() }
                val file = File(dirResoluciones, nombre)
                withContext(Dispatchers.IO) {
                    file.writeBytes(bytes)
                }
                archivoLocal = file
                paginas = renderizarPaginasPdf(file)
                verificacionFirma = EstadoVerificacionFirma.Verificando
                val hashLocal = withContext(Dispatchers.Default) { sha256Hex(bytes) }
                apiClient.verificarFirmaResolucion(sesion.token, habilitacion.id)
                    .onSuccess { firma ->
                        verificacionFirma = EstadoVerificacionFirma.Resultado(
                            firma = firma,
                            copiaCoincide = firma.sha256.equals(hashLocal, ignoreCase = true)
                        )
                    }
                    .onFailure { err ->
                        verificacionFirma = EstadoVerificacionFirma.SinRespuesta(
                            err.message ?: "El servidor no respondió. Probá de nuevo más tarde."
                        )
                    }
            } catch (e: Exception) {
                errorMensaje = "No se pudo abrir el PDF: ${e.message ?: "formato inválido."}"
            }
        }.onFailure { err ->
            errorMensaje = err.message ?: "Esta habilitación todavía no tiene una resolución en PDF disponible."
        }
        cargando = false
    }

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
                            text = "VISOR DE RESOLUCIÓN PDF",
                            color = CelesteClaro,
                            fontSize = 11.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 1.sp
                        )
                        Text(
                            text = habilitacion.numeroResolucion.ifBlank { "Expediente ${habilitacion.numeroExpediente}" },
                            color = Color.White,
                            fontSize = 16.sp,
                            fontWeight = FontWeight.Bold,
                            maxLines = 1
                        )
                    }
                    if (archivoLocal != null) {
                        Surface(
                            onClick = {
                                val file = archivoLocal ?: return@Surface
                                val uri = FileProvider.getUriForFile(
                                    context,
                                    "${context.packageName}.fileprovider",
                                    file
                                )
                                val intent = Intent(Intent.ACTION_SEND).apply {
                                    type = "application/pdf"
                                    putExtra(Intent.EXTRA_STREAM, uri)
                                    addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION)
                                }
                                context.startActivity(Intent.createChooser(intent, "Compartir resolución PDF"))
                            },
                            color = Color.White.copy(alpha = 0.08f),
                            shape = RoundedCornerShape(8.dp),
                            modifier = Modifier.size(42.dp)
                        ) {
                            Box(contentAlignment = Alignment.Center) {
                                Icon(Icons.Rounded.Share, contentDescription = "Compartir PDF", tint = Color.White)
                            }
                        }
                    }
                }
            }
        }

        when {
            cargando -> {
                Box(modifier = Modifier.fillMaxSize(), contentAlignment = Alignment.Center) {
                    Column(
                        horizontalAlignment = Alignment.CenterHorizontally,
                        verticalArrangement = Arrangement.spacedBy(12.dp)
                    ) {
                        CircularProgressIndicator(color = CelesteLanus)
                        Text("Descargando resolución oficial...", fontSize = 14.sp, color = TextoSecundario)
                    }
                }
            }

            errorMensaje != null -> {
                Box(
                    modifier = Modifier
                        .fillMaxSize()
                        .padding(20.dp),
                    contentAlignment = Alignment.Center
                ) {
                    Surface(
                        color = Color.White,
                        shape = RoundedCornerShape(20.dp),
                        border = BorderStroke(1.dp, BordeSuave),
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Column(
                            modifier = Modifier.padding(24.dp),
                            horizontalAlignment = Alignment.CenterHorizontally,
                            verticalArrangement = Arrangement.spacedBy(12.dp)
                        ) {
                            Icon(
                                imageVector = Icons.Rounded.Description,
                                contentDescription = null,
                                tint = TextoMuted,
                                modifier = Modifier.size(48.dp)
                            )
                            Text(
                                text = "Resolución PDF no disponible",
                                fontSize = 18.sp,
                                fontWeight = FontWeight.Bold,
                                color = TextoPrincipal
                            )
                            Text(
                                text = errorMensaje!!,
                                fontSize = 14.sp,
                                color = TextoSecundario,
                                textAlign = TextAlign.Center
                            )
                            Button(
                                onClick = onVolver,
                                colors = ButtonDefaults.buttonColors(containerColor = AzulBoton)
                            ) {
                                Text("Volver al expediente")
                            }
                        }
                    }
                }
            }

            else -> {
                LazyColumn(
                    modifier = Modifier.fillMaxSize(),
                    contentPadding = PaddingValues(16.dp),
                    verticalArrangement = Arrangement.spacedBy(14.dp)
                ) {
                    item {
                        TarjetaFirmaDigital(verificacionFirma)
                    }
                    item {
                        Text(
                            text = "DOCUMENTO OFICIAL (${paginas.size} PÁGINA${if (paginas.size == 1) "" else "S"})",
                            fontSize = 12.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 0.8.sp,
                            color = TextoSecundario
                        )
                    }
                    itemsIndexed(paginas) { idx, bmp ->
                        Surface(
                            color = Color.White,
                            shape = RoundedCornerShape(14.dp),
                            border = BorderStroke(1.dp, BordeSuave),
                            shadowElevation = 2.dp,
                            modifier = Modifier.fillMaxWidth()
                        ) {
                            Column {
                                Image(
                                    bitmap = bmp,
                                    contentDescription = "Página ${idx + 1}",
                                    contentScale = ContentScale.FillWidth,
                                    modifier = Modifier.fillMaxWidth()
                                )
                                Text(
                                    text = "Página ${idx + 1} de ${paginas.size}",
                                    fontSize = 11.sp,
                                    color = TextoMuted,
                                    textAlign = TextAlign.Center,
                                    modifier = Modifier
                                        .fillMaxWidth()
                                        .padding(vertical = 6.dp)
                                )
                            }
                        }
                    }
                }
            }
        }
    }
}

private suspend fun renderizarPaginasPdf(file: File): List<ImageBitmap> = withContext(Dispatchers.IO) {
    val lista = mutableListOf<ImageBitmap>()
    val pfd = ParcelFileDescriptor.open(file, ParcelFileDescriptor.MODE_READ_ONLY)
    pfd.use { descriptor ->
        PdfRenderer(descriptor).use { renderer ->
            for (i in 0 until renderer.pageCount) {
                renderer.openPage(i).use { page ->
                    val escala = 2
                    val width = (page.width * escala).coerceAtMost(1600)
                    val height = (page.height * escala).coerceAtMost(2400)
                    val bmp = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888)
                    bmp.eraseColor(AndroidColor.WHITE)
                    page.render(bmp, null, null, PdfRenderer.Page.RENDER_MODE_FOR_DISPLAY)
                    lista.add(bmp.asImageBitmap())
                }
            }
        }
    }
    lista
}

private fun sha256Hex(bytes: ByteArray): String =
    MessageDigest.getInstance("SHA-256").digest(bytes).joinToString("") { "%02x".format(it) }
