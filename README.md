# 🚌 Plataforma de Habilitaciones de Transporte Escolar — PBA / Lanús

[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core Razor Pages](https://img.shields.io/badge/ASP.NET%20Core-Razor%20Pages%20%2B%20HTMX-00699C)](https://learn.microsoft.com/aspnet/core/razor-pages/)
[![Android Kotlin](https://img.shields.io/badge/Android-Kotlin%20%2B%20Jetpack%20Compose-3DDC84?logo=android&logoColor=white)](mobile/mi-habilitacion)
[![AWS Lambda](https://img.shields.io/badge/AWS-Lambda%20%2B%20DynamoDB-FF9900?logo=amazonaws&logoColor=white)](https://aws.amazon.com/lambda/)
[![Normativa](https://img.shields.io/badge/Normativa-Res.%20122%2F2018%20PBA-1E6B44)](#marco-normativo)
[![WCAG 2.2 AA](https://img.shields.io/badge/Accesibilidad-WCAG%202.2%20AA-00507A)](#seguridad-y-accesibilidad)

Sistema administrativo integral y app móvil nativa para la gestión de habilitaciones de transporte escolar en la Provincia de Buenos Aires (**Dirección General de Movilidad y Transporte · Lanús Gobierno**), diseñado conforme a la **Resolución N° 122/2018 SSTRANSPMIYSPGP (Anexos I, II y III)**.

> 🌐 **Producción (AWS Lambda + DynamoDB, `us-east-2`):**  
> **https://transporte.juliancancelo.com.ar/**  
> *(Lambda URL directa: https://q3wzswn3vtqo4szp4pdwcbmjja0rigea.lambda-url.us-east-2.on.aws/)*

---

## ✨ Funcionalidades principales

### 🖥️ Plataforma Web (ASP.NET Core 9 Razor Pages + HTMX)
- **Tablero operativo y flujo completo de trámites:** máquina de estados (`BORRADOR` → `PRESENTADA` → `EN_REVISION` → `OBSERVADA` / `DICTAMEN_FAVORABLE` → `RESOLUCION_EMITIDA` → `HABILITADA` → `SUSPENDIDA` / `VENCIDA` / `FINALIZADA`) con auditoría inmutable.
- **Asistente guiado de 6 pasos (`/Habilitaciones/Crear`):** carga inteligente de expediente (`L-NNNNNN/AAAA`), búsqueda en padrón con HTMX, vista previa en vivo de **chapa patente argentina** (`ABC 123` y Mercosur `AA 123 BB`), cálculo de antigüedad, designación de choferes/celadores/colegios y checklist documental del Art. 4.
- **Resoluciones PDF, Credencial CR80 y Constancia QR:** emisión y adjunto de resoluciones en PDF (S3/local con SHA-256), envío por correo vía **Resend API**, credencial frente/dorso con giro 3D, constancia imprimible y verificación pública (`/Verificar/{codigo}`) sin exponer datos personales (Ley 25.326).
- **Portal del Transportista sin contraseña (`/Cuenta/AccesoContribuyente` y `/MiHabilitacion`):** acceso rápido con DNI o CUIT/CUIL mediante código OTP de 6 dígitos por correo, encapsulado estrictamente para el rol `Contribuyente`.
- **Panel de Notificaciones Push (`/Notificaciones`):** módulo exclusivo para `Administrador` / `SuperAdmin` para enviar notificaciones push generales o por DNI/CUIT directamente a la app Android, con historial persistido en DynamoDB.
- **Mapa geolocalizado de colegios y barrios (`/Colegios`):** Leaflet + IGN Argenmap Gris, 41 barrios tradicionales de Lanús, 26 barrios populares RENABAP y 424 establecimientos reales vía API Georef.

### 📱 App Android Nativa — **Mi Habilitación** (`mobile/mi-habilitacion`)
Desarrollada en **Kotlin + Jetpack Compose + Material 3** con la identidad oficial de **Lanús Gobierno**:
- **Ingreso sin contraseña (OTP):** autenticación con DNI o CUIT/CUIL y código de 6 dígitos (`/api/v1/auth/otp/solicitar` y `/api/v1/auth/otp/verificar`), más acceso alternativo por correo y clave (`/api/v1/auth/login`) y sesión persistente con JWT.
- **Mis habilitaciones:** saludo personalizado, CUIT vinculado y tarjetas de expedientes con estado, Licencia Art. 10, vencimiento, progreso documental y **chapas patentes argentinas Mercosur**.
- **Verificación pública QR en vivo:** genera el código QR oficial nativo (ZXing) y consulta en tiempo real `/api/v1/verificar/{codigo}` para mostrar el estado vigente al instante.
- **Constancia QR imprimible en la app:** credencial digital oficial con QR integrado y exportación/impresión directa a PDF mediante `PrintManager` + `PrintedPdfDocument` de Android.
- **Visor nativo de Resoluciones PDF:** descarga el PDF oficial autenticado (`/api/v1/habilitaciones/{id}/resolucion-pdf`), lo renderiza página por página con `PdfRenderer` y permite compartirlo vía `FileProvider`.
- **Apartado dedicado Documentación Art. 4:** vista compacta en el detalle con acceso a pantalla dedicada y filtros rápidos (*Todos*, *Pendientes*, *Presentados*).
- **Notificaciones Push nativas:** permiso `POST_NOTIFICATIONS` (Android 13+), centro de notificaciones in-app, sincronización en vivo cada 15 s y `WorkManager` en segundo plano para recibir cambios de estado, resoluciones y avisos del panel Admin.

---

## 🏗️ Arquitectura y stack

```text
TransporteEscolar/
├── src/
│   ├── TransporteEscolar.Domain/          # Reglas puras Res. 122/2018 (sin dependencias externas)
│   ├── TransporteEscolar.Application/     # Casos de uso y contratos
│   ├── TransporteEscolar.Infrastructure/  # Persistencia EF Core / PostgreSQL
│   └── TransporteEscolar.Web/             # ASP.NET Core 9 Razor Pages + API REST JWT + DynamoDB + S3
├── mobile/
│   └── mi-habilitacion/                   # App Android nativa (Kotlin + Jetpack Compose + Material 3)
├── tests/
│   ├── TransporteEscolar.Domain.Tests/    # 65 pruebas unitarias de dominio
│   └── TransporteEscolar.Web.Tests/       # 84 pruebas web, seguridad, credencial, OTP y persistencia
├── servicios/
│   ├── go-tareas/                         # Tareas batch en Go (vencimientos y exportación RPTE)
│   └── rust-documentos/                   # Servicio Rust para validación y generación de PDF
├── db/                                    # Esquema PostgreSQL 16 y roles de base de datos
├── docker/                                # Dockerfiles y docker-compose
└── scripts/
    ├── deploy-aws-lambda.ps1              # Despliegue Always Free en AWS Lambda + DynamoDB
    └── cleanup-aws-lambda.ps1             # Eliminación completa de recursos en AWS
```

---

## 🚀 Puesta en marcha local

### 1. Aplicación Web (.NET 9)
```bash
dotnet run --project src/TransporteEscolar.Web/TransporteEscolar.Web.csproj --urls http://localhost:5080
```
Abrí **http://localhost:5080** e ingresá con cualquiera de los usuarios de demostración:

| Rol | Correo | Contraseña |
|---|---|---|
| **Administrador** | `admin@transporte.gba.gob.ar` | `Admin2026!` |
| **Revisor** | `revisor@transporte.gba.gob.ar` | `Revisor2026!` |
| **Consulta** | `consulta@transporte.gba.gob.ar` | `Consulta2026!` |

### 2. Pruebas automatizadas
```bash
dotnet test tests/TransporteEscolar.Domain.Tests/TransporteEscolar.Domain.Tests.csproj
dotnet test tests/TransporteEscolar.Web.Tests/TransporteEscolar.Web.Tests.csproj
```

### 3. App Android (**Mi Habilitación**)
- Abrí `mobile/mi-habilitacion` en **Android Studio** (requiere JDK 21 y Android SDK 35) o compilá el APK por consola:
```powershell
cd mobile/mi-habilitacion
.\gradlew.bat :app:assembleDebug
```
El APK se genera en `mobile/mi-habilitacion/app/build/outputs/apk/debug/app-debug.apk`.

---

## ☁️ Despliegue en AWS (Always Free · `\$0/mes`)

Ejecución en **AWS Lambda (`provided.al2023`, `arm64`)** con **Function URL HTTPS** y persistencia en **Amazon DynamoDB** (`STANDARD`, capacidad fija `20 RCU / 20 WCU` dentro de Always Free):

```powershell
# Desplegar o actualizar en AWS (us-east-2)
powershell -ExecutionPolicy Bypass -File scripts/deploy-aws-lambda.ps1 -Profile GestionAWS -Region us-east-2

# Eliminar todos los recursos creados en AWS
powershell -ExecutionPolicy Bypass -File scripts/cleanup-aws-lambda.ps1
```

---

## 📜 Marco normativo

Implementa las reglas de la **Resolución N° 122/2018 SSTRANSPMIYSPGP**:
- **Cupo de unidades (Art. 6):** hasta 2 unidades para persona física; sin límite para persona jurídica.
- **Antigüedad y vida útil (Arts. 8 y 10):** ingreso máximo 16 años; vida útil máxima 22 años.
- **Requisitos de presentación (Anexo I, Art. 4, incisos `a` a `m`):** checklist completo de 13 requisitos.
- **Identificador de licencia (Art. 10 y Anexo III):** 3 dígitos de partido (`168` Lanús) + 4 dígitos correlativos.
- **Viajes especiales (Anexo I, Art. 3):** hasta 200 km, 1 adulto cada 10 alumnos (redondeo hacia arriba).

---

## 🔒 Seguridad y accesibilidad

- **CSP estricta con nonce por solicitud**, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, rate limiting por IP (login/OTP/Verificar) y protección CSRF.
- **Cookies `HttpOnly` + `SameSite=Lax` + `Secure` en producción**, JWT para API móvil y aislamiento estricto del rol `Contribuyente`.
- **Accesibilidad WCAG 2.2 AA:** navegación completa por teclado, contraste ≥ 4,5:1, etiquetas explícitas y soporte para `prefers-reduced-motion`.
