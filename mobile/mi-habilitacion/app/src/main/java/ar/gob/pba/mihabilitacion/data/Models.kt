package ar.gob.pba.mihabilitacion.data

data class SesionContribuyente(
    val token: String,
    val id: String,
    val nombre: String,
    val email: String,
    val rol: String,
    val partido: String,
    val cuitCuil: String
)

data class OtpSolicitarResponse(
    val cuitCuil: String,
    val correoEnmascarado: String,
    val mensaje: String
)

data class UnidadVehiculo(
    val dominio: String,
    val marcaModelo: String,
    val anioFabricacion: Int,
    val capacidadAsientos: Int,
    val vencimientoVtv: String,
    val vencimientoPoliza: String,
    val apta: Boolean
)

data class DocumentoChecklist(
    val inciso: String,
    val descripcion: String,
    val presentado: Boolean,
    val observacion: String?
)

data class RegistroAuditoria(
    val fecha: String,
    val usuario: String,
    val accion: String,
    val detalle: String
)

data class HabilitacionDetalle(
    val id: String,
    val numeroExpediente: String,
    val tipoTramite: String,
    val titularNombre: String,
    val cuitCuil: String,
    val domicilioLegal: String,
    val correoElectronico: String,
    val partido: String,
    val estado: String,
    val vencimientoHabilitacion: String,
    val numeroLicencia: String,
    val numeroResolucion: String,
    val resolucionPdfNombre: String,
    val unidades: List<UnidadVehiculo>,
    val checklist: List<DocumentoChecklist>,
    val conductores: List<String>,
    val celadores: List<String>,
    val colegios: List<String>,
    val auditoria: List<RegistroAuditoria>
)

data class VerificacionPublicaDto(
    val encontrada: Boolean,
    val esValida: Boolean,
    val estado: String,
    val estadoTexto: String,
    val numeroLicencia: String,
    val numeroExpediente: String,
    val titularPublico: String,
    val partido: String,
    val vigenciaTexto: String,
    val codigoVerificacion: String,
    val urlVerificacion: String,
    val consultadoEn: String
)

data class NotificacionLocal(
    val id: String,
    val titulo: String,
    val mensaje: String,
    val fechaHora: String,
    val leida: Boolean,
    val tipo: String // "ESTADO", "RESOLUCION", "VENCIMIENTO", "INFO"
)

/**
 * Resultado de la verificación de la firma digital de la resolución, hecha por el servidor.
 * La app nunca da una firma por válida sin esta respuesta.
 */
data class FirmaResolucionDto(
    val estado: String, // Valida, ValidaSinRevocacion, NoConfiable, Invalida, SinFirma, Error
    val esValida: Boolean,
    val mensaje: String,
    val documentoIntegro: Boolean,
    val sha256: String,
    val firmante: String,
    val cargo: String,
    val organizacion: String,
    val certificador: String,
    val fechaFirma: String,
    val fechaPorSelloDeTiempo: Boolean,
    val revocacion: String // Vigente, Revocado, NoVerificado
)
