package ar.gob.pba.mihabilitacion

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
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
        super.onCreate(savedInstanceState)

        val sessionStore = SessionStore(applicationContext)
        val apiClient = ApiClient { sessionStore.obtenerBaseUrl() }

        setContent {
            MiHabilitacionTheme {
                var baseUrl by remember { mutableStateOf(sessionStore.obtenerBaseUrl()) }
                var sesion by remember { mutableStateOf(sessionStore.obtenerSesion()) }
                var seleccionada by remember { mutableStateOf<HabilitacionDetalle?>(null) }

                when {
                    sesion == null -> {
                        LoginScreen(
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
                    }

                    seleccionada != null -> {
                        DetalleScreen(
                            habilitacionInicial = seleccionada!!,
                            sesion = sesion!!,
                            apiClient = apiClient,
                            onVolver = { seleccionada = null }
                        )
                    }

                    else -> {
                        HomeScreen(
                            sesion = sesion!!,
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
