package ar.gob.pba.mihabilitacion

import android.graphics.Color
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.SystemBarStyle
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.animation.Crossfade
import androidx.compose.runtime.*
import ar.gob.pba.mihabilitacion.data.ApiClient
import ar.gob.pba.mihabilitacion.data.HabilitacionDetalle
import ar.gob.pba.mihabilitacion.data.SessionStore
import ar.gob.pba.mihabilitacion.ui.DetalleScreen
import ar.gob.pba.mihabilitacion.ui.HomeScreen
import ar.gob.pba.mihabilitacion.ui.LoginScreen
import ar.gob.pba.mihabilitacion.ui.MiHabilitacionTheme

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        // Todas las pantallas tienen el encabezado carbón de la web arriba:
        // íconos claros en la barra de estado y dibujo de borde a borde (obligatorio en Android 15).
        enableEdgeToEdge(
            statusBarStyle = SystemBarStyle.dark(Color.TRANSPARENT),
            navigationBarStyle = SystemBarStyle.light(0xFFF2F6F8.toInt(), 0x33000000)
        )
        super.onCreate(savedInstanceState)

        val sessionStore = SessionStore(applicationContext)
        val apiClient = ApiClient { sessionStore.obtenerBaseUrl() }

        setContent {
            MiHabilitacionTheme {
                var baseUrl by remember { mutableStateOf(sessionStore.obtenerBaseUrl()) }
                var sesion by remember { mutableStateOf(sessionStore.obtenerSesion()) }
                var seleccionada by remember { mutableStateOf<HabilitacionDetalle?>(null) }

                val pantalla = when {
                    sesion == null -> "login"
                    seleccionada != null -> "detalle"
                    else -> "inicio"
                }

                Crossfade(targetState = pantalla, label = "navegacion") { destino ->
                    when (destino) {
                        "login" -> LoginScreen(
                            apiClient = apiClient,
                            baseUrlActual = baseUrl,
                            onCambiarBaseUrl = { nuevaUrl ->
                                sessionStore.guardarBaseUrl(nuevaUrl)
                                baseUrl = sessionStore.obtenerBaseUrl()
                            },
                            onLoginExitoso = { nuevaSesion ->
                                sessionStore.guardarSesion(nuevaSesion)
                                sesion = nuevaSesion
                            }
                        )

                        "detalle" -> {
                            val hab = seleccionada
                            val ses = sesion
                            if (hab != null && ses != null) {
                                DetalleScreen(
                                    habilitacionInicial = hab,
                                    sesion = ses,
                                    apiClient = apiClient,
                                    onVolver = { seleccionada = null }
                                )
                            }
                        }

                        else -> {
                            val ses = sesion
                            if (ses != null) {
                                HomeScreen(
                                    sesion = ses,
                                    apiClient = apiClient,
                                    onAbrirDetalle = { hab -> seleccionada = hab },
                                    onCerrarSesion = {
                                        sessionStore.limpiarSesion()
                                        seleccionada = null
                                        sesion = null
                                    }
                                )
                            }
                        }
                    }
                }
            }
        }
    }
}
