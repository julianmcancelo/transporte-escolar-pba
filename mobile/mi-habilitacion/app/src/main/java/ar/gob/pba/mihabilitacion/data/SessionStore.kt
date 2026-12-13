package ar.gob.pba.mihabilitacion.data

import android.content.Context
import ar.gob.pba.mihabilitacion.BuildConfig

class SessionStore(context: Context) {
    private val prefs = context.getSharedPreferences("mi_habilitacion_prefs", Context.MODE_PRIVATE)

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
            .apply()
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
    }
}
