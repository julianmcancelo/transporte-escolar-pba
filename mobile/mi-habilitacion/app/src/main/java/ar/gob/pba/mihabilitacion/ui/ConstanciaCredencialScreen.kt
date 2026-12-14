package ar.gob.pba.mihabilitacion.ui

import android.content.Context
import android.graphics.Canvas
import android.graphics.Color as AndroidColor
import android.graphics.Paint
import android.graphics.RectF
import android.graphics.Typeface
import android.os.Bundle
import android.os.CancellationSignal
import android.os.ParcelFileDescriptor
import android.print.PageRange
import android.print.PrintAttributes
import android.print.PrintDocumentAdapter
import android.print.PrintDocumentInfo
import android.print.PrintManager
import android.print.pdf.PrintedPdfDocument
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material.icons.rounded.Print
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
import java.io.FileOutputStream

@Composable
fun ConstanciaCredencialScreen(
    habilitacion: HabilitacionDetalle,
    apiClient: ApiClient,
    onVolver: () -> Unit
) {
    val context = LocalContext.current
    val estilo = estiloEstado(habilitacion.estado)
    val urlQr = apiClient.urlVerificacionPublica(habilitacion.id)
    val qrImage = remember(urlQr) { QrGenerator.generarImageBitmap(urlQr, 512) }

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
                            text = "CONSTANCIA Y CREDENCIAL QR",
                            color = CelesteClaro,
                            fontSize = 11.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 1.sp
                        )
                        Text(
                            text = "Licencia ${habilitacion.numeroLicencia}",
                            color = Color.White,
                            fontSize = 17.sp,
                            fontWeight = FontWeight.Bold
                        )
                    }
                }
            }
        }

        Column(
            modifier = Modifier
                .fillMaxSize()
                .verticalScroll(rememberScrollState())
                .padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(16.dp)
        ) {
            // Credencial oficial completa con QR integrado
            Surface(
                color = Color.White,
                shape = RoundedCornerShape(22.dp),
                border = BorderStroke(1.5.dp, BordeSuave),
                shadowElevation = 3.dp,
                modifier = Modifier.fillMaxWidth()
            ) {
                Column(modifier = Modifier.fillMaxWidth()) {
                    // Cabecera oficial oscura de la credencial
                    Box(
                        modifier = Modifier
                            .fillMaxWidth()
                            .background(CharcoalHeader)
                    ) {
                        Column {
                            BanderaBarraSuperior(tresTramos = true, altura = 5.dp)
                            Row(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .padding(16.dp),
                                verticalAlignment = Alignment.CenterVertically,
                                horizontalArrangement = Arrangement.SpaceBetween
                            ) {
                                Row(
                                    verticalAlignment = Alignment.CenterVertically,
                                    horizontalArrangement = Arrangement.spacedBy(10.dp)
                                ) {
                                    IconoChevronLanus(tamanoCaja = 36.dp, radio = 9.dp)
                                    Column {
                                        Text(
                                            text = "LANÚS GOBIERNO",
                                            color = CelesteClaro,
                                            fontSize = 10.sp,
                                            fontWeight = FontWeight.Bold,
                                            letterSpacing = 1.sp
                                        )
                                        Text(
                                            text = "TRANSPORTE ESCOLAR",
                                            color = Color.White,
                                            fontSize = 13.sp,
                                            fontWeight = FontWeight.ExtraBold
                                        )
                                    }
                                }
                                PildoraEstado(estilo)
                            }
                        }
                    }

                    // Cuerpo de la constancia + QR
                    Column(
                        modifier = Modifier.padding(18.dp),
                        verticalArrangement = Arrangement.spacedBy(14.dp)
                    ) {
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.spacedBy(14.dp),
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            Column(
                                modifier = Modifier.weight(1f),
                                verticalArrangement = Arrangement.spacedBy(4.dp)
                            ) {
                                Text("LICENCIA ART. 10", fontSize = 10.sp, fontWeight = FontWeight.Bold, color = TextoMuted)
                                Text(
                                    text = habilitacion.numeroLicencia,
                                    fontFamily = FontFamily.Monospace,
                                    fontSize = 22.sp,
                                    fontWeight = FontWeight.ExtraBold,
                                    color = AzulBoton
                                )
                                Text(
                                    text = habilitacion.titularNombre.uppercase(),
                                    fontSize = 14.sp,
                                    fontWeight = FontWeight.Bold,
                                    color = TextoPrincipal
                                )
                                Text(
                                    text = "CUIT: ${habilitacion.cuitCuil}",
                                    fontFamily = FontFamily.Monospace,
                                    fontSize = 12.sp,
                                    color = TextoSecundario
                                )
                            }

                            // QR oficial incrustado
                            Surface(
                                color = Color.White,
                                shape = RoundedCornerShape(12.dp),
                                border = BorderStroke(1.5.dp, BordeSuave)
                            ) {
                                Image(
                                    bitmap = qrImage,
                                    contentDescription = "QR de constancia oficial",
                                    modifier = Modifier
                                        .size(112.dp)
                                        .padding(6.dp)
                                )
                            }
                        }

                        HorizontalDivider(color = BordeSuave)

                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.spacedBy(12.dp)
                        ) {
                            Column(modifier = Modifier.weight(1f)) {
                                Text("EXPEDIENTE", fontSize = 10.sp, fontWeight = FontWeight.Bold, color = TextoMuted)
                                Text(
                                    text = habilitacion.numeroExpediente,
                                    fontFamily = FontFamily.Monospace,
                                    fontSize = 13.sp,
                                    fontWeight = FontWeight.SemiBold,
                                    color = TextoPrincipal
                                )
                            }
                            Column(modifier = Modifier.weight(1f)) {
                                Text("VENCIMIENTO", fontSize = 10.sp, fontWeight = FontWeight.Bold, color = TextoMuted)
                                Text(
                                    text = habilitacion.vencimientoHabilitacion,
                                    fontSize = 13.sp,
                                    fontWeight = FontWeight.SemiBold,
                                    color = TextoPrincipal
                                )
                            }
                        }

                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.spacedBy(12.dp)
                        ) {
                            Column(modifier = Modifier.weight(1f)) {
                                Text("PARTIDO", fontSize = 10.sp, fontWeight = FontWeight.Bold, color = TextoMuted)
                                Text(habilitacion.partido, fontSize = 13.sp, fontWeight = FontWeight.SemiBold, color = TextoPrincipal)
                            }
                            Column(modifier = Modifier.weight(1f)) {
                                Text("RESOLUCIÓN", fontSize = 10.sp, fontWeight = FontWeight.Bold, color = TextoMuted)
                                Text(
                                    text = habilitacion.numeroResolucion.ifBlank { "En trámite" },
                                    fontFamily = FontFamily.Monospace,
                                    fontSize = 13.sp,
                                    fontWeight = FontWeight.SemiBold,
                                    color = AzulBoton
                                )
                            }
                        }

                        if (habilitacion.unidades.isNotEmpty()) {
                            HorizontalDivider(color = BordeSuave)
                            Text("UNIDADES HABILITADAS", fontSize = 10.sp, fontWeight = FontWeight.Bold, color = TextoMuted)
                            Row(
                                modifier = Modifier.fillMaxWidth(),
                                horizontalArrangement = Arrangement.spacedBy(8.dp)
                            ) {
                                habilitacion.unidades.take(3).forEach { u ->
                                    ChapaPatenteArgentina(dominio = u.dominio)
                                }
                            }
                        }

                        Text(
                            text = "Resolución N° 122/2018 SSTRANSPMIYSPGP · Dirección General de Movilidad y Transporte",
                            fontSize = 11.sp,
                            color = TextoMuted,
                            textAlign = TextAlign.Center,
                            modifier = Modifier.fillMaxWidth()
                        )
                    }
                }
            }

            // Botón nativo de impresión / guardado en PDF
            Button(
                onClick = { imprimirConstanciaPdf(context, habilitacion, urlQr) },
                modifier = Modifier
                    .fillMaxWidth()
                    .height(54.dp),
                shape = RoundedCornerShape(14.dp),
                colors = ButtonDefaults.buttonColors(containerColor = AzulBoton)
            ) {
                Icon(Icons.Rounded.Print, contentDescription = null, modifier = Modifier.size(20.dp))
                Spacer(modifier = Modifier.width(8.dp))
                Text("Imprimir o guardar constancia PDF", fontSize = 15.sp, fontWeight = FontWeight.Bold)
            }
        }
    }
}

