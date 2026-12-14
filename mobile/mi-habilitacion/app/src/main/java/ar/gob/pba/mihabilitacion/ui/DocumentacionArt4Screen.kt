package ar.gob.pba.mihabilitacion.ui

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material.icons.rounded.CheckCircleOutline
import androidx.compose.material.icons.rounded.RadioButtonUnchecked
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
import ar.gob.pba.mihabilitacion.data.HabilitacionDetalle

@Composable
fun DocumentacionArt4Screen(
    habilitacion: HabilitacionDetalle,
    onVolver: () -> Unit
) {
    var filtro by remember { mutableIntStateOf(0) } // 0 = Todos, 1 = Pendientes, 2 = Presentados
    val total = habilitacion.checklist.size
    val presentados = habilitacion.checklist.count { it.presentado }
    val faltantes = (total - presentados).coerceAtLeast(0)
    val pct = if (total > 0) presentados.toFloat() / total.toFloat() else 0f

    val filtrados = remember(habilitacion.checklist, filtro) {
        when (filtro) {
            1 -> habilitacion.checklist.filter { !it.presentado }
            2 -> habilitacion.checklist.filter { it.presentado }
            else -> habilitacion.checklist
        }
    }

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(FondoApp)
    ) {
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
                            text = "DOCUMENTACIÓN ART. 4",
                            color = CelesteClaro,
                            fontSize = 11.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 1.sp
                        )
                        Text(
                            text = "Expediente ${habilitacion.numeroExpediente}",
                            color = Color.White,
                            fontSize = 16.sp,
                            fontWeight = FontWeight.Bold,
                            maxLines = 1
                        )
                    }
                }
            }
        }

        LazyColumn(
            modifier = Modifier.fillMaxSize(),
            contentPadding = PaddingValues(16.dp),
            verticalArrangement = Arrangement.spacedBy(14.dp)
        ) {
            // Resumen y progreso
            item {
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
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.SpaceBetween,
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            Text(
                                text = if (faltantes == 0) "Documentación completa" else "Faltan $faltantes requisito(s)",
                                fontSize = 15.sp,
                                fontWeight = FontWeight.Bold,
                                color = if (faltantes == 0) VerdeFg else AmbarFg
                            )
                            Text(
                                text = "$presentados / $total",
                                fontFamily = FontFamily.Monospace,
                                fontSize = 14.sp,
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

                        // Filtros rápidos
                        Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                            FilterChip(
                                selected = filtro == 0,
                                onClick = { filtro = 0 },
                                label = { Text("Todos ($total)", fontSize = 12.sp) }
                            )
                            FilterChip(
                                selected = filtro == 1,
                                onClick = { filtro = 1 },
                                label = { Text("Pendientes ($faltantes)", fontSize = 12.sp) }
                            )
                            FilterChip(
                                selected = filtro == 2,
                                onClick = { filtro = 2 },
                                label = { Text("Presentados ($presentados)", fontSize = 12.sp) }
                            )
                        }
                    }
                }
            }

            if (filtrados.isEmpty()) {
                item {
                    Surface(
                        color = Color.White,
                        shape = RoundedCornerShape(16.dp),
                        border = BorderStroke(1.dp, BordeSuave),
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Text(
                            text = "No hay requisitos en esta categoría.",
                            fontSize = 14.sp,
                            color = TextoSecundario,
                            modifier = Modifier.padding(20.dp)
                        )
                    }
                }
            } else {
                itemsIndexed(filtrados) { _, doc ->
                    Surface(
                        color = Color.White,
                        shape = RoundedCornerShape(16.dp),
                        border = BorderStroke(1.dp, BordeSuave),
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Row(
                            modifier = Modifier.padding(14.dp),
                            horizontalArrangement = Arrangement.spacedBy(10.dp),
                            verticalAlignment = Alignment.Top
                        ) {
                            Icon(
                                imageVector = if (doc.presentado) Icons.Rounded.CheckCircleOutline else Icons.Rounded.RadioButtonUnchecked,
                                contentDescription = null,
                                tint = if (doc.presentado) VerdeDot else AmbarDot,
                                modifier = Modifier.size(22.dp)
                            )
                            Column(
                                modifier = Modifier.weight(1f),
                                verticalArrangement = Arrangement.spacedBy(4.dp)
                            ) {
                                Text(
                                    text = "Inc. ${doc.inciso})",
                                    fontFamily = FontFamily.Monospace,
                                    fontSize = 11.sp,
                                    fontWeight = FontWeight.Bold,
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
    }
}
