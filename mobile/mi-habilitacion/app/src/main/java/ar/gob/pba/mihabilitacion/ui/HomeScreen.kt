package ar.gob.pba.mihabilitacion.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import ar.gob.pba.mihabilitacion.data.ApiClient
import ar.gob.pba.mihabilitacion.data.HabilitacionDetalle
import ar.gob.pba.mihabilitacion.data.SesionContribuyente
import kotlinx.coroutines.launch

@Composable
fun HomeScreen(
    sesion: SesionContribuyente,
    apiClient: ApiClient,
    onAbrirDetalle: (HabilitacionDetalle) -> Unit,
    onCerrarSesion: () -> Unit
) {
    val scope = rememberCoroutineScope()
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

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(FondoPantalla)
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(14.dp)
    ) {
        // Encabezado del contribuyente
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .background(AzulInstitucional, RoundedCornerShape(18.dp))
                .padding(18.dp)
        ) {
            Text(
                text = "MI HABILITACIÓN · ${sesion.partido.uppercase()}",
                color = CelestePba,
                fontSize = 11.sp,
                fontWeight = FontWeight.Bold
            )
            Spacer(modifier = Modifier.height(4.dp))
            Text(
                text = sesion.nombre.ifBlank { "Contribuyente" },
                color = Color.White,
                fontSize = 20.sp,
                fontWeight = FontWeight.ExtraBold
            )
            if (sesion.cuitCuil.isNotBlank()) {
                Spacer(modifier = Modifier.height(2.dp))
                Text(
                    text = "CUIT/CUIL: ${sesion.cuitCuil}",
                    color = Color(0xFFCBD5E1),
                    fontSize = 12.sp,
                    fontFamily = FontFamily.Monospace
                )
            }
        }

        // Barra de acciones
        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceBetween,
            verticalAlignment = Alignment.CenterVertically
        ) {
            Text(
                text = "Mis habilitaciones (${habilitaciones.size})",
                fontSize = 15.sp,
                fontWeight = FontWeight.Bold,
                color = AzulInstitucional
            )
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                OutlinedButton(
                    onClick = { recargar() },
                    enabled = !cargando,
                    shape = RoundedCornerShape(10.dp),
                    contentPadding = PaddingValues(horizontal = 12.dp, vertical = 6.dp)
                ) {
                    Text("Actualizar", fontSize = 12.sp, color = AzulInstitucional)
                }
                Button(
                    onClick = onCerrarSesion,
                    shape = RoundedCornerShape(10.dp),
                    contentPadding = PaddingValues(horizontal = 12.dp, vertical = 6.dp),
                    colors = ButtonDefaults.buttonColors(containerColor = Color(0xFFDC2626))
                ) {
                    Text("Salir", fontSize = 12.sp, fontWeight = FontWeight.SemiBold)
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
                        CircularProgressIndicator(color = CelestePba)
                        Text("Cargando tus habilitaciones...", fontSize = 13.sp, color = TextoSecundario)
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
                        Text(errorMensaje!!, color = Color(0xFF991B1B), fontSize = 13.sp)
                        Button(
                            onClick = { recargar() },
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
                    colors = CardDefaults.cardColors(containerColor = Color.White)
                ) {
                    Text(
                        text = "No se encontraron habilitaciones asociadas a tu cuenta.",
                        color = TextoSecundario,
                        fontSize = 14.sp,
                        modifier = Modifier.padding(20.dp)
                    )
                }
            }

            else -> {
                LazyColumn(
                    modifier = Modifier.weight(1f),
                    verticalArrangement = Arrangement.spacedBy(12.dp)
                ) {
                    items(habilitaciones, key = { it.id.ifBlank { it.numeroExpediente } }) { hab ->
                        TarjetaResumenHabilitacion(hab = hab, onClick = { onAbrirDetalle(hab) })
                    }
                }
            }
        }
    }
}

@Composable
private fun TarjetaResumenHabilitacion(
    hab: HabilitacionDetalle,
    onClick: () -> Unit
) {
    val (etiquetaEstado, bgEstado, fgEstado) = estiloEstado(hab.estado)

    Card(
        modifier = Modifier
            .fillMaxWidth()
            .clickable(onClick = onClick),
        shape = RoundedCornerShape(16.dp),
        colors = CardDefaults.cardColors(containerColor = Color.White),
        elevation = CardDefaults.cardElevation(defaultElevation = 3.dp)
    ) {
        Column(
            modifier = Modifier.padding(16.dp),
            verticalArrangement = Arrangement.spacedBy(8.dp)
        ) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.CenterVertically
            ) {
                Text(
                    text = "Lic. ${hab.numeroLicencia}",
                    fontFamily = FontFamily.Monospace,
                    fontWeight = FontWeight.Bold,
                    color = AzulSecundario,
                    fontSize = 14.sp
                )
                Surface(color = bgEstado, shape = RoundedCornerShape(50)) {
                    Text(
                        text = etiquetaEstado,
                        color = fgEstado,
                        fontSize = 11.sp,
                        fontWeight = FontWeight.Bold,
                        modifier = Modifier.padding(horizontal = 10.dp, vertical = 4.dp)
                    )
                }
            }

            HorizontalDivider(color = BordeSuave)

            Text(
                text = "Expediente: ${hab.numeroExpediente}",
                fontFamily = FontFamily.Monospace,
                fontSize = 13.sp,
                color = AzulInstitucional
            )
            Text(
                text = "Vencimiento: ${hab.vencimientoHabilitacion}",
                fontSize = 13.sp,
                color = TextoSecundario
            )
            if (hab.unidades.isNotEmpty()) {
                val dominios = hab.unidades.joinToString(" · ") { it.dominio }
                Text(
                    text = "Unidades (${hab.unidades.size}): $dominios",
                    fontSize = 12.sp,
                    color = Color(0xFF334155),
                    fontWeight = FontWeight.Medium
                )
            }
            Text(
                text = "Tocá para ver credencial, unidades y documentos →",
                fontSize = 12.sp,
                color = AzulSecundario,
                fontWeight = FontWeight.SemiBold
            )
        }
    }
}
