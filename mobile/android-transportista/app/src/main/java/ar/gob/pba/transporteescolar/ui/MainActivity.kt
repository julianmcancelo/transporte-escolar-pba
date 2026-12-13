package ar.gob.pba.transporteescolar.ui

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

/**
 * App móvil para Transportistas Escolares (Res. 122/2018 PBA).
 * Consume la API REST /api/v1/habilitaciones del backend .NET 9.
 */
class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContent {
            MaterialTheme {
                CredencialTransportistaScreen()
            }
        }
    }
}

@Composable
fun CredencialTransportistaScreen() {
    val azulInstitucional = Color(0xFF0F172A)
    val celesteInstitucional = Color(0xFF009FE3)

    Column(
        modifier = Modifier
            .fillMaxSize()
            .background(Color(0xFFF8FAFC))
            .padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(16.dp)
    ) {
        // Encabezado institucional
        Column(
            modifier = Modifier
                .fillMaxWidth()
                .background(azulInstitucional, RoundedCornerShape(16.dp))
                .padding(20.dp)
        ) {
            Text(
                text = "PROVINCIA DE BUENOS AIRES · RES. 122/2018",
                color = celesteInstitucional,
                fontSize = 11.sp,
                fontWeight = FontWeight.Bold
            )
            Spacer(modifier = Modifier.height(4.dp))
            Text(
                text = "Credencial Digital del Transportista",
                color = Color.White,
                fontSize = 20.sp,
                fontWeight = FontWeight.ExtraBold
            )
        }

        // Tarjeta de Habilitación
        Card(
            modifier = Modifier.fillMaxWidth(),
            shape = RoundedCornerShape(16.dp),
            colors = CardDefaults.cardColors(containerColor = Color.White),
            elevation = CardDefaults.cardElevation(defaultElevation = 3.dp)
        ) {
            Column(modifier = Modifier.padding(18.dp), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                Row(
                    modifier = Modifier.fillMaxWidth(),
                    horizontalArrangement = Arrangement.SpaceBetween,
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Text("N° Licencia: 025-0001", fontFamily = FontFamily.Monospace, fontWeight = FontWeight.Bold, color = Color(0xFF0077B6))
                    Surface(color = Color(0xFFDCFCE7), shape = RoundedCornerShape(50)) {
                        Text("HABILITADA", color = Color(0xFF166534), fontSize = 11.sp, fontWeight = FontWeight.Bold, modifier = Modifier.padding(horizontal = 10.dp, vertical = 4.dp))
                    }
                }
                HorizontalDivider()
                Text("Expediente: G-000122/2026", fontFamily = FontFamily.Monospace, fontSize = 13.sp)
                Text("Titular: GÓMEZ, JUAN CARLOS", fontWeight = FontWeight.SemiBold, fontSize = 14.sp)
                Text("Unidad: AA123BB · Mercedes-Benz Sprinter 415", fontSize = 13.sp, color = Color(0xFF334155))
                Text("Vigencia: Ciclo Lectivo 2026", fontSize = 13.sp, color = Color(0xFF334155))
            }
        }
    }
}
