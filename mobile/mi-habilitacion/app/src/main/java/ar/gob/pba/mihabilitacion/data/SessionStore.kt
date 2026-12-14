package ar.gob.pba.mihabilitacion.data

import android.content.Context
import android.content.SharedPreferences
import androidx.security.crypto.EncryptedSharedPreferences
import androidx.security.crypto.MasterKey
import ar.gob.pba.mihabilitacion.BuildConfig
import org.json.JSONArray
import org.json.JSONObject
import java.io.File

class SessionStore(context: Context) {
    private val appContext = context.applicationContext
    private val prefs: SharedPreferences = crearPrefsSeguras(appContext)

    private fun crearPrefsSeguras(ctx: Context): SharedPreferences = try {
        val masterKey = MasterKey.Builder(ctx)
            .setKeyScheme(MasterKey.KeyScheme.AES256_GCM)
            .build()
        EncryptedSharedPreferences.create(
            ctx,
            "mi_habilitacion_secure_prefs",
            masterKey,
            EncryptedSharedPreferences.PrefKeyEncryptionScheme.AES256_SIV,
            EncryptedSharedPreferences.PrefValueEncryptionScheme.AES256_GCM
        )
    } catch (_: Exception) {
        ctx.getSharedPreferences("mi_habilitacion_prefs", Context.MODE_PRIVATE)
    }

    fun obtenerBaseUrl(): String =
        prefs.getString(KEY_BASE_URL, BuildConfig.DEFAULT_BASE_URL)
            ?.trimEnd('/')
            ?.ifBlank { BuildConfig.DEFAULT_BASE_URL }
            ?: BuildConfig.DEFAULT_BASE_URL

    fun guardarBaseUrl(url: String) {
        prefs.edit().putString(KEY_BASE_URL, url.trim().trimEnd('/')).apply()
    }

    fun guardarSesion(sesion: SesionContribuyente) {
        prefs.edit()
            .putString(KEY_TOKEN, sesion.token)
            .putString(KEY_ID, sesion.id)
            .putString(KEY_NOMBRE, sesion.nombre)
            .putString(KEY_EMAIL, sesion.email)
            .putString(KEY_ROL, sesion.rol)
            .putString(KEY_PARTIDO, sesion.partido)
            .putString(KEY_CUIT, sesion.cuitCuil)
            .apply()
    }

    fun obtenerSesion(): SesionContribuyente? {
        val token = prefs.getString(KEY_TOKEN, null)?.takeIf { it.isNotBlank() } ?: return null
        return SesionContribuyente(
            token = token,
            id = prefs.getString(KEY_ID, "") ?: "",
            nombre = prefs.getString(KEY_NOMBRE, "") ?: "",
            email = prefs.getString(KEY_EMAIL, "") ?: "",
            rol = prefs.getString(KEY_ROL, "Contribuyente") ?: "Contribuyente",
            partido = prefs.getString(KEY_PARTIDO, "Lanús") ?: "Lanús",
            cuitCuil = prefs.getString(KEY_CUIT, "") ?: ""
        )
    }

    fun limpiarSesion() {
        prefs.edit()
            .remove(KEY_TOKEN)
            .remove(KEY_ID)
            .remove(KEY_NOMBRE)
            .remove(KEY_EMAIL)
            .remove(KEY_ROL)
            .remove(KEY_PARTIDO)
            .remove(KEY_CUIT)
            .remove(KEY_SNAPSHOT_ESTADOS)
            .remove(KEY_NOTIFICACIONES)
            .apply()
        File(appContext.cacheDir, "resoluciones").deleteRecursively()
    }

    fun notificacionesActivas(): Boolean = prefs.getBoolean(KEY_NOTIF_ACTIVAS, true)

    fun setNotificacionesActivas(activas: Boolean) {
        prefs.edit().putBoolean(KEY_NOTIF_ACTIVAS, activas).apply()
    }

    fun obtenerSnapshotEstados(): Map<String, String> {
        val raw = prefs.getString(KEY_SNAPSHOT_ESTADOS, null) ?: return emptyMap()
        return try {
            val obj = JSONObject(raw)
            buildMap {
                val keys = obj.keys()
                while (keys.hasNext()) {
                    val k = keys.next()
                    put(k, obj.optString(k, ""))
                }
            }
        } catch (_: Exception) {
            emptyMap()
        }
    }

    fun guardarSnapshotEstados(mapa: Map<String, String>) {
        val obj = JSONObject()
        mapa.forEach { (k, v) -> obj.put(k, v) }
        prefs.edit().putString(KEY_SNAPSHOT_ESTADOS, obj.toString()).apply()
    }

    fun obtenerNotificaciones(): List<NotificacionLocal> {
        val raw = prefs.getString(KEY_NOTIFICACIONES, null) ?: return emptyList()
        return try {
            val arr = JSONArray(raw)
            buildList {
                for (i in 0 until arr.length()) {
                    val o = arr.optJSONObject(i) ?: continue
                    add(
                        NotificacionLocal(
                            id = o.optString("id", "$i"),
                            titulo = o.optString("titulo", ""),
                            mensaje = o.optString("mensaje", ""),
                            fechaHora = o.optString("fechaHora", ""),
                            leida = o.optBoolean("leida", false),
                            tipo = o.optString("tipo", "INFO")
                        )
                    )
                }
            }
        } catch (_: Exception) {
            emptyList()
        }
    }

    fun agregarNotificacion(notif: NotificacionLocal) {
        val actuales = obtenerNotificaciones().toMutableList()
        actuales.add(0, notif)
        guardarNotificaciones(actuales.take(40))
    }

    fun marcarTodasLeidas() {
        val actualizadas = obtenerNotificaciones().map { it.copy(leida = true) }
        guardarNotificaciones(actualizadas)
    }

    private fun guardarNotificaciones(lista: List<NotificacionLocal>) {
        val arr = JSONArray()
        lista.forEach { n ->
            arr.put(
                JSONObject()
                    .put("id", n.id)
                    .put("titulo", n.titulo)
                    .put("mensaje", n.mensaje)
                    .put("fechaHora", n.fechaHora)
                    .put("leida", n.leida)
                    .put("tipo", n.tipo)
            )
        }
        prefs.edit().putString(KEY_NOTIFICACIONES, arr.toString()).apply()
    }

    companion object {
        private const val KEY_BASE_URL = "base_url"
        private const val KEY_TOKEN = "token"
        private const val KEY_ID = "user_id"
        private const val KEY_NOMBRE = "user_nombre"
        private const val KEY_EMAIL = "user_email"
        private const val KEY_ROL = "user_rol"
        private const val KEY_PARTIDO = "user_partido"
        private const val KEY_CUIT = "user_cuit"
        private const val KEY_NOTIF_ACTIVAS = "notif_activas"
        private const val KEY_SNAPSHOT_ESTADOS = "snapshot_estados"
        private const val KEY_NOTIFICACIONES = "notificaciones_lista"
    }
}
