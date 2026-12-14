package ar.gob.pba.mihabilitacion.ui

import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Typography
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.sp
import ar.gob.pba.mihabilitacion.R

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

// Tipografías de la plataforma web: Figtree (texto), Sora (títulos), IBM Plex Mono (códigos)
val Figtree = FontFamily(
    Font(R.font.figtree_regular, FontWeight.Normal),
    Font(R.font.figtree_medium, FontWeight.Medium),
    Font(R.font.figtree_semibold, FontWeight.SemiBold),
    Font(R.font.figtree_bold, FontWeight.Bold)
)

val Sora = FontFamily(
    Font(R.font.sora_semibold, FontWeight.SemiBold),
    Font(R.font.sora_bold, FontWeight.Bold),
    Font(R.font.sora_extrabold, FontWeight.ExtraBold)
)

val PlexMono = FontFamily(
    Font(R.font.plexmono_medium, FontWeight.Medium),
    Font(R.font.plexmono_semibold, FontWeight.SemiBold)
)

private val textoBase = TextStyle(fontFamily = Figtree)
private val tituloBase = TextStyle(fontFamily = Sora, fontWeight = FontWeight.Bold)

private val TipografiaLanus = Typography(
    displayLarge = tituloBase.copy(fontSize = 40.sp),
    displayMedium = tituloBase.copy(fontSize = 34.sp),
    displaySmall = tituloBase.copy(fontSize = 30.sp),
    headlineLarge = tituloBase.copy(fontSize = 28.sp),
    headlineMedium = tituloBase.copy(fontSize = 24.sp),
    headlineSmall = tituloBase.copy(fontSize = 22.sp),
    titleLarge = tituloBase.copy(fontSize = 18.sp),
    titleMedium = textoBase.copy(fontWeight = FontWeight.Bold, fontSize = 16.sp),
    titleSmall = textoBase.copy(fontWeight = FontWeight.Bold, fontSize = 14.sp),
    bodyLarge = textoBase.copy(fontSize = 16.sp, lineHeight = 24.sp),
    bodyMedium = textoBase.copy(fontSize = 14.sp, lineHeight = 21.sp),
    bodySmall = textoBase.copy(fontSize = 13.sp, lineHeight = 19.sp),
    labelLarge = textoBase.copy(fontWeight = FontWeight.Bold, fontSize = 15.sp),
    labelMedium = textoBase.copy(fontWeight = FontWeight.Bold, fontSize = 13.sp),
    labelSmall = textoBase.copy(fontWeight = FontWeight.Bold, fontSize = 11.sp)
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
        typography = TipografiaLanus,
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
