package ar.gob.pba.mihabilitacion.ui

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.StrokeJoin
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

@Composable
fun BanderaBarraSuperior(
    tresTramos: Boolean = true,
    altura: Dp = 4.dp
) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .height(altura)
    ) {
        Box(modifier = Modifier.weight(3f).fillMaxHeight().background(CelesteLanus))
        Box(modifier = Modifier.weight(1f).fillMaxHeight().background(Color.White))
        if (tresTramos) {
            Box(modifier = Modifier.weight(3f).fillMaxHeight().background(CelesteLanus))
        }
    }
}

@Composable
fun IconoChevronLanus(
    tamanoCaja: Dp = 48.dp,
    radio: Dp = 12.dp
) {
    Box(
        modifier = Modifier
            .size(tamanoCaja)
            .clip(RoundedCornerShape(radio))
            .background(CelesteLanus),
        contentAlignment = Alignment.Center
    ) {
        Canvas(modifier = Modifier.size(tamanoCaja * 0.54f)) {
            val w = size.width
            val h = size.height
            val stroke = Stroke(width = w * 0.11f, cap = StrokeCap.Round, join = StrokeJoin.Round)

            val p1 = Path().apply {
                moveTo(w * 0.17f, h * 0.38f)
                lineTo(w * 0.50f, h * 0.71f)
                lineTo(w * 0.83f, h * 0.38f)
            }
            val p2 = Path().apply {
                moveTo(w * 0.33f, h * 0.21f)
                lineTo(w * 0.50f, h * 0.38f)
                lineTo(w * 0.67f, h * 0.21f)
            }
            drawPath(p1, Color.White, style = stroke)
            drawPath(p2, Color.White, style = stroke)
        }
    }
}

@Composable
fun MarcaAguaChevron(modifier: Modifier = Modifier) {
    Canvas(modifier = modifier) {
        val w = size.width
        val h = size.height
        val strokeGrueso = Stroke(width = w * 0.11f, cap = StrokeCap.Round, join = StrokeJoin.Round)
        val strokeFino = Stroke(width = w * 0.015f, cap = StrokeCap.Round, join = StrokeJoin.Round)

        val p1 = Path().apply {
            moveTo(w * 0.15f, h * 0.375f)
            lineTo(w * 0.50f, h * 0.725f)
            lineTo(w * 0.85f, h * 0.375f)
        }
        val p2 = Path().apply {
            moveTo(w * 0.325f, h * 0.20f)
            lineTo(w * 0.50f, h * 0.375f)
            lineTo(w * 0.675f, h * 0.20f)
        }
        drawPath(p1, CharcoalWatermark, style = strokeGrueso)
        drawPath(p2, CharcoalWatermark, style = strokeGrueso)
        drawPath(p1, CelesteLanus, style = strokeFino)
    }
}

@Composable
fun PildoraEstado(estilo: EstiloPill) {
    Surface(
        color = estilo.bg,
        shape = RoundedCornerShape(999.dp),
        border = BorderStroke(1.dp, estilo.bd)
    ) {
        Row(
            modifier = Modifier.padding(horizontal = 10.dp, vertical = 4.dp),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(7.dp)
        ) {
            Box(
                modifier = Modifier
                    .size(8.dp)
                    .clip(CircleShape)
                    .background(estilo.dot)
            )
            Text(
                text = estilo.etiqueta,
                color = estilo.fg,
                fontSize = 11.sp,
                fontWeight = FontWeight.Bold
            )
        }
    }
}

@Composable
fun ChapaPatenteArgentina(dominio: String, modifier: Modifier = Modifier) {
    Column(
        modifier = modifier
            .width(106.dp)
            .clip(RoundedCornerShape(6.dp))
            .background(Color.White)
            .border(2.dp, TextoPrincipal, RoundedCornerShape(6.dp))
    ) {
        Box(
            modifier = Modifier
                .fillMaxWidth()
                .background(AzulPatente)
                .padding(vertical = 2.dp),
            contentAlignment = Alignment.Center
        ) {
            Text(
                text = "REPÚBLICA ARGENTINA",
                color = Color.White,
                fontSize = 6.5.sp,
                fontWeight = FontWeight.Bold,
                letterSpacing = 0.8.sp,
                maxLines = 1
            )
        }
        Text(
            text = dominio.uppercase(),
            fontFamily = FontFamily.Monospace,
            fontSize = 15.sp,
            fontWeight = FontWeight.Bold,
            letterSpacing = 0.6.sp,
            color = TextoPrincipal,
            textAlign = TextAlign.Center,
            maxLines = 1,
            modifier = Modifier
                .fillMaxWidth()
                .padding(vertical = 4.dp, horizontal = 4.dp)
        )
    }
}

@Composable
fun AvatarIniciales(nombre: String) {
    val iniciales = nombre
        .split(" ", ",")
        .map { it.trim() }
        .filter { it.isNotEmpty() && it[0].isLetter() }
        .take(2)
        .joinToString("") { it[0].uppercase() }
        .ifBlank { "•" }

    Box(
        modifier = Modifier
            .size(32.dp)
            .clip(CircleShape)
            .background(CelesteSuave),
        contentAlignment = Alignment.Center
    ) {
        Text(
            text = iniciales,
            color = AzulBoton,
            fontSize = 12.sp,
            fontWeight = FontWeight.Bold
        )
    }
}
