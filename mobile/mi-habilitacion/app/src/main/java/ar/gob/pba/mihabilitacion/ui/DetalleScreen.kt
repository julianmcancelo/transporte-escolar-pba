package ar.gob.pba.mihabilitacion.ui

import android.content.Intent
import android.net.Uri
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material.icons.rounded.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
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

    val estilo = estiloEstado(detalle.estado)

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(FondoApp)
    ) {
        // Header oscuro fijo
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
                            Icon(
                                imageVector = Icons.AutoMirrored.Rounded.ArrowBack,
                                contentDescription = "Volver",
                                tint = Color.White,
                                modifier = Modifier.size(22.dp)
                            )
                        }
                    }
                    Column(modifier = Modifier.weight(1f)) {
                        Text(
                            text = "MI HABILITACIÓN",
                            color = CelesteClaro,
                            fontSize = 11.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 1.sp
                        )
                        Text(
                            text = "Expediente ${detalle.numeroExpediente}",
                            color = Color.White,
                            fontSize = 16.sp,
                            fontWeight = FontWeight.Bold,
                            maxLines = 1
                        )
                    }
                    if (cargando) {
                        CircularProgressIndicator(
                            modifier = Modifier.size(20.dp),
                            color = CelesteClaro,
                            strokeWidth = 2.dp
                        )
                    }
                }
            }
        }

        // Contenido scrolleable
        Column(
            modifier = Modifier
                .fillMaxSize()
                .verticalScroll(rememberScrollState())
                .padding(horizontal = 16.dp, vertical = 20.dp),
            verticalArrangement = Arrangement.spacedBy(16.dp)
        ) {
            // 1. Tarjeta CREDENCIAL DIGITAL
            Box(
                modifier = Modifier
                    .fillMaxWidth()
                    .clip(RoundedCornerShape(20.dp))
                    .background(CharcoalHeader)
            ) {
                MarcaAguaChevron(
                    modifier = Modifier
                        .size(220.dp)
                        .align(Alignment.BottomEnd)
                        .offset(x = 80.dp, y = 80.dp)
                )

                Column(modifier = Modifier.fillMaxWidth()) {
                    BanderaBarraSuperior(tresTramos = true, altura = 5.dp)

                    Column(
                        modifier = Modifier.padding(20.dp),
                        verticalArrangement = Arrangement.spacedBy(16.dp)
                    ) {
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.SpaceBetween,
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            Row(
                                verticalAlignment = Alignment.CenterVertically,
                                horizontalArrangement = Arrangement.spacedBy(10.dp)
                            ) {
                                IconoChevronLanus(tamanoCaja = 34.dp, radio = 9.dp)
                                Text(
                                    text = "CREDENCIAL DIGITAL",
                                    color = CelesteClaro,
                                    fontSize = 11.sp,
                                    fontWeight = FontWeight.Bold,
                                    letterSpacing = 1.2.sp
                                )
                            }
                            PildoraEstado(estilo)
                        }

                        Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
                            Text(
                                text = "LICENCIA ART. 10",
                                color = TextoMutedHero,
                                fontSize = 11.sp,
                                fontWeight = FontWeight.Bold,
                                letterSpacing = 0.8.sp
                            )
                            Text(
                                text = detalle.numeroLicencia,
                                color = Color.White,
                                fontFamily = FontFamily.Monospace,
                                fontSize = 26.sp,
                                fontWeight = FontWeight.SemiBold
                            )
                            Text(
                                text = detalle.titularNombre.uppercase(),
                                color = Color.White,
                                fontSize = 17.sp,
                                fontWeight = FontWeight.Bold
                            )
                        }

                        // Panel 2x2 de metadatos
                        Column(
                            modifier = Modifier
                                .fillMaxWidth()
                                .clip(RoundedCornerShape(14.dp))
                                .background(CharcoalPanel)
                                .padding(14.dp),
                            verticalArrangement = Arrangement.spacedBy(12.dp)
                        ) {
                            Row(
                                modifier = Modifier.fillMaxWidth(),
                                horizontalArrangement = Arrangement.spacedBy(12.dp)
                            ) {
                                DatoCredencial("CUIT / CUIL", detalle.cuitCuil, mono = true, modifier = Modifier.weight(1f))
                                DatoCredencial("VENCE", detalle.vencimientoHabilitacion, modifier = Modifier.weight(1f))
                            }
                            Row(
                                modifier = Modifier.fillMaxWidth(),
                                horizontalArrangement = Arrangement.spacedBy(12.dp)
                            ) {
                                DatoCredencial("PARTIDO", detalle.partido, modifier = Modifier.weight(1f))
                                DatoCredencial(
                                    titulo = "RESOLUCIÓN",
                                    valor = detalle.numeroResolucion.ifBlank { "Pendiente" },
                                    mono = true,
                                    colorValor = if (detalle.numeroResolucion.isNotBlank()) CelesteClaro else Color.White,
                                    modifier = Modifier.weight(1f)
                                )
                            }
                        }

                        // Botones QR y Constancia
                        Button(
                            onClick = {
                                val intent = Intent(Intent.ACTION_VIEW, Uri.parse(apiClient.urlVerificacionPublica(detalle.id)))
                                context.startActivity(intent)
                            },
                            modifier = Modifier
                                .fillMaxWidth()
                                .height(50.dp),
                            shape = RoundedCornerShape(12.dp),
                            colors = ButtonDefaults.buttonColors(
                                containerColor = CelesteLanus,
                                contentColor = TextoOscuroSobreCeleste
                            )
                        ) {
                            Icon(Icons.Rounded.QrCode2, contentDescription = null, modifier = Modifier.size(20.dp))
                            Spacer(modifier = Modifier.width(8.dp))
                            Text("Verificación pública QR", fontSize = 15.sp, fontWeight = FontWeight.Bold)
                        }

                        OutlinedButton(
                            onClick = {
                                val intent = Intent(Intent.ACTION_VIEW, Uri.parse(apiClient.urlConstancia(detalle.id)))
                                context.startActivity(intent)
                            },
                            modifier = Modifier
                                .fillMaxWidth()
                                .height(48.dp),
                            shape = RoundedCornerShape(10.dp),
                            border = BorderStroke(1.5.dp, Color.White.copy(alpha = 0.45f)),
                            colors = ButtonDefaults.outlinedButtonColors(contentColor = Color.White)
                        ) {
                            Icon(Icons.Rounded.Print, contentDescription = null, modifier = Modifier.size(18.dp))
                            Spacer(modifier = Modifier.width(8.dp))
                            Text("Constancia QR imprimible", fontSize = 14.sp, fontWeight = FontWeight.Bold)
                        }
                    }
                }
            }

            // 2. UNIDADES HABILITADAS
            SeccionBlanca(
                icono = Icons.Rounded.DirectionsBus,
                titulo = "UNIDADES HABILITADAS (${detalle.unidades.size})"
            ) {
                if (detalle.unidades.isEmpty()) {
                    Text("Sin unidades registradas.", fontSize = 13.sp, color = TextoSecundario)
                } else {
                    detalle.unidades.forEach { u ->
                        val pillUnidad = if (u.apta) {
                            EstiloPill("APTA", VerdeBg, VerdeFg, VerdeBd, VerdeDot)
                        } else {
                            EstiloPill("REVISAR", AmbarBg, AmbarFg, AmbarBd, AmbarDot)
                        }
                        Row(
                            modifier = Modifier
                                .fillMaxWidth()
                                .clip(RoundedCornerShape(14.dp))
                                .border(1.dp, BordeSuave, RoundedCornerShape(14.dp))
                                .padding(14.dp),
                            horizontalArrangement = Arrangement.spacedBy(14.dp),
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            ChapaPatenteArgentina(dominio = u.dominio)
                            Column(
                                modifier = Modifier.weight(1f),
                                verticalArrangement = Arrangement.spacedBy(3.dp)
                            ) {
                                PildoraEstado(pillUnidad)
                                Text(u.marcaModelo, fontSize = 14.sp, fontWeight = FontWeight.Bold, color = TextoPrincipal)
                                Text("Año ${u.anioFabricacion} · ${u.capacidadAsientos} asientos", fontSize = 12.sp, color = TextoSecundario)
                                Text(
                                    text = "VTV ${u.vencimientoVtv}",
                                    fontSize = 12.sp,
                                    fontWeight = FontWeight.SemiBold,
                                    color = if (u.apta) VerdeFg else RojoFg
                                )
                                Text(
                                    text = "Póliza ${u.vencimientoPoliza}",
                                    fontSize = 12.sp,
                                    fontWeight = FontWeight.SemiBold,
                                    color = VerdeFg
                                )
                            }
                        }
                    }
                }
            }

            // 3. PERSONAL Y ESTABLECIMIENTOS
            if (detalle.conductores.isNotEmpty() || detalle.celadores.isNotEmpty() || detalle.colegios.isNotEmpty()) {
                SeccionBlanca(
                    icono = Icons.Rounded.Groups,
                    titulo = "PERSONAL Y ESTABLECIMIENTOS"
                ) {
                    if (detalle.conductores.isNotEmpty()) {
                        GrupoPersonas("CONDUCTORES", detalle.conductores)
                    }
                    if (detalle.celadores.isNotEmpty()) {
                        GrupoPersonas("CELADORES", detalle.celadores)
                    }
                    if (detalle.colegios.isNotEmpty()) {
                        GrupoPersonas("COLEGIOS", detalle.colegios)
                    }
                }
            }

            // 4. DOCUMENTACIÓN ART. 4
            if (detalle.checklist.isNotEmpty()) {
                val total = detalle.checklist.size
                val presentados = detalle.checklist.count { it.presentado }
                val faltantes = (total - presentados).coerceAtLeast(0)
                val pct = presentados.toFloat() / total.toFloat()

                SeccionBlanca(
                    icono = Icons.Rounded.CheckCircleOutline,
                    titulo = "DOCUMENTACIÓN ART. 4"
                ) {
                    Column(verticalArrangement = Arrangement.spacedBy(6.dp)) {
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.SpaceBetween
                        ) {
                            Text(
                                text = if (faltantes == 0) "Documentación completa" else "Faltan $faltantes requisito(s)",
                                fontSize = 13.sp,
                                fontWeight = FontWeight.SemiBold,
                                color = if (faltantes == 0) VerdeFg else AmbarFg
                            )
                            Text(
                                text = "$presentados / $total",
                                fontSize = 13.sp,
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
                                    .fillMaxWidth(pct.coerceIn(0f, 1f))
                                    .clip(RoundedCornerShape(999.dp))
                                    .background(if (faltantes == 0) VerdeDot else AzulBoton)
                            )
                        }
                    }

                    Column {
                        detalle.checklist.forEachIndexed { idx, doc ->
                            if (idx > 0) {
                                HorizontalDivider(color = BordeSuave)
                            }
                            Row(
                                modifier = Modifier
                                    .fillMaxWidth()
                                    .padding(vertical = 10.dp),
                                horizontalArrangement = Arrangement.spacedBy(10.dp),
                                verticalAlignment = Alignment.Top
                            ) {
                                Icon(
                                    imageVector = if (doc.presentado) Icons.Rounded.CheckCircleOutline else Icons.Rounded.RadioButtonUnchecked,
                                    contentDescription = null,
                                    tint = if (doc.presentado) VerdeDot else AmbarDot,
                                    modifier = Modifier.size(20.dp)
                                )
                                Column(
                                    modifier = Modifier.weight(1f),
                                    verticalArrangement = Arrangement.spacedBy(3.dp)
                                ) {
                                    Text(
                                        text = "Inc. ${doc.inciso})",
                                        fontFamily = FontFamily.Monospace,
                                        fontSize = 11.sp,
                                        color = TextoMuted
                                    )
                                    Text(
                                        text = doc.descripcion,
                                        fontSize = 14.sp,
                                        lineHeight = 19.sp,
                                        color = TextoPrincipal
                                    )
                                    if (!doc.observacion.isNullOrBlank()) {
                                        Box(
                                            modifier = Modifier
                                                .padding(top = 4.dp)
                                                .clip(RoundedCornerShape(8.dp))
                                                .background(AmbarBg)
                                                .padding(horizontal = 10.dp, vertical = 6.dp)
                                        ) {
                                            Text(
                                                text = "Observación: ${doc.observacion}",
                                                fontSize = 12.sp,
                                                fontWeight = FontWeight.SemiBold,
                                                color = AmbarFg
                                            )
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // 5. MOVIMIENTOS RECIENTES (Timeline)
            if (detalle.auditoria.isNotEmpty()) {
                val recientes = detalle.auditoria.takeLast(5).reversed()
                SeccionBlanca(
                    icono = Icons.Rounded.History,
                    titulo = "MOVIMIENTOS RECIENTES"
                ) {
                    recientes.forEachIndexed { index, reg ->
                        val esPrimero = index == 0
                        val esUltimo = index == recientes.lastIndex
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.spacedBy(12.dp)
                        ) {
                            Column(
                                horizontalAlignment = Alignment.CenterHorizontally,
                                modifier = Modifier.padding(top = 4.dp)
                            ) {
                                Box(
                                    modifier = Modifier
                                        .size(12.dp)
                                        .clip(CircleShape)
                                        .background(if (esPrimero) CelesteLanus else BordeSuave)
                                )
                                if (!esUltimo) {
                                    Box(
                                        modifier = Modifier
                                            .width(2.dp)
                                            .height(38.dp)
                                            .background(BordeSuave)
                                    )
                                }
                            }
                            Column(
                                modifier = Modifier
                                    .weight(1f)
                                    .padding(bottom = if (esUltimo) 0.dp else 12.dp),
                                verticalArrangement = Arrangement.spacedBy(2.dp)
                            ) {
                                Text(reg.accion, fontSize = 14.sp, fontWeight = FontWeight.Bold, color = TextoPrincipal)
                                if (reg.detalle.isNotBlank()) {
                                    Text(reg.detalle, fontSize = 13.sp, color = TextoSecundario)
                                }
                                if (reg.fecha.isNotBlank()) {
                                    Text(
                                        text = reg.fecha.take(10),
                                        fontFamily = FontFamily.Monospace,
                                        fontSize = 11.sp,
                                        color = TextoMuted
                                    )
                                }
                            }
                        }
                    }
                }
            }

            Text(
                text = "Res. 122/2018 · Dirección General de Movilidad y Transporte · ${detalle.partido}",
                fontSize = 12.sp,
                color = TextoMuted,
                textAlign = TextAlign.Center,
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(vertical = 8.dp)
            )
        }
    }
}

@Composable
private fun DatoCredencial(
    titulo: String,
    valor: String,
    mono: Boolean = false,
    colorValor: Color = Color.White,
    modifier: Modifier = Modifier
) {
    Column(modifier = modifier) {
        Text(
            text = titulo,
            fontSize = 10.5.sp,
            fontWeight = FontWeight.Bold,
            letterSpacing = 0.6.sp,
            color = TextoMutedHero
        )
        Spacer(modifier = Modifier.height(2.dp))
        Text(
            text = valor,
            fontFamily = if (mono) FontFamily.Monospace else FontFamily.Default,
            fontSize = 14.sp,
            fontWeight = FontWeight.SemiBold,
            color = colorValor
        )
    }
}

@Composable
private fun SeccionBlanca(
    icono: ImageVector,
    titulo: String,
    content: @Composable ColumnScope.() -> Unit
) {
    Surface(
        color = Color.White,
        shape = RoundedCornerShape(20.dp),
        border = BorderStroke(1.dp, BordeSuave),
        modifier = Modifier.fillMaxWidth()
    ) {
        Column(
            modifier = Modifier.padding(20.dp),
            verticalArrangement = Arrangement.spacedBy(14.dp)
        ) {
            Row(
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(8.dp)
            ) {
                Box(
                    modifier = Modifier
                        .size(30.dp)
                        .clip(RoundedCornerShape(8.dp))
                        .background(CelesteSuave),
                    contentAlignment = Alignment.Center
                ) {
                    Icon(
                        imageVector = icono,
                        contentDescription = null,
                        tint = AzulBoton,
                        modifier = Modifier.size(17.dp)
                    )
                }
                Text(
                    text = titulo,
                    fontSize = 12.sp,
                    fontWeight = FontWeight.Bold,
                    letterSpacing = 0.8.sp,
                    color = TextoSecundario
                )
            }
            content()
        }
    }
}

@Composable
private fun GrupoPersonas(titulo: String, nombres: List<String>) {
    Column(verticalArrangement = Arrangement.spacedBy(8.dp)) {
        Text(
            text = titulo,
            fontSize = 11.sp,
            fontWeight = FontWeight.Bold,
            letterSpacing = 0.6.sp,
            color = TextoMuted
        )
        nombres.forEach { nombre ->
            Row(
                verticalAlignment = Alignment.CenterVertically,
                horizontalArrangement = Arrangement.spacedBy(10.dp)
            ) {
                AvatarIniciales(nombre)
                Text(nombre, fontSize = 14.sp, fontWeight = FontWeight.SemiBold, color = TextoPrincipal)
            }
        }
    }
}
