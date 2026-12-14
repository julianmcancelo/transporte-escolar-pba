package ar.gob.pba.mihabilitacion.notifications

import android.content.Context
import androidx.work.CoroutineWorker
import androidx.work.WorkerParameters
import ar.gob.pba.mihabilitacion.data.ApiClient
import ar.gob.pba.mihabilitacion.data.SessionStore

class NotificacionWorker(
    appContext: Context,
    workerParams: WorkerParameters
) : CoroutineWorker(appContext, workerParams) {

    override suspend fun doWork(): Result {
        val store = SessionStore(applicationContext)
        if (!store.notificacionesActivas()) return Result.success()
        val sesion = store.obtenerSesion() ?: return Result.success()

        val apiClient = ApiClient { store.obtenerBaseUrl() }
        val res = apiClient.obtenerMisHabilitaciones(sesion.token)
        val lista = res.getOrNull() ?: return Result.retry()

        val anteriores = store.obtenerSnapshotEstados()
        val nuevoSnapshot = mutableMapOf<String, String>()

        for (hab in lista) {
            val firmaActual = "${hab.estado}|${hab.numeroResolucion}|${hab.resolucionPdfNombre}"
            nuevoSnapshot[hab.id] = firmaActual

            val firmaAnterior = anteriores[hab.id]
            if (firmaAnterior != null && firmaAnterior != firmaActual) {
                val partesAnt = firmaAnterior.split("|")
                val estadoAnt = partesAnt.getOrElse(0) { "" }
                val resAnt = partesAnt.getOrElse(1) { "" }

                if (estadoAnt != hab.estado) {
                    NotificacionHelper.emitirYGuardar(
                        context = applicationContext,
                        titulo = "Actualización de expediente ${hab.numeroExpediente}",
                        mensaje = "Tu habilitación pasó al estado ${hab.estado.replace('_', ' ')}.",
                        tipo = "ESTADO"
                    )
                }
                if (resAnt.isBlank() && hab.numeroResolucion.isNotBlank()) {
                    NotificacionHelper.emitirYGuardar(
                        context = applicationContext,
                        titulo = "Nueva resolución disponible",
                        mensaje = "Se emitió la resolución ${hab.numeroResolucion} para el expediente ${hab.numeroExpediente}.",
                        tipo = "RESOLUCION"
                    )
                }
            }
        }

        store.guardarSnapshotEstados(nuevoSnapshot)

        // 2. Sincronizar notificaciones push enviadas desde el panel Admin/SuperAdmin
        val idsConocidos = store.obtenerNotificaciones().map { it.id }.toSet()
        val remotas = apiClient.obtenerNotificacionesServidor(sesion.token).getOrNull().orEmpty()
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

        return Result.success()
    }
}