private fun imprimirConstanciaPdf(
    context: Context,
    hab: HabilitacionDetalle,
    urlQr: String
) {
    val printManager = context.getSystemService(Context.PRINT_SERVICE) as? PrintManager ?: return
    val jobName = "Constancia_${hab.numeroLicencia.replace(' ', '_')}"
    printManager.print(
        jobName,
        ConstanciaPrintAdapter(context, hab, urlQr),
        PrintAttributes.Builder()
            .setMediaSize(PrintAttributes.MediaSize.ISO_A4)
            .setColorMode(PrintAttributes.COLOR_MODE_COLOR)
            .build()
    )
}

private class ConstanciaPrintAdapter(
    private val context: Context,
    private val hab: HabilitacionDetalle,
    private val urlQr: String
) : PrintDocumentAdapter() {

    private var pdfDocument: PrintedPdfDocument? = null

    override fun onLayout(
        oldAttributes: PrintAttributes?,
        newAttributes: PrintAttributes,
        cancellationSignal: CancellationSignal?,
        callback: LayoutResultCallback,
        extras: Bundle?
    ) {
        pdfDocument = PrintedPdfDocument(context, newAttributes)
        if (cancellationSignal?.isCanceled == true) {
            callback.onLayoutCancelled()
            return
        }
        val info = PrintDocumentInfo.Builder("Constancia_${hab.numeroLicencia}.pdf")
            .setContentType(PrintDocumentInfo.CONTENT_TYPE_DOCUMENT)
            .setPageCount(1)
            .build()
        callback.onLayoutFinished(info, true)
    }

    override fun onWrite(
        pages: Array<out PageRange>,
        destination: ParcelFileDescriptor,
        cancellationSignal: CancellationSignal?,
        callback: WriteResultCallback
    ) {
        val doc = pdfDocument ?: return
        val page = doc.startPage(0)
        dibujarConstanciaEnCanvas(page.canvas, hab, urlQr)
        doc.finishPage(page)

        try {
            FileOutputStream(destination.fileDescriptor).use { out ->
                doc.writeTo(out)
            }
            callback.onWriteFinished(arrayOf(PageRange.ALL_PAGES))
        } catch (e: Exception) {
            callback.onWriteFailed(e.message)
        } finally {
            doc.close()
            pdfDocument = null
        }
    }

    private fun dibujarConstanciaEnCanvas(canvas: Canvas, hab: HabilitacionDetalle, urlQr: String) {
        val w = canvas.width.toFloat()
        val margin = 40f

        // Cabecera oscura
        val bgHeader = Paint().apply { color = AndroidColor.parseColor("#2B3034") }
        canvas.drawRect(margin, margin, w - margin, margin + 92f, bgHeader)

        // Barra celeste
        val celeste = Paint().apply { color = AndroidColor.parseColor("#009FE3") }
        canvas.drawRect(margin, margin, w - margin, margin + 8f, celeste)

        val pTitle = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            color = AndroidColor.WHITE
            textSize = 20f
            typeface = Typeface.create(Typeface.DEFAULT, Typeface.BOLD)
        }
        val pSub = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            color = AndroidColor.parseColor("#7FD3F7")
            textSize = 11f
            typeface = Typeface.create(Typeface.DEFAULT, Typeface.BOLD)
        }
        canvas.drawText("LANÚS GOBIERNO · DIRECCIÓN GENERAL DE MOVILIDAD Y TRANSPORTE", margin + 18f, margin + 36f, pSub)
        canvas.drawText("CONSTANCIA OFICIAL DE HABILITACIÓN", margin + 18f, margin + 68f, pTitle)

        // Borde del cuerpo
        val borderPaint = Paint().apply {
            color = AndroidColor.parseColor("#DCE3E8")
            style = Paint.Style.STROKE
            strokeWidth = 2f
        }
        canvas.drawRect(margin, margin + 92f, w - margin, margin + 430f, borderPaint)

        val pLabel = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            color = AndroidColor.parseColor("#55616A")
            textSize = 10f
            typeface = Typeface.create(Typeface.DEFAULT, Typeface.BOLD)
        }
        val pVal = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            color = AndroidColor.parseColor("#1B2328")
            textSize = 15f
            typeface = Typeface.create(Typeface.DEFAULT, Typeface.BOLD)
        }
        val pLic = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            color = AndroidColor.parseColor("#00699C")
            textSize = 24f
            typeface = Typeface.create(Typeface.MONOSPACE, Typeface.BOLD)
        }

        var y = margin + 126f
        canvas.drawText("LICENCIA ART. 10", margin + 20f, y, pLabel)
        y += 28f
        canvas.drawText(hab.numeroLicencia, margin + 20f, y, pLic)
        y += 24f
        canvas.drawText("ESTADO: ${hab.estado.replace('_', ' ')}", margin + 20f, y, pVal)
        y += 28f
        canvas.drawText("TITULAR", margin + 20f, y, pLabel)
        y += 18f
        canvas.drawText(hab.titularNombre.uppercase(), margin + 20f, y, pVal)
        y += 24f
        canvas.drawText("CUIT/CUIL: ${hab.cuitCuil}   ·   PARTIDO: ${hab.partido}", margin + 20f, y, pVal)
        y += 24f
        canvas.drawText("EXPEDIENTE: ${hab.numeroExpediente}   ·   VENCE: ${hab.vencimientoHabilitacion}", margin + 20f, y, pVal)

        if (hab.unidades.isNotEmpty()) {
            y += 28f
            val patentes = hab.unidades.joinToString("  |  ") { "${it.dominio} (${it.marcaModelo})" }
            canvas.drawText("UNIDADES: $patentes", margin + 20f, y, pLabel)
        }

        // QR oficial a la derecha
        val qrBmp = QrGenerator.generarBitmap(urlQr, 320)
        val qrSize = 140f
        val qrRect = RectF(w - margin - qrSize - 20f, margin + 114f, w - margin - 20f, margin + 114f + qrSize)
        canvas.drawBitmap(qrBmp, null, qrRect, null)
        canvas.drawText("Verificación en vivo", qrRect.left + 18f, qrRect.bottom + 16f, pLabel)
    }
}
