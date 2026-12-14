package ar.gob.pba.mihabilitacion

import android.Manifest
import android.os.Build
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.SystemBarStyle
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.runtime.*
import ar.gob.pba.mihabilitacion.data.ApiClient
import ar.gob.pba.mihabilitacion.data.HabilitacionDetalle
import ar.gob.pba.mihabilitacion.data.SessionStore
import ar.gob.pba.mihabilitacion.notifications.NotificacionHelper
import ar.gob.pba.mihabilitacion.ui.*
import kotlinx.coroutines.delay

private sealed interface PantallaApp {
    data object Inicio : PantallaApp
    data object Notificaciones : PantallaApp
    data class Detalle(val hab: HabilitacionDetalle) : PantallaApp
    data class VerificacionQr(val hab: HabilitacionDetalle) : PantallaApp
    data class ConstanciaQr(val hab: HabilitacionDetalle) : PantallaApp
    data class VisorResolucion(val hab: HabilitacionDetalle) : PantallaApp
    data class DocumentacionArt4(val hab: HabilitacionDetalle) : PantallaApp
}

class MainActivity : ComponentActivity() {

    private val permisoNotifLauncher = registerForActivityResult(
        ActivityResultContracts.RequestPermission()
    ) { /* manejado por NotificacionHelper.tienePermiso */ }

    private fun solicitarPermisoNotificacionesSiHaceFalta() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU &&
            !NotificacionHelper.tienePermiso(this)
        ) {
            permisoNotifLauncher.launch(Manifest.permission.POST_NOTIFICATIONS)
        }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        window.setFlags(
            android.view.WindowManager.LayoutParams.FLAG_SECURE,
            android.view.WindowManager.LayoutParams.FLAG_SECURE
        )
        enableEdgeToEdge(
            statusBarStyle = SystemBarStyle.dark(android.graphics.Color.parseColor("#2B3034"))
        )
        NotificacionHelper.crearCanal(applicationContext)

        val sessionStore = SessionStore(applicationContext)
        val apiClient = ApiClient { sessionStore.obtenerBaseUrl() }

        setContent {
            MiHabilitacionTheme {
                var baseUrl by remember { mutableStateOf(sessionStore.obtenerBaseUrl()) }
                var sesion by remember { mutableStateOf(sessionStore.obtenerSesion()) }
                var pantalla by remember { mutableStateOf<PantallaApp>(PantallaApp.Inicio) }
                var noLeidas by remember { mutableIntStateOf(sessionStore.obtenerNotificaciones().count { !it.leida }) }

                LaunchedEffect(sesion) {
                    val sesionActual = sesion ?: return@LaunchedEffect
                    if (sessionStore.notificacionesActivas()) {
                        solicitarPermisoNotificacionesSiHaceFalta()
                        NotificacionHelper.programarSincronizacion(applicationContext)
                    }
                    // Sincronización en vivo cada 15 segundos mientras la app está abierta
                    while (true) {
                        if (sessionStore.notificacionesActivas()) {
                            val idsConocidos = sessionStore.obtenerNotificaciones().map { it.id }.toSet()
                            val remotas = apiClient.obtenerNotificacionesServidor(sesionActual.token).getOrNull().orEmpty()
                            for (remota in remotas.reversed()) {
                                if (remota.id !in idsConocidos) {
                                    NotificacionHelper.emitirYGuardar(
                                        context = applicationContext,
                                        titulo = remota.titulo,
                                        mensaje = remota.mensaje,
                                        tipo = remota.tipo,
                                        idFijo = remota.id
                                    )
                                }
                            }
                            noLeidas = sessionStore.obtenerNotificaciones().count { !it.leida }
                        }
                        delay(15_000L)
                    }
                }

                if (sesion == null) {
                    LoginScreen(
                        apiClient = apiClient,
                        onLoginExitoso = { nuevaSesion ->
                            sessionStore.guardarSesion(nuevaSesion)
                            sesion = nuevaSesion
                            pantalla = PantallaApp.Inicio
                        }
                    )
                } else {
                    val sesionActiva = sesion!!
                    when (val p = pantalla) {
                        PantallaApp.Inicio -> {
                            HomeScreen(
                                sesion = sesionActiva,
                                apiClient = apiClient,
                                baseUrlActual = baseUrl,
                                onCambiarBaseUrl = { nuevaUrl ->
                                    if (sesionActiva.rol.equals("SuperAdmin", ignoreCase = true)) {
                                        sessionStore.guardarBaseUrl(nuevaUrl)
                                        baseUrl = sessionStore.obtenerBaseUrl()
                                    }
                                },
                                noLeidasCount = noLeidas,
                                onAbrirNotificaciones = {
                                    pantalla = PantallaApp.Notificaciones
                                },
                                onAbrirDetalle = { hab ->
                                    pantalla = PantallaApp.Detalle(hab)
                                },
                                onCerrarSesion = {
                                    NotificacionHelper.cancelarSincronizacion(applicationContext)
                                    sessionStore.limpiarSesion()
                                    pantalla = PantallaApp.Inicio
                                    sesion = null
                                }
                            )
                        }

                        PantallaApp.Notificaciones -> {
                            NotificacionesScreen(
                                sessionStore = sessionStore,
                                onSolicitarPermiso = { solicitarPermisoNotificacionesSiHaceFalta() },
                                onVolver = {
                                    noLeidas = sessionStore.obtenerNotificaciones().count { !it.leida }
                                    pantalla = PantallaApp.Inicio
                                }
                            )
                        }

                        is PantallaApp.Detalle -> {
                            DetalleScreen(
                                habilitacionInicial = p.hab,
                                sesion = sesionActiva,
                                apiClient = apiClient,
                                onAbrirVerificacionQr = { h -> pantalla = PantallaApp.VerificacionQr(h) },
                                onAbrirConstanciaQr = { h -> pantalla = PantallaApp.ConstanciaQr(h) },
                                onAbrirVisorResolucion = { h -> pantalla = PantallaApp.VisorResolucion(h) },
                                onAbrirDocumentacionArt4 = { h -> pantalla = PantallaApp.DocumentacionArt4(h) },
                                onVolver = { pantalla = PantallaApp.Inicio }
                            )
                        }

                        is PantallaApp.VerificacionQr -> {
                            VerificacionQrScreen(
                                habilitacion = p.hab,
                                apiClient = apiClient,
                                onVolver = { pantalla = PantallaApp.Detalle(p.hab) }
                            )
                        }

                        is PantallaApp.ConstanciaQr -> {
                            ConstanciaCredencialScreen(
                                habilitacion = p.hab,
                                apiClient = apiClient,
                                onVolver = { pantalla = PantallaApp.Detalle(p.hab) }
                            )
                        }

                        is PantallaApp.VisorResolucion -> {
                            VisorResolucionScreen(
                                habilitacion = p.hab,
                                sesion = sesionActiva,
                                apiClient = apiClient,
                                onVolver = { pantalla = PantallaApp.Detalle(p.hab) }
                            )
                        }

                        is PantallaApp.DocumentacionArt4 -> {
                            DocumentacionArt4Screen(
                                habilitacion = p.hab,
                                onVolver = { pantalla = PantallaApp.Detalle(p.hab) }
                            )
                        }
                    }
                }
            }
        }
    }
}
