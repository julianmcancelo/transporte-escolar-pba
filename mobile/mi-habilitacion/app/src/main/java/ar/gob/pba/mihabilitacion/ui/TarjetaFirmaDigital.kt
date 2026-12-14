package ar.gob.pba.mihabilitacion.ui

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.ErrorOutline
import androidx.compose.material.icons.rounded.Info
import androidx.compose.material.icons.rounded.VerifiedUser
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import ar.gob.pba.mihabilitacion.data.FirmaResolucionDto
import java.time.OffsetDateTime
import java.time.ZoneId
import java.time.format.DateTimeFormatter

/** Estado de la verificación tal como lo ve la app. */
sealed interface EstadoVerificacionFirma {
    data object Verificando : EstadoVerificacionFirma
    data class Resultado(val firma: FirmaResolucionDto, val copiaCoincide: Boolean) : EstadoVerificacionFirma
    data class SinRespuesta(val motivo: String) : EstadoVerificacionFirma
}

/**
 * Tarjeta con el resultado de la firma digital. Solo muestra "firmada" cuando el servidor
 * validó la firma y la copia descargada es la misma que validó (mismo SHA-256).
 */
@Composable
fun TarjetaFirmaDigital(estado: EstadoVerificacionFirma) {
    when (estado) {
        EstadoVerificacionFirma.Verificando -> Caja(AmbarBg, AmbarBd) {
            Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                CircularProgressIndicator(color = AmbarFg, strokeWidth = 2.dp, modifier = Modifier.size(18.dp))
                Text("Verificando la firma digital...", fontSize = 14.sp, color = AmbarFg)
            }
        }

        is EstadoVerificacionFirma.SinRespuesta -> Aviso(
            AmbarBg, AmbarFg, AmbarBd, Icons.Rounded.Info,
            titulo = "No se pudo verificar la firma",
            detalle = estado.motivo
        )

        is EstadoVerificacionFirma.Resultado -> {
            val f = estado.firma
            when {
                !estado.copiaCoincide -> Aviso(
                    RojoBg, RojoFg, RojoBd, Icons.Rounded.ErrorOutline,
                    titulo = "Este archivo no coincide con el verificado",
                    detalle = "La copia descargada es distinta a la que verificó el municipio. Volvé a abrirla o consultá en la oficina."
                )

                f.estado == "Invalida" -> Aviso(
                    RojoBg, RojoFg, RojoBd, Icons.Rounded.ErrorOutline,
                    titulo = "Firma inválida o documento modificado",
                    detalle = f.mensaje.ifBlank { "No confíes en este documento. Consultá en la oficina de Transporte." }
                )

                f.esValida -> Caja(VerdeBg, VerdeBd) {
                    Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                        Icon(Icons.Rounded.VerifiedUser, contentDescription = null, tint = VerdeFg, modifier = Modifier.size(28.dp))
                        Column(verticalArrangement = Arrangement.spacedBy(3.dp)) {
                            Text("FIRMA DIGITAL VERIFICADA", fontSize = 11.sp, fontWeight = FontWeight.Bold, letterSpacing = 0.8.sp, color = VerdeFg)
                            Text(
                                text = listOf(f.firmante, f.cargo).filter { it.isNotBlank() }.joinToString(", "),
                                fontSize = 15.sp, fontWeight = FontWeight.Bold, color = TextoPrincipal
                            )
                            if (f.organizacion.isNotBlank()) Text(f.organizacion, fontSize = 13.sp, color = TextoSecundario)
                            fechaLegible(f.fechaFirma)?.let { fecha ->
                                Text(
                                    text = if (f.fechaPorSelloDeTiempo) "Firmada el $fecha (sello de tiempo oficial)" else "Firmada el $fecha",
                                    fontSize = 13.sp, color = TextoSecundario
                                )
                            }
                            if (f.certificador.isNotBlank()) Text("Certificado emitido por ${f.certificador}", fontSize = 12.sp, color = TextoMuted)
                            if (f.revocacion != "Vigente") {
                                Text("No se pudo consultar en este momento si el certificado sigue vigente.", fontSize = 12.sp, color = AmbarFg)
                            }
                        }
                    }
                }

                f.estado == "SinFirma" -> Aviso(
                    AmbarBg, AmbarFg, AmbarBd, Icons.Rounded.Info,
                    titulo = "Documento sin firma digital",
                    detalle = "Esta resolución no tiene firma digital. Podés validarla con el código de verificación."
                )

                else -> Aviso(
                    AmbarBg, AmbarFg, AmbarBd, Icons.Rounded.Info,
                    titulo = "No se pudo verificar la firma",
                    detalle = f.mensaje.ifBlank { "La firma no pudo confirmarse con un certificador reconocido." }
                )
            }
        }
    }
}

@Composable
private fun Aviso(fondo: Color, texto: Color, borde: Color, icono: ImageVector, titulo: String, detalle: String) {
    Caja(fondo, borde) {
        Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            Icon(icono, contentDescription = null, tint = texto, modifier = Modifier.size(26.dp))
            Column(verticalArrangement = Arrangement.spacedBy(3.dp)) {
                Text(titulo, fontSize = 15.sp, fontWeight = FontWeight.Bold, color = texto)
                Text(detalle, fontSize = 13.sp, color = TextoSecundario)
            }
        }
    }
}

@Composable
private fun Caja(fondo: Color, borde: Color, contenido: @Composable () -> Unit) {
    Surface(
        color = fondo,
        shape = RoundedCornerShape(14.dp),
        border = BorderStroke(1.dp, borde),
        modifier = Modifier.fillMaxWidth()
    ) {
        Box(modifier = Modifier.padding(14.dp)) { contenido() }
    }
}

private val formatoFecha = DateTimeFormatter.ofPattern("dd/MM/yyyy 'a las' HH:mm")

private fun fechaLegible(iso: String): String? = try {
    if (iso.isBlank()) null
    else OffsetDateTime.parse(iso).atZoneSameInstant(ZoneId.of("America/Argentina/Buenos_Aires")).format(formatoFecha)
} catch (_: Exception) {
    null
}
