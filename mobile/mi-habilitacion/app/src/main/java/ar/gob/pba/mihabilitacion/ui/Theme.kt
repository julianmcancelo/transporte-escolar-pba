package ar.gob.pba.mihabilitacion.ui

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color

val AzulInstitucional = Color(0xFF0F172A)
val CelestePba = Color(0xFF009FE3)
val AzulSecundario = Color(0xFF0077B6)
val FondoPantalla = Color(0xFFF8FAFC)
val TextoSecundario = Color(0xFF475569)
val BordeSuave = Color(0xFFE2E8F0)

@Composable
fun MiHabilitacionTheme(content: @Composable () -> Unit) {
    MaterialTheme(
        colorScheme = lightColorScheme(
            primary = AzulInstitucional,
            secondary = CelestePba,
            background = FondoPantalla,
            surface = Color.White
        ),
        content = content
    )
}

fun estiloEstado(estado: String): Triple<String, Color, Color> {
    val norm = estado.uppercase()
    return when {
        norm.contains("HABILITAD") ->
            Triple("HABILITADA", Color(0xFFDCFCE7), Color(0xFF166534))
        norm.contains("RESOLUCION") || norm.contains("DICTAMEN") ->
            Triple(norm.replace('_', ' '), Color(0xFFCFFAFE), Color(0xFF155E75))
        norm.contains("OBSERVAD") || norm.contains("SUSPENDID") ->
            Triple(norm.replace('_', ' '), Color(0xFFFEF3C7), Color(0xFF92400E))
        norm.contains("RECHAZAD") || norm.contains("VENCID") ->
            Triple(norm.replace('_', ' '), Color(0xFFFEE2E2), Color(0xFF991B1B))
        else ->
            Triple(norm.replace('_', ' '), Color(0xFFDBEAFE), Color(0xFF1E40AF))
    }
}
