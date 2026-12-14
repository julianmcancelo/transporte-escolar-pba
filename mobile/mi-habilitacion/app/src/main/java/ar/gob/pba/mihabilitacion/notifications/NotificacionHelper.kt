package ar.gob.pba.mihabilitacion.notifications

import android.Manifest
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.os.Build
import androidx.core.app.NotificationCompat
import androidx.core.app.NotificationManagerCompat
import androidx.core.content.ContextCompat
import androidx.work.*
import ar.gob.pba.mihabilitacion.MainActivity
import ar.gob.pba.mihabilitacion.R
import ar.gob.pba.mihabilitacion.data.NotificacionLocal
import ar.gob.pba.mihabilitacion.data.SessionStore
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale
import java.util.UUID
import java.util.concurrent.TimeUnit

object NotificacionHelper {
    const val CHANNEL_ID = "mi_habilitacion_alertas"
    private const val WORK_NAME = "mi_habilitacion_sync_periodico"

    fun crearCanal(context: Context) {
        val channel = NotificationChannel(
            CHANNEL_ID,
            "Alertas de Mi Habilitación",
            NotificationManager.IMPORTANCE_DEFAULT
        ).apply {
            description = "Cambios de estado de trámites, resoluciones emitidas y vencimientos."
        }
        val manager = context.getSystemService(Context.NOTIFICATION_SERVICE) as NotificationManager
        manager.createNotificationChannel(channel)
    }

    fun tienePermiso(context: Context): Boolean {
        return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            ContextCompat.checkSelfPermission(
                context,
                Manifest.permission.POST_NOTIFICATIONS
            ) == PackageManager.PERMISSION_GRANTED
        } else {
            true
        }
    }

    fun programarSincronizacion(context: Context) {
        val constraints = Constraints.Builder()
            .setRequiredNetworkType(NetworkType.CONNECTED)
            .build()

        val request = PeriodicWorkRequestBuilder<NotificacionWorker>(15, TimeUnit.MINUTES)
            .setConstraints(constraints)
            .build()

        WorkManager.getInstance(context).enqueueUniquePeriodicWork(
            WORK_NAME,
            ExistingPeriodicWorkPolicy.KEEP,
            request
        )
    }

    fun cancelarSincronizacion(context: Context) {
        WorkManager.getInstance(context).cancelUniqueWork(WORK_NAME)
    }

    fun emitirYGuardar(
        context: Context,
        titulo: String,
        mensaje: String,
        tipo: String = "INFO",
        idFijo: String? = null
    ) {
        crearCanal(context)
        val store = SessionStore(context)
        val notifId = idFijo?.takeIf { it.isNotBlank() } ?: UUID.randomUUID().toString()
        if (store.obtenerNotificaciones().any { it.id == notifId }) return

        val ahora = SimpleDateFormat("dd/MM/yyyy HH:mm", Locale.getDefault()).format(Date())
        val notifLocal = NotificacionLocal(
            id = notifId,
            titulo = titulo,
            mensaje = mensaje,
            fechaHora = ahora,
            leida = false,
            tipo = tipo
        )
        store.agregarNotificacion(notifLocal)

        if (!tienePermiso(context)) return

        val intent = Intent(context, MainActivity::class.java).apply {
            flags = Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TOP
        }
        val pendingIntent = PendingIntent.getActivity(
            context,
            0,
            intent,
            PendingIntent.FLAG_UPDATE_CURRENT or PendingIntent.FLAG_IMMUTABLE
        )

        val builder = NotificationCompat.Builder(context, CHANNEL_ID)
            .setSmallIcon(R.mipmap.ic_launcher)
            .setContentTitle(titulo)
            .setContentText(mensaje)
            .setStyle(NotificationCompat.BigTextStyle().bigText(mensaje))
            .setPriority(NotificationCompat.PRIORITY_DEFAULT)
            .setVisibility(NotificationCompat.VISIBILITY_PRIVATE)
            .setContentIntent(pendingIntent)
            .setAutoCancel(true)

        try {
            NotificationManagerCompat.from(context).notify(
                (System.currentTimeMillis() % Int.MAX_VALUE).toInt(),
                builder.build()
            )
        } catch (_: SecurityException) {
            // Permiso revocado por el usuario
        }
    }
}
