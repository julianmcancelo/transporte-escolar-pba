package ar.gob.pba.mihabilitacion.ui

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color

// Paleta oficial Lanús Gobierno · Mi Habilitación
val CharcoalHeader = Color(0xFF2B3034)
val CharcoalWatermark = Color(0xFF353B40)
val CharcoalPanel = Color(0x8C3D4449)
val CelesteLanus = Color(0xFF009FE3)
val CelesteClaro = Color(0xFF7FD3F7)
val AzulBoton = Color(0xFF00699C)
val AzulPatente = Color(0xFF003F9E)
val CelesteSuave = Color(0xFFE3F3FB)
val FondoApp = Color(0xFFF2F6F8)
val FondoTarjetaHeader = Color(0xFFF7FAFB)
val TextoPrincipal = Color(0xFF1B2328)
val TextoSecundario = Color(0xFF41505A)
val TextoMuted = Color(0xFF55616A)
val TextoClaroHero = Color(0xFFD5DCE0)
val TextoMutedHero = Color(0xFFB9C3C9)
val TextoOscuroSobreCeleste = Color(0xFF0B1E28)
val BordeSuave = Color(0xFFDCE3E8)
val BordeBotonSecundario = Color(0xFFA9B6BE)

// Estados semánticos
val VerdeBg = Color(0xFFE5F4EC)
val VerdeFg = Color(0xFF1E6B44)
val VerdeBd = Color(0xFF8FD0AC)
val VerdeDot = Color(0xFF1E7A4C)

val AmbarBg = Color(0xFFFFF2DC)
val AmbarFg = Color(0xFF7A4200)
val AmbarBd = Color(0xFFF0C27A)
val AmbarDot = Color(0xFFC27A12)

val RojoBg = Color(0xFFFEE2E2)
val RojoFg = Color(0xFF8B1E1E)
val RojoBd = Color(0xFFFCA5A5)
val RojoDot = Color(0xFFDC2626)

data class EstiloPill(
    val etiqueta: String,
    val bg: Color,
    val fg: Color,
    val bd: Color,
    val dot: Color
)

@Composable
fun MiHabilitacionTheme(content: @Composable () -> Unit) {
    MaterialTheme(
        colorScheme = lightColorScheme(
            primary = AzulBoton,
            secondary = CelesteLanus,
            background = FondoApp,
            surface = Color.White,
            onPrimary = Color.White,
            onBackground = TextoPrincipal,
            onSurface = TextoPrincipal
        ),
        content = content
    )
}

fun estiloEstado(estado: String): EstiloPill {
    val norm = estado.uppercase()
    return when {
        norm.contains("HABILITAD") ->
            EstiloPill("HABILITADA", VerdeBg, VerdeFg, VerdeBd, VerdeDot)
        norm.contains("RESOLUCION") || norm.contains("DICTAMEN") ->
            EstiloPill(norm.replace('_', ' '), CelesteSuave, AzulBoton, CelesteClaro, CelesteLanus)
        norm.contains("OBSERVAD") || norm.contains("SUSPENDID") ->
            EstiloPill(norm.replace('_', ' '), AmbarBg, AmbarFg, AmbarBd, AmbarDot)
        norm.contains("RECHAZAD") || norm.contains("VENCID") ->
            EstiloPill(norm.replace('_', ' '), RojoBg, RojoFg, RojoBd, RojoDot)
        else ->
            EstiloPill(norm.replace('_', ' '), CelesteSuave, AzulBoton, CelesteClaro, CelesteLanus)
    }
}
