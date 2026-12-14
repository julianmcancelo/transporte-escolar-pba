package ar.gob.pba.mihabilitacion.ui

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.ArrowBack
import androidx.compose.material.icons.rounded.NotificationsActive
import androidx.compose.material.icons.rounded.NotificationsNone
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import ar.gob.pba.mihabilitacion.data.NotificacionLocal
import ar.gob.pba.mihabilitacion.data.SessionStore
import ar.gob.pba.mihabilitacion.notifications.NotificacionHelper

@Composable
fun NotificacionesScreen(
    sessionStore: SessionStore,
    onSolicitarPermiso: () -> Unit,
    onVolver: () -> Unit
) {
    val context = LocalContext.current
    var activas by remember { mutableStateOf(sessionStore.notificacionesActivas()) }
    var lista by remember { mutableStateOf(sessionStore.obtenerNotificaciones()) }

    LaunchedEffect(Unit) {
        sessionStore.marcarTodasLeidas()
        lista = sessionStore.obtenerNotificaciones()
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
                            text = "MI HABILITACIÓN",
                            color = CelesteClaro,
                            fontSize = 11.sp,
                            fontWeight = FontWeight.Bold,
                            letterSpacing = 1.sp
                        )
                        Text(
                            text = "Notificaciones y alertas",
                            color = Color.White,
                            fontSize = 17.sp,
                            fontWeight = FontWeight.Bold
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
            item {
                Surface(
                    color = Color.White,
                    shape = RoundedCornerShape(18.dp),
                    border = BorderStroke(1.dp, BordeSuave),
                    modifier = Modifier.fillMaxWidth()
                ) {
                    Column(
                        modifier = Modifier.padding(16.dp),
                        verticalArrangement = Arrangement.spacedBy(12.dp)
                    ) {
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.SpaceBetween,
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            Column(modifier = Modifier.weight(1f)) {
                                Text("Alertas en segundo plano", fontWeight = FontWeight.Bold, fontSize = 15.sp, color = TextoPrincipal)
                                Text(
                                    text = "Recibí avisos cuando cambie el estado de tu trámite o se emita una resolución.",
                                    fontSize = 12.sp,
                                    color = TextoSecundario
                                )
                            }
                            Switch(
                                checked = activas,
                                onCheckedChange = { enabled ->
                                    activas = enabled
                                    sessionStore.setNotificacionesActivas(enabled)
                                    if (enabled) {
                                        onSolicitarPermiso()
                                        NotificacionHelper.programarSincronizacion(context)
                                    } else {
                                        NotificacionHelper.cancelarSincronizacion(context)
                                    }
                                }
                            )
                        }
                        OutlinedButton(
                            onClick = {
                                onSolicitarPermiso()
                                NotificacionHelper.emitirYGuardar(
                                    context = context,
                                    titulo = "Notificaciones activas",
                                    mensaje = "Vas a recibir avisos automáticos sobre tus habilitaciones y resoluciones.",
                                    tipo = "INFO"
                                )
                                lista = sessionStore.obtenerNotificaciones()
                            },
                            shape = RoundedCornerShape(10.dp),
                            border = BorderStroke(1.dp, BordeBotonSecundario),
                            modifier = Modifier.fillMaxWidth()
                        ) {
                            Icon(Icons.Rounded.NotificationsActive, contentDescription = null, modifier = Modifier.size(17.dp))
                            Spacer(modifier = Modifier.width(6.dp))
                            Text("Enviar notificación de prueba", fontSize = 13.sp, fontWeight = FontWeight.SemiBold)
                        }
                    }
                }
            }

            item {
                Text(
                    text = "HISTORIAL (${lista.size})",
                    fontSize = 12.sp,
                    fontWeight = FontWeight.Bold,
                    letterSpacing = 0.8.sp,
                    color = TextoSecundario
                )
            }

            if (lista.isEmpty()) {
                item {
                    Surface(
                        color = Color.White,
                        shape = RoundedCornerShape(18.dp),
                        border = BorderStroke(1.dp, BordeSuave),
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Column(
                            modifier = Modifier.padding(24.dp),
                            horizontalAlignment = Alignment.CenterHorizontally,
                            verticalArrangement = Arrangement.spacedBy(8.dp)
                        ) {
                            Icon(Icons.Rounded.NotificationsNone, contentDescription = null, tint = TextoMuted, modifier = Modifier.size(36.dp))
                            Text("Todavía no tenés notificaciones.", fontSize = 14.sp, color = TextoSecundario)
                        }
                    }
                }
            } else {
                items(lista, key = { it.id }) { n ->
                    TarjetaNotificacion(n)
                }
            }
        }
    }
}

@Composable
private fun TarjetaNotificacion(n: NotificacionLocal) {
    Surface(
        color = Color.White,
        shape = RoundedCornerShape(16.dp),
        border = BorderStroke(1.dp, BordeSuave),
        modifier = Modifier.fillMaxWidth()
    ) {
        Row(
            modifier = Modifier.padding(14.dp),
            horizontalArrangement = Arrangement.spacedBy(12.dp),
            verticalAlignment = Alignment.Top
        ) {
            Box(
                modifier = Modifier
                    .padding(top = 5.dp)
                    .size(10.dp)
                    .clip(CircleShape)
                    .background(if (n.tipo == "RESOLUCION") VerdeDot else CelesteLanus)
            )
            Column(
                modifier = Modifier.weight(1f),
                verticalArrangement = Arrangement.spacedBy(3.dp)
            ) {
                Text(n.titulo, fontSize = 14.sp, fontWeight = FontWeight.Bold, color = TextoPrincipal)
                Text(n.mensaje, fontSize = 13.sp, color = TextoSecundario)
                Text(
                    text = n.fechaHora,
                    fontFamily = FontFamily.Monospace,
                    fontSize = 11.sp,
                    color = TextoMuted
                )
            }
        }
    }
}
