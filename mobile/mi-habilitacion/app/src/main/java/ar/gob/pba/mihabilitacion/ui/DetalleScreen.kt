package ar.gob.pba.mihabilitacion.ui

import android.content.Intent
import android.net.Uri
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import ar.gob.pba.mihabilitacion.data.ApiClient
import ar.gob.pba.mihabilitacion.data.HabilitacionDetalle
import ar.gob.pba.mihabilitacion.data.SesionContribuyente

@Composable
fun DetalleScreen(
    habilitacionInicial: HabilitacionDetalle,
    sesion: SesionContribuyente,
    apiClient: ApiClient,
    onVolver: () -> Unit
) {
    val context = LocalContext.current
    var detalle by remember { mutableStateOf(habilitacionInicial) }
    var cargando by remember { mutableStateOf(false) }

    LaunchedEffect(habilitacionInicial.id) {
        if (habilitacionInicial.id.isNotBlank()) {
            cargando = true
            apiClient.obtenerDetalleHabilitacion(sesion.token, habilitacionInicial.id)
                .onSuccess { detalle = it }
            cargando = false
        }
    }

    val (etiquetaEstado, bgEstado, fgEstado) = estiloEstado(detalle.estado)

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(FondoPantalla)
            .verticalScroll(rememberScrollState())
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(14.dp)
    ) {
        // Barra superior
        Row(
            modifier = Modifier.fillMaxWidth(),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.SpaceBetween
        ) {
            OutlinedButton(
                onClick = onVolver,
                shape = RoundedCornerShape(10.dp)
            ) {
                Text("← Volver", color = AzulInstitucional, fontWeight = FontWeight.SemiBold)
            }
            if (cargando) {
                CircularProgressIndicator(modifier = Modifier.size(20.dp), color = CelestePba, strokeWidth = 2.dp)
            }
        }

        // Tarjeta Credencial Digital CR80
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .background(AzulInstitucional, RoundedCornerShape(18.dp))
                .padding(20.dp),
            verticalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.CenterVertically
            ) {
                Text(
                    text = "CREDENCIAL DIGITAL · RES. 122/2018",
                    color = CelestePba,
                    fontSize = 11.sp,
                    fontWeight = FontWeight.Bold
                )
                Surface(color = bgEstado, shape = RoundedCornerShape(50)) {
                    Text(
                        text = etiquetaEstado,
                        color = fgEstado,
                        fontSize = 10.sp,
                        fontWeight = FontWeight.Bold,
                        modifier = Modifier.padding(horizontal = 8.dp, vertical = 3.dp)
                    )
                }
            }
            Text(
                text = "Licencia Art. 10: ${detalle.numeroLicencia}",
                color = Color.White,
                fontFamily = FontFamily.Monospace,
                fontSize = 18.sp,
                fontWeight = FontWeight.ExtraBold
            )
            Text(
                text = detalle.titularNombre,
                color = Color.White,
                fontSize = 15.sp,
                fontWeight = FontWeight.SemiBold
            )
            Text(
                text = "CUIT: ${detalle.cuitCuil}  ·  Partido: ${detalle.partido}",
                color = Color(0xFFCBD5E1),
                fontSize = 12.sp
            )
            Text(
                text = "Expediente: ${detalle.numeroExpediente}  ·  Vence: ${detalle.vencimientoHabilitacion}",
                color = Color(0xFFCBD5E1),
                fontSize = 12.sp
            )
            if (detalle.numeroResolucion.isNotBlank()) {
                Text(
                    text = "Resolución N° ${detalle.numeroResolucion}",
                    color = Color(0xFF7DD3FC),
                    fontSize = 12.sp,
                    fontWeight = FontWeight.SemiBold
                )
            }

            Spacer(modifier = Modifier.height(4.dp))
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                Button(
                    onClick = {
                        val intent = Intent(Intent.ACTION_VIEW, Uri.parse(apiClient.urlVerificacionPublica(detalle.id)))
                        context.startActivity(intent)
                    },
                    modifier = Modifier.weight(1f),
                    shape = RoundedCornerShape(10.dp),
                    colors = ButtonDefaults.buttonColors(containerColor = CelestePba)
                ) {
                    Text("Verificación QR", fontSize = 12.sp, fontWeight = FontWeight.Bold)
                }
                OutlinedButton(
                    onClick = {
                        val intent = Intent(Intent.ACTION_VIEW, Uri.parse(apiClient.urlConstancia(detalle.id)))
                        context.startActivity(intent)
                    },
                    modifier = Modifier.weight(1f),
                    shape = RoundedCornerShape(10.dp)
                ) {
                    Text("Constancia", fontSize = 12.sp, color = Color.White)
                }
            }
        }

        // Unidades habilitadas
        SeccionCard(titulo = "Unidades (${detalle.unidades.size})") {
            if (detalle.unidades.isEmpty()) {
                Text("Sin unidades registradas.", fontSize = 13.sp, color = TextoSecundario)
            } else {
                detalle.unidades.forEach { u ->
                    Column(
                        modifier = Modifier
                            .fillMaxWidth()
                            .background(Color(0xFFF8FAFC), RoundedCornerShape(10.dp))
                            .padding(12.dp),
                        verticalArrangement = Arrangement.spacedBy(3.dp)
                    ) {
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.SpaceBetween
                        ) {
                            Text(u.dominio, fontFamily = FontFamily.Monospace, fontWeight = FontWeight.Bold, color = AzulInstitucional)
                            Text(
                                text = if (u.apta) "APTA" else "NO APTA",
                                fontSize = 11.sp,
                                fontWeight = FontWeight.Bold,
                                color = if (u.apta) Color(0xFF166534) else Color(0xFF991B1B)
                            )
                        }
                        Text("${u.marcaModelo} (${u.anioFabricacion}) · ${u.capacidadAsientos} asientos", fontSize = 13.sp, color = Color(0xFF334155))
                        Text("VTV: ${u.vencimientoVtv} · Póliza: ${u.vencimientoPoliza}", fontSize = 12.sp, color = TextoSecundario)
                    }
                }
            }
        }

        // Personal y colegios
        if (detalle.conductores.isNotEmpty() || detalle.celadores.isNotEmpty() || detalle.colegios.isNotEmpty()) {
            SeccionCard(titulo = "Personal y establecimientos") {
                if (detalle.conductores.isNotEmpty()) {
                    Text("Conductores:", fontWeight = FontWeight.Bold, fontSize = 12.sp, color = TextoSecundario)
                    detalle.conductores.forEach { Text("• $it", fontSize = 13.sp, color = AzulInstitucional) }
                }
                if (detalle.celadores.isNotEmpty()) {
                    Text("Celadores:", fontWeight = FontWeight.Bold, fontSize = 12.sp, color = TextoSecundario)
                    detalle.celadores.forEach { Text("• $it", fontSize = 13.sp, color = AzulInstitucional) }
                }
                if (detalle.colegios.isNotEmpty()) {
                    Text("Colegios:", fontWeight = FontWeight.Bold, fontSize = 12.sp, color = TextoSecundario)
                    detalle.colegios.forEach { Text("• $it", fontSize = 13.sp, color = AzulInstitucional) }
                }
            }
        }

        // Checklist documental Art. 4
        if (detalle.checklist.isNotEmpty()) {
            val presentados = detalle.checklist.count { it.presentado }
            SeccionCard(titulo = "Documentación Art. 4 ($presentados/${detalle.checklist.size})") {
                detalle.checklist.forEach { doc ->
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        horizontalArrangement = Arrangement.spacedBy(8.dp),
                        verticalAlignment = Alignment.Top
                    ) {
                        Text(
                            text = if (doc.presentado) "✓" else "○",
                            fontWeight = FontWeight.Bold,
                            color = if (doc.presentado) Color(0xFF166534) else Color(0xFFB45309)
                        )
                        Column(modifier = Modifier.weight(1f)) {
                            Text(
                                text = "Inc. ${doc.inciso}) ${doc.descripcion}",
                                fontSize = 12.sp,
                                color = AzulInstitucional
                            )
                            if (!doc.observacion.isNullOrBlank()) {
                                Text(
                                    text = "Obs: ${doc.observacion}",
                                    fontSize = 11.sp,
                                    color = Color(0xFF92400E)
                                )
                            }
                        }
                    }
                }
            }
        }

        // Historial de auditoría
        if (detalle.auditoria.isNotEmpty()) {
            SeccionCard(titulo = "Movimientos recientes") {
                detalle.auditoria.takeLast(5).reversed().forEach { reg ->
                    Column(verticalArrangement = Arrangement.spacedBy(2.dp)) {
                        Text(reg.accion, fontWeight = FontWeight.SemiBold, fontSize = 13.sp, color = AzulInstitucional)
                        if (reg.detalle.isNotBlank()) {
                            Text(reg.detalle, fontSize = 12.sp, color = TextoSecundario)
                        }
                    }
                }
            }
        }
    }
}

@Composable
private fun SeccionCard(
    titulo: String,
    content: @Composable ColumnScope.() -> Unit
) {
    Card(
        modifier = Modifier.fillMaxWidth(),
        shape = RoundedCornerShape(16.dp),
        colors = CardDefaults.cardColors(containerColor = Color.White),
        elevation = CardDefaults.cardElevation(defaultElevation = 2.dp)
    ) {
        Column(
            modifier = Modifier.padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            Text(
                text = titulo,
                fontSize = 14.sp,
                fontWeight = FontWeight.Bold,
                color = AzulInstitucional
            )
            HorizontalDivider(color = BordeSuave)
            content()
        }
    }
}
